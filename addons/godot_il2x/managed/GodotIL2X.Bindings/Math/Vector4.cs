// A 4D vector with the public API of Godot's C# Vector4 (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A 4-element structure that can be used to represent positions in 4D space or any other group of four numbers.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vector4 : IEquatable<Vector4>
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
    public real_t X;

    /// <summary>The vector's Y component. Also accessible by using the index position <c>[1]</c>.</summary>
    public real_t Y;

    /// <summary>The vector's Z component. Also accessible by using the index position <c>[2]</c>.</summary>
    public real_t Z;

    /// <summary>The vector's W component. Also accessible by using the index position <c>[3]</c>.</summary>
    public real_t W;

    // The tolerance of IsNormalized, the engine's UNIT_EPSILON.
    private const real_t UnitEpsilon = (real_t)0.001;

    /// <summary>Access vector components using their index: <c>[0]</c> is X, <c>[1]</c> Y, <c>[2]</c> Z, <c>[3]</c> W.</summary>
    public real_t this[int index]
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
    public readonly void Deconstruct(out real_t x, out real_t y, out real_t z, out real_t w)
    {
        x = X;
        y = Y;
        z = Z;
        w = W;
    }

    internal void Normalize()
    {
        if (!IsFinite())
        {
            // As the engine does: a vector that is not finite has no direction.
            X = Y = Z = W = 0;
            return;
        }

        real_t lengthsq = LengthSquared();

        if (lengthsq == 0)
        {
            X = Y = Z = W = 0;
        }
        else
        {
            real_t length = Mathf.Sqrt(lengthsq);
            X /= length;
            Y /= length;
            Z /= length;
            W /= length;
        }
    }

    /// <summary>Returns a new vector with all components in absolute values (i.e. positive).</summary>
    public readonly Vector4 Abs()
    {
        return new Vector4(Mathf.Abs(X), Mathf.Abs(Y), Mathf.Abs(Z), Mathf.Abs(W));
    }

    /// <summary>Returns a new vector with all components rounded up (towards positive infinity).</summary>
    public readonly Vector4 Ceil()
    {
        return new Vector4(Mathf.Ceil(X), Mathf.Ceil(Y), Mathf.Ceil(Z), Mathf.Ceil(W));
    }

    /// <summary>Returns a new vector with all components clamped between the components of <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector4 Clamp(Vector4 min, Vector4 max)
    {
        return new Vector4
        (
            Mathf.Clamp(X, min.X, max.X),
            Mathf.Clamp(Y, min.Y, max.Y),
            Mathf.Clamp(Z, min.Z, max.Z),
            Mathf.Clamp(W, min.W, max.W)
        );
    }

    /// <summary>Returns a new vector with all components clamped between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector4 Clamp(real_t min, real_t max)
    {
        return new Vector4
        (
            Mathf.Clamp(X, min, max),
            Mathf.Clamp(Y, min, max),
            Mathf.Clamp(Z, min, max),
            Mathf.Clamp(W, min, max)
        );
    }

    /// <summary>Performs a cubic interpolation between this vector and <paramref name="b"/>, with <paramref name="preA"/> and <paramref name="postB"/> as handles.</summary>
    public readonly Vector4 CubicInterpolate(Vector4 b, Vector4 preA, Vector4 postB, real_t weight)
    {
        return new Vector4
        (
            Mathf.CubicInterpolate(X, b.X, preA.X, postB.X, weight),
            Mathf.CubicInterpolate(Y, b.Y, preA.Y, postB.Y, weight),
            Mathf.CubicInterpolate(Z, b.Z, preA.Z, postB.Z, weight),
            Mathf.CubicInterpolate(W, b.W, preA.W, postB.W, weight)
        );
    }

    /// <summary>Like <see cref="CubicInterpolate"/>, with time values for a smoother result.</summary>
    public readonly Vector4 CubicInterpolateInTime(Vector4 b, Vector4 preA, Vector4 postB, real_t weight, real_t t, real_t preAT, real_t postBT)
    {
        return new Vector4
        (
            Mathf.CubicInterpolateInTime(X, b.X, preA.X, postB.X, weight, t, preAT, postBT),
            Mathf.CubicInterpolateInTime(Y, b.Y, preA.Y, postB.Y, weight, t, preAT, postBT),
            Mathf.CubicInterpolateInTime(Z, b.Z, preA.Z, postB.Z, weight, t, preAT, postBT),
            Mathf.CubicInterpolateInTime(W, b.W, preA.W, postB.W, weight, t, preAT, postBT)
        );
    }

    /// <summary>Returns the normalized vector pointing from this vector to <paramref name="to"/>.</summary>
    public readonly Vector4 DirectionTo(Vector4 to)
    {
        Vector4 ret = new Vector4(to.X - X, to.Y - Y, to.Z - Z, to.W - W);
        ret.Normalize();
        return ret;
    }

    /// <summary>Returns the squared distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceSquaredTo(Vector4 to)
    {
        return (to - this).LengthSquared();
    }

    /// <summary>Returns the distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceTo(Vector4 to)
    {
        return (to - this).Length();
    }

    /// <summary>Returns the dot product of this vector and <paramref name="with"/>.</summary>
    public readonly real_t Dot(Vector4 with)
    {
        return (X * with.X) + (Y * with.Y) + (Z * with.Z) + (W * with.W);
    }

    /// <summary>Returns a new vector with all components rounded down (towards negative infinity).</summary>
    public readonly Vector4 Floor()
    {
        return new Vector4(Mathf.Floor(X), Mathf.Floor(Y), Mathf.Floor(Z), Mathf.Floor(W));
    }

    /// <summary>Returns the inverse of this vector, the same as <c>new Vector4(1 / v.X, 1 / v.Y, 1 / v.Z, 1 / v.W)</c>.</summary>
    public readonly Vector4 Inverse()
    {
        return new Vector4(1 / X, 1 / Y, 1 / Z, 1 / W);
    }

    /// <summary>Returns <see langword="true"/> if every component is finite.</summary>
    public readonly bool IsFinite()
    {
        return Mathf.IsFinite(X) && Mathf.IsFinite(Y) && Mathf.IsFinite(Z) && Mathf.IsFinite(W);
    }

    /// <summary>Returns <see langword="true"/> if the vector is normalized, i.e. its length is approximately 1.</summary>
    public readonly bool IsNormalized()
    {
        return Mathf.IsEqualApprox(LengthSquared(), 1, UnitEpsilon);
    }

    /// <summary>Returns the length (magnitude) of this vector.</summary>
    public readonly real_t Length()
    {
        real_t x2 = X * X;
        real_t y2 = Y * Y;
        real_t z2 = Z * Z;
        real_t w2 = W * W;

        return Mathf.Sqrt(x2 + y2 + z2 + w2);
    }

    /// <summary>Returns the squared length (squared magnitude) of this vector.</summary>
    public readonly real_t LengthSquared()
    {
        real_t x2 = X * X;
        real_t y2 = Y * Y;
        real_t z2 = Z * Z;
        real_t w2 = W * W;

        return x2 + y2 + z2 + w2;
    }

    /// <summary>Returns the result of the linear interpolation between this vector and <paramref name="to"/> by <paramref name="weight"/>.</summary>
    public readonly Vector4 Lerp(Vector4 to, real_t weight)
    {
        return new Vector4
        (
            Mathf.Lerp(X, to.X, weight),
            Mathf.Lerp(Y, to.Y, weight),
            Mathf.Lerp(Z, to.Z, weight),
            Mathf.Lerp(W, to.W, weight)
        );
    }

    /// <summary>Returns the component-wise maximum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector4 Max(Vector4 with)
    {
        return new Vector4
        (
            Mathf.Max(X, with.X),
            Mathf.Max(Y, with.Y),
            Mathf.Max(Z, with.Z),
            Mathf.Max(W, with.W)
        );
    }

    /// <summary>Returns the component-wise maximum of this vector and the number <paramref name="with"/>.</summary>
    public readonly Vector4 Max(real_t with)
    {
        return new Vector4
        (
            Mathf.Max(X, with),
            Mathf.Max(Y, with),
            Mathf.Max(Z, with),
            Mathf.Max(W, with)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector4 Min(Vector4 with)
    {
        return new Vector4
        (
            Mathf.Min(X, with.X),
            Mathf.Min(Y, with.Y),
            Mathf.Min(Z, with.Z),
            Mathf.Min(W, with.W)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and the number <paramref name="with"/>.</summary>
    public readonly Vector4 Min(real_t with)
    {
        return new Vector4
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
        real_t maxValue = X;
        for (int i = 1; i < 4; i++)
        {
            real_t value = this[i];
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
        real_t minValue = X;
        for (int i = 1; i < 4; i++)
        {
            real_t value = this[i];
            if (value <= minValue)
            {
                minIndex = i;
                minValue = value;
            }
        }
        return (Axis)minIndex;
    }

    /// <summary>Returns the vector scaled to unit length, or (0, 0, 0, 0) if it has no length or is not finite.</summary>
    public readonly Vector4 Normalized()
    {
        Vector4 v = this;
        v.Normalize();
        return v;
    }

    /// <summary>Returns a vector composed of the <see cref="Mathf.PosMod(real_t, real_t)"/> of this vector's components and <paramref name="mod"/>.</summary>
    public readonly Vector4 PosMod(real_t mod)
    {
        return new Vector4
        (
            Mathf.PosMod(X, mod),
            Mathf.PosMod(Y, mod),
            Mathf.PosMod(Z, mod),
            Mathf.PosMod(W, mod)
        );
    }

    /// <summary>Returns a vector composed of the <see cref="Mathf.PosMod(real_t, real_t)"/> of this vector's components and <paramref name="modv"/>'s components.</summary>
    public readonly Vector4 PosMod(Vector4 modv)
    {
        return new Vector4
        (
            Mathf.PosMod(X, modv.X),
            Mathf.PosMod(Y, modv.Y),
            Mathf.PosMod(Z, modv.Z),
            Mathf.PosMod(W, modv.W)
        );
    }

    /// <summary>Returns this vector with all components rounded to the nearest integer, halfway cases away from zero.</summary>
    public readonly Vector4 Round()
    {
        return new Vector4(Mathf.Round(X), Mathf.Round(Y), Mathf.Round(Z), Mathf.Round(W));
    }

    /// <summary>Returns a vector with each component set to 1, -1 or 0, depending on the sign of this vector's component.</summary>
    public readonly Vector4 Sign()
    {
        Vector4 v;
        v.X = Mathf.Sign(X);
        v.Y = Mathf.Sign(Y);
        v.Z = Mathf.Sign(Z);
        v.W = Mathf.Sign(W);
        return v;
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of the corresponding component in <paramref name="step"/>.</summary>
    public readonly Vector4 Snapped(Vector4 step)
    {
        return new Vector4
        (
            Mathf.Snapped(X, step.X),
            Mathf.Snapped(Y, step.Y),
            Mathf.Snapped(Z, step.Z),
            Mathf.Snapped(W, step.W)
        );
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of <paramref name="step"/>.</summary>
    public readonly Vector4 Snapped(real_t step)
    {
        return new Vector4
        (
            Mathf.Snapped(X, step),
            Mathf.Snapped(Y, step),
            Mathf.Snapped(Z, step),
            Mathf.Snapped(W, step)
        );
    }

    // Constants
    private static readonly Vector4 _zero = new Vector4(0, 0, 0, 0);
    private static readonly Vector4 _one = new Vector4(1, 1, 1, 1);
    private static readonly Vector4 _inf = new Vector4(Mathf.Inf, Mathf.Inf, Mathf.Inf, Mathf.Inf);

    /// <summary>Zero vector, a vector with all components set to 0.</summary>
    public static Vector4 Zero { get { return _zero; } }

    /// <summary>One vector, a vector with all components set to 1.</summary>
    public static Vector4 One { get { return _one; } }

    /// <summary>Infinity vector, a vector with all components set to <see cref="Mathf.Inf"/>.</summary>
    public static Vector4 Inf { get { return _inf; } }

    /// <summary>Constructs a new <see cref="Vector4"/> with the given components.</summary>
    public Vector4(real_t x, real_t y, real_t z, real_t w)
    {
        X = x;
        Y = y;
        Z = z;
        W = w;
    }

    /// <summary>Adds each component of the left vector to the component of the right vector.</summary>
    public static Vector4 operator +(Vector4 left, Vector4 right)
    {
        left.X += right.X;
        left.Y += right.Y;
        left.Z += right.Z;
        left.W += right.W;
        return left;
    }

    /// <summary>Subtracts each component of the right vector from the component of the left vector.</summary>
    public static Vector4 operator -(Vector4 left, Vector4 right)
    {
        left.X -= right.X;
        left.Y -= right.Y;
        left.Z -= right.Z;
        left.W -= right.W;
        return left;
    }

    /// <summary>Returns the same vector.</summary>
    public static Vector4 operator +(Vector4 vec)
    {
        return vec;
    }

    /// <summary>Returns the negated vector.</summary>
    public static Vector4 operator -(Vector4 vec)
    {
        vec.X = -vec.X;
        vec.Y = -vec.Y;
        vec.Z = -vec.Z;
        vec.W = -vec.W;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by the given number.</summary>
    public static Vector4 operator *(Vector4 vec, real_t scale)
    {
        vec.X *= scale;
        vec.Y *= scale;
        vec.Z *= scale;
        vec.W *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by the given number.</summary>
    public static Vector4 operator *(real_t scale, Vector4 vec)
    {
        vec.X *= scale;
        vec.Y *= scale;
        vec.Z *= scale;
        vec.W *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the left vector by the component of the right vector.</summary>
    public static Vector4 operator *(Vector4 left, Vector4 right)
    {
        left.X *= right.X;
        left.Y *= right.Y;
        left.Z *= right.Z;
        left.W *= right.W;
        return left;
    }

    /// <summary>Divides each component of the vector by the given number.</summary>
    public static Vector4 operator /(Vector4 vec, real_t divisor)
    {
        vec.X /= divisor;
        vec.Y /= divisor;
        vec.Z /= divisor;
        vec.W /= divisor;
        return vec;
    }

    /// <summary>Divides each component of the vector by the component of the divisor vector.</summary>
    public static Vector4 operator /(Vector4 vec, Vector4 divisorv)
    {
        vec.X /= divisorv.X;
        vec.Y /= divisorv.Y;
        vec.Z /= divisorv.Z;
        vec.W /= divisorv.W;
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by the given number; the sign follows the dividend.</summary>
    public static Vector4 operator %(Vector4 vec, real_t divisor)
    {
        vec.X %= divisor;
        vec.Y %= divisor;
        vec.Z %= divisor;
        vec.W %= divisor;
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by the component of the divisor vector; the sign follows the dividend.</summary>
    public static Vector4 operator %(Vector4 vec, Vector4 divisorv)
    {
        vec.X %= divisorv.X;
        vec.Y %= divisorv.Y;
        vec.Z %= divisorv.Z;
        vec.W %= divisorv.W;
        return vec;
    }

    /// <summary>Returns <see langword="true"/> if the vectors are exactly equal.</summary>
    public static bool operator ==(Vector4 left, Vector4 right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are not exactly equal.</summary>
    public static bool operator !=(Vector4 left, Vector4 right)
    {
        return !left.Equals(right);
    }

    /// <summary>Compares two vectors by X first, then Y, Z and W.</summary>
    public static bool operator <(Vector4 left, Vector4 right)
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
    public static bool operator >(Vector4 left, Vector4 right)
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
    public static bool operator <=(Vector4 left, Vector4 right)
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
    public static bool operator >=(Vector4 left, Vector4 right)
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

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Vector4"/> that is exactly equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Vector4 other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are exactly equal.</summary>
    public readonly bool Equals(Vector4 other)
    {
        return X == other.X && Y == other.Y && Z == other.Z && W == other.W;
    }

    /// <summary>Returns <see langword="true"/> if this vector and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Vector4 other)
    {
        return Mathf.IsEqualApprox(X, other.X) && Mathf.IsEqualApprox(Y, other.Y) && Mathf.IsEqualApprox(Z, other.Z) && Mathf.IsEqualApprox(W, other.W);
    }

    /// <summary>Returns <see langword="true"/> if all components of this vector are approximately zero.</summary>
    public readonly bool IsZeroApprox()
    {
        return Mathf.IsZeroApprox(X) && Mathf.IsZeroApprox(Y) && Mathf.IsZeroApprox(Z) && Mathf.IsZeroApprox(W);
    }

    /// <summary>Serves as the hash function for <see cref="Vector4"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y, Z, W);
    }

    /// <summary>Converts this <see cref="Vector4"/> to a string.</summary>
    public override readonly string ToString()
    {
        return "(" + X.ToString() + ", " + Y.ToString() + ", " + Z.ToString() + ", " + W.ToString() + ")";
    }

    /// <summary>Converts this <see cref="Vector4"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "(" + X.ToString(format) + ", " + Y.ToString(format) + ", " + Z.ToString(format) + ", " + W.ToString(format) + ")";
    }
}
