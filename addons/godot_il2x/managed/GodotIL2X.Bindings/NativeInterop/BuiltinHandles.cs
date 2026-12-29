using System.Collections.Generic;

namespace Godot.NativeInterop;

/// <summary>
/// The references C# objects hold of Godot's arrays and dictionaries.
///
/// A C# <c>Array</c> or <c>Dictionary</c> gives its reference back in Dispose or after
/// the collector found it. Those that are left when Godot shuts down are given back
/// then (<see cref="ReleaseAll"/>): a collection may hold resources and objects, which
/// Godot would report as leaked. Typical is an exported array of a node that Godot
/// freed while the C# object of the node is not collected yet.
/// </summary>
internal static unsafe class BuiltinHandles
{
    private const int TypeBits = 6;
    private const long TypeMask = (1L << TypeBits) - 1;

    private static readonly object s_lock = new object();
    // The value of the handle, to the number of C# objects that hold it and its Variant type.
    private static readonly Dictionary<nint, long> s_live = new Dictionary<nint, long>();

    /// <summary>A C# object took a reference: the value it holds.</summary>
    public static nint Add(int type, nint value)
    {
        if (value != 0)
        {
            lock (s_lock)
            {
                s_live.TryGetValue(value, out long entry);
                s_live[value] = (((entry >> TypeBits) + 1) << TypeBits) | (long)type;
            }
        }
        return value;
    }

    /// <summary>Gives one reference back. Godot's main thread only.</summary>
    public static void Release(int type, nint value)
    {
        lock (s_lock)
        {
            if (!s_live.TryGetValue(value, out long entry))
            {
                // Given back at shutdown already.
                return;
            }
            long count = (entry >> TypeBits) - 1;
            if (count <= 0)
            {
                s_live.Remove(value);
            }
            else
            {
                s_live[value] = (count << TypeBits) | (long)type;
            }
        }
        Marshalling.Destroy(type, &value);
    }

    /// <summary>At shutdown, on Godot's main thread: gives back every reference that is left.</summary>
    public static void ReleaseAll()
    {
        KeyValuePair<nint, long>[] left;
        lock (s_lock)
        {
            left = new KeyValuePair<nint, long>[s_live.Count];
            int index = 0;
            foreach (KeyValuePair<nint, long> entry in s_live)
            {
                left[index++] = entry;
            }
            s_live.Clear();
        }
        for (int i = 0; i < left.Length; i++)
        {
            int type = (int)(left[i].Value & TypeMask);
            long count = left[i].Value >> TypeBits;
            for (long n = 0; n < count; n++)
            {
                nint value = left[i].Key;
                Marshalling.Destroy(type, &value);
            }
        }
    }
}
