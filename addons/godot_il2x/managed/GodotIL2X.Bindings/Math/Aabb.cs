// An axis-aligned bounding box with the public API of Godot's C# Aabb (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>Axis-Aligned Bounding Box. It consists of a position, a size, and several utility functions.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Aabb : IEquatable<Aabb>
{
    /// <summary>The beginning corner. Typically has values lower than <see cref="End"/>.</summary>
    public Vector3 Position;

    /// <summary>The size from <see cref="Position"/> to <see cref="End"/>. Typically all components are positive.</summary>
    public Vector3 Size;

    /// <summary>The ending corner, <see cref="Position"/> plus <see cref="Size"/>. Setting this value changes the size.</summary>
    public Vector3 End
    {
        readonly get { return Position + Size; }
        set { Size = value - Position; }
    }

    /// <summary>The volume of this <see cref="Aabb"/>.</summary>
    public readonly real_t Volume
    {
        get { return Size.X * Size.Y * Size.Z; }
    }

    /// <summary>Returns an <see cref="Aabb"/> with equivalent position and size, modified so that the most-negative corner is the origin and the size is positive.</summary>
    public readonly Aabb Abs()
    {
        Vector3 end = End;
        Vector3 topLeft = end.Min(Position);
        return new Aabb(topLeft, Size.Abs());
    }

    /// <summary>Returns the center of the <see cref="Aabb"/>, which is equal to <see cref="Position"/> + (<see cref="Size"/> / 2).</summary>
    public readonly Vector3 GetCenter()
    {
        return Position + (Size * 0.5f);
    }

    /// <summary>Returns <see langword="true"/> if this <see cref="Aabb"/> completely encloses another one.</summary>
    public readonly bool Encloses(Aabb with)
    {
        Vector3 srcMin = Position;
        Vector3 srcMax = Position + Size;
        Vector3 dstMin = with.Position;
        Vector3 dstMax = with.Position + with.Size;

        return srcMin.X <= dstMin.X &&
               srcMax.X >= dstMax.X &&
               srcMin.Y <= dstMin.Y &&
               srcMax.Y >= dstMax.Y &&
               srcMin.Z <= dstMin.Z &&
               srcMax.Z >= dstMax.Z;
    }

    /// <summary>Returns this <see cref="Aabb"/> expanded to include a given point.</summary>
    public readonly Aabb Expand(Vector3 point)
    {
        Vector3 begin = Position;
        Vector3 end = Position + Size;

        if (point.X < begin.X)
        {
            begin.X = point.X;
        }
        if (point.Y < begin.Y)
        {
            begin.Y = point.Y;
        }
        if (point.Z < begin.Z)
        {
            begin.Z = point.Z;
        }

        if (point.X > end.X)
        {
            end.X = point.X;
        }
        if (point.Y > end.Y)
        {
            end.Y = point.Y;
        }
        if (point.Z > end.Z)
        {
            end.Z = point.Z;
        }

        return new Aabb(begin, end - begin);
    }

    /// <summary>Gets the position of one of the 8 endpoints of the <see cref="Aabb"/> (<paramref name="idx"/> from 0 to 7).</summary>
    public readonly Vector3 GetEndpoint(int idx)
    {
        switch (idx)
        {
            case 0:
                return new Vector3(Position.X, Position.Y, Position.Z);
            case 1:
                return new Vector3(Position.X, Position.Y, Position.Z + Size.Z);
            case 2:
                return new Vector3(Position.X, Position.Y + Size.Y, Position.Z);
            case 3:
                return new Vector3(Position.X, Position.Y + Size.Y, Position.Z + Size.Z);
            case 4:
                return new Vector3(Position.X + Size.X, Position.Y, Position.Z);
            case 5:
                return new Vector3(Position.X + Size.X, Position.Y, Position.Z + Size.Z);
            case 6:
                return new Vector3(Position.X + Size.X, Position.Y + Size.Y, Position.Z);
            case 7:
                return new Vector3(Position.X + Size.X, Position.Y + Size.Y, Position.Z + Size.Z);
            default:
                throw new ArgumentOutOfRangeException(nameof(idx),
                    "Index is " + idx.ToString() + ", but a value from 0 to 7 is expected.");
        }
    }

    /// <summary>Returns the normalized longest axis of the <see cref="Aabb"/>.</summary>
    public readonly Vector3 GetLongestAxis()
    {
        var axis = new Vector3(1f, 0f, 0f);
        real_t maxSize = Size.X;

        if (Size.Y > maxSize)
        {
            axis = new Vector3(0f, 1f, 0f);
            maxSize = Size.Y;
        }

        if (Size.Z > maxSize)
        {
            axis = new Vector3(0f, 0f, 1f);
        }

        return axis;
    }

    /// <summary>Returns the <see cref="Vector3.Axis"/> index of the longest axis of the <see cref="Aabb"/>.</summary>
    public readonly Vector3.Axis GetLongestAxisIndex()
    {
        var axis = Vector3.Axis.X;
        real_t maxSize = Size.X;

        if (Size.Y > maxSize)
        {
            axis = Vector3.Axis.Y;
            maxSize = Size.Y;
        }

        if (Size.Z > maxSize)
        {
            axis = Vector3.Axis.Z;
        }

        return axis;
    }

    /// <summary>Returns the scalar length of the longest axis of the <see cref="Aabb"/>.</summary>
    public readonly real_t GetLongestAxisSize()
    {
        real_t maxSize = Size.X;

        if (Size.Y > maxSize)
        {
            maxSize = Size.Y;
        }

        if (Size.Z > maxSize)
        {
            maxSize = Size.Z;
        }

        return maxSize;
    }

    /// <summary>Returns the normalized shortest axis of the <see cref="Aabb"/>.</summary>
    public readonly Vector3 GetShortestAxis()
    {
        var axis = new Vector3(1f, 0f, 0f);
        real_t maxSize = Size.X;

        if (Size.Y < maxSize)
        {
            axis = new Vector3(0f, 1f, 0f);
            maxSize = Size.Y;
        }

        if (Size.Z < maxSize)
        {
            axis = new Vector3(0f, 0f, 1f);
        }

        return axis;
    }

    /// <summary>Returns the <see cref="Vector3.Axis"/> index of the shortest axis of the <see cref="Aabb"/>.</summary>
    public readonly Vector3.Axis GetShortestAxisIndex()
    {
        var axis = Vector3.Axis.X;
        real_t maxSize = Size.X;

        if (Size.Y < maxSize)
        {
            axis = Vector3.Axis.Y;
            maxSize = Size.Y;
        }

        if (Size.Z < maxSize)
        {
            axis = Vector3.Axis.Z;
        }

        return axis;
    }

    /// <summary>Returns the scalar length of the shortest axis of the <see cref="Aabb"/>.</summary>
    public readonly real_t GetShortestAxisSize()
    {
        real_t maxSize = Size.X;

        if (Size.Y < maxSize)
        {
            maxSize = Size.Y;
        }

        if (Size.Z < maxSize)
        {
            maxSize = Size.Z;
        }

        return maxSize;
    }

    /// <summary>Returns the vertex of the <see cref="Aabb"/> that is farthest in a given direction.</summary>
    public readonly Vector3 GetSupport(Vector3 dir)
    {
        Vector3 support = Position;
        if (dir.X > 0.0f)
        {
            support.X += Size.X;
        }
        if (dir.Y > 0.0f)
        {
            support.Y += Size.Y;
        }
        if (dir.Z > 0.0f)
        {
            support.Z += Size.Z;
        }
        return support;
    }

    /// <summary>Returns a copy of the <see cref="Aabb"/> grown a given amount of units towards all the sides.</summary>
    public readonly Aabb Grow(real_t by)
    {
        Aabb res = this;

        res.Position.X -= by;
        res.Position.Y -= by;
        res.Position.Z -= by;
        res.Size.X += 2.0f * by;
        res.Size.Y += 2.0f * by;
        res.Size.Z += 2.0f * by;

        return res;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Aabb"/> contains a point, <see langword="false"/> otherwise.</summary>
    public readonly bool HasPoint(Vector3 point)
    {
        if (point.X < Position.X)
        {
            return false;
        }
        if (point.Y < Position.Y)
        {
            return false;
        }
        if (point.Z < Position.Z)
        {
            return false;
        }
        if (point.X > Position.X + Size.X)
        {
            return false;
        }
        if (point.Y > Position.Y + Size.Y)
        {
            return false;
        }
        if (point.Z > Position.Z + Size.Z)
        {
            return false;
        }

        return true;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Aabb"/> has a surface or a length, that is, at least one component of <see cref="Size"/> is greater than 0.</summary>
    public readonly bool HasSurface()
    {
        return Size.X > 0.0f || Size.Y > 0.0f || Size.Z > 0.0f;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Aabb"/> has volume, that is, all components of <see cref="Size"/> are greater than 0.</summary>
    public readonly bool HasVolume()
    {
        return Size.X > 0.0f && Size.Y > 0.0f && Size.Z > 0.0f;
    }

    /// <summary>Returns the intersection of this <see cref="Aabb"/> and <paramref name="with"/>, or an empty one if they do not intersect.</summary>
    public readonly Aabb Intersection(Aabb with)
    {
        Vector3 srcMin = Position;
        Vector3 srcMax = Position + Size;
        Vector3 dstMin = with.Position;
        Vector3 dstMax = with.Position + with.Size;

        Vector3 min, max;

        if (srcMin.X > dstMax.X || srcMax.X < dstMin.X)
        {
            return new Aabb();
        }

        min.X = srcMin.X > dstMin.X ? srcMin.X : dstMin.X;
        max.X = srcMax.X < dstMax.X ? srcMax.X : dstMax.X;

        if (srcMin.Y > dstMax.Y || srcMax.Y < dstMin.Y)
        {
            return new Aabb();
        }

        min.Y = srcMin.Y > dstMin.Y ? srcMin.Y : dstMin.Y;
        max.Y = srcMax.Y < dstMax.Y ? srcMax.Y : dstMax.Y;

        if (srcMin.Z > dstMax.Z || srcMax.Z < dstMin.Z)
        {
            return new Aabb();
        }

        min.Z = srcMin.Z > dstMin.Z ? srcMin.Z : dstMin.Z;
        max.Z = srcMax.Z < dstMax.Z ? srcMax.Z : dstMax.Z;

        return new Aabb(min, max - min);
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Aabb"/> overlaps with <paramref name="with"/> (touching edges do not count).</summary>
    public readonly bool Intersects(Aabb with)
    {
        if (Position.X >= with.Position.X + with.Size.X)
        {
            return false;
        }
        if (Position.X + Size.X <= with.Position.X)
        {
            return false;
        }
        if (Position.Y >= with.Position.Y + with.Size.Y)
        {
            return false;
        }
        if (Position.Y + Size.Y <= with.Position.Y)
        {
            return false;
        }
        if (Position.Z >= with.Position.Z + with.Size.Z)
        {
            return false;
        }
        if (Position.Z + Size.Z <= with.Position.Z)
        {
            return false;
        }

        return true;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Aabb"/> is on both sides of <paramref name="plane"/>.</summary>
    public readonly bool IntersectsPlane(Plane plane)
    {
        bool over = false;
        bool under = false;

        for (int i = 0; i < 8; i++)
        {
            if (plane.DistanceTo(GetEndpoint(i)) > 0)
            {
                over = true;
            }
            else
            {
                under = true;
            }
        }

        return under && over;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Aabb"/> intersects the line segment between <paramref name="from"/> and <paramref name="to"/>.</summary>
    public readonly bool IntersectsSegment(Vector3 from, Vector3 to)
    {
        real_t min = 0f;
        real_t max = 1f;

        for (int i = 0; i < 3; i++)
        {
            real_t segFrom = from[i];
            real_t segTo = to[i];
            real_t boxBegin = Position[i];
            real_t boxEnd = boxBegin + Size[i];
            real_t cmin, cmax;

            if (segFrom < segTo)
            {
                if (segFrom > boxEnd || segTo < boxBegin)
                {
                    return false;
                }

                real_t length = segTo - segFrom;
                cmin = segFrom < boxBegin ? (boxBegin - segFrom) / length : 0f;
                cmax = segTo > boxEnd ? (boxEnd - segFrom) / length : 1f;
            }
            else
            {
                if (segTo > boxEnd || segFrom < boxBegin)
                {
                    return false;
                }

                real_t length = segTo - segFrom;
                cmin = segFrom > boxEnd ? (boxEnd - segFrom) / length : 0f;
                cmax = segTo < boxBegin ? (boxBegin - segFrom) / length : 1f;
            }

            if (cmin > min)
            {
                min = cmin;
            }

            if (cmax < max)
            {
                max = cmax;
            }
            if (max < min)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Returns <see langword="true"/> if this <see cref="Aabb"/> is finite, by calling <see cref="Vector3.IsFinite"/> on each component.</summary>
    public readonly bool IsFinite()
    {
        return Position.IsFinite() && Size.IsFinite();
    }

    /// <summary>Returns a larger <see cref="Aabb"/> that contains this <see cref="Aabb"/> and <paramref name="with"/>.</summary>
    public readonly Aabb Merge(Aabb with)
    {
        Vector3 beg1 = Position;
        Vector3 beg2 = with.Position;
        var end1 = new Vector3(Size.X, Size.Y, Size.Z) + beg1;
        var end2 = new Vector3(with.Size.X, with.Size.Y, with.Size.Z) + beg2;

        var min = new Vector3(
            beg1.X < beg2.X ? beg1.X : beg2.X,
            beg1.Y < beg2.Y ? beg1.Y : beg2.Y,
            beg1.Z < beg2.Z ? beg1.Z : beg2.Z
        );

        var max = new Vector3(
            end1.X > end2.X ? end1.X : end2.X,
            end1.Y > end2.Y ? end1.Y : end2.Y,
            end1.Z > end2.Z ? end1.Z : end2.Z
        );

        return new Aabb(min, max - min);
    }

    /// <summary>Constructs an <see cref="Aabb"/> from a position and size.</summary>
    public Aabb(Vector3 position, Vector3 size)
    {
        Position = position;
        Size = size;
    }

    /// <summary>Constructs an <see cref="Aabb"/> from a <paramref name="position"/>, <paramref name="width"/>, <paramref name="height"/>, and <paramref name="depth"/>.</summary>
    public Aabb(Vector3 position, real_t width, real_t height, real_t depth)
    {
        Position = position;
        Size = new Vector3(width, height, depth);
    }

    /// <summary>Constructs an <see cref="Aabb"/> from <paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>, and <paramref name="size"/>.</summary>
    public Aabb(real_t x, real_t y, real_t z, Vector3 size)
    {
        Position = new Vector3(x, y, z);
        Size = size;
    }

    /// <summary>Constructs an <see cref="Aabb"/> from <paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>, <paramref name="width"/>, <paramref name="height"/>, and <paramref name="depth"/>.</summary>
    public Aabb(real_t x, real_t y, real_t z, real_t width, real_t height, real_t depth)
    {
        Position = new Vector3(x, y, z);
        Size = new Vector3(width, height, depth);
    }

    /// <summary>Returns <see langword="true"/> if the AABBs are exactly equal.</summary>
    public static bool operator ==(Aabb left, Aabb right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the AABBs are not exactly equal.</summary>
    public static bool operator !=(Aabb left, Aabb right)
    {
        return !left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is an <see cref="Aabb"/> exactly equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Aabb other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the AABBs are exactly equal.</summary>
    public readonly bool Equals(Aabb other)
    {
        return Position == other.Position && Size == other.Size;
    }

    /// <summary>Returns <see langword="true"/> if this AABB and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Aabb other)
    {
        return Position.IsEqualApprox(other.Position) && Size.IsEqualApprox(other.Size);
    }

    /// <summary>Serves as the hash function for <see cref="Aabb"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Position, Size);
    }

    /// <summary>Converts this <see cref="Aabb"/> to a string.</summary>
    public override readonly string ToString()
    {
        return Position.ToString() + ", " + Size.ToString();
    }

    /// <summary>Converts this <see cref="Aabb"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return Position.ToString(format) + ", " + Size.ToString(format);
    }
}
