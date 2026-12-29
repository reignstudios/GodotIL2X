using System;
using System.Text;

namespace Godot.NativeInterop;

/// <summary>
/// Conversions between C# values and Godot's own types.
///
/// A Godot String, StringName or NodePath is one pointer-sized value, carried
/// here as <see cref="nint"/>. Whoever creates one destroys it. Godot is handed
/// the address of a local copy, which lives on the stack and never moves.
/// </summary>
internal static unsafe class Marshalling
{
    // Variant.Type, as in extension_api.json.
    public const int TypeNil = 0;
    public const int TypeString = 4;
    public const int TypeStringName = 21;
    public const int TypeNodePath = 22;
    public const int TypeObject = 24;
    public const int TypeCallable = 25;
    public const int TypeSignal = 26;
    public const int TypeDictionary = 27;
    public const int TypeArray = 28;
    public const int TypePackedByteArray = 29;
    public const int TypePackedInt32Array = 30;
    public const int TypePackedInt64Array = 31;
    public const int TypePackedFloat32Array = 32;
    public const int TypePackedFloat64Array = 33;
    public const int TypePackedStringArray = 34;
    public const int TypePackedVector2Array = 35;
    public const int TypePackedVector3Array = 36;
    public const int TypePackedColorArray = 37;
    public const int TypePackedVector4Array = 38;
    public const int TypeMax = 39;

    // Constructor numbers of extension_api.json.
    private const int StringFromStringName = 2;
    private const int StringFromNodePath = 3;
    private const int NodePathFromString = 2;
    private const int StringNameFromStringName = 1;
    private const int NodePathFromNodePath = 1;

    private static nint[] s_variantFromType = null!;
    private static nint[] s_variantToType = null!;
    private static nint[] s_destructors = null!;
    private static nint[] s_defaultConstructors = null!;
    private static nint[] s_copyConstructors = null!;
    private static bool[] s_destructorKnown = null!;

    private static delegate* unmanaged[Cdecl]<void*, void> s_stringNameDestroy;
    private static delegate* unmanaged[Cdecl]<void*, void> s_nodePathDestroy;
    private static delegate* unmanaged[Cdecl]<void*, void**, void> s_stringFromStringName;
    private static delegate* unmanaged[Cdecl]<void*, void**, void> s_stringFromNodePath;
    private static delegate* unmanaged[Cdecl]<void*, void**, void> s_nodePathFromString;
    private static delegate* unmanaged[Cdecl]<void*, void**, void> s_stringNameCopy;
    private static delegate* unmanaged[Cdecl]<void*, void**, void> s_nodePathCopy;

    /// <summary>Called once at init, after <see cref="Native.Load"/>.</summary>
    public static void Init()
    {
        s_variantFromType = new nint[TypeMax];
        s_variantToType = new nint[TypeMax];
        s_destructors = new nint[TypeMax];
        s_destructorKnown = new bool[TypeMax];
        s_defaultConstructors = new nint[TypeMax];
        s_copyConstructors = new nint[TypeMax];

        s_stringNameDestroy = (delegate* unmanaged[Cdecl]<void*, void>)Native.VariantGetPtrDestructor(TypeStringName);
        s_nodePathDestroy = (delegate* unmanaged[Cdecl]<void*, void>)Native.VariantGetPtrDestructor(TypeNodePath);
        s_stringFromStringName = (delegate* unmanaged[Cdecl]<void*, void**, void>)Native.VariantGetPtrConstructor(TypeString, StringFromStringName);
        s_stringFromNodePath = (delegate* unmanaged[Cdecl]<void*, void**, void>)Native.VariantGetPtrConstructor(TypeString, StringFromNodePath);
        s_nodePathFromString = (delegate* unmanaged[Cdecl]<void*, void**, void>)Native.VariantGetPtrConstructor(TypeNodePath, NodePathFromString);
        s_stringNameCopy = (delegate* unmanaged[Cdecl]<void*, void**, void>)Native.VariantGetPtrConstructor(TypeStringName, StringNameFromStringName);
        s_nodePathCopy = (delegate* unmanaged[Cdecl]<void*, void**, void>)Native.VariantGetPtrConstructor(TypeNodePath, NodePathFromNodePath);
    }

