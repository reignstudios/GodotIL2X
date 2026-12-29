using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// What the trimmer of an ahead-of-time compiler has to keep of a type that is used as the
/// element of a typed collection: its static constructor, in which a typed collection says
/// how it is made from a <see cref="Variant"/>.
/// </summary>
internal static class Keep
{
    public const DynamicallyAccessedMemberTypes StaticConstructor = DynamicallyAccessedMemberTypes.NonPublicConstructors;
}

/// <summary>Implemented by the typed collections, which are stored in a <see cref="Variant"/> as the collection they wrap.</summary>
internal interface IVariantSource
{
    Variant ToVariant();
}

/// <summary>
/// How a generic type of the bindings (<c>Array&lt;T&gt;</c>, <c>Dictionary&lt;TKey, TValue&gt;</c>)
/// is made from a <see cref="Variant"/>. The type itself fills this in when it is first used,
/// so that nothing has to be found by reflection.
/// </summary>
internal static class GenericConversion<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T>
{
    public static Func<Variant, T>? FromVariant;
    public static Variant.Type VariantType;

    /// <summary>
    /// A typed collection announces itself in its static constructor, which runs when the
    /// type is first used. Code that only has the type parameter makes that happen here.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2059", Justification = "The static constructor of T is kept: T is annotated with NonPublicConstructors.")]
    public static void RunStaticConstructor()
    {
        RuntimeHelpers.RunClassConstructor(typeof(T).TypeHandle);
    }
}

