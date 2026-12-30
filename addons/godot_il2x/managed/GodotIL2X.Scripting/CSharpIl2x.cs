using System;
using System.Collections.Generic;

namespace Godot;

/// <summary>
/// The IL2X compiler of this computer: where it is, how it was found, or why it cannot be used.
///
/// It is looked for in this order: the environment variable <c>IL2X</c>, the editor's setting,
/// and then a few usual places: a folder <c>IL2X</c> next to the project, <c>~/Dev/IL2X</c>,
/// and the PATH. The first two may name the program (<c>il2x.exe</c> on Windows, <c>il2x</c>
/// elsewhere), the folder it is in, or the folder of the IL2X repository. The commands for a
/// terminal (<c>godot_il2x.cs</c>) look in the same places.
/// </summary>
public sealed class CSharpIl2x
{
    /// <summary>The program, or empty when there is none that can be used.</summary>
    public string Program { get; private set; } = "";

    /// <summary>Where the program is known from, in words: "the environment variable IL2X".</summary>
    public string From { get; private set; } = "";

    /// <summary>Why it cannot be used, in a few words for the menu, or empty.</summary>
    public string Problem { get; private set; } = "";

    /// <summary>The same in whole sentences, with what to do about it, or empty.</summary>
    public string Help { get; private set; } = "";

    /// <summary>The folder a person would start to look in.</summary>
    public string Folder { get; private set; } = "";

    /// <summary>What the program is called on this system.</summary>
    public static string FileName => OS.GetName() == "Windows" ? "il2x.exe" : "il2x";

    /// <summary>The command that builds IL2X, run in the folder of its repository.</summary>
    public const string BuildCommand = "dotnet build IL2X.CLI -c Release";

    // What a program said about itself, by its path and time: asking takes a tenth of a second.
    private static readonly Dictionary<string, string> s_checked = new Dictionary<string, string>();

    /// <summary>Looks for the compiler. Quick: a few questions whether a file exists.</summary>
    public static CSharpIl2x Find()
    {
        string named = OS.GetEnvironment("IL2X");
        if (named.Length > 0)
        {
            return At(named, "the environment variable IL2X");
        }
        if (Engine.IsEditorHint())
        {
            EditorSettings settings = EditorInterface.GetEditorSettings();
            string set = settings.HasSetting(CSharpBuild.Il2xPathSetting) ? settings.GetSetting(CSharpBuild.Il2xPathSetting).AsString() : "";
            if (set.Length > 0)
            {
                return At(set, "the editor's settings");
            }
        }

        CSharpIl2x? notBuilt = null;
        string project = ProjectSettings.GlobalizePath("res://").TrimEnd('/');
        string home = Home();
        string[] folders = { project.Substring(0, Math.Max(project.LastIndexOf('/'), 0)) + "/IL2X", home + "/Dev/IL2X" };
        string[] names = { "a folder next to the project", "the folder Dev/IL2X of your home folder" };
        for (int i = 0; i < folders.Length; i++)
        {
            if (DirAccess.DirExistsAbsolute(folders[i]))
            {
                CSharpIl2x found = At(folders[i], names[i]);
                if (found.Program.Length > 0)
                {
                    return found;
                }
                // A folder of that name which is something else is no news to anybody.
                notBuilt ??= IsSource(folders[i]) ? found : null;
            }
        }
        string[] path = OS.GetEnvironment("PATH").Replace('\\', '/').Split(OS.GetName() == "Windows" ? ';' : ':');
        for (int i = 0; i < path.Length; i++)
        {
            string file = path[i].TrimEnd('/') + "/" + FileName;
            if (path[i].Length > 0 && FileAccess.FileExists(file))
            {
                return At(file, "the PATH");
            }
        }
        if (notBuilt != null)
        {
            return notBuilt;
        }
        var nothing = new CSharpIl2x();
        nothing.Folder = DirAccess.DirExistsAbsolute(home + "/Dev") ? home + "/Dev" : home;
        nothing.Problem = "IL2X was not found";
        nothing.Help = "IL2X was not found on this computer. Choose \"Set the IL2X Path...\" in the GodotIL2X menu of the editor and pick " + FileName +
            " or the folder of IL2X, or name it in the environment variable IL2X.";
        return nothing;
    }

