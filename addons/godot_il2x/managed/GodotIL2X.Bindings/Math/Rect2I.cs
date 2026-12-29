// A 2D axis-aligned integer rectangle with the public API of Godot's C# Rect2I (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A 2D axis-aligned bounding box using integers. It consists of a position and a size.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Rect2I : IEquatable<Rect2I>
{
    /// <summary>Beginning corner. Typically has values lower than <see cref="End"/>.</summary>
    public Vector2I Position;

    /// <summary>Size from <see cref="Position"/> to <see cref="End"/>. Typically all components are positive.</summary>
    public Vector2I Size;

    /// <summary>Ending corner, calculated as <see cref="Position"/> plus <see cref="Size"/>. Setting it changes the size.</summary>
    public Vector2I End
    {
        readonly get { return Position + Size; }
        set { Size = value - Position; }
    }

    /// <summary>The area of this <see cref="Rect2I"/>.</summary>
    public readonly int Area
    {
        get { return Size.X * Size.Y; }
    }

    /// <summary>Returns a <see cref="Rect2I"/> with equivalent position and size, modified so that the top-left corner is the origin and width and height are positive.</summary>
    public readonly Rect2I Abs()
    {
        Vector2I end = End;
        Vector2I topLeft = end.Min(Position);
        return new Rect2I(topLeft, Size.Abs());
    }

    /// <summary>Returns the intersection of this <see cref="Rect2I"/> and <paramref name="b"/>, or an empty rectangle if they do not intersect.</summary>
    public readonly Rect2I Intersection(Rect2I b)
    {
        Rect2I newRect = b;

        if (!Intersects(newRect))
        {
            return new Rect2I();
        }

        newRect.Position = b.Position.Max(Position);

        Vector2I bEnd = b.Position + b.Size;
        Vector2I end = Position + Size;

        newRect.Size = bEnd.Min(end) - newRect.Position;

        return newRect;
    }

    /// <summary>Returns <see langword="true"/> if this <see cref="Rect2I"/> completely encloses another one.</summary>
    public readonly bool Encloses(Rect2I b)
    {
        return b.Position.X >= Position.X && b.Position.Y >= Position.Y &&
            b.Position.X + b.Size.X <= Position.X + Size.X &&
            b.Position.Y + b.Size.Y <= Position.Y + Size.Y;
    }

    /// <summary>Returns this <see cref="Rect2I"/> expanded to include a given point.</summary>
    public readonly Rect2I Expand(Vector2I to)
    {
        Rect2I expanded = this;

        Vector2I begin = expanded.Position;
        Vector2I end = expanded.Position + expanded.Size;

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

    /// <summary>Returns the center of the <see cref="Rect2I"/>, which is equal to <see cref="Position"/> + (<see cref="Size"/> / 2), rounded down for odd sizes.</summary>
    public readonly Vector2I GetCenter()
    {
        return Position + (Size / 2);
    }

    /// <summary>Returns a copy of the <see cref="Rect2I"/> grown by the given amount of units on all the sides.</summary>
    public readonly Rect2I Grow(int by)
    {
        Rect2I g = this;

        g.Position.X -= by;
        g.Position.Y -= by;
        g.Size.X += by * 2;
        g.Size.Y += by * 2;

        return g;
    }

    /// <summary>Returns a copy of the <see cref="Rect2I"/> grown by the given amount of units on each side individually.</summary>
    public readonly Rect2I GrowIndividual(int left, int top, int right, int bottom)
    {
        Rect2I g = this;

        g.Position.X -= left;
        g.Position.Y -= top;
        g.Size.X += left + right;
        g.Size.Y += top + bottom;

        return g;
    }

    /// <summary>Returns a copy of the <see cref="Rect2I"/> grown by the given amount of units on the given <see cref="Side"/>.</summary>
    public readonly Rect2I GrowSide(Side side, int by)
    {
        Rect2I g = this;

        g = g.GrowIndividual(Side.Left == side ? by : 0,
            Side.Top == side ? by : 0,
            Side.Right == side ? by : 0,
            Side.Bottom == side ? by : 0);

        return g;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Rect2I"/> has area, and <see langword="false"/> if it is flat, linear, empty or has a negative size.</summary>
    public readonly bool HasArea()
    {
        return Size.X > 0 && Size.Y > 0;
    }

    /// <summary>Returns <see langword="true"/> if the <see cref="Rect2I"/> contains a point. The right and bottom edges are excluded.</summary>
    public readonly bool HasPoint(Vector2I point)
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

    /// <summary>Returns <see langword="true"/> if the <see cref="Rect2I"/> overlaps with <paramref name="b"/> (touching borders do not count).</summary>
    public readonly bool Intersects(Rect2I b)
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

        return true;
    }

    /// <summary>Returns a larger <see cref="Rect2I"/> that contains this <see cref="Rect2I"/> and <paramref name="b"/>.</summary>
    public readonly Rect2I Merge(Rect2I b)
    {
        Rect2I newRect;

        newRect.Position = b.Position.Min(Position);

        newRect.Size = (b.Position + b.Size).Max(Position + Size);

        newRect.Size -= newRect.Position; // Make relative again

        return newRect;
    }

    /// <summary>Constructs a <see cref="Rect2I"/> from a position and size.</summary>
    public Rect2I(Vector2I position, Vector2I size)
    {
        Position = position;
        Size = size;
    }

    /// <summary>Constructs a <see cref="Rect2I"/> from a position, width, and height.</summary>
    public Rect2I(Vector2I position, int width, int height)
    {
        Position = position;
        Size = new Vector2I(width, height);
    }

    /// <summary>Constructs a <see cref="Rect2I"/> from x, y, and size.</summary>
    public Rect2I(int x, int y, Vector2I size)
    {
        Position = new Vector2I(x, y);
        Size = size;
    }

    /// <summary>Constructs a <see cref="Rect2I"/> from x, y, width, and height.</summary>
    public Rect2I(int x, int y, int width, int height)
    {
        Position = new Vector2I(x, y);
        Size = new Vector2I(width, height);
    }

    /// <summary>Returns <see langword="true"/> if the rectangles are equal.</summary>
    public static bool operator ==(Rect2I left, Rect2I right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the rectangles are not equal.</summary>
    public static bool operator !=(Rect2I left, Rect2I right)
    {
        return !left.Equals(right);
    }

    /// <summary>Converts this <see cref="Rect2I"/> to a <see cref="Rect2"/>.</summary>
    public static implicit operator Rect2(Rect2I value)
    {
        return new Rect2(value.Position, value.Size);
    }

    /// <summary>Converts a <see cref="Rect2"/> to a <see cref="Rect2I"/> by truncating the components.</summary>
    public static explicit operator Rect2I(Rect2 value)
    {
        return new Rect2I((Vector2I)value.Position, (Vector2I)value.Size);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Rect2I"/> that is equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Rect2I other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the rectangles are equal.</summary>
    public readonly bool Equals(Rect2I other)
    {
        return Position.Equals(other.Position) && Size.Equals(other.Size);
    }

    /// <summary>Serves as the hash function for <see cref="Rect2I"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Position, Size);
    }

    /// <summary>Converts this <see cref="Rect2I"/> to a string.</summary>
    public override readonly string ToString()
    {
        return Position.ToString() + ", " + Size.ToString();
    }

    /// <summary>Converts this <see cref="Rect2I"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return Position.ToString(format) + ", " + Size.ToString(format);
    }
}
