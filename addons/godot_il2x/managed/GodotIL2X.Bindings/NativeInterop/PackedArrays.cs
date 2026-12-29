using System;
using System.Runtime.InteropServices;

namespace Godot.NativeInterop;

/// <summary>
/// Room for one packed array of Godot (PackedByteArray, PackedVector3Array, ...).
/// All zero is an empty one. The generator writes a check of the size at init.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativePacked
{
    public nint A;
    public nint B;
}

/// <summary>
/// Godot's packed arrays as C# arrays.
///
/// A packed array is always copied on its way between C# and Godot: a C# array (or span)
/// handed to Godot becomes a new packed array with the same elements, and a packed array
/// Godot returns becomes a new C# array. Neither side sees what the other does to its
/// copy afterwards. The numbers and the vector types are copied as one block of memory;
/// strings one by one.
/// </summary>
internal static unsafe class PackedArrays
{
    private const int First = Marshalling.TypePackedByteArray;
    private const int Count = 10;

    private static BuiltinMethod[] s_size = null!;
    private static BuiltinMethod[] s_resize = null!;
    // delegate* unmanaged[Cdecl]<void*, long, void*>: the address of one element.
    private static nint[] s_index = null!;
    private static nint[] s_indexConst = null!;

    internal static void Init()
    {
        // In the order of Godot's Variant types, from PackedByteArray on.
        string[] names = { "byte", "int32", "int64", "float32", "float64", "string", "vector2", "vector3", "color", "vector4" };
        long[] sizeHashes =
        {
            BuiltinHash.PackedByteArray_size, BuiltinHash.PackedInt32Array_size, BuiltinHash.PackedInt64Array_size,
            BuiltinHash.PackedFloat32Array_size, BuiltinHash.PackedFloat64Array_size, BuiltinHash.PackedStringArray_size,
            BuiltinHash.PackedVector2Array_size, BuiltinHash.PackedVector3Array_size, BuiltinHash.PackedColorArray_size,
            BuiltinHash.PackedVector4Array_size,
        };
        long[] resizeHashes =
        {
            BuiltinHash.PackedByteArray_resize, BuiltinHash.PackedInt32Array_resize, BuiltinHash.PackedInt64Array_resize,
            BuiltinHash.PackedFloat32Array_resize, BuiltinHash.PackedFloat64Array_resize, BuiltinHash.PackedStringArray_resize,
            BuiltinHash.PackedVector2Array_resize, BuiltinHash.PackedVector3Array_resize, BuiltinHash.PackedColorArray_resize,
            BuiltinHash.PackedVector4Array_resize,
        };
        s_size = new BuiltinMethod[Count];
        s_resize = new BuiltinMethod[Count];
        s_index = new nint[Count];
        s_indexConst = new nint[Count];
        for (int i = 0; i < Count; i++)
        {
            s_size[i] = new BuiltinMethod(First + i, "size", sizeHashes[i]);
            s_resize[i] = new BuiltinMethod(First + i, "resize", resizeHashes[i]);
            s_index[i] = (nint)Native.Proc("packed_" + names[i] + "_array_operator_index");
            s_indexConst[i] = (nint)Native.Proc("packed_" + names[i] + "_array_operator_index_const");
        }
    }

    private static long Size(int type, NativePacked* packed)
    {
        return s_size[type - First].Int(packed);
    }

    /// <summary>A new packed array of Godot with <paramref name="count"/> elements, which the caller fills and destroys.</summary>
    private static NativePacked NewOfSize(int type, int count)
    {
        NativePacked packed = default;
        Marshalling.NewBuiltin(type, &packed);
        if (count > 0)
        {
            long size = count;
            long error = 0;
            s_resize[type - First].Call(&packed, &error, &size);
            if (error != 0 || Size(type, &packed) != count)
            {
                Marshalling.Destroy(type, &packed);
                throw new OutOfMemoryException("Godot could not make a packed array of " + count.ToString() + " elements.");
            }
        }
        return packed;
    }

    /// <summary>
    /// A new packed array of Godot with a copy of the elements. The caller destroys it
    /// (<see cref="Marshalling.Destroy"/>). <typeparamref name="T"/> is the element type of
    /// the packed array type <paramref name="type"/>.
    /// </summary>
    public static NativePacked New<T>(int type, ReadOnlySpan<T> values) where T : unmanaged
    {
        int count = values.Length;
        NativePacked packed = NewOfSize(type, count);
        if (count > 0)
        {
            void* destination = ((delegate* unmanaged[Cdecl]<void*, long, void*>)s_index[type - First])(&packed, 0);
            long bytes = (long)count * sizeof(T);
            fixed (T* source = values)
            {
                Buffer.MemoryCopy(source, destination, bytes, bytes);
            }
        }
        return packed;
    }

    /// <summary>A new PackedStringArray of Godot with a copy of the strings; null is an empty string. The caller destroys it.</summary>
    public static NativePacked New(ReadOnlySpan<string> values)
    {
        const int type = Marshalling.TypePackedStringArray;
        int count = values.Length;
        NativePacked packed = NewOfSize(type, count);
        var index = (delegate* unmanaged[Cdecl]<void*, long, void*>)s_index[type - First];
        for (int i = 0; i < count; i++)
        {
            Marshalling.WriteString(index(&packed, i), values[i]);
        }
        return packed;
    }

    /// <summary>A new C# array with a copy of the elements of the packed array at the given address.</summary>
    public static T[] ToArray<T>(int type, NativePacked* packed) where T : unmanaged
    {
        long count = Size(type, packed);
        if (count <= 0)
        {
            return System.Array.Empty<T>();
        }
        var result = new T[count];
        void* source = ((delegate* unmanaged[Cdecl]<void*, long, void*>)s_indexConst[type - First])(packed, 0);
        long bytes = count * sizeof(T);
        fixed (T* destination = result)
        {
            Buffer.MemoryCopy(source, destination, bytes, bytes);
        }
        return result;
    }

    /// <summary>A new C# array with the strings of the PackedStringArray at the given address.</summary>
    public static string[] ToStringArray(NativePacked* packed)
    {
        const int type = Marshalling.TypePackedStringArray;
        long count = Size(type, packed);
        if (count <= 0)
        {
            return System.Array.Empty<string>();
        }
        var result = new string[count];
        var index = (delegate* unmanaged[Cdecl]<void*, long, void*>)s_indexConst[type - First];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = Marshalling.ToManagedString(index(packed, i));
        }
        return result;
    }

    /// <summary>As <see cref="ToArray"/>, for a packed array the caller owns: it is destroyed.</summary>
    public static T[] TakeArray<T>(int type, NativePacked* packed) where T : unmanaged
    {
        T[] result = ToArray<T>(type, packed);
        Marshalling.Destroy(type, packed);
        *packed = default;
        return result;
    }

    /// <summary>As <see cref="ToStringArray"/>, for a packed array the caller owns: it is destroyed.</summary>
    public static string[] TakeStringArray(NativePacked* packed)
    {
        string[] result = ToStringArray(packed);
        Marshalling.Destroy(Marshalling.TypePackedStringArray, packed);
        *packed = default;
        return result;
    }
}
