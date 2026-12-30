using System;
using System.Collections.Generic;

namespace Godot;

/// <summary>
/// The C# of an exported game. It gives each export preset the option what
/// the C# is built for, with the choices of the editor's menu; when a game is exported it
/// builds the C# for that target and puts the files of the runtime next to the game.
///
/// It also keeps the text of the C# files out of the game. Godot's export takes every file
/// of a kind it knows, and it knows .cs files since C# is a script language. A game needs
/// none of the text: the classes are in the game's assembly or library. For a script the
/// path has to stay, because scenes and resources name it, so an empty file goes into the
/// pack in its place; a .cs file that is no script is left out altogether.
///
/// <see cref="CSharpBuildPlugin"/> gives it to the editor.
/// </summary>
[Tool]
public partial class CSharpExportPlugin : EditorExportPlugin
{
    /// <summary>
    /// The option of an export preset: what the C# of the game is built for. Its values are the
    /// names of the editor's menu (".NET", ".NET AOT", "IL2X (Clang)", ...) or <see cref="ProjectDefault"/>.
    /// </summary>
    public const string RuntimeOption = "c#/runtime";

    /// <summary>The option of an export preset: the .NET version the C# of the game is made for ("10", "11"), or <see cref="ProjectDefault"/>.</summary>
    public const string VersionOption = "c#/dotnet_version";

    /// <summary>The value that leaves the choice to the settings of the project (godot_il2x.cfg).</summary>
    public const string ProjectDefault = "Project Default";

    private const string Category = "C#";
    private const string AddonBin = "res://addons/godot_il2x/bin/";
    private const string WorkFolder = "res://.godot/godot_il2x/";

    public override string _GetName() => "GodotIL2X";

    public override bool _SupportsPlatform(EditorExportPlatform platform) => true;

    public override Godot.Collections.Array<Godot.Collections.Dictionary> _GetExportOptions(EditorExportPlatform platform)
    {
        string[] targets = CSharpTargets.All(platform.GetOsName());
        string values = ProjectDefault;
        for (int i = 0; i < targets.Length; i++)
        {
            values += "," + CSharpTargets.Title(targets[i]);
        }
        var options = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        options.Add(Choice(RuntimeOption, values));
        options.Add(Choice(VersionOption, ProjectDefault + "," + string.Join(",", CSharpDotnet.Versions)));
        return options;
    }

    private static Godot.Collections.Dictionary Choice(string name, string values)
    {
        var info = new Godot.Collections.Dictionary();
        info["name"] = name;
        info["type"] = (int)Variant.Type.String;
        info["hint"] = (int)PropertyHint.Enum;
        info["hint_string"] = values;
        var option = new Godot.Collections.Dictionary();
        option["option"] = info;
        option["default_value"] = ProjectDefault;
        return option;
    }

    /// <summary>What the export dialog says under an option that cannot work.</summary>
    public override string _GetExportOptionWarning(EditorExportPlatform platform, string option)
    {
        if (option == VersionOption)
        {
            string noSdk = CSharpTargets.Missing(CSharpTargets.SelfContained, Version());
            return noSdk.Length > 0 ? "C# for .NET " + Version() + " cannot be built on this computer now: " + noSdk + "." : "";
        }
        if (option != RuntimeOption)
        {
            return "";
        }
        string unsupported = Unsupported(platform);
        if (unsupported.Length == 0)
        {
            unsupported = UnsupportedArchitecture();
        }
        if (unsupported.Length > 0)
        {
            return unsupported;
        }
        string target = Target();
        if (!CSharpTargets.IsKnown(target))
        {
            return "C#: \"" + target + "\" cannot be built on this system. It is one of: " + string.Join(", ", CSharpTargets.All()) + ".";
        }
        // An export for .NET needs no installed runtime here: the player's computer does.
        string missing = CSharpTargets.Missing(target == CSharpTargets.Dotnet ? CSharpTargets.SelfContained : target, Version());
        return missing.Length > 0 ? "C# for " + CSharpTargets.Title(target) + " cannot be built on this computer now: " + missing + "." : "";
    }

