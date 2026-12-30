using System;
using System.Collections.Generic;

namespace Godot;

/// <summary>
/// What the C# of a game can be built for: a runtime, and for IL2X the compiler behind it.
/// A target has a name (<c>dotnet</c>, <c>dotnet-selfcontained</c>, <c>nativeaot</c>, <c>il2x-msvc</c>, <c>il2x-clang</c>,
/// <c>il2x-llvm</c>, <c>il2x-gcc</c>), which is also the name of the folder its game library
/// is kept in, so every target stays built while another one is played.
///
/// This file is part of the addon and is compiled into every game.
/// </summary>
public static class CSharpTargets
{
    public const string Dotnet = "dotnet";
    /// <summary>.NET with the runtime in the game's folder, so that none has to be installed.</summary>
    public const string SelfContained = "dotnet-selfcontained";
    public const string NativeAot = "nativeaot";
    public const string Il2x = "il2x";

    /// <summary>
    /// The compiler IL2X gets on this system in a project that names none. The native library
    /// (platform.h) and the commands for a terminal (godot_il2x.cs) have the same choice. On
    /// macOS it is LLVM: a call from Godot into C# that was compiled as C takes many times as
    /// long there (setjmp, which IL2X uses in C, makes system calls on macOS).
    /// </summary>
    public static string DefaultIl2xCompiler()
    {
        string system = OS.GetName();
        return system == "Windows" ? "msvc" : system == "macOS" ? "llvm" : "gcc";
    }

    /// <summary>The targets this system can build, in the order of the menu.</summary>
    public static string[] All() => All(OS.GetName());

    /// <summary>The targets of a system ("Windows", "Linux", "macOS"); none for another one.</summary>
    public static string[] All(string system)
    {
        if (system != "Windows" && system != "Linux" && system != "macOS")
        {
            return System.Array.Empty<string>();
        }
        var targets = new List<string>();
        targets.Add(Dotnet);
        targets.Add(SelfContained);
        targets.Add(NativeAot);
        if (system == "Windows")
        {
            // Visual C++ is only on Windows, and IL2X does not build with GCC there.
            targets.Add("il2x-msvc");
        }
        else if (system == "Linux")
        {
            targets.Add("il2x-gcc");
        }
        targets.Add("il2x-clang");
        targets.Add("il2x-llvm");
        return targets.ToArray();
    }

    /// <summary>The target of a runtime and a compiler of IL2X (which only the runtime il2x uses).</summary>
    public static string Make(string runtime, string compiler)
    {
        if (runtime != Il2x)
        {
            return runtime;
        }
        return "il2x-" + (compiler.Length > 0 ? compiler : DefaultIl2xCompiler());
    }

    /// <summary>The runtime of a target: dotnet, dotnet-selfcontained, nativeaot or il2x.</summary>
    public static string Runtime(string target) => target.StartsWith("il2x-", StringComparison.Ordinal) ? Il2x : target;

    /// <summary>The compiler of IL2X of a target, or empty.</summary>
    public static string Compiler(string target) => target.StartsWith("il2x-", StringComparison.Ordinal) ? target.Substring(5) : "";

    /// <summary>True for a name this system can build.</summary>
    public static bool IsKnown(string target) => Array.IndexOf(All(), target) >= 0;

    /// <summary>The name a person reads: ".NET", ".NET AOT", "IL2X (Clang)".</summary>
    public static string Title(string target)
    {
        switch (target)
        {
            case Dotnet: return ".NET";
            case SelfContained: return ".NET Self-Contained";
            case NativeAot: return ".NET AOT";
            case "il2x-msvc": return "IL2X (MSVC)";
            case "il2x-clang": return "IL2X (Clang)";
            case "il2x-llvm": return "IL2X (LLVM)";
            case "il2x-gcc": return "IL2X (GCC)";
            default: return target;
        }
    }

    /// <summary>The target with that title. A target's own name is taken too; anything else comes back as it is.</summary>
    public static string FromTitle(string title)
    {
        string[] systems = { "Windows", "Linux" };
        for (int s = 0; s < systems.Length; s++)
        {
            string[] targets = All(systems[s]);
            for (int i = 0; i < targets.Length; i++)
            {
                if (Title(targets[i]) == title)
                {
                    return targets[i];
                }
            }
        }
        return title;
    }

    /// <summary>The file name of a shared library on this system: name.dll, libname.so, libname.dylib.</summary>
    public static string LibraryFile(string name)
    {
        string system = OS.GetName();
        return system == "Windows" ? name + ".dll" : system == "macOS" ? "lib" + name + ".dylib" : "lib" + name + ".so";
    }

