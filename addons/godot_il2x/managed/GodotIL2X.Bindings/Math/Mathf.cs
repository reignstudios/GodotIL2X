// Math functions with the public API of Godot's C# Mathf (ported from Godot Engine, MIT license).
using System;
using System.Runtime.CompilerServices;

namespace Godot;

/// <summary>Constants and functions for scalar math, in <see langword="float"/> and <see langword="double"/>.</summary>
public static partial class Mathf
{
    /// <summary>The circle constant, the circumference of the unit circle in radians (2 * Pi).</summary>
    public const real_t Tau = (real_t)6.2831853071795864769252867666;

    /// <summary>The ratio of a circle's circumference to its diameter.</summary>
    public const real_t Pi = (real_t)3.1415926535897932384626433833;

    /// <summary>Positive infinity.</summary>
    public const real_t Inf = real_t.PositiveInfinity;

    /// <summary>Not a number.</summary>
    public const real_t NaN = real_t.NaN;

    /// <summary>The natural number e.</summary>
    public const real_t E = (real_t)2.7182818284590452353602874714;

    /// <summary>The square root of 2.</summary>
    public const real_t Sqrt2 = (real_t)1.4142135623730950488016887242;

    private const float EpsilonF = 1e-06f;
    private const double EpsilonD = 1e-14;

    /// <summary>The tolerance of the approximate comparisons; it depends on the precision of <c>real_t</c>.</summary>
    public const real_t Epsilon = sizeof(real_t) == sizeof(double) ? (real_t)EpsilonD : (real_t)EpsilonF;

    private const float TauF = 6.2831853071795864769252867666f;
    private const double TauD = 6.2831853071795864769252867666;
    private const float PiF = 3.1415926535897932384626433833f;
    private const double PiD = 3.1415926535897932384626433833;

    /// <summary>Returns the absolute value of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Abs(int s)
    {
        return s < 0 ? -s : s;
    }

    /// <summary>Returns the absolute value of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Abs(float s)
    {
        return MathF.Abs(s);
    }

    /// <summary>Returns the absolute value of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Abs(double s)
    {
        return Math.Abs(s);
    }

    /// <summary>Returns the arc cosine of <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Acos(float s)
    {
        return MathF.Acos(s);
    }

    /// <summary>Returns the arc cosine of <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Acos(double s)
    {
        return Math.Acos(s);
    }

    /// <summary>Returns the hyperbolic arc cosine of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Acosh(float s)
    {
        return MathF.Acosh(s);
    }

    /// <summary>Returns the hyperbolic arc cosine of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Acosh(double s)
    {
        return Math.Acosh(s);
    }

    /// <summary>Returns the difference between two angles in radians, in the range [-Pi, +Pi].</summary>
    public static float AngleDifference(float from, float to)
    {
        float difference = (to - from) % TauF;
        return ((2.0f * difference) % TauF) - difference;
    }

    /// <summary>Returns the difference between two angles in radians, in the range [-Pi, +Pi].</summary>
    public static double AngleDifference(double from, double to)
    {
        double difference = (to - from) % TauD;
        return ((2.0 * difference) % TauD) - difference;
    }

    /// <summary>Returns the arc sine of <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Asin(float s)
    {
        return MathF.Asin(s);
    }

    /// <summary>Returns the arc sine of <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Asin(double s)
    {
        return Math.Asin(s);
    }

    /// <summary>Returns the hyperbolic arc sine of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Asinh(float s)
    {
        return MathF.Asinh(s);
    }

    /// <summary>Returns the hyperbolic arc sine of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Asinh(double s)
    {
        return Math.Asinh(s);
    }

    /// <summary>Returns the arc tangent of <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Atan(float s)
    {
        return MathF.Atan(s);
    }

    /// <summary>Returns the arc tangent of <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Atan(double s)
    {
        return Math.Atan(s);
    }

    /// <summary>Returns the arc tangent of <c>y / x</c> in radians, using the signs of both to find the quadrant.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Atan2(float y, float x)
    {
        return MathF.Atan2(y, x);
    }

    /// <summary>Returns the arc tangent of <c>y / x</c> in radians, using the signs of both to find the quadrant.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Atan2(double y, double x)
    {
        return Math.Atan2(y, x);
    }

    /// <summary>Returns the hyperbolic arc tangent of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Atanh(float s)
    {
        return MathF.Atanh(s);
    }

    /// <summary>Returns the hyperbolic arc tangent of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Atanh(double s)
    {
        return Math.Atanh(s);
    }

    /// <summary>Returns the derivative at <paramref name="t"/> of the cubic Bezier curve given by the four points.</summary>
    public static float BezierDerivative(float start, float control1, float control2, float end, float t)
    {
        float omt = 1.0f - t;
        float omt2 = omt * omt;
        float t2 = t * t;

        return (control1 - start) * 3.0f * omt2 + (control2 - control1) * 6.0f * omt * t + (end - control2) * 3.0f * t2;
    }

