using Microsoft.CodeAnalysis;

namespace GodotIL2X.SourceGenerators;

/// <summary>How a C# type travels between Godot and C#.</summary>
internal enum MarshalKind
{
    Unsupported,
    Bool,
    /// <summary>Any integer type. Godot passes a 64 bit integer.</summary>
    Integer,
    /// <summary>An enum. Godot passes a 64 bit integer.</summary>
    Enum,
    /// <summary>float. Godot passes a double.</summary>
    Single,
    Double,
    String,
    StringName,
    NodePath,
    /// <summary>A struct of the bindings with the same layout as Godot's type, such as Vector3.</summary>
    Struct,
    /// <summary>A class deriving from GodotObject. Godot passes the address of the object.</summary>
    Object,
    /// <summary>Godot.Collections.Array or Array&lt;T&gt;. Godot passes the address of its array.</summary>
    Array,
    /// <summary>Godot.Collections.Dictionary or Dictionary&lt;TKey, TValue&gt;. Godot passes the address of its dictionary.</summary>
    Dictionary,
    /// <summary>A C# array that stands for a packed array of numbers or value types, such as byte[] or Vector3[]. It is copied.</summary>
    PackedArray,
    /// <summary>string[], which stands for a PackedStringArray. It is copied.</summary>
    PackedStringArray,
    /// <summary>Godot.Callable.</summary>
    Callable,
    /// <summary>Godot.Signal.</summary>
    Signal,
    /// <summary>Godot.Variant: any value. Godot passes the address of its Variant.</summary>
    Variant,
    /// <summary>A pointer to memory of the engine, in a virtual method of the engine only. Godot passes the pointer.</summary>
    Pointer,
}

