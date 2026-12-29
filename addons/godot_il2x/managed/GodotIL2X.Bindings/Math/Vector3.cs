// A 3D vector with the public API of Godot's C# Vector3 (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A 3-element structure that can be used to represent positions in 3D space or any other triple of numeric values.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vector3 : IEquatable<Vector3>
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
    public real_t X;

    /// <summary>The vector's Y component.</summary>
    public real_t Y;

    /// <summary>The vector's Z component.</summary>
    public real_t Z;

    // The engine's UNIT_EPSILON, the tolerance of IsNormalized.
    private const real_t UnitEpsilon = (real_t)0.001;

    /// <summary>Access vector components using their index (0 is X, 1 is Y, 2 is Z).</summary>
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
    public readonly void Deconstruct(out real_t x, out real_t y, out real_t z)
    {
        x = X;
        y = Y;
        z = Z;
    }

    internal void Normalize()
    {
        real_t lengthsq = LengthSquared();

        if (lengthsq == 0)
        {
            X = Y = Z = 0f;
        }
        else
        {
            real_t length = Mathf.Sqrt(lengthsq);
            X /= length;
            Y /= length;
            Z /= length;
        }
    }

    /// <summary>Returns a new vector with all components in absolute values.</summary>
    public readonly Vector3 Abs()
    {
        return new Vector3(Mathf.Abs(X), Mathf.Abs(Y), Mathf.Abs(Z));
    }

    /// <summary>Returns the unsigned minimum angle to the given vector, in radians.</summary>
    public readonly real_t AngleTo(Vector3 to)
    {
        return Mathf.Atan2(Cross(to).Length(), Dot(to));
    }

    /// <summary>Returns this vector "bounced off" from a plane defined by the given normal.</summary>
    public readonly Vector3 Bounce(Vector3 normal)
    {
        return -Reflect(normal);
    }

    /// <summary>Returns a new vector with all components rounded up (towards positive infinity).</summary>
    public readonly Vector3 Ceil()
    {
        return new Vector3(Mathf.Ceil(X), Mathf.Ceil(Y), Mathf.Ceil(Z));
    }

    /// <summary>Returns a new vector with all components clamped between the components of <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector3 Clamp(Vector3 min, Vector3 max)
    {
        return new Vector3
        (
            Mathf.Clamp(X, min.X, max.X),
            Mathf.Clamp(Y, min.Y, max.Y),
            Mathf.Clamp(Z, min.Z, max.Z)
        );
    }

    /// <summary>Returns a new vector with all components clamped between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public readonly Vector3 Clamp(real_t min, real_t max)
    {
        return new Vector3
        (
            Mathf.Clamp(X, min, max),
            Mathf.Clamp(Y, min, max),
            Mathf.Clamp(Z, min, max)
        );
    }

    /// <summary>Returns the cross product of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3 Cross(Vector3 with)
    {
        return new Vector3
        (
            (Y * with.Z) - (Z * with.Y),
            (Z * with.X) - (X * with.Z),
            (X * with.Y) - (Y * with.X)
        );
    }

    /// <summary>Performs a cubic interpolation between this vector and <paramref name="b"/>, with <paramref name="preA"/> and <paramref name="postB"/> as handles.</summary>
    public readonly Vector3 CubicInterpolate(Vector3 b, Vector3 preA, Vector3 postB, real_t weight)
    {
        return new Vector3
        (
            Mathf.CubicInterpolate(X, b.X, preA.X, postB.X, weight),
            Mathf.CubicInterpolate(Y, b.Y, preA.Y, postB.Y, weight),
            Mathf.CubicInterpolate(Z, b.Z, preA.Z, postB.Z, weight)
        );
    }

    /// <summary>Like <see cref="CubicInterpolate"/>, with time values for a smoother result.</summary>
    public readonly Vector3 CubicInterpolateInTime(Vector3 b, Vector3 preA, Vector3 postB, real_t weight, real_t t, real_t preAT, real_t postBT)
    {
        return new Vector3
        (
            Mathf.CubicInterpolateInTime(X, b.X, preA.X, postB.X, weight, t, preAT, postBT),
            Mathf.CubicInterpolateInTime(Y, b.Y, preA.Y, postB.Y, weight, t, preAT, postBT),
            Mathf.CubicInterpolateInTime(Z, b.Z, preA.Z, postB.Z, weight, t, preAT, postBT)
        );
    }

    /// <summary>Returns the point at <paramref name="t"/> on the Bezier curve from this vector to <paramref name="end"/> with the two control points.</summary>
    public readonly Vector3 BezierInterpolate(Vector3 control1, Vector3 control2, Vector3 end, real_t t)
    {
        return new Vector3
        (
            Mathf.BezierInterpolate(X, control1.X, control2.X, end.X, t),
            Mathf.BezierInterpolate(Y, control1.Y, control2.Y, end.Y, t),
            Mathf.BezierInterpolate(Z, control1.Z, control2.Z, end.Z, t)
        );
    }

    /// <summary>Returns the derivative at <paramref name="t"/> of the Bezier curve from this vector to <paramref name="end"/> with the two control points.</summary>
    public readonly Vector3 BezierDerivative(Vector3 control1, Vector3 control2, Vector3 end, real_t t)
    {
        return new Vector3
        (
            Mathf.BezierDerivative(X, control1.X, control2.X, end.X, t),
            Mathf.BezierDerivative(Y, control1.Y, control2.Y, end.Y, t),
            Mathf.BezierDerivative(Z, control1.Z, control2.Z, end.Z, t)
        );
    }

    /// <summary>Returns the normalized vector pointing from this vector to <paramref name="to"/>.</summary>
    public readonly Vector3 DirectionTo(Vector3 to)
    {
        return new Vector3(to.X - X, to.Y - Y, to.Z - Z).Normalized();
    }

    /// <summary>Returns the squared distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceSquaredTo(Vector3 to)
    {
        return (to - this).LengthSquared();
    }

    /// <summary>Returns the distance between this vector and <paramref name="to"/>.</summary>
    public readonly real_t DistanceTo(Vector3 to)
    {
        return (to - this).Length();
    }

    /// <summary>Returns the dot product of this vector and <paramref name="with"/>.</summary>
    public readonly real_t Dot(Vector3 with)
    {
        return (X * with.X) + (Y * with.Y) + (Z * with.Z);
    }

    /// <summary>Returns a new vector with all components rounded down (towards negative infinity).</summary>
    public readonly Vector3 Floor()
    {
        return new Vector3(Mathf.Floor(X), Mathf.Floor(Y), Mathf.Floor(Z));
    }

    /// <summary>Returns the inverse of this vector: <c>new Vector3(1 / X, 1 / Y, 1 / Z)</c>.</summary>
    public readonly Vector3 Inverse()
    {
        return new Vector3(1 / X, 1 / Y, 1 / Z);
    }

    /// <summary>Returns <see langword="true"/> if every component is finite.</summary>
    public readonly bool IsFinite()
    {
        return Mathf.IsFinite(X) && Mathf.IsFinite(Y) && Mathf.IsFinite(Z);
    }

    /// <summary>Returns <see langword="true"/> if the vector is normalized (its length is approximately 1).</summary>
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

        return Mathf.Sqrt(x2 + y2 + z2);
    }

    /// <summary>Returns the squared length (squared magnitude) of this vector.</summary>
    public readonly real_t LengthSquared()
    {
        real_t x2 = X * X;
        real_t y2 = Y * Y;
        real_t z2 = Z * Z;

        return x2 + y2 + z2;
    }

    /// <summary>Returns the linear interpolation between this vector and <paramref name="to"/> by <paramref name="weight"/>.</summary>
    public readonly Vector3 Lerp(Vector3 to, real_t weight)
    {
        return new Vector3
        (
            Mathf.Lerp(X, to.X, weight),
            Mathf.Lerp(Y, to.Y, weight),
            Mathf.Lerp(Z, to.Z, weight)
        );
    }

    /// <summary>Returns the vector with a maximum length by limiting its length to <paramref name="length"/>.</summary>
    public readonly Vector3 LimitLength(real_t length = 1.0f)
    {
        Vector3 v = this;
        real_t l = Length();

        if (l > 0 && length < l)
        {
            v /= l;
            v *= length;
        }

        return v;
    }

    /// <summary>Returns the component-wise maximum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3 Max(Vector3 with)
    {
        return new Vector3
        (
            Mathf.Max(X, with.X),
            Mathf.Max(Y, with.Y),
            Mathf.Max(Z, with.Z)
        );
    }

    /// <summary>Returns the component-wise maximum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3 Max(real_t with)
    {
        return new Vector3
        (
            Mathf.Max(X, with),
            Mathf.Max(Y, with),
            Mathf.Max(Z, with)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3 Min(Vector3 with)
    {
        return new Vector3
        (
            Mathf.Min(X, with.X),
            Mathf.Min(Y, with.Y),
            Mathf.Min(Z, with.Z)
        );
    }

    /// <summary>Returns the component-wise minimum of this vector and <paramref name="with"/>.</summary>
    public readonly Vector3 Min(real_t with)
    {
        return new Vector3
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

    /// <summary>Moves this vector toward <paramref name="to"/> by the fixed <paramref name="delta"/> amount.</summary>
    public readonly Vector3 MoveToward(Vector3 to, real_t delta)
    {
        Vector3 v = this;
        Vector3 vd = to - v;
        real_t len = vd.Length();
        if (len <= delta || len < Mathf.Epsilon)
        {
            return to;
        }

        return v + (vd / len * delta);
    }

    /// <summary>Returns the vector scaled to unit length, or zero for a zero vector.</summary>
    public readonly Vector3 Normalized()
    {
        Vector3 v = this;
        v.Normalize();
        return v;
    }

    /// <summary>Returns the outer product with <paramref name="with"/>.</summary>
    public readonly Basis Outer(Vector3 with)
    {
        Basis basis = default;
        basis.Row0 = new Vector3(X * with.X, X * with.Y, X * with.Z);
        basis.Row1 = new Vector3(Y * with.X, Y * with.Y, Y * with.Z);
        basis.Row2 = new Vector3(Z * with.X, Z * with.Y, Z * with.Z);
        return basis;
    }

    /// <summary>Returns a vector composed of the <see cref="Mathf.PosMod(real_t, real_t)"/> of this vector's components and <paramref name="mod"/>.</summary>
    public readonly Vector3 PosMod(real_t mod)
    {
        Vector3 v;
        v.X = Mathf.PosMod(X, mod);
        v.Y = Mathf.PosMod(Y, mod);
        v.Z = Mathf.PosMod(Z, mod);
        return v;
    }

    /// <summary>Returns a vector composed of the <see cref="Mathf.PosMod(real_t, real_t)"/> of this vector's components and <paramref name="modv"/>'s components.</summary>
    public readonly Vector3 PosMod(Vector3 modv)
    {
        Vector3 v;
        v.X = Mathf.PosMod(X, modv.X);
        v.Y = Mathf.PosMod(Y, modv.Y);
        v.Z = Mathf.PosMod(Z, modv.Z);
        return v;
    }

    /// <summary>Returns this vector projected onto another vector <paramref name="onNormal"/>.</summary>
    public readonly Vector3 Project(Vector3 onNormal)
    {
        return onNormal * (Dot(onNormal) / onNormal.LengthSquared());
    }

    /// <summary>Returns this vector reflected from a plane defined by the given <paramref name="normal"/>.</summary>
    public readonly Vector3 Reflect(Vector3 normal)
    {
        return (2.0f * Dot(normal) * normal) - this;
    }

    /// <summary>Rotates this vector around a given <paramref name="axis"/> vector by <paramref name="angle"/> (in radians). The axis must be normalized.</summary>
    public readonly Vector3 Rotated(Vector3 axis, real_t angle)
    {
        return new Basis(axis, angle) * this;
    }

    /// <summary>Returns this vector with all components rounded to the nearest integer, halfway cases away from zero.</summary>
    public readonly Vector3 Round()
    {
        return new Vector3(Mathf.Round(X), Mathf.Round(Y), Mathf.Round(Z));
    }

    /// <summary>Returns a vector with each component set to 1, -1 or 0 depending on the sign of this vector's components.</summary>
    public readonly Vector3 Sign()
    {
        Vector3 v;
        v.X = Mathf.Sign(X);
        v.Y = Mathf.Sign(Y);
        v.Z = Mathf.Sign(Z);
        return v;
    }

    /// <summary>Returns the signed angle to the given vector, in radians; the sign is that of the angle seen from <paramref name="axis"/>.</summary>
    public readonly real_t SignedAngleTo(Vector3 to, Vector3 axis)
    {
        Vector3 crossTo = Cross(to);
        real_t unsignedAngle = Mathf.Atan2(crossTo.Length(), Dot(to));
        real_t sign = crossTo.Dot(axis);
        return (sign < 0) ? -unsignedAngle : unsignedAngle;
    }

    /// <summary>Returns the spherical linear interpolation between this vector and <paramref name="to"/> by <paramref name="weight"/>.</summary>
    public readonly Vector3 Slerp(Vector3 to, real_t weight)
    {
        real_t startLengthSquared = LengthSquared();
        real_t endLengthSquared = to.LengthSquared();
        if (startLengthSquared == 0.0 || endLengthSquared == 0.0)
        {
            // Zero length vectors have no angle, so the best we can do is either lerp or throw an error.
            return Lerp(to, weight);
        }
        Vector3 axis = Cross(to);
        real_t axisLengthSquared = axis.LengthSquared();
        if (axisLengthSquared == 0.0)
        {
            // Colinear vectors have no rotation axis or angle between them, so the best we can do is lerp.
            return Lerp(to, weight);
        }
        axis /= Mathf.Sqrt(axisLengthSquared);
        real_t startLength = Mathf.Sqrt(startLengthSquared);
        real_t resultLength = Mathf.Lerp(startLength, Mathf.Sqrt(endLengthSquared), weight);
        real_t angle = AngleTo(to);
        return Rotated(axis, angle * weight) * (resultLength / startLength);
    }

    /// <summary>Returns this vector slid along a plane defined by the given <paramref name="normal"/>.</summary>
    public readonly Vector3 Slide(Vector3 normal)
    {
        return this - (normal * Dot(normal));
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of the corresponding component in <paramref name="step"/>.</summary>
    public readonly Vector3 Snapped(Vector3 step)
    {
        return new Vector3
        (
            Mathf.Snapped(X, step.X),
            Mathf.Snapped(Y, step.Y),
            Mathf.Snapped(Z, step.Z)
        );
    }

    /// <summary>Returns a new vector with each component snapped to the nearest multiple of <paramref name="step"/>.</summary>
    public readonly Vector3 Snapped(real_t step)
    {
        return new Vector3
        (
            Mathf.Snapped(X, step),
            Mathf.Snapped(Y, step),
            Mathf.Snapped(Z, step)
        );
    }

    /// <summary>Returns the octahedral-encoded (oct32) form of this vector as a <see cref="Vector2"/>. The vector must be normalized.</summary>
    public readonly Vector2 OctahedronEncode()
    {
        Vector3 n = this;
        n /= Mathf.Abs(n.X) + Mathf.Abs(n.Y) + Mathf.Abs(n.Z);
        Vector2 o;
        if (n.Z >= 0.0f)
        {
            o.X = n.X;
            o.Y = n.Y;
        }
        else
        {
            o.X = (1.0f - Mathf.Abs(n.Y)) * (n.X >= 0.0f ? 1.0f : -1.0f);
            o.Y = (1.0f - Mathf.Abs(n.X)) * (n.Y >= 0.0f ? 1.0f : -1.0f);
        }
        o.X = o.X * 0.5f + 0.5f;
        o.Y = o.Y * 0.5f + 0.5f;
        return o;
    }

    /// <summary>Returns the <see cref="Vector3"/> from an octahedral-compressed form created using <see cref="OctahedronEncode"/>.</summary>
    public static Vector3 OctahedronDecode(Vector2 oct)
    {
        var f = new Vector2(oct.X * 2.0f - 1.0f, oct.Y * 2.0f - 1.0f);
        var n = new Vector3(f.X, f.Y, 1.0f - Mathf.Abs(f.X) - Mathf.Abs(f.Y));
        real_t t = Mathf.Clamp(-n.Z, 0.0f, 1.0f);
        n.X += n.X >= 0 ? -t : t;
        n.Y += n.Y >= 0 ? -t : t;
        return n.Normalized();
    }

    // Constants
    private static readonly Vector3 _zero = new Vector3(0, 0, 0);
    private static readonly Vector3 _one = new Vector3(1, 1, 1);
    private static readonly Vector3 _inf = new Vector3(Mathf.Inf, Mathf.Inf, Mathf.Inf);

    private static readonly Vector3 _up = new Vector3(0, 1, 0);
    private static readonly Vector3 _down = new Vector3(0, -1, 0);
    private static readonly Vector3 _right = new Vector3(1, 0, 0);
    private static readonly Vector3 _left = new Vector3(-1, 0, 0);
    private static readonly Vector3 _forward = new Vector3(0, 0, -1);
    private static readonly Vector3 _back = new Vector3(0, 0, 1);

    private static readonly Vector3 _modelLeft = new Vector3(1, 0, 0);
    private static readonly Vector3 _modelRight = new Vector3(-1, 0, 0);
    private static readonly Vector3 _modelTop = new Vector3(0, 1, 0);
    private static readonly Vector3 _modelBottom = new Vector3(0, -1, 0);
    private static readonly Vector3 _modelFront = new Vector3(0, 0, 1);
    private static readonly Vector3 _modelRear = new Vector3(0, 0, -1);

    /// <summary>Zero vector, a vector with all components set to 0.</summary>
    public static Vector3 Zero { get { return _zero; } }

    /// <summary>One vector, a vector with all components set to 1.</summary>
    public static Vector3 One { get { return _one; } }

    /// <summary>Infinity vector, a vector with all components set to <see cref="Mathf.Inf"/>.</summary>
    public static Vector3 Inf { get { return _inf; } }

    /// <summary>Up unit vector: (0, 1, 0).</summary>
    public static Vector3 Up { get { return _up; } }

    /// <summary>Down unit vector: (0, -1, 0).</summary>
    public static Vector3 Down { get { return _down; } }

    /// <summary>Right unit vector: (1, 0, 0).</summary>
    public static Vector3 Right { get { return _right; } }

    /// <summary>Left unit vector: (-1, 0, 0).</summary>
    public static Vector3 Left { get { return _left; } }

    /// <summary>Forward unit vector: (0, 0, -1).</summary>
    public static Vector3 Forward { get { return _forward; } }

    /// <summary>Back unit vector: (0, 0, 1).</summary>
    public static Vector3 Back { get { return _back; } }

    /// <summary>Unit vector pointing towards the left side of imported 3D assets: (1, 0, 0).</summary>
    public static Vector3 ModelLeft { get { return _modelLeft; } }

    /// <summary>Unit vector pointing towards the right side of imported 3D assets: (-1, 0, 0).</summary>
    public static Vector3 ModelRight { get { return _modelRight; } }

    /// <summary>Unit vector pointing towards the top side (up) of imported 3D assets: (0, 1, 0).</summary>
    public static Vector3 ModelTop { get { return _modelTop; } }

    /// <summary>Unit vector pointing towards the bottom side (down) of imported 3D assets: (0, -1, 0).</summary>
    public static Vector3 ModelBottom { get { return _modelBottom; } }

    /// <summary>Unit vector pointing towards the front side (facing forward) of imported 3D assets: (0, 0, 1).</summary>
    public static Vector3 ModelFront { get { return _modelFront; } }

    /// <summary>Unit vector pointing towards the rear side (back) of imported 3D assets: (0, 0, -1).</summary>
    public static Vector3 ModelRear { get { return _modelRear; } }

    /// <summary>Constructs a new <see cref="Vector3"/> with the given components.</summary>
    public Vector3(real_t x, real_t y, real_t z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    /// <summary>Adds each component of the two vectors.</summary>
    public static Vector3 operator +(Vector3 left, Vector3 right)
    {
        left.X += right.X;
        left.Y += right.Y;
        left.Z += right.Z;
        return left;
    }

    /// <summary>Subtracts each component of <paramref name="right"/> from <paramref name="left"/>.</summary>
    public static Vector3 operator -(Vector3 left, Vector3 right)
    {
        left.X -= right.X;
        left.Y -= right.Y;
        left.Z -= right.Z;
        return left;
    }

    /// <summary>Returns the vector unchanged.</summary>
    public static Vector3 operator +(Vector3 vec)
    {
        return vec;
    }

    /// <summary>Returns the negated vector.</summary>
    public static Vector3 operator -(Vector3 vec)
    {
        vec.X = -vec.X;
        vec.Y = -vec.Y;
        vec.Z = -vec.Z;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by <paramref name="scale"/>.</summary>
    public static Vector3 operator *(Vector3 vec, real_t scale)
    {
        vec.X *= scale;
        vec.Y *= scale;
        vec.Z *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the vector by <paramref name="scale"/>.</summary>
    public static Vector3 operator *(real_t scale, Vector3 vec)
    {
        vec.X *= scale;
        vec.Y *= scale;
        vec.Z *= scale;
        return vec;
    }

    /// <summary>Multiplies each component of the two vectors.</summary>
    public static Vector3 operator *(Vector3 left, Vector3 right)
    {
        left.X *= right.X;
        left.Y *= right.Y;
        left.Z *= right.Z;
        return left;
    }

    /// <summary>Divides each component of the vector by <paramref name="divisor"/>.</summary>
    public static Vector3 operator /(Vector3 vec, real_t divisor)
    {
        vec.X /= divisor;
        vec.Y /= divisor;
        vec.Z /= divisor;
        return vec;
    }

    /// <summary>Divides each component of the vector by the components of <paramref name="divisorv"/>.</summary>
    public static Vector3 operator /(Vector3 vec, Vector3 divisorv)
    {
        vec.X /= divisorv.X;
        vec.Y /= divisorv.Y;
        vec.Z /= divisorv.Z;
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by <paramref name="divisor"/> (the sign follows the dividend).</summary>
    public static Vector3 operator %(Vector3 vec, real_t divisor)
    {
        vec.X %= divisor;
        vec.Y %= divisor;
        vec.Z %= divisor;
        return vec;
    }

    /// <summary>Gets the remainder of each component divided by the components of <paramref name="divisorv"/> (the sign follows the dividend).</summary>
    public static Vector3 operator %(Vector3 vec, Vector3 divisorv)
    {
        vec.X %= divisorv.X;
        vec.Y %= divisorv.Y;
        vec.Z %= divisorv.Z;
        return vec;
    }

    /// <summary>Returns <see langword="true"/> if the vectors are exactly equal.</summary>
    public static bool operator ==(Vector3 left, Vector3 right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are not exactly equal.</summary>
    public static bool operator !=(Vector3 left, Vector3 right)
    {
        return !left.Equals(right);
    }

    /// <summary>Compares two vectors by X, then Y, then Z.</summary>
    public static bool operator <(Vector3 left, Vector3 right)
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
    public static bool operator >(Vector3 left, Vector3 right)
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
    public static bool operator <=(Vector3 left, Vector3 right)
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
    public static bool operator >=(Vector3 left, Vector3 right)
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

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Vector3"/> exactly equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Vector3 other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the vectors are exactly equal.</summary>
    public readonly bool Equals(Vector3 other)
    {
        return X == other.X && Y == other.Y && Z == other.Z;
    }

    /// <summary>Returns <see langword="true"/> if this vector and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Vector3 other)
    {
        return Mathf.IsEqualApprox(X, other.X) && Mathf.IsEqualApprox(Y, other.Y) && Mathf.IsEqualApprox(Z, other.Z);
    }

    /// <summary>Returns <see langword="true"/> if this vector's values are approximately zero.</summary>
    public readonly bool IsZeroApprox()
    {
        return Mathf.IsZeroApprox(X) && Mathf.IsZeroApprox(Y) && Mathf.IsZeroApprox(Z);
    }

    /// <summary>Serves as the hash function for <see cref="Vector3"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y, Z);
    }

    /// <summary>Converts this <see cref="Vector3"/> to a string.</summary>
    public override readonly string ToString()
    {
        return "(" + X.ToString() + ", " + Y.ToString() + ", " + Z.ToString() + ")";
    }

    /// <summary>Converts this <see cref="Vector3"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "(" + X.ToString(format) + ", " + Y.ToString(format) + ", " + Z.ToString(format) + ")";
    }

    // Returns any vector perpendicular to this one (used by Quaternion and Basis).
    internal readonly Vector3 GetAnyPerpendicular()
    {
        // Return the any perpendicular vector by cross product with the Vector3.RIGHT or Vector3.UP,
        // whichever has the greater angle to the current vector with the sign of each element positive.
        if (IsZeroApprox())
        {
            throw new ArgumentException("The Vector3 must not be zero.");
        }
        return Cross((Mathf.Abs(X) <= Mathf.Abs(Y) && Mathf.Abs(X) <= Mathf.Abs(Z)) ? new Vector3(1, 0, 0) : new Vector3(0, 1, 0)).Normalized();
    }
}