    /// <summary>Returns the derivative at <paramref name="t"/> of the cubic Bezier curve given by the four points.</summary>
    public static double BezierDerivative(double start, double control1, double control2, double end, double t)
    {
        double omt = 1.0 - t;
        double omt2 = omt * omt;
        double t2 = t * t;

        return (control1 - start) * 3.0 * omt2 + (control2 - control1) * 6.0 * omt * t + (end - control2) * 3.0 * t2;
    }

    /// <summary>Returns the point at <paramref name="t"/> on the cubic Bezier curve given by the four points.</summary>
    public static float BezierInterpolate(float start, float control1, float control2, float end, float t)
    {
        float omt = 1.0f - t;
        float omt2 = omt * omt;
        float omt3 = omt2 * omt;
        float t2 = t * t;
        float t3 = t2 * t;

        return start * omt3 + control1 * omt2 * t * 3.0f + control2 * omt * t2 * 3.0f + end * t3;
    }

    /// <summary>Returns the point at <paramref name="t"/> on the cubic Bezier curve given by the four points.</summary>
    public static double BezierInterpolate(double start, double control1, double control2, double end, double t)
    {
        double omt = 1.0 - t;
        double omt2 = omt * omt;
        double omt3 = omt2 * omt;
        double t2 = t * t;
        double t3 = t2 * t;

        return start * omt3 + control1 * omt2 * t * 3.0 + control2 * omt * t2 * 3.0 + end * t3;
    }

    /// <summary>Rounds <paramref name="s"/> upward (towards positive infinity).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Ceil(float s)
    {
        return MathF.Ceiling(s);
    }

    /// <summary>Rounds <paramref name="s"/> upward (towards positive infinity).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Ceil(double s)
    {
        return Math.Ceiling(s);
    }

    /// <summary>Rounds <paramref name="s"/> upward and returns it as an <see langword="int"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int CeilToInt(float s)
    {
        return (int)MathF.Ceiling(s);
    }

    /// <summary>Rounds <paramref name="s"/> upward and returns it as an <see langword="int"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int CeilToInt(double s)
    {
        return (int)Math.Ceiling(s);
    }

    /// <summary>Clamps <paramref name="value"/> between <paramref name="min"/> and <paramref name="max"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Clamp(int value, int min, int max)
    {
        return value < min ? min : (value > max ? max : value);
    }

    /// <summary>Clamps <paramref name="value"/> between <paramref name="min"/> and <paramref name="max"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Clamp(float value, float min, float max)
    {
        return value < min ? min : (value > max ? max : value);
    }

    /// <summary>Clamps <paramref name="value"/> between <paramref name="min"/> and <paramref name="max"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Clamp(double value, double min, double max)
    {
        return value < min ? min : (value > max ? max : value);
    }

    /// <summary>Returns the cosine of the angle <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Cos(float s)
    {
        return MathF.Cos(s);
    }

    /// <summary>Returns the cosine of the angle <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Cos(double s)
    {
        return Math.Cos(s);
    }

    /// <summary>Returns the hyperbolic cosine of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Cosh(float s)
    {
        return MathF.Cosh(s);
    }

    /// <summary>Returns the hyperbolic cosine of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Cosh(double s)
    {
        return Math.Cosh(s);
    }

    /// <summary>Cubic interpolation between two values, with a value before and a value after them.</summary>
    public static float CubicInterpolate(float from, float to, float pre, float post, float weight)
    {
        return 0.5f *
            ((from * 2.0f) +
                (-pre + to) * weight +
                (2.0f * pre - 5.0f * from + 4.0f * to - post) * (weight * weight) +
                (-pre + 3.0f * from - 3.0f * to + post) * (weight * weight * weight));
    }

    /// <summary>Cubic interpolation between two values, with a value before and a value after them.</summary>
    public static double CubicInterpolate(double from, double to, double pre, double post, double weight)
    {
        return 0.5 *
            ((from * 2.0) +
                (-pre + to) * weight +
                (2.0 * pre - 5.0 * from + 4.0 * to - post) * (weight * weight) +
                (-pre + 3.0 * from - 3.0 * to + post) * (weight * weight * weight));
    }

    /// <summary>Cubic interpolation between two angles in radians, taking the shortest way.</summary>
    public static float CubicInterpolateAngle(float from, float to, float pre, float post, float weight)
    {
        float fromRot = from % TauF;

        float preDiff = (pre - fromRot) % TauF;
        float preRot = fromRot + (2.0f * preDiff) % TauF - preDiff;

        float toDiff = (to - fromRot) % TauF;
        float toRot = fromRot + (2.0f * toDiff) % TauF - toDiff;

        float postDiff = (post - toRot) % TauF;
        float postRot = toRot + (2.0f * postDiff) % TauF - postDiff;

        return CubicInterpolate(fromRot, toRot, preRot, postRot, weight);
    }

