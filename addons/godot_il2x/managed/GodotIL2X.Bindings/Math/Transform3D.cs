// Ported from Godot Engine (MIT license): modules/mono/glue/GodotSharp/GodotSharp/Core/Transform3D.cs
// and core/math/transform_3d.cpp. Copyright (c) 2014-present Godot Engine contributors,
// Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.

using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>
/// 3x4 matrix (3 rows, 4 columns) used for 3D linear transformations.
/// It can represent transformations such as translation, rotation, or scaling.
/// It consists of a <see cref="Godot.Basis"/> (first 3 columns) and a <see cref="Vector3"/> for the origin (last column).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct Transform3D : IEquatable<Transform3D>
{
    /// <summary>The <see cref="Godot.Basis"/> of this transform. Contains the X, Y, and Z basis vectors (columns 0 to 2) and is responsible for rotation and scale.</summary>
    public Basis Basis;

    /// <summary>The origin vector (column 3, the fourth column). Equivalent to array index <c>[3]</c>.</summary>
    public Vector3 Origin;

    /// <summary>Access whole columns in the form of <see cref="Vector3"/>. The fourth column is the origin vector.</summary>
    public Vector3 this[int column]
    {
        readonly get
        {
            switch (column)
            {
                case 0:
                    return Basis.Column0;
                case 1:
                    return Basis.Column1;
                case 2:
                    return Basis.Column2;
                case 3:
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
                    Basis.Column0 = value;
                    return;
                case 1:
                    Basis.Column1 = value;
                    return;
                case 2:
                    Basis.Column2 = value;
                    return;
                case 3:
                    Origin = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
    }

    /// <summary>Access matrix elements in column-major order. The fourth column is the origin vector.</summary>
    public real_t this[int column, int row]
    {
        readonly get
        {
            if (column == 3)
            {
                return Origin[row];
            }
            return Basis[column, row];
        }
        set
        {
            if (column == 3)
            {
                Origin[row] = value;
                return;
            }
            Basis[column, row] = value;
        }
    }

    /// <summary>Returns the inverse of the transform, under the assumption that the basis is invertible (must have non-zero determinant).</summary>
    public readonly Transform3D AffineInverse()
    {
        Basis basisInv = Basis.Inverse();
        return new Transform3D(basisInv, basisInv * -Origin);
    }

    /// <summary>Returns a transform interpolated between this transform and another <paramref name="transform"/> by a given <paramref name="weight"/> (on the range of 0.0 to 1.0).</summary>
    public readonly Transform3D InterpolateWith(Transform3D transform, real_t weight)
    {
        Vector3 sourceScale = Basis.Scale;
        Quaternion sourceRotation = Basis.GetRotationQuaternion();
        Vector3 sourceLocation = Origin;

        Vector3 destinationScale = transform.Basis.Scale;
        Quaternion destinationRotation = transform.Basis.GetRotationQuaternion();
        Vector3 destinationLocation = transform.Origin;

        Transform3D interpolated = default;
        Quaternion quaternion = sourceRotation.Slerp(destinationRotation, weight).Normalized();
        Vector3 scale = sourceScale.Lerp(destinationScale, weight);
        interpolated.Basis.SetQuaternionScale(quaternion, scale);
        interpolated.Origin = sourceLocation.Lerp(destinationLocation, weight);

        return interpolated;
    }

    /// <summary>Returns the inverse of the transform, under the assumption that the transformation basis is orthonormal.</summary>
    public readonly Transform3D Inverse()
    {
        Basis basisTr = Basis.Transposed();
        return new Transform3D(basisTr, basisTr * -Origin);
    }

    /// <summary>Returns <see langword="true"/> if all components of this transform are finite.</summary>
    public readonly bool IsFinite()
    {
        return Basis.IsFinite() && Origin.IsFinite();
    }

    /// <summary>
    /// Returns a copy of the transform rotated such that the forward axis (-Z) points towards the <paramref name="target"/> position.
    /// With <paramref name="useModelFront"/> the +Z axis points towards it instead.
    /// </summary>
    public readonly Transform3D LookingAt(Vector3 target, Vector3? up = null, bool useModelFront = false)
    {
        Transform3D t = this;
        t.SetLookAt(Origin, target, up ?? Vector3.Up, useModelFront);
        return t;
    }

    /// <summary>Returns a copy of the transform rotated such that the forward axis (-Z) points towards the <paramref name="target"/> position.</summary>
    public readonly Transform3D LookingAt(Vector3 target, Vector3 up)
    {
        return LookingAt(target, up, false);
    }

    /// <summary>Returns the transform with the basis orthogonal (90 degrees) and normalized axis vectors (scale of 1 or -1).</summary>
    public readonly Transform3D Orthonormalized()
    {
        return new Transform3D(Basis.Orthonormalized(), Origin);
    }

    /// <summary>Rotates the transform around the given <paramref name="axis"/> by <paramref name="angle"/> (in radians). The operation is done in the parent/global frame.</summary>
    public readonly Transform3D Rotated(Vector3 axis, real_t angle)
    {
        return new Transform3D(new Basis(axis, angle), new Vector3(0, 0, 0)) * this;
    }

    /// <summary>Rotates the transform around the given <paramref name="axis"/> by <paramref name="angle"/> (in radians). The operation is done in the local frame.</summary>
    public readonly Transform3D RotatedLocal(Vector3 axis, real_t angle)
    {
        Basis tmpBasis = new Basis(axis, angle);
        return new Transform3D(Basis * tmpBasis, Origin);
    }

    /// <summary>Scales the transform by the given 3D <paramref name="scale"/> factor. The operation is done in the parent/global frame.</summary>
    public readonly Transform3D Scaled(Vector3 scale)
    {
        return new Transform3D(Basis.Scaled(scale), Origin * scale);
    }

    /// <summary>Scales the transform by the given 3D <paramref name="scale"/> factor. The operation is done in the local frame.</summary>
    public readonly Transform3D ScaledLocal(Vector3 scale)
    {
        Basis tmpBasis = Basis.FromScale(scale);
        return new Transform3D(Basis * tmpBasis, Origin);
    }

    private void SetLookAt(Vector3 eye, Vector3 target, Vector3 up, bool useModelFront = false)
    {
        Basis = Basis.LookingAt(target - eye, up, useModelFront);
        Origin = eye;
    }

    /// <summary>Translates the transform by the given <paramref name="offset"/>. The operation is done in the parent/global frame.</summary>
    public readonly Transform3D Translated(Vector3 offset)
    {
        return new Transform3D(Basis, Origin + offset);
    }

    /// <summary>Translates the transform by the given <paramref name="offset"/>. The operation is done in the local frame.</summary>
    public readonly Transform3D TranslatedLocal(Vector3 offset)
    {
        return new Transform3D(Basis, new Vector3
        (
            Origin.X + Basis.Row0.Dot(offset),
            Origin.Y + Basis.Row1.Dot(offset),
            Origin.Z + Basis.Row2.Dot(offset)
        ));
    }

    /// <summary>The identity transform, with no translation, rotation, or scaling applied.</summary>
    public static Transform3D Identity => new Transform3D(new Basis(1, 0, 0, 0, 1, 0, 0, 0, 1), new Vector3(0, 0, 0));

    /// <summary>The transform that will flip something along the X axis.</summary>
    public static Transform3D FlipX => new Transform3D(new Basis(-1, 0, 0, 0, 1, 0, 0, 0, 1), new Vector3(0, 0, 0));

    /// <summary>The transform that will flip something along the Y axis.</summary>
    public static Transform3D FlipY => new Transform3D(new Basis(1, 0, 0, 0, -1, 0, 0, 0, 1), new Vector3(0, 0, 0));

    /// <summary>The transform that will flip something along the Z axis.</summary>
    public static Transform3D FlipZ => new Transform3D(new Basis(1, 0, 0, 0, 1, 0, 0, 0, -1), new Vector3(0, 0, 0));

    /// <summary>Constructs a transformation matrix from 4 vectors (matrix columns).</summary>
    public Transform3D(Vector3 column0, Vector3 column1, Vector3 column2, Vector3 origin)
    {
        Basis = new Basis(column0, column1, column2);
        Origin = origin;
    }

    /// <summary>Constructs a transformation matrix from the given components: the basis row by row (xx, yx, zx are the first row), then the origin.</summary>
    public Transform3D(real_t xx, real_t yx, real_t zx, real_t xy, real_t yy, real_t zy, real_t xz, real_t yz, real_t zz, real_t ox, real_t oy, real_t oz)
    {
        Basis = new Basis(xx, yx, zx, xy, yy, zy, xz, yz, zz);
        Origin = new Vector3(ox, oy, oz);
    }

    /// <summary>Constructs a transformation matrix from the given <paramref name="basis"/> and <paramref name="origin"/> vector.</summary>
    public Transform3D(Basis basis, Vector3 origin)
    {
        Basis = basis;
        Origin = origin;
    }

    /// <summary>Constructs a transformation matrix from the given <paramref name="projection"/> by trimming the last row of the projection matrix.</summary>
    public Transform3D(Projection projection)
    {
        Basis = new Basis
        (
            projection.X.X, projection.Y.X, projection.Z.X,
            projection.X.Y, projection.Y.Y, projection.Z.Y,
            projection.X.Z, projection.Y.Z, projection.Z.Z
        );
        Origin = new Vector3
        (
            projection.W.X,
            projection.W.Y,
            projection.W.Z
        );
    }

    /// <summary>Composes these two transformation matrices by multiplying them together: <paramref name="right"/> is applied first.</summary>
    public static Transform3D operator *(Transform3D left, Transform3D right)
    {
        left.Origin = left * right.Origin;
        left.Basis *= right.Basis;
        return left;
    }

    /// <summary>Returns a Vector3 transformed (multiplied) by the transformation matrix.</summary>
    public static Vector3 operator *(Transform3D transform, Vector3 vector)
    {
        return new Vector3
        (
            transform.Basis.Row0.Dot(vector) + transform.Origin.X,
            transform.Basis.Row1.Dot(vector) + transform.Origin.Y,
            transform.Basis.Row2.Dot(vector) + transform.Origin.Z
        );
    }

    /// <summary>Returns a Vector3 transformed (multiplied) by the inverse transformation matrix, under the assumption that the basis is orthonormal.</summary>
    public static Vector3 operator *(Vector3 vector, Transform3D transform)
    {
        Vector3 vInv = vector - transform.Origin;

        return new Vector3
        (
            (transform.Basis.Row0.X * vInv.X) + (transform.Basis.Row1.X * vInv.Y) + (transform.Basis.Row2.X * vInv.Z),
            (transform.Basis.Row0.Y * vInv.X) + (transform.Basis.Row1.Y * vInv.Y) + (transform.Basis.Row2.Y * vInv.Z),
            (transform.Basis.Row0.Z * vInv.X) + (transform.Basis.Row1.Z * vInv.Y) + (transform.Basis.Row2.Z * vInv.Z)
        );
    }

    /// <summary>Returns an Aabb transformed (multiplied) by the transformation matrix.</summary>
    public static Aabb operator *(Transform3D transform, Aabb aabb)
    {
        // https://dev.theomader.com/transform-bounding-boxes/
        Vector3 min = aabb.Position;
        Vector3 max = aabb.Position + aabb.Size;

        Vector3 tmin = transform.Origin;
        Vector3 tmax = transform.Origin;
        for (int i = 0; i < 3; i++)
        {
            Vector3 row = i == 0 ? transform.Basis.Row0 : (i == 1 ? transform.Basis.Row1 : transform.Basis.Row2);
            real_t lower = tmin[i];
            real_t upper = tmax[i];
            for (int j = 0; j < 3; j++)
            {
                real_t e = row[j] * min[j];
                real_t f = row[j] * max[j];
                if (e < f)
                {
                    lower += e;
                    upper += f;
                }
                else
                {
                    lower += f;
                    upper += e;
                }
            }
            tmin[i] = lower;
            tmax[i] = upper;
        }

        return new Aabb(tmin, tmax - tmin);
    }

    /// <summary>Returns an Aabb transformed (multiplied) by the inverse transformation matrix, under the assumption that the basis is orthonormal.</summary>
    public static Aabb operator *(Aabb aabb, Transform3D transform)
    {
        Vector3 min = aabb.Position;
        Vector3 max = aabb.Position + aabb.Size;

        Vector3 pos = new Vector3(max.X, max.Y, max.Z) * transform;
        Vector3 to1 = new Vector3(max.X, max.Y, min.Z) * transform;
        Vector3 to2 = new Vector3(max.X, min.Y, max.Z) * transform;
        Vector3 to3 = new Vector3(max.X, min.Y, min.Z) * transform;
        Vector3 to4 = new Vector3(min.X, max.Y, max.Z) * transform;
        Vector3 to5 = new Vector3(min.X, max.Y, min.Z) * transform;
        Vector3 to6 = new Vector3(min.X, min.Y, max.Z) * transform;
        Vector3 to7 = new Vector3(min.X, min.Y, min.Z) * transform;

        return new Aabb(pos, new Vector3(0, 0, 0)).Expand(to1).Expand(to2).Expand(to3).Expand(to4).Expand(to5).Expand(to6).Expand(to7);
    }

    /// <summary>Returns a Plane transformed (multiplied) by the transformation matrix.</summary>
    public static Plane operator *(Transform3D transform, Plane plane)
    {
        Basis bInvTrans = transform.Basis.Inverse().Transposed();

        // Transform a single point on the plane.
        Vector3 point = transform * (plane.Normal * plane.D);

        // Use inverse transpose for correct normals with non-uniform scaling.
        Vector3 normal = (bInvTrans * plane.Normal).Normalized();

        real_t d = normal.Dot(point);
        return new Plane(normal, d);
    }

    /// <summary>Returns a Plane transformed (multiplied) by the inverse transformation matrix.</summary>
    public static Plane operator *(Plane plane, Transform3D transform)
    {
        Transform3D tInv = transform.AffineInverse();
        Basis bTrans = transform.Basis.Transposed();

        // Transform a single point on the plane.
        Vector3 point = tInv * (plane.Normal * plane.D);

        // Use transpose for correct normals with non-uniform scaling.
        Vector3 normal = (bTrans * plane.Normal).Normalized();

        real_t d = normal.Dot(point);
        return new Plane(normal, d);
    }

    /// <summary>Returns a copy of the given Vector3[] transformed (multiplied) by the transformation matrix.</summary>
    public static Vector3[] operator *(Transform3D transform, Vector3[] array)
    {
        Vector3[] newArray = new Vector3[array.Length];

        for (int i = 0; i < array.Length; i++)
        {
            newArray[i] = transform * array[i];
        }

        return newArray;
    }

    /// <summary>Returns a copy of the given Vector3[] transformed (multiplied) by the inverse transformation matrix, under the assumption that the basis is orthonormal.</summary>
    public static Vector3[] operator *(Vector3[] array, Transform3D transform)
    {
        Vector3[] newArray = new Vector3[array.Length];

        for (int i = 0; i < array.Length; i++)
        {
            newArray[i] = array[i] * transform;
        }

        return newArray;
    }

    /// <summary>Returns <see langword="true"/> if the transforms are exactly equal.</summary>
    public static bool operator ==(Transform3D left, Transform3D right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the transforms are not equal.</summary>
    public static bool operator !=(Transform3D left, Transform3D right)
    {
        return !left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the transform is exactly equal to the given object (<paramref name="obj"/>).</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Transform3D other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the transforms are exactly equal.</summary>
    public readonly bool Equals(Transform3D other)
    {
        return Basis.Equals(other.Basis) && Origin.Equals(other.Origin);
    }

    /// <summary>Returns <see langword="true"/> if this transform and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Transform3D other)
    {
        return Basis.IsEqualApprox(other.Basis) && Origin.IsEqualApprox(other.Origin);
    }

    /// <summary>Serves as the hash function for <see cref="Transform3D"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Basis, Origin);
    }

    /// <summary>Converts this <see cref="Transform3D"/> to a string.</summary>
    public override readonly string ToString() => ToString(null);

    /// <summary>Converts this <see cref="Transform3D"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "[X: " + Basis.X.ToString(format) + ", Y: " + Basis.Y.ToString(format) + ", Z: " + Basis.Z.ToString(format) + ", O: " + Origin.ToString(format) + "]";
    }
}