    /// <summary>
    /// The target of the preset that is exported: the environment variables GODOT_IL2X_RUNTIME
    /// and GODOT_IL2X_COMPILER, else the option of the preset, else the settings of the
    /// project (godot_il2x.cfg). Never the choice of the editor's menu, which is one person's.
    /// </summary>
    private string Target()
    {
        string target = CSharpBuild.ProjectTarget();
        string chosen = GetOption(RuntimeOption).AsString();
        if (chosen.Length > 0 && chosen != ProjectDefault)
        {
            target = CSharpTargets.FromTitle(chosen);
        }
        string runtime = OS.GetEnvironment("GODOT_IL2X_RUNTIME");
        string compiler = OS.GetEnvironment("GODOT_IL2X_COMPILER");
        if (runtime.Length == 0)
        {
            runtime = CSharpTargets.Runtime(target);
        }
        if (compiler.Length == 0)
        {
            compiler = CSharpTargets.Compiler(target);
        }
        return CSharpTargets.Make(runtime, compiler);
    }

    /// <summary>
    /// The .NET version of the preset that is exported: the environment variable
    /// GODOT_IL2X_DOTNET, else the option of the preset, else the project file.
    /// </summary>
    private string Version()
    {
        string chosen = GetOption(VersionOption).AsString();
        return OS.GetEnvironment(CSharpDotnet.Variable).Length == 0 && chosen.Length > 0 && chosen != ProjectDefault ? chosen : CSharpDotnet.Version();
    }

    /// <summary>
    /// Why a platform cannot get its C#, or empty. The C# of a game is compiled on the system
    /// the game is for, with the compilers of that system.
    /// </summary>
    private static string Unsupported(EditorExportPlatform platform)
    {
        string system = platform.GetOsName();
        if (system != "Windows" && system != "Linux" && system != "macOS")
        {
            return "C#: GodotIL2X does not export for " + system + " (Windows, Linux and macOS only). The exported game would have no C# code.";
        }
        if (system != OS.GetName())
        {
            return "C#: the C# of a game for " + system + " is compiled on " + system + ". Export this preset in the editor on a computer with " + system + ".";
        }
        return "";
    }

    /// <summary>Why the preset's processor cannot get its C#, or empty. A compiler makes code for the processor it runs on.</summary>
    private string UnsupportedArchitecture()
    {
        string architecture = GetOption("binary_format/architecture").AsString();
        // (Godot says yes to the feature "universal" on every Mac.)
        if (architecture.Length == 0 || (architecture != "universal" && OS.HasFeature(architecture)))
        {
            return "";
        }
        if (architecture == "universal")
        {
            string own = OS.HasFeature("arm64") ? "arm64" : "x86_64";
            return "C#: a game with C# is for one kind of processor, not \"universal\". Set Binary Format > Architecture of the preset to \"" + own + "\", the processor of this Mac.";
        }
        return "C#: the preset is for the processor " + architecture + ", and the C# of a game is compiled on a computer with that processor.";
    }