    /// <summary>Cubic interpolation between two angles in radians, taking the shortest way.</summary>
    public static double CubicInterpolateAngle(double from, double to, double pre, double post, double weight)
    {
        double fromRot = from % TauD;

        double preDiff = (pre - fromRot) % TauD;
        double preRot = fromRot + (2.0 * preDiff) % TauD - preDiff;

        double toDiff = (to - fromRot) % TauD;
        double toRot = fromRot + (2.0 * toDiff) % TauD - toDiff;

        double postDiff = (post - toRot) % TauD;
        double postRot = toRot + (2.0 * postDiff) % TauD - postDiff;

        return CubicInterpolate(fromRot, toRot, preRot, postRot, weight);
    }

    /// <summary>Like <see cref="CubicInterpolateAngle(float, float, float, float, float)"/>, with time values for a smoother result.</summary>
    public static float CubicInterpolateAngleInTime(float from, float to, float pre, float post, float weight, float toT, float preT, float postT)
    {
        float fromRot = from % TauF;

        float preDiff = (pre - fromRot) % TauF;
        float preRot = fromRot + (2.0f * preDiff) % TauF - preDiff;

        float toDiff = (to - fromRot) % TauF;
        float toRot = fromRot + (2.0f * toDiff) % TauF - toDiff;

        float postDiff = (post - toRot) % TauF;
        float postRot = toRot + (2.0f * postDiff) % TauF - postDiff;

        return CubicInterpolateInTime(fromRot, toRot, preRot, postRot, weight, toT, preT, postT);
    }

    /// <summary>Like <see cref="CubicInterpolateAngle(double, double, double, double, double)"/>, with time values for a smoother result.</summary>
    public static double CubicInterpolateAngleInTime(double from, double to, double pre, double post, double weight, double toT, double preT, double postT)
    {
        double fromRot = from % TauD;

        double preDiff = (pre - fromRot) % TauD;
        double preRot = fromRot + (2.0 * preDiff) % TauD - preDiff;

        double toDiff = (to - fromRot) % TauD;
        double toRot = fromRot + (2.0 * toDiff) % TauD - toDiff;

        double postDiff = (post - toRot) % TauD;
        double postRot = toRot + (2.0 * postDiff) % TauD - postDiff;

        return CubicInterpolateInTime(fromRot, toRot, preRot, postRot, weight, toT, preT, postT);
    }

    /// <summary>Cubic interpolation between two values with time values (Barry-Goldman method).</summary>
    public static float CubicInterpolateInTime(float from, float to, float pre, float post, float weight, float toT, float preT, float postT)
    {
        float t = Lerp(0.0f, toT, weight);
        float a1 = Lerp(pre, from, preT == 0 ? 0.0f : (t - preT) / -preT);
        float a2 = Lerp(from, to, toT == 0 ? 0.5f : t / toT);
        float a3 = Lerp(to, post, postT - toT == 0 ? 1.0f : (t - toT) / (postT - toT));
        float b1 = Lerp(a1, a2, toT - preT == 0 ? 0.0f : (t - preT) / (toT - preT));
        float b2 = Lerp(a2, a3, postT == 0 ? 1.0f : t / postT);
        return Lerp(b1, b2, toT == 0 ? 0.5f : t / toT);
    }

    /// <summary>Cubic interpolation between two values with time values (Barry-Goldman method).</summary>
    public static double CubicInterpolateInTime(double from, double to, double pre, double post, double weight, double toT, double preT, double postT)
    {
        double t = Lerp(0.0, toT, weight);
        double a1 = Lerp(pre, from, preT == 0 ? 0.0 : (t - preT) / -preT);
        double a2 = Lerp(from, to, toT == 0 ? 0.5 : t / toT);
        double a3 = Lerp(to, post, postT - toT == 0 ? 1.0 : (t - toT) / (postT - toT));
        double b1 = Lerp(a1, a2, toT - preT == 0 ? 0.0 : (t - preT) / (toT - preT));
        double b2 = Lerp(a2, a3, postT == 0 ? 1.0 : t / postT);
        return Lerp(b1, b2, toT == 0 ? 0.5 : t / toT);
    }

    /// <summary>Converts decibels to linear energy (audio).</summary>
    public static float DbToLinear(float db)
    {
        return MathF.Exp(db * 0.11512925464970228420089957273422f);
    }

    /// <summary>Converts decibels to linear energy (audio).</summary>
    public static double DbToLinear(double db)
    {
        return Math.Exp(db * 0.11512925464970228420089957273422);
    }

