using System;
using System.Runtime.InteropServices;

namespace Godot.NativeInterop;

/// <summary>
/// Owns a copy of a Variant of Godot whose type the bindings have no C# type for.
/// The copy lives in memory of its own, outside the collector's reach, and is
/// destroyed with <see cref="Dispose"/> or after this object was collected.
/// </summary>
internal sealed unsafe class NativeVariantOwner : IDisposable
{
    private NativeVariant* _value;

    public NativeVariantOwner(void* source)
    {
        _value = (NativeVariant*)NativeMemory.AllocZeroed((nuint)sizeof(NativeVariant));
        Native.VariantNewCopy(_value, source);
    }

    /// <summary>Writes a copy to memory that holds no Variant yet.</summary>
    public void CopyTo(void* destination)
    {
        NativeVariant* value = _value;
        if (value == null)
        {
            *(NativeVariant*)destination = default;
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
        Native.VariantDestroy((void*)value);
        NativeMemory.Free((void*)value);
    }
}
