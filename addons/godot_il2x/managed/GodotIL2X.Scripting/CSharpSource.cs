using System;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// The little the script language reads in the text of a .cs file. It never compiles: it
/// only finds the class a file is named after, for a file that was not built yet.
/// </summary>
public static class CSharpSource
{
    /// <summary>The folder of the addon: its own C# files are never scripts.</summary>
    private const string AddonFolder = "res://addons/godot_il2x/";

    public static readonly string[] ReservedWords =
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
        "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern",
        "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface",
        "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override",
        "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof",
        "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
        // Words that are reserved only in some places, which read as keywords too.
        "async", "await", "dynamic", "get", "global", "init", "nameof", "nint", "nuint", "partial", "record",
        "required", "set", "value", "var", "when", "where", "yield",
    };

    private static readonly string[] s_controlFlowWords =
    {
        "break", "case", "catch", "continue", "default", "do", "else", "finally", "for", "foreach", "goto", "if",
        "return", "switch", "throw", "try", "while", "yield", "await",
    };

    public static bool IsReservedWord(string word) => System.Array.IndexOf(ReservedWords, word) >= 0;

    public static bool IsControlFlowWord(string word) => System.Array.IndexOf(s_controlFlowWords, word) >= 0;

    /// <summary>"Enemy" for "res://enemies/Enemy.cs": the class a file has to declare to be a script.</summary>
    public static string ClassNameOfPath(string path)
    {
        int slash = path.LastIndexOf('/');
        string file = slash < 0 ? path : path.Substring(slash + 1);
        int dot = file.LastIndexOf('.');
        return dot < 0 ? file : file.Substring(0, dot);
    }

    public static bool IsIdentifier(string name)
    {
        if (name.Length == 0 || !(char.IsLetter(name[0]) || name[0] == '_'))
        {
            return false;
        }
        for (int i = 1; i < name.Length; i++)
        {
            if (!(char.IsLetterOrDigit(name[i]) || name[i] == '_'))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsIdentifierPart(char c) => char.IsLetterOrDigit(c) || c == '_';

    /// <summary>
    /// The base class the text gives the class <paramref name="className"/>
    /// ("class Enemy : CharacterBody3D" gives "CharacterBody3D"), or null when the text
    /// declares no such class with a base. Comments and strings are not told apart: this
    /// is a guess for a file that was not built, and the build decides.
    /// </summary>
    public static string? BaseOfClass(string source, string className)
    {
        int from = 0;
        while (true)
        {
            int at = source.IndexOf("class", from, StringComparison.Ordinal);
            if (at < 0)
            {
                return null;
            }
            from = at + 5;
            if ((at > 0 && IsIdentifierPart(source[at - 1])) || from >= source.Length || !char.IsWhiteSpace(source[from]))
            {
                continue;
            }
            int i = SkipSpace(source, from);
            if (string.CompareOrdinal(source, i, className, 0, className.Length) != 0)
            {
                continue;
            }
            i += className.Length;
            if (i < source.Length && IsIdentifierPart(source[i]))
            {
                continue;
            }
            i = SkipSpace(source, i);
            if (i >= source.Length || source[i] != ':')
            {
                continue;
            }
            i = SkipSpace(source, i + 1);
            int start = i;
            while (i < source.Length && (IsIdentifierPart(source[i]) || source[i] == '.' || source[i] == ':'))
            {
                i++;
            }
            string name = source.Substring(start, i - start);
            // "Godot.Node3D" and "global::Godot.Node3D" name the class Node3D.
            int dot = Math.Max(name.LastIndexOf('.'), name.LastIndexOf(':'));
            name = dot < 0 ? name : name.Substring(dot + 1);
            return name.Length == 0 ? null : name;
        }
    }

    private static int SkipSpace(string text, int from)
    {
        while (from < text.Length && char.IsWhiteSpace(text[from]))
        {
            from++;
        }
        return from;
    }

    /// <summary>
    /// True for a .cs file that is a script: a file of the project that is named after a
    /// C# class which derives from a class of Godot. For a file that was built, the build
    /// says so; for another one its text does.
    /// </summary>
    public static bool IsScriptFile(string path)
    {
        if (!path.EndsWith(".cs", StringComparison.Ordinal))
        {
            return false;
        }
        if (ScriptBridge.FindClass(path) != null)
        {
            return true;
        }
        if (path.StartsWith(AddonFolder, StringComparison.Ordinal) || !FileAccess.FileExists(path))
        {
            return false;
        }
        return BaseOfClass(FileAccess.GetFileAsString(path), ClassNameOfPath(path)) != null;
    }
}