    /// <summary>Returns the number of decimal places of <paramref name="s"/>, read with 15 significant digits.</summary>
    public static int DecimalCount(double s)
    {
        // Godot's C# converts to System.Decimal and reads its scale. This follows that conversion step by
        // step without the type: the value is rounded to a 15 digit integer times a power of ten (halfway
        // cases to even), then the trailing zeros are taken off.
        double abs = Math.Abs(s);
        if (double.IsNaN(abs) || double.IsInfinity(abs) || abs == 0.0)
        {
            return 0;
        }

        // The binary exponent: 2^(exponent - 1) <= abs < 2^exponent.
        int exponent = 0;
        double powerOfTwo = 1.0;
        if (abs >= 1.0)
        {
            while (powerOfTwo <= abs)
            {
                powerOfTwo *= 2.0;
                exponent++;
                if (exponent > 96)
                {
                    return 0; // Too large for System.Decimal, and a whole number in any case.
                }
            }
        }
        else
        {
            while (powerOfTwo * 0.5 > abs)
            {
                powerOfTwo *= 0.5;
                exponent--;
                if (exponent < -94)
                {
                    return 0; // Too small for System.Decimal, which makes it zero.
                }
            }
        }

        // 19728 / 65536 is log10(2).
        int power = 14 - ((exponent * 19728) >> 16);
        double scaled = abs;
        if (power >= 0)
        {
            if (power > 28)
            {
                power = 28;
            }
            scaled *= PowerOfTen(power);
        }
        else if (power != -1 || scaled >= 1e15)
        {
            scaled /= PowerOfTen(-power);
        }
        else
        {
            power = 0;
        }

        if (scaled < 1e14 && power < 28)
        {
            scaled *= 10.0;
            power++;
        }

        // scaled is below 1e15 here.
        long mantissa = (long)scaled;
        double rest = scaled - mantissa;
        if (rest > 0.5 || (rest == 0.5 && (mantissa & 1) != 0))
        {
            mantissa++;
        }

        if (mantissa == 0 || power <= 0)
        {
            return 0;
        }

        int removable = power > 14 ? 14 : power;
        while (removable > 0 && mantissa % 10 == 0)
        {
            mantissa /= 10;
            power--;
            removable--;
        }
        return power;
    }

    // 10 to the power of 0 to 28, each the nearest double.
    private static double PowerOfTen(int power)
    {
        switch (power)
        {
            case 0: return 1e0;
            case 1: return 1e1;
            case 2: return 1e2;
            case 3: return 1e3;
            case 4: return 1e4;
            case 5: return 1e5;
            case 6: return 1e6;
            case 7: return 1e7;
            case 8: return 1e8;
            case 9: return 1e9;
            case 10: return 1e10;
            case 11: return 1e11;
            case 12: return 1e12;
            case 13: return 1e13;
            case 14: return 1e14;
            case 15: return 1e15;
            case 16: return 1e16;
            case 17: return 1e17;
            case 18: return 1e18;
            case 19: return 1e19;
            case 20: return 1e20;
            case 21: return 1e21;
            case 22: return 1e22;
            case 23: return 1e23;
            case 24: return 1e24;
            case 25: return 1e25;
            case 26: return 1e26;
            case 27: return 1e27;
            default: return 1e28;
        }
    }

    /// <summary>Converts an angle in degrees to radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float DegToRad(float deg)
    {
        return deg * (PiF / 180.0f);
    }

    /// <summary>Converts an angle in degrees to radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double DegToRad(double deg)
    {
        return deg * (PiD / 180.0);
    }

    /// <summary>Easing function, based on an exponent: 0 is constant, 1 linear, 0 to 1 ease-in, above 1 ease-out, negative in-out.</summary>
    public static float Ease(float s, float curve)
    {
        if (s < 0.0f)
        {
            s = 0.0f;
        }
        else if (s > 1.0f)
        {
            s = 1.0f;
        }

        if (curve > 0.0f)
        {
            if (curve < 1.0f)
            {
                return 1.0f - MathF.Pow(1.0f - s, 1.0f / curve);
            }

            return MathF.Pow(s, curve);
        }

        if (curve < 0.0f)
        {
            if (s < 0.5f)
            {
                return MathF.Pow(s * 2.0f, -curve) * 0.5f;
            }

            return ((1.0f - MathF.Pow(1.0f - ((s - 0.5f) * 2.0f), -curve)) * 0.5f) + 0.5f;
        }

        return 0.0f;
    }

