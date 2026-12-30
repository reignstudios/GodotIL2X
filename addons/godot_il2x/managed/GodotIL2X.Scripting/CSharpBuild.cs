using System;
using System.Collections.Generic;
using Godot.NativeInterop;

namespace Godot;

/// <summary>One error of a build: where it is and what the compiler says.</summary>
public sealed class CSharpBuildError
{
    /// <summary>The file as a path of the project (<c>res://...</c>), or as the compiler named it, or empty.</summary>
    public string File = "";
    public int Line;
    public int Column;
    /// <summary>The whole line the compiler printed, with the path of the project in front.</summary>
    public string Text = "";
}

/// <summary>
/// Builds the C# of the project from inside the editor, for the target the game is played
/// on or exported for: what <c>dotnet build</c> does for .NET, <c>dotnet publish</c> with
/// .NET's own ahead-of-time compiler for .NET AOT, and <c>il2x publish</c> for IL2X. The
/// editor plugin <see cref="CSharpBuildPlugin"/> runs it before the game is played, and
/// <see cref="CSharpExportPlugin"/> when a game is exported.
///
/// This file is part of the addon and is compiled into every game.
/// </summary>
public static class CSharpBuild
{
    private const string AddonFolder = "res://addons/godot_il2x/";
    private const string SettingsFile = AddonFolder + "godot_il2x.cfg";
    private const string GameSettingsFile = AddonFolder + "bin/godot_il2x_game.cfg";
    private const string LoaderFile = AddonFolder + "bin/GodotIL2X.Loader.dll";
    // Where the native library notes which loader this process runs: "<process id>|<path>".
    private const string LoaderMark = "GODOT_IL2X_LOADER";
    // What a build writes that is not part of the project: Godot does not scan it, and git ignores it.
    private const string WorkFolder = "res://.godot/godot_il2x/";
    // What the person at this computer chose in the editor's menu. The native library reads it too.
    private const string LocalSettingsFile = WorkFolder + "local.cfg";
    // The sources the assembly the editor runs was made of, when a publish was to follow.
    private const string EditorBuildStamp = WorkFolder + "bin/editor_build.txt";
    private const string ApiFile = AddonFolder + "native/godot_api/extension_api.json";

    /// <summary>The name of the editor's setting for the place of the IL2X compiler.</summary>
    public const string Il2xPathSetting = "godot_il2x/il2x_compiler_path";

    private static readonly List<CSharpBuildError> s_errors = new List<CSharpBuildError>();
    private static string s_output = "";
    private static double s_seconds;
    private static bool s_upToDate;

    /// <summary>The errors of the last build.</summary>
    public static IReadOnlyList<CSharpBuildError> Errors => s_errors;

    /// <summary>Everything the last build printed.</summary>
    public static string Output => s_output;

    /// <summary>How long the last build took, in seconds.</summary>
    public static double Seconds => s_seconds;

    /// <summary>True when the last build found the target built already and ran no compiler.</summary>
    public static bool WasUpToDate => s_upToDate;

    /// <summary>
    /// The runtime of the game: the environment variable GODOT_IL2X_RUNTIME, else what was
    /// chosen in the editor's menu on this computer, else the setting <c>runtime</c> of the project.
    /// </summary>
    public static string GameRuntime()
    {
        string fromEnvironment = OS.GetEnvironment("GODOT_IL2X_RUNTIME");
        if (fromEnvironment.Length > 0)
        {
            return fromEnvironment;
        }
        return Setting(LocalSettingsFile, "runtime") ?? Setting(SettingsFile, "runtime") ?? CSharpTargets.Dotnet;
    }

    /// <summary>
    /// What builds the game library of IL2X (msvc, clang, llvm, gcc): the environment variable
    /// GODOT_IL2X_COMPILER, else the choice of the menu, else the setting <c>il2x_compiler</c>
    /// of the project, else the compiler IL2X takes first on this system.
    /// </summary>
    public static string Il2xCompiler()
    {
        string fromEnvironment = OS.GetEnvironment("GODOT_IL2X_COMPILER");
        if (fromEnvironment.Length > 0)
        {
            return fromEnvironment;
        }
        return Setting(LocalSettingsFile, "il2x_compiler") ?? Setting(SettingsFile, "il2x_compiler") ?? CSharpTargets.DefaultIl2xCompiler();
    }

    /// <summary>What the game is played on: see <see cref="CSharpTargets"/>.</summary>
    public static string GameTarget() => CSharpTargets.Make(GameRuntime(), Il2xCompiler());

    /// <summary>
    /// What the settings of the project say (godot_il2x.cfg, which is shared through git),
    /// whatever was chosen in the menu. An export preset that names nothing is exported for it.
    /// </summary>
    public static string ProjectTarget()
    {
        return CSharpTargets.Make(Setting(SettingsFile, "runtime") ?? CSharpTargets.Dotnet, Setting(SettingsFile, "il2x_compiler") ?? "");
    }

    /// <summary>
    /// The environment variable that decides the runtime of the game in this editor, when
    /// one does (it wins over the menu), or empty.
    /// </summary>
    public static string TargetSetByEnvironment()
    {
        return OS.GetEnvironment("GODOT_IL2X_RUNTIME").Length > 0 ? "GODOT_IL2X_RUNTIME" :
            OS.GetEnvironment("GODOT_IL2X_COMPILER").Length > 0 ? "GODOT_IL2X_COMPILER" : "";
    }