    /// <summary>
    /// The game library of a target in the project, where the native library of the addon
    /// looks for it (<c>res://addons/godot_il2x/bin/game/&lt;target&gt;/...</c>). Empty for
    /// .NET and .NET Self-Contained, which run the game's assembly.
    /// </summary>
    public static string GameLibrary(string target)
    {
        if (target == Dotnet || target == SelfContained)
        {
            return "";
        }
        string file = LibraryFile(target == NativeAot ? "godot_il2x_game_aot" : "godot_il2x_game");
        return "res://addons/godot_il2x/bin/game/" + target + "/" + file;
    }

    /// <summary>
    /// The folder of the project with the game and .NET itself, for .NET Self-Contained: one for
    /// each .NET version, because a game that runs has the files of its .NET open.
    /// </summary>
    public static string SelfContainedFolder(string version) => "res://addons/godot_il2x/bin/game/" + SelfContained + "/" + version + "/dotnet";

    // What was found on this computer, and when it was looked for.
    private static readonly Dictionary<string, string> s_missing = new Dictionary<string, string>();
    private static ulong s_checked;
    private static string s_checkedIl2x = "";

    /// <summary>
    /// Why a target cannot be built on this computer now, in a few words, or empty when it
    /// can. Looks for the tools: <c>dotnet</c>, the IL2X compiler, the C compiler or linker.
    /// What it finds is kept for half a minute. It is asked for the .NET version of the project.
    /// </summary>
    public static string Missing(string target) => Missing(target, CSharpDotnet.Version());

    /// <summary>The same for a game that is made for another .NET version.</summary>
    public static string Missing(string target, string version)
    {
        CSharpIl2x place = CSharpIl2x.Find();
        string il2x = place.Program + place.Problem;
        ulong now = Time.GetTicksMsec();
        if (s_missing.Count == 0 || now - s_checked > 30000 || il2x != s_checkedIl2x)
        {
            s_missing.Clear();
            s_checked = now;
            s_checkedIl2x = il2x;
            Look(place);
        }
        if (s_missing.TryGetValue(target, out string? reason))
        {
            return reason;
        }
        string sdk = CSharpDotnet.MissingSdk(version);
        return sdk.Length > 0 ? sdk : target == Dotnet ? CSharpDotnet.MissingRuntime(version) : "";
    }

    /// <summary>Forgets what was found, so that the next question looks again.</summary>
    public static void LookAgain() => s_missing.Clear();

    private static void Look(CSharpIl2x il2x)
    {
        bool windows = OS.GetName() == "Windows";
        PutDotnetOnPath();
        bool dotnet = CSharpDotnet.Look();
        // Visual Studio's own tool says where its compilers are; elsewhere they are on the PATH.
        bool msvc = false;
        bool visualStudioClang = false;
        bool clang = false;
        bool gcc = false;
        int clangVersion = 0;
        bool otherClang = false;
        if (windows)
        {
            string[] installations = VisualStudioFolders();
            for (int i = 0; i < installations.Length; i++)
            {
                string tools = installations[i] + "/VC/Tools/";
                msvc |= HasMsvc(tools + "MSVC");
                visualStudioClang |= FileAccess.FileExists(tools + "Llvm/x64/bin/clang.exe") || FileAccess.FileExists(tools + "Llvm/bin/clang.exe") ||
                    FileAccess.FileExists(tools + "Llvm/ARM64/bin/clang.exe");
            }
            string named = OS.GetEnvironment("IL2X_CLANG");
            clang = visualStudioClang || (named.Length > 0 && FileAccess.FileExists(named));
        }
        else
        {
            // A Mac without Apple's command line tools has a "clang" that only opens a window
            // which offers to install them: so ask first whether they are there.
            if (OS.GetName() == "macOS")
            {
                clang = Runs("xcode-select", "-p") && Runs("clang", "--version");
            }
            else
            {
                string found = FindClang(out clangVersion, out _);
                clang = found.Length > 0;
                otherClang = !clang && clangVersion > 0;
                gcc = Runs("gcc", "--version");
            }
        }

        string il2xMissing = il2x.Check() ? "" : il2x.Problem;
        string[] targets = All();
        for (int i = 0; i < targets.Length; i++)
        {
            string target = targets[i];
            string reason = "";
            if (!dotnet)
            {
                // Every target starts with the C# compiler of the .NET SDK.
                reason = "the .NET SDK (dotnet) was not found";
            }
            else if (target == NativeAot)
            {
                if (windows && !msvc)
                {
                    reason = "the C++ tools of Visual Studio were not found";
                }
                else if (!windows && !clang && !gcc)
                {
                    reason = "no clang or gcc was found";
                }
            }
            else if (target != Dotnet && target != SelfContained)
            {
                string compiler = Compiler(target);
                if (il2xMissing.Length > 0)
                {
                    reason = il2xMissing;
                }
                else if (compiler == "msvc" && !msvc)
                {
                    reason = "the C++ tools of Visual Studio were not found";
                }
                else if (windows && compiler == "clang" && !clang)
                {
                    reason = "the Clang of Visual Studio was not found";
                }
                else if (windows && compiler == "llvm" && !visualStudioClang)
                {
                    reason = "the Clang of Visual Studio was not found";
                }
                else if (!windows && (compiler == "clang" || compiler == "llvm") && !clang)
                {
                    reason = otherClang ? "the clang on the PATH is not for this processor" : "clang was not found";
                }
                else if (compiler == "llvm" && clangVersion > 0 && clangVersion < OldestLlvm)
                {
                    reason = "it needs clang " + OldestLlvm + " or newer on the PATH, which has " + clangVersion;
                }
                else if (compiler == "gcc" && !gcc)
                {
                    reason = "gcc was not found";
                }
            }
            if (reason.Length > 0)
            {
                s_missing[target] = reason;
            }
        }
        // So that an empty table does not mean "not looked yet".
        s_missing[""] = "";
    }

