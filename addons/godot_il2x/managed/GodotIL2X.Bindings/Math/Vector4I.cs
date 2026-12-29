// A 4D vector of integers with the public API of Godot's C# Vector4I (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A 4-element structure of integers that can be used to represent 4D grid coordinates or any other group of four integers.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vector4I : IEquatable<Vector4I>
{
    /// <summary>Enumerated index values for the axes, as returned by <see cref="MaxAxisIndex"/> and <see cref="MinAxisIndex"/>.</summary>
    public enum Axis
    {
        /// <summary>The vector's X axis.</summary>
        X = 0,

        /// <summary>The vector's Y axis.</summary>
        Y,

        /// <summary>The vector's Z axis.</summary>
        Z,

        /// <summary>The vector's W axis.</summary>
        W
    }

    /// <summary>The vector's X component. Also accessible by using the index position <c>[0]</c>.</summary>
    public int X;

    /// <summary>The vector's Y component. Also accessible by using the index position <c>[1]</c>.</summary>
    public int Y;

    /// <summary>The vector's Z component. Also accessible by using the index position <c>[2]</c>.</summary>
    public int Z;

    /// <summary>The vector's W component. Also accessible by using the index position <c>[3]</c>.</summary>
    public int W;

    /// <summary>Access vector components using their index: <c>[0]</c> is X, <c>[1]</c> Y, <c>[2]</c> Z, <c>[3]</c> W.</summary>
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
                case 3:
                    return W;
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
                case 3:
                    W = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }

    /// <summary>Helper method for deconstruction into a tuple.</summary>
    public readonly void Deconstruct(out int x, out int y, out int z, out int w)
    {
        x = X;
        y = Y;
        z = Z;
        w = W;
    }

    /// <summary>Returns a new vector with all components in absolute values (i.e. positive).</summary>
    public readonly Vector4I Abs()
    {
        return new Vector4I(Mathf.Abs(X), Mathf.Abs(Y), Mathf.Abs(Z), Mathf.Abs(W));
    }

    /// <summary>Returns a new vector with all components clamped between the components of <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector4I Clamp(Vector4I min, Vector4I max)
    {
        return new Vector4I
        (
            Mathf.Clamp(X, min.X, max.X),
            Mathf.Clamp(Y, min.Y, max.Y),
            Mathf.Clamp(Z, min.Z, max.Z),
            Mathf.Clamp(W, min.W, max.W)
        );
    }

    /// <summary>Returns a new vector with all components clamped between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector4I Clamp(int min, int max)
    {
        return new Vector4I
        (
            Mathf.Clamp(X, min, max),
            Mathf.Clamp(Y, min, max),
            Mathf.Clamp(Z, min, max),
            Mathf.Clamp(W, min, max)
        );
    }

    /// <summary>Returns the squared distance between this vector and <paramref name="to"/>.</summary>
    public readonly int DistanceSquaredTo(Vector4I to)
    {
        return (to - this).LengthSquared();
    }

    /// <summary>Returns the distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceTo(Vector4I to)
    {
        return (to - this).Length();
    }

    /// <summary>Returns the length (magnitude) of this vector.</summary>
    public readonly real_t Length()
    {
        // In 64 bit like the engine, so the sum of the squares cannot overflow.
        long x2 = (long)X * X;
        long y2 = (long)Y * Y;
        long z2 = (long)Z * Z;
        long w2 = (long)W * W;

        return (real_t)Math.Sqrt((double)(x2 + y2 + z2 + w2));
    }

    /// <summary>Returns the squared length (squared magnitude) of this vector.</summary>
    public readonly int LengthSquared()
    {
        int x2 = X * X;
        int y2 = Y * Y;
        int z2 = Z * Z;
        int w2 = W * W;

        return x2 + y2 + z2 + w2;
    }

    /// <summary>Returns the component-wise maximum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector4I Max(Vector4I with)
    {
        return new Vector4I
        (
            Mathf.Max(X, with.X),
            Mathf.Max(Y, with.Y),
            Mathf.Max(Z, with.Z),
            Mathf.Max(W, with.W)
        );
    }

    /// <summary>Returns the component-wise maximum of this vector and the number <paramref name="with"/>.</summary>
    public readonly Vector4I Max(int with)
    {
        return new Vector4I
        (
            Mathf.Max(X, with),
            Mathf.Max(Y, with),
            Mathf.Max(Z, with),
            Mathf.Max(W, with)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector4I Min(Vector4I with)
    {
        return new Vector4I
        (
            Mathf.Min(X, with.X),
            Mathf.Min(Y, with.Y),
            Mathf.Min(Z, with.Z),
            Mathf.Min(W, with.W)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and the number <paramref name="with"/>.</summary>
    public readonly Vector4I Min(int with)
    {
        return new Vector4I
        (
            Mathf.Min(X, with),
            Mathf.Min(Y, with),
            Mathf.Min(Z, with),
            Mathf.Min(W, with)
        );
    }

    /// <summary>Returns the axis of the vector's highest value. If all components are equal, this returns <see cref="Axis.X"/>.</summary>
    public readonly Axis MaxAxisIndex()
    {
        int maxIndex = 0;
        int maxValue = X;
        for (int i = 1; i < 4; i++)
        {
            int value = this[i];
            if (value > maxValue)
            {
                maxIndex = i;
                maxValue = value;
            }
        }
        return (Axis)maxIndex;
    }

    /// <summary>Returns the axis of the vector's lowest value. If all components are equal, this returns <see cref="Axis.W"/>.</summary>
    public readonly Axis MinAxisIndex()
    {
        int minIndex = 0;
        int minValue = X;
        for (int i = 1; i < 4; i++)
        {
            int value = this[i];
            if (value <= minValue)
            {
                minIndex = i;
                minValue = value;
            }
        }
        return (Axis)minIndex;
    }

    /// <summary>Returns a vector with each component set to 1, -1 or 0, depending on the sign of this vector's component.</summary>
    public readonly Vector4I Sign()
    {
        return new Vector4I(Mathf.Sign(X), Mathf.Sign(Y), Mathf.Sign(Z), Mathf.Sign(W));
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of the corresponding component in <paramref name="step"/>.</summary>
    public readonly Vector4I Snapped(Vector4I step)
    {
        return new Vector4I
        (
            SnapComponent(X, step.X),
            SnapComponent(Y, step.Y),
            SnapComponent(Z, step.Z),
            SnapComponent(W, step.W)
        );
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of <paramref name="step"/>.</summary>
    public readonly Vector4I Snapped(int step)
    {
        return new Vector4I
        (
            SnapComponent(X, step),
            SnapComponent(Y, step),
            SnapComponent(Z, step),
            SnapComponent(W, step)
        );
    }

    // The engine snaps integers in double precision. The result always fits in 64 bits.
    private static int SnapComponent(int value, int step)
    {
        return (int)(long)Mathf.Snapped((double)value, (double)step);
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
    private static readonly Vector4I _minValue = new Vector4I(int.MinValue, int.MinValue, int.MinValue, int.MinValue);
    private static readonly Vector4I _maxValue = new Vector4I(int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue);

    private static readonly Vector4I _zero = new Vector4I(0, 0, 0, 0);
    private static readonly Vector4I _one = new Vector4I(1, 1, 1, 1);

    /// <summary>Min vector, a vector with all components equal to <see cref="int.MinValue"/>.</summary>
    public static Vector4I MinValue { get { return _minValue; } }

    /// <summary>Max vector, a vector with all components equal to <see cref="int.MaxValue"/>.</summary>
    public static Vector4I MaxValue { get { return _maxValue; } }

    /// <summary>Zero vector, a vector with all components set to 0.</summary>
    public static Vector4I Zero { get { return _zero; } }

    /// <summary>One vector, a vector with all components set to 1.</summary>
    public static Vector4I One { get { return _one; } }

    /// <summary>Constructs a new <see cref="Vector4I"/> with the given components.</summary>
    public Vector4I(int x, int y, int z, int w)
    {
        X = x;
        Y = y;
        Z = z;
        W = w;
    }

    /// <summary>Adds each component of the left vector to the component of the right vector.</summary>
    public static Vector4I operator +(Vector4I left, Vector4I right)
    {
        left.X += right.X;
        left.Y += right.Y;
        left.Z += right.Z;
        left.W += right.W;
        return left;
    }

    /// <summary>Subtracts each component of the right vector from the component of the left vector.</summary>
    public static Vector4I operator -(Vector4I left, Vector4I right)
    {
        left.X -= right.X;
        left.Y -= right.Y;
        left.Z -= right.Z;
        left.W -= right.W;
        return left;
    }

    /// <summary>Returns the same vector.</summary>
    public static Vector4I operator +(Vector4I vec)
    {
        return vec;
    }

    /// <summary>Returns the negated vector.</summary>
    public static Vector4I operator -(Vector4I vec)
    {
        vec.X = -vec.X;
        vec.Y = -vec.Y;
        vec.Z = -vec.Z;
        vec.W = -vec.W;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by the given number.</summary>
    public static Vector4I operator *(Vector4I vec, int scale)
    {
        vec.X *= scale;
        vec.Y *= scale;
        vec.Z *= scale;
        vec.W *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by the given number.</summary>
    public static Vector4I operator *(int scale, Vector4I vec)
    {
        vec.X *= scale;
        vec.Y *= scale;
        vec.Z *= scale;
        vec.W *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the left vector by the component of the right vector.</summary>
    public static Vector4I operator *(Vector4I left, Vector4I right)
    {
        left.X *= right.X;
        left.Y *= right.Y;
        left.Z *= right.Z;
        left.W *= right.W;
        return left;
    }

    /// <summary>Divides each component of the vector by the given number, rounding towards zero.</summary>
    public static Vector4I operator /(Vector4I vec, int divisor)
    {
        vec.X = Divide(vec.X, divisor);
        vec.Y = Divide(vec.Y, divisor);
        vec.Z = Divide(vec.Z, divisor);
        vec.W = Divide(vec.W, divisor);
        return vec;
    }

    /// <summary>Divides each component of the vector by the component of the divisor vector, rounding towards zero.</summary>
    public static Vector4I operator /(Vector4I vec, Vector4I divisorv)
    {
        vec.X = Divide(vec.X, divisorv.X);
        vec.Y = Divide(vec.Y, divisorv.Y);
        vec.Z = Divide(vec.Z, divisorv.Z);
        vec.W = Divide(vec.W, divisorv.W);
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by the given number; the sign follows the dividend.</summary>
    public static Vector4I operator %(Vector4I vec, int divisor)
    {
        vec.X = Remainder(vec.X, divisor);
        vec.Y = Remainder(vec.Y, divisor);
        vec.Z = Remainder(vec.Z, divisor);
        vec.W = Remainder(vec.W, divisor);
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by the component of the divisor vector; the sign follows the dividend.</summary>
    public static Vector4I operator %(Vector4I vec, Vector4I divisorv)
    {
        vec.X = Remainder(vec.X, divisorv.X);
        vec.Y = Remainder(vec.Y, divisorv.Y);
        vec.Z = Remainder(vec.Z, divisorv.Z);
        vec.W = Remainder(vec.W, divisorv.W);
        return vec;
    }

    /// <summary>Returns <see langword="true"/> if the vectors are equal.</summary>
    public static bool operator ==(Vector4I left, Vector4I right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are not equal.</summary>
    public static bool operator !=(Vector4I left, Vector4I right)
    {
        return !left.Equals(right);
    }

    /// <summary>Compares two vectors by X first, then Y, Z and W.</summary>
    public static bool operator <(Vector4I left, Vector4I right)
    {
        if (left.X == right.X)
        {
            if (left.Y == right.Y)
            {
                if (left.Z == right.Z)
                {
                    return left.W < right.W;
                }
                return left.Z < right.Z;
            }
            return left.Y < right.Y;
        }
        return left.X < right.X;
    }

    /// <summary>Compares two vectors by X first, then Y, Z and W.</summary>
    public static bool operator >(Vector4I left, Vector4I right)
    {
        if (left.X == right.X)
        {
            if (left.Y == right.Y)
            {
                if (left.Z == right.Z)
                {
                    return left.W > right.W;
                }
                return left.Z > right.Z;
            }
            return left.Y > right.Y;
        }
        return left.X > right.X;
    }

    /// <summary>Compares two vectors by X first, then Y, Z and W.</summary>
    public static bool operator <=(Vector4I left, Vector4I right)
    {
        if (left.X == right.X)
        {
            if (left.Y == right.Y)
            {
                if (left.Z == right.Z)
                {
                    return left.W <= right.W;
                }
                return left.Z < right.Z;
            }
            return left.Y < right.Y;
        }
        return left.X < right.X;
    }

    /// <summary>Compares two vectors by X first, then Y, Z and W.</summary>
    public static bool operator >=(Vector4I left, Vector4I right)
    {
        if (left.X == right.X)
        {
            if (left.Y == right.Y)
            {
                if (left.Z == right.Z)
                {
                    return left.W >= right.W;
                }
                return left.Z > right.Z;
            }
            return left.Y > right.Y;
        }
        return left.X > right.X;
    }

    /// <summary>Converts this <see cref="Vector4I"/> to a <see cref="Vector4"/>.</summary>
    public static implicit operator Vector4(Vector4I value)
    {
        return new Vector4(value.X, value.Y, value.Z, value.W);
    }

    /// <summary>Converts a <see cref="Vector4"/> to a <see cref="Vector4I"/> by truncating the components' fractional digits.</summary>
    public static explicit operator Vector4I(Vector4 value)
    {
        return new Vector4I((int)value.X, (int)value.Y, (int)value.Z, (int)value.W);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Vector4I"/> that is equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Vector4I other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are equal.</summary>
    public readonly bool Equals(Vector4I other)
    {
        return X == other.X && Y == other.Y && Z == other.Z && W == other.W;
    }

    /// <summary>Serves as the hash function for <see cref="Vector4I"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y, Z, W);
    }

    /// <summary>Converts this <see cref="Vector4I"/> to a string.</summary>
    public override readonly string ToString()
    {
        return "(" + X.ToString() + ", " + Y.ToString() + ", " + Z.ToString() + ", " + W.ToString() + ")";
    }

    /// <summary>Converts this <see cref="Vector4I"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "(" + X.ToString(format) + ", " + Y.ToString(format) + ", " + Z.ToString(format) + ", " + W.ToString(format) + ")";
    }
}
