using System;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// One of Godot's interned names. Two names with the same text are the same
/// value inside Godot, which makes them fast to compare and to look up.
/// </summary>
public sealed class StringName : IDisposable, IEquatable<StringName>
{
    private nint _native;
    private readonly string _text;

    /// <summary>The empty name.</summary>
    public StringName()
        : this("")
    {
    }

    public StringName(string name)
    {
        _text = name ?? "";
        _native = Marshalling.NewStringName(_text);
    }

    /// <summary>Takes over a value Godot returned.</summary>
    internal unsafe StringName(nint native)
    {
        _native = native;
        _text = Marshalling.StringNameToManaged(&native);
    }

    /// <summary>The value to hand to Godot. Keep this object alive (GC.KeepAlive) until the call returned.</summary>
    internal nint NativeValue => _native;

    public bool IsEmpty => _text.Length == 0;

    public static implicit operator StringName(string name) => new StringName(name);

    public static implicit operator string(StringName? name) => name == null ? "" : name._text;

    public override string ToString() => _text;

    public bool Equals(StringName? other) => other is not null && _text == other._text;

    public override bool Equals(object? obj) => obj is StringName other && Equals(other);

    public override int GetHashCode() => _text.GetHashCode();

    public static bool operator ==(StringName? left, StringName? right) => left is null ? right is null : left.Equals(right);

    public static bool operator !=(StringName? left, StringName? right) => !(left == right);

    public void Dispose()
    {
        nint native = _native;
        _native = 0;
        GC.SuppressFinalize(this);
        if (native != 0)
        {
            if (ExtensionMain.IsMainThread)
            {
                Marshalling.DestroyStringName(native);
            }
            else
            {
                ReleaseQueue.AddStringName(native);
            }
        }
    }

    ~StringName()
    {
        if (_native != 0)
        {
            ReleaseQueue.AddStringName(_native);
        }
    }
}
