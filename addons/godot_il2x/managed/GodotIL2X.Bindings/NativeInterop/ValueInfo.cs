namespace Godot.NativeInterop;

/// <summary>
/// What Godot is told about one value of a C# class: an exported property, or an
/// argument or the result of a method. Written by the source generator.
/// </summary>
public readonly struct ValueInfo
{
    /// <summary>PropertyUsageFlags: stored in the scene and shown in the inspector.</summary>
    public const uint UsageDefault = 6;

    /// <summary>PropertyUsageFlags: a value of type Nil is "any value", not "nothing".</summary>
    public const uint UsageNilIsVariant = 131072;

    public ValueInfo(string name, int type, int metadata = 0, string className = "", int hint = 0, string hintString = "", uint usage = UsageDefault)
    {
        Name = name;
        Type = type;
        Metadata = metadata;
        ClassName = className;
        Hint = hint;
        HintString = hintString;
        Usage = usage;
    }

    /// <summary>The name inside Godot.</summary>
    public readonly string Name;

    /// <summary>The number of the Variant type. 0 with <see cref="UsageNilIsVariant"/> is any value.</summary>
    public readonly int Type;

    /// <summary>GDExtensionClassMethodArgumentMetadata: the exact number type, or 0.</summary>
    public readonly int Metadata;

    /// <summary>For an object: the name of its class inside Godot. For an enum of a class: "Class.Enum".</summary>
    public readonly string ClassName;

    /// <summary>PropertyHint.</summary>
    public readonly int Hint;

    public readonly string HintString;

    /// <summary>PropertyUsageFlags.</summary>
    public readonly uint Usage;
}
