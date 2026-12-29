using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Godot.NativeInterop;

/// <summary>
/// Owns a copy of a Variant of Godot whose type the bindings have no C# type for.
/// The copy lives in memory of its own, outside the collector's reach, and is
/// destroyed with <see cref="Dispose"/> or after this object was collected.
/// Those the collector has not found when Godot shuts down are destroyed then
/// (<see cref="ReleaseAll"/>): one may hold a lambda of GDScript, and with it the
/// script, which Godot would report as still in use.
/// </summary>
internal sealed unsafe class NativeVariantOwner : IDisposable
{
    private static readonly object s_lock = new object();
    // The addresses of the copies that exist.
    private static readonly HashSet<long> s_live = new HashSet<long>();

    private NativeVariant* _value;

    public NativeVariantOwner(void* source)
    {
        _value = (NativeVariant*)NativeMemory.AllocZeroed((nuint)sizeof(NativeVariant));
        Native.VariantNewCopy(_value, source);
        lock (s_lock)
        {
            s_live.Add((long)_value);
        }
    }

    /// <summary>Writes a copy to memory that holds no Variant yet.</summary>
    public void CopyTo(void* destination)
    {
        NativeVariant* value = _value;
        if (value == null)
        {
            Native.VariantNewNil(destination);
        }
        else
        {
            Native.VariantNewCopy(destination, value);
        }
        GC.KeepAlive(this);
    }

    public void Dispose()
    {
        NativeVariant* value = _value;
        _value = null;
        GC.SuppressFinalize(this);
        if (value != null)
        {
            if (ExtensionMain.IsMainThread)
            {
                Release((nint)value);
            }
            else
            {
                ReleaseQueue.AddVariant((nint)value);
            }
        }
    }

    ~NativeVariantOwner()
    {
        if (_value != null)
        {
            ReleaseQueue.AddVariant((nint)_value);
        }
    }

    /// <summary>Called on Godot's main thread.</summary>
    internal static void Release(nint value)
    {
        lock (s_lock)
        {
            if (!s_live.Remove((long)value))
            {
                // Destroyed at shutdown already.
                return;
            }
        }
        Native.VariantDestroy((void*)value);
        NativeMemory.Free((void*)value);
    }

    /// <summary>At shutdown, on Godot's main thread: destroys every copy that is left.</summary>
    internal static void ReleaseAll()
    {
        long[] left;
        lock (s_lock)
        {
            left = new long[s_live.Count];
            s_live.CopyTo(left);
            s_live.Clear();
        }
        for (int i = 0; i < left.Length; i++)
        {
            Native.VariantDestroy((void*)(nint)left[i]);
            NativeMemory.Free((void*)(nint)left[i]);
        }
    }
}