    /// <summary>
    /// Makes sure that this process, and what it starts (il2x starts <c>dotnet</c> too), finds
    /// the <c>dotnet</c> command. An editor that is started from the desktop of macOS or Linux
    /// does not get the PATH of a terminal; the .NET SDK is then looked for where its
    /// installers put it. Does nothing on Windows, where the PATH is the same everywhere.
    /// </summary>
    public static void PutDotnetOnPath()
    {
        if (OS.GetName() == "Windows")
        {
            return;
        }
        string path = OS.GetEnvironment("PATH");
        string[] folders = path.Split(':');
        for (int i = 0; i < folders.Length; i++)
        {
            if (folders[i].Length > 0 && FileAccess.FileExists(folders[i] + "/dotnet"))
            {
                return;
            }
        }
        // The file in /etc is where .NET itself looks.
        const string Installed = "/etc/dotnet/install_location";
        string named = FileAccess.FileExists(Installed) ? FileAccess.GetFileAsString(Installed).Trim() : "";
        string[] places =
        {
            OS.GetEnvironment("DOTNET_ROOT"), named, "/usr/local/share/dotnet", "/usr/share/dotnet",
            "/usr/lib/dotnet", "/usr/lib64/dotnet", OS.GetEnvironment("HOME") + "/.dotnet", "/opt/homebrew/bin",
        };
        for (int i = 0; i < places.Length; i++)
        {
            if (places[i].Length > 0 && FileAccess.FileExists(places[i] + "/dotnet"))
            {
                OS.SetEnvironment("PATH", path + ":" + places[i]);
                return;
            }
        }
    }

    // What the LLVM IR of IL2X needs.
    private const int OldestLlvm = 15;

    // The answer of FindClang, for the PATH it was given for.
    private static string? s_clangPath;
    private static string s_clang = "";
    private static int s_clangVersion;
    private static bool s_clangIsFirst;

    /// <summary>
    /// The folder of the <c>clang</c> a build on Linux is to use, or empty when the PATH has
    /// none for this processor: the newest one that makes code for it. A PATH can have a clang
    /// that is made for another processor, in front of the usual one (the tools of some ARM64
    /// boards do that), and the builds take it without asking. <paramref name="version"/> is
    /// its major version, or that of a clang for another processor when there is no other;
    /// <paramref name="first"/> says that a build finds it by itself.
    /// </summary>
    private static string FindClang(out int version, out bool first)
    {
        string path = OS.GetEnvironment("PATH");
        if (path != s_clangPath)
        {
            s_clangPath = path;
            s_clang = "";
            s_clangVersion = 0;
            s_clangIsFirst = true;
            string[] own = OS.HasFeature("arm64") ? new[] { "aarch64", "arm64" } : new[] { "x86_64", "amd64" };
            string[] folders = path.Split(':');
            int seen = 0;
            for (int i = 0; i < folders.Length; i++)
            {
                string file = folders[i].TrimEnd('/') + "/clang";
                if (folders[i].Length == 0 || !FileAccess.FileExists(file))
                {
                    continue;
                }
                using var output = new Godot.Collections.Array();
                if (OS.Execute(file, new[] { "-dumpmachine" }, output) != 0 || OS.Execute(file, new[] { "-dumpversion" }, output) != 0 || output.Count < 2)
                {
                    continue;
                }
                string machine = output[0].AsString();
                int.TryParse(output[1].AsString().Trim().Split('.')[0], out int major);
                seen++;
                if (machine.StartsWith(own[0], StringComparison.Ordinal) || machine.StartsWith(own[1], StringComparison.Ordinal))
                {
                    if (s_clang.Length == 0 || major > s_clangVersion)
                    {
                        s_clang = folders[i].TrimEnd('/');
                        s_clangVersion = major;
                        s_clangIsFirst = seen == 1;
                    }
                }
                else if (s_clang.Length == 0)
                {
                    s_clangVersion = major;
                }
            }
        }
        version = s_clangVersion;
        first = s_clangIsFirst;
        return s_clang;
    }