    /// <summary>Easing function, based on an exponent: 0 is constant, 1 linear, 0 to 1 ease-in, above 1 ease-out, negative in-out.</summary>
    public static double Ease(double s, double curve)
    {
        if (s < 0.0)
        {
            s = 0.0;
        }
        else if (s > 1.0)
        {
            s = 1.0;
        }

        if (curve > 0.0)
        {
            if (curve < 1.0)
            {
                return 1.0 - Math.Pow(1.0 - s, 1.0 / curve);
            }

            return Math.Pow(s, curve);
        }

        if (curve < 0.0)
        {
            if (s < 0.5)
            {
                return Math.Pow(s * 2.0, -curve) * 0.5;
            }

            return ((1.0 - Math.Pow(1.0 - ((s - 0.5) * 2.0), -curve)) * 0.5) + 0.5;
        }

        return 0.0;
    }

    /// <summary>Returns e raised to the power of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Exp(float s)
    {
        return MathF.Exp(s);
    }

    /// <summary>Returns e raised to the power of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Exp(double s)
    {
        return Math.Exp(s);
    }

    /// <summary>Rounds <paramref name="s"/> downward (towards negative infinity).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Floor(float s)
    {
        return MathF.Floor(s);
    }

    /// <summary>Rounds <paramref name="s"/> downward (towards negative infinity).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Floor(double s)
    {
        return Math.Floor(s);
    }

    /// <summary>Rounds <paramref name="s"/> downward and returns it as an <see langword="int"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int FloorToInt(float s)
    {
        return (int)MathF.Floor(s);
    }

    /// <summary>Rounds <paramref name="s"/> downward and returns it as an <see langword="int"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int FloorToInt(double s)
    {
        return (int)Math.Floor(s);
    }

    /// <summary>Returns where <paramref name="weight"/> lies between <paramref name="from"/> (0) and <paramref name="to"/> (1).</summary>
    public static float InverseLerp(float from, float to, float weight)
    {
        return (weight - from) / (to - from);
    }

    /// <summary>Returns where <paramref name="weight"/> lies between <paramref name="from"/> (0) and <paramref name="to"/> (1).</summary>
    public static double InverseLerp(double from, double to, double weight)
    {
        return (weight - from) / (to - from);
    }

    /// <summary>Returns <see langword="true"/> if the two values are approximately equal.</summary>
    public static bool IsEqualApprox(float a, float b)
    {
        // Check for exact equality first, required to handle "infinity" values.
        if (a == b)
        {
            return true;
        }
        // Then check for approximate equality.
        float tolerance = EpsilonF * MathF.Abs(a);
        if (tolerance < EpsilonF)
        {
            tolerance = EpsilonF;
        }
        return MathF.Abs(a - b) < tolerance;
    }

    /// <summary>Returns <see langword="true"/> if the two values are approximately equal.</summary>
    public static bool IsEqualApprox(double a, double b)
    {
        // Check for exact equality first, required to handle "infinity" values.
        if (a == b)
        {
            return true;
        }
        // Then check for approximate equality.
        double tolerance = EpsilonD * Math.Abs(a);
        if (tolerance < EpsilonD)
        {
            tolerance = EpsilonD;
        }
        return Math.Abs(a - b) < tolerance;
    }

    /// <summary>Returns <see langword="true"/> if the two values differ by less than <paramref name="tolerance"/>.</summary>
    public static bool IsEqualApprox(float a, float b, float tolerance)
    {
        // Check for exact equality first, required to handle "infinity" values.
        if (a == b)
        {
            return true;
        }
        // Then check for approximate equality.
        return MathF.Abs(a - b) < tolerance;
    }

