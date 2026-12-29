using System.Collections.Generic;

namespace Godot.NativeInterop;

/// <summary>
/// Releases of Godot values that a finalizer asked for.
///
/// Finalizers run on a thread of the runtime, and Godot must not be called from
/// it. A finalizer only adds an entry here; Godot's main thread empties the
/// queue once a frame.
/// </summary>
internal static unsafe class ReleaseQueue
{
    private const byte KindObjectBinding = 1;
    private const byte KindStringName = 2;
    private const byte KindNodePath = 3;
    private const byte KindVariant = 4;
    // A value of a built-in type that is one pointer (an Array, a Dictionary): this plus its Variant type.
    private const byte KindBuiltin = 64;

    private struct Entry
    {
        public byte Kind;
        /// <summary>The instance id of an object, the value of a StringName or NodePath, or the address of a Variant.</summary>
        public ulong Value;
    }

    private static object s_lock = null!;
    private static List<Entry> s_pending = null!;
    private static List<Entry> s_draining = null!;
    private static bool s_open;

    public static void Open()
    {
        s_lock = new object();
        s_pending = new List<Entry>();
        s_draining = new List<Entry>();
        s_open = true;
    }

    /// <summary>After this, late finalizers are ignored: Godot is shutting down and frees everything itself.</summary>
    public static void Close()
    {
        if (!s_open)
        {
            return;
        }
        Drain();
        lock (s_lock)
        {
            s_open = false;
        }
    }

    public static void AddObjectBinding(ulong instanceId) => Add(KindObjectBinding, instanceId);

    public static void AddStringName(nint value) => Add(KindStringName, (ulong)value);

    public static void AddNodePath(nint value) => Add(KindNodePath, (ulong)value);

    public static void AddVariant(nint value) => Add(KindVariant, (ulong)value);

    /// <summary>A value of a built-in type that is one pointer, such as an Array or a Dictionary.</summary>
    public static void AddBuiltin(int variantType, nint value) => Add((byte)(KindBuiltin + variantType), (ulong)value);

    private static void Add(byte kind, ulong value)
    {
        object? gate = s_lock;
        if (gate == null)
        {
            return;
        }
        lock (gate)
        {
            if (s_open)
            {
                s_pending.Add(new Entry { Kind = kind, Value = value });
            }
        }
    }

    /// <summary>Called on Godot's main thread, once a frame.</summary>
    public static void Drain()
    {
        if (!s_open)
        {
            return;
        }
        lock (s_lock)
        {
            if (s_pending.Count == 0)
            {
                return;
            }
            List<Entry> swap = s_draining;
            s_draining = s_pending;
            s_pending = swap;
        }
        for (int i = 0; i < s_draining.Count; i++)
        {
            Entry entry = s_draining[i];
            switch (entry.Kind)
            {
                case KindObjectBinding:
                    GodotObject.ReleaseDeadBinding(entry.Value);
                    break;
                case KindStringName:
                    Marshalling.DestroyStringName((nint)entry.Value);
                    break;
                case KindNodePath:
                    Marshalling.DestroyNodePath((nint)entry.Value);
                    break;
                case KindVariant:
                    NativeVariantOwner.Release((nint)entry.Value);
                    break;
                default:
                    if (entry.Kind >= KindBuiltin)
                    {
                        nint value = (nint)entry.Value;
                        Marshalling.Destroy(entry.Kind - KindBuiltin, &value);
                    }
                    break;
            }
        }
        s_draining.Clear();
    }
}