    public override void _ExportBegin(string[] features, bool isDebug, string path, uint flags)
    {
        EditorExportPlatform platform = GetExportPlatform();
        string unsupported = Unsupported(platform);
        if (unsupported.Length > 0)
        {
            FailExport(platform, unsupported);
            return;
        }
        unsupported = UnsupportedArchitecture();
        if (unsupported.Length > 0)
        {
            FailExport(platform, unsupported);
            return;
        }

        string target = Target();
        string version = Version();
        GD.Print("C#: the export is for ", CSharpTargets.Title(target), ", the C# is made for .NET ", version, ".");
        if (!CSharpBuild.Build(target, true, version))
        {
            IReadOnlyList<CSharpBuildError> errors = CSharpBuild.Errors;
            for (int i = 0; i < errors.Count; i++)
            {
                GD.PrintErr(errors[i].Text);
                platform.AddMessage(EditorExportPlatform.ExportMessageType.Error, Category, errors[i].Text);
            }
            FailExport(platform, "The C# build for " + CSharpTargets.Title(target) + " failed with " + errors.Count + (errors.Count == 1 ? " error." : " errors."));
            return;
        }

        string folder = path.Replace('\\', '/');
        if (!folder.StartsWith("/", StringComparison.Ordinal) && !(folder.Length > 1 && folder[1] == ':'))
        {
            folder = ProjectSettings.GlobalizePath("res://" + folder);
        }
        int slash = folder.LastIndexOf('/');
        folder = slash < 0 ? "." : folder.Substring(0, slash);

        // The files of the runtime go next to the game, where the native library of the addon
        // (which Godot copies there by itself) looks for them. In an app of macOS Godot puts
        // libraries into Contents/Frameworks and signs them, and then the whole app. macOS
        // allows nothing but signed code there, so the files of .NET, which are no code to
        // it, go to the resources. (Godot also gives the app the right to compile code while
        // it runs, which .NET needs: it does so when a class named CSharpScript exists.)
        bool app = platform.GetOsName() == "macOS";
        string place = app && (target == CSharpTargets.Dotnet || target == CSharpTargets.SelfContained) ? "Contents/Resources/GodotIL2X" : "";
        var files = new List<string>();
        // What goes into the folder of .NET itself, with the path below that folder.
        var ofDotnet = new List<string>();
        string dotnet = CSharpTargets.SelfContainedFolder(version);
        if (target == CSharpTargets.Dotnet)
        {
            files.Add(AddonBin + "GodotIL2X.Loader.dll");
            // The game's assembly and what it references (the bindings, packages), without debug symbols.
            string managed = WorkFolder + "bin/Release/";
            string assembly = "";
            string[] built = DirAccess.GetFilesAt(managed);
            for (int i = 0; i < built.Length; i++)
            {
                string name = built[i];
                if (name.EndsWith(".runtimeconfig.json", StringComparison.Ordinal))
                {
                    // .NET is started with it: it names the version, and has the project's settings for .NET.
                    assembly = name.Substring(0, name.Length - ".runtimeconfig.json".Length) + ".dll";
                }
                if (name.EndsWith(".dll", StringComparison.Ordinal) || name.EndsWith(".json", StringComparison.Ordinal))
                {
                    files.Add(managed + name);
                }
            }
            files.Add(WriteSettings(target, version, assembly));
        }
        else if (target == CSharpTargets.SelfContained)
        {
            // Everything of C# and of .NET is in one folder, which the build made whole.
            FilesOf(dotnet, "", ofDotnet);
            string assembly = "";
            for (int i = 0; i < ofDotnet.Count; i++)
            {
                const string Ending = ".runtimeconfig.json";
                if (ofDotnet[i].EndsWith(Ending, StringComparison.Ordinal))
                {
                    assembly = ofDotnet[i].Substring(0, ofDotnet[i].Length - Ending.Length);
                }
            }
            // The program .NET makes to start a game without Godot.
            ofDotnet.Remove(assembly);
            ofDotnet.Remove(assembly + ".exe");
            files.Add(WriteSettings(target, version, assembly + ".dll"));
        }
        else
        {
            // The game library says by its name which runtime it is: no settings file is needed.
            files.Add(CSharpTargets.GameLibrary(target));
        }

        // What an earlier export into this folder left for another runtime would be taken for
        // this game's: the files this plugin writes, by their names.
        var kept = new HashSet<string>();
        for (int i = 0; i < files.Count; i++)
        {
            kept.Add(FileName(files[i]));
        }
        var known = new List<string>();
        known.Add(CSharpTargets.LibraryFile("godot_il2x_game"));
        known.Add(CSharpTargets.LibraryFile("godot_il2x_game_aot"));
        known.Add("godot_il2x.cfg");
        known.Add("GodotIL2X.Loader.dll");
        known.Add("GodotIL2X.Loader.runtimeconfig.json");
        string release = WorkFolder + "bin/Release/";
        if (DirAccess.DirExistsAbsolute(ProjectSettings.GlobalizePath(release)))
        {
            string[] managedFiles = DirAccess.GetFilesAt(release);
            for (int i = 0; i < managedFiles.Length; i++)
            {
                if (managedFiles[i].EndsWith(".dll", StringComparison.Ordinal) || managedFiles[i].EndsWith(".json", StringComparison.Ordinal))
                {
                    known.Add(managedFiles[i]);
                }
            }
        }
        // The folder of .NET itself is this plugin's when its loader is in it.
        if (!app && FileAccess.FileExists(folder + "/dotnet/GodotIL2X.Loader.dll"))
        {
            RemoveFolder(folder + "/dotnet");
        }
        // (An app is a folder that Godot empties itself before it writes a new one.)
        for (int i = 0; i < known.Count && !app; i++)
        {
            string stale = folder + "/" + known[i];
            if (!kept.Contains(known[i]) && FileAccess.FileExists(stale))
            {
                DirAccess.RemoveAbsolute(stale);
            }
        }

        for (int i = 0; i < files.Count; i++)
        {
            if (!FileAccess.FileExists(files[i]))
            {
                FailExport(platform, "C#: a file of the runtime is missing after the build: " + files[i]);
                return;
            }
            AddSharedObject(files[i], ReadOnlySpan<string>.Empty, place);
        }
        if (target == CSharpTargets.SelfContained)
        {
            string inside = place.Length > 0 ? place + "/dotnet" : "dotnet";
            AddSharedObject(AddonBin + "GodotIL2X.Loader.dll", ReadOnlySpan<string>.Empty, inside);
            for (int i = 0; i < ofDotnet.Count; i++)
            {
                int end = ofDotnet[i].LastIndexOf('/');
                AddSharedObject(dotnet + "/" + ofDotnet[i], ReadOnlySpan<string>.Empty, end < 0 ? inside : inside + "/" + ofDotnet[i].Substring(0, end));
            }
        }
    }

