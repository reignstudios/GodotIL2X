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
/// Builds the C# of the project from inside the editor: what <c>dotnet build</c> does on
/// the command line, and for the runtime "il2x" what <c>addons/godot_il2x/tools/publish.ps1</c>
/// does. The editor plugin <see cref="CSharpBuildPlugin"/> runs it before the game is played.
///
/// This file is part of the addon and is compiled into every game.
/// </summary>
public static class CSharpBuild
{
    private const string AddonFolder = "res://addons/godot_il2x/";
    private const string SettingsFile = AddonFolder + "godot_il2x.cfg";
    private const string GameSettingsFile = AddonFolder + "bin/godot_il2x_game.cfg";
    private const string PublishScript = AddonFolder + "tools/publish.ps1";
    private const string Il2xGameLibrary = AddonFolder + "bin/godot_il2x_game.dll";
    private const string LoaderFile = AddonFolder + "bin/GodotIL2X.Loader.dll";
    // Where the native library notes which loader this process runs: "<process id>|<path>".
    private const string LoaderMark = "GODOT_IL2X_LOADER";
    private const string PublishedStamp = "res://.godot/godot_il2x/il2x/published.txt";

    /// <summary>The name of the editor's setting for the place of the IL2X compiler.</summary>
    public const string Il2xPathSetting = "godot_il2x/il2x_compiler_path";

    private static readonly List<CSharpBuildError> s_errors = new List<CSharpBuildError>();
    private static string s_output = "";

    /// <summary>The errors of the last build.</summary>
    public static IReadOnlyList<CSharpBuildError> Errors => s_errors;

    /// <summary>Everything the last build printed.</summary>
    public static string Output => s_output;

    /// <summary>The runtime of the game: the setting <c>runtime</c>, or the environment variable GODOT_IL2X_RUNTIME.</summary>
    public static string GameRuntime()
    {
        string fromEnvironment = OS.GetEnvironment("GODOT_IL2X_RUNTIME");
        if (fromEnvironment.Length > 0)
        {
            return fromEnvironment;
        }
        return Setting(SettingsFile, "runtime") ?? "dotnet";
    }

    /// <summary>What builds the game library of IL2X: the setting <c>il2x_compiler</c> (msvc, clang or llvm), msvc without it.</summary>
    public static string Il2xCompiler() => Setting(SettingsFile, "il2x_compiler") ?? "msvc";

    /// <summary>
    /// The assembly the .NET runtime loads, as the last build wrote it down, with the time it
    /// was written: two builds give two different texts. Empty when nothing was built.
    /// </summary>
    public static string BuiltAssemblyStamp()
    {
        string? relative = Setting(GameSettingsFile, "dotnet_assembly");
        if (relative == null)
        {
            return "";
        }
        string path = Resolve(ProjectSettings.GlobalizePath(AddonFolder + "bin"), relative);
        return FileAccess.FileExists(path) ? path + "|" + FileAccess.GetModifiedTime(path) : "";
    }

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

    /// <summary>
    /// Builds. For the runtime "dotnet": the C# project in Debug. For "il2x": the publish, which
    /// builds the C# project in Release and compiles it to the game library; it is left out
    /// when the source files are those of the last publish and none is newer than the game
    /// library. Blocks until the build is done.
    /// Returns true when the game can run; otherwise <see cref="Errors"/> says why not.
    /// </summary>
    public static bool Run()
    {
        s_errors.Clear();
        s_output = "";
        string? project = FindProject();
        if (project == null)
        {
            return false;
        }
        string runtime = GameRuntime();
        if (runtime == "il2x")
        {
            return Publish(project);
        }
        if (runtime != "dotnet")
        {
            Fail("The setting \"runtime\" of " + SettingsFile + " is \"" + runtime + "\": the editor can build for dotnet and il2x.");
            return false;
        }
        GD.Print("C#: dotnet build ", FileName(project));
        return Execute("dotnet", new[] { "build", project, "-c", "Debug", "-nologo", "-v:m", "-clp:NoSummary" }, "dotnet build");
    }

