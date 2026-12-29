using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GodotIL2X.SourceGenerators;

/// <summary>
/// What Godot is told about a value of a C# type: the Variant type, and the class,
/// hint and usage that go with it. For an exported property the hint is what the
/// inspector edits the value with; for an argument or result of a method it is what
/// Godot's own methods carry, which GDScript reads for its type checks.
/// </summary>
internal sealed class ValueShape
{
    // PropertyHint
    public const int HintEnum = 2;
    public const int HintFlags = 6;
    public const int HintResourceType = 17;
    public const int HintTypeString = 23;
    public const int HintArrayType = 31;
    public const int HintNodeType = 34;
    public const int HintDictionaryType = 38;
    public const int HintToolButton = 39;

    // PropertyUsageFlags
    public const uint UsageStorage = 2;
    public const uint UsageEditor = 4;
    public const uint UsageDefault = 6;
    public const uint UsageClassIsBitfield = 512;
    public const uint UsageClassIsEnum = 65536;
    public const uint UsageNilIsVariant = 131072;

    public int Type;
    public int Metadata;
    public string ClassName = "";
    public int Hint;
    public string HintString = "";
    public uint Usage = UsageDefault;

    /// <summary>The expression that makes the <c>ValueInfo</c> in generated code.</summary>
    public string Expression(string name)
    {
        return "new global::Godot.NativeInterop.ValueInfo(" + Literal(name) + ", " + Type + ", " + Metadata + ", " + Literal(ClassName) + ", " +
            Hint + ", " + Literal(HintString) + ", " + Usage + "u)";
    }