public readonly unsafe partial struct Variant
{
    /// <summary>
    /// A Variant with the value of <paramref name="from"/>, which is of one of the types a
    /// Variant converts from. What the generic collections use for their elements.
    /// </summary>
    public static Variant From<T>(in T from)
    {
        T value = from;
        if (typeof(T) == typeof(Variant)) { return Unsafe.As<T, Variant>(ref value); }
        if (typeof(T) == typeof(bool)) { return CreateFrom(Unsafe.As<T, bool>(ref value)); }
        if (typeof(T) == typeof(int)) { return CreateFrom((long)Unsafe.As<T, int>(ref value)); }
        if (typeof(T) == typeof(long)) { return CreateFrom(Unsafe.As<T, long>(ref value)); }
        if (typeof(T) == typeof(float)) { return CreateFrom((double)Unsafe.As<T, float>(ref value)); }
        if (typeof(T) == typeof(double)) { return CreateFrom(Unsafe.As<T, double>(ref value)); }
        if (typeof(T) == typeof(Vector2)) { return CreateFrom(Unsafe.As<T, Vector2>(ref value)); }
        if (typeof(T) == typeof(Vector3)) { return CreateFrom(Unsafe.As<T, Vector3>(ref value)); }
        if (typeof(T) == typeof(Color)) { return CreateFrom(Unsafe.As<T, Color>(ref value)); }
        if (typeof(T) == typeof(sbyte)) { return CreateFrom((long)Unsafe.As<T, sbyte>(ref value)); }
        if (typeof(T) == typeof(short)) { return CreateFrom((long)Unsafe.As<T, short>(ref value)); }
        if (typeof(T) == typeof(byte)) { return CreateFrom((long)Unsafe.As<T, byte>(ref value)); }
        if (typeof(T) == typeof(ushort)) { return CreateFrom((long)Unsafe.As<T, ushort>(ref value)); }
        if (typeof(T) == typeof(uint)) { return CreateFrom((long)Unsafe.As<T, uint>(ref value)); }
        if (typeof(T) == typeof(ulong)) { return CreateFrom((long)Unsafe.As<T, ulong>(ref value)); }
        if (typeof(T) == typeof(Vector2I)) { return CreateFrom(Unsafe.As<T, Vector2I>(ref value)); }
        if (typeof(T) == typeof(Rect2)) { return CreateFrom(Unsafe.As<T, Rect2>(ref value)); }
        if (typeof(T) == typeof(Rect2I)) { return CreateFrom(Unsafe.As<T, Rect2I>(ref value)); }
        if (typeof(T) == typeof(Vector3I)) { return CreateFrom(Unsafe.As<T, Vector3I>(ref value)); }
        if (typeof(T) == typeof(Transform2D)) { return CreateFrom(Unsafe.As<T, Transform2D>(ref value)); }
        if (typeof(T) == typeof(Vector4)) { return CreateFrom(Unsafe.As<T, Vector4>(ref value)); }
        if (typeof(T) == typeof(Vector4I)) { return CreateFrom(Unsafe.As<T, Vector4I>(ref value)); }
        if (typeof(T) == typeof(Plane)) { return CreateFrom(Unsafe.As<T, Plane>(ref value)); }
        if (typeof(T) == typeof(Quaternion)) { return CreateFrom(Unsafe.As<T, Quaternion>(ref value)); }
        if (typeof(T) == typeof(Aabb)) { return CreateFrom(Unsafe.As<T, Aabb>(ref value)); }
        if (typeof(T) == typeof(Basis)) { return CreateFrom(Unsafe.As<T, Basis>(ref value)); }
        if (typeof(T) == typeof(Transform3D)) { return CreateFrom(Unsafe.As<T, Transform3D>(ref value)); }
        if (typeof(T) == typeof(Projection)) { return CreateFrom(Unsafe.As<T, Projection>(ref value)); }
        if (typeof(T) == typeof(Rid)) { return CreateFrom(Unsafe.As<T, Rid>(ref value)); }
        if (typeof(T) == typeof(Callable)) { return CreateFrom(Unsafe.As<T, Callable>(ref value)); }
        if (typeof(T) == typeof(Signal)) { return CreateFrom(Unsafe.As<T, Signal>(ref value)); }
        if (typeof(T).IsEnum)
        {
            switch (Unsafe.SizeOf<T>())
            {
                case 1: return CreateFrom((long)Unsafe.As<T, sbyte>(ref value));
                case 2: return CreateFrom((long)Unsafe.As<T, short>(ref value));
                case 4: return CreateFrom((long)Unsafe.As<T, int>(ref value));
                default: return CreateFrom(Unsafe.As<T, long>(ref value));
            }
        }

        // A class, or a struct this method does not know.
        object? boxed = value;
        switch (boxed)
        {
            case null: return default;
            case string text: return CreateFrom(text);
            case GodotObject godotObject: return CreateFrom(godotObject);
            case StringName name: return CreateFrom(name);
            case NodePath path: return CreateFrom(path);
            case Godot.Collections.Array array: return CreateFrom(array);
            case Godot.Collections.Dictionary dictionary: return CreateFrom(dictionary);
            case IVariantSource source: return source.ToVariant();
            case byte[] bytes: return CreateFrom(bytes);
            case int[] ints: return CreateFrom(ints);
            case long[] longs: return CreateFrom(longs);
            case float[] floats: return CreateFrom(floats);
            case double[] doubles: return CreateFrom(doubles);
            case string[] strings: return CreateFrom(strings);
            case Vector2[] vectors2: return CreateFrom(vectors2);
            case Vector3[] vectors3: return CreateFrom(vectors3);
            case Color[] colors: return CreateFrom(colors);
            case Vector4[] vectors4: return CreateFrom(vectors4);
        }
        throw new InvalidOperationException("A Variant cannot be made from the type " + typeof(T).Name + ".");
    }

    /// <summary>
    /// The Variant type that stands for <typeparamref name="T"/> in a typed collection, with
    /// the class for a class of Godot. <see cref="Type.Nil"/> for a Variant, which means any type.
    /// </summary>
    internal static Type TypeOf<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T>(out ClassInfo? classInfo)
    {
        classInfo = null;
        if (typeof(T) == typeof(Variant)) { return Type.Nil; }
        if (typeof(T) == typeof(bool)) { return Type.Bool; }
        if (typeof(T) == typeof(int) || typeof(T) == typeof(long) || typeof(T) == typeof(sbyte) || typeof(T) == typeof(short)
            || typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong))
        {
            return Type.Int;
        }
        if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) { return Type.Float; }
        if (typeof(T) == typeof(string)) { return Type.String; }
        if (typeof(T) == typeof(Vector2)) { return Type.Vector2; }
        if (typeof(T) == typeof(Vector2I)) { return Type.Vector2I; }
        if (typeof(T) == typeof(Rect2)) { return Type.Rect2; }
        if (typeof(T) == typeof(Rect2I)) { return Type.Rect2I; }
        if (typeof(T) == typeof(Vector3)) { return Type.Vector3; }
        if (typeof(T) == typeof(Vector3I)) { return Type.Vector3I; }
        if (typeof(T) == typeof(Transform2D)) { return Type.Transform2D; }
        if (typeof(T) == typeof(Vector4)) { return Type.Vector4; }
        if (typeof(T) == typeof(Vector4I)) { return Type.Vector4I; }
        if (typeof(T) == typeof(Plane)) { return Type.Plane; }
        if (typeof(T) == typeof(Quaternion)) { return Type.Quaternion; }
        if (typeof(T) == typeof(Aabb)) { return Type.Aabb; }
        if (typeof(T) == typeof(Basis)) { return Type.Basis; }
        if (typeof(T) == typeof(Transform3D)) { return Type.Transform3D; }
        if (typeof(T) == typeof(Projection)) { return Type.Projection; }
        if (typeof(T) == typeof(Color)) { return Type.Color; }
        if (typeof(T) == typeof(StringName)) { return Type.StringName; }
        if (typeof(T) == typeof(NodePath)) { return Type.NodePath; }
        if (typeof(T) == typeof(Rid)) { return Type.Rid; }
        if (typeof(T) == typeof(Callable)) { return Type.Callable; }
        if (typeof(T) == typeof(Signal)) { return Type.Signal; }
        if (typeof(T) == typeof(Godot.Collections.Array)) { return Type.Array; }
        if (typeof(T) == typeof(Godot.Collections.Dictionary)) { return Type.Dictionary; }
        if (typeof(T).IsEnum) { return Type.Int; }
        if (default(T) != null)
        {
            return Type.Nil;
        }
        Type packed = PackedTypeOf<T>();
        if (packed != Type.Nil)
        {
            return packed;
        }
        if (GenericConversion<T>.VariantType == Type.Nil)
        {
            GenericConversion<T>.RunStaticConstructor();
        }
        if (GenericConversion<T>.VariantType != Type.Nil)
        {
            return GenericConversion<T>.VariantType;
        }
        // A class of Godot, or a C# class that derives from one.
        for (System.Type? type = typeof(T); type != null; type = type.BaseType)
        {
            classInfo = ClassRegistrar.FindByType(type);
            if (classInfo != null)
            {
                return Type.Object;
            }
        }
        return Type.Nil;
    }

    /// <summary>The value of an enum type from a number.</summary>
    private static T EnumFromInt64<T>(long number)
    {
        switch (Unsafe.SizeOf<T>())
        {
            case 1:
            {
                sbyte small = (sbyte)number;
                return Unsafe.As<sbyte, T>(ref small);
            }
            case 2:
            {
                short medium = (short)number;
                return Unsafe.As<short, T>(ref medium);
            }
            case 4:
            {
                int normal = (int)number;
                return Unsafe.As<int, T>(ref normal);
            }
            default:
                return Unsafe.As<long, T>(ref number);
        }
    }

    /// <summary>The conversions of <see cref="As{T}"/> to the types that are not value types of Godot.</summary>
    private bool TryAsOther<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T>(out T result)
    {
        if (typeof(T) == typeof(Godot.Collections.Array))
        {
            result = (T)(object)AsGodotArray()!;
            return true;
        }
        if (typeof(T) == typeof(Godot.Collections.Dictionary))
        {
            result = (T)(object)AsGodotDictionary()!;
            return true;
        }
        if (typeof(T).IsEnum)
        {
            result = EnumFromInt64<T>(AsInt64());
            return true;
        }
        if (typeof(T) == typeof(Callable))
        {
            Callable callable = AsCallable();
            result = Unsafe.As<Callable, T>(ref callable);
            return true;
        }
        if (typeof(T) == typeof(Signal))
        {
            Signal signal = AsSignal();
            result = Unsafe.As<Signal, T>(ref signal);
            return true;
        }
        if (_type == Type.Object && _object is T typed)
        {
            result = typed;
            return true;
        }
        if (default(T) == null)
        {
            Type packed = PackedTypeOf<T>();
            if (packed != Type.Nil)
            {
                result = (T)AsPacked(packed);
                return true;
            }
            Func<Variant, T>? convert = GenericConversion<T>.FromVariant;
            if (convert == null)
            {
                GenericConversion<T>.RunStaticConstructor();
                convert = GenericConversion<T>.FromVariant;
            }
            if (convert != null)
            {
                result = convert(this);
                return true;
            }
        }
        result = default!;
        return false;
    }

    // ---- Arrays and dictionaries ----

    public static Variant CreateFrom(Godot.Collections.Array? from) => from == null ? default : new Variant(Type.Array, default, from);

    public static Variant CreateFrom(Godot.Collections.Dictionary? from) => from == null ? default : new Variant(Type.Dictionary, default, from);

    public static implicit operator Variant(Godot.Collections.Array? from) => CreateFrom(from);

    public static implicit operator Variant(Godot.Collections.Dictionary? from) => CreateFrom(from);

    public static explicit operator Godot.Collections.Array?(Variant from) => from.AsGodotArray();

    public static explicit operator Godot.Collections.Dictionary?(Variant from) => from.AsGodotDictionary();

    /// <summary>
    /// The array: the same array of Godot, not a copy. Null for no value. A value of another
    /// type that Godot converts to an array (a packed array) gives a new array.
    /// </summary>
    public Godot.Collections.Array? AsGodotArray()
    {
        switch (_type)
        {
            case Type.Nil: return null;
            case Type.Array: return (Godot.Collections.Array)_object!;
            default: return new Godot.Collections.Array(ConvertNative<nint>(Type.Array));
        }
    }

    /// <summary>The dictionary: the same dictionary of Godot, not a copy. Null for no value.</summary>
    public Godot.Collections.Dictionary? AsGodotDictionary()
    {
        switch (_type)
        {
            case Type.Nil: return null;
            case Type.Dictionary: return (Godot.Collections.Dictionary)_object!;
            default: return new Godot.Collections.Dictionary(ConvertNative<nint>(Type.Dictionary));
        }
    }

    /// <summary>The array, seen as a list of <typeparamref name="T"/>. Null for no value.</summary>
    public Godot.Collections.Array<T>? AsGodotArray<[DynamicallyAccessedMembers(Keep.StaticConstructor)] T>()
    {
        Godot.Collections.Array? array = AsGodotArray();
        return array == null ? null : new Godot.Collections.Array<T>(array);
    }

    /// <summary>The dictionary, seen with typed keys and values. Null for no value.</summary>
    public Godot.Collections.Dictionary<TKey, TValue>? AsGodotDictionary<[DynamicallyAccessedMembers(Keep.StaticConstructor)] TKey, [DynamicallyAccessedMembers(Keep.StaticConstructor)] TValue>()
    {
        Godot.Collections.Dictionary? dictionary = AsGodotDictionary();
        return dictionary == null ? null : new Godot.Collections.Dictionary<TKey, TValue>(dictionary);
    }
}
