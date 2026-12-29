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

    /// <summary>Destroys a value of a built-in type. Does nothing for the types that need no destructor.</summary>
    public static void Destroy(int type, void* value)
    {
        if (!s_destructorKnown[type])
        {
            s_destructors[type] = (nint)Native.VariantGetPtrDestructor(type);
            s_destructorKnown[type] = true;
        }
        nint function = s_destructors[type];
        if (function != 0)
        {
            ((delegate* unmanaged[Cdecl]<void*, void>)function)(value);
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