    private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, true);

    /// <summary>The shape of a value of <paramref name="type"/>, which <see cref="TypeMarshal"/> supports.</summary>
    public static ValueShape Of(ITypeSymbol type, bool forProperty)
    {
        TypeMarshal marshal = TypeMarshal.For(type);
        var shape = new ValueShape { Type = marshal.VariantType, Metadata = marshal.Metadata };
        switch (marshal.Kind)
        {
            case MarshalKind.Variant:
                shape.Usage |= UsageNilIsVariant;
                break;

            case MarshalKind.Enum:
                {
                    bool isFlags = IsFlags(type);
                    if (forProperty)
                    {
                        shape.Hint = isFlags ? HintFlags : HintEnum;
                        shape.HintString = EnumLabels(type);
                    }
                    // An exported enum of a registered C# class is an enum of that class inside Godot.
                    if (NodeClassGenerator.ExportedEnumName(type) is string enumName)
                    {
                        shape.ClassName = enumName;
                        shape.Usage |= isFlags ? UsageClassIsBitfield : UsageClassIsEnum;
                    }
                    break;
                }

            case MarshalKind.Object:
                {
                    string className = NodeClassGenerator.GodotClassOf(type) ?? "Object";
                    shape.ClassName = className;
                    if (forProperty)
                    {
                        int hint = ObjectHint(type);
                        if (hint != 0)
                        {
                            shape.Hint = hint;
                            shape.HintString = className;
                        }
                    }
                    break;
                }

            case MarshalKind.Array:
                if (type is INamedTypeSymbol array && array.IsGenericType && !IsVariant(array.TypeArguments[0]))
                {
                    if (forProperty)
                    {
                        shape.Hint = HintTypeString;
                        shape.HintString = ElementHint(array.TypeArguments[0]);
                    }
                    else
                    {
                        shape.Hint = HintArrayType;
                        shape.HintString = ElementName(array.TypeArguments[0]);
                    }
                }
                break;

            case MarshalKind.Dictionary:
                if (type is INamedTypeSymbol dictionary && dictionary.IsGenericType &&
                    !(IsVariant(dictionary.TypeArguments[0]) && IsVariant(dictionary.TypeArguments[1])))
                {
                    if (forProperty)
                    {
                        shape.Hint = HintTypeString;
                        shape.HintString = ElementHint(dictionary.TypeArguments[0]) + ";" + ElementHint(dictionary.TypeArguments[1]);
                    }
                    else
                    {
                        shape.Hint = HintDictionaryType;
                        shape.HintString = ElementName(dictionary.TypeArguments[0]) + ";" + ElementName(dictionary.TypeArguments[1]);
                    }
                }
                break;

            case MarshalKind.PackedArray:
            case MarshalKind.PackedStringArray:
                if (forProperty)
                {
                    shape.Hint = HintTypeString;
                    shape.HintString = PackedElementType(marshal.VariantType) + ":";
                }
                break;
        }
        return shape;
    }

    /// <summary>
    /// Puts a hint the user wrote on the property. On a typed array it is the hint of the elements,
    /// as in <c>[Export(PropertyHint.Range, "0,1")] Array&lt;float&gt;</c>.
    /// </summary>
    public void ApplyHint(ITypeSymbol type, int hint, string hintString)
    {
        if (hint == 0 && hintString.Length == 0)
        {
            return;
        }
        TypeMarshal marshal = TypeMarshal.For(type);
        if (marshal.Kind == MarshalKind.Array && type is INamedTypeSymbol array && array.IsGenericType && !IsVariant(array.TypeArguments[0]))
        {
            Hint = HintTypeString;
            HintString = TypeMarshal.For(array.TypeArguments[0]).VariantType + "/" + hint + ":" + hintString;
        }
        else if (marshal.Kind == MarshalKind.PackedArray || marshal.Kind == MarshalKind.PackedStringArray)
        {
            Hint = HintTypeString;
            HintString = PackedElementType(marshal.VariantType) + "/" + hint + ":" + hintString;
        }
        else
        {
            Hint = hint;
            HintString = hintString;
        }
    }

    /// <summary>An element of a collection in a hint string of the form "type/hint:hint string".</summary>
    private static string ElementHint(ITypeSymbol element)
    {
        if (IsVariant(element))
        {
            return "0:";
        }
        TypeMarshal marshal = TypeMarshal.For(element);
        if (marshal.Kind == MarshalKind.Array && element is INamedTypeSymbol array && array.IsGenericType && !IsVariant(array.TypeArguments[0]))
        {
            // An array of arrays: "28:" and then the element of the inner array.
            return marshal.VariantType + ":" + ElementHint(array.TypeArguments[0]);
        }
        ValueShape shape = Of(element, true);
        if (shape.Hint != 0 && shape.Hint != HintTypeString)
        {
            return shape.Type + "/" + shape.Hint + ":" + shape.HintString;
        }
        return shape.Type + ":";
    }

    /// <summary>An element of a collection as Godot's own methods name it: "int", "Node3D".</summary>
    private static string ElementName(ITypeSymbol element)
    {
        if (IsVariant(element))
        {
            return "Variant";
        }
        TypeMarshal marshal = TypeMarshal.For(element);
        if (marshal.Kind == MarshalKind.Object)
        {
            return NodeClassGenerator.GodotClassOf(element) ?? "Object";
        }
        return VariantTypeName(marshal.VariantType);
    }

    private static bool IsVariant(ITypeSymbol type) => TypeMarshal.For(type).Kind == MarshalKind.Variant;

    private static bool IsFlags(ITypeSymbol type)
    {
        foreach (AttributeData attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == "System.FlagsAttribute")
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>"Idle:0,Running:1,When Paused:5": what the inspector lists for an enum.</summary>
    private static string EnumLabels(ITypeSymbol type)
    {
        var text = new StringBuilder();
        var seen = new HashSet<long>();
        foreach (ISymbol member in type.GetMembers())
        {
            if (member is not IFieldSymbol field || !field.HasConstantValue)
            {
                continue;
            }
            long value = ToInt64(field.ConstantValue);
            // A second name of the same value would be a second line for one choice.
            if (!seen.Add(value))
            {
                continue;
            }
            if (text.Length > 0)
            {
                text.Append(',');
            }
            text.Append(GodotNaming.Label(field.Name)).Append(':').Append(value);
        }
        return text.ToString();
    }

    public static long ToInt64(object? value)
    {
        switch (value)
        {
            case sbyte v: return v;
            case byte v: return v;
            case short v: return v;
            case ushort v: return v;
            case int v: return v;
            case uint v: return v;
            case long v: return v;
            case ulong v: return unchecked((long)v);
            default: return 0;
        }
    }

    /// <summary>Node classes are picked from the scene, resource classes from the file system; other objects have no editor.</summary>
    private static int ObjectHint(ITypeSymbol type)
    {
        for (ITypeSymbol? current = type; current != null; current = current.BaseType)
        {
            if (TypeMarshal.IsInBindings(current) && current.ContainingNamespace?.Name == "Godot")
            {
                if (current.Name == "Node")
                {
                    return HintNodeType;
                }
                if (current.Name == "Resource")
                {
                    return HintResourceType;
                }
            }
        }
        return 0;
    }

    /// <summary>The Variant type of the elements of a packed array.</summary>
    private static int PackedElementType(int packedType)
    {
        switch (packedType)
        {
            case 29: case 30: case 31: return 2;
            case 32: case 33: return 3;
            case 34: return 4;
            case 35: return 5;
            case 36: return 9;
            case 37: return 20;
            case 38: return 12;
            default: return 0;
        }
    }

    private static readonly string[] s_variantTypeNames =
    {
        "Variant", "bool", "int", "float", "String", "Vector2", "Vector2i", "Rect2", "Rect2i", "Vector3", "Vector3i",
        "Transform2D", "Vector4", "Vector4i", "Plane", "Quaternion", "AABB", "Basis", "Transform3D", "Projection",
        "Color", "StringName", "NodePath", "RID", "Object", "Callable", "Signal", "Dictionary", "Array",
        "PackedByteArray", "PackedInt32Array", "PackedInt64Array", "PackedFloat32Array", "PackedFloat64Array",
        "PackedStringArray", "PackedVector2Array", "PackedVector3Array", "PackedColorArray", "PackedVector4Array",
    };

    private static string VariantTypeName(int type)
    {
        return type >= 0 && type < s_variantTypeNames.Length ? s_variantTypeNames[type] : "Variant";
    }
}
