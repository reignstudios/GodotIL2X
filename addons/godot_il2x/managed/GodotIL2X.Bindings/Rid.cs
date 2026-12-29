using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>
/// The handle of a resource that lives in one of Godot's servers. It is one 64 bit
/// number, laid out as in Godot, so that its address can be handed to Godot.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct Rid : IEquatable<Rid>
{
    private readonly ulong _id;

    internal Rid(ulong id)
    {
        _id = id;
    }

    public ulong Id => _id;

    public bool IsValid => _id != 0;

    public bool Equals(Rid other) => _id == other._id;

    public override bool Equals(object? obj) => obj is Rid other && Equals(other);

    public override int GetHashCode() => _id.GetHashCode();

    public static bool operator ==(Rid left, Rid right) => left._id == right._id;

    public static bool operator !=(Rid left, Rid right) => left._id != right._id;

    public override string ToString() => "RID(" + _id.ToString() + ")";
}
