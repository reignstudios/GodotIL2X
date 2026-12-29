// A 2D integer vector with the public API of Godot's C# Vector2I (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A 2-element structure that can be used to represent 2D grid coordinates or any other pair of integers.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vector2I : IEquatable<Vector2I>
{
    /// <summary>Enumerated index values for the axes.</summary>
    public enum Axis
    {
        /// <summary>The vector's X axis.</summary>
        X = 0,

        /// <summary>The vector's Y axis.</summary>
        Y
    }

    /// <summary>The vector's X component.</summary>
    public int X;

    /// <summary>The vector's Y component.</summary>
    public int Y;

    /// <summary>Access vector components using their index: 0 is X, 1 is Y.</summary>
    public int this[int index]
    {
        readonly get
        {
            switch (index)
            {
                case 0:
                    return X;
                case 1:
                    return Y;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
        set
        {
            switch (index)
            {
                case 0:
                    X = value;
                    return;
                case 1:
                    Y = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }

    /// <summary>Helper method for deconstruction into a tuple.</summary>
    public readonly void Deconstruct(out int x, out int y)
    {
        x = X;
        y = Y;
    }

    /// <summary>Returns a new vector with all components in absolute values.</summary>
    public readonly Vector2I Abs()
    {
        return new Vector2I(Mathf.Abs(X), Mathf.Abs(Y));
    }

    /// <summary>Returns the aspect ratio of this vector, the ratio of X to Y.</summary>
    public readonly real_t Aspect()
    {
        return X / (real_t)Y;
    }

    /// <summary>Returns a new vector with all components clamped between the components of <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector2I Clamp(Vector2I min, Vector2I max)
    {
        return new Vector2I
        (
            Mathf.Clamp(X, min.X, max.X),
            Mathf.Clamp(Y, min.Y, max.Y)
        );
    }

    /// <summary>Returns a new vector with all components clamped between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector2I Clamp(int min, int max)
    {
        return new Vector2I
        (
            Mathf.Clamp(X, min, max),
            Mathf.Clamp(Y, min, max)
        );
    }

    /// <summary>Returns the squared distance between this vector and <paramref name="to"/>.</summary>
    public readonly int DistanceSquaredTo(Vector2I to)
    {
        return (to - this).LengthSquared();
    }

    /// <summary>Returns the distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceTo(Vector2I to)
    {
        return (to - this).Length();
    }

    /// <summary>Returns the length (magnitude) of this vector.</summary>
    public readonly real_t Length()
    {
        // In 64 bits as the engine does, so that long vectors do not overflow.
        long x2 = (long)X * X;
        long y2 = (long)Y * Y;

        return (real_t)Math.Sqrt((double)(x2 + y2));
    }

    /// <summary>Returns the squared length (squared magnitude) of this vector.</summary>
    public readonly int LengthSquared()
    {
        int x2 = X * X;
        int y2 = Y * Y;

        return x2 + y2;
    }

    /// <summary>Returns the component-wise maximum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector2I Max(Vector2I with)
    {
        return new Vector2I
        (
            Mathf.Max(X, with.X),
            Mathf.Max(Y, with.Y)
        );
    }

    /// <summary>Returns the component-wise maximum of this vector and the value <paramref name="with"/>.</summary>
    public readonly Vector2I Max(int with)
    {
        return new Vector2I
        (
            Mathf.Max(X, with),
            Mathf.Max(Y, with)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector2I Min(Vector2I with)
    {
        return new Vector2I
        (
            Mathf.Min(X, with.X),
            Mathf.Min(Y, with.Y)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and the value <paramref name="with"/>.</summary>
    public readonly Vector2I Min(int with)
    {
        return new Vector2I
        (
            Mathf.Min(X, with),
            Mathf.Min(Y, with)
        );
    }

    /// <summary>Returns the axis of the vector's highest value. If both components are equal, this returns <see cref="Axis.X"/>.</summary>
    public readonly Axis MaxAxisIndex()
    {
        return X < Y ? Axis.Y : Axis.X;
    }

    /// <summary>Returns the axis of the vector's lowest value. If both components are equal, this returns <see cref="Axis.Y"/>.</summary>
    public readonly Axis MinAxisIndex()
    {
        return X < Y ? Axis.X : Axis.Y;
    }

    /// <summary>Returns a vector with each component set to 1, -1 or 0 depending on the sign of this vector's components.</summary>
    public readonly Vector2I Sign()
    {
        Vector2I v = this;
        v.X = Mathf.Sign(v.X);
        v.Y = Mathf.Sign(v.Y);
        return v;
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of the corresponding component in <paramref name="step"/>.</summary>
    public readonly Vector2I Snapped(Vector2I step)
    {
        return new Vector2I
        (
            (int)(long)Mathf.Snapped((double)X, (double)step.X),
            (int)(long)Mathf.Snapped((double)Y, (double)step.Y)
        );
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of <paramref name="step"/>.</summary>
    public readonly Vector2I Snapped(int step)
    {
        return new Vector2I
        (
            (int)(long)Mathf.Snapped((double)X, (double)step),
            (int)(long)Mathf.Snapped((double)Y, (double)step)
        );
    }

    // Like the engine, int.MinValue / -1 gives int.MinValue and int.MinValue % -1 gives 0, not an overflow.
    private static int Divide(int dividend, int divisor)
    {
        return divisor == -1 ? -dividend : dividend / divisor;
    }

    private static int Remainder(int dividend, int divisor)
    {
        return divisor == -1 ? 0 : dividend % divisor;
    }

    // Constants
    private static readonly Vector2I _minValue = new Vector2I(int.MinValue, int.MinValue);
    private static readonly Vector2I _maxValue = new Vector2I(int.MaxValue, int.MaxValue);

    private static readonly Vector2I _zero = new Vector2I(0, 0);
    private static readonly Vector2I _one = new Vector2I(1, 1);

    private static readonly Vector2I _up = new Vector2I(0, -1);
    private static readonly Vector2I _down = new Vector2I(0, 1);
    private static readonly Vector2I _right = new Vector2I(1, 0);
    private static readonly Vector2I _left = new Vector2I(-1, 0);

    /// <summary>Min vector, a vector with all components equal to <see cref="int.MinValue"/>.</summary>
    public static Vector2I MinValue { get { return _minValue; } }

    /// <summary>Max vector, a vector with all components equal to <see cref="int.MaxValue"/>.</summary>
    public static Vector2I MaxValue { get { return _maxValue; } }

    /// <summary>Zero vector, a vector with all components set to 0.</summary>
    public static Vector2I Zero { get { return _zero; } }

    /// <summary>One vector, a vector with all components set to 1.</summary>
    public static Vector2I One { get { return _one; } }

    /// <summary>Up unit vector. Y is down in 2D, so this vector points -Y.</summary>
    public static Vector2I Up { get { return _up; } }

    /// <summary>Down unit vector. Y is down in 2D, so this vector points +Y.</summary>
    public static Vector2I Down { get { return _down; } }

    /// <summary>Right unit vector. Represents the direction of right.</summary>
    public static Vector2I Right { get { return _right; } }

    /// <summary>Left unit vector. Represents the direction of left.</summary>
    public static Vector2I Left { get { return _left; } }

    /// <summary>Constructs a new <see cref="Vector2I"/> with the given components.</summary>
    public Vector2I(int x, int y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Adds each component of the two vectors.</summary>
    public static Vector2I operator +(Vector2I left, Vector2I right)
    {
        left.X += right.X;
        left.Y += right.Y;
        return left;
    }

    /// <summary>Subtracts each component of <paramref name="right"/> from <paramref name="left"/>.</summary>
    public static Vector2I operator -(Vector2I left, Vector2I right)
    {
        left.X -= right.X;
        left.Y -= right.Y;
        return left;
    }

    /// <summary>Returns the vector unchanged.</summary>
    public static Vector2I operator +(Vector2I vec) => vec;

    /// <summary>Returns the negated vector.</summary>
    public static Vector2I operator -(Vector2I vec)
    {
        vec.X = -vec.X;
        vec.Y = -vec.Y;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by <paramref name="scale"/>.</summary>
    public static Vector2I operator *(Vector2I vec, int scale)
    {
        vec.X *= scale;
        vec.Y *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by <paramref name="scale"/>.</summary>
    public static Vector2I operator *(int scale, Vector2I vec)
    {
        vec.X *= scale;
        vec.Y *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the two vectors.</summary>
    public static Vector2I operator *(Vector2I left, Vector2I right)
    {
        left.X *= right.X;
        left.Y *= right.Y;
        return left;
    }

    /// <summary>Divides each component of the vector by <paramref name="divisor"/> (integer division).</summary>
    public static Vector2I operator /(Vector2I vec, int divisor)
    {
        vec.X = Divide(vec.X, divisor);
        vec.Y = Divide(vec.Y, divisor);
        return vec;
    }

    /// <summary>Divides each component of the vector by the components of <paramref name="divisorv"/> (integer division).</summary>
    public static Vector2I operator /(Vector2I vec, Vector2I divisorv)
    {
        vec.X = Divide(vec.X, divisorv.X);
        vec.Y = Divide(vec.Y, divisorv.Y);
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by <paramref name="divisor"/> (the sign follows the dividend).</summary>
    public static Vector2I operator %(Vector2I vec, int divisor)
    {
        vec.X = Remainder(vec.X, divisor);
        vec.Y = Remainder(vec.Y, divisor);
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by the components of <paramref name="divisorv"/> (the sign follows the dividend).</summary>
    public static Vector2I operator %(Vector2I vec, Vector2I divisorv)
    {
        vec.X = Remainder(vec.X, divisorv.X);
        vec.Y = Remainder(vec.Y, divisorv.Y);
        return vec;
    }

    /// <summary>Returns <see langword="true"/> if the vectors are equal.</summary>
    public static bool operator ==(Vector2I left, Vector2I right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are not equal.</summary>
    public static bool operator !=(Vector2I left, Vector2I right)
    {
        return !left.Equals(right);
    }

    /// <summary>Compares two vectors by X first, then by Y.</summary>
    public static bool operator <(Vector2I left, Vector2I right)
    {
        if (left.X == right.X)
        {
            return left.Y < right.Y;
        }
        return left.X < right.X;
    }

    /// <summary>Compares two vectors by X first, then by Y.</summary>
    public static bool operator >(Vector2I left, Vector2I right)
    {
        if (left.X == right.X)
        {
            return left.Y > right.Y;
        }
        return left.X > right.X;
    }

    /// <summary>Compares two vectors by X first, then by Y.</summary>
    public static bool operator <=(Vector2I left, Vector2I right)
    {
        if (left.X == right.X)
        {
            return left.Y <= right.Y;
        }
        return left.X < right.X;
    }

    /// <summary>Compares two vectors by X first, then by Y.</summary>
    public static bool operator >=(Vector2I left, Vector2I right)
    {
        if (left.X == right.X)
        {
            return left.Y >= right.Y;
        }
        return left.X > right.X;
    }

    /// <summary>Converts this <see cref="Vector2I"/> to a <see cref="Vector2"/>.</summary>
    public static implicit operator Vector2(Vector2I value)
    {
        return new Vector2(value.X, value.Y);
    }

    /// <summary>Converts a <see cref="Vector2"/> to a <see cref="Vector2I"/> by truncating the components.</summary>
    public static explicit operator Vector2I(Vector2 value)
    {
        return new Vector2I((int)value.X, (int)value.Y);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Vector2I"/> that is equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Vector2I other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are equal.</summary>
    public readonly bool Equals(Vector2I other)
    {
        return X == other.X && Y == other.Y;
    }

    /// <summary>Serves as the hash function for <see cref="Vector2I"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y);
    }

    /// <summary>Converts this <see cref="Vector2I"/> to a string.</summary>
    public override readonly string ToString()
    {
        return "(" + X.ToString() + ", " + Y.ToString() + ")";
    }

    /// <summary>Converts this <see cref="Vector2I"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "(" + X.ToString(format) + ", " + Y.ToString(format) + ")";
    }
}