    /// <summary>
    /// Makes a target the one the game is played on, on this computer: the next Play builds
    /// for it. It is written to a file in .godot, which git ignores, so the choice changes
    /// nothing of the project that is shared.
    /// </summary>
    public static bool ChooseGameTarget(string target)
    {
        if (!CSharpTargets.IsKnown(target))
        {
            return false;
        }
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(WorkFolder));
        using FileAccess? file = FileAccess.Open(LocalSettingsFile, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            return false;
        }
        file.StoreString("# The C# runtime the game is played on, as chosen in the editor's GodotIL2X menu on this computer.\n" +
            "# It wins over addons/godot_il2x/godot_il2x.cfg. Remove the file to go back to the project's setting.\n" +
            "runtime = " + CSharpTargets.Runtime(target) + "\n");
        string compiler = CSharpTargets.Compiler(target);
        if (compiler.Length > 0)
        {
            file.StoreString("il2x_compiler = " + compiler + "\n");
        }
        return true;
    }

    /// <summary>
    /// The assembly the .NET runtime loads, as the last build wrote it down, with the time it
    /// was written and a checksum: two builds give two different texts. (The time alone does
    /// not do it: Godot gives it in whole seconds, and a fast computer builds twice in one.)
    /// Empty when nothing was built.
    /// </summary>
    public static string BuiltAssemblyStamp()
    {
        string? relative = Setting(GameSettingsFile, "dotnet_assembly");
        if (relative == null)
        {
            return "";
        }
        string path = Resolve(ProjectSettings.GlobalizePath(AddonFolder + "bin"), relative);
        return FileAccess.FileExists(path) ? path + "|" + FileAccess.GetModifiedTime(path) + "|" + FileAccess.GetMd5(path) : "";
    }

    /// <summary>The .NET version the assembly of the last build is made for.</summary>
    public static string BuiltVersion() => Setting(GameSettingsFile, "dotnet_version") ?? "";

    /// <summary>
    /// True when the loader of the addon (GodotIL2X.Loader.dll) is another one than this editor
    /// runs. .NET keeps the loader it started with for as long as the editor runs (the editor
    /// runs a copy of the file, so a build can write a new one), and only a restart takes the
    /// new one. A game that is played takes the new one at once.
    /// </summary>
    public static bool LoaderChanged()
    {
        string mark = OS.GetEnvironment(LoaderMark);
        int bar = mark.IndexOf('|');
        if (bar < 0 || mark.Substring(0, bar) != OS.GetProcessId().ToString())
        {
            // The editor is not on .NET, or the mark is the one of the program that started this one.
            return false;
        }
        string running = mark.Substring(bar + 1).Replace('\\', '/');
        string built = ProjectSettings.GlobalizePath(LoaderFile);
        if (!FileAccess.FileExists(running) || !FileAccess.FileExists(built))
        {
            return false;
        }
        byte[] a = FileAccess.GetFileAsBytes(running);
        byte[] b = FileAccess.GetFileAsBytes(built);
        return !a.AsSpan().SequenceEqual(b);
    }

    /// <summary>A path that is relative to a folder (or absolute), without ".." in it.</summary>
    private static string Resolve(string folder, string relative)
    {
        relative = relative.Replace('\\', '/');
        if (relative.StartsWith("/", StringComparison.Ordinal) || (relative.Length > 1 && relative[1] == ':'))
        {
            return relative;
        }
        var parts = new List<string>(folder.Replace('\\', '/').Split('/'));
        string[] more = relative.Split('/');
        for (int i = 0; i < more.Length; i++)
        {
            if (more[i] == "..")
            {
                if (parts.Count > 1)
                {
                    parts.RemoveAt(parts.Count - 1);
                }
            }
            else if (more[i].Length > 0 && more[i] != ".")
            {
                parts.Add(more[i]);
            }
        }
        return string.Join("/", parts);
    }

    private static string FileName(string path)
    {
        int slash = path.LastIndexOf('/');
        return slash < 0 ? path : path.Substring(slash + 1);
    }

    /// <summary>Builds for the target the game is played on. See <see cref="Build(string, bool, string)"/>.</summary>
    public static bool Run() => Build(GameTarget(), false, CSharpDotnet.Version());

    /// <summary>
    /// Builds for a target and a .NET version, whatever version the project file names: the
    /// builds read an environment variable that wins over it.
    /// </summary>
    public static bool Build(string target, bool forExport, string version)
    {
        string before = OS.GetEnvironment(CSharpDotnet.Variable);
        bool other = version.Length > 0 && version != CSharpDotnet.Version();
        if (other)
        {
            OS.SetEnvironment(CSharpDotnet.Variable, version);
        }
        bool succeeded = Build(target, forExport);
        if (other && before.Length > 0)
        {
            OS.SetEnvironment(CSharpDotnet.Variable, before);
        }
        else if (other)
        {
            OS.UnsetEnvironment(CSharpDotnet.Variable);
        }
        return succeeded;
    }

    /// <summary>
    /// Builds the C# of the project for a target, and blocks until that is done.
    /// .NET: the C# project in Debug (in Release for an export). .NET Self-Contained: the same
    /// in Release, with .NET next to it. .NET AOT and IL2X: the
    /// publish, which builds the C# project in Release and compiles it to the game library of
    /// the target; it is left out when the source files are those the library was made of, so
    /// going back to a target that is built costs nothing. The editor runs C# on .NET whatever
    /// the game runs on, so for Play the build for .NET comes first with every target.
    /// Returns true when the game can run; otherwise <see cref="Errors"/> says why not.
    /// </summary>
    private static bool Build(string target, bool forExport)
    {
        s_errors.Clear();
        s_output = "";
        s_seconds = 0;
        s_upToDate = false;
        string? project = FindProject();
        if (project == null)
        {
            return false;
        }
        if (!CSharpTargets.IsKnown(target))
        {
            Fail("The C# runtime \"" + target + "\" cannot be built on this system. It is one of: " + string.Join(", ", CSharpTargets.All()) +
                " (the settings runtime and il2x_compiler of " + SettingsFile + ", or the GodotIL2X menu of the editor).");
            return false;
        }
        string version = CSharpDotnet.Version();
        CSharpTargets.Missing(target);
        string noSdk = CSharpDotnet.Sdk().Length > 0 ? CSharpDotnet.MissingSdk(version) : "";
        if (noSdk.Length > 0)
        {
            Fail("The C# is to be made for .NET " + version + ": " + noSdk + ". The version is the TargetFramework of " + FileName(project) +
                ", which the GodotIL2X menu of the editor changes; an export preset may name another.");
            return false;
        }
        ulong start = Time.GetTicksMsec();
        bool succeeded;
        if (target == CSharpTargets.Dotnet)
        {
            succeeded = BuildForDotnet(project, forExport);
        }
        else
        {
            string sources = SourcesText() + " net" + version;
            succeeded = (forExport || BuildForEditor(project, sources)) && Publish(target, project, sources);
        }
        s_seconds = (Time.GetTicksMsec() - start) / 1000.0;
        if (succeeded)
        {
            ulong tenths = (Time.GetTicksMsec() - start + 50) / 100;
            string seconds = (tenths / 10) + "." + (tenths % 10) + " s";
            GD.Print("C#: ", CSharpTargets.Title(target), target == CSharpTargets.Dotnet || target == CSharpTargets.SelfContained || target == CSharpTargets.NativeAot ? " (" + version + ")" : "", s_upToDate ? " is built already (checked in " + seconds + ")" : " built in " + seconds);
        }
        return succeeded;
    }

    private static bool BuildForDotnet(string project, bool forExport)
    {
        string configuration = forExport ? "Release" : "Debug";
        GD.Print("C#: dotnet build ", FileName(project), " (", configuration, ")");
        var arguments = new List<string> { "build", project, "-c", configuration, "-nologo", "-v:m", "-clp:NoSummary" };
        if (forExport)
        {
            // The editor goes on with the assembly it has.
            arguments.Add("-p:GodotIL2XExport=true");
        }
        return Execute("dotnet", arguments.ToArray(), "dotnet build");
    }

    /// <summary>
    /// The build the editor itself runs, before a publish for another runtime: with it the
    /// editor knows the new classes, and an error of the C# compiler is found in seconds.
    /// Left out when the assembly that is there was made of these sources.
    /// </summary>
    private static bool BuildForEditor(string project, string sources)
    {
        string stampFile = ProjectSettings.GlobalizePath(EditorBuildStamp);
        string built = BuiltAssemblyStamp();
        if (built.Length > 0 && FileAccess.FileExists(stampFile) && FileAccess.GetFileAsString(stampFile) == sources + "\n" + built)
        {
            return true;
        }
        if (!BuildForDotnet(project, false))
        {
            return false;
        }
        using FileAccess? file = FileAccess.Open(stampFile, FileAccess.ModeFlags.Write);
        file?.StoreString(sources + "\n" + BuiltAssemblyStamp());
        return true;
    }

    /// <summary>
    /// The game with .NET next to it, in the folder the native library starts it from and an
    /// export takes it from. Left out when the folder was made of these sources, with this SDK
    /// (which brings the .NET that is put there).
    /// </summary>
    private static bool BuildSelfContained(string project, string sources)
    {
        string version = CSharpDotnet.Version();
        string folder = ProjectSettings.GlobalizePath(CSharpTargets.SelfContainedFolder(version));
        string stampFile = folder.Substring(0, folder.LastIndexOf('/')) + "/built.txt";
        string made = sources + " sdk" + CSharpDotnet.Sdk();
        string name = FileName(project);
        name = name.Substring(0, name.Length - ".csproj".Length);
        if (FileAccess.FileExists(folder + "/" + name + ".dll") && FileAccess.FileExists(stampFile) && FileAccess.GetFileAsString(stampFile).Trim() == made)
        {
            s_upToDate = true;
            return true;
        }
        GD.Print("C#: dotnet build ", FileName(project), " (Release, self-contained). The first time it gets the .NET runtime as a package.");
        if (!Execute("dotnet", new[] { "build", project, "-c", "Release", "-p:GodotIL2XSelfContained=true", "-nologo", "-v:m", "-clp:NoSummary" }, "the self-contained build"))
        {
            return false;
        }
        using FileAccess? file = FileAccess.Open(stampFile, FileAccess.ModeFlags.Write);
        file?.StoreString(made);
        return true;
    }

    private static bool Publish(string target, string project, string sources)
    {
        if (target == CSharpTargets.SelfContained)
        {
            return BuildSelfContained(project, sources);
        }
        bool il2x = CSharpTargets.Runtime(target) == CSharpTargets.Il2x;
        string compiler = CSharpTargets.Compiler(target);
        string library = ProjectSettings.GlobalizePath(CSharpTargets.GameLibrary(target));
        string folder = library.Substring(0, library.LastIndexOf('/'));
        string stampFile = folder + "/built.txt";
        CSharpIl2x? compilerPlace = il2x ? CSharpIl2x.Find() : null;
        string il2xPath = compilerPlace != null ? compilerPlace.Program : "";

        // What the game library is made of: which source files there are, and for IL2X which compiler.
        // (.NET AOT comes with the SDK, so another SDK makes another library.)
        string made = il2x ? sources : sources + " sdk" + CSharpDotnet.Sdk();
        if (il2x && il2xPath.Length > 0 && FileAccess.FileExists(il2xPath))
        {
            made += " " + FileAccess.GetModifiedTime(il2xPath) + " " + il2xPath;
        }
        string stamp = FileAccess.FileExists(stampFile) ? FileAccess.GetFileAsString(stampFile).Trim() : "";
        // The note of a publish in a terminal (publish.ps1) says only the .NET version. The library is
        // taken when it is newer than every source file. (A file time is in whole seconds: the same
        // second is not newer.)
        bool fromTerminal = stamp == "terminal net" + CSharpDotnet.Version();
        if (FileAccess.FileExists(library) && (stamp == made || (fromTerminal && NewestSource() < FileAccess.GetModifiedTime(library))))
        {
            if (fromTerminal)
            {
                using FileAccess? note = FileAccess.Open(stampFile, FileAccess.ModeFlags.Write);
                note?.StoreString(made);
            }
            s_upToDate = true;
            return true;
        }

        string name = FileName(project);
        name = name.Substring(0, name.Length - ".csproj".Length);
        string work = ProjectSettings.GlobalizePath(WorkFolder);
        string[] built;
        if (il2x)
        {
            if (compilerPlace == null || !compilerPlace.Check())
            {
                Fail("The game is to run on " + CSharpTargets.Title(target) + ". " + (compilerPlace != null ? compilerPlace.Help.Replace("\n\n", " ").Replace("\n", ", then ") : ""));
                return false;
            }
            string output = work + "il2x/" + compiler;
            GD.Print("C#: il2x publish ", FileName(project), " (", compiler, "). The first time takes minutes; the editor waits.");
            // --strict: a place IL2X cannot compile is an error here, not an exception when the game runs.
            if (!ExecuteForCode(il2xPath, new[] { "publish", project, "--output-type", "library", "--compiler", compiler, "--strict", "-o", output }, "the publish with IL2X"))
            {
                return false;
            }
            // IL2X warns of a compiler with a known bug that its code can meet, and goes on.
            string[] lines = s_output.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("warning: ", StringComparison.Ordinal))
                {
                    GD.Print("C#: IL2X says: ", lines[i]);
                }
            }
            string binaries = compiler == "llvm" ? output + "/llvm/bin/" : output + "/c/bin/" + compiler + "/";
            built = new[] { binaries + name + ".dll", binaries + "lib" + name + ".so", binaries + name + ".so", binaries + "lib" + name + ".dylib", binaries + name + ".dylib" };
        }
        else
        {
            GD.Print("C#: dotnet publish ", FileName(project), " (.NET AOT). The first time takes a minute; the editor waits.");
            bool published = ExecuteForCode("dotnet", new[] { "publish", project, "-c", "Release", "-p:GodotIL2XNativeAot=true", "-nologo", "-v:m", "-clp:NoSummary" }, "the publish with .NET AOT");
            if (!published)
            {
                return false;
            }
            string binaries = work + "nativeaot/publish/";
            built = new[] { binaries + name + ".dll", binaries + "lib" + name + ".so", binaries + name + ".so", binaries + "lib" + name + ".dylib", binaries + name + ".dylib" };
        }

        string? from = null;
        for (int i = 0; i < built.Length && from == null; i++)
        {
            if (FileAccess.FileExists(built[i]))
            {
                from = built[i];
            }
        }
        if (from == null)
        {
            Fail("The publish for " + CSharpTargets.Title(target) + " did not write the game library: " + built[0]);
            return false;
        }
        // Where the native library of the addon looks for it, and an export takes it from.
        DirAccess.MakeDirRecursiveAbsolute(folder);
        Error copied = DirAccess.CopyAbsolute(from, library);
        if (copied != Error.Ok)
        {
            Fail("The game library could not be copied to " + library + " (" + copied + ").");
            return false;
        }
        using FileAccess? file = FileAccess.Open(stampFile, FileAccess.ModeFlags.Write);
        file?.StoreString(made);
        return true;
    }

    /// <summary>Execute for a build that ends in a C compiler or a linker: with the PATH that needs (<see cref="CSharpTargets.BuildPath"/>).</summary>
    private static bool ExecuteForCode(string program, string[] arguments, string what)
    {
        string path = CSharpTargets.BuildPath(out string clang);
        if (path.Length == 0)
        {
            return Execute(program, arguments, what);
        }
        // IL2X takes the newest clang of the PATH, and one that is named before that.
        const string Named = "IL2X_CLANG";
        bool name = clang.Length > 0 && OS.GetEnvironment(Named).Length == 0;
        string before = OS.GetEnvironment("PATH");
        OS.SetEnvironment("PATH", path);
        if (name)
        {
            OS.SetEnvironment(Named, clang);
        }
        bool succeeded = Execute(program, arguments, what);
        OS.SetEnvironment("PATH", before);
        if (name)
        {
            OS.UnsetEnvironment(Named);
        }
        return succeeded;
    }

    /// <summary>The C# project of the game (<c>res://MyGame.csproj</c>), or null when there is not exactly one.</summary>
    public static string? ProjectFile()
    {
        string? found = null;
        string[] files = DirAccess.GetFilesAt("res://");
        for (int i = 0; i < files.Length; i++)
        {
            if (files[i].EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                if (found != null)
                {
                    return null;
                }
                found = "res://" + files[i];
            }
        }
        return found;
    }

    private static string? FindProject()
    {
        string? found = null;
        string[] files = DirAccess.GetFilesAt("res://");
        for (int i = 0; i < files.Length; i++)
        {
            if (files[i].EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                if (found != null)
                {
                    Fail("The project folder has more than one .csproj file (" + found + ", " + files[i] + "). The game is one C# project.");
                    return null;
                }
                found = files[i];
            }
        }
        if (found == null)
        {
            Fail("The project folder has no .csproj file. The README of the addon says how to make one.");
            return null;
        }
        return ProjectSettings.GlobalizePath("res://" + found);
    }

    /// <summary>
    /// What a game library is made of, as one short text: a hash of the paths of the source
    /// files and of what is in them, and the API the bindings are written from. So a file that
    /// is changed and changed back, or checked out again, costs no publish.
    /// </summary>
    private static string SourcesText()
    {
        var files = new List<string>();
        Sources("res://", 0, files);
        files.Sort(string.CompareOrdinal);
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < files.Count; i++)
        {
            text.Append(files[i]).Append(' ').Append(FileAccess.GetMd5(files[i])).Append('\n');
        }
        text.Append(FileAccess.FileExists(ApiFile) ? FileAccess.GetModifiedTime(ApiFile) : 0);
        // FNV-1a over the list.
        ulong hash = 14695981039346656037;
        for (int i = 0; i < text.Length; i++)
        {
            hash = unchecked((hash ^ text[i]) * 1099511628211);
        }
        return files.Count + " " + hash;
    }

    private static ulong NewestSource()
    {
        var files = new List<string>();
        Sources("res://", 0, files);
        ulong newest = 0;
        for (int i = 0; i < files.Count; i++)
        {
            newest = Math.Max(newest, FileAccess.GetModifiedTime(files[i]));
        }
        return newest;
    }

    /// <summary>The files a build reads, below a folder of the project.</summary>
    private static void Sources(string folder, int depth, List<string> found)
    {
        string[] files = DirAccess.GetFilesAt(folder);
        for (int i = 0; i < files.Length; i++)
        {
            string name = files[i];
            if (name.EndsWith(".cs", StringComparison.Ordinal) || name.EndsWith(".csproj", StringComparison.Ordinal) ||
                name.EndsWith(".props", StringComparison.Ordinal) || name.EndsWith(".targets", StringComparison.Ordinal) || name == "global.json")
            {
                found.Add(folder + name);
            }
        }
        if (depth > 32)
        {
            return;
        }
        string[] folders = DirAccess.GetDirectoriesAt(folder);
        for (int i = 0; i < folders.Length; i++)
        {
            string name = folders[i];
            // What a build writes, and what Godot keeps for itself.
            if (name.StartsWith(".", StringComparison.Ordinal) || name == "bin" || name == "obj" || name == "export")
            {
                continue;
            }
            Sources(folder + name + "/", depth + 1, found);
        }
    }

    private static bool Execute(string program, string[] arguments, string what)
    {
        CSharpTargets.PutDotnetOnPath();
        using var output = new Godot.Collections.Array();
        int exitCode = OS.Execute(program, arguments, output, true);
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < output.Count; i++)
        {
            text.Append(output[i].AsString());
        }
        s_output = text.ToString();
        if (exitCode == -1)
        {
            Fail("\"" + program + "\" could not be started for " + what + ". Is it installed, and on the PATH of the editor?");
            return false;
        }
        ReadErrors(s_output);
        if (exitCode == 0)
        {
            s_errors.Clear();
            return true;
        }
        if (s_errors.Count == 0)
        {
            // Nothing that looks like a compiler's error: the last lines say what happened.
            string[] lines = s_output.Replace("\r", "").Split('\n');
            var last = new List<string>();
            for (int i = lines.Length - 1; i >= 0 && last.Count < 8; i--)
            {
                if (lines[i].Trim().Length > 0)
                {
                    last.Insert(0, lines[i].Trim());
                }
            }
            for (int i = 0; i < last.Count; i++)
            {
                Fail(last[i]);
            }
            Fail(what + " failed (exit code " + exitCode + ").");
        }
        return false;
    }

    private static void Fail(string text)
    {
        var error = new CSharpBuildError();
        error.Text = text;
        s_errors.Add(error);
    }

    /// <summary>
    /// Finds the errors in what a build printed. A compiler of .NET writes
    /// <c>path(line,column): error CS0000: text [project]</c>; other lines with "error" are kept as they are.
    /// </summary>
    internal static void ReadErrors(string output)
    {
        var seen = new HashSet<string>();
        string[] lines = output.Replace("\r", "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            int marker = line.IndexOf(": error ", StringComparison.Ordinal);
            if (marker < 0)
            {
                if (line.StartsWith("error", StringComparison.OrdinalIgnoreCase) && seen.Add(line))
                {
                    Fail(line);
                }
                continue;
            }
            // Without the project in brackets at the end.
            if (line.EndsWith("]", StringComparison.Ordinal))
            {
                int bracket = line.LastIndexOf(" [", StringComparison.Ordinal);
                if (bracket > marker)
                {
                    line = line.Substring(0, bracket);
                }
            }
            if (!seen.Add(line))
            {
                continue;
            }
            var error = new CSharpBuildError();
            string location = line.Substring(0, marker);
            string message = line.Substring(marker + 2);
            string file = location;
            if (location.EndsWith(")", StringComparison.Ordinal))
            {
                int open = location.LastIndexOf('(');
                if (open > 0)
                {
                    file = location.Substring(0, open);
                    string[] numbers = location.Substring(open + 1, location.Length - open - 2).Split(',');
                    if (numbers.Length > 0)
                    {
                        int.TryParse(numbers[0], out error.Line);
                    }
                    if (numbers.Length > 1)
                    {
                        int.TryParse(numbers[1], out error.Column);
                    }
                }
            }
            string local = file.IndexOf(':') == 1 || file.StartsWith("/", StringComparison.Ordinal) ? ProjectSettings.LocalizePath(file.Replace('\\', '/')) : file;
            error.File = local;
            error.Text = error.Line > 0 ? local + "(" + error.Line + "," + error.Column + "): " + message : local + ": " + message;
            s_errors.Add(error);
        }
    }

    /// <summary>The value of a key in a "key = value" file of the addon, or null.</summary>
    private static string? Setting(string file, string key)
    {
        if (!FileAccess.FileExists(file))
        {
            return null;
        }
        string[] lines = FileAccess.GetFileAsString(file).Replace("\r", "").Split('\n');
        string? value = null;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line[0] == ';' || line[0] == '#')
            {
                continue;
            }
            int equals = line.IndexOf('=');
            if (equals > 0 && line.Substring(0, equals).Trim() == key)
            {
                value = line.Substring(equals + 1).Trim();
            }
        }
        return value;
    }
}