    /// <summary>The compiler at a place: the program itself, its folder, or the folder of the IL2X repository.</summary>
    public static CSharpIl2x At(string place, string from)
    {
        var result = new CSharpIl2x();
        result.From = from;
        place = place.Trim().Trim('"').Replace('\\', '/').TrimEnd('/');
        bool file = FileAccess.FileExists(place);
        string folder = file ? place.Substring(0, Math.Max(place.LastIndexOf('/'), 0)) : place;
        result.Folder = folder;
        if (!file && !DirAccess.DirExistsAbsolute(place))
        {
            result.Problem = "IL2X was not found at the path that is set";
            result.Help = "There is nothing at " + place + " (from " + from + "). It should be " + FileName + " or the folder of IL2X.";
            return result;
        }
        bool isProgram = file && string.Equals(place.Substring(folder.Length + 1), FileName, OS.GetName() == "Windows" ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        // Another file of the folder will do as well: the solution, or il2x.dll next to the program.
        string program = isProgram ? place : InFolder(folder);
        if (program.Length > 0)
        {
            result.Program = program;
            return result;
        }
        if (IsSource(folder))
        {
            result.Problem = "IL2X is not built yet";
            result.Help = "The folder " + folder + " has the source of IL2X, but IL2X is not built there. Run this in that folder:\n\n" + BuildCommand;
            return result;
        }
        result.Problem = "the IL2X path is not IL2X";
        result.Help = place + " is not the IL2X compiler" + (file ? "" : ", and it was not found in that folder") + ". Pick the file " + FileName +
            ", or the folder of the IL2X repository (the program is in its folder IL2X.CLI/bin/Release/net10.0).";
        return result;
    }

    /// <summary>
    /// Starts the program once to see that it is an IL2X this addon can use, which writes
    /// libraries. Sets <see cref="Problem"/> and <see cref="Help"/> when it is not.
    /// </summary>
    public bool Check()
    {
        if (Program.Length == 0)
        {
            return false;
        }
        string key = Program + "|" + FileAccess.GetModifiedTime(Program);
        if (!s_checked.TryGetValue(key, out string? said))
        {
            CSharpTargets.PutDotnetOnPath();
            using var output = new Collections.Array();
            int code = OS.Execute(Program, new[] { "help", "publish" }, output, true);
            string text = output.Count > 0 ? output[0].AsString() : "";
            said = text.Contains("--output-type", StringComparison.Ordinal) ? "" : code == 0 || code == 1 || code == 2 ? "old" : "broken";
            s_checked[key] = said;
        }
        if (said.Length == 0)
        {
            return true;
        }
        Problem = said == "old" ? "IL2X needs an update" : "IL2X does not start";
        Help = said == "old" ?
            "The IL2X at " + Program + " (from " + From + ") is too old for this addon: it cannot write a library (--output-type library). Update it in the folder of IL2X:\n\ngit pull\n" + BuildCommand :
            "The IL2X at " + Program + " (from " + From + ") does not start. Build it on this computer, in the folder of IL2X:\n\n" + BuildCommand;
        return false;
    }

    /// <summary>Whether a folder has the source of IL2X (or is the folder IL2X.CLI of it).</summary>
    private static bool IsSource(string folder) =>
        FileAccess.FileExists(folder + "/IL2X.CLI/IL2X.CLI.csproj") || FileAccess.FileExists(folder + "/IL2X.CLI.csproj");

    /// <summary>The program in its own folder, in a folder above it, or in the repository. The newest, for more than one .NET.</summary>
    private static string InFolder(string folder)
    {
        string[] inside = { "", "/Release", "/bin/Release", "/IL2X.CLI/bin/Release" };
        for (int i = 0; i < inside.Length; i++)
        {
            string place = folder + inside[i];
            if (!DirAccess.DirExistsAbsolute(place))
            {
                continue;
            }
            if (FileAccess.FileExists(place + "/" + FileName))
            {
                return place + "/" + FileName;
            }
            string best = "";
            ulong time = 0;
            string[] folders = DirAccess.GetDirectoriesAt(place);
            for (int k = 0; k < folders.Length; k++)
            {
                string file = place + "/" + folders[k] + "/" + FileName;
                if (folders[k].StartsWith("net", StringComparison.Ordinal) && FileAccess.FileExists(file) && FileAccess.GetModifiedTime(file) >= time)
                {
                    best = file;
                    time = FileAccess.GetModifiedTime(file);
                }
            }
            if (best.Length > 0)
            {
                return best;
            }
        }
        return "";
    }

    private static string Home() => OS.GetEnvironment(OS.GetName() == "Windows" ? "USERPROFILE" : "HOME").Replace('\\', '/').TrimEnd('/');

    /// <summary>A path as a person reads it: <c>~</c> for the home folder.</summary>
    public static string Short(string path)
    {
        string home = Home();
        return home.Length > 0 && path.StartsWith(home + "/", StringComparison.OrdinalIgnoreCase) ? "~" + path.Substring(home.Length) : path;
    }
}
