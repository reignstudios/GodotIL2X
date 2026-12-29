using System;
using System.Collections.Generic;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// One of Godot's interned names. Two names with the same text are the same
/// value inside Godot, which makes them fast to compare and to look up.
/// </summary>
public sealed class StringName : IDisposable, IEquatable<StringName>
{
    // What the conversion from a string has made so far: the same text gives the same object,
    // so "ui_left" written where a StringName is expected costs a look-up and makes nothing new.
    private const int SharedLimit = 4096;
    private static readonly Dictionary<string, StringName> s_shared = new Dictionary<string, StringName>();

    private nint _native;
    // The text. A name that came from Godot gets it when it is asked for: most are only compared or passed on.
    private string? _text;
    // One of s_shared: it lives as long as the game, and Dispose leaves it alone.
    private bool _isShared;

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
    internal StringName(nint native)
    {
        _native = native;
    }

    private unsafe string Text
    {
        get
        {
            string? text = _text;
            if (text == null)
            {
                nint native = _native;
                text = native == 0 ? "" : Marshalling.StringNameToManaged(&native);
                GC.KeepAlive(this);
                _text = text;
            }
            return text;
        }
    }

    /// <summary>The value to hand to Godot. Keep this object alive (GC.KeepAlive) until the call returned.</summary>
    internal nint NativeValue => _native;

    public bool IsEmpty => _text != null ? _text.Length == 0 : _native == 0;

    /// <summary>
    /// The name of a text. The same text gives the same object again (up to 4096 different texts),
    /// so the conversion in a call that runs every frame makes no garbage. Disposing such an object does nothing.
    /// </summary>
    public static implicit operator StringName(string name)
    {
        string text = name ?? "";
        lock (s_shared)
        {
            if (s_shared.TryGetValue(text, out StringName? shared))
            {
                return shared;
            }
        }
        var made = new StringName(text);
        lock (s_shared)
        {
            if (s_shared.Count < SharedLimit && !s_shared.ContainsKey(text))
            {
                made._isShared = true;
                GC.SuppressFinalize(made);
                s_shared.Add(text, made);
            }
        }
        return made;
    }

    /// <summary>At shutdown, on Godot's main thread: gives back what the conversions hold.</summary>
    internal static void ReleaseShared()
    {
        lock (s_shared)
        {
            foreach (KeyValuePair<string, StringName> entry in s_shared)
            {
                nint native = entry.Value._native;
                entry.Value._native = 0;
                if (native != 0)
                {
                    Marshalling.DestroyStringName(native);
                }
            }
            s_shared.Clear();
        }
    }

    public static implicit operator string(StringName? name) => name == null ? "" : name.Text;

    public override string ToString() => Text;

    /// <summary>True for the same text. Godot keeps one value for each text, so two names that are both alive are compared without their texts.</summary>
    public bool Equals(StringName? other)
    {
        if (other is null)
        {
            return false;
        }
        nint mine = _native;
        nint theirs = other._native;
        if ((mine != 0 && theirs != 0) || (_text == null && other._text == null))
        {
            return mine == theirs;
        }
        return Text == other.Text;
    }

    public override bool Equals(object? obj) => obj is StringName other && Equals(other);

    public override int GetHashCode() => Text.GetHashCode();

    public static bool operator ==(StringName? left, StringName? right) => left is null ? right is null : left.Equals(right);

    public static bool operator !=(StringName? left, StringName? right) => !(left == right);

    public void Dispose()
    {
        if (_isShared)
        {
            return;
        }
        // The text stays readable.
        _ = Text;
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