/// <summary>
/// The C# build in the editor. Pressing Play builds first, and does not start the game when
/// the build fails; the entry "C#: Build" of the menu Project > Tools builds without playing.
/// The errors are listed in the panel "C# Build" at the bottom, and a double click opens the
/// file at the line. After a build the editor loads the new C# code (see <see cref="TakeBuild"/>).
///
/// The editor makes one instance by itself, as of every C# class that derives from EditorPlugin.
/// </summary>
[Tool]
public partial class CSharpBuildPlugin : EditorPlugin
{
    /// <summary>The entry of the menu Project > Tools.</summary>
    public const string MenuText = "C#: Build";

    /// <summary>The title of the panel at the bottom of the editor.</summary>
    public const string PanelTitle = "C# Build";

    private const string ExtensionFile = "godot_il2x.gdextension";

    // The entries of the menu after the targets.
    private const int BuildEntry = 100;
    private const int Il2xPathEntry = 101;
    private const int Il2xFromEntry = 102;
    private const int VersionEntry = 103;

    private VBoxContainer? _panel;
    private Label? _summary;
    private ItemList? _list;
    private MenuButton? _menu;
    // The menu in the menu, with the .NET versions. The menu owns it.
    private PopupMenu? _versions;
    private FileDialog? _il2xDialog;
    private AcceptDialog? _il2xMessage;
    private string[] _menuTargets = System.Array.Empty<string>();
    // The assembly the C# code of the editor was loaded from, as CSharpBuild.BuiltAssemblyStamp gives it.
    private string _loaded = "";
    private CSharpExportPlugin? _export;