    private static bool Publish(string project)
    {
        string compiler = Il2xCompiler();
        if (compiler != "msvc" && compiler != "clang" && compiler != "llvm")
        {
            Fail("The setting \"il2x_compiler\" of " + SettingsFile + " is \"" + compiler + "\": it is msvc, clang or llvm.");
            return false;
        }
        string library = ProjectSettings.GlobalizePath(Il2xGameLibrary);
        // What the game library is made of: the compiler, and which source files there are.
        ulong newest = 0;
        int count = 0;
        uint names = 0;
        Sources("res://", 0, ref newest, ref count, ref names);
        string made = compiler + " " + count + " " + names;
        string stamp = FileAccess.FileExists(PublishedStamp) ? FileAccess.GetFileAsString(PublishedStamp).Trim() : "";
        // A file time is in whole seconds: a source of the same second as the library counts as newer.
        if (stamp == made && FileAccess.FileExists(library) && newest < FileAccess.GetModifiedTime(library))
        {
            return true;
        }
        string il2x = Il2xPath();
        if (il2x.Length == 0)
        {
            Fail("The IL2X compiler is not known, and the game runs on IL2X (\"runtime = il2x\" in " + SettingsFile + "). Set its place in Editor Settings > GodotIL2X > IL2X Compiler Path, or in the environment variable IL2X.");
            return false;
        }
        if (!FileAccess.FileExists(il2x))
        {
            Fail("The IL2X compiler was not found: " + il2x);
            return false;
        }
        GD.Print("C#: il2x publish ", FileName(project), " (", compiler, ")");
        string shell = OS.GetName() == "Windows" ? "powershell" : "pwsh";
        string script = ProjectSettings.GlobalizePath(PublishScript);
        if (!Execute(shell, new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, "-IL2X", il2x, "-Compiler", compiler }, "the publish with IL2X"))
        {
            return false;
        }
        using FileAccess? file = FileAccess.Open(PublishedStamp, FileAccess.ModeFlags.Write);
        file?.StoreString(made);
        return true;
    }

    /// <summary>The place of the IL2X compiler: the editor's setting, or the environment variable IL2X.</summary>
    public static string Il2xPath()
    {
        if (Engine.IsEditorHint())
        {
            EditorSettings settings = EditorInterface.GetEditorSettings();
            if (settings.HasSetting(Il2xPathSetting))
            {
                string path = settings.GetSetting(Il2xPathSetting).AsString();
                if (path.Length > 0)
                {
                    return path;
                }
            }
        }
        return OS.GetEnvironment("IL2X");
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
    /// The files the game library is made of, below a folder of the project: the time of the
    /// newest, how many there are, and a number made of their paths (so that a file which was
    /// removed or renamed is noticed, too).
    /// </summary>
    private static void Sources(string folder, int depth, ref ulong newest, ref int count, ref uint names)
    {
        string[] files = DirAccess.GetFilesAt(folder);
        for (int i = 0; i < files.Length; i++)
        {
            string name = files[i];
            if (name.EndsWith(".cs", StringComparison.Ordinal) || name.EndsWith(".csproj", StringComparison.Ordinal) ||
                name.EndsWith(".props", StringComparison.Ordinal) || name.EndsWith(".targets", StringComparison.Ordinal))
            {
                string path = folder + name;
                ulong time = FileAccess.GetModifiedTime(path);
                if (time > newest)
                {
                    newest = time;
                }
                count++;
                uint hash = 2166136261;
                for (int c = 0; c < path.Length; c++)
                {
                    hash = unchecked((hash ^ path[c]) * 16777619);
                }
                // A sum, so that the order the folders are listed in does not matter.
                names = unchecked(names + hash);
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
            Sources(folder + name + "/", depth + 1, ref newest, ref count, ref names);
        }
    }

    private static bool Execute(string program, string[] arguments, string what)
    {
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

    private VBoxContainer? _panel;
    private Label? _summary;
    private ItemList? _list;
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
        info["hint_string"] = "*.exe,*";
        settings.AddPropertyInfo(info);
    }

    public override void _ExitTree()
    {
        RemoveToolMenuItem(MenuText);
        if (_export != null)
        {
            RemoveExportPlugin(_export);
            _export = null;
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
