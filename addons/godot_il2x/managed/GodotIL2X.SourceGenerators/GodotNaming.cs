using System.Text;

namespace GodotIL2X.SourceGenerators;

/// <summary>
/// The names the members of a C# class have inside Godot. This is the one place
/// that decides them: a C# class is a class of the engine to GDScript, so its
/// members are named as the engine names its own (snake_case methods, properties
/// and signals, CONSTANTS in capitals). To keep the C# names instead, as Godot's
/// own C# does for its scripts, set <see cref="KeepCSharpNames"/>.
/// </summary>
internal static class GodotNaming
{
    /// <summary>True: "MaxSpeed" stays "MaxSpeed" inside Godot. False: it becomes "max_speed".</summary>
    public const bool KeepCSharpNames = false;

    /// <summary>The name of a property, method, signal or argument: "MaxSpeed" to "max_speed".</summary>
    public static string Member(string name)
    {
#pragma warning disable CS0162 // one of the two branches is never reached, by the constant above
        if (KeepCSharpNames)
        {
            return name.TrimStart('_');
        }
        return ToSnakeCase(name);
    }

    /// <summary>The name of a constant or of a value of an enum: "MaxSpeed" to "MAX_SPEED".</summary>
    public static string Constant(string name)
    {
        if (KeepCSharpNames)
        {
            return name;
        }
        return ToSnakeCase(name).ToUpperInvariant();
#pragma warning restore CS0162
    }

    /// <summary>How the inspector shows a value of an enum: "WhenPaused" to "When Paused".</summary>
    public static string Label(string name)
    {
        string snake = ToSnakeCase(name);
        var text = new StringBuilder();
        bool start = true;
        foreach (char c in snake)
        {
            if (c == '_')
            {
                text.Append(' ');
                start = true;
            }
            else
            {
                text.Append(start ? char.ToUpperInvariant(c) : c);
                start = false;
            }
        }
        return text.ToString();
    }

    /// <summary>"MaxSpeed" to "max_speed", "HTTPPort" to "http_port", "_speed" to "speed".</summary>
    public static string ToSnakeCase(string name)
    {
        name = name.TrimStart('_');
        var text = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsUpper(c))
            {
                bool afterLowerOrDigit = i > 0 && (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1]));
                bool endOfAcronym = i > 0 && char.IsUpper(name[i - 1]) && i + 1 < name.Length && char.IsLower(name[i + 1]);
                if (afterLowerOrDigit || endOfAcronym)
                {
                    text.Append('_');
                }
                text.Append(char.ToLowerInvariant(c));
            }
            else
            {
                text.Append(c);
            }
        }
        return text.ToString();
    }
}
