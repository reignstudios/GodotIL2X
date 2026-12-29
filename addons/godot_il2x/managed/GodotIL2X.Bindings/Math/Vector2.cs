// A 2D vector with the public API of Godot's C# Vector2 (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A 2-element structure that can be used to represent positions in 2D space or any other pair of numeric values.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vector2 : IEquatable<Vector2>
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
    public real_t X;

    /// <summary>The vector's Y component.</summary>
    public real_t Y;

    /// <summary>Access vector components using their index: 0 is X, 1 is Y.</summary>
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
    public readonly void Deconstruct(out real_t x, out real_t y)
    {
        x = X;
        y = Y;
    }

    internal void Normalize()
    {
        real_t lengthsq = LengthSquared();

        if (lengthsq == 0)
        {
            X = Y = 0f;
        }
        else
        {
            real_t length = Mathf.Sqrt(lengthsq);
            X /= length;
            Y /= length;
        }
    }

    /// <summary>Returns a new vector with all components in absolute values.</summary>
    public readonly Vector2 Abs()
    {
        return new Vector2(Mathf.Abs(X), Mathf.Abs(Y));
    }

    /// <summary>Returns this vector's angle with respect to the X axis, in radians.</summary>
    public readonly real_t Angle()
    {
        return Mathf.Atan2(Y, X);
    }

    /// <summary>Returns the angle to the given vector, in radians.</summary>
    public readonly real_t AngleTo(Vector2 to)
    {
        return Mathf.Atan2(Cross(to), Dot(to));
    }

    /// <summary>Returns the angle between the line connecting the two points and the X axis, in radians.</summary>
    public readonly real_t AngleToPoint(Vector2 to)
    {
        return Mathf.Atan2(to.Y - Y, to.X - X);
    }

    /// <summary>Returns the aspect ratio of this vector, the ratio of X to Y.</summary>
    public readonly real_t Aspect()
    {
        return X / Y;
    }

    /// <summary>Returns the vector "bounced off" from a plane defined by the given normal.</summary>
    public readonly Vector2 Bounce(Vector2 normal)
    {
        return -Reflect(normal);
    }

    /// <summary>Returns a new vector with all components rounded up (towards positive infinity).</summary>
    public readonly Vector2 Ceil()
    {
        return new Vector2(Mathf.Ceil(X), Mathf.Ceil(Y));
    }

    /// <summary>Returns a new vector with all components clamped between the components of <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector2 Clamp(Vector2 min, Vector2 max)
    {
        return new Vector2
        (
            Mathf.Clamp(X, min.X, max.X),
            Mathf.Clamp(Y, min.Y, max.Y)
        );
    }

    /// <summary>Returns a new vector with all components clamped between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector2 Clamp(real_t min, real_t max)
    {
        return new Vector2
        (
            Mathf.Clamp(X, min, max),
            Mathf.Clamp(Y, min, max)
        );
    }

    /// <summary>Returns the cross product of this vector and <paramref name="with"/>.</summary>
    public readonly real_t Cross(Vector2 with)
    {
        return (X * with.Y) - (Y * with.X);
    }

    /// <summary>Performs a cubic interpolation between this vector and <paramref name="b"/>, with <paramref name="preA"/> and <paramref name="postB"/> as handles.</summary>
    public readonly Vector2 CubicInterpolate(Vector2 b, Vector2 preA, Vector2 postB, real_t weight)
    {
        return new Vector2
        (
            Mathf.CubicInterpolate(X, b.X, preA.X, postB.X, weight),
            Mathf.CubicInterpolate(Y, b.Y, preA.Y, postB.Y, weight)
        );
    }

    /// <summary>Like <see cref="CubicInterpolate"/>, with time values for a smoother result.</summary>
    public readonly Vector2 CubicInterpolateInTime(Vector2 b, Vector2 preA, Vector2 postB, real_t weight, real_t t, real_t preAT, real_t postBT)
    {
        return new Vector2
        (
            Mathf.CubicInterpolateInTime(X, b.X, preA.X, postB.X, weight, t, preAT, postBT),
            Mathf.CubicInterpolateInTime(Y, b.Y, preA.Y, postB.Y, weight, t, preAT, postBT)
        );
    }

    /// <summary>Returns the point at <paramref name="t"/> on the Bezier curve defined by this vector and the given control and end points.</summary>
    public readonly Vector2 BezierInterpolate(Vector2 control1, Vector2 control2, Vector2 end, real_t t)
    {
        return new Vector2
        (
            Mathf.BezierInterpolate(X, control1.X, control2.X, end.X, t),
            Mathf.BezierInterpolate(Y, control1.Y, control2.Y, end.Y, t)
        );
    }

    /// <summary>Returns the derivative at <paramref name="t"/> of the Bezier curve defined by this vector and the given control and end points.</summary>
    public readonly Vector2 BezierDerivative(Vector2 control1, Vector2 control2, Vector2 end, real_t t)
    {
        return new Vector2
        (
            Mathf.BezierDerivative(X, control1.X, control2.X, end.X, t),
            Mathf.BezierDerivative(Y, control1.Y, control2.Y, end.Y, t)
        );
    }

    /// <summary>Returns the normalized vector pointing from this vector to <paramref name="to"/>.</summary>
    public readonly Vector2 DirectionTo(Vector2 to)
    {
        return new Vector2(to.X - X, to.Y - Y).Normalized();
    }

    /// <summary>Returns the squared distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceSquaredTo(Vector2 to)
    {
        return (X - to.X) * (X - to.X) + (Y - to.Y) * (Y - to.Y);
    }

    /// <summary>Returns the distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceTo(Vector2 to)
    {
        return Mathf.Sqrt((X - to.X) * (X - to.X) + (Y - to.Y) * (Y - to.Y));
    }

    /// <summary>Returns the dot product of this vector and <paramref name="with"/>.</summary>
    public readonly real_t Dot(Vector2 with)
    {
        return (X * with.X) + (Y * with.Y);
    }

    /// <summary>Returns a new vector with all components rounded down (towards negative infinity).</summary>
    public readonly Vector2 Floor()
    {
        return new Vector2(Mathf.Floor(X), Mathf.Floor(Y));
    }

    /// <summary>Returns the inverse of this vector: <c>new Vector2(1 / X, 1 / Y)</c>.</summary>
    public readonly Vector2 Inverse()
    {
        return new Vector2(1 / X, 1 / Y);
    }

    /// <summary>Returns <see langword="true"/> if all components are finite.</summary>
    public readonly bool IsFinite()
    {
        return Mathf.IsFinite(X) && Mathf.IsFinite(Y);
    }

    /// <summary>Returns <see langword="true"/> if the vector is normalized (the engine's tolerance of 0.001 on the squared length).</summary>
    public readonly bool IsNormalized()
    {
        return Mathf.IsEqualApprox(LengthSquared(), 1, UnitEpsilon);
    }

    /// <summary>Returns the length (magnitude) of this vector.</summary>
    public readonly real_t Length()
    {
        return Mathf.Sqrt((X * X) + (Y * Y));
    }

    /// <summary>Returns the squared length (squared magnitude) of this vector.</summary>
    public readonly real_t LengthSquared()
    {
        return (X * X) + (Y * Y);
    }

    /// <summary>Returns the result of the linear interpolation between this vector and <paramref name="to"/> by <paramref name="weight"/>.</summary>
    public readonly Vector2 Lerp(Vector2 to, real_t weight)
    {
        return new Vector2
        (
            Mathf.Lerp(X, to.X, weight),
            Mathf.Lerp(Y, to.Y, weight)
        );
    }

    /// <summary>Returns the vector with a maximum length by limiting its length to <paramref name="length"/>.</summary>
    public readonly Vector2 LimitLength(real_t length = 1.0f)
    {
        Vector2 v = this;
        real_t l = Length();

        if (l > 0 && length < l)
        {
            v /= l;
            v *= length;
        }

        return v;
    }

    /// <summary>Returns the component-wise maximum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector2 Max(Vector2 with)
    {
        return new Vector2
        (
            Mathf.Max(X, with.X),
            Mathf.Max(Y, with.Y)
        );
    }

    /// <summary>Returns the component-wise maximum of this vector and the value <paramref name="with"/>.</summary>
    public readonly Vector2 Max(real_t with)
    {
        return new Vector2
        (
            Mathf.Max(X, with),
            Mathf.Max(Y, with)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector2 Min(Vector2 with)
    {
        return new Vector2
        (
            Mathf.Min(X, with.X),
            Mathf.Min(Y, with.Y)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and the value <paramref name="with"/>.</summary>
    public readonly Vector2 Min(real_t with)
    {
        return new Vector2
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

    /// <summary>Moves this vector toward <paramref name="to"/> by the fixed <paramref name="delta"/> amount, without going past it.</summary>
    public readonly Vector2 MoveToward(Vector2 to, real_t delta)
    {
        Vector2 v = this;
        Vector2 vd = to - v;
        real_t len = vd.Length();
        if (len <= delta || len < Mathf.Epsilon)
        {
            return to;
        }

        return v + (vd / len * delta);
    }

    /// <summary>Returns the vector scaled to unit length, or the zero vector when its length is zero.</summary>
    public readonly Vector2 Normalized()
    {
        Vector2 v = this;
        v.Normalize();
        return v;
    }

    /// <summary>Returns a vector composed of the <see cref="Mathf.PosMod(real_t, real_t)"/> of this vector's components and <paramref name="mod"/>.</summary>
    public readonly Vector2 PosMod(real_t mod)
    {
        Vector2 v;
        v.X = Mathf.PosMod(X, mod);
        v.Y = Mathf.PosMod(Y, mod);
        return v;
    }

    /// <summary>Returns a vector composed of the <see cref="Mathf.PosMod(real_t, real_t)"/> of this vector's components and <paramref name="modv"/>'s components.</summary>
    public readonly Vector2 PosMod(Vector2 modv)
    {
        Vector2 v;
        v.X = Mathf.PosMod(X, modv.X);
        v.Y = Mathf.PosMod(Y, modv.Y);
        return v;
    }

    /// <summary>Returns this vector projected onto another vector <paramref name="onNormal"/>.</summary>
    public readonly Vector2 Project(Vector2 onNormal)
    {
        return onNormal * (Dot(onNormal) / onNormal.LengthSquared());
    }

    /// <summary>Returns this vector reflected from a line defined by the given <paramref name="normal"/> (which should be normalized).</summary>
    public readonly Vector2 Reflect(Vector2 normal)
    {
        return (2 * Dot(normal) * normal) - this;
    }

    /// <summary>Rotates this vector by <paramref name="angle"/> radians.</summary>
    public readonly Vector2 Rotated(real_t angle)
    {
        real_t sin = Mathf.Sin(angle);
        real_t cos = Mathf.Cos(angle);
        return new Vector2
        (
            X * cos - Y * sin,
            X * sin + Y * cos
        );
    }

    /// <summary>Returns this vector with all components rounded to the nearest integer, halfway cases away from zero.</summary>
    public readonly Vector2 Round()
    {
        return new Vector2(Mathf.Round(X), Mathf.Round(Y));
    }

    /// <summary>Returns a vector with each component set to 1, -1 or 0 depending on the sign of this vector's components.</summary>
    public readonly Vector2 Sign()
    {
        Vector2 v;
        v.X = Mathf.Sign(X);
        v.Y = Mathf.Sign(Y);
        return v;
    }

    /// <summary>Returns the result of the spherical linear interpolation between this vector and <paramref name="to"/> by <paramref name="weight"/>.</summary>
    public readonly Vector2 Slerp(Vector2 to, real_t weight)
    {
        real_t startLengthSquared = LengthSquared();
        real_t endLengthSquared = to.LengthSquared();
        if (startLengthSquared == 0.0 || endLengthSquared == 0.0)
        {
            // Zero length vectors have no angle, so the best we can do is lerp.
            return Lerp(to, weight);
        }
        real_t startLength = Mathf.Sqrt(startLengthSquared);
        real_t resultLength = Mathf.Lerp(startLength, Mathf.Sqrt(endLengthSquared), weight);
        real_t angle = AngleTo(to);
        return Rotated(angle * weight) * (resultLength / startLength);
    }

    /// <summary>Returns this vector slid along a line defined by the given <paramref name="normal"/>.</summary>
    public readonly Vector2 Slide(Vector2 normal)
    {
        return this - (normal * Dot(normal));
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of the corresponding component in <paramref name="step"/>.</summary>
    public readonly Vector2 Snapped(Vector2 step)
    {
        return new Vector2(Mathf.Snapped(X, step.X), Mathf.Snapped(Y, step.Y));
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of <paramref name="step"/>.</summary>
    public readonly Vector2 Snapped(real_t step)
    {
        return new Vector2(Mathf.Snapped(X, step), Mathf.Snapped(Y, step));
    }

    /// <summary>Returns a perpendicular vector rotated 90 degrees counter-clockwise compared to the original, with the same length.</summary>
    public readonly Vector2 Orthogonal()
    {
        return new Vector2(Y, -X);
    }

    // The engine's UNIT_EPSILON.
    private const real_t UnitEpsilon = (real_t)0.001;

    // Constants
    private static readonly Vector2 _zero = new Vector2(0, 0);
    private static readonly Vector2 _one = new Vector2(1, 1);
    private static readonly Vector2 _inf = new Vector2(Mathf.Inf, Mathf.Inf);

    private static readonly Vector2 _up = new Vector2(0, -1);
    private static readonly Vector2 _down = new Vector2(0, 1);
    private static readonly Vector2 _right = new Vector2(1, 0);
    private static readonly Vector2 _left = new Vector2(-1, 0);

    /// <summary>Zero vector, a vector with all components set to 0.</summary>
    public static Vector2 Zero { get { return _zero; } }

    /// <summary>One vector, a vector with all components set to 1.</summary>
    public static Vector2 One { get { return _one; } }

    /// <summary>Infinity vector, a vector with all components set to <see cref="Mathf.Inf"/>.</summary>
    public static Vector2 Inf { get { return _inf; } }

    /// <summary>Up unit vector. Y is down in 2D, so this vector points -Y.</summary>
    public static Vector2 Up { get { return _up; } }

    /// <summary>Down unit vector. Y is down in 2D, so this vector points +Y.</summary>
    public static Vector2 Down { get { return _down; } }

    /// <summary>Right unit vector. Represents the direction of right.</summary>
    public static Vector2 Right { get { return _right; } }

    /// <summary>Left unit vector. Represents the direction of left.</summary>
    public static Vector2 Left { get { return _left; } }

    /// <summary>Constructs a new <see cref="Vector2"/> with the given components.</summary>
    public Vector2(real_t x, real_t y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Creates a unit vector rotated to the given angle in radians.</summary>
    public static Vector2 FromAngle(real_t angle)
    {
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    /// <summary>Adds each component of the two vectors.</summary>
    public static Vector2 operator +(Vector2 left, Vector2 right)
    {
        left.X += right.X;
        left.Y += right.Y;
        return left;
    }

    /// <summary>Subtracts each component of <paramref name="right"/> from <paramref name="left"/>.</summary>
    public static Vector2 operator -(Vector2 left, Vector2 right)
    {
        left.X -= right.X;
        left.Y -= right.Y;
        return left;
    }

    /// <summary>Returns the vector unchanged.</summary>
    public static Vector2 operator +(Vector2 vec) => vec;

    /// <summary>Returns the negated vector.</summary>
    public static Vector2 operator -(Vector2 vec)
    {
        vec.X = -vec.X;
        vec.Y = -vec.Y;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by <paramref name="scale"/>.</summary>
    public static Vector2 operator *(Vector2 vec, real_t scale)
    {
        vec.X *= scale;
        vec.Y *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by <paramref name="scale"/>.</summary>
    public static Vector2 operator *(real_t scale, Vector2 vec)
    {
        vec.X *= scale;
        vec.Y *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the two vectors.</summary>
    public static Vector2 operator *(Vector2 left, Vector2 right)
    {
        left.X *= right.X;
        left.Y *= right.Y;
        return left;
    }

    /// <summary>Divides each component of the vector by <paramref name="divisor"/>.</summary>
    public static Vector2 operator /(Vector2 vec, real_t divisor)
    {
        vec.X /= divisor;
        vec.Y /= divisor;
        return vec;
    }

    /// <summary>Divides each component of the vector by the components of <paramref name="divisorv"/>.</summary>
    public static Vector2 operator /(Vector2 vec, Vector2 divisorv)
    {
        vec.X /= divisorv.X;
        vec.Y /= divisorv.Y;
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by <paramref name="divisor"/> (the sign follows the dividend).</summary>
    public static Vector2 operator %(Vector2 vec, real_t divisor)
    {
        vec.X %= divisor;
        vec.Y %= divisor;
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by the components of <paramref name="divisorv"/> (the sign follows the dividend).</summary>
    public static Vector2 operator %(Vector2 vec, Vector2 divisorv)
    {
        vec.X %= divisorv.X;
        vec.Y %= divisorv.Y;
        return vec;
    }

    /// <summary>Returns <see langword="true"/> if the vectors are exactly equal.</summary>
    public static bool operator ==(Vector2 left, Vector2 right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are not equal.</summary>
    public static bool operator !=(Vector2 left, Vector2 right)
    {
        return !left.Equals(right);
    }

    /// <summary>Compares two vectors by X first, then by Y.</summary>
    public static bool operator <(Vector2 left, Vector2 right)
    {
        if (left.X == right.X)
        {
            return left.Y < right.Y;
        }
        return left.X < right.X;
    }

    /// <summary>Compares two vectors by X first, then by Y.</summary>
    public static bool operator >(Vector2 left, Vector2 right)
    {
        if (left.X == right.X)
        {
            return left.Y > right.Y;
        }
        return left.X > right.X;
    }

    /// <summary>Compares two vectors by X first, then by Y.</summary>
    public static bool operator <=(Vector2 left, Vector2 right)
    {
        if (left.X == right.X)
        {
            return left.Y <= right.Y;
        }
        return left.X < right.X;
    }

    /// <summary>Compares two vectors by X first, then by Y.</summary>
    public static bool operator >=(Vector2 left, Vector2 right)
    {
        if (left.X == right.X)
        {
            return left.Y >= right.Y;
        }
        return left.X > right.X;
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Vector2"/> that is exactly equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Vector2 other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are exactly equal.</summary>
    public readonly bool Equals(Vector2 other)
    {
        return X == other.X && Y == other.Y;
    }

    /// <summary>Returns <see langword="true"/> if this vector and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Vector2 other)
    {
        return Mathf.IsEqualApprox(X, other.X) && Mathf.IsEqualApprox(Y, other.Y);
    }

    /// <summary>Returns <see langword="true"/> if this vector's values are approximately zero.</summary>
    public readonly bool IsZeroApprox()
    {
        return Mathf.IsZeroApprox(X) && Mathf.IsZeroApprox(Y);
    }

    /// <summary>Serves as the hash function for <see cref="Vector2"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y);
    }

    /// <summary>Converts this <see cref="Vector2"/> to a string.</summary>
    public override readonly string ToString()
    {
        return "(" + X.ToString() + ", " + Y.ToString() + ")";
    }

    /// <summary>Converts this <see cref="Vector2"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "(" + X.ToString(format) + ", " + Y.ToString(format) + ")";
    }
}