    /// <summary>
    /// The PATH for a build with a C compiler, where it has to be another one than this process
    /// has; else empty. On Linux see <see cref="FindClang"/>. On Windows .NET's own compiler
    /// asks Visual Studio where its linker is, and with Visual Studio 2026 that question prints
    /// an error unless the folder of Visual Studio's installer is on the PATH; the build then
    /// takes the error for the linker's place.
    /// </summary>
    public static string BuildPath(out string clang)
    {
        clang = "";
        string path = OS.GetEnvironment("PATH");
        string system = OS.GetName();
        if (system == "Windows")
        {
            string installer = VisualStudioInstallerFolder().Replace('/', '\\');
            return installer.Length > 0 && path.IndexOf(installer, StringComparison.OrdinalIgnoreCase) < 0 ? path + ";" + installer : "";
        }
        if (system != "Linux")
        {
            return "";
        }
        string folder = FindClang(out _, out bool first);
        if (folder.Length == 0 || first)
        {
            return "";
        }
        clang = folder + "/clang";
        return folder + ":" + path;
    }

    /// <summary>Whether one of the versions in a folder of Visual C++ compiles for the processor of this editor.</summary>
    private static bool HasMsvc(string folder)
    {
        if (!DirAccess.DirExistsAbsolute(folder))
        {
            return false;
        }
        string architecture = OS.HasFeature("arm64") ? "arm64" : "x64";
        string[] versions = DirAccess.GetDirectoriesAt(folder);
        for (int i = 0; i < versions.Length; i++)
        {
            string tools = folder + "/" + versions[i] + "/bin/Host";
            if (FileAccess.FileExists(tools + "x64/" + architecture + "/cl.exe") || FileAccess.FileExists(tools + "Arm64/" + architecture + "/cl.exe"))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The folder of the tool that lists the installations of Visual Studio, or empty.</summary>
    public static string VisualStudioInstallerFolder()
    {
        string programs = OS.GetEnvironment("ProgramFiles(x86)");
        if (programs.Length == 0)
        {
            // Some shells do not pass a variable with brackets in its name on.
            programs = OS.GetEnvironment("ProgramFiles");
            if (programs.Length == 0)
            {
                return "";
            }
            programs += " (x86)";
        }
        string folder = programs.Replace('\\', '/') + "/Microsoft Visual Studio/Installer";
        return FileAccess.FileExists(folder + "/vswhere.exe") ? folder : "";
    }

    private static string[] VisualStudioFolders()
    {
        string installer = VisualStudioInstallerFolder();
        if (installer.Length == 0)
        {
            return System.Array.Empty<string>();
        }
        using var output = new Godot.Collections.Array();
        if (OS.Execute(installer + "/vswhere.exe", new[] { "-all", "-prerelease", "-products", "*", "-property", "installationPath" }, output) != 0)
        {
            return System.Array.Empty<string>();
        }
        var folders = new List<string>();
        for (int i = 0; i < output.Count; i++)
        {
            string[] lines = output[i].AsString().Replace("\r", "").Split('\n');
            for (int l = 0; l < lines.Length; l++)
            {
                string line = lines[l].Trim();
                if (line.Length > 0)
                {
                    folders.Add(line.Replace('\\', '/'));
                }
            }
        }
        return folders.ToArray();
    }

    /// <summary>What a program prints, or nothing when it fails.</summary>
    internal static string Ask(string program, string argument)
    {
        using var output = new Godot.Collections.Array();
        return OS.Execute(program, new[] { argument }, output) == 0 && output.Count > 0 ? output[0].AsString().Replace("\r", "") : "";
    }

    private static bool Runs(string program, string argument)
    {
        using var output = new Godot.Collections.Array();
        return OS.Execute(program, new[] { argument }, output) == 0;
    }
}
