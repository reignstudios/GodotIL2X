// A 2D axis-aligned rectangle with the public API of Godot's C# Rect2 (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A 2D axis-aligned bounding box. It consists of a position and a size.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Rect2 : IEquatable<Rect2>
{
    /// <summary>Beginning corner. Typically has values lower than <see cref="End"/>.</summary>
    public Vector2 Position;

    /// <summary>Size from <see cref="Position"/> to <see cref="End"/>. Typically all components are positive.</summary>
    public Vector2 Size;

    /// <summary>Ending corner, calculated as <see cref="Position"/> plus <see cref="Size"/>. Setting it changes the size.</summary>
    public Vector2 End
    {
        readonly get { return Position + Size; }
        set { Size = value - Position; }
    }

    /// <summary>The area of this <see cref="Rect2"/>.</summary>
    public readonly real_t Area
    {
        get { return Size.X * Size.Y; }
    }

    /// <summary>Returns a <see cref="Rect2"/> with equivalent position and size, modified so that the top-left corner is the origin and width and height are positive.</summary>
    public readonly Rect2 Abs()
    {
        Vector2 end = End;
        Vector2 topLeft = end.Min(Position);
        return new Rect2(topLeft, Size.Abs());
    }

    /// <summary>Returns the intersection of this <see cref="Rect2"/> and <paramref name="b"/>, or an empty rectangle if they do not intersect.</summary>
    public readonly Rect2 Intersection(Rect2 b)
    {
        Rect2 newRect = b;

        if (!Intersects(newRect))
        {
            return new Rect2();
        }

        newRect.Position = b.Position.Max(Position);

        Vector2 bEnd = b.Position + b.Size;
        Vector2 end = Position + Size;

        newRect.Size = bEnd.Min(end) - newRect.Position;

        return newRect;
    }

    /// <summary>Returns <see langword="true"/> if this <see cref="Rect2"/> is finite, by calling <see cref="Vector2.IsFinite"/> on each component.</summary>
    public readonly bool IsFinite()
    {
        return Position.IsFinite() && Size.IsFinite();
    }

    /// <summary>Returns <see langword="true"/> if this <see cref="Rect2"/> completely encloses another one.</summary>
    public readonly bool Encloses(Rect2 b)
    {
        return b.Position.X >= Position.X && b.Position.Y >= Position.Y &&
            b.Position.X + b.Size.X <= Position.X + Size.X &&
            b.Position.Y + b.Size.Y <= Position.Y + Size.Y;
    }

    /// <summary>Returns this <see cref="Rect2"/> expanded to include a given point.</summary>
    public readonly Rect2 Expand(Vector2 to)
    {
        Rect2 expanded = this;

        Vector2 begin = expanded.Position;
        Vector2 end = expanded.Position + expanded.Size;

        if (to.X < begin.X)
        {
            begin.X = to.X;
        }
        if (to.Y < begin.Y)
        {
            begin.Y = to.Y;
        }

        if (to.X > end.X)
        {
            end.X = to.X;
        }
        if (to.Y > end.Y)
        {
            end.Y = to.Y;
        }

        expanded.Position = begin;
        expanded.Size = end - begin;

        return expanded;
    }

    /// <summary>Returns the center of the <see cref="Rect2"/>, which is equal to <see cref="Position"/> + (<see cref="Size"/> / 2).</summary>
    public readonly Vector2 GetCenter()
    {
        return Position + (Size * 0.5f);
    }

    /// <summary>Returns the support point in a given direction. This is useful for collision detection algorithms.</summary>
    public readonly Vector2 GetSupport(Vector2 direction)
    {
        Vector2 support = Position;
        if (direction.X > 0.0f)
        {
            support.X += Size.X;
        }
        if (direction.Y > 0.0f)
        {
            support.Y += Size.Y;
        }
        return support;
    }

    /// <summary>Returns a copy of the <see cref="Rect2"/> grown by the given amount of units on all the sides.</summary>
    public readonly Rect2 Grow(real_t by)
    {
        Rect2 g = this;

        g.Position.X -= by;
        g.Position.Y -= by;
        g.Size.X += by * 2;
        g.Size.Y += by * 2;

        return g;
    }

    /// <summary>Returns a copy of the <see cref="Rect2"/> grown by the given amount of units on each side individually.</summary>
    public readonly Rect2 GrowIndividual(real_t left, real_t top, real_t right, real_t bottom)
    {
        Rect2 g = this;

        g.Position.X -= left;
        g.Position.Y -= top;
        g.Size.X += left + right;
        g.Size.Y += top + bottom;

        return g;
    }

    /// <summary>Returns a copy of the <see cref="Rect2"/> grown by the given amount of units on the given <see cref="Side"/>.</summary>
    public readonly Rect2 GrowSide(Side side, real_t by)
    {
        Rect2 g = this;

        g = g.GrowIndividual(Side.Left == side ? by : 0,
            Side.Top == side ? by : 0,
            Side.Right == side ? by : 0,
            Side.Bottom == side ? by : 0);

        return g;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Rect2"/> has area, and <see langword="false"/> if it is flat, linear, empty or has a negative size.</summary>
    public readonly bool HasArea()
    {
        return Size.X > 0.0f && Size.Y > 0.0f;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Rect2"/> contains a point. The right and bottom edges are excluded.</summary>
    public readonly bool HasPoint(Vector2 point)
    {
        if (point.X < Position.X)
        {
            return false;
        }
        if (point.Y < Position.Y)
        {
            return false;
        }

        if (point.X >= Position.X + Size.X)
        {
            return false;
        }
        if (point.Y >= Position.Y + Size.Y)
        {
            return false;
        }

        return true;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Rect2"/> overlaps with <paramref name="b"/>; with <paramref name="includeBorders"/>, touching borders count too.</summary>
    public readonly bool Intersects(Rect2 b, bool includeBorders = false)
    {
        if (includeBorders)
        {
            if (Position.X > b.Position.X + b.Size.X)
            {
                return false;
            }
            if (Position.X + Size.X < b.Position.X)
            {
                return false;
            }
            if (Position.Y > b.Position.Y + b.Size.Y)
            {
                return false;
            }
            if (Position.Y + Size.Y < b.Position.Y)
            {
                return false;
            }
        }
        else
        {
            if (Position.X >= b.Position.X + b.Size.X)
            {
                return false;
            }
            if (Position.X + Size.X <= b.Position.X)
            {
                return false;
            }
            if (Position.Y >= b.Position.Y + b.Size.Y)
            {
                return false;
            }
            if (Position.Y + Size.Y <= b.Position.Y)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Returns a larger <see cref="Rect2"/> that contains this <see cref="Rect2"/> and <paramref name="b"/>.</summary>
    public readonly Rect2 Merge(Rect2 b)
    {
        Rect2 newRect;

        newRect.Position = b.Position.Min(Position);

        newRect.Size = (b.Position + b.Size).Max(Position + Size);

        newRect.Size -= newRect.Position; // Make relative again

        return newRect;
    }

    /// <summary>Constructs a <see cref="Rect2"/> from a position and size.</summary>
    public Rect2(Vector2 position, Vector2 size)
    {
        Position = position;
        Size = size;
    }

    /// <summary>Constructs a <see cref="Rect2"/> from a position, width, and height.</summary>
    public Rect2(Vector2 position, real_t width, real_t height)
    {
        Position = position;
        Size = new Vector2(width, height);
    }

    /// <summary>Constructs a <see cref="Rect2"/> from x, y, and size.</summary>
    public Rect2(real_t x, real_t y, Vector2 size)
    {
        Position = new Vector2(x, y);
        Size = size;
    }

    /// <summary>Constructs a <see cref="Rect2"/> from x, y, width, and height.</summary>
    public Rect2(real_t x, real_t y, real_t width, real_t height)
    {
        Position = new Vector2(x, y);
        Size = new Vector2(width, height);
    }

    /// <summary>Returns <see langword="true"/> if the rectangles are exactly equal.</summary>
    public static bool operator ==(Rect2 left, Rect2 right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the rectangles are not equal.</summary>
    public static bool operator !=(Rect2 left, Rect2 right)
    {
        return !left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Rect2"/> that is exactly equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Rect2 other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the rectangles are exactly equal.</summary>
    public readonly bool Equals(Rect2 other)
    {
        return Position.Equals(other.Position) && Size.Equals(other.Size);
    }

    /// <summary>Returns <see langword="true"/> if this rectangle and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Rect2 other)
    {
        return Position.IsEqualApprox(other.Position) && Size.IsEqualApprox(other.Size);
    }

    /// <summary>Serves as the hash function for <see cref="Rect2"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Position, Size);
    }

    /// <summary>Converts this <see cref="Rect2"/> to a string.</summary>
    public override readonly string ToString()
    {
        return Position.ToString() + ", " + Size.ToString();
    }

    /// <summary>Converts this <see cref="Rect2"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return Position.ToString(format) + ", " + Size.ToString(format);
    }
}
