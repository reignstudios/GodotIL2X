namespace Godot.NativeInterop;

/// <summary>
/// Reads and writes values in Godot's pointer-call form: each value sits at an
/// address Godot provides. Used by the generated code of the game's node
/// classes for the arguments and results of their virtual methods and properties.
/// </summary>
public static unsafe class GodotMarshal
{
    /// <summary>Reads the Godot String at <paramref name="source"/>.</summary>
    public static string ReadString(void* source) => Marshalling.ToManagedString(source);

    /// <summary>Replaces the Godot String at <paramref name="destination"/>.</summary>
    public static void WriteString(void* destination, string? value) => Marshalling.WriteString(destination, value);

    /// <summary>Reads the StringName at <paramref name="source"/>. The result holds its own reference.</summary>
    public static StringName ReadStringName(void* source) => new StringName(Marshalling.CopyStringName(source));

    /// <summary>Replaces the StringName at <paramref name="destination"/>.</summary>
    public static void WriteStringName(void* destination, StringName? value)
    {
        Marshalling.Destroy(Marshalling.TypeStringName, destination);
        nint native = value is null ? 0 : value.NativeValue;
        *(nint*)destination = native == 0 ? 0 : Marshalling.CopyStringName(&native);
        System.GC.KeepAlive(value);
    }

    /// <summary>Reads the NodePath at <paramref name="source"/>. The result holds its own reference.</summary>
    public static NodePath ReadNodePath(void* source) => new NodePath(Marshalling.CopyNodePath(source));

    /// <summary>Replaces the NodePath at <paramref name="destination"/>.</summary>
    public static void WriteNodePath(void* destination, NodePath? value)
    {
        Marshalling.Destroy(Marshalling.TypeNodePath, destination);
        nint native = value is null ? 0 : value.NativeValue;
        *(nint*)destination = native == 0 ? 0 : Marshalling.CopyNodePath(&native);
        System.GC.KeepAlive(value);
    }

    /// <summary>The Array at <paramref name="source"/>: the same array of Godot, not a copy.</summary>
    public static Godot.Collections.Array ReadArray(void* source) => Godot.Collections.Array.FromNativeBorrowed(source);

    /// <summary>Replaces the Array at <paramref name="destination"/>. Null is written as an empty array.</summary>
    public static void WriteArray(void* destination, Godot.Collections.Array? value)
    {
        WriteHandle(Marshalling.TypeArray, destination, value is null ? 0 : value.NativeValue);
        System.GC.KeepAlive(value);
    }

    /// <summary>The Dictionary at <paramref name="source"/>: the same dictionary of Godot, not a copy.</summary>
    public static Godot.Collections.Dictionary ReadDictionary(void* source) => Godot.Collections.Dictionary.FromNativeBorrowed(source);

    /// <summary>Replaces the Dictionary at <paramref name="destination"/>. Null is written as an empty dictionary.</summary>
    public static void WriteDictionary(void* destination, Godot.Collections.Dictionary? value)
    {
        WriteHandle(Marshalling.TypeDictionary, destination, value is null ? 0 : value.NativeValue);
        System.GC.KeepAlive(value);
    }

    private static void WriteHandle(int type, void* destination, nint value)
    {
        // The place may hold nothing yet (all zero), which Godot's destructor of a Dictionary does not accept.
        if (*(nint*)destination != 0)
        {
            Marshalling.Destroy(type, destination);
            *(nint*)destination = 0;
        }
        if (value == 0)
        {
            *(nint*)destination = Marshalling.NewBuiltin(type);
        }
        else
        {
            Marshalling.CopyBuiltin(type, &value, destination);
        }
    }

    /// <summary>The C# object for the Godot object whose address is stored at <paramref name="source"/>, or null.</summary>
    public static GodotObject? ReadObject(void* source) => GodotObject.FromNativePtr(*(void**)source);

    /// <summary>
    /// Stores the Godot object of <paramref name="value"/>, or null, at <paramref name="destination"/>,
    /// the place of a result of a virtual method. For a reference counted object that place is a
    /// reference of Godot, which counts the object in.
    /// </summary>
    public static void WriteObject(void* destination, GodotObject? value)
    {
        void* ptr = GodotObject.GetPtr(value);
        if (ptr != null && GodotObject.IsRefCountedObject(value!))
        {
            Native.RefSetObject(destination, ptr);
        }
        else
        {
            *(void**)destination = ptr;
        }
        System.GC.KeepAlive(value);
    }
}
