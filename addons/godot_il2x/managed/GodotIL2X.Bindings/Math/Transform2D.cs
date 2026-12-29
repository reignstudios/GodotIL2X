// Ported from Godot Engine (MIT license): modules/mono/glue/GodotSharp/GodotSharp/Core/Transform2D.cs
// and core/math/transform_2d.cpp. Copyright (c) 2014-present Godot Engine contributors,
// Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>
/// 2x3 matrix (2 rows, 3 columns) used for 2D linear transformations.
/// It can represent transformations such as translation, rotation, or scaling.
/// It consists of the three <see cref="Vector2"/> columns X, Y and Origin.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct Transform2D : IEquatable<Transform2D>
{
    /// <summary>The basis matrix's X vector (column 0).</summary>
    public Vector2 X;

    /// <summary>The basis matrix's Y vector (column 1).</summary>
    public Vector2 Y;

    /// <summary>The origin vector (column 2, the third column). The translation offset.</summary>
    public Vector2 Origin;

    /// <summary>The rotation of this transformation matrix, in radians.</summary>
    public readonly real_t Rotation => Mathf.Atan2(X.Y, X.X);

    /// <summary>The scale of this transformation matrix.</summary>
    public readonly Vector2 Scale
    {
        get
        {
            real_t detSign = Mathf.Sign(Determinant());
            return new Vector2(X.Length(), detSign * Y.Length());
        }
    }

    /// <summary>The skew of this transformation matrix, in radians.</summary>
    public readonly real_t Skew
    {
        get
        {
            real_t detSign = Mathf.Sign(Determinant());
            // Clamped, because the engine's acos() answers 0 or Pi outside of [-1, 1] and not NaN.
            real_t dot = Mathf.Clamp(X.Normalized().Dot(detSign * Y.Normalized()), -1, 1);
            return Mathf.Acos(dot) - (Mathf.Pi * (real_t)0.5);
        }
    }

    /// <summary>Access whole columns in the form of <see cref="Vector2"/>. The third column is the origin vector.</summary>
    public Vector2 this[int column]
    {
        readonly get
        {
            switch (column)
            {
                case 0:
                    return X;
                case 1:
                    return Y;
                case 2:
                    return Origin;
                default:
                    throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
        set
        {
            switch (column)
            {
                case 0:
                    X = value;
                    return;
                case 1:
                    Y = value;
                    return;
                case 2:
                    Origin = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
    }

    /// <summary>Access matrix elements in column-major order. The third column is the origin vector.</summary>
    public real_t this[int column, int row]
    {
        readonly get
        {
            return this[column][row];
        }
        set
        {
            Vector2 columnVector = this[column];
            columnVector[row] = value;
            this[column] = columnVector;
        }
    }

    /// <summary>Returns the inverse of the transform, under the assumption that the basis is invertible (must have non-zero determinant).</summary>
    public readonly Transform2D AffineInverse()
    {
        real_t det = Determinant();

        if (det == 0)
        {
            throw new InvalidOperationException("Matrix determinant is zero and cannot be inverted.");
        }

        real_t detInv = 1 / det;

        Transform2D inv;
        inv.X = new Vector2(Y.Y * detInv, -X.Y * detInv);
        inv.Y = new Vector2(-Y.X * detInv, X.X * detInv);
        inv.Origin = default;
        inv.Origin = inv.BasisXform(-Origin);

        return inv;
    }

    /// <summary>Returns the determinant of the basis matrix.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly real_t Determinant()
    {
        return (X.X * Y.Y) - (X.Y * Y.X);
    }

    /// <summary>Returns a vector transformed (multiplied) by the basis matrix. This method does not account for translation (the origin vector).</summary>
    public readonly Vector2 BasisXform(Vector2 v)
    {
        return new Vector2(Tdotx(v), Tdoty(v));
    }

    /// <summary>Returns a vector transformed (multiplied) by the inverse basis matrix, under the assumption that the basis is orthonormal.</summary>
    public readonly Vector2 BasisXformInv(Vector2 v)
    {
        return new Vector2(X.Dot(v), Y.Dot(v));
    }

    /// <summary>Interpolates this transform to the other <paramref name="transform"/> by <paramref name="weight"/>.</summary>
    public readonly Transform2D InterpolateWith(Transform2D transform, real_t weight)
    {
        return new Transform2D
        (
            Mathf.LerpAngle(Rotation, transform.Rotation, weight),
            Scale.Lerp(transform.Scale, weight),
            Mathf.LerpAngle(Skew, transform.Skew, weight),
            Origin.Lerp(transform.Origin, weight)
        );
    }

    /// <summary>Returns the inverse of the transform, under the assumption that the transformation basis is orthonormal.</summary>
    public readonly Transform2D Inverse()
    {
        Transform2D inv = this;

        // Swap
        inv.X.Y = Y.X;
        inv.Y.X = X.Y;

        inv.Origin = inv.BasisXform(-inv.Origin);

        return inv;
    }

    /// <summary>Returns <see langword="true"/> if all components of this transform are finite.</summary>
    public readonly bool IsFinite()
    {
        return X.IsFinite() && Y.IsFinite() && Origin.IsFinite();
    }

    /// <summary>Returns the transform with the basis orthogonal (90 degrees) and normalized axis vectors (scale of 1 or -1).</summary>
    public readonly Transform2D Orthonormalized()
    {
        Transform2D ortho = this;

        Vector2 orthoX = ortho.X;
        Vector2 orthoY = ortho.Y;

        orthoX = orthoX.Normalized();
        orthoY = orthoY - (orthoX * orthoX.Dot(orthoY));
        orthoY = orthoY.Normalized();

        ortho.X = orthoX;
        ortho.Y = orthoY;

        return ortho;
    }

    /// <summary>Rotates the transform by <paramref name="angle"/> (in radians). The operation is done in the parent/global frame.</summary>
    public readonly Transform2D Rotated(real_t angle)
    {
        return new Transform2D(angle, new Vector2(0, 0)) * this;
    }

    /// <summary>Rotates the transform by <paramref name="angle"/> (in radians). The operation is done in the local frame.</summary>
    public readonly Transform2D RotatedLocal(real_t angle)
    {
        return this * new Transform2D(angle, new Vector2(0, 0));
    }

    /// <summary>Scales the transform by the given scaling factor. The operation is done in the parent/global frame.</summary>
    public readonly Transform2D Scaled(Vector2 scale)
    {
        Transform2D copy = this;
        copy.X *= scale;
        copy.Y *= scale;
        copy.Origin *= scale;
        return copy;
    }

    /// <summary>Scales the transform by the given scaling factor. The operation is done in the local frame (a multiplication from the right).</summary>
    public readonly Transform2D ScaledLocal(Vector2 scale)
    {
        // As the engine does it: every axis by its own factor.
        return new Transform2D(X * scale.X, Y * scale.Y, Origin);
    }

    private readonly real_t Tdotx(Vector2 with)
    {
        return (X.X * with.X) + (Y.X * with.Y);
    }

    private readonly real_t Tdoty(Vector2 with)
    {
        return (X.Y * with.X) + (Y.Y * with.Y);
    }

    /// <summary>Translates the transform by the given <paramref name="offset"/>. The operation is done in the parent/global frame.</summary>
    public readonly Transform2D Translated(Vector2 offset)
    {
        Transform2D copy = this;
        copy.Origin += offset;
        return copy;
    }

    /// <summary>Translates the transform by the given <paramref name="offset"/>. The operation is done in the local frame.</summary>
    public readonly Transform2D TranslatedLocal(Vector2 offset)
    {
        Transform2D copy = this;
        copy.Origin += copy.BasisXform(offset);
        return copy;
    }

    /// <summary>The identity transform, with no translation, rotation, or scaling applied.</summary>
    public static Transform2D Identity => new Transform2D(1, 0, 0, 1, 0, 0);

    /// <summary>The transform that will flip something along the X axis.</summary>
    public static Transform2D FlipX => new Transform2D(-1, 0, 0, 1, 0, 0);

    /// <summary>The transform that will flip something along the Y axis.</summary>
    public static Transform2D FlipY => new Transform2D(1, 0, 0, -1, 0, 0);

    /// <summary>Constructs a transformation matrix from 3 vectors (matrix columns).</summary>
    public Transform2D(Vector2 xAxis, Vector2 yAxis, Vector2 originPos)
    {
        X = xAxis;
        Y = yAxis;
        Origin = originPos;
    }

    /// <summary>Constructs a transformation matrix from the given components, in column-major order.</summary>
    public Transform2D(real_t xx, real_t xy, real_t yx, real_t yy, real_t ox, real_t oy)
    {
        X = new Vector2(xx, xy);
        Y = new Vector2(yx, yy);
        Origin = new Vector2(ox, oy);
    }

    /// <summary>Constructs a transformation matrix from a <paramref name="rotation"/> value and <paramref name="origin"/> vector.</summary>
    public Transform2D(real_t rotation, Vector2 origin)
    {
        real_t sin = Mathf.Sin(rotation);
        real_t cos = Mathf.Cos(rotation);
        X = new Vector2(cos, sin);
        Y = new Vector2(-sin, cos);
        Origin = origin;
    }

    /// <summary>Constructs a transformation matrix from a rotation value, scale vector, skew value, and origin vector.</summary>
    public Transform2D(real_t rotation, Vector2 scale, real_t skew, Vector2 origin)
    {
        real_t rotationSin = Mathf.Sin(rotation);
        real_t rotationCos = Mathf.Cos(rotation);
        real_t rotationSkewSin = Mathf.Sin(rotation + skew);
        real_t rotationSkewCos = Mathf.Cos(rotation + skew);
        X = new Vector2(rotationCos * scale.X, rotationSin * scale.X);
        Y = new Vector2(-rotationSkewSin * scale.Y, rotationSkewCos * scale.Y);
        Origin = origin;
    }

    /// <summary>Composes these two transformation matrices by multiplying them together: <paramref name="right"/> is applied first.</summary>
    public static Transform2D operator *(Transform2D left, Transform2D right)
    {
        left.Origin = left * right.Origin;

        real_t x0 = left.Tdotx(right.X);
        real_t x1 = left.Tdoty(right.X);
        real_t y0 = left.Tdotx(right.Y);
        real_t y1 = left.Tdoty(right.Y);

        left.X.X = x0;
        left.X.Y = x1;
        left.Y.X = y0;
        left.Y.Y = y1;

        return left;
    }

    /// <summary>Returns a Vector2 transformed (multiplied) by the transformation matrix.</summary>
    public static Vector2 operator *(Transform2D transform, Vector2 vector)
    {
        return new Vector2(transform.Tdotx(vector), transform.Tdoty(vector)) + transform.Origin;
    }

    /// <summary>Returns a Vector2 transformed (multiplied) by the inverse transformation matrix, under the assumption that the basis is orthonormal.</summary>
    public static Vector2 operator *(Vector2 vector, Transform2D transform)
    {
        Vector2 vInv = vector - transform.Origin;
        return new Vector2(transform.X.Dot(vInv), transform.Y.Dot(vInv));
    }

    /// <summary>Returns a Rect2 transformed (multiplied) by the transformation matrix.</summary>
    public static Rect2 operator *(Transform2D transform, Rect2 rect)
    {
        Vector2 pos = transform * rect.Position;
        Vector2 toX = transform.X * rect.Size.X;
        Vector2 toY = transform.Y * rect.Size.Y;

        return new Rect2(pos, new Vector2(0, 0)).Expand(pos + toX).Expand(pos + toY).Expand(pos + toX + toY);
    }

    /// <summary>Returns a Rect2 transformed (multiplied) by the inverse transformation matrix, under the assumption that the basis is orthonormal.</summary>
    public static Rect2 operator *(Rect2 rect, Transform2D transform)
    {
        Vector2 pos = rect.Position * transform;
        Vector2 to1 = new Vector2(rect.Position.X, rect.Position.Y + rect.Size.Y) * transform;
        Vector2 to2 = new Vector2(rect.Position.X + rect.Size.X, rect.Position.Y + rect.Size.Y) * transform;
        Vector2 to3 = new Vector2(rect.Position.X + rect.Size.X, rect.Position.Y) * transform;

        return new Rect2(pos, new Vector2(0, 0)).Expand(to1).Expand(to2).Expand(to3);
    }

    /// <summary>Returns a copy of the given Vector2[] transformed (multiplied) by the transformation matrix.</summary>
    public static Vector2[] operator *(Transform2D transform, Vector2[] array)
    {
        Vector2[] newArray = new Vector2[array.Length];

        for (int i = 0; i < array.Length; i++)
        {
            newArray[i] = transform * array[i];
        }

        return newArray;
    }

    /// <summary>Returns a copy of the given Vector2[] transformed (multiplied) by the inverse transformation matrix, under the assumption that the basis is orthonormal.</summary>
    public static Vector2[] operator *(Vector2[] array, Transform2D transform)
    {
        Vector2[] newArray = new Vector2[array.Length];

        for (int i = 0; i < array.Length; i++)
        {
            newArray[i] = array[i] * transform;
        }

        return newArray;
    }

    /// <summary>Returns <see langword="true"/> if the transforms are exactly equal.</summary>
    public static bool operator ==(Transform2D left, Transform2D right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the transforms are not equal.</summary>
    public static bool operator !=(Transform2D left, Transform2D right)
    {
        return !left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the transform is exactly equal to the given object (<paramref name="obj"/>).</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Transform2D other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the transforms are exactly equal.</summary>
    public readonly bool Equals(Transform2D other)
    {
        return X.Equals(other.X) && Y.Equals(other.Y) && Origin.Equals(other.Origin);
    }

    /// <summary>Returns <see langword="true"/> if this transform and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Transform2D other)
    {
        return X.IsEqualApprox(other.X) && Y.IsEqualApprox(other.Y) && Origin.IsEqualApprox(other.Origin);
    }

    /// <summary>Serves as the hash function for <see cref="Transform2D"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y, Origin);
    }

    /// <summary>Converts this <see cref="Transform2D"/> to a string.</summary>
    public override readonly string ToString() => ToString(null);

    /// <summary>Converts this <see cref="Transform2D"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "[X: " + X.ToString(format) + ", Y: " + Y.ToString(format) + ", O: " + Origin.ToString(format) + "]";
    }
}