    public override void _EnterTree()
    {
        _loaded = CSharpBuild.BuiltAssemblyStamp();
        AddToolMenuItem(MenuText, Callable.From(BuildFromMenu));
        _export = new CSharpExportPlugin();
        AddExportPlugin(_export);

        _panel = new VBoxContainer();
        _panel.Name = "CSharpBuildPanel";
        _panel.CustomMinimumSize = new Vector2(0, 160);
        _summary = new Label();
        _summary.Text = "No C# build yet in this session.";
        _panel.AddChild(_summary);
        _list = new ItemList();
        _list.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _list.ItemActivated += OpenError;
        _panel.AddChild(_list);
        AddControlToBottomPanel(_panel, PanelTitle);

        EditorSettings settings = EditorInterface.GetEditorSettings();
        if (!settings.HasSetting(CSharpBuild.Il2xPathSetting))
        {
            settings.SetSetting(CSharpBuild.Il2xPathSetting, "");
        }
        settings.SetInitialValue(CSharpBuild.Il2xPathSetting, "", false);
        using var info = new Godot.Collections.Dictionary();
        info["name"] = CSharpBuild.Il2xPathSetting;
        info["type"] = (int)Variant.Type.String;
        info["hint"] = (int)PropertyHint.GlobalFile;
        info["hint_string"] = OS.GetName() == "Windows" ? "*.exe,*" : "*";
        settings.AddPropertyInfo(info);

        // The menu, in the bar at the top of the editor, next to the buttons that play the game.
        _menu = new MenuButton();
        _menu.Name = "GodotIL2XMenu";
        _menu.Flat = false;
        _menu.TooltipText = "GodotIL2X: the C# runtime the game is played on, and the C# build.";
        PopupMenu popup = _menu.GetPopup();
        popup.AboutToPopup += FillMenu;
        popup.IdPressed += MenuChosen;
        _versions = new PopupMenu();
        _versions.Name = "DotnetVersions";
        _versions.IdPressed += VersionChosen;
        AddControlToContainer(CustomControlContainer.Toolbar, _menu);
        // In front of the play buttons, where a person looks before pressing Play.
        Node bar = _menu.GetParent();
        for (int i = 0; i < bar.GetChildCount(); i++)
        {
            if (bar.GetChild(i).GetClass() == "EditorRunBar")
            {
                bar.MoveChild(_menu, i);
                break;
            }
        }
        ShowTarget();
    }

