using System;
using Godot.NativeInterop;

namespace Godot;

/// <summary>A path to a node in the scene tree, such as "../Camera3D".</summary>
public sealed class NodePath : IDisposable, IEquatable<NodePath>
{
    private nint _native;
    private readonly string _text;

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

    public static implicit operator NodePath(string path) => new NodePath(path);

    public static implicit operator string(NodePath? path) => path == null ? "" : path._text;

    public override string ToString() => _text;

    public bool Equals(NodePath? other) => other is not null && _text == other._text;

    public override bool Equals(object? obj) => obj is NodePath other && Equals(other);

    public override int GetHashCode() => _text.GetHashCode();

    public static bool operator ==(NodePath? left, NodePath? right) => left is null ? right is null : left.Equals(right);

    public static bool operator !=(NodePath? left, NodePath? right) => !(left == right);

    public void Dispose()
    {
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