/// <summary>
/// What the generator knows about one C# type: how to read it from and write it
/// to the address Godot gives, and which Variant type it is.
/// </summary>
internal readonly struct TypeMarshal
{
    public const string BindingsAssembly = "GodotIL2X.Bindings";
    private const string Helper = "global::Godot.NativeInterop.GodotMarshal";

    public readonly MarshalKind Kind;
    /// <summary>The type as written in generated code, such as "float" or "global::Godot.Vector3".</summary>
    public readonly string TypeName;
    /// <summary>Variant.Type of extension_api.json.</summary>
    public readonly int VariantType;
    /// <summary>GDExtensionClassMethodArgumentMetadata: the exact number type, or 0.</summary>
    public readonly int Metadata;

    private TypeMarshal(MarshalKind kind, string typeName, int variantType, int metadata)
    {
        Kind = kind;
        TypeName = typeName;
        VariantType = variantType;
        Metadata = metadata;
    }

    /// <summary>True for a type Godot has a value for: what a property, a method or a signal of a C# class can use.</summary>
    public bool IsSupported => Kind != MarshalKind.Unsupported && Kind != MarshalKind.Pointer;

    /// <summary>True for a type a virtual method of the engine can have: a value of Godot or a pointer.</summary>
    public bool IsSupportedInVirtual => Kind != MarshalKind.Unsupported;

    /// <summary>True for Array&lt;T&gt; and Dictionary&lt;TKey, TValue&gt;, which wrap the collection Godot passes.</summary>
    public bool IsGenericCollection => (Kind == MarshalKind.Array || Kind == MarshalKind.Dictionary) && TypeName.IndexOf('<') >= 0;

    public static TypeMarshal For(ITypeSymbol type)
    {
        string name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean: return new TypeMarshal(MarshalKind.Bool, name, 1, 0);
            case SpecialType.System_SByte: return new TypeMarshal(MarshalKind.Integer, name, 2, 1);
            case SpecialType.System_Int16: return new TypeMarshal(MarshalKind.Integer, name, 2, 2);
            case SpecialType.System_Int32: return new TypeMarshal(MarshalKind.Integer, name, 2, 3);
            case SpecialType.System_Int64: return new TypeMarshal(MarshalKind.Integer, name, 2, 4);
            case SpecialType.System_Byte: return new TypeMarshal(MarshalKind.Integer, name, 2, 5);
            case SpecialType.System_UInt16: return new TypeMarshal(MarshalKind.Integer, name, 2, 6);
            case SpecialType.System_UInt32: return new TypeMarshal(MarshalKind.Integer, name, 2, 7);
            case SpecialType.System_UInt64: return new TypeMarshal(MarshalKind.Integer, name, 2, 8);
            case SpecialType.System_Single: return new TypeMarshal(MarshalKind.Single, name, 3, 9);
            case SpecialType.System_Double: return new TypeMarshal(MarshalKind.Double, name, 3, 10);
            case SpecialType.System_String: return new TypeMarshal(MarshalKind.String, name, 4, 0);
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            return new TypeMarshal(MarshalKind.Enum, name, 2, 0);
        }

        if (type is IPointerTypeSymbol)
        {
            return new TypeMarshal(MarshalKind.Pointer, name, 2, 0);
        }

        if (type is IArrayTypeSymbol array && array.Rank == 1)
        {
            ITypeSymbol element = array.ElementType;
            int packed = 0;
            switch (element.SpecialType)
            {
                case SpecialType.System_Byte: packed = 29; break;
                case SpecialType.System_Int32: packed = 30; break;
                case SpecialType.System_Int64: packed = 31; break;
                case SpecialType.System_Single: packed = 32; break;
                case SpecialType.System_Double: packed = 33; break;
                case SpecialType.System_String:
                    return new TypeMarshal(MarshalKind.PackedStringArray, name, 34, 0);
            }
            if (packed == 0 && element is INamedTypeSymbol elementStruct && elementStruct.TypeKind == TypeKind.Struct && IsInBindings(elementStruct) && elementStruct.ContainingType == null)
            {
                switch (elementStruct.Name)
                {
                    case "Vector2": packed = 35; break;
                    case "Vector3": packed = 36; break;
                    case "Color": packed = 37; break;
                    case "Vector4": packed = 38; break;
                }
            }
            if (packed != 0)
            {
                // The type name is that of the element: the helpers are generic over it.
                return new TypeMarshal(MarshalKind.PackedArray, element.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), packed, 0);
            }
            return new TypeMarshal(MarshalKind.Unsupported, name, 0, 0);
        }

        if (type is INamedTypeSymbol named && IsInBindings(named) && named.ContainingType == null)
        {
            if (named.TypeKind == TypeKind.Class && named.ContainingNamespace?.Name == "Collections")
            {
                switch (named.Name)
                {
                    case "Array": return new TypeMarshal(MarshalKind.Array, name, 28, 0);
                    case "Dictionary": return new TypeMarshal(MarshalKind.Dictionary, name, 27, 0);
                }
            }
            else if (named.TypeKind == TypeKind.Class)
            {
                switch (named.Name)
                {
                    case "StringName": return new TypeMarshal(MarshalKind.StringName, name, 21, 0);
                    case "NodePath": return new TypeMarshal(MarshalKind.NodePath, name, 22, 0);
                }
            }
            else if (named.TypeKind == TypeKind.Struct && named.Name == "Callable")
            {
                return new TypeMarshal(MarshalKind.Callable, name, 25, 0);
            }
            else if (named.TypeKind == TypeKind.Struct && named.Name == "Signal")
            {
                return new TypeMarshal(MarshalKind.Signal, name, 26, 0);
            }
            else if (named.TypeKind == TypeKind.Struct && named.Name == "Variant")
            {
                return new TypeMarshal(MarshalKind.Variant, name, 0, 0);
            }
            else if (named.TypeKind == TypeKind.Struct)
            {
                int variantType = StructVariantType(named.Name);
                if (variantType != 0)
                {
                    return new TypeMarshal(MarshalKind.Struct, name, variantType, 0);
                }
            }
        }

        if (type.TypeKind == TypeKind.Class && DerivesFromGodotObject(type))
        {
            return new TypeMarshal(MarshalKind.Object, name, 24, 0);
        }
        return new TypeMarshal(MarshalKind.Unsupported, name, 0, 0);
    }

    /// <summary>The Variant type of a struct of the bindings, by its C# name. 0 when it is not one.</summary>
    private static int StructVariantType(string name)
    {
        switch (name)
        {
            case "Vector2": return 5;
            case "Vector2I": return 6;
            case "Rect2": return 7;
            case "Rect2I": return 8;
            case "Vector3": return 9;
            case "Vector3I": return 10;
            case "Transform2D": return 11;
            case "Vector4": return 12;
            case "Vector4I": return 13;
            case "Plane": return 14;
            case "Quaternion": return 15;
            case "Aabb": return 16;
            case "Basis": return 17;
            case "Transform3D": return 18;
            case "Projection": return 19;
            case "Color": return 20;
            case "Rid": return 23;
            default: return 0;
        }
    }

    public static bool IsInBindings(ISymbol symbol)
    {
        return symbol.ContainingAssembly != null && symbol.ContainingAssembly.Name == BindingsAssembly;
    }

    public static bool DerivesFromGodotObject(ITypeSymbol type)
    {
        for (ITypeSymbol? current = type; current != null; current = current.BaseType)
        {
            if (current.Name == "GodotObject" && IsInBindings(current) && current.ContainingNamespace?.Name == "Godot")
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>An expression that reads the value at the address <paramref name="address"/> (a void*).</summary>
    public string Read(string address)
    {
        switch (Kind)
        {
            case MarshalKind.Bool: return "*(byte*)" + address + " != 0";
            // The parentheses matter: "(Type)*x" is a multiplication when Type is not a keyword.
            case MarshalKind.Integer: return "(" + TypeName + ")(*(long*)" + address + ")";
            case MarshalKind.Enum: return "(" + TypeName + ")(*(long*)" + address + ")";
            case MarshalKind.Single: return "(float)*(double*)" + address;
            case MarshalKind.Double: return "*(double*)" + address;
            case MarshalKind.String: return Helper + ".ReadString(" + address + ")";
            case MarshalKind.StringName: return Helper + ".ReadStringName(" + address + ")";
            case MarshalKind.NodePath: return Helper + ".ReadNodePath(" + address + ")";
            case MarshalKind.Struct: return "*(" + TypeName + "*)" + address;
            case MarshalKind.Object: return "(" + TypeName + ")" + Helper + ".ReadObject(" + address + ")";
            case MarshalKind.Array:
                return IsGenericCollection ? "new " + TypeName + "(" + Helper + ".ReadArray(" + address + "))" : Helper + ".ReadArray(" + address + ")";
            case MarshalKind.Dictionary:
                return IsGenericCollection ? "new " + TypeName + "(" + Helper + ".ReadDictionary(" + address + "))" : Helper + ".ReadDictionary(" + address + ")";
            case MarshalKind.PackedArray: return Helper + ".ReadPackedArray<" + TypeName + ">(" + VariantType + ", " + address + ")";
            case MarshalKind.PackedStringArray: return Helper + ".ReadPackedStringArray(" + address + ")";
            case MarshalKind.Callable: return Helper + ".ReadCallable(" + address + ")";
            case MarshalKind.Signal: return Helper + ".ReadSignal(" + address + ")";
            case MarshalKind.Variant: return Helper + ".ReadVariant(" + address + ")";
            case MarshalKind.Pointer: return "(" + TypeName + ")(*(void**)" + address + ")";
            default: return "default";
        }
    }

    /// <summary>A statement that writes <paramref name="value"/> to the address <paramref name="address"/> (a void*).</summary>
    public string Write(string address, string value)
    {
        switch (Kind)
        {
            case MarshalKind.Bool: return "*(byte*)" + address + " = (byte)((" + value + ") ? 1 : 0);";
            case MarshalKind.Integer: return "*(long*)" + address + " = (long)(" + value + ");";
            case MarshalKind.Enum: return "*(long*)" + address + " = (long)(" + value + ");";
            case MarshalKind.Single: return "*(double*)" + address + " = " + value + ";";
            case MarshalKind.Double: return "*(double*)" + address + " = " + value + ";";
            case MarshalKind.String: return Helper + ".WriteString(" + address + ", " + value + ");";
            case MarshalKind.StringName: return Helper + ".WriteStringName(" + address + ", " + value + ");";
            case MarshalKind.NodePath: return Helper + ".WriteNodePath(" + address + ", " + value + ");";
            case MarshalKind.Struct: return "*(" + TypeName + "*)" + address + " = " + value + ";";
            case MarshalKind.Object: return Helper + ".WriteObject(" + address + ", " + value + ");";
            case MarshalKind.Array:
                return Helper + ".WriteArray(" + address + ", " + (IsGenericCollection ? "(global::Godot.Collections.Array)(" + value + ")" : value) + ");";
            case MarshalKind.Dictionary:
                return Helper + ".WriteDictionary(" + address + ", " + (IsGenericCollection ? "(global::Godot.Collections.Dictionary)(" + value + ")" : value) + ");";
            case MarshalKind.PackedArray: return Helper + ".WritePackedArray<" + TypeName + ">(" + VariantType + ", " + address + ", " + value + ");";
            case MarshalKind.PackedStringArray: return Helper + ".WritePackedStringArray(" + address + ", " + value + ");";
            case MarshalKind.Callable: return Helper + ".WriteCallable(" + address + ", " + value + ");";
            case MarshalKind.Signal: return Helper + ".WriteSignal(" + address + ", " + value + ");";
            case MarshalKind.Variant: return Helper + ".WriteVariant(" + address + ", " + value + ");";
            case MarshalKind.Pointer: return "*(void**)" + address + " = (void*)(" + value + ");";
            default: return ";";
        }
    }
}
