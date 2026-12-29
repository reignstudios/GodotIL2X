using System;
using System.Collections.Generic;
using System.Text;

namespace GodotIL2X.BindingsGenerator;

/// <summary>Godot names to C# names, following Godot's own C# API.</summary>
internal static class Naming
{
    private static readonly HashSet<string> s_keywords = new HashSet<string>
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
        "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern",
        "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface",
        "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override",
        "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof",
        "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
    };

    // The two tables and the rules of PascalToPascal and Pascal are those of Godot's own generator of
    // its C# API (modules/mono/utils/naming_utils.cpp, MIT license), so that the names are the same.

    /// <summary>Whole names with a C# name of their own.</summary>
    private static readonly Dictionary<string, string> s_nameOverrides = new Dictionary<string, string>
    {
        { "BitMap", "Bitmap" },
        { "JSONRPC", "JsonRpc" },
        { "Object", "GodotObject" },
        { "OpenXRIPBinding", "OpenXRIPBinding" },
        { "SkeletonModification2DCCDIK", "SkeletonModification2DCcdik" },
        { "SkeletonModification2DFABRIK", "SkeletonModification2DFabrik" },
        { "SkeletonModification3DCCDIK", "SkeletonModification3DCcdik" },
        { "SkeletonModification3DFABRIK", "SkeletonModification3DFabrik" },
        { "System", "System_" },
        { "Thread", "GodotThread" },
    };

    /// <summary>Words with a C# spelling of their own.</summary>
    private static readonly Dictionary<string, string> s_partOverrides = new Dictionary<string, string>
    {
        { "AA", "AA" }, { "AO", "AO" }, { "FILENAME", "FileName" }, { "FADEIN", "FadeIn" }, { "FADEOUT", "FadeOut" },
        { "FX", "FX" }, { "GI", "GI" }, { "GZIP", "GZip" }, { "HBOX", "HBox" }, { "ID", "Id" }, { "IO", "IO" },
        { "IP", "IP" }, { "IV", "IV" }, { "MACOS", "MacOS" }, { "NODEPATH", "NodePath" }, { "SPIRV", "SpirV" },
        { "STDIN", "StdIn" }, { "STDOUT", "StdOut" }, { "USERNAME", "UserName" }, { "UV", "UV" }, { "UV2", "UV2" },
        { "VBOX", "VBox" }, { "WHITESPACE", "WhiteSpace" }, { "WM", "WM" }, { "XR", "XR" }, { "XRAPI", "XRApi" },
    };

    private static bool IsUpper(char c) => c >= 'A' && c <= 'Z';

    private static bool IsLower(char c) => c >= 'a' && c <= 'z';

    private static bool IsDigit(char c) => c >= '0' && c <= '9';

    private static List<string> SplitPascal(string name)
    {
        var parts = new List<string>();
        int start = 0;
        bool previousWasUpper = IsUpper(name[0]);
        for (int i = 1; i < name.Length; i++)
        {
            if (previousWasUpper)
            {
                if (IsDigit(name[i]) || IsLower(name[i]))
                {
                    if (!IsDigit(name[i]))
                    {
                        if (i - start == 1)
                        {
                            // The upper case letter only began a word.
                            previousWasUpper = false;
                            continue;
                        }
                        // The last upper case letter begins the next word.
                        i--;
                    }
                    if (i - start > 0)
                    {
                        parts.Add(name.Substring(start, i - start));
                        start = i;
                        previousWasUpper = false;
                    }
                }
            }
            else if (IsDigit(name[i]) || IsUpper(name[i]))
            {
                parts.Add(name.Substring(start, i - start));
                start = i;
                previousWasUpper = true;
            }
        }
        if (start != name.Length)
        {
            parts.Add(name.Substring(start));
        }
        return parts;
    }

    /// <summary>
    /// A name of Godot that is in Pascal case already, as Godot's C# API spells it:
    /// "HTTPRequest" to "HttpRequest", "CPUParticles3D" to "CpuParticles3D", "JSON" to "Json",
    /// "GDScript" and "XRServer" as they are.
    /// </summary>
    public static string PascalToPascal(string name)
    {
        if (name.Length <= 2)
        {
            return name.ToUpperInvariant();
        }
        if (s_nameOverrides.TryGetValue(name, out string? whole))
        {
            return whole;
        }
        var text = new StringBuilder();
        foreach (string part in SplitPascal(name))
        {
            if (s_partOverrides.TryGetValue(part, out string? spelled))
            {
                text.Append(spelled);
                continue;
            }
            if (part.Length <= 2 && part.ToUpperInvariant() == part)
            {
                // An acronym of one or two letters.
                text.Append(part);
                continue;
            }
            text.Append(char.ToUpperInvariant(part[0]));
            for (int i = 1; i < part.Length; i++)
            {
                // A letter after a digit is upper case.
                text.Append(IsDigit(part[i - 1]) ? char.ToUpperInvariant(part[i]) : char.ToLowerInvariant(part[i]));
            }
        }
        return text.ToString();
    }

    /// <summary>"rotate_y" to "RotateY", "_process" to "_Process", "NOTIFICATION_READY" to "NotificationReady".</summary>
    public static string Pascal(string name)
    {
        var text = new StringBuilder();
        string[] parts = name.Split('_');
        for (int p = 0; p < parts.Length; p++)
        {
            string part = parts[p];
            if (part.Length == 0)
            {
                // Underscores at the beginning and the end stay, and so do those that follow each other.
                if (p == 0 || p == parts.Length - 1)
                {
                    text.Append('_');
                }
                else
                {
                    text.Append(parts[p - 1].Length > 0 ? "__" : "_");
                }
                continue;
            }
            if (s_partOverrides.TryGetValue(part.ToUpperInvariant(), out string? spelled))
            {
                text.Append(spelled);
                continue;
            }
            text.Append(char.ToUpperInvariant(part[0]));
            for (int i = 1; i < part.Length; i++)
            {
                // A letter after a digit starts a word too: "2d" becomes "2D".
                text.Append(IsDigit(part[i - 1]) ? char.ToUpperInvariant(part[i]) : char.ToLowerInvariant(part[i]));
            }
        }
        return text.ToString();
    }

    /// <summary>"force_readable_name" to "forceReadableName"; C# keywords get an @.</summary>
    public static string Parameter(string name)
    {
        string pascal = Pascal(name.TrimStart('_'));
        if (pascal.Length == 0)
        {
            return "value";
        }
        string camel = char.ToLowerInvariant(pascal[0]) + pascal.Substring(1);
        return s_keywords.Contains(camel) ? "@" + camel : camel;
    }

    /// <summary>The C# name of an engine class.</summary>
    public static string Class(string godotName)
    {
        return PascalToPascal(godotName);
    }

    /// <summary>The C# name of a built-in value type: "Vector2i" to "Vector2I", "AABB" to "Aabb", "RID" to "Rid".</summary>
    public static string Struct(string godotName)
    {
        switch (godotName)
        {
            case "AABB": return "Aabb";
            case "RID": return "Rid";
        }
        if (godotName.EndsWith("i", StringComparison.Ordinal) && godotName.Length > 1 && char.IsDigit(godotName[godotName.Length - 2]))
        {
            return godotName.Substring(0, godotName.Length - 1) + "I";
        }
        return godotName;
    }

    /// <summary>The C# name of a global enum. "Variant.Type" stays: that enum is nested in the struct Variant.</summary>
    public static string GlobalEnum(string godotName)
    {
        return godotName.IndexOf('.') >= 0 ? godotName : PascalToPascal(godotName);
    }

    /// <summary>
    /// The C# names of an enum's constants: the words all constants start with are
    /// dropped ("PROCESS_MODE_INHERIT" becomes "Inherit"), unless the rest would
    /// begin with a digit ("KEY_0" becomes "Key0").
    /// </summary>
    public static List<string> EnumConstants(string enumName, List<string> constants)
    {
        var parts = new List<string[]>();
        foreach (string constant in constants)
        {
            parts.Add(constant.Split('_', StringSplitOptions.RemoveEmptyEntries));
        }

        int common = 0;
        if (parts.Count > 1)
        {
            while (true)
            {
                bool same = true;
                foreach (string[] words in parts)
                {
                    // Always keep at least one word.
                    if (common >= words.Length - 1 || words[common] != parts[0][common])
                    {
                        same = false;
                        break;
                    }
                }
                if (!same)
                {
                    break;
                }
                common++;
            }
        }

        var names = new List<string>();
        var used = new HashSet<string>();
        for (int i = 0; i < parts.Count; i++)
        {
            string[] words = parts[i];
            int skip = common;
            // Godot's Error enum: OK, FAILED, ERR_UNAVAILABLE, ...
            if (enumName == "Error" && words.Length > 1 && words[0] == "ERR")
            {
                skip = 1;
            }
            while (skip > 0 && char.IsDigit(words[skip][0]))
            {
                skip--;
            }
            string name = Pascal(string.Join("_", words, skip, words.Length - skip));
            if (!used.Add(name))
            {
                name = Pascal(constants[i]);
                used.Add(name);
            }
            names.Add(name);
        }
        return names;
    }
}