    // ---- Variant <-> typed value ----

    /// <summary>void (*)(Variant *r_dest, T *p_value)</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void> VariantFromType(int type)
    {
        nint function = s_variantFromType[type];
        if (function == 0)
        {
            function = (nint)Native.GetVariantFromTypeConstructor(type);
            s_variantFromType[type] = function;
        }
        return (delegate* unmanaged[Cdecl]<void*, void*, void>)function;
    }

    /// <summary>void (*)(T *r_dest, Variant *p_value)</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void> VariantToType(int type)
    {
        nint function = s_variantToType[type];
        if (function == 0)
        {
            function = (nint)Native.GetVariantToTypeConstructor(type);
            s_variantToType[type] = function;
        }
        return (delegate* unmanaged[Cdecl]<void*, void*, void>)function;
    }

    /// <summary>Godot's destructor of a built-in type, or 0 for the types that need none.</summary>
    public static nint Destructor(int type)
    {
        if (!s_destructorKnown[type])
        {
            s_destructors[type] = (nint)Native.VariantGetPtrDestructor(type);
            s_destructorKnown[type] = true;
        }
        return s_destructors[type];
    }

    /// <summary>Destroys a value of a built-in type. Does nothing for the types that need no destructor.</summary>
    public static void Destroy(int type, void* value)
    {
        nint function = Destructor(type);
        if (function != 0)
        {
            ((delegate* unmanaged[Cdecl]<void*, void>)function)(value);
        }
    }

    // ---- Built-in types that are one pointer: Array, Dictionary, the packed arrays ----

    /// <summary>A new, empty value of a built-in type that is one pointer. The caller destroys it.</summary>
    public static nint NewBuiltin(int type)
    {
        nint value = 0;
        NewBuiltin(type, &value);
        return value;
    }

    /// <summary>As <see cref="NewBuiltin(int)"/>, for a type of any size, into memory that holds no value yet.</summary>
    public static void NewBuiltin(int type, void* destination)
    {
        nint function = s_defaultConstructors[type];
        if (function == 0)
        {
            // Constructor 0 of every built-in type takes no arguments.
            function = (nint)Native.VariantGetPtrConstructor(type, 0);
            s_defaultConstructors[type] = function;
        }
        ((delegate* unmanaged[Cdecl]<void*, void**, void>)function)(destination, null);
    }

    /// <summary>
    /// Another reference to the value at the given address: an Array or a Dictionary shares
    /// its elements, a packed array shares them until one of the two is changed.
    /// The caller destroys it.
    /// </summary>
    public static nint CopyBuiltin(int type, void* source)
    {
        nint value = 0;
        CopyBuiltin(type, source, &value);
        return value;
    }

    /// <summary>As <see cref="CopyBuiltin(int, void*)"/>, for a type of any size, into memory that holds no value yet.</summary>
    public static void CopyBuiltin(int type, void* source, void* destination)
    {
        nint function = s_copyConstructors[type];
        if (function == 0)
        {
            // Constructor 1 of every built-in type copies a value of the same type.
            function = (nint)Native.VariantGetPtrConstructor(type, 1);
            s_copyConstructors[type] = function;
        }
        void** arguments = stackalloc void*[1];
        arguments[0] = source;
        ((delegate* unmanaged[Cdecl]<void*, void**, void>)function)(destination, arguments);
    }

    // ---- Calls with a variable number of arguments ----

