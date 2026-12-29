// A plane in Hessian normal form with the public API of Godot's C# Plane (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>Plane represents a normalized plane equation. "Over" or "above" the plane is the side the normal points to.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Plane : IEquatable<Plane>
{
    /// <summary>The normal of the plane, which must be a unit vector.</summary>
    public Vector3 Normal;

    /// <summary>The distance from the origin to the plane, in the direction of <see cref="Normal"/>.</summary>
    public real_t D;

    /// <summary>The X component of the plane's normal vector.</summary>
    public real_t X
    {
        readonly get
        {
            return Normal.X;
        }
        set
        {
            Normal.X = value;
        }
    }

    /// <summary>The Y component of the plane's normal vector.</summary>
    public real_t Y
    {
        readonly get
        {
            return Normal.Y;
        }
        set
        {
            Normal.Y = value;
        }
    }

    /// <summary>The Z component of the plane's normal vector.</summary>
    public real_t Z
    {
        readonly get
        {
            return Normal.Z;
        }
        set
        {
            Normal.Z = value;
        }
    }

    /// <summary>Returns the shortest distance from this plane to <paramref name="point"/> (negative if the point is under the plane).</summary>
    public readonly real_t DistanceTo(Vector3 point)
    {
        return Normal.Dot(point) - D;
    }

    /// <summary>Returns the center of the plane, the point on the plane closest to the origin.</summary>
    public readonly Vector3 GetCenter()
    {
        return Normal * D;
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="point"/> is inside the plane, within <paramref name="tolerance"/>.</summary>
    public readonly bool HasPoint(Vector3 point, real_t tolerance = Mathf.Epsilon)
    {
        real_t dist = Normal.Dot(point) - D;
        return Mathf.Abs(dist) <= tolerance;
    }

    /// <summary>Returns the intersection point of the three planes, or <see langword="null"/> if there is none.</summary>
    public readonly Vector3? Intersect3(Plane b, Plane c)
    {
        real_t denom = Normal.Cross(b.Normal).Dot(c.Normal);

        if (Mathf.IsZeroApprox(denom))
        {
            return null;
        }

        Vector3 result = (b.Normal.Cross(c.Normal) * D) +
                         (c.Normal.Cross(Normal) * b.D) +
                         (Normal.Cross(b.Normal) * c.D);

        return result / denom;
    }

    /// <summary>Returns the intersection point of a ray (position <paramref name="from"/>, direction <paramref name="dir"/>) with this plane, or <see langword="null"/> if there is none.</summary>
    public readonly Vector3? IntersectsRay(Vector3 from, Vector3 dir)
    {
        real_t den = Normal.Dot(dir);

        if (Mathf.IsZeroApprox(den))
        {
            return null;
        }

        real_t dist = (Normal.Dot(from) - D) / den;

        // This is a ray, before the emitting pos (from) does not exist
        if (dist > Mathf.Epsilon)
        {
            return null;
        }

        return from - (dir * dist);
    }

    /// <summary>Returns the intersection point of the segment from <paramref name="begin"/> to <paramref name="end"/> with this plane, or <see langword="null"/> if there is none.</summary>
    public readonly Vector3? IntersectsSegment(Vector3 begin, Vector3 end)
    {
        Vector3 segment = begin - end;
        real_t den = Normal.Dot(segment);

        if (Mathf.IsZeroApprox(den))
        {
            return null;
        }

        real_t dist = (Normal.Dot(begin) - D) / den;

        // Only allow dist to be in the range of 0 to 1, with tolerance.
        if (dist < -Mathf.Epsilon || dist > 1.0f + Mathf.Epsilon)
        {
            return null;
        }

        return begin - (segment * dist);
    }

    /// <summary>Returns <see langword="true"/> if this plane is finite, by calling <see cref="Mathf.IsFinite(real_t)"/> on each component.</summary>
    public readonly bool IsFinite()
    {
        return Normal.IsFinite() && Mathf.IsFinite(D);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="point"/> is located above the plane.</summary>
    public readonly bool IsPointOver(Vector3 point)
    {
        return Normal.Dot(point) > D;
    }

    /// <summary>Returns the plane scaled to unit length.</summary>
    public readonly Plane Normalized()
    {
        real_t len = Normal.Length();

        if (len == 0)
        {
            return new Plane(0, 0, 0, 0);
        }

        return new Plane(Normal / len, D / len);
    }

    /// <summary>Returns the orthogonal projection of <paramref name="point"/> into the plane.</summary>
    public readonly Vector3 Project(Vector3 point)
    {
        return point - (Normal * DistanceTo(point));
    }

    // Constants
    private static readonly Plane _planeYZ = new Plane(1, 0, 0, 0);
    private static readonly Plane _planeXZ = new Plane(0, 1, 0, 0);
    private static readonly Plane _planeXY = new Plane(0, 0, 1, 0);

    /// <summary>A plane that extends in the Y and Z axes (normal vector points +X).</summary>
    public static Plane PlaneYZ { get { return _planeYZ; } }

    /// <summary>A plane that extends in the X and Z axes (normal vector points +Y).</summary>
    public static Plane PlaneXZ { get { return _planeXZ; } }

    /// <summary>A plane that extends in the X and Y axes (normal vector points +Z).</summary>
    public static Plane PlaneXY { get { return _planeXY; } }

    /// <summary>Constructs a <see cref="Plane"/> from four values: the normal (a, b, c) and the distance from the origin <paramref name="d"/>.</summary>
    public Plane(real_t a, real_t b, real_t c, real_t d)
    {
        Normal = new Vector3(a, b, c);
        D = d;
    }

    /// <summary>Constructs a <see cref="Plane"/> from a <paramref name="normal"/> vector. The plane will intersect the origin.</summary>
    public Plane(Vector3 normal)
    {
        Normal = normal;
        D = 0;
    }

    /// <summary>Constructs a <see cref="Plane"/> from a <paramref name="normal"/> vector and the plane's distance to the origin <paramref name="d"/>.</summary>
    public Plane(Vector3 normal, real_t d)
    {
        Normal = normal;
        D = d;
    }

    /// <summary>Constructs a <see cref="Plane"/> from a <paramref name="normal"/> vector and a <paramref name="point"/> on the plane.</summary>
    public Plane(Vector3 normal, Vector3 point)
    {
        Normal = normal;
        D = normal.Dot(point);
    }

    /// <summary>Constructs a <see cref="Plane"/> from the three points, given in clockwise order.</summary>
    public Plane(Vector3 v1, Vector3 v2, Vector3 v3)
    {
        Normal = (v1 - v3).Cross(v1 - v2);
        Normal.Normalize();
        D = Normal.Dot(v1);
    }

    /// <summary>Returns the plane unchanged.</summary>
    public static Plane operator +(Plane plane)
    {
        return plane;
    }

    /// <summary>Returns the negated plane: the same plane with the normal pointing the other way.</summary>
    public static Plane operator -(Plane plane)
    {
        return new Plane(-plane.Normal, -plane.D);
    }

    /// <summary>Returns <see langword="true"/> if the planes are exactly equal.</summary>
    public static bool operator ==(Plane left, Plane right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the planes are not exactly equal.</summary>
    public static bool operator !=(Plane left, Plane right)
    {
        return !left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Plane"/> exactly equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Plane other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the planes are exactly equal.</summary>
    public readonly bool Equals(Plane other)
    {
        return Normal == other.Normal && D == other.D;
    }

    /// <summary>Returns <see langword="true"/> if this plane and <paramref name="other"/> are approximately equal.</summary>
    public readonly bool IsEqualApprox(Plane other)
    {
        return Normal.IsEqualApprox(other.Normal) && Mathf.IsEqualApprox(D, other.D);
    }

    /// <summary>Serves as the hash function for <see cref="Plane"/>.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Normal, D);
    }

    /// <summary>Converts this <see cref="Plane"/> to a string.</summary>
    public override readonly string ToString()
    {
        return Normal.ToString() + ", " + D.ToString();
    }

    /// <summary>Converts this <see cref="Plane"/> to a string with the given <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return Normal.ToString(format) + ", " + D.ToString(format);
    }
}