    public override void _ExitTree()
    {
        RemoveToolMenuItem(MenuText);
        if (_export != null)
        {
            RemoveExportPlugin(_export);
            _export = null;
        }
        if (_menu != null)
        {
            RemoveControlFromContainer(CustomControlContainer.Toolbar, _menu);
            if (_versions != null && _versions.GetParent() == null)
            {
                _versions.QueueFree();
            }
            _versions = null;
            _menu.QueueFree();
            _menu = null;
        }
        if (_il2xDialog != null)
        {
            _il2xDialog.QueueFree();
            _il2xDialog = null;
        }
        if (_il2xMessage != null)
        {
            _il2xMessage.QueueFree();
            _il2xMessage = null;
        }
        if (_panel != null)
        {
            RemoveControlFromBottomPanel(_panel);
            _panel.QueueFree();
            _panel = null;
            _list = null;
            _summary = null;
        }
    }

    /// <summary>Godot asks before it plays the game: false stops it.</summary>
    public override bool _Build() => BuildNow();

    public override void _Notification(int what)
    {
        // Built somewhere else (a terminal, an IDE) while the editor was in the background.
        if (what == (int)NotificationApplicationFocusIn && IsInsideTree())
        {
            TakeBuild();
        }
    }

    private void BuildFromMenu()
    {
        BuildNow();
    }

