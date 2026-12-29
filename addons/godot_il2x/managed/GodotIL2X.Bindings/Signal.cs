using System;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// Godot's Signal: one signal of one object, as a value. It is what GDScript gets from
/// <c>node.pressed</c>; in C# it is <c>new Signal(node, Button.SignalName.Pressed)</c>.
/// Its methods are those of the object (<see cref="GodotObject.Connect"/>,
/// <see cref="GodotObject.EmitSignal"/>) with the name filled in. It can be awaited:
/// <c>await signal</c> continues when the signal is emitted next and gives its arguments.
/// </summary>
public readonly unsafe struct Signal : IEquatable<Signal>, IAwaitable<Variant[]>
{
    private const int Type = Marshalling.TypeSignal;

    private static BuiltinMethod s_getObject = new BuiltinMethod(Type, "get_object", BuiltinHash.Signal_get_object);
    private static BuiltinMethod s_getName = new BuiltinMethod(Type, "get_name", BuiltinHash.Signal_get_name);
    private static delegate* unmanaged[Cdecl]<void*, void**, void> s_fromObjectAndName;

    private readonly GodotObject? _owner;
    private readonly StringName? _name;

    public Signal(GodotObject owner, StringName name)
    {
        _owner = owner;
        _name = name;
    }

    /// <summary>The object whose signal this is. Null for the default value and when the object is gone.</summary>
    public GodotObject? Owner => _owner;

    /// <summary>The name of the signal.</summary>
    public StringName Name => _name ?? new StringName();

    /// <summary>True for a signal of no object or without a name.</summary>
    public bool IsNull => !GodotObject.IsInstanceValid(_owner) || _name is null || _name.IsEmpty;

    /// <summary>Connects a callable, as <see cref="GodotObject.Connect"/> does.</summary>
    public Error Connect(Callable callable, uint flags = 0)
    {
        return IsNull ? Error.InvalidParameter : _owner!.Connect(_name!, callable, flags);
    }

    public void Disconnect(Callable callable)
    {
        if (!IsNull)
        {
            _owner!.Disconnect(_name!, callable);
        }
    }

    public bool IsConnected(Callable callable) => !IsNull && _owner!.IsConnected(_name!, callable);

    /// <summary>True when at least one callable is connected.</summary>
    public bool HasConnections() => !IsNull && _owner!.HasConnections(_name!);

    /// <summary>The connections, each a dictionary with "signal", "callable" and "flags".</summary>
    public Godot.Collections.Array<Godot.Collections.Dictionary> GetConnections()
    {
        return IsNull ? new Godot.Collections.Array<Godot.Collections.Dictionary>() : _owner!.GetSignalConnectionList(_name!);
    }

    /// <summary>Emits the signal with the given arguments.</summary>
    public void Emit(params Variant[] args) => Emit(new ReadOnlySpan<Variant>(args));

    /// <summary>The same; arguments given one by one are not put into an array.</summary>
    public void Emit(params ReadOnlySpan<Variant> args)
    {
        if (!IsNull)
        {
            _owner!.EmitSignal(_name!, args);
        }
    }

    /// <summary>For <c>await signal</c>: continues at the next emit, on the thread that emits, with the arguments.</summary>
    public SignalAwaiter GetAwaiter()
    {
        if (IsNull)
        {
            throw new InvalidOperationException("A signal of no object cannot be awaited.");
        }
        return new SignalAwaiter(_owner!, _name!, null);
    }

    IAwaiter<Variant[]> IAwaitable<Variant[]>.GetAwaiter() => GetAwaiter();

    // ---- To and from Godot ----

    /// <summary>Writes the signal to memory that holds none yet. The caller destroys it.</summary>
    internal void ToNative(NativeCallable* destination)
    {
        *destination = default;
        void* owner = GodotObject.GetPtrOrNull(_owner);
        if (owner == null || _name is null)
        {
            return;
        }
        if (s_fromObjectAndName == null)
        {
            // Constructor 2 of Signal: (Object, StringName).
            s_fromObjectAndName = (delegate* unmanaged[Cdecl]<void*, void**, void>)Native.VariantGetPtrConstructor(Type, 2);
        }
        nint name = _name.NativeValue;
        void** arguments = stackalloc void*[2];
        arguments[0] = &owner;
        arguments[1] = &name;
        s_fromObjectAndName(destination, arguments);
        GC.KeepAlive(_owner);
        GC.KeepAlive(_name);
    }

    /// <summary>The signal at the given address, which stays as it is.</summary>
    internal static Signal FromNative(NativeCallable* source)
    {
        void* owner = null;
        s_getObject.Call(source, &owner);
        nint name = 0;
        s_getName.Call(source, &name);
        return new Signal(GodotObject.FromNativePtr(owner)!, new StringName(name));
    }

    /// <summary>As <see cref="FromNative"/>, for a signal the caller owns: it is destroyed.</summary>
    internal static Signal TakeNative(NativeCallable* source)
    {
        Signal result = FromNative(source);
        Marshalling.Destroy(Type, source);
        *source = default;
        return result;
    }

    // ---- Equality ----

    public bool Equals(Signal other) => ReferenceEquals(_owner, other._owner) && Name == other.Name;

    public override bool Equals(object? obj) => obj is Signal other && Equals(other);

    public override int GetHashCode() => (_owner == null ? 0 : _owner.GetHashCode()) ^ Name.GetHashCode();

    public static bool operator ==(Signal left, Signal right) => left.Equals(right);

    public static bool operator !=(Signal left, Signal right) => !left.Equals(right);

    /// <summary>The signal as Godot's <c>str()</c> prints it.</summary>
    public override string ToString() => Variant.CreateFrom(this).ToString();
}