    /// <summary>
    /// Calls a method of Godot that takes any number of arguments, all as Variants:
    /// first the fixed ones (up to three), then <paramref name="arguments"/>.
    /// A call Godot refuses is reported as an error and gives no value.
    /// </summary>
    /// <summary>
    /// Calls a method of a value of Godot by its name, as a script does: <c>call</c> or
    /// <c>emit</c> and the like, which take any number of arguments.
    /// </summary>
    public static Variant CallVariant(NativeVariant* self, StringName method, ReadOnlySpan<Variant> arguments, string what)
    {
        const int OnStack = 8;
        int count = arguments.Length;
        void* heap = null;
        NativeVariant* variants;
        void** pointers;
        if (count <= OnStack)
        {
            NativeVariant* stackVariants = stackalloc NativeVariant[count + 1];
            void** stackPointers = stackalloc void*[count + 1];
            variants = stackVariants;
            pointers = stackPointers;
        }
        else
        {
            heap = System.Runtime.InteropServices.NativeMemory.Alloc((nuint)(count + 1), (nuint)(sizeof(NativeVariant) + sizeof(void*)));
            variants = (NativeVariant*)heap;
            pointers = (void**)(variants + count + 1);
        }
        for (int i = 0; i < count; i++)
        {
            arguments[i].ToNative(&variants[i]);
            pointers[i] = &variants[i];
        }
        nint name = method.NativeValue;
        NativeVariant result = default;
        GDExtensionCallError error = default;
        Native.VariantCall(self, &name, pointers, count, &result, &error);
        GC.KeepAlive(method);
        for (int i = 0; i < count; i++)
        {
            Native.VariantDestroy(&variants[i]);
        }
        if (heap != null)
        {
            System.Runtime.InteropServices.NativeMemory.Free(heap);
        }
        if (error.Error != 0)
        {
            ErrorReporting.PrintError("The call of " + (string)method + " of " + what + " failed: " + DescribeCallError(error));
            return default;
        }
        return Variant.TakeNative(&result);
    }

    public static Variant CallVararg(void* bind, void* instance, string method, ReadOnlySpan<Variant> arguments, int fixedCount, Variant fixed0 = default, Variant fixed1 = default, Variant fixed2 = default)
    {
        const int OnStack = 16;
        int count = fixedCount + arguments.Length;
        NativeVariant* variants;
        void** pointers;
        void* heap = null;
        if (count <= OnStack)
        {
            NativeVariant* stackVariants = stackalloc NativeVariant[count + 1];
            void** stackPointers = stackalloc void*[count + 1];
            variants = stackVariants;
            pointers = stackPointers;
        }
        else
        {
            heap = System.Runtime.InteropServices.NativeMemory.Alloc((nuint)count, (nuint)(sizeof(NativeVariant) + sizeof(void*)));
            variants = (NativeVariant*)heap;
            pointers = (void**)(variants + count);
        }

        if (fixedCount > 0)
        {
            fixed0.ToNative(&variants[0]);
        }
        if (fixedCount > 1)
        {
            fixed1.ToNative(&variants[1]);
        }
        if (fixedCount > 2)
        {
            fixed2.ToNative(&variants[2]);
        }
        for (int i = fixedCount; i < count; i++)
        {
            arguments[i - fixedCount].ToNative(&variants[i]);
        }
        for (int i = 0; i < count; i++)
        {
            pointers[i] = &variants[i];
        }

        NativeVariant result = default;
        GDExtensionCallError error = default;
        Native.ObjectMethodBindCall(bind, instance, pointers, count, &result, &error);

        for (int i = 0; i < count; i++)
        {
            Native.VariantDestroy(&variants[i]);
        }
        if (heap != null)
        {
            System.Runtime.InteropServices.NativeMemory.Free(heap);
        }
        if (error.Error != 0)
        {
            ErrorReporting.PrintError("The call of " + method + " failed: " + DescribeCallError(error));
            return default;
        }
        return Variant.TakeNative(&result);
    }

    private static string DescribeCallError(GDExtensionCallError error)
    {
        // GDExtensionCallErrorType
        switch (error.Error)
        {
            case 1: return "the method does not exist";
            case 2: return "argument " + (error.Argument + 1).ToString() + " cannot be converted to the type the method expects (Variant.Type " + error.Expected.ToString() + ")";
            case 3: return "too many arguments, the method takes " + error.Expected.ToString();
            case 4: return "too few arguments, the method takes " + error.Expected.ToString();
            case 5: return "the object is null";
            case 6: return "the method is not const and the object is";
            default: return "error " + error.Error.ToString();
        }
    }

    // ---- String ----