    /// <summary>The .NET version the C# is made for: "10", "11".</summary>
    [Export]
    public string DotnetVersion() => CSharpDotnet.Version();

    /// <summary>
    /// Makes the C# of the project for another .NET version, as the menu does: it is written
    /// into the project file. False for a version that is not offered, when the environment
    /// variable decides, and when the project file names no version in the usual way.
    /// </summary>
    [Export]
    public bool ChooseDotnetVersion(string version)
    {
        if (OS.GetEnvironment(CSharpDotnet.Variable).Length > 0 || !CSharpDotnet.Choose(version))
        {
            return false;
        }
        ShowTarget();
        return true;
    }

    /// <summary>What the game is played on: dotnet, dotnet-selfcontained, nativeaot, il2x-msvc, il2x-clang, il2x-llvm or il2x-gcc.</summary>
    [Export]
    public string GameTarget() => CSharpBuild.GameTarget();

    /// <summary>
    /// Makes a target the one the next Play builds for and starts, as the menu does. False for
    /// a name this system does not build, and when an environment variable decides.
    /// </summary>
    [Export]
    public bool ChooseTarget(string target)
    {
        if (CSharpBuild.TargetSetByEnvironment().Length > 0 || !CSharpBuild.ChooseGameTarget(target))
        {
            return false;
        }
        ShowTarget();
        return true;
    }

    /// <summary>
    /// The targets of this system as the menu lists them, one line each:
    /// <c>name|title|why it cannot be built here now</c> (the last part empty when it can).
    /// </summary>
    [Export]
    public string[] TargetLines()
    {
        string[] targets = CSharpTargets.All();
        var lines = new string[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            lines[i] = targets[i] + "|" + CSharpTargets.Title(targets[i]) + "|" + CSharpTargets.Missing(targets[i]);
        }
        return lines;
    }

    /// <summary>What the menu's button says: the target the game is played on.</summary>
    [Export]
    public string MenuButtonText() => _menu != null ? _menu.Text : "";

    /// <summary>The entries of the menu as it would open now, one line each, for the tests.</summary>
    [Export]
    public string[] MenuLines()
    {
        if (_menu == null)
        {
            return System.Array.Empty<string>();
        }
        FillMenu();
        var lines = new List<string>();
        AddLines(_menu.GetPopup(), "", lines);
        return lines.ToArray();
    }

    private static void AddLines(PopupMenu popup, string indent, List<string> lines)
    {
        for (int i = 0; i < popup.ItemCount; i++)
        {
            lines.Add(indent + (popup.IsItemSeparator(i) ? "-- " : popup.IsItemChecked(i) ? "(x) " : popup.IsItemRadioCheckable(i) ? "( ) " : "") +
                popup.GetItemText(i) + (popup.IsItemDisabled(i) && !popup.IsItemSeparator(i) ? " [disabled]" : ""));
            if (popup.GetItemSubmenuNode(i) is PopupMenu inner)
            {
                AddLines(inner, indent + "    ", lines);
            }
        }
    }

    private void ShowTarget()
    {
        if (_menu != null)
        {
            // IL2X has its own library, so the .NET version is not what a person chose it for.
            string target = CSharpBuild.GameTarget();
            _menu.Text = "GodotIL2X: " + CSharpTargets.Title(target) + (CSharpTargets.Runtime(target) == CSharpTargets.Il2x ? "" : " (" + CSharpDotnet.Version() + ")");
        }
    }

