// Ported from Godot Engine (MIT license): modules/mono/glue/GodotSharp/GodotSharp/Core/Basis.cs
// and core/math/basis.cpp. Copyright (c) 2014-present Godot Engine contributors,
// Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.

using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>
/// 3x3 matrix used for 3D rotation and scale.
/// Almost always used as an orthogonal basis for a <see cref="Transform3D"/>.
/// The memory holds three rows; <see cref="X"/>, <see cref="Y"/> and <see cref="Z"/> are the columns (the axes).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct Basis : IEquatable<Basis>
{
    // The engine's CMP_EPSILON, so that the special cases are taken where the engine takes them.
    private const real_t CmpEpsilon = (real_t)0.00001;

    // NOTE: X, Y and Z are public-only. Use Column0, Column1 and Column2 internally.

    /// <summary>The basis matrix's X vector (column 0).</summary>
    public Vector3 X
    {
        readonly get => Column0;
        set => Column0 = value;
    }

    /// <summary>The basis matrix's Y vector (column 1).</summary>
    public Vector3 Y
    {
        readonly get => Column1;
        set => Column1 = value;
    }

    /// <summary>The basis matrix's Z vector (column 2).</summary>
    public Vector3 Z
    {
        readonly get => Column2;
        set => Column2 = value;
    }

    /// <summary>Row 0 of the basis matrix. Shows which vectors contribute to the X direction.</summary>
    public Vector3 Row0;

    /// <summary>Row 1 of the basis matrix. Shows which vectors contribute to the Y direction.</summary>
    public Vector3 Row1;

    /// <summary>Row 2 of the basis matrix. Shows which vectors contribute to the Z direction.</summary>
    public Vector3 Row2;

    /// <summary>Column 0 of the basis matrix (the X vector).</summary>
    public Vector3 Column0
    {
        readonly get => new Vector3(Row0.X, Row1.X, Row2.X);
        set
        {
            Row0.X = value.X;
            Row1.X = value.Y;
            Row2.X = value.Z;
        }
    }

    /// <summary>Column 1 of the basis matrix (the Y vector).</summary>
    public Vector3 Column1
    {
        readonly get => new Vector3(Row0.Y, Row1.Y, Row2.Y);
        set
        {
            Row0.Y = value.X;
            Row1.Y = value.Y;
            Row2.Y = value.Z;
        }
    }

    /// <summary>Column 2 of the basis matrix (the Z vector).</summary>
    public Vector3 Column2
    {
        readonly get => new Vector3(Row0.Z, Row1.Z, Row2.Z);
        set
        {
            Row0.Z = value.X;
            Row1.Z = value.Y;
            Row2.Z = value.Z;
        }
    }

    /// <summary>Assuming that the matrix is the combination of a rotation and scaling, returns the scale along each axis.</summary>
    public readonly Vector3 Scale
    {
        get
        {
            real_t detSign = Mathf.Sign(Determinant());
            return detSign * new Vector3
            (
                Column0.Length(),
                Column1.Length(),
                Column2.Length()
            );
        }
    }

    /// <summary>Access whole columns in the form of <see cref="Vector3"/>.</summary>
    public Vector3 this[int column]
    {
        readonly get
        {
            switch (column)
            {
                case 0:
                    return Column0;
                case 1:
                    return Column1;
                case 2:
                    return Column2;
                default:
                    throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
        set
        {
            switch (column)
            {
                case 0:
                    Column0 = value;
                    return;
                case 1:
                    Column1 = value;
                    return;
                case 2:
                    Column2 = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
    }

    /// <summary>Access matrix elements in column-major order.</summary>
    public real_t this[int column, int row]
    {
        readonly get
        {
            return this[column][row];
        }
        set
        {
            Vector3 columnVector = this[column];
            columnVector[row] = value;
            this[column] = columnVector;
        }
    }

    internal void SetQuaternionScale(Quaternion quaternion, Vector3 scale)
    {
        SetDiagonal(scale);
        Rotate(quaternion);
    }

    private void Rotate(Quaternion quaternion)
    {
        this = new Basis(quaternion) * this;
    }

    private void SetDiagonal(Vector3 diagonal)
    {
        Row0 = new Vector3(diagonal.X, 0, 0);
        Row1 = new Vector3(0, diagonal.Y, 0);
        Row2 = new Vector3(0, 0, diagonal.Z);
    }

    /// <summary>A vector perpendicular to <paramref name="vector"/>, as the engine's Vector3::get_any_perpendicular().</summary>
    internal static Vector3 GetAnyPerpendicular(Vector3 vector)
    {
        Vector3 other = (Mathf.Abs(vector.X) <= Mathf.Abs(vector.Y) && Mathf.Abs(vector.X) <= Mathf.Abs(vector.Z))
            ? new Vector3(1, 0, 0)
            : new Vector3(0, 1, 0);
        return vector.Cross(other).Normalized();
    }

    /// <summary>Returns the determinant of the basis matrix.</summary>
    public readonly real_t Determinant()
    {
        real_t cofac00 = (Row1.Y * Row2.Z) - (Row1.Z * Row2.Y);
        real_t cofac10 = (Row1.Z * Row2.X) - (Row1.X * Row2.Z);
        real_t cofac20 = (Row1.X * Row2.Y) - (Row1.Y * Row2.X);

        return (Row0.X * cofac00) + (Row0.Y * cofac10) + (Row0.Z * cofac20);
    }

    /// <summary>Returns this basis's rotation as Euler angles in radians, in the given order (YXZ by default).</summary>
    public readonly Vector3 GetEuler(EulerOrder order = EulerOrder.Yxz)
    {
        real_t HalfPi = Mathf.Pi * (real_t)0.5;
        const real_t One = 1;

        switch (order)
        {
            case EulerOrder.Xyz:
            {
                // Euler angles in XYZ convention.
                // See https://en.wikipedia.org/wiki/Euler_angles#Rotation_matrix
                //
                // rot =  cy*cz          -cy*sz           sy
                //        cz*sx*sy+cx*sz  cx*cz-sx*sy*sz -cy*sx
                //       -cx*cz*sy+sx*sz  cz*sx+cx*sy*sz  cx*cy
                Vector3 euler;
                real_t sy = Row0.Z;
                if (sy < (One - CmpEpsilon))
                {
                    if (sy > -(One - CmpEpsilon))
                    {
                        // Is this a pure Y rotation?
                        if (Row1.X == 0 && Row0.Y == 0 && Row1.Z == 0 && Row2.Y == 0 && Row1.Y == 1)
                        {
                            // Return the simplest form (human friendlier in editor and scripts).
                            euler.X = 0;
                            euler.Y = Mathf.Atan2(Row0.Z, Row0.X);
                            euler.Z = 0;
                        }
                        else
                        {
                            euler.X = Mathf.Atan2(-Row1.Z, Row2.Z);
                            euler.Y = Mathf.Asin(sy);
                            euler.Z = Mathf.Atan2(-Row0.Y, Row0.X);
                        }
                    }
                    else
                    {
                        euler.X = Mathf.Atan2(Row2.Y, Row1.Y);
                        euler.Y = -HalfPi;
                        euler.Z = 0;
                    }
                }
                else
                {
                    euler.X = Mathf.Atan2(Row2.Y, Row1.Y);
                    euler.Y = HalfPi;
                    euler.Z = 0;
                }
                return euler;
            }
            case EulerOrder.Xzy:
            {
                // Euler angles in XZY convention.
                // See https://en.wikipedia.org/wiki/Euler_angles#Rotation_matrix
                //
                // rot =  cz*cy             -sz             cz*sy
                //        sx*sy+cx*cy*sz    cx*cz           cx*sz*sy-cy*sx
                //        cy*sx*sz          cz*sx           cx*cy+sx*sz*sy
                Vector3 euler;
                real_t sz = Row0.Y;
                if (sz < (One - CmpEpsilon))
                {
                    if (sz > -(One - CmpEpsilon))
                    {
                        euler.X = Mathf.Atan2(Row2.Y, Row1.Y);
                        euler.Y = Mathf.Atan2(Row0.Z, Row0.X);
                        euler.Z = Mathf.Asin(-sz);
                    }
                    else
                    {
                        // It's -1.
                        euler.X = -Mathf.Atan2(Row1.Z, Row2.Z);
                        euler.Y = 0;
                        euler.Z = HalfPi;
                    }
                }
                else
                {
                    // It's 1.
                    euler.X = -Mathf.Atan2(Row1.Z, Row2.Z);
                    euler.Y = 0;
                    euler.Z = -HalfPi;
                }
                return euler;
            }
            case EulerOrder.Yxz:
            {
                // Euler angles in YXZ convention.
                // See https://en.wikipedia.org/wiki/Euler_angles#Rotation_matrix
                //
                // rot =  cy*cz+sy*sx*sz    cz*sy*sx-cy*sz        cx*sy
                //        cx*sz             cx*cz                 -sx
                //        cy*sx*sz-cz*sy    cy*cz*sx+sy*sz        cy*cx
                Vector3 euler;
                real_t m12 = Row1.Z;
                if (m12 < (One - CmpEpsilon))
                {
                    if (m12 > -(One - CmpEpsilon))
                    {
                        // Is this a pure X rotation?
                        if (Row1.X == 0 && Row0.Y == 0 && Row0.Z == 0 && Row2.X == 0 && Row0.X == 1)
                        {
                            // Return the simplest form (human friendlier in editor and scripts).
                            euler.X = Mathf.Atan2(-m12, Row1.Y);
                            euler.Y = 0;
                            euler.Z = 0;
                        }
                        else
                        {
                            euler.X = Mathf.Asin(-m12);
                            euler.Y = Mathf.Atan2(Row0.Z, Row2.Z);
                            euler.Z = Mathf.Atan2(Row1.X, Row1.Y);
                        }
                    }
                    else
                    {
                        // m12 == -1
                        euler.X = HalfPi;
                        euler.Y = Mathf.Atan2(Row0.Y, Row0.X);
                        euler.Z = 0;
                    }
                }
                else
                {
                    // m12 == 1
                    euler.X = -HalfPi;
                    euler.Y = -Mathf.Atan2(Row0.Y, Row0.X);
                    euler.Z = 0;
                }
                return euler;
            }
            case EulerOrder.Yzx:
            {
                // Euler angles in YZX convention.
                // See https://en.wikipedia.org/wiki/Euler_angles#Rotation_matrix
                //
                // rot =  cy*cz             sy*sx-cy*cx*sz     cx*sy+cy*sz*sx
                //        sz                cz*cx              -cz*sx
                //        -cz*sy            cy*sx+cx*sy*sz     cy*cx-sy*sz*sx
                Vector3 euler;
                real_t sz = Row1.X;
                if (sz < (One - CmpEpsilon))
                {
                    if (sz > -(One - CmpEpsilon))
                    {
                        euler.X = Mathf.Atan2(-Row1.Z, Row1.Y);
                        euler.Y = Mathf.Atan2(-Row2.X, Row0.X);
                        euler.Z = Mathf.Asin(sz);
                    }
                    else
                    {
                        // It's -1.
                        euler.X = Mathf.Atan2(Row2.Y, Row2.Z);
                        euler.Y = 0;
                        euler.Z = -HalfPi;
                    }
                }
                else
                {
                    // It's 1.
                    euler.X = Mathf.Atan2(Row2.Y, Row2.Z);
                    euler.Y = 0;
                    euler.Z = HalfPi;
                }
                return euler;
            }
            case EulerOrder.Zxy:
            {
                // Euler angles in ZXY convention.
                // See https://en.wikipedia.org/wiki/Euler_angles#Rotation_matrix
                //
                // rot =  cz*cy-sz*sx*sy    -cx*sz                cz*sy+cy*sz*sx
                //        cy*sz+cz*sx*sy    cz*cx                 sz*sy-cz*cy*sx
                //        -cx*sy            sx                    cx*cy
                Vector3 euler;
                real_t sx = Row2.Y;
                if (sx < (One - CmpEpsilon))
                {
                    if (sx > -(One - CmpEpsilon))
                    {
                        euler.X = Mathf.Asin(sx);
                        euler.Y = Mathf.Atan2(-Row2.X, Row2.Z);
                        euler.Z = Mathf.Atan2(-Row0.Y, Row1.Y);
                    }
                    else
                    {
                        // It's -1.
                        euler.X = -HalfPi;
                        euler.Y = Mathf.Atan2(Row0.Z, Row0.X);
                        euler.Z = 0;
                    }
                }
                else
                {
                    // It's 1.
                    euler.X = HalfPi;
                    euler.Y = Mathf.Atan2(Row0.Z, Row0.X);
                    euler.Z = 0;
                }
                return euler;
            }
            case EulerOrder.Zyx:
            {
                // Euler angles in ZYX convention.
                // See https://en.wikipedia.org/wiki/Euler_angles#Rotation_matrix
                //
                // rot =  cz*cy             cz*sy*sx-cx*sz        sz*sx+cz*cx*cy
                //        cy*sz             cz*cx+sz*sy*sx        cx*sz*sy-cz*sx
                //        -sy               cy*sx                 cy*cx
                Vector3 euler;
                real_t sy = Row2.X;
                if (sy < (One - CmpEpsilon))
                {
                    if (sy > -(One - CmpEpsilon))
                    {
                        euler.X = Mathf.Atan2(Row2.Y, Row2.Z);
                        euler.Y = Mathf.Asin(-sy);
                        euler.Z = Mathf.Atan2(Row1.X, Row0.X);
                    }
                    else
                    {
                        // It's -1.
                        euler.X = 0;
                        euler.Y = HalfPi;
                        euler.Z = -Mathf.Atan2(Row0.Y, Row1.Y);
                    }
                }
                else
                {
                    // It's 1.
                    euler.X = 0;
                    euler.Y = -HalfPi;
                    euler.Z = -Mathf.Atan2(Row0.Y, Row1.Y);
                }
                return euler;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(order));
        }
    }

    /// <summary>The quaternion of this basis, which has to be a rotation matrix (no scale).</summary>
    internal readonly Quaternion GetQuaternion()
    {
        real_t trace = Row0.X + Row1.Y + Row2.Z;
        const real_t Half = (real_t)0.5;

        if (trace > 0)
        {
            real_t s = Mathf.Sqrt(trace + 1);
            real_t w = s * Half;
            s = Half / s;
            return new Quaternion(
                (Row2.Y - Row1.Z) * s,
                (Row0.Z - Row2.X) * s,
                (Row1.X - Row0.Y) * s,
                w
            );
        }

        // The largest element of the diagonal, chosen as the engine chooses it.
        if (Row0.X < Row1.Y ? Row1.Y < Row2.Z : Row0.X < Row2.Z)
        {
            real_t s = Mathf.Sqrt(Row2.Z - Row0.X - Row1.Y + 1);
            real_t z = s * Half;
            s = Half / s;
            return new Quaternion(
                (Row0.Z + Row2.X) * s,
                (Row1.Z + Row2.Y) * s,
                z,
                (Row1.X - Row0.Y) * s
            );
        }

        if (Row0.X < Row1.Y)
        {
            real_t s = Mathf.Sqrt(Row1.Y - Row2.Z - Row0.X + 1);
            real_t y = s * Half;
            s = Half / s;
            return new Quaternion(
                (Row0.Y + Row1.X) * s,
                y,
                (Row2.Y + Row1.Z) * s,
                (Row0.Z - Row2.X) * s
            );
        }
        else
        {
            real_t s = Mathf.Sqrt(Row0.X - Row1.Y - Row2.Z + 1);
            real_t x = s * Half;
            s = Half / s;
            return new Quaternion(
                x,
                (Row1.X + Row0.Y) * s,
                (Row2.X + Row0.Z) * s,
                (Row2.Y - Row1.Z) * s
            );
        }
    }

    /// <summary>Returns the basis's rotation in the form of a quaternion (the basis is orthonormalized first).</summary>
    public readonly Quaternion GetRotationQuaternion()
    {
        Basis orthonormalizedBasis = Orthonormalized();
        real_t det = orthonormalizedBasis.Determinant();
        if (det < 0)
        {
            // Ensure that the determinant is 1, such that result is a proper
            // rotation matrix which can be represented by Euler angles.
            orthonormalizedBasis = orthonormalizedBasis.Scaled(-Vector3.One);
        }

        return orthonormalizedBasis.GetQuaternion();
    }

    /// <summary>Returns the inverse of the matrix.</summary>
    public readonly Basis Inverse()
    {
        real_t cofac00 = (Row1.Y * Row2.Z) - (Row1.Z * Row2.Y);
        real_t cofac10 = (Row1.Z * Row2.X) - (Row1.X * Row2.Z);
        real_t cofac20 = (Row1.X * Row2.Y) - (Row1.Y * Row2.X);

        real_t det = (Row0.X * cofac00) + (Row0.Y * cofac10) + (Row0.Z * cofac20);

        if (det == 0)
        {
            throw new InvalidOperationException("Matrix determinant is zero and cannot be inverted.");
        }

        real_t detInv = 1 / det;

        real_t cofac01 = (Row0.Z * Row2.Y) - (Row0.Y * Row2.Z);
        real_t cofac02 = (Row0.Y * Row1.Z) - (Row0.Z * Row1.Y);
        real_t cofac11 = (Row0.X * Row2.Z) - (Row0.Z * Row2.X);
        real_t cofac12 = (Row0.Z * Row1.X) - (Row0.X * Row1.Z);
        real_t cofac21 = (Row0.Y * Row2.X) - (Row0.X * Row2.Y);
        real_t cofac22 = (Row0.X * Row1.Y) - (Row0.Y * Row1.X);

        return new Basis
        (
            cofac00 * detInv, cofac01 * detInv, cofac02 * detInv,
            cofac10 * detInv, cofac11 * detInv, cofac12 * detInv,
            cofac20 * detInv, cofac21 * detInv, cofac22 * detInv
        );
    }

    /// <summary>Returns <see langword="true"/> if all components of this basis are finite.</summary>
    public readonly bool IsFinite()
    {
        return Row0.IsFinite() && Row1.IsFinite() && Row2.IsFinite();
    }

    internal readonly Basis Lerp(Basis to, real_t weight)
    {
        Basis b = this;
        b.Row0 = Row0.Lerp(to.Row0, weight);
        b.Row1 = Row1.Lerp(to.Row1, weight);
        b.Row2 = Row2.Lerp(to.Row2, weight);
        return b;
    }

    /// <summary>
    /// Creates a basis with a rotation such that the forward axis (-Z) points towards <paramref name="target"/>.
    /// With <paramref name="useModelFront"/> the +Z axis points towards it instead.
    /// </summary>
    public static Basis LookingAt(Vector3 target, Vector3? up = null, bool useModelFront = false)
    {
        Vector3 upVector = up ?? Vector3.Up;
#if DEBUG
        if (target.IsZeroApprox())
        {
            throw new ArgumentException("The vector can't be zero.", nameof(target));
        }
        if (upVector.IsZeroApprox())
        {
            throw new ArgumentException("The vector can't be zero.", nameof(up));
        }
#endif
        Vector3 column2 = target.Normalized();
        if (!useModelFront)
        {
            column2 = -column2;
        }
        Vector3 column0 = upVector.Cross(column2);
        if (column0.IsZeroApprox())
        {
            // Target and up vectors are colinear: any axis perpendicular to up, as the engine does.
            column0 = GetAnyPerpendicular(upVector);
        }
        column0 = column0.Normalized();
        Vector3 column1 = column2.Cross(column0);
        return new Basis(column0, column1, column2);
    }

    /// <summary>Creates a basis with a rotation such that the forward axis (-Z) points towards <paramref name="target"/>.</summary>
    public static Basis LookingAt(Vector3 target, Vector3 up)
    {
        return LookingAt(target, up, false);
    }

    /// <summary>Returns the orthonormalized version of the basis matrix (Gram-Schmidt).</summary>
    public readonly Basis Orthonormalized()
    {
        Vector3 column0 = Column0;
        Vector3 column1 = Column1;
        Vector3 column2 = Column2;

        column0 = column0.Normalized();
        column1 = column1 - (column0 * column0.Dot(column1));
        column1 = column1.Normalized();
        column2 = column2 - (column0 * column0.Dot(column2)) - (column1 * column1.Dot(column2));
        column2 = column2.Normalized();

        return new Basis(column0, column1, column2);
    }

    /// <summary>Introduces an additional rotation around the given axis (which must be normalized) by the given angle in radians.</summary>
    public readonly Basis Rotated(Vector3 axis, real_t angle)
    {
        return new Basis(axis, angle) * this;
    }

    /// <summary>Introduces an additional scaling specified by the given 3D scaling factor.</summary>
    public readonly Basis Scaled(Vector3 scale)
    {
        Basis b = this;
        b.Row0 *= scale.X;
        b.Row1 *= scale.Y;
        b.Row2 *= scale.Z;
        return b;
    }

    /// <summary>Scales the basis in its local frame (multiplies the matrix from the right by the scale).</summary>
    public readonly Basis ScaledLocal(Vector3 scale)
    {
        Basis b = this;
        b.Row0 *= scale;
        b.Row1 *= scale;
        b.Row2 *= scale;
        return b;
    }

    /// <summary>Assuming that the matrix is a proper rotation matrix, slerp performs a spherical-linear interpolation with another rotation matrix.</summary>
    public readonly Basis Slerp(Basis target, real_t weight)
    {
        Quaternion from = new Quaternion(this);
        Quaternion to = new Quaternion(target);

        Basis b = new Basis(from.Slerp(to, weight));
        b.Row0 *= Mathf.Lerp(Row0.Length(), target.Row0.Length(), weight);
        b.Row1 *= Mathf.Lerp(Row1.Length(), target.Row1.Length(), weight);
        b.Row2 *= Mathf.Lerp(Row2.Length(), target.Row2.Length(), weight);

        return b;
    }

    /// <summary>Transposed dot product with the X axis of the matrix.</summary>
    public readonly real_t Tdotx(Vector3 with)
    {
        return (Row0.X * with.X) + (Row1.X * with.Y) + (Row2.X * with.Z);
    }

    /// <summary>Transposed dot product with the Y axis of the matrix.</summary>
    public readonly real_t Tdoty(Vector3 with)
    {
        return (Row0.Y * with.X) + (Row1.Y * with.Y) + (Row2.Y * with.Z);
    }

    /// <summary>Transposed dot product with the Z axis of the matrix.</summary>
    public readonly real_t Tdotz(Vector3 with)
    {
        return (Row0.Z * with.X) + (Row1.Z * with.Y) + (Row2.Z * with.Z);
    }

    /// <summary>Returns the transposed version of the basis matrix.</summary>
    public readonly Basis Transposed()
    {
        Basis tr = this;

        tr.Row0.Y = Row1.X;
        tr.Row1.X = Row0.Y;

        tr.Row0.Z = Row2.X;
        tr.Row2.X = Row0.Z;

        tr.Row1.Z = Row2.Y;
        tr.Row2.Y = Row1.Z;

        return tr;
    }

    /// <summary>The identity basis, with no rotation or scaling applied.</summary>
    public static Basis Identity => new Basis(1, 0, 0, 0, 1, 0, 0, 0, 1);

    /// <summary>The basis that will flip something along the X axis when used in a transformation.</summary>
    public static Basis FlipX => new Basis(-1, 0, 0, 0, 1, 0, 0, 0, 1);

    /// <summary>The basis that will flip something along the Y axis when used in a transformation.</summary>
    public static Basis FlipY => new Basis(1, 0, 0, 0, -1, 0, 0, 0, 1);

    /// <summary>The basis that will flip something along the Z axis when used in a transformation.</summary>
    public static Basis FlipZ => new Basis(1, 0, 0, 0, 1, 0, 0, 0, -1);

    /// <summary>Constructs a pure rotation basis matrix from the given quaternion.</summary>
    public Basis(Quaternion quaternion)
    {
        real_t s = 2 / quaternion.LengthSquared();

        real_t xs = quaternion.X * s;
        real_t ys = quaternion.Y * s;
        real_t zs = quaternion.Z * s;
        real_t wx = quaternion.W * xs;
        real_t wy = quaternion.W * ys;
        real_t wz = quaternion.W * zs;
        real_t xx = quaternion.X * xs;
        real_t xy = quaternion.X * ys;
        real_t xz = quaternion.X * zs;
        real_t yy = quaternion.Y * ys;
        real_t yz = quaternion.Y * zs;
        real_t zz = quaternion.Z * zs;

        Row0 = new Vector3(1 - (yy + zz), xy - wz, xz + wy);
        Row1 = new Vector3(xy + wz, 1 - (xx + zz), yz - wx);
        Row2 = new Vector3(xz - wy, yz + wx, 1 - (xx + yy));
    }

    /// <summary>Constructs a pure rotation basis matrix, rotated around the given axis (which must be normalized) by the given angle in radians.</summary>
    public Basis(Vector3 axis, real_t angle)
    {
        real_t axisSqX = axis.X * axis.X;
        real_t axisSqY = axis.Y * axis.Y;
        real_t axisSqZ = axis.Z * axis.Z;
        real_t sin = Mathf.Sin(angle);
        real_t cos = Mathf.Cos(angle);
        real_t t = 1 - cos;

        real_t xyt = axis.X * axis.Y * t;
        real_t zs = axis.Z * sin;
        real_t xzt = axis.X * axis.Z * t;
        real_t ys = axis.Y * sin;
        real_t yzt = axis.Y * axis.Z * t;
        real_t xs = axis.X * sin;

        Row0 = new Vector3(axisSqX + (cos * (1 - axisSqX)), xyt - zs, xzt + ys);
        Row1 = new Vector3(xyt + zs, axisSqY + (cos * (1 - axisSqY)), yzt - xs);
        Row2 = new Vector3(xzt - ys, yzt + xs, axisSqZ + (cos * (1 - axisSqZ)));
    }

    /// <summary>Constructs a basis matrix from 3 axis vectors (matrix columns).</summary>
    public Basis(Vector3 column0, Vector3 column1, Vector3 column2)
    {
        Row0 = new Vector3(column0.X, column1.X, column2.X);
        Row1 = new Vector3(column0.Y, column1.Y, column2.Y);
        Row2 = new Vector3(column0.Z, column1.Z, column2.Z);
    }

    /// <summary>Constructs a basis matrix from 9 numbers, given row by row (xx, yx, zx are the first row).</summary>
    public Basis(real_t xx, real_t yx, real_t zx, real_t xy, real_t yy, real_t zy, real_t xz, real_t yz, real_t zz)
    {
        Row0 = new Vector3(xx, yx, zx);
        Row1 = new Vector3(xy, yy, zy);
        Row2 = new Vector3(xz, yz, zz);
    }

    /// <summary>Constructs a basis matrix from Euler angles in radians, in the given order (YXZ by default).</summary>
    public static Basis FromEuler(Vector3 euler, EulerOrder order = EulerOrder.Yxz)
    {
        real_t sin = Mathf.Sin(euler.X);
        real_t cos = Mathf.Cos(euler.X);
        Basis xmat = new Basis
        (
            1, 0, 0,
            0, cos, -sin,
            0, sin, cos
        );

        sin = Mathf.Sin(euler.Y);
        cos = Mathf.Cos(euler.Y);
        Basis ymat = new Basis
        (
            cos, 0, sin,
            0, 1, 0,
            -sin, 0, cos
        );

        sin = Mathf.Sin(euler.Z);
        cos = Mathf.Cos(euler.Z);
        Basis zmat = new Basis
        (
            cos, -sin, 0,
            sin, cos, 0,
            0, 0, 1
        );

        switch (order)
        {
            case EulerOrder.Xyz:
                return xmat * ymat * zmat;
            case EulerOrder.Xzy:
                return xmat * zmat * ymat;
            case EulerOrder.Yxz:
                return ymat * xmat * zmat;
            case EulerOrder.Yzx:
                return ymat * zmat * xmat;
            case EulerOrder.Zxy:
                return zmat * xmat * ymat;
            case EulerOrder.Zyx:
                return zmat * ymat * xmat;
            default:
                throw new ArgumentOutOfRangeException(nameof(order));
        }
    }

    /// <summary>Constructs a pure scale basis matrix with no rotation or shearing.</summary>
    public static Basis FromScale(Vector3 scale)
    {
        return new Basis(
            scale.X, 0, 0,
            0, scale.Y, 0,
            0, 0, scale.Z
        );
    }

    /// <summary>Composes these two basis matrices by multiplying them together: <paramref name="right"/> is applied first.</summary>
    public static Basis operator *(Basis left, Basis right)
    {
        return new Basis
        (
            right.Tdotx(left.Row0), right.Tdoty(left.Row0), right.Tdotz(left.Row0),
            right.Tdotx(left.Row1), right.Tdoty(left.Row1), right.Tdotz(left.Row1),
            right.Tdotx(left.Row2), right.Tdoty(left.Row2), right.Tdotz(left.Row2)
        );
    }

    /// <summary>Returns a Vector3 transformed (multiplied) by the basis matrix.</summary>
    public static Vector3 operator *(Basis basis, Vector3 vector)
    {
        return new Vector3
        (
            basis.Row0.Dot(vector),
            basis.Row1.Dot(vector),
            basis.Row2.Dot(vector)
        );
    }

    /// <summary>Returns a Vector3 transformed (multiplied) by the transposed basis matrix (the inverse, for a rotation).</summary>
    public static Vector3 operator *(Vector3 vector, Basis basis)
    {
        return new Vector3
        (
            (basis.Row0.X * vector.X) + (basis.Row1.X * vector.Y) + (basis.Row2.X * vector.Z),
            (basis.Row0.Y * vector.X) + (basis.Row1.Y * vector.Y) + (basis.Row2.Y * vector.Z),
            (basis.Row0.Z * vector.X) + (basis.Row1.Z * vector.Y) + (basis.Row2.Z * vector.Z)
        );
    }

    /// <summary>Returns <see langword="true"/> if the basis matrices are exactly equal.</summary>
    public static bool operator ==(Basis left, Basis right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the basis matrices are not equal.</summary>
    public static bool operator !=(Basis left, Basis right)
    {
        return !left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if this basis and <paramref name="obj"/> are exactly equal.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Basis other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the basis matrices are exactly equal.</summary>
    public readonly bool Equals(Basis other)
    {
        return Row0.Equals(other.Row0) && Row1.Equals(other.Row1) && Row2.Equals(other.Row2);
    }

    /// <summary>Returns <see langword="true"/> if this basis and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Basis other)
    {
        return Row0.IsEqualApprox(other.Row0) && Row1.IsEqualApprox(other.Row1) && Row2.IsEqualApprox(other.Row2);
    }

    /// <summary>Serves as the hash function for <see cref="Basis"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Row0, Row1, Row2);
    }

    /// <summary>Converts this <see cref="Basis"/> to a string.</summary>
    public override readonly string ToString() => ToString(null);

    /// <summary>Converts this <see cref="Basis"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "[X: " + X.ToString(format) + ", Y: " + Y.ToString(format) + ", Z: " + Z.ToString(format) + "]";
    }
}
