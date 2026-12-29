// Ported from Godot Engine (MIT license): modules/mono/glue/GodotSharp/GodotSharp/Core/Projection.cs
// and core/math/projection.cpp. Copyright (c) 2014-present Godot Engine contributors,
// Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.
// Inverse() follows the engine, which adapted Mesa's util_invert_mat4x4 (MIT license,
// Copyright 2008 VMware, Inc., authored by Jacques Leroy).

using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>
/// A 4x4 matrix used for 3D projective transformations. It can represent transformations such as
/// translation, rotation, scaling, shearing, and perspective division.
/// It consists of four <see cref="Vector4"/> columns.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct Projection : IEquatable<Projection>
{
    /// <summary>Enumerated index values for the planes.</summary>
    public enum Planes
    {
        /// <summary>The projection's near plane.</summary>
        Near,

        /// <summary>The projection's far plane.</summary>
        Far,

        /// <summary>The projection's left plane.</summary>
        Left,

        /// <summary>The projection's top plane.</summary>
        Top,

        /// <summary>The projection's right plane.</summary>
        Right,

        /// <summary>The projection's bottom plane.</summary>
        Bottom,
    }

    /// <summary>The projection's X column. Also accessible by using the index position <c>[0]</c>.</summary>
    public Vector4 X;

    /// <summary>The projection's Y column. Also accessible by using the index position <c>[1]</c>.</summary>
    public Vector4 Y;

    /// <summary>The projection's Z column. Also accessible by using the index position <c>[2]</c>.</summary>
    public Vector4 Z;

    /// <summary>The projection's W column. Also accessible by using the index position <c>[3]</c>.</summary>
    public Vector4 W;

    /// <summary>Access whole columns in the form of <see cref="Vector4"/>.</summary>
    public Vector4 this[int column]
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
                    return Z;
                case 3:
                    return W;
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
                    Z = value;
                    return;
                case 3:
                    W = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
    }

    /// <summary>Access single values.</summary>
    public real_t this[int column, int row]
    {
        readonly get
        {
            switch (column)
            {
                case 0:
                    return X[row];
                case 1:
                    return Y[row];
                case 2:
                    return Z[row];
                case 3:
                    return W[row];
                default:
                    throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
        set
        {
            switch (column)
            {
                case 0:
                    X[row] = value;
                    return;
                case 1:
                    Y[row] = value;
                    return;
                case 2:
                    Z[row] = value;
                    return;
                case 3:
                    W[row] = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
    }

    /// <summary>
    /// Creates a new <see cref="Projection"/> that projects positions from a depth range of
    /// <c>-1</c> to <c>1</c> to one that ranges from <c>0</c> to <c>1</c>, and flips the projected
    /// positions vertically, according to <paramref name="flipY"/>.
    /// </summary>
    public static Projection CreateDepthCorrection(bool flipY)
    {
        // The engine builds this matrix for a reversed depth (its "reverse z" default), which is
        // why Z.Z is negative.
        return new Projection(
            new Vector4(1, 0, 0, 0),
            new Vector4(0, flipY ? -1 : 1, 0, 0),
            new Vector4(0, 0, (real_t)(-0.5), 0),
            new Vector4(0, 0, (real_t)0.5, 1)
        );
    }

    /// <summary>Creates a new <see cref="Projection"/> that scales a given projection to fit around a given <see cref="Aabb"/> in projection space.</summary>
    public static Projection CreateFitAabb(Aabb aabb)
    {
        Vector3 min = aabb.Position;
        Vector3 max = aabb.Position + aabb.Size;

        return new Projection(
            new Vector4(2 / (max.X - min.X), 0, 0, 0),
            new Vector4(0, 2 / (max.Y - min.Y), 0, 0),
            new Vector4(0, 0, 2 / (max.Z - min.Z), 0),
            new Vector4(-(max.X + min.X) / (max.X - min.X), -(max.Y + min.Y) / (max.Y - min.Y), -(max.Z + min.Z) / (max.Z - min.Z), 1)
        );
    }

    /// <summary>
    /// Creates a new <see cref="Projection"/> for projecting positions onto a head-mounted display.
    /// <paramref name="eye"/> is 1 for the left eye and 2 for the right eye.
    /// </summary>
    public static Projection CreateForHmd(int eye, real_t aspect, real_t intraocularDist, real_t displayWidth, real_t displayToLens, real_t oversample, real_t zNear, real_t zFar)
    {
        real_t f1 = (intraocularDist * (real_t)0.5) / displayToLens;
        real_t f2 = ((displayWidth - intraocularDist) * (real_t)0.5) / displayToLens;
        real_t f3 = (displayWidth / 4) / displayToLens;

        real_t add = ((f1 + f2) * (oversample - 1)) / 2;
        f1 += add;
        f2 += add;
        f3 *= oversample;

        f3 /= aspect;

        switch (eye)
        {
            case 1:
                return CreateFrustum(-f2 * zNear, f1 * zNear, -f3 * zNear, f3 * zNear, zNear, zFar);
            case 2:
                return CreateFrustum(-f1 * zNear, f2 * zNear, -f3 * zNear, f3 * zNear, zNear, zFar);
            default:
                // "Mono" does not apply here: the engine leaves the identity.
                return Identity;
        }
    }

    /// <summary>Creates a new <see cref="Projection"/> that projects positions in a frustum with the given clipping planes.</summary>
    public static Projection CreateFrustum(real_t left, real_t right, real_t bottom, real_t top, real_t depthNear, real_t depthFar)
    {
        if (right <= left)
        {
            throw new ArgumentException("right is less or equal to left.");
        }
        if (top <= bottom)
        {
            throw new ArgumentException("top is less or equal to bottom.");
        }
        if (depthFar <= depthNear)
        {
            throw new ArgumentException("far is less or equal to near.");
        }

        real_t x = 2 * depthNear / (right - left);
        real_t y = 2 * depthNear / (top - bottom);

        real_t a = (right + left) / (right - left);
        real_t b = (top + bottom) / (top - bottom);
        real_t c = -(depthFar + depthNear) / (depthFar - depthNear);
        real_t d = -2 * depthFar * depthNear / (depthFar - depthNear);

        return new Projection(
            new Vector4(x, 0, 0, 0),
            new Vector4(0, y, 0, 0),
            new Vector4(a, b, c, -1),
            new Vector4(0, 0, d, 0)
        );
    }

    /// <summary>
    /// Creates a new <see cref="Projection"/> that projects positions in a frustum with the given size,
    /// X:Y aspect ratio, offset, and clipping planes. <paramref name="flipFov"/> determines whether the
    /// projection's field of view is flipped over its diagonal.
    /// </summary>
    public static Projection CreateFrustumAspect(real_t size, real_t aspect, Vector2 offset, real_t depthNear, real_t depthFar, bool flipFov)
    {
        if (!flipFov)
        {
            size *= aspect;
        }
        return CreateFrustum((-size / 2) + offset.X, (+size / 2) + offset.X, (-size / aspect / 2) + offset.Y, (+size / aspect / 2) + offset.Y, depthNear, depthFar);
    }

    /// <summary>Creates a new <see cref="Projection"/> that projects positions into the given <see cref="Rect2"/>.</summary>
    public static Projection CreateLightAtlasRect(Rect2 rect)
    {
        return new Projection(
            new Vector4(rect.Size.X, 0, 0, 0),
            new Vector4(0, rect.Size.Y, 0, 0),
            new Vector4(0, 0, 1, 0),
            new Vector4(rect.Position.X, rect.Position.Y, 0, 1)
        );
    }

    /// <summary>Creates a new <see cref="Projection"/> that projects positions using an orthogonal projection with the given clipping planes.</summary>
    public static Projection CreateOrthogonal(real_t left, real_t right, real_t bottom, real_t top, real_t zNear, real_t zFar)
    {
        Projection proj = Identity;
        proj.X.X = 2 / (right - left);
        proj.W.X = -((right + left) / (right - left));
        proj.Y.Y = 2 / (top - bottom);
        proj.W.Y = -((top + bottom) / (top - bottom));
        proj.Z.Z = -2 / (zFar - zNear);
        proj.W.Z = -((zFar + zNear) / (zFar - zNear));
        proj.W.W = 1;
        return proj;
    }

    /// <summary>
    /// Creates a new <see cref="Projection"/> that projects positions using an orthogonal projection with
    /// the given size, X:Y aspect ratio, and clipping planes. <paramref name="flipFov"/> determines whether
    /// the projection's field of view is flipped over its diagonal.
    /// </summary>
    public static Projection CreateOrthogonalAspect(real_t size, real_t aspect, real_t zNear, real_t zFar, bool flipFov)
    {
        if (!flipFov)
        {
            size *= aspect;
        }
        return CreateOrthogonal(-size / 2, +size / 2, -size / aspect / 2, +size / aspect / 2, zNear, zFar);
    }

    /// <summary>
    /// Creates a new <see cref="Projection"/> that projects positions using a perspective projection with
    /// the given Y-axis field of view (in degrees), X:Y aspect ratio, and clipping planes.
    /// <paramref name="flipFov"/> determines whether the projection's field of view is flipped over its diagonal.
    /// </summary>
    public static Projection CreatePerspective(real_t fovyDegrees, real_t aspect, real_t zNear, real_t zFar, bool flipFov)
    {
        if (flipFov)
        {
            fovyDegrees = GetFovy(fovyDegrees, 1 / aspect);
        }
        real_t radians = Mathf.DegToRad(fovyDegrees / 2);
        real_t deltaZ = zFar - zNear;
        real_t sine = Mathf.Sin(radians);

        if ((deltaZ == 0) || (sine == 0) || (aspect == 0))
        {
            // The engine leaves the identity here.
            return Identity;
        }

        real_t cotangent = Mathf.Cos(radians) / sine;

        Projection proj = Identity;

        proj.X.X = cotangent / aspect;
        proj.Y.Y = cotangent;
        proj.Z.Z = -(zFar + zNear) / deltaZ;
        proj.Z.W = -1;
        proj.W.Z = -2 * zNear * zFar / deltaZ;
        proj.W.W = 0;

        return proj;
    }

    /// <summary>
    /// Creates a new <see cref="Projection"/> that projects positions using a perspective projection with
    /// the given Y-axis field of view (in degrees), X:Y aspect ratio, and clipping distances, adjusted for
    /// use with a head-mounted display: <paramref name="eye"/> is 1 for the left eye and 2 for the right eye.
    /// </summary>
    public static Projection CreatePerspectiveHmd(real_t fovyDegrees, real_t aspect, real_t zNear, real_t zFar, bool flipFov, int eye, real_t intraocularDist, real_t convergenceDist)
    {
        if (flipFov)
        {
            fovyDegrees = GetFovy(fovyDegrees, 1 / aspect);
        }

        real_t ymax = zNear * Mathf.Tan(Mathf.DegToRad(fovyDegrees / 2));
        real_t xmax = ymax * aspect;
        real_t frustumshift = (intraocularDist / 2) * zNear / convergenceDist;
        real_t left;
        real_t right;
        real_t modeltranslation;
        switch (eye)
        {
            case 1:
                left = -xmax + frustumshift;
                right = xmax + frustumshift;
                modeltranslation = intraocularDist / 2;
                break;
            case 2:
                left = -xmax - frustumshift;
                right = xmax - frustumshift;
                modeltranslation = -intraocularDist / 2;
                break;
            default:
                left = -xmax;
                right = xmax;
                modeltranslation = 0;
                break;
        }
        Projection proj = CreateFrustum(left, right, -ymax, ymax, zNear, zFar);
        Projection cm = Identity;
        cm.W.X = modeltranslation;
        return proj * cm;
    }

    /// <summary>Returns a scalar value that is the signed factor by which areas are scaled by this matrix.</summary>
    public readonly real_t Determinant()
    {
        return (X.W * Y.Z * Z.Y * W.X) - (X.Z * Y.W * Z.Y * W.X) -
               (X.W * Y.Y * Z.Z * W.X) + (X.Y * Y.W * Z.Z * W.X) +
               (X.Z * Y.Y * Z.W * W.X) - (X.Y * Y.Z * Z.W * W.X) -
               (X.W * Y.Z * Z.X * W.Y) + (X.Z * Y.W * Z.X * W.Y) +
               (X.W * Y.X * Z.Z * W.Y) - (X.X * Y.W * Z.Z * W.Y) -
               (X.Z * Y.X * Z.W * W.Y) + (X.X * Y.Z * Z.W * W.Y) +
               (X.W * Y.Y * Z.X * W.Z) - (X.Y * Y.W * Z.X * W.Z) -
               (X.W * Y.X * Z.Y * W.Z) + (X.X * Y.W * Z.Y * W.Z) +
               (X.Y * Y.X * Z.W * W.Z) - (X.X * Y.Y * Z.W * W.Z) -
               (X.Z * Y.Y * Z.X * W.W) + (X.Y * Y.Z * Z.X * W.W) +
               (X.Z * Y.X * Z.Y * W.W) - (X.X * Y.Z * Z.Y * W.W) -
               (X.Y * Y.X * Z.Z * W.W) + (X.X * Y.Y * Z.Z * W.W);
    }

    /// <summary>Returns the X:Y aspect ratio of this <see cref="Projection"/>'s viewport.</summary>
    public readonly real_t GetAspect()
    {
        // NOTE: This assumes a rectangular projection plane, i.e. that:
        // - the matrix is a projection across z-axis (i.e. is invertible and X.Y, X.W, Y.X and Y.W == 0)
        // - the projection plane is rectangular (i.e. X.Z and Y.Z == 0 if Z.W != 0)
        return Y.Y / X.X;
    }

    /// <summary>Returns the horizontal field of view of the projection (in degrees).</summary>
    public readonly real_t GetFov()
    {
        // NOTE: This assumes a rectangular projection plane (see GetAspect).
        if (Z.X == 0)
        {
            return Mathf.RadToDeg(2 * Mathf.Atan2(1, X.X));
        }
        else
        {
            // The frustum is asymmetrical so we need to calculate the left and right angles separately.
            real_t right = Mathf.Atan2(Z.X + 1, X.X);
            real_t left = Mathf.Atan2(Z.X - 1, X.X);
            return Mathf.RadToDeg(right - left);
        }
    }

    /// <summary>Returns the vertical field of view of the projection (in degrees) associated with the given horizontal field of view (in degrees) and aspect ratio.</summary>
    public static real_t GetFovy(real_t fovx, real_t aspect)
    {
        return Mathf.RadToDeg(Mathf.Atan(aspect * Mathf.Tan(Mathf.DegToRad(fovx) * (real_t)0.5)) * 2);
    }

    /// <summary>Returns the factor by which the visible level of detail is scaled by this <see cref="Projection"/>.</summary>
    public readonly real_t GetLodMultiplier()
    {
        // NOTE: This assumes a rectangular projection plane (see GetAspect).
        return 2 / X.X;
    }

    /// <summary>Returns the number of pixels with the given pixel width displayed per meter, after this <see cref="Projection"/> is applied.</summary>
    public readonly int GetPixelsPerMeter(int forPixelWidth)
    {
        // NOTE: This assumes a rectangular projection plane (see GetAspect).
        real_t width = 2 * ((-GetZNear() * Z.W) + W.W) / X.X;
        return (int)(forPixelWidth / width);
    }

    /// <summary>Returns the clipping plane of this <see cref="Projection"/> whose index is given by <paramref name="plane"/>.</summary>
    public readonly Plane GetProjectionPlane(Planes plane)
    {
        Plane newPlane;
        switch (plane)
        {
            case Planes.Near:
                newPlane = new Plane(X.W + X.Z, Y.W + Y.Z, Z.W + Z.Z, W.W + W.Z);
                break;
            case Planes.Far:
                newPlane = new Plane(X.W - X.Z, Y.W - Y.Z, Z.W - Z.Z, W.W - W.Z);
                break;
            case Planes.Left:
                newPlane = new Plane(X.W + X.X, Y.W + Y.X, Z.W + Z.X, W.W + W.X);
                break;
            case Planes.Top:
                newPlane = new Plane(X.W - X.Y, Y.W - Y.Y, Z.W - Z.Y, W.W - W.Y);
                break;
            case Planes.Right:
                newPlane = new Plane(X.W - X.X, Y.W - Y.X, Z.W - Z.X, W.W - W.X);
                break;
            case Planes.Bottom:
                newPlane = new Plane(X.W + X.Y, Y.W + Y.Y, Z.W + Z.Y, W.W + W.Y);
                break;
            default:
                return new Plane(0, 0, 0, 0);
        }
        newPlane.Normal = -newPlane.Normal;
        return newPlane.Normalized();
    }

    /// <summary>Returns the dimensions of the far clipping plane of the projection, divided by two.</summary>
    public readonly Vector2 GetFarPlaneHalfExtents()
    {
        // NOTE: This assumes a symmetrical frustum (see GetViewportHalfExtents).
        real_t w = (-GetZFar() * Z.W) + W.W;
        return new Vector2(w / X.X, w / Y.Y);
    }

    /// <summary>Returns the dimensions of the viewport plane that this <see cref="Projection"/> projects positions onto, divided by two.</summary>
    public readonly Vector2 GetViewportHalfExtents()
    {
        // NOTE: This assumes a symmetrical frustum, i.e. that:
        // - the matrix is a projection across z-axis (i.e. is invertible and X.Y, X.W, Y.X and Y.W == 0)
        // - the projection plane is rectangular (i.e. X.Z and Y.Z == 0 if Z.W != 0)
        // - there is no offset / skew (i.e. Z.X == Z.Y == 0)
        real_t w = (-GetZNear() * Z.W) + W.W;
        return new Vector2(w / X.X, w / Y.Y);
    }

    /// <summary>Returns the distance for this <see cref="Projection"/> beyond which positions are clipped.</summary>
    public readonly real_t GetZFar()
    {
        // NOTE: This assumes z-facing near and far planes, i.e. that:
        // - the matrix is a projection across z-axis (i.e. is invertible and X.Y, X.W, Y.X and Y.W == 0)
        // - near and far planes are z-facing (i.e. X.Z and Y.Z == 0)
        return (W.W - W.Z) / (Z.W - Z.Z);
    }

    /// <summary>Returns the distance for this <see cref="Projection"/> before which positions are clipped.</summary>
    public readonly real_t GetZNear()
    {
        // NOTE: This assumes z-facing near and far planes (see GetZFar).
        return (W.W + W.Z) / (Z.W + Z.Z);
    }

    /// <summary>Returns a copy of this <see cref="Projection"/> with the signs of the values of the Y column flipped.</summary>
    public readonly Projection FlippedY()
    {
        Projection proj = this;
        proj.Y = -proj.Y;
        return proj;
    }

    /// <summary>Returns a <see cref="Projection"/> with the near clipping distance adjusted to be <paramref name="newZNear"/>.</summary>
    public readonly Projection PerspectiveZNearAdjusted(real_t newZNear)
    {
        Projection proj = this;
        real_t zFar = GetZFar();
        real_t zNear = newZNear;
        real_t deltaZ = zFar - zNear;
        proj.Z.Z = -(zFar + zNear) / deltaZ;
        proj.W.Z = -2 * zNear * zFar / deltaZ;
        return proj;
    }

    /// <summary>Returns a <see cref="Projection"/> with the X and Y values from the given <see cref="Vector2"/> added to the first and second values of the final column respectively.</summary>
    public readonly Projection JitterOffseted(Vector2 offset)
    {
        Projection proj = this;
        proj.W.X += offset.X;
        proj.W.Y += offset.Y;
        return proj;
    }

    // One row of the matrix next to the same row of the identity, for Inverse().
    private struct AugmentedRow
    {
        public real_t C0, C1, C2, C3, C4, C5, C6, C7;

        public AugmentedRow(real_t c0, real_t c1, real_t c2, real_t c3, real_t c4, real_t c5, real_t c6, real_t c7)
        {
            C0 = c0;
            C1 = c1;
            C2 = c2;
            C3 = c3;
            C4 = c4;
            C5 = c5;
            C6 = c6;
            C7 = c7;
        }
    }

    /// <summary>
    /// Returns a <see cref="Projection"/> that performs the inverse of this <see cref="Projection"/>'s
    /// projective transformation, or <see cref="Zero"/> if the matrix cannot be inverted.
    /// </summary>
    public readonly Projection Inverse()
    {
        // Gauss-Jordan elimination with partial pivoting, as the engine does it.
        AugmentedRow r0 = new AugmentedRow(X.X, Y.X, Z.X, W.X, 1, 0, 0, 0);
        AugmentedRow r1 = new AugmentedRow(X.Y, Y.Y, Z.Y, W.Y, 0, 1, 0, 0);
        AugmentedRow r2 = new AugmentedRow(X.Z, Y.Z, Z.Z, W.Z, 0, 0, 1, 0);
        AugmentedRow r3 = new AugmentedRow(X.W, Y.W, Z.W, W.W, 0, 0, 0, 1);
        AugmentedRow swap;
        real_t m0, m1, m2, m3, s;

        // Choose pivot - or die.
        if (Mathf.Abs(r3.C0) > Mathf.Abs(r2.C0))
        {
            swap = r3;
            r3 = r2;
            r2 = swap;
        }
        if (Mathf.Abs(r2.C0) > Mathf.Abs(r1.C0))
        {
            swap = r2;
            r2 = r1;
            r1 = swap;
        }
        if (Mathf.Abs(r1.C0) > Mathf.Abs(r0.C0))
        {
            swap = r1;
            r1 = r0;
            r0 = swap;
        }
        if (r0.C0 == 0)
        {
            return Zero;
        }

        // Eliminate first variable.
        m1 = r1.C0 / r0.C0;
        m2 = r2.C0 / r0.C0;
        m3 = r3.C0 / r0.C0;
        s = r0.C1;
        r1.C1 -= m1 * s;
        r2.C1 -= m2 * s;
        r3.C1 -= m3 * s;
        s = r0.C2;
        r1.C2 -= m1 * s;
        r2.C2 -= m2 * s;
        r3.C2 -= m3 * s;
        s = r0.C3;
        r1.C3 -= m1 * s;
        r2.C3 -= m2 * s;
        r3.C3 -= m3 * s;
        s = r0.C4;
        if (s != 0)
        {
            r1.C4 -= m1 * s;
            r2.C4 -= m2 * s;
            r3.C4 -= m3 * s;
        }
        s = r0.C5;
        if (s != 0)
        {
            r1.C5 -= m1 * s;
            r2.C5 -= m2 * s;
            r3.C5 -= m3 * s;
        }
        s = r0.C6;
        if (s != 0)
        {
            r1.C6 -= m1 * s;
            r2.C6 -= m2 * s;
            r3.C6 -= m3 * s;
        }
        s = r0.C7;
        if (s != 0)
        {
            r1.C7 -= m1 * s;
            r2.C7 -= m2 * s;
            r3.C7 -= m3 * s;
        }

        // Choose pivot - or die.
        if (Mathf.Abs(r3.C1) > Mathf.Abs(r2.C1))
        {
            swap = r3;
            r3 = r2;
            r2 = swap;
        }
        if (Mathf.Abs(r2.C1) > Mathf.Abs(r1.C1))
        {
            swap = r2;
            r2 = r1;
            r1 = swap;
        }
        if (r1.C1 == 0)
        {
            return Zero;
        }

        // Eliminate second variable.
        m2 = r2.C1 / r1.C1;
        m3 = r3.C1 / r1.C1;
        r2.C2 -= m2 * r1.C2;
        r3.C2 -= m3 * r1.C2;
        r2.C3 -= m2 * r1.C3;
        r3.C3 -= m3 * r1.C3;
        s = r1.C4;
        if (s != 0)
        {
            r2.C4 -= m2 * s;
            r3.C4 -= m3 * s;
        }
        s = r1.C5;
        if (s != 0)
        {
            r2.C5 -= m2 * s;
            r3.C5 -= m3 * s;
        }
        s = r1.C6;
        if (s != 0)
        {
            r2.C6 -= m2 * s;
            r3.C6 -= m3 * s;
        }
        s = r1.C7;
        if (s != 0)
        {
            r2.C7 -= m2 * s;
            r3.C7 -= m3 * s;
        }

        // Choose pivot - or die.
        if (Mathf.Abs(r3.C2) > Mathf.Abs(r2.C2))
        {
            swap = r3;
            r3 = r2;
            r2 = swap;
        }
        if (r2.C2 == 0)
        {
            return Zero;
        }

        // Eliminate third variable.
        m3 = r3.C2 / r2.C2;
        r3.C3 -= m3 * r2.C3;
        r3.C4 -= m3 * r2.C4;
        r3.C5 -= m3 * r2.C5;
        r3.C6 -= m3 * r2.C6;
        r3.C7 -= m3 * r2.C7;

        // Last check.
        if (r3.C3 == 0)
        {
            return Zero;
        }

        // Now back substitute row 3.
        s = 1 / r3.C3;
        r3.C4 *= s;
        r3.C5 *= s;
        r3.C6 *= s;
        r3.C7 *= s;

        // Now back substitute row 2.
        m2 = r2.C3;
        s = 1 / r2.C2;
        r2.C4 = s * (r2.C4 - (r3.C4 * m2));
        r2.C5 = s * (r2.C5 - (r3.C5 * m2));
        r2.C6 = s * (r2.C6 - (r3.C6 * m2));
        r2.C7 = s * (r2.C7 - (r3.C7 * m2));
        m1 = r1.C3;
        r1.C4 -= r3.C4 * m1;
        r1.C5 -= r3.C5 * m1;
        r1.C6 -= r3.C6 * m1;
        r1.C7 -= r3.C7 * m1;
        m0 = r0.C3;
        r0.C4 -= r3.C4 * m0;
        r0.C5 -= r3.C5 * m0;
        r0.C6 -= r3.C6 * m0;
        r0.C7 -= r3.C7 * m0;

        // Now back substitute row 1.
        m1 = r1.C2;
        s = 1 / r1.C1;
        r1.C4 = s * (r1.C4 - (r2.C4 * m1));
        r1.C5 = s * (r1.C5 - (r2.C5 * m1));
        r1.C6 = s * (r1.C6 - (r2.C6 * m1));
        r1.C7 = s * (r1.C7 - (r2.C7 * m1));
        m0 = r0.C2;
        r0.C4 -= r2.C4 * m0;
        r0.C5 -= r2.C5 * m0;
        r0.C6 -= r2.C6 * m0;
        r0.C7 -= r2.C7 * m0;

        // Now back substitute row 0.
        m0 = r0.C1;
        s = 1 / r0.C0;
        r0.C4 = s * (r0.C4 - (r1.C4 * m0));
        r0.C5 = s * (r0.C5 - (r1.C5 * m0));
        r0.C6 = s * (r0.C6 - (r1.C6 * m0));
        r0.C7 = s * (r0.C7 - (r1.C7 * m0));

        return new Projection(
            new Vector4(r0.C4, r1.C4, r2.C4, r3.C4),
            new Vector4(r0.C5, r1.C5, r2.C5, r3.C5),
            new Vector4(r0.C6, r1.C6, r2.C6, r3.C6),
            new Vector4(r0.C7, r1.C7, r2.C7, r3.C7)
        );
    }

    /// <summary>Returns <see langword="true"/> if this <see cref="Projection"/> performs an orthogonal projection.</summary>
    public readonly bool IsOrthogonal()
    {
        // NOTE: This assumes that the matrix is a projection across z-axis
        // i.e. is invertible and X.Y, X.W, Y.X and Y.W == 0
        return Z.W == 0;
    }

    /// <summary>Zero projection, a projection with all components set to <c>0</c>.</summary>
    public static Projection Zero => new Projection(
        new Vector4(0, 0, 0, 0),
        new Vector4(0, 0, 0, 0),
        new Vector4(0, 0, 0, 0),
        new Vector4(0, 0, 0, 0)
    );

    /// <summary>Identity projection, a projection with no transformation.</summary>
    public static Projection Identity => new Projection(
        new Vector4(1, 0, 0, 0),
        new Vector4(0, 1, 0, 0),
        new Vector4(0, 0, 1, 0),
        new Vector4(0, 0, 0, 1)
    );

    /// <summary>Constructs a projection from 4 vectors (matrix columns).</summary>
    public Projection(Vector4 x, Vector4 y, Vector4 z, Vector4 w)
    {
        X = x;
        Y = y;
        Z = z;
        W = w;
    }

    /// <summary>Constructs a projection from 16 scalars, given column by column.</summary>
    public Projection(real_t xx, real_t xy, real_t xz, real_t xw, real_t yx, real_t yy, real_t yz, real_t yw, real_t zx, real_t zy, real_t zz, real_t zw, real_t wx, real_t wy, real_t wz, real_t ww)
    {
        X = new Vector4(xx, xy, xz, xw);
        Y = new Vector4(yx, yy, yz, yw);
        Z = new Vector4(zx, zy, zz, zw);
        W = new Vector4(wx, wy, wz, ww);
    }

    /// <summary>Constructs a new projection from the given <see cref="Transform3D"/>.</summary>
    public Projection(Transform3D transform)
    {
        X = new Vector4(transform.Basis.Row0.X, transform.Basis.Row1.X, transform.Basis.Row2.X, 0);
        Y = new Vector4(transform.Basis.Row0.Y, transform.Basis.Row1.Y, transform.Basis.Row2.Y, 0);
        Z = new Vector4(transform.Basis.Row0.Z, transform.Basis.Row1.Z, transform.Basis.Row2.Z, 0);
        W = new Vector4(transform.Origin.X, transform.Origin.Y, transform.Origin.Z, 1);
    }

    /// <summary>Composes these two projections by multiplying them together: <paramref name="right"/> is applied first.</summary>
    public static Projection operator *(Projection left, Projection right)
    {
        return new Projection(
            new Vector4(
                (left.X.X * right.X.X) + (left.Y.X * right.X.Y) + (left.Z.X * right.X.Z) + (left.W.X * right.X.W),
                (left.X.Y * right.X.X) + (left.Y.Y * right.X.Y) + (left.Z.Y * right.X.Z) + (left.W.Y * right.X.W),
                (left.X.Z * right.X.X) + (left.Y.Z * right.X.Y) + (left.Z.Z * right.X.Z) + (left.W.Z * right.X.W),
                (left.X.W * right.X.X) + (left.Y.W * right.X.Y) + (left.Z.W * right.X.Z) + (left.W.W * right.X.W)
            ), new Vector4(
                (left.X.X * right.Y.X) + (left.Y.X * right.Y.Y) + (left.Z.X * right.Y.Z) + (left.W.X * right.Y.W),
                (left.X.Y * right.Y.X) + (left.Y.Y * right.Y.Y) + (left.Z.Y * right.Y.Z) + (left.W.Y * right.Y.W),
                (left.X.Z * right.Y.X) + (left.Y.Z * right.Y.Y) + (left.Z.Z * right.Y.Z) + (left.W.Z * right.Y.W),
                (left.X.W * right.Y.X) + (left.Y.W * right.Y.Y) + (left.Z.W * right.Y.Z) + (left.W.W * right.Y.W)
            ), new Vector4(
                (left.X.X * right.Z.X) + (left.Y.X * right.Z.Y) + (left.Z.X * right.Z.Z) + (left.W.X * right.Z.W),
                (left.X.Y * right.Z.X) + (left.Y.Y * right.Z.Y) + (left.Z.Y * right.Z.Z) + (left.W.Y * right.Z.W),
                (left.X.Z * right.Z.X) + (left.Y.Z * right.Z.Y) + (left.Z.Z * right.Z.Z) + (left.W.Z * right.Z.W),
                (left.X.W * right.Z.X) + (left.Y.W * right.Z.Y) + (left.Z.W * right.Z.Z) + (left.W.W * right.Z.W)
            ), new Vector4(
                (left.X.X * right.W.X) + (left.Y.X * right.W.Y) + (left.Z.X * right.W.Z) + (left.W.X * right.W.W),
                (left.X.Y * right.W.X) + (left.Y.Y * right.W.Y) + (left.Z.Y * right.W.Z) + (left.W.Y * right.W.W),
                (left.X.Z * right.W.X) + (left.Y.Z * right.W.Y) + (left.Z.Z * right.W.Z) + (left.W.Z * right.W.W),
                (left.X.W * right.W.X) + (left.Y.W * right.W.Y) + (left.Z.W * right.W.Z) + (left.W.W * right.W.W)
            )
        );
    }

    /// <summary>Returns a Vector4 transformed (multiplied) by the projection.</summary>
    public static Vector4 operator *(Projection proj, Vector4 vector)
    {
        return new Vector4(
            (proj.X.X * vector.X) + (proj.Y.X * vector.Y) + (proj.Z.X * vector.Z) + (proj.W.X * vector.W),
            (proj.X.Y * vector.X) + (proj.Y.Y * vector.Y) + (proj.Z.Y * vector.Z) + (proj.W.Y * vector.W),
            (proj.X.Z * vector.X) + (proj.Y.Z * vector.Y) + (proj.Z.Z * vector.Z) + (proj.W.Z * vector.W),
            (proj.X.W * vector.X) + (proj.Y.W * vector.Y) + (proj.Z.W * vector.Z) + (proj.W.W * vector.W)
        );
    }

    /// <summary>Returns a Vector4 transformed (multiplied) by the transpose of the projection.</summary>
    public static Vector4 operator *(Vector4 vector, Projection proj)
    {
        return new Vector4(
            (proj.X.X * vector.X) + (proj.X.Y * vector.Y) + (proj.X.Z * vector.Z) + (proj.X.W * vector.W),
            (proj.Y.X * vector.X) + (proj.Y.Y * vector.Y) + (proj.Y.Z * vector.Z) + (proj.Y.W * vector.W),
            (proj.Z.X * vector.X) + (proj.Z.Y * vector.Y) + (proj.Z.Z * vector.Z) + (proj.Z.W * vector.W),
            (proj.W.X * vector.X) + (proj.W.Y * vector.Y) + (proj.W.Z * vector.Z) + (proj.W.W * vector.W)
        );
    }

    /// <summary>Returns a Vector3 transformed (multiplied) by the projection, with the perspective division applied.</summary>
    public static Vector3 operator *(Projection proj, Vector3 vector)
    {
        Vector3 ret = new Vector3(
            (proj.X.X * vector.X) + (proj.Y.X * vector.Y) + (proj.Z.X * vector.Z) + proj.W.X,
            (proj.X.Y * vector.X) + (proj.Y.Y * vector.Y) + (proj.Z.Y * vector.Z) + proj.W.Y,
            (proj.X.Z * vector.X) + (proj.Y.Z * vector.Y) + (proj.Z.Z * vector.Z) + proj.W.Z
        );
        return ret / ((proj.X.W * vector.X) + (proj.Y.W * vector.Y) + (proj.Z.W * vector.Z) + proj.W.W);
    }

    /// <summary>Returns <see langword="true"/> if the projections are exactly equal.</summary>
    public static bool operator ==(Projection left, Projection right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the projections are not equal.</summary>
    public static bool operator !=(Projection left, Projection right)
    {
        return !left.Equals(right);
    }

    /// <summary>Constructs a new <see cref="Transform3D"/> from the <see cref="Projection"/>, without its last row.</summary>
    public static explicit operator Transform3D(Projection proj)
    {
        return new Transform3D(
            new Basis(
                new Vector3(proj.X.X, proj.X.Y, proj.X.Z),
                new Vector3(proj.Y.X, proj.Y.Y, proj.Y.Z),
                new Vector3(proj.Z.X, proj.Z.Y, proj.Z.Z)
            ),
            new Vector3(proj.W.X, proj.W.Y, proj.W.Z)
        );
    }

    /// <summary>Returns <see langword="true"/> if the projection is exactly equal to the given object (<paramref name="obj"/>).</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Projection other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the projections are exactly equal.</summary>
    public readonly bool Equals(Projection other)
    {
        return X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z) && W.Equals(other.W);
    }

    /// <summary>Serves as the hash function for <see cref="Projection"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y, Z, W);
    }

    /// <summary>Converts this <see cref="Projection"/> to a string.</summary>
    public override readonly string ToString() => ToString(null);

    /// <summary>Converts this <see cref="Projection"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return ColumnToString(X, format) + ColumnToString(Y, format) + ColumnToString(Z, format) + ColumnToString(W, format);
    }

    private static string ColumnToString(Vector4 column, string? format)
    {
        return column.X.ToString(format, CultureInfo.InvariantCulture) +
            ", " + column.Y.ToString(format, CultureInfo.InvariantCulture) +
            ", " + column.Z.ToString(format, CultureInfo.InvariantCulture) +
            ", " + column.W.ToString(format, CultureInfo.InvariantCulture) + "\n";
    }
}