    private void FillMenu()
    {
        if (_menu == null)
        {
            return;
        }
        PopupMenu popup = _menu.GetPopup();
        popup.Clear();
        string version = CSharpDotnet.Version();
        string current = CSharpBuild.GameTarget();
        string environment = CSharpBuild.TargetSetByEnvironment();
        popup.AddSeparator(environment.Length > 0 ? "Play the game on (set by " + environment + ")" : "Play the game on");
        _menuTargets = CSharpTargets.All();
        for (int i = 0; i < _menuTargets.Length; i++)
        {
            string target = _menuTargets[i];
            string missing = CSharpTargets.Missing(target);
            popup.AddRadioCheckItem(missing.Length > 0 ? CSharpTargets.Title(target) + "  (" + missing + ")" : CSharpTargets.Title(target), i);
            int index = popup.GetItemIndex(i);
            popup.SetItemChecked(index, target == current);
            // The current one stays as it is: it shows what Play will try, and why that fails.
            popup.SetItemDisabled(index, target != current && (missing.Length > 0 || environment.Length > 0));
            popup.SetItemTooltip(index, missing.Length > 0 ? "Not possible on this computer now: " + missing + "." :
                target == CSharpTargets.Dotnet ? "The game runs on .NET " + version + ", hosted inside Godot. The fastest build. An exported game needs .NET " + version + " installed on the player's computer." :
                target == CSharpTargets.SelfContained ? "The same, with .NET " + version + " itself in the game's folder: an exported game is about 80 MB larger, and needs no .NET installed." :
                target == CSharpTargets.NativeAot ? "The game's C# is compiled to a native library by .NET's own ahead-of-time compiler. No .NET is needed to run it." :
                "The game's C# is compiled to a native library by IL2X, through " + (CSharpTargets.Compiler(target) == "llvm" ? "LLVM" : "the C compiler " + CSharpTargets.Compiler(target)) + ". No .NET is needed to run it.");
        }
        popup.AddSeparator();
        if (_versions != null)
        {
            FillVersions(_versions, version, current);
            popup.AddSubmenuNodeItem(".NET Version: " + (version.Length > 0 ? version : "?"), _versions, VersionEntry);
            popup.SetItemTooltip(popup.GetItemIndex(VersionEntry), "The .NET the C# code is made for: what it may use, and what runs it.");
        }
        popup.AddItem("Build", BuildEntry);
        popup.SetItemTooltip(popup.GetItemIndex(BuildEntry), "Builds the C# for " + CSharpTargets.Title(current) + " now. Play does it by itself.");
        // Which IL2X is used and where it is known from, or what is wrong with it.
        CSharpIl2x il2x = CSharpIl2x.Find();
        bool usable = il2x.Check();
        popup.AddSeparator(usable ? "IL2X: " + CSharpIl2x.Short(il2x.Program) : "IL2X: " + il2x.Problem);
        if (usable)
        {
            popup.AddItem("Found through " + il2x.From, Il2xFromEntry);
            popup.SetItemDisabled(popup.GetItemIndex(Il2xFromEntry), true);
        }
        popup.AddItem("Set the IL2X Path...", Il2xPathEntry);
        bool named = OS.GetEnvironment("IL2X").Length > 0;
        popup.SetItemDisabled(popup.GetItemIndex(Il2xPathEntry), named);
        popup.SetItemTooltip(popup.GetItemIndex(Il2xPathEntry), named ? "The environment variable IL2X names the compiler now, and wins over the editor's settings." :
            "Pick " + CSharpIl2x.FileName + " or the folder of IL2X. Kept in the editor's settings, not in the project." + (usable ? "" : "\n" + il2x.Help));
    }

    /// <summary>The menu in the menu: the .NET versions, with what keeps one from being chosen.</summary>
    private static void FillVersions(PopupMenu popup, string current, string target)
    {
        popup.Clear();
        bool byEnvironment = OS.GetEnvironment(CSharpDotnet.Variable).Length > 0;
        bool named = CSharpDotnet.ProjectVersion().Length > 0;
        popup.AddSeparator(byEnvironment ? "Set by " + CSharpDotnet.Variable : !named ? "The .csproj names no single <TargetFramework>net10.0</TargetFramework>" : "Make the C# for (kept in the .csproj)");
        for (int i = 0; i < CSharpDotnet.Versions.Length; i++)
        {
            string version = CSharpDotnet.Versions[i];
            // What keeps every target of that version from being built, or this editor from loading it.
            string missing = CSharpTargets.Missing(CSharpTargets.SelfContained, version);
            if (missing.Length == 0 && CSharpDotnet.EditorIsOlderThan(version))
            {
                missing = "restart the editor first: it runs on .NET " + System.Environment.Version.Major;
            }
            popup.AddRadioCheckItem(".NET " + version + (missing.Length > 0 ? "  (" + missing + ")" : ""), i);
            popup.SetItemChecked(i + 1, version == current);
            popup.SetItemDisabled(i + 1, version != current && (missing.Length > 0 || byEnvironment || !named));
            popup.SetItemTooltip(i + 1, "The code may use the classes of .NET " + version + " and its C#. .NET runs the game on .NET " + version +
                "; .NET Self-Contained and .NET AOT bring it along.");
        }
        if (current.Length > 0 && Array.IndexOf(CSharpDotnet.Versions, current) < 0)
        {
            string missing = CSharpTargets.Missing(CSharpTargets.SelfContained, current);
            popup.AddRadioCheckItem(".NET " + current + "  (" + (missing.Length > 0 ? missing : "not tested with GodotIL2X") + ")", CSharpDotnet.Versions.Length);
            popup.SetItemChecked(popup.ItemCount - 1, true);
        }
        popup.AddSeparator(CSharpTargets.Runtime(target) == CSharpTargets.Il2x
            ? "IL2X runs the game on its own library, that of .NET 10" : "This editor runs on .NET " + System.Environment.Version.Major);
    }

    private void VersionChosen(long id)
    {
        if (id < 0 || id >= CSharpDotnet.Versions.Length || CSharpDotnet.Versions[(int)id] == CSharpDotnet.Version())
        {
            return;
        }
        string version = CSharpDotnet.Versions[(int)id];
        if (ChooseDotnetVersion(version))
        {
            GD.Print("C#: the code is made for .NET ", version, " from now on (written into the .csproj, for everybody who works on the project). The next Play builds for it.");
        }
    }

    private void MenuChosen(long id)
    {
        if (id == BuildEntry)
        {
            BuildNow();
        }
        else if (id == Il2xPathEntry)
        {
            AskIl2xPath();
        }
        else if (id >= 0 && id < _menuTargets.Length)
        {
            if (ChooseTarget(_menuTargets[(int)id]))
            {
                GD.Print("C#: the game is played on ", CSharpTargets.Title(_menuTargets[(int)id]), " from now on. The next Play builds for it.");
            }
        }
    }

    private void AskIl2xPath()
    {
        string file = CSharpIl2x.FileName;
        if (_il2xDialog == null)
        {
            _il2xDialog = new FileDialog();
            _il2xDialog.Name = "GodotIL2XPathDialog";
            _il2xDialog.Access = FileDialog.AccessEnum.Filesystem;
            // A file or a folder. (Setting the mode writes a title of Godot's own.)
            _il2xDialog.FileMode = FileDialog.FileModeEnum.OpenAny;
            _il2xDialog.Title = "Pick " + file + ", or the folder of IL2X";
            _il2xDialog.AddFilter(file, "The IL2X compiler");
            _il2xDialog.FileSelected += TakePickedIl2x;
            _il2xDialog.DirSelected += TakePickedIl2x;
            EditorInterface.GetBaseControl().AddChild(_il2xDialog);
        }
        CSharpIl2x current = CSharpIl2x.Find();
        if (current.Program.Length > 0)
        {
            _il2xDialog.CurrentPath = current.Program;
        }
        else if (DirAccess.DirExistsAbsolute(current.Folder))
        {
            _il2xDialog.CurrentDir = current.Folder;
        }
        _il2xDialog.PopupCenteredRatio(0.5f);
    }