    /// <summary>Returns <see langword="true"/> if the two values differ by less than <paramref name="tolerance"/>.</summary>
    public static bool IsEqualApprox(double a, double b, double tolerance)
    {
        // Check for exact equality first, required to handle "infinity" values.
        if (a == b)
        {
            return true;
        }
        // Then check for approximate equality.
        return Math.Abs(a - b) < tolerance;
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="s"/> is neither infinite nor NaN.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFinite(float s)
    {
        return !float.IsNaN(s) && !float.IsInfinity(s);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="s"/> is neither infinite nor NaN.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFinite(double s)
    {
        return !double.IsNaN(s) && !double.IsInfinity(s);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="s"/> is positive or negative infinity.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsInf(float s)
    {
        return float.IsInfinity(s);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="s"/> is positive or negative infinity.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsInf(double s)
    {
        return double.IsInfinity(s);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="s"/> is not a number.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNaN(float s)
    {
        return float.IsNaN(s);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="s"/> is not a number.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNaN(double s)
    {
        return double.IsNaN(s);
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="s"/> is approximately zero.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZeroApprox(float s)
    {
        return MathF.Abs(s) < EpsilonF;
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="s"/> is approximately zero.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZeroApprox(double s)
    {
        return Math.Abs(s) < EpsilonD;
    }

    /// <summary>Linear interpolation between two values by <paramref name="weight"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Lerp(float from, float to, float weight)
    {
        return from + ((to - from) * weight);
    }

    /// <summary>Linear interpolation between two values by <paramref name="weight"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Lerp(double from, double to, double weight)
    {
        return from + ((to - from) * weight);
    }

    /// <summary>Linear interpolation between two angles in radians, taking the shortest way.</summary>
    public static float LerpAngle(float from, float to, float weight)
    {
        return from + AngleDifference(from, to) * weight;
    }

    /// <summary>Linear interpolation between two angles in radians, taking the shortest way.</summary>
    public static double LerpAngle(double from, double to, double weight)
    {
        return from + AngleDifference(from, to) * weight;
    }

    /// <summary>Converts linear energy to decibels (audio).</summary>
    public static float LinearToDb(float linear)
    {
        return MathF.Log(linear) * 8.6858896380650365530225783783321f;
    }

    /// <summary>Converts linear energy to decibels (audio).</summary>
    public static double LinearToDb(double linear)
    {
        return Math.Log(linear) * 8.6858896380650365530225783783321;
    }

    /// <summary>Returns the natural logarithm of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Log(float s)
    {
        return MathF.Log(s);
    }

    /// <summary>Returns the natural logarithm of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Log(double s)
    {
        return Math.Log(s);
    }

    /// <summary>Returns the base 2 logarithm of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Log2(float s)
    {
        return MathF.Log(s) * 1.4426950408889634073599246810019f;
    }

    /// <summary>Returns the base 2 logarithm of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Log2(double s)
    {
        return Math.Log(s) * 1.4426950408889634073599246810019;
    }

    /// <summary>Returns the larger of two values.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Max(int a, int b)
    {
        return a > b ? a : b;
    }

    /// <summary>Returns the larger of two values.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Max(float a, float b)
    {
        return a > b ? a : b;
    }

    /// <summary>Returns the larger of two values.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Max(double a, double b)
    {
        return a > b ? a : b;
    }

    /// <summary>Returns the smaller of two values.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Min(int a, int b)
    {
        return a < b ? a : b;
    }

    /// <summary>Returns the smaller of two values.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Min(float a, float b)
    {
        return a < b ? a : b;
    }

    /// <summary>Returns the smaller of two values.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Min(double a, double b)
    {
        return a < b ? a : b;
    }

    /// <summary>Moves <paramref name="from"/> toward <paramref name="to"/> by <paramref name="delta"/>, without going past it.</summary>
    public static float MoveToward(float from, float to, float delta)
    {
        if (MathF.Abs(to - from) <= delta)
        {
            return to;
        }

        return from + (Sign(to - from) * delta);
    }

    /// <summary>Moves <paramref name="from"/> toward <paramref name="to"/> by <paramref name="delta"/>, without going past it.</summary>
    public static double MoveToward(double from, double to, double delta)
    {
        if (Math.Abs(to - from) <= delta)
        {
            return to;
        }

        return from + (Sign(to - from) * delta);
    }

    /// <summary>Returns the nearest power of two that is not smaller than <paramref name="value"/>.</summary>
    public static int NearestPo2(int value)
    {
        value--;
        value |= value >> 1;
        value |= value >> 2;
        value |= value >> 4;
        value |= value >> 8;
        value |= value >> 16;
        value++;
        return value;
    }

    /// <summary>Wraps <paramref name="value"/> between 0 and <paramref name="length"/> and back, like a triangle wave.</summary>
    public static float PingPong(float value, float length)
    {
        if (length == 0.0f)
        {
            return 0.0f;
        }
        float x = (value - length) / (length * 2.0f);
        return MathF.Abs((x - MathF.Floor(x)) * length * 2.0f - length);
    }

    /// <summary>Wraps <paramref name="value"/> between 0 and <paramref name="length"/> and back, like a triangle wave.</summary>
    public static double PingPong(double value, double length)
    {
        if (length == 0.0)
        {
            return 0.0;
        }
        double x = (value - length) / (length * 2.0);
        return Math.Abs((x - Math.Floor(x)) * length * 2.0 - length);
    }

    /// <summary>Modulus of <c>a / b</c> that wraps equally for negative and positive numbers.</summary>
    public static int PosMod(int a, int b)
    {
        int c = a % b;
        if ((c < 0 && b > 0) || (c > 0 && b < 0))
        {
            c += b;
        }
        return c;
    }

    /// <summary>Modulus of <c>a / b</c> that wraps equally for negative and positive numbers.</summary>
    public static float PosMod(float a, float b)
    {
        float c = a % b;
        if ((c < 0 && b > 0) || (c > 0 && b < 0))
        {
            c += b;
        }
        return c;
    }

    /// <summary>Modulus of <c>a / b</c> that wraps equally for negative and positive numbers.</summary>
    public static double PosMod(double a, double b)
    {
        double c = a % b;
        if ((c < 0 && b > 0) || (c > 0 && b < 0))
        {
            c += b;
        }
        return c;
    }

    /// <summary>Returns <paramref name="x"/> raised to the power of <paramref name="y"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Pow(float x, float y)
    {
        return MathF.Pow(x, y);
    }

    /// <summary>Returns <paramref name="x"/> raised to the power of <paramref name="y"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Pow(double x, double y)
    {
        return Math.Pow(x, y);
    }

    /// <summary>Converts an angle in radians to degrees.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float RadToDeg(float rad)
    {
        return rad * (180.0f / PiF);
    }

    /// <summary>Converts an angle in radians to degrees.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double RadToDeg(double rad)
    {
        return rad * (180.0 / PiD);
    }

    /// <summary>Maps <paramref name="value"/> from the range [inFrom, inTo] to the range [outFrom, outTo].</summary>
    public static float Remap(float value, float inFrom, float inTo, float outFrom, float outTo)
    {
        return Lerp(outFrom, outTo, InverseLerp(inFrom, inTo, value));
    }

    /// <summary>Maps <paramref name="value"/> from the range [inFrom, inTo] to the range [outFrom, outTo].</summary>
    public static double Remap(double value, double inFrom, double inTo, double outFrom, double outTo)
    {
        return Lerp(outFrom, outTo, InverseLerp(inFrom, inTo, value));
    }

    /// <summary>Rotates the angle <paramref name="from"/> toward <paramref name="to"/> by <paramref name="delta"/> radians, without going past it.</summary>
    public static float RotateToward(float from, float to, float delta)
    {
        float difference = AngleDifference(from, to);
        float absDifference = MathF.Abs(difference);
        return from + Clamp(delta, absDifference - PiF, absDifference) * (difference >= 0.0f ? 1.0f : -1.0f);
    }

    /// <summary>Rotates the angle <paramref name="from"/> toward <paramref name="to"/> by <paramref name="delta"/> radians, without going past it.</summary>
    public static double RotateToward(double from, double to, double delta)
    {
        double difference = AngleDifference(from, to);
        double absDifference = Math.Abs(difference);
        return from + Clamp(delta, absDifference - PiD, absDifference) * (difference >= 0.0 ? 1.0 : -1.0);
    }

    /// <summary>Rounds <paramref name="s"/> to the nearest whole number, halfway cases away from zero (as the engine does).</summary>
    public static float Round(float s)
    {
        if (s >= 0.0f)
        {
            float f = MathF.Floor(s);
            return s - f >= 0.5f ? f + 1.0f : f;
        }
        float c = MathF.Ceiling(s);
        return c - s >= 0.5f ? c - 1.0f : c;
    }

    /// <summary>Rounds <paramref name="s"/> to the nearest whole number, halfway cases away from zero (as the engine does).</summary>
    public static double Round(double s)
    {
        if (s >= 0.0)
        {
            double f = Math.Floor(s);
            return s - f >= 0.5 ? f + 1.0 : f;
        }
        double c = Math.Ceiling(s);
        return c - s >= 0.5 ? c - 1.0 : c;
    }

    /// <summary>Rounds <paramref name="s"/> to the nearest whole number and returns it as an <see langword="int"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int RoundToInt(float s)
    {
        return (int)Round(s);
    }

    /// <summary>Rounds <paramref name="s"/> to the nearest whole number and returns it as an <see langword="int"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int RoundToInt(double s)
    {
        return (int)Round(s);
    }

    /// <summary>Returns -1, 0 or 1 for a negative, zero or positive value.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Sign(int s)
    {
        return s > 0 ? 1 : (s < 0 ? -1 : 0);
    }

    /// <summary>Returns -1, 0 or 1 for a negative, zero or positive value (0 for NaN).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Sign(float s)
    {
        return s > 0.0f ? 1 : (s < 0.0f ? -1 : 0);
    }

    /// <summary>Returns -1, 0 or 1 for a negative, zero or positive value (0 for NaN).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Sign(double s)
    {
        return s > 0.0 ? 1 : (s < 0.0 ? -1 : 0);
    }

    /// <summary>Returns the sine of the angle <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sin(float s)
    {
        return MathF.Sin(s);
    }

    /// <summary>Returns the sine of the angle <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Sin(double s)
    {
        return Math.Sin(s);
    }

    /// <summary>Returns the sine and the cosine of the angle <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static (float Sin, float Cos) SinCos(float s)
    {
        return (MathF.Sin(s), MathF.Cos(s));
    }

    /// <summary>Returns the sine and the cosine of the angle <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static (double Sin, double Cos) SinCos(double s)
    {
        return (Math.Sin(s), Math.Cos(s));
    }

    /// <summary>Returns the hyperbolic sine of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sinh(float s)
    {
        return MathF.Sinh(s);
    }

    /// <summary>Returns the hyperbolic sine of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Sinh(double s)
    {
        return Math.Sinh(s);
    }

    /// <summary>Smooth Hermite interpolation of <paramref name="weight"/> between <paramref name="from"/> (0) and <paramref name="to"/> (1).</summary>
    public static float SmoothStep(float from, float to, float weight)
    {
        if (IsEqualApprox(from, to))
        {
            if (from <= to)
            {
                return weight <= from ? 0.0f : 1.0f;
            }
            return weight <= to ? 1.0f : 0.0f;
        }
        float x = Clamp((weight - from) / (to - from), 0.0f, 1.0f);
        return x * x * (3.0f - (2.0f * x));
    }

    /// <summary>Smooth Hermite interpolation of <paramref name="weight"/> between <paramref name="from"/> (0) and <paramref name="to"/> (1).</summary>
    public static double SmoothStep(double from, double to, double weight)
    {
        if (IsEqualApprox(from, to))
        {
            if (from <= to)
            {
                return weight <= from ? 0.0 : 1.0;
            }
            return weight <= to ? 1.0 : 0.0;
        }
        double x = Clamp((weight - from) / (to - from), 0.0, 1.0);
        return x * x * (3.0 - (2.0 * x));
    }

    /// <summary>Snaps <paramref name="s"/> to the nearest multiple of <paramref name="step"/>.</summary>
    public static float Snapped(float s, float step)
    {
        if (step != 0.0f)
        {
            return MathF.Floor((s / step) + 0.5f) * step;
        }

        return s;
    }

    /// <summary>Snaps <paramref name="s"/> to the nearest multiple of <paramref name="step"/>.</summary>
    public static double Snapped(double s, double step)
    {
        if (step != 0.0)
        {
            return Math.Floor((s / step) + 0.5) * step;
        }

        return s;
    }

    /// <summary>Returns the square root of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sqrt(float s)
    {
        return MathF.Sqrt(s);
    }

    /// <summary>Returns the square root of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Sqrt(double s)
    {
        return Math.Sqrt(s);
    }

    /// <summary>Returns the position of the first non-zero digit after the decimal point of <paramref name="step"/>.</summary>
    public static int StepDecimals(double step)
    {
        double abs = Math.Abs(step);
        double decs = abs - Math.Floor(abs); // Strip away integer part
        if (decs >= 0.9999)
        {
            return 0;
        }
        if (decs >= 0.09999)
        {
            return 1;
        }
        if (decs >= 0.009999)
        {
            return 2;
        }
        if (decs >= 0.0009999)
        {
            return 3;
        }
        if (decs >= 0.00009999)
        {
            return 4;
        }
        if (decs >= 0.000009999)
        {
            return 5;
        }
        if (decs >= 0.0000009999)
        {
            return 6;
        }
        if (decs >= 0.00000009999)
        {
            return 7;
        }
        if (decs >= 0.000000009999)
        {
            return 8;
        }
        if (decs >= 0.0000000009999)
        {
            return 9;
        }
        return 0;
    }

    /// <summary>Returns the tangent of the angle <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Tan(float s)
    {
        return MathF.Tan(s);
    }

    /// <summary>Returns the tangent of the angle <paramref name="s"/> in radians.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Tan(double s)
    {
        return Math.Tan(s);
    }

    /// <summary>Returns the hyperbolic tangent of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Tanh(float s)
    {
        return MathF.Tanh(s);
    }

    /// <summary>Returns the hyperbolic tangent of <paramref name="s"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Tanh(double s)
    {
        return Math.Tanh(s);
    }

    /// <summary>Wraps <paramref name="value"/> between <paramref name="min"/> (inclusive) and <paramref name="max"/> (exclusive).</summary>
    public static int Wrap(int value, int min, int max)
    {
        int range = max - min;
        if (range == 0)
        {
            return min;
        }

        return min + ((((value - min) % range) + range) % range);
    }

    /// <summary>Wraps <paramref name="value"/> between <paramref name="min"/> (inclusive) and <paramref name="max"/> (exclusive).</summary>
    public static float Wrap(float value, float min, float max)
    {
        float range = max - min;
        if (IsZeroApprox(range))
        {
            return min;
        }
        return min + ((((value - min) % range) + range) % range);
    }

    /// <summary>Wraps <paramref name="value"/> between <paramref name="min"/> (inclusive) and <paramref name="max"/> (exclusive).</summary>
    public static double Wrap(double value, double min, double max)
    {
        double range = max - min;
        if (IsZeroApprox(range))
        {
            return min;
        }
        return min + ((((value - min) % range) + range) % range);
    }
}
