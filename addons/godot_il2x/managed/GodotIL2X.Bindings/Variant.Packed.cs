using System;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// Packed arrays. A <see cref="Variant"/> made from a C# array holds a packed array of
/// Godot with a copy of the elements, taken at that moment; reading it gives a new C#
/// array each time. So a change to the C# array afterwards is not in the Variant.
/// </summary>
public readonly unsafe partial struct Variant
{
    /// <summary>A Variant that holds the packed array, which is given up to it.</summary>
    private static Variant FromPacked(Type type, NativePacked packed)
    {
        NativeVariant native;
        Marshalling.VariantFromType((int)type)(&native, &packed);
        Marshalling.Destroy((int)type, &packed);
        Variant result = new Variant(type, default, new NativeVariantOwner(&native));
        Native.VariantDestroy(&native);
        return result;
    }

    private static Variant FromPacked<T>(Type type, ReadOnlySpan<T> from) where T : unmanaged
    {
        return FromPacked(type, PackedArrays.New((int)type, from));
    }

    private T[] ToPacked<T>(Type type) where T : unmanaged
    {
        // Godot converts: the packed array itself, an Array of fitting values, or else an empty one.
        NativePacked packed = ConvertNative<NativePacked>(type);
        return PackedArrays.TakeArray<T>((int)type, &packed);
    }

    public static Variant CreateFrom(ReadOnlySpan<byte> from) => FromPacked(Type.PackedByteArray, from);

    public static Variant CreateFrom(ReadOnlySpan<int> from) => FromPacked(Type.PackedInt32Array, from);

    public static Variant CreateFrom(ReadOnlySpan<long> from) => FromPacked(Type.PackedInt64Array, from);

    public static Variant CreateFrom(ReadOnlySpan<float> from) => FromPacked(Type.PackedFloat32Array, from);

    public static Variant CreateFrom(ReadOnlySpan<double> from) => FromPacked(Type.PackedFloat64Array, from);

    public static Variant CreateFrom(ReadOnlySpan<string> from) => FromPacked(Type.PackedStringArray, PackedArrays.New(from));

    public static Variant CreateFrom(ReadOnlySpan<Vector2> from) => FromPacked(Type.PackedVector2Array, from);

    public static Variant CreateFrom(ReadOnlySpan<Vector3> from) => FromPacked(Type.PackedVector3Array, from);

    public static Variant CreateFrom(ReadOnlySpan<Color> from) => FromPacked(Type.PackedColorArray, from);

    public static Variant CreateFrom(ReadOnlySpan<Vector4> from) => FromPacked(Type.PackedVector4Array, from);

    // A null array is an empty packed array, as in Godot's C#.

    public static Variant CreateFrom(byte[]? from) => CreateFrom(new ReadOnlySpan<byte>(from));

    public static Variant CreateFrom(int[]? from) => CreateFrom(new ReadOnlySpan<int>(from));

    public static Variant CreateFrom(long[]? from) => CreateFrom(new ReadOnlySpan<long>(from));

    public static Variant CreateFrom(float[]? from) => CreateFrom(new ReadOnlySpan<float>(from));

    public static Variant CreateFrom(double[]? from) => CreateFrom(new ReadOnlySpan<double>(from));

    public static Variant CreateFrom(string[]? from) => CreateFrom(new ReadOnlySpan<string>(from));

    public static Variant CreateFrom(Vector2[]? from) => CreateFrom(new ReadOnlySpan<Vector2>(from));

    public static Variant CreateFrom(Vector3[]? from) => CreateFrom(new ReadOnlySpan<Vector3>(from));

    public static Variant CreateFrom(Color[]? from) => CreateFrom(new ReadOnlySpan<Color>(from));

    public static Variant CreateFrom(Vector4[]? from) => CreateFrom(new ReadOnlySpan<Vector4>(from));

    public static implicit operator Variant(byte[]? from) => CreateFrom(from);

    public static implicit operator Variant(int[]? from) => CreateFrom(from);

    public static implicit operator Variant(long[]? from) => CreateFrom(from);

    public static implicit operator Variant(float[]? from) => CreateFrom(from);

    public static implicit operator Variant(double[]? from) => CreateFrom(from);

    public static implicit operator Variant(string[]? from) => CreateFrom(from);

    public static implicit operator Variant(Vector2[]? from) => CreateFrom(from);

    public static implicit operator Variant(Vector3[]? from) => CreateFrom(from);

    public static implicit operator Variant(Color[]? from) => CreateFrom(from);

    public static implicit operator Variant(Vector4[]? from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<byte> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<int> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<long> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<float> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<double> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<string> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<Vector2> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<Vector3> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<Color> from) => CreateFrom(from);

    public static implicit operator Variant(ReadOnlySpan<Vector4> from) => CreateFrom(from);

    /// <summary>A new C# array with the bytes of a PackedByteArray. A value Godot cannot convert gives an empty array.</summary>
    public byte[] AsByteArray() => ToPacked<byte>(Type.PackedByteArray);

    public int[] AsInt32Array() => ToPacked<int>(Type.PackedInt32Array);

    public long[] AsInt64Array() => ToPacked<long>(Type.PackedInt64Array);

    public float[] AsFloat32Array() => ToPacked<float>(Type.PackedFloat32Array);

    public double[] AsFloat64Array() => ToPacked<double>(Type.PackedFloat64Array);

    public string[] AsStringArray()
    {
        NativePacked packed = ConvertNative<NativePacked>(Type.PackedStringArray);
        return PackedArrays.TakeStringArray(&packed);
    }

    public Vector2[] AsVector2Array() => ToPacked<Vector2>(Type.PackedVector2Array);

    public Vector3[] AsVector3Array() => ToPacked<Vector3>(Type.PackedVector3Array);

    public Color[] AsColorArray() => ToPacked<Color>(Type.PackedColorArray);

    public Vector4[] AsVector4Array() => ToPacked<Vector4>(Type.PackedVector4Array);

    public static explicit operator byte[](Variant from) => from.AsByteArray();

    public static explicit operator int[](Variant from) => from.AsInt32Array();

    public static explicit operator long[](Variant from) => from.AsInt64Array();

    public static explicit operator float[](Variant from) => from.AsFloat32Array();

    public static explicit operator double[](Variant from) => from.AsFloat64Array();

    public static explicit operator string[](Variant from) => from.AsStringArray();

    public static explicit operator Vector2[](Variant from) => from.AsVector2Array();

    public static explicit operator Vector3[](Variant from) => from.AsVector3Array();

    public static explicit operator Color[](Variant from) => from.AsColorArray();

    public static explicit operator Vector4[](Variant from) => from.AsVector4Array();

    /// <summary>The Variant type of a C# array type that stands for a packed array, or <see cref="Type.Nil"/>.</summary>
    private static Type PackedTypeOf<T>()
    {
        if (typeof(T) == typeof(byte[])) { return Type.PackedByteArray; }
        if (typeof(T) == typeof(int[])) { return Type.PackedInt32Array; }
        if (typeof(T) == typeof(long[])) { return Type.PackedInt64Array; }
        if (typeof(T) == typeof(float[])) { return Type.PackedFloat32Array; }
        if (typeof(T) == typeof(double[])) { return Type.PackedFloat64Array; }
        if (typeof(T) == typeof(string[])) { return Type.PackedStringArray; }
        if (typeof(T) == typeof(Vector2[])) { return Type.PackedVector2Array; }
        if (typeof(T) == typeof(Vector3[])) { return Type.PackedVector3Array; }
        if (typeof(T) == typeof(Color[])) { return Type.PackedColorArray; }
        if (typeof(T) == typeof(Vector4[])) { return Type.PackedVector4Array; }
        return Type.Nil;
    }

    /// <summary>The value as a C# array of the packed array type <paramref name="type"/>.</summary>
    private object AsPacked(Type type)
    {
        switch (type)
        {
            case Type.PackedByteArray: return AsByteArray();
            case Type.PackedInt32Array: return AsInt32Array();
            case Type.PackedInt64Array: return AsInt64Array();
            case Type.PackedFloat32Array: return AsFloat32Array();
            case Type.PackedFloat64Array: return AsFloat64Array();
            case Type.PackedStringArray: return AsStringArray();
            case Type.PackedVector2Array: return AsVector2Array();
            case Type.PackedVector3Array: return AsVector3Array();
            case Type.PackedColorArray: return AsColorArray();
            default: return AsVector4Array();
        }
    }
}