    private void TakePickedIl2x(string place)
    {
        string problem = PickIl2x(place);
        if (problem.Length == 0)
        {
            GD.Print("C#: IL2X is ", CSharpIl2x.Find().Program, " from now on.");
            return;
        }
        if (_il2xMessage == null)
        {
            _il2xMessage = new AcceptDialog();
            _il2xMessage.Name = "GodotIL2XPathMessage";
            _il2xMessage.Title = "The IL2X path";
            _il2xMessage.DialogAutowrap = true;
            EditorInterface.GetBaseControl().AddChild(_il2xMessage);
        }
        _il2xMessage.DialogText = problem;
        _il2xMessage.PopupCentered(new Vector2I(640, 220));
    }

    /// <summary>The IL2X compiler that is used now, or empty when there is none that can be.</summary>
    [Export]
    public string Il2xProgram()
    {
        CSharpIl2x il2x = CSharpIl2x.Find();
        return il2x.Check() ? il2x.Program : "";
    }

    /// <summary>
    /// Takes what was picked in the window "Set the IL2X Path...": the program, its folder or
    /// the folder of IL2X. Empty when the compiler was found there and can be used, which is
    /// then the one that is set; else what is wrong, and nothing is set.
    /// </summary>
    [Export]
    public string PickIl2x(string place)
    {
        CSharpIl2x picked = CSharpIl2x.At(place, "what you picked");
        if (!picked.Check())
        {
            return picked.Help;
        }
        SetIl2xPath(picked.Program);
        return "";
    }

    /// <summary>Sets the place of the IL2X compiler on this computer: an editor setting. Empty: look for it.</summary>
    [Export]
    public void SetIl2xPath(string path)
    {
        EditorInterface.GetEditorSettings().SetSetting(CSharpBuild.Il2xPathSetting, path);
        CSharpTargets.LookAgain();
    }

    /// <summary>Builds, shows the errors, and has the editor load the new C# code. True when the build succeeded.</summary>
    [Export]
    public bool BuildNow()
    {
        bool succeeded = CSharpBuild.Run();
        ShowErrors(succeeded);
        if (succeeded)
        {
            TakeBuild();
            if (CSharpBuild.LoaderChanged())
            {
                GD.Print("C#: the build wrote a new loader (addons/godot_il2x/bin/GodotIL2X.Loader.dll), as after an update of the addon. This editor keeps running the loader it started with: restart the editor to use the new one. The game uses the new one already.");
            }
        }
        return succeeded;
    }

    /// <summary>True when the loader of the addon is another one than this editor runs: see <see cref="CSharpBuild.LoaderChanged"/>.</summary>
    [Export]
    public bool LoaderChanged() => CSharpBuild.LoaderChanged();

    /// <summary>The errors of the last build as the panel lists them, one line each.</summary>
    [Export]
    public string[] ErrorLines()
    {
        var lines = new string[CSharpBuild.Errors.Count];
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = CSharpBuild.Errors[i].Text;
        }
        return lines;
    }

    /// <summary>
    /// Has the editor load the C# code again when the assembly on disk is not the one that is
    /// loaded. Godot does it a moment later, when no C# code is running: it takes the C# classes
    /// away, the native library loads the new assembly, and the classes come back. Returns true
    /// when a load was asked for.
    ///
    /// Only .NET can do this. With the editor on another runtime (the setting editor_runtime)
    /// a message says that the editor has to be restarted.
    /// </summary>
    [Export]
    public bool TakeBuild()
    {
        string built = CSharpBuild.BuiltAssemblyStamp();
        if (built.Length == 0 || built == _loaded)
        {
            return false;
        }
        _loaded = built;
        if (CSharpDotnet.EditorIsOlderThan(CSharpBuild.BuiltVersion()))
        {
            GD.Print("C#: the build is for .NET ", CSharpBuild.BuiltVersion(), ", and this editor was started on .NET ", System.Environment.Version.Major, ": restart the editor to see the changes in the editor. The game has them when it is played.");
            return false;
        }
        if (!ScriptBridge.CanReload)
        {
            GD.Print("C#: the build is done. This editor runs C# on ", CSharpRuntime.Name, ", which cannot load code again: restart the editor to see the changes in the editor. The game has them when it is played.");
            return false;
        }
        string? extension = null;
        string[] loaded = GDExtensionManager.GetLoadedExtensions();
        for (int i = 0; i < loaded.Length; i++)
        {
            if (loaded[i].EndsWith("/" + ExtensionFile, StringComparison.Ordinal))
            {
                extension = loaded[i];
            }
        }
        if (extension == null)
        {
            return false;
        }
        // Deferred: this very code is what goes. Godot runs both calls by itself, in this order.
        GodotObject manager = GDExtensionManager.Singleton;
        manager.CallDeferred("reload_extension", extension);
        manager.CallDeferred("emit_signal", "extensions_reloaded");
        return true;
    }

    private void ShowErrors(bool succeeded)
    {
        if (_list == null || _summary == null || _panel == null)
        {
            return;
        }
        _list.Clear();
        IReadOnlyList<CSharpBuildError> errors = CSharpBuild.Errors;
        if (succeeded)
        {
            _summary.Text = "The C# build succeeded.";
            return;
        }
        _summary.Text = "The C# build failed: " + errors.Count + (errors.Count == 1 ? " error." : " errors.") + " Double-click one to open the file.";
        for (int i = 0; i < errors.Count; i++)
        {
            _list.AddItem(errors[i].Text);
            GD.PrintErr(errors[i].Text);
        }
        GD.PushError("The C# build failed with " + errors.Count + (errors.Count == 1 ? " error" : " errors") + ": see the panel \"" + PanelTitle + "\" at the bottom of the editor.");
        MakeBottomPanelItemVisible(_panel);
    }

    private void OpenError(long index)
    {
        IReadOnlyList<CSharpBuildError> errors = CSharpBuild.Errors;
        if (index < 0 || index >= errors.Count)
        {
            return;
        }
        CSharpBuildError error = errors[(int)index];
        if (!error.File.StartsWith("res://", StringComparison.Ordinal))
        {
            return;
        }
        if (ResourceLoader.Exists(error.File, "Script") && ResourceLoader.Load(error.File, "Script") is Script script)
        {
            // Godot's own script editor, or the external editor of the editor's settings.
            EditorInterface.EditScript(script, error.Line, Math.Max(0, error.Column - 1));
        }
        else
        {
            // A .cs file that is no script: the program the system opens it with.
            OS.ShellOpen(ProjectSettings.GlobalizePath(error.File));
        }
    }
}