    /// <summary>An exported game has no project to read the settings of: a file next to it says what it runs.</summary>
    private static string WriteSettings(string runtime, string version, string assembly)
    {
        string settings = WorkFolder + "export/godot_il2x.cfg";
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(WorkFolder + "export"));
        using FileAccess? file = FileAccess.Open(settings, FileAccess.ModeFlags.Write);
        file?.StoreString("# Written by the export of GodotIL2X.\nruntime = " + runtime + "\ndotnet_version = " + version + "\ndotnet_assembly = " + assembly + "\n");
        return settings;
    }

    private static void RemoveFolder(string folder)
    {
        string[] files = DirAccess.GetFilesAt(folder);
        for (int i = 0; i < files.Length; i++)
        {
            DirAccess.RemoveAbsolute(folder + "/" + files[i]);
        }
        string[] folders = DirAccess.GetDirectoriesAt(folder);
        for (int i = 0; i < folders.Length; i++)
        {
            RemoveFolder(folder + "/" + folders[i]);
        }
        DirAccess.RemoveAbsolute(folder);
    }

    /// <summary>The files in a folder and in those below it, without debug symbols, as paths below the folder.</summary>
    private static void FilesOf(string folder, string below, List<string> found)
    {
        string[] files = DirAccess.GetFilesAt(folder);
        for (int i = 0; i < files.Length; i++)
        {
            if (!files[i].EndsWith(".pdb", StringComparison.Ordinal))
            {
                found.Add(below + files[i]);
            }
        }
        string[] folders = DirAccess.GetDirectoriesAt(folder);
        for (int i = 0; i < folders.Length; i++)
        {
            FilesOf(folder + "/" + folders[i], below + folders[i] + "/", found);
        }
    }

    /// <summary>
    /// Says why, and makes Godot's export fail. A plugin has no call for that: a message alone
    /// leaves the export "completed with warnings", with exit code 0 on the command line and
    /// a game that has no C#. So the plugin names a file to copy that is not there, which
    /// Godot reports as its own error after ours.
    /// </summary>
    private void FailExport(EditorExportPlatform platform, string message)
    {
        const string Missing = WorkFolder + "export/the C# of the game was not built (see the errors above)";
        GD.PrintErr(message);
        // Godot writes the category in front of the message.
        platform.AddMessage(EditorExportPlatform.ExportMessageType.Error, Category, message.StartsWith("C#: ", StringComparison.Ordinal) ? message.Substring(4) : message);
        AddSharedObject(Missing, ReadOnlySpan<string>.Empty, "");
        if (platform.GetOsName() == "macOS")
        {
            // The export for macOS forgets that a library could not be copied as soon as it
            // looks at the plug-ins of the app; a plug-in that is missing does stop it.
            AddMacOSPluginFile(Missing);
        }
    }

    private static string FileName(string path)
    {
        int slash = path.LastIndexOf('/');
        return slash < 0 ? path : path.Substring(slash + 1);
    }

    public override void _ExportFile(string path, string type, string[] features)
    {
        if (!path.EndsWith(".cs", StringComparison.Ordinal))
        {
            return;
        }
        if (CSharpSource.IsScriptFile(path))
        {
            ReadOnlySpan<byte> empty = stackalloc byte[] { (byte)'\n' };
            AddFile(path, empty, false);
        }
        Skip();
    }
}