    public static nint NewString(string? text)
    {
        nint value = 0;
        if (!string.IsNullOrEmpty(text))
        {
            fixed (char* chars = text)
            {
                Native.StringNewWithUtf16CharsAndLen(&value, chars, text.Length);
            }
        }
        return value;
    }

    public static void DestroyString(nint value)
    {
        if (value != 0)
        {
            Destroy(TypeString, &value);
        }
    }

    /// <summary>Reads a Godot String (given by address) into a C# string.</summary>
    public static string ToManagedString(void* nativeString)
    {
        long length = Native.StringToUtf16Chars(nativeString, null, 0);
        if (length <= 0)
        {
            return "";
        }
        if (length <= 256)
        {
            char* small = stackalloc char[(int)length];
            Native.StringToUtf16Chars(nativeString, small, length);
            return new string(small, 0, (int)length);
        }
        char[] buffer = new char[length];
        fixed (char* chars = buffer)
        {
            Native.StringToUtf16Chars(nativeString, chars, length);
        }
        return new string(buffer);
    }

    /// <summary>Replaces the Godot String at <paramref name="destination"/>, which must hold a valid String.</summary>
    public static void WriteString(void* destination, string? text)
    {
        Destroy(TypeString, destination);
        *(nint*)destination = NewString(text);
    }

    // ---- StringName ----

    public static nint NewStringName(string? text)
    {
        nint value = 0;
        if (string.IsNullOrEmpty(text))
        {
            return value;
        }
        fixed (char* chars = text)
        {
            int byteCount = Encoding.UTF8.GetByteCount(chars, text.Length);
            if (byteCount <= 256)
            {
                byte* small = stackalloc byte[byteCount];
                Encoding.UTF8.GetBytes(chars, text.Length, small, byteCount);
                Native.StringNameNewWithUtf8CharsAndLen(&value, small, byteCount);
            }
            else
            {
                byte[] buffer = new byte[byteCount];
                fixed (byte* bytes = buffer)
                {
                    Encoding.UTF8.GetBytes(chars, text.Length, bytes, byteCount);
                    Native.StringNameNewWithUtf8CharsAndLen(&value, bytes, byteCount);
                }
            }
        }
        return value;
    }

    public static void DestroyStringName(nint value)
    {
        if (value != 0)
        {
            s_stringNameDestroy(&value);
        }
    }

    /// <summary>A second reference to the StringName at the given address. The caller destroys it.</summary>
    public static nint CopyStringName(void* nativeStringName)
    {
        nint copy = 0;
        void** arguments = stackalloc void*[1];
        arguments[0] = nativeStringName;
        s_stringNameCopy(&copy, arguments);
        return copy;
    }

    public static string StringNameToManaged(void* nativeStringName)
    {
        nint text = 0;
        void** arguments = stackalloc void*[1];
        arguments[0] = nativeStringName;
        s_stringFromStringName(&text, arguments);
        string result = ToManagedString(&text);
        DestroyString(text);
        return result;
    }

    // ---- NodePath ----

    public static nint NewNodePath(string? text)
    {
        nint value = 0;
        if (string.IsNullOrEmpty(text))
        {
            return value;
        }
        nint nativeText = NewString(text);
        void** arguments = stackalloc void*[1];
        arguments[0] = &nativeText;
        s_nodePathFromString(&value, arguments);
        DestroyString(nativeText);
        return value;
    }

    public static void DestroyNodePath(nint value)
    {
        if (value != 0)
        {
            s_nodePathDestroy(&value);
        }
    }

    /// <summary>A second reference to the NodePath at the given address. The caller destroys it.</summary>
    public static nint CopyNodePath(void* nativeNodePath)
    {
        nint copy = 0;
        void** arguments = stackalloc void*[1];
        arguments[0] = nativeNodePath;
        s_nodePathCopy(&copy, arguments);
        return copy;
    }

    public static string NodePathToManaged(void* nativeNodePath)
    {
        nint text = 0;
        void** arguments = stackalloc void*[1];
        arguments[0] = nativeNodePath;
        s_stringFromNodePath(&text, arguments);
        string result = ToManagedString(&text);
        DestroyString(text);
        return result;
    }
}
