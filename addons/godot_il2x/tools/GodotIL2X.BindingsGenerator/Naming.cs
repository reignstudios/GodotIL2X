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

    /// <summary>"rotate_y" to "RotateY", "_process" to "_Process", "NOTIFICATION_READY" to "NotificationReady".</summary>
    public static string Pascal(string name)
    {
        var text = new StringBuilder();
        int start = 0;
        while (start < name.Length && name[start] == '_')
        {
            text.Append('_');
            start++;
        }
        bool upper = true;
        for (int i = start; i < name.Length; i++)
        {
            char c = name[i];
            if (c == '_')
            {
                upper = true;
                continue;
            }
            text.Append(upper ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
            // A letter after a digit starts a word too: "2d" becomes "2D".
            upper = char.IsDigit(c);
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
        return godotName == "Object" ? "GodotObject" : godotName;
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
        return godotName;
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
