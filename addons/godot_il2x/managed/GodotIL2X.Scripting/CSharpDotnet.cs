using System;
using System.Collections.Generic;

namespace Godot;

/// <summary>
/// The .NET version the C# of the project is made for: the <c>TargetFramework</c> of its
/// project file (<c>net10.0</c>, <c>net11.0</c>), which is in git and which every IDE reads as
/// well. It says which .NET runs the game, and which .NET classes and which C# the code may use.
///
/// It is not the version of the .NET SDK, the tool that builds: an SDK builds for its own
/// version and for every older one, so one new SDK is enough for all of them.
///
/// This file is part of the addon and is compiled into every game.
/// </summary>
public static class CSharpDotnet
{
    /// <summary>The versions that are offered. The one place to add another.</summary>
    public static readonly string[] Versions = { "10", "11" };

    /// <summary>
    /// The environment variable that wins over the project file. The builds read it, too
    /// (GodotIL2X.Game.targets), so an export preset gives its version to a build with it.
    /// </summary>
    public const string Variable = "GODOT_IL2X_DOTNET";

    private const string Open = "<TargetFramework>";

    // What was found on this computer: see Look.
    private static string s_sdk = "";
    private static readonly HashSet<string> s_runtimes = new HashSet<string>();

    /// <summary>What the project is built for now: the environment variable, else the project file.</summary>
    public static string Version()
    {
        string named = OS.GetEnvironment(Variable);
        return named.Length > 0 ? named : ProjectVersion();
    }

    /// <summary>The version in the project file, or empty when it names none in the usual way.</summary>
    public static string ProjectVersion()
    {
        string? project = CSharpBuild.ProjectFile();
        if (project == null)
        {
            return "";
        }
        string text = FileAccess.GetFileAsString(project);
        return Find(text, out int start, out int length) ? text.Substring(start, length) : "";
    }

    /// <summary>
    /// Writes a version into the project file. False when it names no version in the usual
    /// way (<c>&lt;TargetFramework&gt;net10.0&lt;/TargetFramework&gt;</c>), or cannot be written.
    /// </summary>
    public static bool Choose(string version)
    {
        string? project = CSharpBuild.ProjectFile();
        if (project == null || Array.IndexOf(Versions, version) < 0)
        {
            return false;
        }
        // As bytes, so that nothing else of the file changes: a mark at its start, line ends.
        byte[] bytes = FileAccess.GetFileAsBytes(project);
        string text = System.Text.Encoding.Latin1.GetString(bytes);
        if (!Find(text, out int start, out int length))
        {
            return false;
        }
        if (text.Substring(start, length) == version)
        {
            return true;
        }
        text = text.Substring(0, start) + version + text.Substring(start + length);
        using FileAccess? file = FileAccess.Open(project, FileAccess.ModeFlags.Write);
        return file != null && file.StoreBuffer(System.Text.Encoding.Latin1.GetBytes(text));
    }

    /// <summary>Where the digits of the version are: after "net" in the one TargetFramework of the file.</summary>
    private static bool Find(string text, out int start, out int length)
    {
        start = 0;
        length = 0;
        int at = text.IndexOf(Open, StringComparison.Ordinal);
        if (at < 0 || text.IndexOf(Open, at + 1, StringComparison.Ordinal) >= 0)
        {
            return false;
        }
        at += Open.Length;
        while (at < text.Length && char.IsWhiteSpace(text[at]))
        {
            at++;
        }
        if (string.CompareOrdinal(text, at, "net", 0, 3) != 0)
        {
            return false;
        }
        start = at + 3;
        while (start + length < text.Length && text[start + length] >= '0' && text[start + length] <= '9')
        {
            length++;
        }
        return length > 0 && start + length < text.Length && text[start + length] == '.';
    }

    /// <summary>Asks <c>dotnet</c> which SDK builds this project and which runtimes there are. False without an SDK.</summary>
    internal static bool Look()
    {
        s_runtimes.Clear();
        s_sdk = CSharpTargets.Ask("dotnet", "--version").Trim();
        string[] lines = CSharpTargets.Ask("dotnet", "--list-runtimes").Split('\n');
        const string Name = "Microsoft.NETCore.App ";
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].StartsWith(Name, StringComparison.Ordinal))
            {
                s_runtimes.Add(Major(lines[i].Substring(Name.Length)));
            }
        }
        return s_sdk.Length > 0;
    }

    /// <summary>The version of the .NET SDK that builds this project ("11.0.101"), or empty.</summary>
    public static string Sdk()
    {
        CSharpTargets.Missing(CSharpTargets.Dotnet);
        return s_sdk;
    }

    /// <summary>
    /// Why nothing can be built for a version on this computer now, in a few words, or empty.
    /// (To be asked after <see cref="CSharpTargets.Missing(string)"/>, which looks.)
    /// </summary>
    internal static string MissingSdk(string version)
    {
        if (!int.TryParse(version, out int wanted))
        {
            return "the project file names no .NET version";
        }
        if (wanted < int.Parse(Versions[0]))
        {
            return "GodotIL2X needs .NET " + Versions[0] + " or newer";
        }
        return int.TryParse(Major(s_sdk), out int sdk) && sdk < wanted
            ? "install the .NET " + version + " SDK; the SDK here is " + s_sdk : "";
    }

    /// <summary>Why a game that needs an installed .NET of a version cannot run here, or empty.</summary>
    internal static string MissingRuntime(string version) =>
        s_runtimes.Contains(version) ? "" : "install the .NET " + version + " runtime";

    /// <summary>
    /// True when this editor runs on an older .NET than a version, whose C# code it then cannot
    /// load. An editor takes the newest .NET that is installed when it starts, so this is one
    /// that was open while a newer .NET was installed.
    /// </summary>
    public static bool EditorIsOlderThan(string version) =>
        CSharpRuntime.Name == CSharpTargets.Dotnet && int.TryParse(version, out int wanted) && System.Environment.Version.Major < wanted;

    private static string Major(string version)
    {
        int dot = version.IndexOf('.');
        return dot < 0 ? version : version.Substring(0, dot);
    }
}
