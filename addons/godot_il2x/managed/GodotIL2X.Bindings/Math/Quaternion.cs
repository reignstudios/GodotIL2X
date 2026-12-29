// Ported from Godot Engine (MIT license): modules/mono/glue/GodotSharp/GodotSharp/Core/Quaternion.cs
// and core/math/quaternion.cpp. Copyright (c) 2014-present Godot Engine contributors,
// Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.

using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>
/// A unit quaternion used for representing 3D rotations.
/// It is similar to <see cref="Basis"/>, which implements the matrix representation of rotations.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct Quaternion : IEquatable<Quaternion>
{
    // The engine's CMP_EPSILON and UNIT_EPSILON, so that the special cases are taken where the engine takes them.
    private const real_t CmpEpsilon = (real_t)0.00001;
    private const real_t UnitEpsilon = sizeof(real_t) == 8 ? (real_t)0.00001 : (real_t)0.001;
    private const real_t AlmostOne = sizeof(real_t) == 8 ? (real_t)0.999999999999999 : (real_t)0.99999975;

    /// <summary>X component of the quaternion (imaginary <c>i</c> axis part).</summary>
    public real_t X;

    /// <summary>Y component of the quaternion (imaginary <c>j</c> axis part).</summary>
    public real_t Y;

    /// <summary>Z component of the quaternion (imaginary <c>k</c> axis part).</summary>
    public real_t Z;

    /// <summary>W component of the quaternion (real part).</summary>
    public real_t W;

    /// <summary>Access quaternion components using their index: 0 is X, 1 is Y, 2 is Z, 3 is W.</summary>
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
                    break;
                case 1:
                    Y = value;
                    break;
                case 2:
                    Z = value;
                    break;
                case 3:
                    W = value;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }

    /// <summary>Returns the angle between this quaternion and <paramref name="to"/>.</summary>
    public readonly real_t AngleTo(Quaternion to)
    {
        real_t dot = Dot(to);
        return Mathf.Acos(Mathf.Clamp((dot * dot * 2) - 1, -1, 1));
    }

    /// <summary>Performs a spherical cubic interpolation between this quaternion and <paramref name="b"/>.</summary>
    public readonly Quaternion SphericalCubicInterpolate(Quaternion b, Quaternion preA, Quaternion postB, real_t weight)
    {
        return SphericalCubicInterpolateCore(b, preA, postB, weight, false, 0, 0, 0);
    }

    /// <summary>
    /// Performs a spherical cubic interpolation between this quaternion and <paramref name="b"/>,
    /// with the time values of the keys for a smoother result.
    /// </summary>
    public readonly Quaternion SphericalCubicInterpolateInTime(Quaternion b, Quaternion preA, Quaternion postB, real_t weight, real_t bT, real_t preAT, real_t postBT)
    {
        return SphericalCubicInterpolateCore(b, preA, postB, weight, true, bT, preAT, postBT);
    }

    private readonly Quaternion SphericalCubicInterpolateCore(Quaternion b, Quaternion preA, Quaternion postB, real_t weight, bool inTime, real_t bT, real_t preAT, real_t postBT)
    {
#if DEBUG
        if (!IsNormalized())
        {
            throw new InvalidOperationException("Quaternion is not normalized.");
        }
        if (!b.IsNormalized())
        {
            throw new ArgumentException("Argument is not normalized.", nameof(b));
        }
#endif

        // Align flip phases.
        Quaternion fromQ = new Basis(this).GetRotationQuaternion();
        Quaternion preQ = new Basis(preA).GetRotationQuaternion();
        Quaternion toQ = new Basis(b).GetRotationQuaternion();
        Quaternion postQ = new Basis(postB).GetRotationQuaternion();

        // Flip quaternions to shortest path if necessary.
        bool flip1 = fromQ.Dot(preQ) < 0;
        preQ = flip1 ? -preQ : preQ;
        bool flip2 = fromQ.Dot(toQ) < 0;
        toQ = flip2 ? -toQ : toQ;
        bool flip3 = flip2 ? toQ.Dot(postQ) <= 0 : toQ.Dot(postQ) < 0;
        postQ = flip3 ? -postQ : postQ;

        // Pre-blend.
        Quaternion blendQ = SlerpUnchecked(fromQ, toQ, weight).Normalized();

        // Calc by Expmap in blendQ space.
        Quaternion blendInv = InverseUnchecked(blendQ);
        Quaternion lnFrom = (blendInv * fromQ).Log();
        Quaternion lnTo = (blendInv * toQ).Log();
        Quaternion lnPre = (blendInv * preQ).Log();
        Quaternion lnPost = (blendInv * postQ).Log();
        Quaternion ln = new Quaternion(
            Cubic(lnFrom.X, lnTo.X, lnPre.X, lnPost.X, weight, inTime, bT, preAT, postBT),
            Cubic(lnFrom.Y, lnTo.Y, lnPre.Y, lnPost.Y, weight, inTime, bT, preAT, postBT),
            Cubic(lnFrom.Z, lnTo.Z, lnPre.Z, lnPost.Z, weight, inTime, bT, preAT, postBT),
            0);
        return blendQ * ln.Exp();
    }

    private static real_t Cubic(real_t from, real_t to, real_t pre, real_t post, real_t weight, bool inTime, real_t toT, real_t preT, real_t postT)
    {
        return inTime
            ? Mathf.CubicInterpolateInTime(from, to, pre, post, weight, toT, preT, postT)
            : Mathf.CubicInterpolate(from, to, pre, post, weight);
    }

    /// <summary>Returns the dot product of two quaternions.</summary>
    public readonly real_t Dot(Quaternion b)
    {
        return (X * b.X) + (Y * b.Y) + (Z * b.Z) + (W * b.W);
    }

    /// <summary>Returns the exponential of this quaternion (its vector part is the rotation axis times the angle).</summary>
    public readonly Quaternion Exp()
    {
        Vector3 v = new Vector3(X, Y, Z);
        real_t theta = v.Length();
        v = v.Normalized();
        if (theta < CmpEpsilon || !v.IsNormalized())
        {
            return new Quaternion(0, 0, 0, 1);
        }
        return FromAxisAngle(v, theta);
    }

    /// <summary>Returns the angle of the rotation represented by this quaternion.</summary>
    public readonly real_t GetAngle()
    {
        // The engine's acos() answers 0 or Pi outside of [-1, 1]; a rounded W must not give NaN here.
        return 2 * Mathf.Acos(Mathf.Clamp(W, -1, 1));
    }

    /// <summary>Returns the axis of the rotation represented by this quaternion.</summary>
    public readonly Vector3 GetAxis()
    {
        if (Mathf.Abs(W) > 1 - CmpEpsilon)
        {
            return new Vector3(X, Y, Z);
        }

        real_t r = 1 / Mathf.Sqrt(1 - (W * W));
        return new Vector3(X * r, Y * r, Z * r);
    }

    /// <summary>Returns this quaternion's rotation as Euler angles in radians, in the given order (YXZ by default).</summary>
    public readonly Vector3 GetEuler(EulerOrder order = EulerOrder.Yxz)
    {
#if DEBUG
        if (!IsNormalized())
        {
            throw new InvalidOperationException("Quaternion is not normalized.");
        }
#endif
        return new Basis(this).GetEuler(order);
    }

    /// <summary>Returns the inverse of the quaternion (which must be normalized).</summary>
    public readonly Quaternion Inverse()
    {
#if DEBUG
        if (!IsNormalized())
        {
            throw new InvalidOperationException("Quaternion is not normalized.");
        }
#endif
        return new Quaternion(-X, -Y, -Z, W);
    }

    private static Quaternion InverseUnchecked(Quaternion q)
    {
        return new Quaternion(-q.X, -q.Y, -q.Z, q.W);
    }

    /// <summary>Returns <see langword="true"/> if all components are finite.</summary>
    public readonly bool IsFinite()
    {
        return Mathf.IsFinite(X) && Mathf.IsFinite(Y) && Mathf.IsFinite(Z) && Mathf.IsFinite(W);
    }

    /// <summary>Returns whether the quaternion is normalized or not.</summary>
    public readonly bool IsNormalized()
    {
        real_t difference = LengthSquared() - 1;
        if (difference < 0)
        {
            difference = -difference;
        }
        return difference < UnitEpsilon;
    }

    /// <summary>Returns the logarithm of this quaternion (the rotation axis times the angle, with W zero).</summary>
    public readonly Quaternion Log()
    {
        if (Mathf.Abs(W) > 1 - CmpEpsilon)
        {
            return new Quaternion(X * 2, Y * 2, Z * 2, 0);
        }
        Vector3 v = GetAxis() * GetAngle();
        return new Quaternion(v.X, v.Y, v.Z, 0);
    }

    /// <summary>Returns the length (magnitude) of the quaternion.</summary>
    public readonly real_t Length()
    {
        return Mathf.Sqrt(LengthSquared());
    }

    /// <summary>Returns the squared length (squared magnitude) of the quaternion.</summary>
    public readonly real_t LengthSquared()
    {
        return Dot(this);
    }

    /// <summary>Returns a copy of the quaternion, normalized to unit length.</summary>
    public readonly Quaternion Normalized()
    {
        return this / Length();
    }

    /// <summary>Returns the result of the spherical linear interpolation between this quaternion and <paramref name="to"/>.</summary>
    public readonly Quaternion Slerp(Quaternion to, real_t weight)
    {
#if DEBUG
        if (!IsNormalized())
        {
            throw new InvalidOperationException("Quaternion is not normalized.");
        }
        if (!to.IsNormalized())
        {
            throw new ArgumentException("Argument is not normalized.", nameof(to));
        }
#endif
        return SlerpUnchecked(this, to, weight);
    }

    private static Quaternion SlerpUnchecked(Quaternion from, Quaternion to, real_t weight)
    {
        // Calculate cosine.
        real_t cosom = from.Dot(to);

        Quaternion to1;

        // Adjust signs if necessary.
        if (cosom < 0)
        {
            cosom = -cosom;
            to1 = -to;
        }
        else
        {
            to1 = to;
        }

        real_t sinom, scale0, scale1;

        // Calculate coefficients.
        if (1 - cosom > CmpEpsilon)
        {
            // Standard case (Slerp).
            real_t omega = Mathf.Acos(cosom);
            sinom = Mathf.Sin(omega);
            scale0 = Mathf.Sin((1 - weight) * omega) / sinom;
            scale1 = Mathf.Sin(weight * omega) / sinom;
        }
        else
        {
            // Quaternions are very close so we can do a linear interpolation.
            scale0 = 1 - weight;
            scale1 = weight;
        }

        // Calculate final values.
        return new Quaternion
        (
            (scale0 * from.X) + (scale1 * to1.X),
            (scale0 * from.Y) + (scale1 * to1.Y),
            (scale0 * from.Z) + (scale1 * to1.Z),
            (scale0 * from.W) + (scale1 * to1.W)
        );
    }

    /// <summary>
    /// Returns the result of the spherical linear interpolation between this quaternion and <paramref name="to"/>,
    /// without checking if the rotation path is not bigger than 90 degrees.
    /// </summary>
    public readonly Quaternion Slerpni(Quaternion to, real_t weight)
    {
#if DEBUG
        if (!IsNormalized())
        {
            throw new InvalidOperationException("Quaternion is not normalized.");
        }
        if (!to.IsNormalized())
        {
            throw new ArgumentException("Argument is not normalized.", nameof(to));
        }
#endif

        real_t dot = Dot(to);

        if (Mathf.Abs(dot) > (real_t)0.9999)
        {
            return this;
        }

        real_t theta = Mathf.Acos(dot);
        real_t sinT = 1 / Mathf.Sin(theta);
        real_t newFactor = Mathf.Sin(weight * theta) * sinT;
        real_t invFactor = Mathf.Sin((1 - weight) * theta) * sinT;

        return new Quaternion
        (
            (invFactor * X) + (newFactor * to.X),
            (invFactor * Y) + (newFactor * to.Y),
            (invFactor * Z) + (newFactor * to.Z),
            (invFactor * W) + (newFactor * to.W)
        );
    }

    /// <summary>The identity quaternion, representing no rotation: <c>new Quaternion(0, 0, 0, 1)</c>.</summary>
    public static Quaternion Identity => new Quaternion(0, 0, 0, 1);

    /// <summary>Constructs a quaternion defined by the given values.</summary>
    public Quaternion(real_t x, real_t y, real_t z, real_t w)
    {
        X = x;
        Y = y;
        Z = z;
        W = w;
    }

    /// <summary>Constructs a quaternion from the given rotation <see cref="Basis"/>.</summary>
    public Quaternion(Basis basis)
    {
        this = basis.GetQuaternion();
    }

    /// <summary>Constructs a quaternion that rotates around the given axis (which must be normalized) by the given angle.</summary>
    public Quaternion(Vector3 axis, real_t angle)
    {
#if DEBUG
        if (!axis.IsNormalized())
        {
            throw new ArgumentException("Argument is not normalized.", nameof(axis));
        }
#endif
        this = FromAxisAngle(axis, angle);
    }

    private static Quaternion FromAxisAngle(Vector3 axis, real_t angle)
    {
        real_t d = axis.Length();

        if (d == 0)
        {
            return new Quaternion(0, 0, 0, 0);
        }

        real_t halfAngle = angle * (real_t)0.5;
        real_t s = Mathf.Sin(halfAngle) / d;
        return new Quaternion(axis.X * s, axis.Y * s, axis.Z * s, Mathf.Cos(halfAngle));
    }

    /// <summary>Constructs the shortest arc quaternion that rotates <paramref name="arcFrom"/> to <paramref name="arcTo"/>.</summary>
    public Quaternion(Vector3 arcFrom, Vector3 arcTo)
    {
#if DEBUG
        if (arcFrom.IsZeroApprox() || arcTo.IsZeroApprox())
        {
            throw new ArgumentException("The vectors must not be zero.");
        }
#endif
        Vector3 n0 = arcFrom.Normalized();
        Vector3 n1 = arcTo.Normalized();
        real_t d = n0.Dot(n1);
        if (Mathf.Abs(d) > AlmostOne)
        {
            if (d >= 0)
            {
                // Vectors are same.
                X = 0;
                Y = 0;
                Z = 0;
                W = 1;
                return;
            }
            Vector3 axis = Basis.GetAnyPerpendicular(n0);
            X = axis.X;
            Y = axis.Y;
            Z = axis.Z;
            W = 0;
        }
        else
        {
            Vector3 c = n0.Cross(n1);
            real_t s = Mathf.Sqrt((1 + d) * 2);
            real_t rs = 1 / s;

            X = c.X * rs;
            Y = c.Y * rs;
            Z = c.Z * rs;
            W = s * (real_t)0.5;
        }
        this = Normalized();
    }

    /// <summary>Constructs a quaternion from Euler angles in radians, in YXZ rotation order.</summary>
    public static Quaternion FromEuler(Vector3 eulerYXZ)
    {
        real_t halfA1 = eulerYXZ.Y * (real_t)0.5;
        real_t halfA2 = eulerYXZ.X * (real_t)0.5;
        real_t halfA3 = eulerYXZ.Z * (real_t)0.5;

        // R = Y(a1).X(a2).Z(a3) convention for Euler angles.
        // Conversion to quaternion as listed in https://ntrs.nasa.gov/archive/nasa/casi.ntrs.nasa.gov/19770024290.pdf (page A-6)
        // a3 is the angle of the first rotation, following the notation in this reference.

        real_t sinA1 = Mathf.Sin(halfA1);
        real_t cosA1 = Mathf.Cos(halfA1);
        real_t sinA2 = Mathf.Sin(halfA2);
        real_t cosA2 = Mathf.Cos(halfA2);
        real_t sinA3 = Mathf.Sin(halfA3);
        real_t cosA3 = Mathf.Cos(halfA3);

        return new Quaternion(
            (sinA1 * cosA2 * sinA3) + (cosA1 * sinA2 * cosA3),
            (sinA1 * cosA2 * cosA3) - (cosA1 * sinA2 * sinA3),
            (cosA1 * cosA2 * sinA3) - (sinA1 * sinA2 * cosA3),
            (sinA1 * sinA2 * sinA3) + (cosA1 * cosA2 * cosA3)
        );
    }

    /// <summary>Composes the two quaternions: the result rotates by <paramref name="right"/> first, then by <paramref name="left"/>.</summary>
    public static Quaternion operator *(Quaternion left, Quaternion right)
    {
        return new Quaternion
        (
            (left.W * right.X) + (left.X * right.W) + (left.Y * right.Z) - (left.Z * right.Y),
            (left.W * right.Y) + (left.Y * right.W) + (left.Z * right.X) - (left.X * right.Z),
            (left.W * right.Z) + (left.Z * right.W) + (left.X * right.Y) - (left.Y * right.X),
            (left.W * right.W) - (left.X * right.X) - (left.Y * right.Y) - (left.Z * right.Z)
        );
    }

    /// <summary>Returns a Vector3 rotated (multiplied) by the quaternion (which must be normalized).</summary>
    public static Vector3 operator *(Quaternion quaternion, Vector3 vector)
    {
#if DEBUG
        if (!quaternion.IsNormalized())
        {
            throw new InvalidOperationException("Quaternion is not normalized.");
        }
#endif
        Vector3 u = new Vector3(quaternion.X, quaternion.Y, quaternion.Z);
        Vector3 uv = u.Cross(vector);
        return vector + (((uv * quaternion.W) + u.Cross(uv)) * 2);
    }

    /// <summary>Returns a Vector3 rotated (multiplied) by the inverse quaternion.</summary>
    public static Vector3 operator *(Vector3 vector, Quaternion quaternion)
    {
        return quaternion.Inverse() * vector;
    }

    /// <summary>Adds each component of the left quaternion to the right quaternion.</summary>
    public static Quaternion operator +(Quaternion left, Quaternion right)
    {
        return new Quaternion(left.X + right.X, left.Y + right.Y, left.Z + right.Z, left.W + right.W);
    }

    /// <summary>Subtracts each component of the left quaternion by the right quaternion.</summary>
    public static Quaternion operator -(Quaternion left, Quaternion right)
    {
        return new Quaternion(left.X - right.X, left.Y - right.Y, left.Z - right.Z, left.W - right.W);
    }

    /// <summary>Returns the same value as the given quaternion.</summary>
    public static Quaternion operator +(Quaternion quat) => quat;

    /// <summary>Returns the negative value of the quaternion (the same rotation, with every component negated).</summary>
    public static Quaternion operator -(Quaternion quat)
    {
        return new Quaternion(-quat.X, -quat.Y, -quat.Z, -quat.W);
    }

    /// <summary>Multiplies each component of the quaternion by the given number.</summary>
    public static Quaternion operator *(Quaternion left, real_t right)
    {
        return new Quaternion(left.X * right, left.Y * right, left.Z * right, left.W * right);
    }

    /// <summary>Multiplies each component of the quaternion by the given number.</summary>
    public static Quaternion operator *(real_t left, Quaternion right)
    {
        return new Quaternion(right.X * left, right.Y * left, right.Z * left, right.W * left);
    }

    /// <summary>Divides each component of the quaternion by the given number.</summary>
    public static Quaternion operator /(Quaternion left, real_t right)
    {
        return left * (1 / right);
    }

    /// <summary>Returns <see langword="true"/> if the quaternions are exactly equal.</summary>
    public static bool operator ==(Quaternion left, Quaternion right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the quaternions are not equal.</summary>
    public static bool operator !=(Quaternion left, Quaternion right)
    {
        return !left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if this quaternion and <paramref name="obj"/> are equal.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Quaternion other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if this quaternion and <paramref name="other"/> are equal.</summary>
    public readonly bool Equals(Quaternion other)
    {
        return X == other.X && Y == other.Y && Z == other.Z && W == other.W;
    }

    /// <summary>Returns <see langword="true"/> if this quaternion and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Quaternion other)
    {
        return Mathf.IsEqualApprox(X, other.X) && Mathf.IsEqualApprox(Y, other.Y) && Mathf.IsEqualApprox(Z, other.Z) && Mathf.IsEqualApprox(W, other.W);
    }

    /// <summary>Serves as the hash function for <see cref="Quaternion"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y, Z, W);
    }

    /// <summary>Converts this <see cref="Quaternion"/> to a string.</summary>
    public override readonly string ToString() => ToString(null);

    /// <summary>Converts this <see cref="Quaternion"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "(" + X.ToString(format, CultureInfo.InvariantCulture) +
            ", " + Y.ToString(format, CultureInfo.InvariantCulture) +
            ", " + Z.ToString(format, CultureInfo.InvariantCulture) +
            ", " + W.ToString(format, CultureInfo.InvariantCulture) + ")";
    }
}
