// A 3D vector of integers with the public API of Godot's C# Vector3I (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A 3-element structure that can be used to represent 3D grid coordinates or any other triple of integers.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vector3I : IEquatable<Vector3I>
{
    /// <summary>Enumerated index values for the axes.</summary>
    public enum Axis
    {
        /// <summary>The vector's X axis.</summary>
        X = 0,

        /// <summary>The vector's Y axis.</summary>
        Y,

        /// <summary>The vector's Z axis.</summary>
        Z
    }

    /// <summary>The vector's X component.</summary>
    public int X;

    /// <summary>The vector's Y component.</summary>
    public int Y;

    /// <summary>The vector's Z component.</summary>
    public int Z;

    /// <summary>Access vector components using their index (0 is X, 1 is Y, 2 is Z).</summary>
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
                case 2:
                    return Z;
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
                case 2:
                    Z = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }

    /// <summary>Helper method for deconstruction into a tuple.</summary>
    public readonly void Deconstruct(out int x, out int y, out int z)
    {
        x = X;
        y = Y;
        z = Z;
    }

    /// <summary>Returns a new vector with all components in absolute values.</summary>
    public readonly Vector3I Abs()
    {
        return new Vector3I(Mathf.Abs(X), Mathf.Abs(Y), Mathf.Abs(Z));
    }

    /// <summary>Returns a new vector with all components clamped between the components of <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector3I Clamp(Vector3I min, Vector3I max)
    {
        return new Vector3I
        (
            Mathf.Clamp(X, min.X, max.X),
            Mathf.Clamp(Y, min.Y, max.Y),
            Mathf.Clamp(Z, min.Z, max.Z)
        );
    }

    /// <summary>Returns a new vector with all components clamped between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector3I Clamp(int min, int max)
    {
        return new Vector3I
        (
            Mathf.Clamp(X, min, max),
            Mathf.Clamp(Y, min, max),
            Mathf.Clamp(Z, min, max)
        );
    }

    /// <summary>Returns the squared distance between this vector and <paramref name="to"/>.</summary>
    public readonly int DistanceSquaredTo(Vector3I to)
    {
        return (to - this).LengthSquared();
    }

    /// <summary>Returns the distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceTo(Vector3I to)
    {
        return (to - this).Length();
    }

    /// <summary>Returns the length (magnitude) of this vector.</summary>
    public readonly real_t Length()
    {
        // The squares are summed in 64 bits, as the engine does, so that large components do not overflow.
        long x2 = (long)X * X;
        long y2 = (long)Y * Y;
        long z2 = (long)Z * Z;

        return (real_t)Math.Sqrt((double)(x2 + y2 + z2));
    }

    /// <summary>Returns the squared length (squared magnitude) of this vector.</summary>
    public readonly int LengthSquared()
    {
        int x2 = X * X;
        int y2 = Y * Y;
        int z2 = Z * Z;

        return x2 + y2 + z2;
    }

    /// <summary>Returns the component-wise maximum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3I Max(Vector3I with)
    {
        return new Vector3I
        (
            Mathf.Max(X, with.X),
            Mathf.Max(Y, with.Y),
            Mathf.Max(Z, with.Z)
        );
    }

    /// <summary>Returns the component-wise maximum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3I Max(int with)
    {
        return new Vector3I
        (
            Mathf.Max(X, with),
            Mathf.Max(Y, with),
            Mathf.Max(Z, with)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3I Min(Vector3I with)
    {
        return new Vector3I
        (
            Mathf.Min(X, with.X),
            Mathf.Min(Y, with.Y),
            Mathf.Min(Z, with.Z)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3I Min(int with)
    {
        return new Vector3I
        (
            Mathf.Min(X, with),
            Mathf.Min(Y, with),
            Mathf.Min(Z, with)
        );
    }

    /// <summary>Returns the axis of the vector's highest value. If all components are equal, this returns <see cref="Axis.X"/>.</summary>
    public readonly Axis MaxAxisIndex()
    {
        return X < Y ? (Y < Z ? Axis.Z : Axis.Y) : (X < Z ? Axis.Z : Axis.X);
    }

    /// <summary>Returns the axis of the vector's lowest value. If all components are equal, this returns <see cref="Axis.Z"/>.</summary>
    public readonly Axis MinAxisIndex()
    {
        return X < Y ? (X < Z ? Axis.X : Axis.Z) : (Y < Z ? Axis.Y : Axis.Z);
    }

    /// <summary>Returns a vector with each component set to 1, -1 or 0 depending on the sign of this vector's components.</summary>
    public readonly Vector3I Sign()
    {
        Vector3I v = this;
        v.X = Mathf.Sign(v.X);
        v.Y = Mathf.Sign(v.Y);
        v.Z = Mathf.Sign(v.Z);
        return v;
    }

    /// <summary>Returns a new vector with each component snapped to the closest multiple of the corresponding component in <paramref name="step"/>.</summary>
    public readonly Vector3I Snapped(Vector3I step)
    {
        return new Vector3I
        (
            SnappedInt(X, step.X),
            SnappedInt(Y, step.Y),
            SnappedInt(Z, step.Z)
        );
    }

    /// <summary>Returns a new vector with each component snapped to the closest multiple of <paramref name="step"/>.</summary>
    public readonly Vector3I Snapped(int step)
    {
        return new Vector3I
        (
            SnappedInt(X, step),
            SnappedInt(Y, step),
            SnappedInt(Z, step)
        );
    }

    private static int SnappedInt(int value, int step)
    {
        if (step == 0)
        {
            return value;
        }
        // The same as (int)Mathf.Snapped((double)value, (double)step), but the conversion back goes
        // through 64 bits, so that a result just outside the range of int wraps instead of being undefined.
        return (int)(long)(Math.Floor(((double)value / step) + 0.5) * step);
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
    private static readonly Vector3I _minValue = new Vector3I(int.MinValue, int.MinValue, int.MinValue);
    private static readonly Vector3I _maxValue = new Vector3I(int.MaxValue, int.MaxValue, int.MaxValue);

    private static readonly Vector3I _zero = new Vector3I(0, 0, 0);
    private static readonly Vector3I _one = new Vector3I(1, 1, 1);

    private static readonly Vector3I _up = new Vector3I(0, 1, 0);
    private static readonly Vector3I _down = new Vector3I(0, -1, 0);
    private static readonly Vector3I _right = new Vector3I(1, 0, 0);
    private static readonly Vector3I _left = new Vector3I(-1, 0, 0);
    private static readonly Vector3I _forward = new Vector3I(0, 0, -1);
    private static readonly Vector3I _back = new Vector3I(0, 0, 1);

    /// <summary>Min vector, a vector with all components equal to <see cref="int.MinValue"/>.</summary>
    public static Vector3I MinValue { get { return _minValue; } }

    /// <summary>Max vector, a vector with all components equal to <see cref="int.MaxValue"/>.</summary>
    public static Vector3I MaxValue { get { return _maxValue; } }

    /// <summary>Zero vector, a vector with all components set to 0.</summary>
    public static Vector3I Zero { get { return _zero; } }

    /// <summary>One vector, a vector with all components set to 1.</summary>
    public static Vector3I One { get { return _one; } }

    /// <summary>Up unit vector: (0, 1, 0).</summary>
    public static Vector3I Up { get { return _up; } }

    /// <summary>Down unit vector: (0, -1, 0).</summary>
    public static Vector3I Down { get { return _down; } }

    /// <summary>Right unit vector: (1, 0, 0).</summary>
    public static Vector3I Right { get { return _right; } }

    /// <summary>Left unit vector: (-1, 0, 0).</summary>
    public static Vector3I Left { get { return _left; } }

    /// <summary>Forward unit vector: (0, 0, -1).</summary>
    public static Vector3I Forward { get { return _forward; } }

    /// <summary>Back unit vector: (0, 0, 1).</summary>
    public static Vector3I Back { get { return _back; } }

    /// <summary>Constructs a new <see cref="Vector3I"/> with the given components.</summary>
    public Vector3I(int x, int y, int z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    /// <summary>Adds each component of the two vectors.</summary>
    public static Vector3I operator +(Vector3I left, Vector3I right)
    {
        left.X += right.X;
        left.Y += right.Y;
        left.Z += right.Z;
        return left;
    }

    /// <summary>Subtracts each component of <paramref name="right"/> from <paramref name="left"/>.</summary>
    public static Vector3I operator -(Vector3I left, Vector3I right)
    {
        left.X -= right.X;
        left.Y -= right.Y;
        left.Z -= right.Z;
        return left;
    }

    /// <summary>Returns the vector unchanged.</summary>
    public static Vector3I operator +(Vector3I vec)
    {
        return vec;
    }

    /// <summary>Returns the negated vector.</summary>
    public static Vector3I operator -(Vector3I vec)
    {
        vec.X = -vec.X;
        vec.Y = -vec.Y;
        vec.Z = -vec.Z;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by <paramref name="scale"/>.</summary>
    public static Vector3I operator *(Vector3I vec, int scale)
    {
        vec.X *= scale;
        vec.Y *= scale;
        vec.Z *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by <paramref name="scale"/>.</summary>
    public static Vector3I operator *(int scale, Vector3I vec)
    {
        vec.X *= scale;
        vec.Y *= scale;
        vec.Z *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the two vectors.</summary>
    public static Vector3I operator *(Vector3I left, Vector3I right)
    {
        left.X *= right.X;
        left.Y *= right.Y;
        left.Z *= right.Z;
        return left;
    }

    /// <summary>Divides each component of the vector by <paramref name="divisor"/> (integer division).</summary>
    public static Vector3I operator /(Vector3I vec, int divisor)
    {
        vec.X = Divide(vec.X, divisor);
        vec.Y = Divide(vec.Y, divisor);
        vec.Z = Divide(vec.Z, divisor);
        return vec;
    }

    /// <summary>Divides each component of the vector by the components of <paramref name="divisorv"/> (integer division).</summary>
    public static Vector3I operator /(Vector3I vec, Vector3I divisorv)
    {
        vec.X = Divide(vec.X, divisorv.X);
        vec.Y = Divide(vec.Y, divisorv.Y);
        vec.Z = Divide(vec.Z, divisorv.Z);
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by <paramref name="divisor"/> (the sign follows the dividend).</summary>
    public static Vector3I operator %(Vector3I vec, int divisor)
    {
        vec.X = Remainder(vec.X, divisor);
        vec.Y = Remainder(vec.Y, divisor);
        vec.Z = Remainder(vec.Z, divisor);
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by the components of <paramref name="divisorv"/> (the sign follows the dividend).</summary>
    public static Vector3I operator %(Vector3I vec, Vector3I divisorv)
    {
        vec.X = Remainder(vec.X, divisorv.X);
        vec.Y = Remainder(vec.Y, divisorv.Y);
        vec.Z = Remainder(vec.Z, divisorv.Z);
        return vec;
    }

    /// <summary>Returns <see langword="true"/> if the vectors are equal.</summary>
    public static bool operator ==(Vector3I left, Vector3I right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are not equal.</summary>
    public static bool operator !=(Vector3I left, Vector3I right)
    {
        return !left.Equals(right);
    }

    /// <summary>Compares two vectors by X, then Y, then Z.</summary>
    public static bool operator <(Vector3I left, Vector3I right)
    {
        if (left.X == right.X)
        {
            if (left.Y == right.Y)
            {
                return left.Z < right.Z;
            }
            return left.Y < right.Y;
        }
        return left.X < right.X;
    }

    /// <summary>Compares two vectors by X, then Y, then Z.</summary>
    public static bool operator >(Vector3I left, Vector3I right)
    {
        if (left.X == right.X)
        {
            if (left.Y == right.Y)
            {
                return left.Z > right.Z;
            }
            return left.Y > right.Y;
        }
        return left.X > right.X;
    }

    /// <summary>Compares two vectors by X, then Y, then Z.</summary>
    public static bool operator <=(Vector3I left, Vector3I right)
    {
        if (left.X == right.X)
        {
            if (left.Y == right.Y)
            {
                return left.Z <= right.Z;
            }
            return left.Y < right.Y;
        }
        return left.X < right.X;
    }

    /// <summary>Compares two vectors by X, then Y, then Z.</summary>
    public static bool operator >=(Vector3I left, Vector3I right)
    {
        if (left.X == right.X)
        {
            if (left.Y == right.Y)
            {
                return left.Z >= right.Z;
            }
            return left.Y > right.Y;
        }
        return left.X > right.X;
    }

    /// <summary>Converts this <see cref="Vector3I"/> to a <see cref="Vector3"/>.</summary>
    public static implicit operator Vector3(Vector3I value)
    {
        return new Vector3(value.X, value.Y, value.Z);
    }

    /// <summary>Converts a <see cref="Vector3"/> to a <see cref="Vector3I"/> by truncating the components' fractional digits.</summary>
    public static explicit operator Vector3I(Vector3 value)
    {
        return new Vector3I((int)value.X, (int)value.Y, (int)value.Z);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Vector3I"/> equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Vector3I other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are equal.</summary>
    public readonly bool Equals(Vector3I other)
    {
        return X == other.X && Y == other.Y && Z == other.Z;
    }

    /// <summary>Serves as the hash function for <see cref="Vector3I"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y, Z);
    }

    /// <summary>Converts this <see cref="Vector3I"/> to a string.</summary>
    public override readonly string ToString()
    {
        return "(" + X.ToString() + ", " + Y.ToString() + ", " + Z.ToString() + ")";
    }

    /// <summary>Converts this <see cref="Vector3I"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "(" + X.ToString(format) + ", " + Y.ToString(format) + ", " + Z.ToString(format) + ")";
    }
}
