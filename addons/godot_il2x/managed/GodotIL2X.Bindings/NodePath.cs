using System;
using System.Collections.Generic;
using Godot.NativeInterop;

namespace Godot;

/// <summary>A path to a node in the scene tree, such as "../Camera3D".</summary>
public sealed class NodePath : IDisposable, IEquatable<NodePath>
{
    // What the conversion from a string has made so far: the same text gives the same object,
    // so "../Camera3D" written where a NodePath is expected costs a look-up and makes nothing new.
    private const int SharedLimit = 4096;
    private static readonly Dictionary<string, NodePath> s_shared = new Dictionary<string, NodePath>();

    private nint _native;
    private readonly string _text;
    // One of s_shared: it lives as long as the game, and Dispose leaves it alone.
    private bool _isShared;

    /// <summary>The empty path.</summary>
    public NodePath()
        : this("")
    {
    }

    public NodePath(string path)
    {
        _text = path ?? "";
        _native = Marshalling.NewNodePath(_text);
    }

    /// <summary>Takes over a value Godot returned.</summary>
    internal unsafe NodePath(nint native)
    {
        _native = native;
        _text = Marshalling.NodePathToManaged(&native);
    }

    /// <summary>The value to hand to Godot. Keep this object alive (GC.KeepAlive) until the call returned.</summary>
    internal nint NativeValue => _native;

    public bool IsEmpty => _text.Length == 0;

    /// <summary>
    /// The path of a text. The same text gives the same object again (up to 4096 different texts),
    /// so the conversion in a call that runs every frame makes no garbage. Disposing such an object does nothing.
    /// </summary>
    public static implicit operator NodePath(string path)
    {
        string text = path ?? "";
        lock (s_shared)
        {
            if (s_shared.TryGetValue(text, out NodePath? shared))
            {
                return shared;
            }
        }
        var made = new NodePath(text);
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
            foreach (KeyValuePair<string, NodePath> entry in s_shared)
            {
                nint native = entry.Value._native;
                entry.Value._native = 0;
                if (native != 0)
                {
                    Marshalling.DestroyNodePath(native);
                }
            }
            s_shared.Clear();
        }
    }

    public static implicit operator string(NodePath? path) => path == null ? "" : path._text;

    public override string ToString() => _text;

    public bool Equals(NodePath? other) => other is not null && _text == other._text;

    public override bool Equals(object? obj) => obj is NodePath other && Equals(other);

    public override int GetHashCode() => _text.GetHashCode();

    public static bool operator ==(NodePath? left, NodePath? right) => left is null ? right is null : left.Equals(right);

    public static bool operator !=(NodePath? left, NodePath? right) => !(left == right);

    public void Dispose()
    {
        if (_isShared)
        {
            return;
        }
        nint native = _native;
        _native = 0;
        GC.SuppressFinalize(this);
        if (native != 0)
        {
            if (ExtensionMain.IsMainThread)
            {
                Marshalling.DestroyNodePath(native);
            }
            else
            {
                ReleaseQueue.AddNodePath(native);
            }
        }
    }

    ~NodePath()
    {
        if (_native != 0)
        {
            ReleaseQueue.AddNodePath(_native);
        }
    }
}
