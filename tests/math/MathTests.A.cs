// Checks of the math value types against the engine: Mathf, Vector2/2I/3/3I/4/4I, Rect2, Rect2I, Aabb, Plane,
// Color and Colors. Each T(...) evaluates a GDScript expression in Godot and compares it with the C# result.
// Expressions such as "Vector2.UP", "Color.html(a)" or "Vector3.octahedron_decode(a)" (constants and static
// methods of a built-in type) need real GDScript, not the Expression class.
namespace Godot;

public partial class MathTests
{
    private void RunMathf()
    {
        // Every function is checked in its float and in its double overload with the same inputs
        // (and in its int overload where there is one). GDScript computes in 64 bit; the inputs are
        // chosen so that 32 bit results stay far inside the tolerance of the comparison.

        // Constants.
        T("Mathf.Tau", "TAU", Mathf.Tau);
        T("Mathf.Pi", "PI", Mathf.Pi);
        T("Mathf.E", "exp(1.0)", Mathf.E);
        T("Mathf.Sqrt2", "sqrt(2.0)", Mathf.Sqrt2);
        T("Mathf.Inf", "is_inf(INF) and INF > 0.0", Mathf.IsInf(Mathf.Inf) && Mathf.Inf > 0f);
        T("Mathf.NaN", "is_nan(NAN)", Mathf.IsNaN(Mathf.NaN));
        // Epsilon has no counterpart in GDScript (1e-6 in single precision, 1e-14 in double precision).
        T("Mathf.Epsilon", "true", Mathf.Epsilon > 0f && Mathf.Epsilon < 1e-5f);

        // Abs
        T("Mathf.Abs_int", "absi(a)", Mathf.Abs(-7), -7);
        T("Mathf.Abs_int_positive", "absi(a)", Mathf.Abs(7), 7);
        T("Mathf.Abs_float", "absf(a)", Mathf.Abs(-7.25f), -7.25f);
        T("Mathf.Abs_double", "absf(a)", Mathf.Abs(-7.25), -7.25);

        // Trigonometry and its inverses.
        T("Mathf.Acos_float", "acos(a)", Mathf.Acos(0.3f), 0.3f);
        T("Mathf.Acos_double", "acos(a)", Mathf.Acos(0.3), 0.3);
        T("Mathf.Acosh_float", "acosh(a)", Mathf.Acosh(2.5f), 2.5f);
        T("Mathf.Acosh_double", "acosh(a)", Mathf.Acosh(2.5), 2.5);
        T("Mathf.Asin_float", "asin(a)", Mathf.Asin(0.3f), 0.3f);
        T("Mathf.Asin_double", "asin(a)", Mathf.Asin(0.3), 0.3);
        T("Mathf.Asinh_float", "asinh(a)", Mathf.Asinh(1.7f), 1.7f);
        T("Mathf.Asinh_double", "asinh(a)", Mathf.Asinh(1.7), 1.7);
        T("Mathf.Asinh_float_negative", "asinh(a)", Mathf.Asinh(-1.7f), -1.7f);
        T("Mathf.Asinh_double_negative", "asinh(a)", Mathf.Asinh(-1.7), -1.7);
        T("Mathf.Atan_float", "atan(a)", Mathf.Atan(1.7f), 1.7f);
        T("Mathf.Atan_double", "atan(a)", Mathf.Atan(1.7), 1.7);
        T("Mathf.Atan2_float", "atan2(a, b)", Mathf.Atan2(1.5f, -2f), 1.5f, -2f);
        T("Mathf.Atan2_double", "atan2(a, b)", Mathf.Atan2(1.5, -2.0), 1.5, -2.0);
        T("Mathf.Atan2_float_lower", "atan2(a, b)", Mathf.Atan2(-1.5f, 0.5f), -1.5f, 0.5f);
        T("Mathf.Atan2_double_lower", "atan2(a, b)", Mathf.Atan2(-1.5, 0.5), -1.5, 0.5);
        T("Mathf.Atanh_float", "atanh(a)", Mathf.Atanh(0.4f), 0.4f);
        T("Mathf.Atanh_double", "atanh(a)", Mathf.Atanh(0.4), 0.4);
        T("Mathf.Cos_float", "cos(a)", Mathf.Cos(1.2f), 1.2f);
        T("Mathf.Cos_double", "cos(a)", Mathf.Cos(1.2), 1.2);
        T("Mathf.Cosh_float", "cosh(a)", Mathf.Cosh(1.2f), 1.2f);
        T("Mathf.Cosh_double", "cosh(a)", Mathf.Cosh(1.2), 1.2);
        T("Mathf.Sin_float", "sin(a)", Mathf.Sin(1.2f), 1.2f);
        T("Mathf.Sin_double", "sin(a)", Mathf.Sin(1.2), 1.2);
        (float sinF, float cosF) = Mathf.SinCos(1.2f);
        T("Mathf.SinCos_float_sin", "sin(a)", sinF, 1.2f);
        T("Mathf.SinCos_float_cos", "cos(a)", cosF, 1.2f);
        (double sinD, double cosD) = Mathf.SinCos(1.2);
        T("Mathf.SinCos_double_sin", "sin(a)", sinD, 1.2);
        T("Mathf.SinCos_double_cos", "cos(a)", cosD, 1.2);
        T("Mathf.Sinh_float", "sinh(a)", Mathf.Sinh(1.2f), 1.2f);
        T("Mathf.Sinh_double", "sinh(a)", Mathf.Sinh(1.2), 1.2);
        T("Mathf.Tan_float", "tan(a)", Mathf.Tan(1.2f), 1.2f);
        T("Mathf.Tan_double", "tan(a)", Mathf.Tan(1.2), 1.2);
        T("Mathf.Tanh_float", "tanh(a)", Mathf.Tanh(0.7f), 0.7f);
        T("Mathf.Tanh_double", "tanh(a)", Mathf.Tanh(0.7), 0.7);
        T("Mathf.DegToRad_float", "deg_to_rad(a)", Mathf.DegToRad(77.5f), 77.5f);
        T("Mathf.DegToRad_double", "deg_to_rad(a)", Mathf.DegToRad(77.5), 77.5);
        T("Mathf.RadToDeg_float", "rad_to_deg(a)", Mathf.RadToDeg(1.3f), 1.3f);
        T("Mathf.RadToDeg_double", "rad_to_deg(a)", Mathf.RadToDeg(1.3), 1.3);

        // Angles.
        T("Mathf.AngleDifference_float", "angle_difference(a, b)", Mathf.AngleDifference(0.5f, 5.5f), 0.5f, 5.5f);
        T("Mathf.AngleDifference_double", "angle_difference(a, b)", Mathf.AngleDifference(0.5, 5.5), 0.5, 5.5);
        T("Mathf.AngleDifference_float_back", "angle_difference(a, b)", Mathf.AngleDifference(5.5f, 0.5f), 5.5f, 0.5f);
        T("Mathf.AngleDifference_double_back", "angle_difference(a, b)", Mathf.AngleDifference(5.5, 0.5), 5.5, 0.5);
        T("Mathf.AngleDifference_float_short", "angle_difference(a, b)", Mathf.AngleDifference(-0.75f, 1.5f), -0.75f, 1.5f);
        T("Mathf.AngleDifference_double_short", "angle_difference(a, b)", Mathf.AngleDifference(-0.75, 1.5), -0.75, 1.5);
        T("Mathf.LerpAngle_float", "lerp_angle(a, b, c)", Mathf.LerpAngle(0.5f, 5.5f, 0.25f), 0.5f, 5.5f, 0.25f);
        T("Mathf.LerpAngle_double", "lerp_angle(a, b, c)", Mathf.LerpAngle(0.5, 5.5, 0.25), 0.5, 5.5, 0.25);
        T("Mathf.LerpAngle_float_short", "lerp_angle(a, b, c)", Mathf.LerpAngle(-0.75f, 1.5f, 0.75f), -0.75f, 1.5f, 0.75f);
        T("Mathf.LerpAngle_double_short", "lerp_angle(a, b, c)", Mathf.LerpAngle(-0.75, 1.5, 0.75), -0.75, 1.5, 0.75);
        T("Mathf.RotateToward_float", "rotate_toward(a, b, c)", Mathf.RotateToward(0.5f, 2.5f, 0.75f), 0.5f, 2.5f, 0.75f);
        T("Mathf.RotateToward_double", "rotate_toward(a, b, c)", Mathf.RotateToward(0.5, 2.5, 0.75), 0.5, 2.5, 0.75);
        T("Mathf.RotateToward_float_wrap", "rotate_toward(a, b, c)", Mathf.RotateToward(0.5f, 5.5f, 0.25f), 0.5f, 5.5f, 0.25f);
        T("Mathf.RotateToward_double_wrap", "rotate_toward(a, b, c)", Mathf.RotateToward(0.5, 5.5, 0.25), 0.5, 5.5, 0.25);
        T("Mathf.RotateToward_float_reach", "rotate_toward(a, b, c)", Mathf.RotateToward(0.5f, 2.5f, 5f), 0.5f, 2.5f, 5f);
        T("Mathf.RotateToward_double_reach", "rotate_toward(a, b, c)", Mathf.RotateToward(0.5, 2.5, 5.0), 0.5, 2.5, 5.0);
        T("Mathf.RotateToward_float_away", "rotate_toward(a, b, c)", Mathf.RotateToward(0.5f, 2.5f, -0.25f), 0.5f, 2.5f, -0.25f);
        T("Mathf.RotateToward_double_away", "rotate_toward(a, b, c)", Mathf.RotateToward(0.5, 2.5, -0.25), 0.5, 2.5, -0.25);

        // Bezier and cubic interpolation.
        T("Mathf.BezierDerivative_float", "bezier_derivative(a, b, c, d, 0.375)", Mathf.BezierDerivative(1f, 3.5f, -2f, 4f, 0.375f), 1f, 3.5f, -2f, 4f);
        T("Mathf.BezierDerivative_double", "bezier_derivative(a, b, c, d, 0.375)", Mathf.BezierDerivative(1.0, 3.5, -2.0, 4.0, 0.375), 1.0, 3.5, -2.0, 4.0);
        T("Mathf.BezierInterpolate_float", "bezier_interpolate(a, b, c, d, 0.375)", Mathf.BezierInterpolate(1f, 3.5f, -2f, 4f, 0.375f), 1f, 3.5f, -2f, 4f);
        T("Mathf.BezierInterpolate_double", "bezier_interpolate(a, b, c, d, 0.375)", Mathf.BezierInterpolate(1.0, 3.5, -2.0, 4.0, 0.375), 1.0, 3.5, -2.0, 4.0);
        T("Mathf.CubicInterpolate_float", "cubic_interpolate(a, b, c, d, 0.375)", Mathf.CubicInterpolate(1.5f, 4f, -2f, 7.5f, 0.375f), 1.5f, 4f, -2f, 7.5f);
        T("Mathf.CubicInterpolate_double", "cubic_interpolate(a, b, c, d, 0.375)", Mathf.CubicInterpolate(1.5, 4.0, -2.0, 7.5, 0.375), 1.5, 4.0, -2.0, 7.5);
        T("Mathf.CubicInterpolateAngle_float", "cubic_interpolate_angle(a, b, c, d, 0.375)", Mathf.CubicInterpolateAngle(0.5f, 6f, -0.75f, 0.25f, 0.375f), 0.5f, 6f, -0.75f, 0.25f);
        T("Mathf.CubicInterpolateAngle_double", "cubic_interpolate_angle(a, b, c, d, 0.375)", Mathf.CubicInterpolateAngle(0.5, 6.0, -0.75, 0.25, 0.375), 0.5, 6.0, -0.75, 0.25);
        T("Mathf.CubicInterpolateAngleInTime_float", "cubic_interpolate_angle_in_time(a, b, c, d, 0.375, 0.75, -0.5, 1.5)",
            Mathf.CubicInterpolateAngleInTime(0.5f, 6f, -0.75f, 0.25f, 0.375f, 0.75f, -0.5f, 1.5f), 0.5f, 6f, -0.75f, 0.25f);
        T("Mathf.CubicInterpolateAngleInTime_double", "cubic_interpolate_angle_in_time(a, b, c, d, 0.375, 0.75, -0.5, 1.5)",
            Mathf.CubicInterpolateAngleInTime(0.5, 6.0, -0.75, 0.25, 0.375, 0.75, -0.5, 1.5), 0.5, 6.0, -0.75, 0.25);
        T("Mathf.CubicInterpolateInTime_float", "cubic_interpolate_in_time(a, b, c, d, 0.375, 0.75, -0.5, 1.5)",
            Mathf.CubicInterpolateInTime(1.5f, 4f, -2f, 7.5f, 0.375f, 0.75f, -0.5f, 1.5f), 1.5f, 4f, -2f, 7.5f);
        T("Mathf.CubicInterpolateInTime_double", "cubic_interpolate_in_time(a, b, c, d, 0.375, 0.75, -0.5, 1.5)",
            Mathf.CubicInterpolateInTime(1.5, 4.0, -2.0, 7.5, 0.375, 0.75, -0.5, 1.5), 1.5, 4.0, -2.0, 7.5);

        // Rounding.
        T("Mathf.Ceil_float", "ceilf(a)", Mathf.Ceil(2.3f), 2.3f);
        T("Mathf.Ceil_double", "ceilf(a)", Mathf.Ceil(2.3), 2.3);
        T("Mathf.Ceil_float_negative", "ceilf(a)", Mathf.Ceil(-2.3f), -2.3f);
        T("Mathf.Ceil_double_negative", "ceilf(a)", Mathf.Ceil(-2.3), -2.3);
        T("Mathf.CeilToInt_float", "ceili(a)", Mathf.CeilToInt(2.3f), 2.3f);
        T("Mathf.CeilToInt_double", "ceili(a)", Mathf.CeilToInt(2.3), 2.3);
        T("Mathf.CeilToInt_float_negative", "ceili(a)", Mathf.CeilToInt(-2.3f), -2.3f);
        T("Mathf.CeilToInt_double_negative", "ceili(a)", Mathf.CeilToInt(-2.3), -2.3);
        T("Mathf.Floor_float", "floorf(a)", Mathf.Floor(2.7f), 2.7f);
        T("Mathf.Floor_double", "floorf(a)", Mathf.Floor(2.7), 2.7);
        T("Mathf.Floor_float_negative", "floorf(a)", Mathf.Floor(-2.3f), -2.3f);
        T("Mathf.Floor_double_negative", "floorf(a)", Mathf.Floor(-2.3), -2.3);
        T("Mathf.FloorToInt_float", "floori(a)", Mathf.FloorToInt(2.7f), 2.7f);
        T("Mathf.FloorToInt_double", "floori(a)", Mathf.FloorToInt(2.7), 2.7);
        T("Mathf.FloorToInt_float_negative", "floori(a)", Mathf.FloorToInt(-2.3f), -2.3f);
        T("Mathf.FloorToInt_double_negative", "floori(a)", Mathf.FloorToInt(-2.3), -2.3);
        // Halfway cases go away from zero, as in the engine.
        T("Mathf.Round_float_half_up", "roundf(a)", Mathf.Round(2.5f), 2.5f);
        T("Mathf.Round_double_half_up", "roundf(a)", Mathf.Round(2.5), 2.5);
        T("Mathf.Round_float_half_down", "roundf(a)", Mathf.Round(-2.5f), -2.5f);
        T("Mathf.Round_double_half_down", "roundf(a)", Mathf.Round(-2.5), -2.5);
        T("Mathf.Round_float_half_odd", "roundf(a)", Mathf.Round(3.5f), 3.5f);
        T("Mathf.Round_double_half_odd", "roundf(a)", Mathf.Round(3.5), 3.5);
        T("Mathf.Round_float_half_small", "roundf(a)", Mathf.Round(0.5f), 0.5f);
        T("Mathf.Round_double_half_small", "roundf(a)", Mathf.Round(0.5), 0.5);
        T("Mathf.Round_float_below", "roundf(a)", Mathf.Round(2.4f), 2.4f);
        T("Mathf.Round_double_below", "roundf(a)", Mathf.Round(2.4), 2.4);
        T("Mathf.Round_float_negative", "roundf(a)", Mathf.Round(-2.6f), -2.6f);
        T("Mathf.Round_double_negative", "roundf(a)", Mathf.Round(-2.6), -2.6);
        // The largest values below one half must round to zero.
        T("Mathf.Round_float_just_below_half", "roundf(a)", Mathf.Round(0.49999997f), 0.49999997f);
        // Not compared with the engine: on Windows its round() gives 1 for the largest double below one half.
        T("Mathf.Round_double_just_below_half", "0.0", Mathf.Round(0.49999999999999994));
        T("Mathf.RoundToInt_float_half_up", "roundi(a)", Mathf.RoundToInt(2.5f), 2.5f);
        T("Mathf.RoundToInt_double_half_up", "roundi(a)", Mathf.RoundToInt(2.5), 2.5);
        T("Mathf.RoundToInt_float_half_down", "roundi(a)", Mathf.RoundToInt(-2.5f), -2.5f);
        T("Mathf.RoundToInt_double_half_down", "roundi(a)", Mathf.RoundToInt(-2.5), -2.5);
        T("Mathf.RoundToInt_float", "roundi(a)", Mathf.RoundToInt(7.4f), 7.4f);
        T("Mathf.RoundToInt_double", "roundi(a)", Mathf.RoundToInt(7.4), 7.4);
        T("Mathf.Snapped_float", "snappedf(a, b)", Mathf.Snapped(7.3f, 0.25f), 7.3f, 0.25f);
        T("Mathf.Snapped_double", "snappedf(a, b)", Mathf.Snapped(7.3, 0.25), 7.3, 0.25);
        T("Mathf.Snapped_float_negative", "snappedf(a, b)", Mathf.Snapped(-7.3f, 0.25f), -7.3f, 0.25f);
        T("Mathf.Snapped_double_negative", "snappedf(a, b)", Mathf.Snapped(-7.3, 0.25), -7.3, 0.25);
        T("Mathf.Snapped_float_half", "snappedf(a, b)", Mathf.Snapped(-7.5f, 5f), -7.5f, 5f);
        T("Mathf.Snapped_double_half", "snappedf(a, b)", Mathf.Snapped(-7.5, 5.0), -7.5, 5.0);
        T("Mathf.Snapped_float_zero_step", "snappedf(a, b)", Mathf.Snapped(7.3f, 0f), 7.3f, 0f);
        T("Mathf.Snapped_double_zero_step", "snappedf(a, b)", Mathf.Snapped(7.3, 0.0), 7.3, 0.0);
        T("Mathf.StepDecimals_0p5", "step_decimals(a)", Mathf.StepDecimals(0.5), 0.5);
        T("Mathf.StepDecimals_0p01", "step_decimals(a)", Mathf.StepDecimals(0.01), 0.01);
        T("Mathf.StepDecimals_0p001", "step_decimals(a)", Mathf.StepDecimals(0.001), 0.001);
        T("Mathf.StepDecimals_whole", "step_decimals(a)", Mathf.StepDecimals(5.0), 5.0);
        T("Mathf.StepDecimals_negative", "step_decimals(a)", Mathf.StepDecimals(-0.05), -0.05);
        T("Mathf.StepDecimals_with_integer_part", "step_decimals(a)", Mathf.StepDecimals(12.125), 12.125);
        T("Mathf.StepDecimals_1em6", "step_decimals(a)", Mathf.StepDecimals(0.000001), 0.000001);
        T("Mathf.StepDecimals_1em9", "step_decimals(a)", Mathf.StepDecimals(0.000000001), 0.000000001);
        // DecimalCount has no counterpart in GDScript; the expected values are the ones of Godot's C#.
        T("Mathf.DecimalCount_0p125", "3", Mathf.DecimalCount(0.125));
        T("Mathf.DecimalCount_1p5", "1", Mathf.DecimalCount(1.5));
        T("Mathf.DecimalCount_whole", "0", Mathf.DecimalCount(3.0));
        T("Mathf.DecimalCount_0p1", "1", Mathf.DecimalCount(0.1));
        T("Mathf.DecimalCount_123p456", "3", Mathf.DecimalCount(123.456));
        T("Mathf.DecimalCount_negative", "2", Mathf.DecimalCount(-0.25));
        T("Mathf.DecimalCount_small", "7", Mathf.DecimalCount(0.0000001));
        // Only 15 significant digits count: this one is read as 24.7882747650146.
        T("Mathf.DecimalCount_16_digits", "13", Mathf.DecimalCount(24.78827476501465));

        // Clamp, Max, Min, Sign.
        T("Mathf.Clamp_int_above", "clampi(a, b, c)", Mathf.Clamp(12, -3, 8), 12, -3, 8);
        T("Mathf.Clamp_int_below", "clampi(a, b, c)", Mathf.Clamp(-9, -3, 8), -9, -3, 8);
        T("Mathf.Clamp_int_inside", "clampi(a, b, c)", Mathf.Clamp(5, -3, 8), 5, -3, 8);
        T("Mathf.Clamp_float_above", "clampf(a, b, c)", Mathf.Clamp(1.75f, -0.5f, 1.25f), 1.75f, -0.5f, 1.25f);
        T("Mathf.Clamp_double_above", "clampf(a, b, c)", Mathf.Clamp(1.75, -0.5, 1.25), 1.75, -0.5, 1.25);
        T("Mathf.Clamp_float_below", "clampf(a, b, c)", Mathf.Clamp(-1.75f, -0.5f, 1.25f), -1.75f, -0.5f, 1.25f);
        T("Mathf.Clamp_double_below", "clampf(a, b, c)", Mathf.Clamp(-1.75, -0.5, 1.25), -1.75, -0.5, 1.25);
        T("Mathf.Clamp_float_inside", "clampf(a, b, c)", Mathf.Clamp(0.3f, -0.5f, 1.25f), 0.3f, -0.5f, 1.25f);
        T("Mathf.Clamp_double_inside", "clampf(a, b, c)", Mathf.Clamp(0.3, -0.5, 1.25), 0.3, -0.5, 1.25);
        T("Mathf.Max_int", "maxi(a, b)", Mathf.Max(3, -7), 3, -7);
        T("Mathf.Max_float", "maxf(a, b)", Mathf.Max(3.5f, -7.25f), 3.5f, -7.25f);
        T("Mathf.Max_double", "maxf(a, b)", Mathf.Max(3.5, -7.25), 3.5, -7.25);
        T("Mathf.Max_float_second", "maxf(a, b)", Mathf.Max(-7.25f, 3.5f), -7.25f, 3.5f);
        T("Mathf.Max_double_second", "maxf(a, b)", Mathf.Max(-7.25, 3.5), -7.25, 3.5);
        T("Mathf.Min_int", "mini(a, b)", Mathf.Min(3, -7), 3, -7);
        T("Mathf.Min_float", "minf(a, b)", Mathf.Min(3.5f, -7.25f), 3.5f, -7.25f);
        T("Mathf.Min_double", "minf(a, b)", Mathf.Min(3.5, -7.25), 3.5, -7.25);
        T("Mathf.Min_float_second", "minf(a, b)", Mathf.Min(-7.25f, 3.5f), -7.25f, 3.5f);
        T("Mathf.Min_double_second", "minf(a, b)", Mathf.Min(-7.25, 3.5), -7.25, 3.5);
        T("Mathf.Sign_int_positive", "signi(a)", Mathf.Sign(5), 5);
        T("Mathf.Sign_int_negative", "signi(a)", Mathf.Sign(-5), -5);
        T("Mathf.Sign_int_zero", "signi(a)", Mathf.Sign(0), 0);
        // Mathf.Sign of a float returns an int; signf returns a float.
        T("Mathf.Sign_float_positive", "int(signf(a))", Mathf.Sign(2.5f), 2.5f);
        T("Mathf.Sign_double_positive", "int(signf(a))", Mathf.Sign(2.5), 2.5);
        T("Mathf.Sign_float_negative", "int(signf(a))", Mathf.Sign(-2.5f), -2.5f);
        T("Mathf.Sign_double_negative", "int(signf(a))", Mathf.Sign(-2.5), -2.5);
        T("Mathf.Sign_float_zero", "int(signf(a))", Mathf.Sign(0f), 0f);
        T("Mathf.Sign_double_zero", "int(signf(a))", Mathf.Sign(0.0), 0.0);

        // Exponential and logarithm.
        T("Mathf.DbToLinear_float", "db_to_linear(a)", Mathf.DbToLinear(-6.5f), -6.5f);
        T("Mathf.DbToLinear_double", "db_to_linear(a)", Mathf.DbToLinear(-6.5), -6.5);
        T("Mathf.LinearToDb_float", "linear_to_db(a)", Mathf.LinearToDb(0.35f), 0.35f);
        T("Mathf.LinearToDb_double", "linear_to_db(a)", Mathf.LinearToDb(0.35), 0.35);
        T("Mathf.Exp_float", "exp(a)", Mathf.Exp(1.7f), 1.7f);
        T("Mathf.Exp_double", "exp(a)", Mathf.Exp(1.7), 1.7);
        T("Mathf.Log_float", "log(a)", Mathf.Log(7.5f), 7.5f);
        T("Mathf.Log_double", "log(a)", Mathf.Log(7.5), 7.5);
        // GDScript has no log2.
        T("Mathf.Log2_float", "log(a) / log(2.0)", Mathf.Log2(7.5f), 7.5f);
        T("Mathf.Log2_double", "log(a) / log(2.0)", Mathf.Log2(7.5), 7.5);
        T("Mathf.Log2_float_power", "log(a) / log(2.0)", Mathf.Log2(8f), 8f);
        T("Mathf.Log2_double_power", "log(a) / log(2.0)", Mathf.Log2(8.0), 8.0);
        T("Mathf.Pow_float", "pow(a, b)", Mathf.Pow(2.5f, 1.7f), 2.5f, 1.7f);
        T("Mathf.Pow_double", "pow(a, b)", Mathf.Pow(2.5, 1.7), 2.5, 1.7);
        T("Mathf.Pow_float_negative_exponent", "pow(a, b)", Mathf.Pow(2f, -3f), 2f, -3f);
        T("Mathf.Pow_double_negative_exponent", "pow(a, b)", Mathf.Pow(2.0, -3.0), 2.0, -3.0);
        T("Mathf.Sqrt_float", "sqrt(a)", Mathf.Sqrt(7.5f), 7.5f);
        T("Mathf.Sqrt_double", "sqrt(a)", Mathf.Sqrt(7.5), 7.5);
        T("Mathf.NearestPo2_37", "nearest_po2(a)", Mathf.NearestPo2(37), 37);
        T("Mathf.NearestPo2_64", "nearest_po2(a)", Mathf.NearestPo2(64), 64);
        T("Mathf.NearestPo2_1", "nearest_po2(a)", Mathf.NearestPo2(1), 1);
        T("Mathf.NearestPo2_1000", "nearest_po2(a)", Mathf.NearestPo2(1000), 1000);

        // Ease: one case for each branch.
        T("Mathf.Ease_float_out", "ease(a, b)", Mathf.Ease(0.3f, 0.4f), 0.3f, 0.4f);
        T("Mathf.Ease_double_out", "ease(a, b)", Mathf.Ease(0.3, 0.4), 0.3, 0.4);
        T("Mathf.Ease_float_in", "ease(a, b)", Mathf.Ease(0.3f, 2.5f), 0.3f, 2.5f);
        T("Mathf.Ease_double_in", "ease(a, b)", Mathf.Ease(0.3, 2.5), 0.3, 2.5);
        T("Mathf.Ease_float_inout_first", "ease(a, b)", Mathf.Ease(0.3f, -2f), 0.3f, -2f);
        T("Mathf.Ease_double_inout_first", "ease(a, b)", Mathf.Ease(0.3, -2.0), 0.3, -2.0);
        T("Mathf.Ease_float_inout_second", "ease(a, b)", Mathf.Ease(0.8f, -2f), 0.8f, -2f);
        T("Mathf.Ease_double_inout_second", "ease(a, b)", Mathf.Ease(0.8, -2.0), 0.8, -2.0);
        T("Mathf.Ease_float_zero_curve", "ease(a, b)", Mathf.Ease(0.3f, 0f), 0.3f, 0f);
        T("Mathf.Ease_double_zero_curve", "ease(a, b)", Mathf.Ease(0.3, 0.0), 0.3, 0.0);
        T("Mathf.Ease_float_clamped_above", "ease(a, b)", Mathf.Ease(1.5f, 2.5f), 1.5f, 2.5f);
        T("Mathf.Ease_double_clamped_above", "ease(a, b)", Mathf.Ease(1.5, 2.5), 1.5, 2.5);
        T("Mathf.Ease_float_clamped_below", "ease(a, b)", Mathf.Ease(-0.5f, 0.4f), -0.5f, 0.4f);
        T("Mathf.Ease_double_clamped_below", "ease(a, b)", Mathf.Ease(-0.5, 0.4), -0.5, 0.4);

        // Interpolation.
        T("Mathf.InverseLerp_float", "inverse_lerp(a, b, c)", Mathf.InverseLerp(2f, 10f, 4.5f), 2f, 10f, 4.5f);
        T("Mathf.InverseLerp_double", "inverse_lerp(a, b, c)", Mathf.InverseLerp(2.0, 10.0, 4.5), 2.0, 10.0, 4.5);
        T("Mathf.Lerp_float", "lerpf(a, b, c)", Mathf.Lerp(2f, 10f, 0.3f), 2f, 10f, 0.3f);
        T("Mathf.Lerp_double", "lerpf(a, b, c)", Mathf.Lerp(2.0, 10.0, 0.3), 2.0, 10.0, 0.3);
        T("Mathf.Lerp_float_outside", "lerpf(a, b, c)", Mathf.Lerp(2f, -10f, 1.5f), 2f, -10f, 1.5f);
        T("Mathf.Lerp_double_outside", "lerpf(a, b, c)", Mathf.Lerp(2.0, -10.0, 1.5), 2.0, -10.0, 1.5);
        T("Mathf.Remap_float", "remap(a, b, c, d, 5.0)", Mathf.Remap(4.5f, 2f, 10f, -1f, 5f), 4.5f, 2f, 10f, -1f);
        T("Mathf.Remap_double", "remap(a, b, c, d, 5.0)", Mathf.Remap(4.5, 2.0, 10.0, -1.0, 5.0), 4.5, 2.0, 10.0, -1.0);
        T("Mathf.MoveToward_float", "move_toward(a, b, c)", Mathf.MoveToward(2f, 10f, 3f), 2f, 10f, 3f);
        T("Mathf.MoveToward_double", "move_toward(a, b, c)", Mathf.MoveToward(2.0, 10.0, 3.0), 2.0, 10.0, 3.0);
        T("Mathf.MoveToward_float_down", "move_toward(a, b, c)", Mathf.MoveToward(10f, 2f, 3f), 10f, 2f, 3f);
        T("Mathf.MoveToward_double_down", "move_toward(a, b, c)", Mathf.MoveToward(10.0, 2.0, 3.0), 10.0, 2.0, 3.0);
        T("Mathf.MoveToward_float_reach", "move_toward(a, b, c)", Mathf.MoveToward(2f, 3f, 5f), 2f, 3f, 5f);
        T("Mathf.MoveToward_double_reach", "move_toward(a, b, c)", Mathf.MoveToward(2.0, 3.0, 5.0), 2.0, 3.0, 5.0);
        T("Mathf.SmoothStep_float", "smoothstep(a, b, c)", Mathf.SmoothStep(2f, 10f, 4.5f), 2f, 10f, 4.5f);
        T("Mathf.SmoothStep_double", "smoothstep(a, b, c)", Mathf.SmoothStep(2.0, 10.0, 4.5), 2.0, 10.0, 4.5);
        T("Mathf.SmoothStep_float_reversed", "smoothstep(a, b, c)", Mathf.SmoothStep(10f, 2f, 4.5f), 10f, 2f, 4.5f);
        T("Mathf.SmoothStep_double_reversed", "smoothstep(a, b, c)", Mathf.SmoothStep(10.0, 2.0, 4.5), 10.0, 2.0, 4.5);
        T("Mathf.SmoothStep_float_below", "smoothstep(a, b, c)", Mathf.SmoothStep(2f, 10f, -1f), 2f, 10f, -1f);
        T("Mathf.SmoothStep_double_below", "smoothstep(a, b, c)", Mathf.SmoothStep(2.0, 10.0, -1.0), 2.0, 10.0, -1.0);
        T("Mathf.SmoothStep_float_above", "smoothstep(a, b, c)", Mathf.SmoothStep(2f, 10f, 12f), 2f, 10f, 12f);
        T("Mathf.SmoothStep_double_above", "smoothstep(a, b, c)", Mathf.SmoothStep(2.0, 10.0, 12.0), 2.0, 10.0, 12.0);
        T("Mathf.SmoothStep_float_equal_edges_below", "smoothstep(a, b, c)", Mathf.SmoothStep(1f, 1f, 0.5f), 1f, 1f, 0.5f);
        T("Mathf.SmoothStep_double_equal_edges_below", "smoothstep(a, b, c)", Mathf.SmoothStep(1.0, 1.0, 0.5), 1.0, 1.0, 0.5);
        T("Mathf.SmoothStep_float_equal_edges_above", "smoothstep(a, b, c)", Mathf.SmoothStep(1f, 1f, 2f), 1f, 1f, 2f);
        T("Mathf.SmoothStep_double_equal_edges_above", "smoothstep(a, b, c)", Mathf.SmoothStep(1.0, 1.0, 2.0), 1.0, 1.0, 2.0);
        T("Mathf.PingPong_float", "pingpong(a, b)", Mathf.PingPong(7.25f, 2.5f), 7.25f, 2.5f);
        T("Mathf.PingPong_double", "pingpong(a, b)", Mathf.PingPong(7.25, 2.5), 7.25, 2.5);
        T("Mathf.PingPong_float_negative", "pingpong(a, b)", Mathf.PingPong(-1.25f, 2.5f), -1.25f, 2.5f);
        T("Mathf.PingPong_double_negative", "pingpong(a, b)", Mathf.PingPong(-1.25, 2.5), -1.25, 2.5);
        T("Mathf.PingPong_float_zero_length", "pingpong(a, b)", Mathf.PingPong(3f, 0f), 3f, 0f);
        T("Mathf.PingPong_double_zero_length", "pingpong(a, b)", Mathf.PingPong(3.0, 0.0), 3.0, 0.0);

        // Modulus and wrapping.
        T("Mathf.PosMod_int", "posmod(a, b)", Mathf.PosMod(-7, 3), -7, 3);
        T("Mathf.PosMod_int_negative_divisor", "posmod(a, b)", Mathf.PosMod(7, -3), 7, -3);
        T("Mathf.PosMod_int_positive", "posmod(a, b)", Mathf.PosMod(7, 3), 7, 3);
        T("Mathf.PosMod_int_exact", "posmod(a, b)", Mathf.PosMod(-6, 3), -6, 3);
        T("Mathf.PosMod_float", "fposmod(a, b)", Mathf.PosMod(-7.5f, 3f), -7.5f, 3f);
        T("Mathf.PosMod_double", "fposmod(a, b)", Mathf.PosMod(-7.5, 3.0), -7.5, 3.0);
        T("Mathf.PosMod_float_negative_divisor", "fposmod(a, b)", Mathf.PosMod(7.5f, -3f), 7.5f, -3f);
        T("Mathf.PosMod_double_negative_divisor", "fposmod(a, b)", Mathf.PosMod(7.5, -3.0), 7.5, -3.0);
        T("Mathf.PosMod_float_positive", "fposmod(a, b)", Mathf.PosMod(7.5f, 3f), 7.5f, 3f);
        T("Mathf.PosMod_double_positive", "fposmod(a, b)", Mathf.PosMod(7.5, 3.0), 7.5, 3.0);
        T("Mathf.Wrap_int", "wrapi(a, b, c)", Mathf.Wrap(12, -2, 5), 12, -2, 5);
        T("Mathf.Wrap_int_below", "wrapi(a, b, c)", Mathf.Wrap(-10, -2, 5), -10, -2, 5);
        T("Mathf.Wrap_int_inside", "wrapi(a, b, c)", Mathf.Wrap(3, -2, 5), 3, -2, 5);
        T("Mathf.Wrap_int_at_max", "wrapi(a, b, c)", Mathf.Wrap(5, -2, 5), 5, -2, 5);
        T("Mathf.Wrap_int_empty_range", "wrapi(a, b, c)", Mathf.Wrap(7, 4, 4), 7, 4, 4);
        T("Mathf.Wrap_float", "wrapf(a, b, c)", Mathf.Wrap(7.5f, -2f, 3f), 7.5f, -2f, 3f);
        T("Mathf.Wrap_double", "wrapf(a, b, c)", Mathf.Wrap(7.5, -2.0, 3.0), 7.5, -2.0, 3.0);
        T("Mathf.Wrap_float_below", "wrapf(a, b, c)", Mathf.Wrap(-7.25f, -2f, 3f), -7.25f, -2f, 3f);
        T("Mathf.Wrap_double_below", "wrapf(a, b, c)", Mathf.Wrap(-7.25, -2.0, 3.0), -7.25, -2.0, 3.0);
        T("Mathf.Wrap_float_inside", "wrapf(a, b, c)", Mathf.Wrap(1.25f, -2f, 3f), 1.25f, -2f, 3f);
        T("Mathf.Wrap_double_inside", "wrapf(a, b, c)", Mathf.Wrap(1.25, -2.0, 3.0), 1.25, -2.0, 3.0);
        T("Mathf.Wrap_float_at_max", "wrapf(a, b, c)", Mathf.Wrap(3f, -2f, 3f), 3f, -2f, 3f);
        T("Mathf.Wrap_double_at_max", "wrapf(a, b, c)", Mathf.Wrap(3.0, -2.0, 3.0), 3.0, -2.0, 3.0);
        T("Mathf.Wrap_float_empty_range", "wrapf(a, b, c)", Mathf.Wrap(7.5f, 4f, 4f), 7.5f, 4f, 4f);
        T("Mathf.Wrap_double_empty_range", "wrapf(a, b, c)", Mathf.Wrap(7.5, 4.0, 4.0), 7.5, 4.0, 4.0);

        // Approximate comparisons. GDScript's tolerance is 1e-5; Mathf's is 1e-6 for float and 1e-14 for
        // double. The inputs are either inside every tolerance or far outside all of them.
        T("Mathf.IsEqualApprox_float_true", "is_equal_approx(a, b)", Mathf.IsEqualApprox(1f, 1.0000001f), 1f, 1.0000001f);
        T("Mathf.IsEqualApprox_double_true", "is_equal_approx(a, b)", Mathf.IsEqualApprox(1.0, 1.0000000000000004), 1.0, 1.0000000000000004);
        T("Mathf.IsEqualApprox_float_large_true", "is_equal_approx(a, b)", Mathf.IsEqualApprox(1000f, 1000.0001f), 1000f, 1000.0001f);
        T("Mathf.IsEqualApprox_double_large_true", "is_equal_approx(a, b)", Mathf.IsEqualApprox(1000.0, 1000.000000000001), 1000.0, 1000.000000000001);
        T("Mathf.IsEqualApprox_float_same", "is_equal_approx(a, b)", Mathf.IsEqualApprox(5.5f, 5.5f), 5.5f, 5.5f);
        T("Mathf.IsEqualApprox_double_same", "is_equal_approx(a, b)", Mathf.IsEqualApprox(5.5, 5.5), 5.5, 5.5);
        T("Mathf.IsEqualApprox_float_false", "is_equal_approx(a, b)", Mathf.IsEqualApprox(1f, 1.01f), 1f, 1.01f);
        T("Mathf.IsEqualApprox_double_false", "is_equal_approx(a, b)", Mathf.IsEqualApprox(1.0, 1.01), 1.0, 1.01);
        // The overload with a tolerance has no counterpart; this is its definition.
        T("Mathf.IsEqualApprox_float_tolerance_true", "a == b or absf(a - b) < c", Mathf.IsEqualApprox(1f, 1.05f, 0.1f), 1f, 1.05f, 0.1f);
        T("Mathf.IsEqualApprox_double_tolerance_true", "a == b or absf(a - b) < c", Mathf.IsEqualApprox(1.0, 1.05, 0.1), 1.0, 1.05, 0.1);
        T("Mathf.IsEqualApprox_float_tolerance_false", "a == b or absf(a - b) < c", Mathf.IsEqualApprox(1f, 1.25f, 0.1f), 1f, 1.25f, 0.1f);
        T("Mathf.IsEqualApprox_double_tolerance_false", "a == b or absf(a - b) < c", Mathf.IsEqualApprox(1.0, 1.25, 0.1), 1.0, 1.25, 0.1);
        T("Mathf.IsEqualApprox_float_tolerance_same", "a == b or absf(a - b) < c", Mathf.IsEqualApprox(5.5f, 5.5f, 0f), 5.5f, 5.5f, 0f);
        T("Mathf.IsEqualApprox_double_tolerance_same", "a == b or absf(a - b) < c", Mathf.IsEqualApprox(5.5, 5.5, 0.0), 5.5, 5.5, 0.0);
        T("Mathf.IsZeroApprox_float_true", "is_zero_approx(a)", Mathf.IsZeroApprox(1e-8f), 1e-8f);
        T("Mathf.IsZeroApprox_double_true", "is_zero_approx(a)", Mathf.IsZeroApprox(1e-16), 1e-16);
        T("Mathf.IsZeroApprox_float_negative_true", "is_zero_approx(a)", Mathf.IsZeroApprox(-1e-8f), -1e-8f);
        T("Mathf.IsZeroApprox_double_negative_true", "is_zero_approx(a)", Mathf.IsZeroApprox(-1e-16), -1e-16);
        T("Mathf.IsZeroApprox_float_false", "is_zero_approx(a)", Mathf.IsZeroApprox(0.01f), 0.01f);
        T("Mathf.IsZeroApprox_double_false", "is_zero_approx(a)", Mathf.IsZeroApprox(0.01), 0.01);

        // Finite, infinite, not a number. The special values are written in the expression, not passed in.
        T("Mathf.IsFinite_float_true", "is_finite(a)", Mathf.IsFinite(1.5f), 1.5f);
        T("Mathf.IsFinite_double_true", "is_finite(a)", Mathf.IsFinite(1.5), 1.5);
        T("Mathf.IsFinite_float_inf", "is_finite(INF)", Mathf.IsFinite(float.PositiveInfinity));
        T("Mathf.IsFinite_double_inf", "is_finite(INF)", Mathf.IsFinite(double.PositiveInfinity));
        T("Mathf.IsFinite_float_nan", "is_finite(NAN)", Mathf.IsFinite(float.NaN));
        T("Mathf.IsFinite_double_nan", "is_finite(NAN)", Mathf.IsFinite(double.NaN));
        T("Mathf.IsInf_float_false", "is_inf(a)", Mathf.IsInf(1.5f), 1.5f);
        T("Mathf.IsInf_double_false", "is_inf(a)", Mathf.IsInf(1.5), 1.5);
        T("Mathf.IsInf_float_positive", "is_inf(INF)", Mathf.IsInf(float.PositiveInfinity));
        T("Mathf.IsInf_double_positive", "is_inf(INF)", Mathf.IsInf(double.PositiveInfinity));
        T("Mathf.IsInf_float_negative", "is_inf(-INF)", Mathf.IsInf(float.NegativeInfinity));
        T("Mathf.IsInf_double_negative", "is_inf(-INF)", Mathf.IsInf(double.NegativeInfinity));
        T("Mathf.IsInf_float_nan", "is_inf(NAN)", Mathf.IsInf(float.NaN));
        T("Mathf.IsInf_double_nan", "is_inf(NAN)", Mathf.IsInf(double.NaN));
        T("Mathf.IsNaN_float_false", "is_nan(a)", Mathf.IsNaN(1.5f), 1.5f);
        T("Mathf.IsNaN_double_false", "is_nan(a)", Mathf.IsNaN(1.5), 1.5);
        T("Mathf.IsNaN_float_true", "is_nan(NAN)", Mathf.IsNaN(float.NaN));
        T("Mathf.IsNaN_double_true", "is_nan(NAN)", Mathf.IsNaN(double.NaN));
        T("Mathf.IsNaN_float_inf", "is_nan(INF)", Mathf.IsNaN(float.PositiveInfinity));
        T("Mathf.IsNaN_double_inf", "is_nan(INF)", Mathf.IsNaN(double.PositiveInfinity));
    }

    private void RunVector2()
    {
        Vector2 a = new Vector2(1.5f, -2.25f);
        Vector2 b = new Vector2(-0.5f, 4f);
        Vector2 c = new Vector2(3f, 0.75f);
        Vector2 d = new Vector2(-2f, -1.5f);
        Vector2 n = new Vector2(0.6f, -0.8f); // normalized
        Vector2 zero = new Vector2(0f, 0f);

        // Construction, fields, indexer, deconstruction.
        T("Vector2.ctor", "Vector2(a, b)", new Vector2(1.5f, -2.25f), 1.5f, -2.25f);
        T("Vector2.default", "Vector2()", new Vector2());
        T("Vector2.X", "a.x", a.X, a);
        T("Vector2.Y", "a.y", a.Y, a);
        T("Vector2.indexer_get_0", "a[0]", a[0], a);
        T("Vector2.indexer_get_1", "a[1]", a[1], a);
        Vector2 set = a;
        set[0] = 7.5f;
        set[1] = -3.25f;
        T("Vector2.indexer_set", "Vector2(a, b)", set, 7.5f, -3.25f);
        T("Vector2.indexer_Axis", "a[Vector2.AXIS_Y]", a[(int)Vector2.Axis.Y], a);
        (real_t dx, real_t dy) = a;
        T("Vector2.Deconstruct", "a", new Vector2(dx, dy), a);

        // Static properties.
        T("Vector2.Zero", "Vector2.ZERO", Vector2.Zero);
        T("Vector2.One", "Vector2.ONE", Vector2.One);
        T("Vector2.Inf", "Vector2.INF.x == INF and Vector2.INF.y == INF", Vector2.Inf.X == Mathf.Inf && Vector2.Inf.Y == Mathf.Inf);
        T("Vector2.Up", "Vector2.UP", Vector2.Up);
        T("Vector2.Down", "Vector2.DOWN", Vector2.Down);
        T("Vector2.Right", "Vector2.RIGHT", Vector2.Right);
        T("Vector2.Left", "Vector2.LEFT", Vector2.Left);
        T("Vector2.Axis_X", "Vector2.AXIS_X", (long)Vector2.Axis.X);
        T("Vector2.Axis_Y", "Vector2.AXIS_Y", (long)Vector2.Axis.Y);
        T("Vector2.FromAngle", "Vector2.from_angle(a)", Vector2.FromAngle(0.7f), 0.7f);
        T("Vector2.FromAngle_negative", "Vector2.from_angle(a)", Vector2.FromAngle(-2.5f), -2.5f);

        // Methods.
        T("Vector2.Abs", "a.abs()", a.Abs(), a);
        T("Vector2.Angle", "a.angle()", a.Angle(), a);
        T("Vector2.AngleTo", "a.angle_to(b)", a.AngleTo(b), a, b);
        T("Vector2.AngleTo_reversed", "a.angle_to(b)", b.AngleTo(a), b, a);
        T("Vector2.AngleToPoint", "a.angle_to_point(b)", a.AngleToPoint(b), a, b);
        T("Vector2.Aspect", "a.aspect()", a.Aspect(), a);
        T("Vector2.Bounce", "a.bounce(b)", a.Bounce(n), a, n);
        T("Vector2.Ceil", "a.ceil()", a.Ceil(), a);
        T("Vector2.Ceil_mixed", "a.ceil()", new Vector2(-0.3f, 2.01f).Ceil(), new Vector2(-0.3f, 2.01f));
        T("Vector2.Clamp", "a.clamp(b, c)", a.Clamp(new Vector2(-1f, -1.25f), new Vector2(1.25f, 1f)), a, new Vector2(-1f, -1.25f), new Vector2(1.25f, 1f));
        T("Vector2.Clamp_inside", "a.clamp(b, c)", a.Clamp(d + d, c), a, d + d, c);
        T("Vector2.Clamp_scalar", "a.clampf(b, c)", a.Clamp(-1.25f, 0.75f), a, -1.25f, 0.75f);
        T("Vector2.Cross", "a.cross(b)", a.Cross(b), a, b);
        T("Vector2.CubicInterpolate", "a.cubic_interpolate(b, c, d, 0.35)", a.CubicInterpolate(b, c, d, 0.35f), a, b, c, d);
        T("Vector2.CubicInterpolateInTime", "a.cubic_interpolate_in_time(b, c, d, 0.35, 1.5, -0.5, 2.5)", a.CubicInterpolateInTime(b, c, d, 0.35f, 1.5f, -0.5f, 2.5f), a, b, c, d);
        T("Vector2.BezierInterpolate", "a.bezier_interpolate(b, c, d, 0.35)", a.BezierInterpolate(b, c, d, 0.35f), a, b, c, d);
        T("Vector2.BezierDerivative", "a.bezier_derivative(b, c, d, 0.35)", a.BezierDerivative(b, c, d, 0.35f), a, b, c, d);
        T("Vector2.DirectionTo", "a.direction_to(b)", a.DirectionTo(b), a, b);
        T("Vector2.DistanceSquaredTo", "a.distance_squared_to(b)", a.DistanceSquaredTo(b), a, b);
        T("Vector2.DistanceTo", "a.distance_to(b)", a.DistanceTo(b), a, b);
        T("Vector2.Dot", "a.dot(b)", a.Dot(b), a, b);
        T("Vector2.Floor", "a.floor()", a.Floor(), a);
        T("Vector2.Floor_mixed", "a.floor()", new Vector2(-0.3f, 2.99f).Floor(), new Vector2(-0.3f, 2.99f));
        // Vector2 has no inverse() in GDScript.
        T("Vector2.Inverse", "Vector2(1.0 / a.x, 1.0 / a.y)", a.Inverse(), a);
        T("Vector2.IsFinite", "a.is_finite()", a.IsFinite(), a);
        T("Vector2.IsFinite_inf", "Vector2(INF, 1.0).is_finite()", new Vector2(Mathf.Inf, 1f).IsFinite());
        T("Vector2.IsFinite_nan", "Vector2(1.0, NAN).is_finite()", new Vector2(1f, Mathf.NaN).IsFinite());
        T("Vector2.IsNormalized", "a.is_normalized()", n.IsNormalized(), n);
        T("Vector2.IsNormalized_false", "a.is_normalized()", a.IsNormalized(), a);
        // Squared length 1.00048: normalized by the engine's tolerance of 0.001.
        T("Vector2.IsNormalized_near", "a.is_normalized()", new Vector2(0.6f, 0.8003f).IsNormalized(), new Vector2(0.6f, 0.8003f));
        T("Vector2.IsNormalized_near_false", "a.is_normalized()", new Vector2(0.6f, 0.802f).IsNormalized(), new Vector2(0.6f, 0.802f));
        T("Vector2.Length", "a.length()", a.Length(), a);
        T("Vector2.LengthSquared", "a.length_squared()", a.LengthSquared(), a);
        T("Vector2.Lerp", "a.lerp(b, c)", a.Lerp(b, 0.3f), a, b, 0.3f);
        T("Vector2.Lerp_outside", "a.lerp(b, c)", a.Lerp(b, -1.75f), a, b, -1.75f);
        T("Vector2.LimitLength", "a.limit_length(b)", a.LimitLength(1.25f), a, 1.25f);
        T("Vector2.LimitLength_default", "a.limit_length()", a.LimitLength(), a);
        T("Vector2.LimitLength_unchanged", "a.limit_length(b)", a.LimitLength(10f), a, 10f);
        T("Vector2.Max", "a.max(b)", a.Max(b), a, b);
        T("Vector2.Max_scalar", "a.maxf(b)", a.Max(0.5f), a, 0.5f);
        T("Vector2.Min", "a.min(b)", a.Min(b), a, b);
        T("Vector2.Min_scalar", "a.minf(b)", a.Min(0.5f), a, 0.5f);
        T("Vector2.MaxAxisIndex", "a.max_axis_index()", (long)a.MaxAxisIndex(), a);
        T("Vector2.MaxAxisIndex_y", "a.max_axis_index()", (long)b.MaxAxisIndex(), b);
        T("Vector2.MaxAxisIndex_equal", "a.max_axis_index()", (long)new Vector2(2f, 2f).MaxAxisIndex(), new Vector2(2f, 2f));
        T("Vector2.MinAxisIndex", "a.min_axis_index()", (long)a.MinAxisIndex(), a);
        T("Vector2.MinAxisIndex_x", "a.min_axis_index()", (long)b.MinAxisIndex(), b);
        T("Vector2.MinAxisIndex_equal", "a.min_axis_index()", (long)new Vector2(2f, 2f).MinAxisIndex(), new Vector2(2f, 2f));
        T("Vector2.MoveToward", "a.move_toward(b, c)", a.MoveToward(b, 1.25f), a, b, 1.25f);
        T("Vector2.MoveToward_reached", "a.move_toward(b, c)", a.MoveToward(b, 100f), a, b, 100f);
        T("Vector2.Normalized", "a.normalized()", a.Normalized(), a);
        T("Vector2.Normalized_zero", "a.normalized()", zero.Normalized(), zero);
        T("Vector2.PosMod", "a.posmod(b)", a.PosMod(1.2f), a, 1.2f);
        T("Vector2.PosMod_negative", "a.posmod(b)", a.PosMod(-1.2f), a, -1.2f);
        T("Vector2.PosMod_vector", "a.posmodv(b)", a.PosMod(new Vector2(1.2f, -0.7f)), a, new Vector2(1.2f, -0.7f));
        T("Vector2.Project", "a.project(b)", a.Project(b), a, b);
        T("Vector2.Reflect", "a.reflect(b)", a.Reflect(n), a, n);
        T("Vector2.Rotated", "a.rotated(b)", a.Rotated(0.7f), a, 0.7f);
        T("Vector2.Rotated_negative", "a.rotated(b)", a.Rotated(-2.5f), a, -2.5f);
        T("Vector2.Round", "a.round()", a.Round(), a);
        // Halfway cases go away from zero in the engine: (3, -4).
        T("Vector2.Round_half", "a.round()", new Vector2(2.5f, -3.5f).Round(), new Vector2(2.5f, -3.5f));
        T("Vector2.Round_half_small", "a.round()", new Vector2(0.5f, -0.5f).Round(), new Vector2(0.5f, -0.5f));
        T("Vector2.Sign", "a.sign()", a.Sign(), a);
        T("Vector2.Sign_zero", "a.sign()", new Vector2(0f, -3f).Sign(), new Vector2(0f, -3f));
        T("Vector2.Slerp", "a.slerp(b, c)", a.Slerp(b, 0.3f), a, b, 0.3f);
        T("Vector2.Slerp_more", "a.slerp(b, c)", c.Slerp(d, 0.8f), c, d, 0.8f);
        T("Vector2.Slerp_zero", "a.slerp(b, c)", zero.Slerp(b, 0.3f), zero, b, 0.3f);
        T("Vector2.Slide", "a.slide(b)", a.Slide(n), a, n);
        T("Vector2.Snapped", "a.snapped(b)", a.Snapped(new Vector2(0.4f, 0.6f)), a, new Vector2(0.4f, 0.6f));
        T("Vector2.Snapped_zero_step", "a.snapped(b)", a.Snapped(new Vector2(0f, 0.6f)), a, new Vector2(0f, 0.6f));
        T("Vector2.Snapped_scalar", "a.snappedf(b)", a.Snapped(0.4f), a, 0.4f);
        T("Vector2.Orthogonal", "a.orthogonal()", a.Orthogonal(), a);

        // Operators.
        T("Vector2.op_Addition", "a + b", a + b, a, b);
        T("Vector2.op_Subtraction", "a - b", a - b, a, b);
        // Unary plus returns the vector unchanged.
        T("Vector2.op_UnaryPlus", "a", +a, a);
        T("Vector2.op_UnaryNegation", "-a", -a, a);
        T("Vector2.op_Multiply_scalar", "a * b", a * 2.5f, a, 2.5f);
        T("Vector2.op_Multiply_scalar_left", "a * b", 2.5f * a, 2.5f, a);
        T("Vector2.op_Multiply_vector", "a * b", a * b, a, b);
        T("Vector2.op_Division_scalar", "a / b", a / 2.5f, a, 2.5f);
        T("Vector2.op_Division_vector", "a / b", a / b, a, b);
        // GDScript has no % for Vector2; fmod has the same sign rule as C#'s %.
        T("Vector2.op_Modulus_scalar", "Vector2(fmod(a.x, b), fmod(a.y, b))", a % 1.2f, a, 1.2f);
        T("Vector2.op_Modulus_vector", "Vector2(fmod(a.x, b.x), fmod(a.y, b.y))", a % new Vector2(1.2f, -0.7f), a, new Vector2(1.2f, -0.7f));
        Vector2 same = new Vector2(1.5f, -2.25f);
        Vector2 sameX = new Vector2(1.5f, 3f);
        T("Vector2.op_Equality", "a == b", a == same, a, same);
        T("Vector2.op_Equality_false", "a == b", a == sameX, a, sameX);
        T("Vector2.op_Inequality", "a != b", a != sameX, a, sameX);
        T("Vector2.op_Inequality_false", "a != b", a != same, a, same);
        T("Vector2.op_LessThan", "a < b", a < b, a, b);
        T("Vector2.op_LessThan_reversed", "a < b", b < a, b, a);
        T("Vector2.op_LessThan_same_x", "a < b", a < sameX, a, sameX);
        T("Vector2.op_LessThan_equal", "a < b", a < same, a, same);
        T("Vector2.op_GreaterThan", "a > b", a > b, a, b);
        T("Vector2.op_GreaterThan_reversed", "a > b", b > a, b, a);
        T("Vector2.op_GreaterThan_same_x", "a > b", sameX > a, sameX, a);
        T("Vector2.op_GreaterThan_equal", "a > b", a > same, a, same);
        T("Vector2.op_LessThanOrEqual", "a <= b", a <= b, a, b);
        T("Vector2.op_LessThanOrEqual_reversed", "a <= b", b <= a, b, a);
        T("Vector2.op_LessThanOrEqual_same_x", "a <= b", sameX <= a, sameX, a);
        T("Vector2.op_LessThanOrEqual_equal", "a <= b", a <= same, a, same);
        T("Vector2.op_GreaterThanOrEqual", "a >= b", a >= b, a, b);
        T("Vector2.op_GreaterThanOrEqual_reversed", "a >= b", b >= a, b, a);
        T("Vector2.op_GreaterThanOrEqual_same_x", "a >= b", a >= sameX, a, sameX);
        T("Vector2.op_GreaterThanOrEqual_equal", "a >= b", a >= same, a, same);

        // Equality and approximate comparisons.
        T("Vector2.Equals", "a == b", a.Equals(same), a, same);
        T("Vector2.Equals_false", "a == b", a.Equals(b), a, b);
        T("Vector2.Equals_object", "a == b", a.Equals((object)same), a, same);
        T("Vector2.Equals_object_other_type", "false", a.Equals((object)"(1.5, -2.25)"));
        // With real_t = double Mathf.Epsilon is 1e-14 (the engine keeps 1e-5), so the "nearly equal"
        // inputs are used in single precision only.
        bool singlePrecision = Mathf.Epsilon > (real_t)1e-10;
        Vector2 near = singlePrecision ? new Vector2(1.5000001f, -2.25f) : same;
        Vector2 far = new Vector2(1.51f, -2.25f);
        Vector2 tiny = singlePrecision ? new Vector2(1e-8f, -1e-8f) : zero;
        T("Vector2.IsEqualApprox", "a.is_equal_approx(b)", a.IsEqualApprox(near), a, near);
        T("Vector2.IsEqualApprox_false", "a.is_equal_approx(b)", a.IsEqualApprox(far), a, far);
        T("Vector2.IsZeroApprox", "a.is_zero_approx()", tiny.IsZeroApprox(), tiny);
        T("Vector2.IsZeroApprox_false", "a.is_zero_approx()", new Vector2(0f, 0.01f).IsZeroApprox(), new Vector2(0f, 0.01f));
        // GetHashCode has no counterpart: equal vectors have equal hash codes.
        T("Vector2.GetHashCode", "true", a.GetHashCode() == same.GetHashCode());

        // ToString: components that are not whole numbers, which both sides write the same way
        // (as long as the culture of the C# runtime writes a decimal point).
        T("Vector2.ToString", "str(a)", a.ToString(), a);
        T("Vector2.ToString_format", "\"(%.3f, %.3f)\" % [a.x, a.y]", a.ToString("F3"), a);
    }

    private void RunVector2I()
    {
        Vector2I a = new Vector2I(7, -3);
        Vector2I b = new Vector2I(-2, 5);
        Vector2I c = new Vector2I(4, 2);
        Vector2I zero = new Vector2I(0, 0);

        // Construction, fields, indexer, deconstruction.
        T("Vector2I.ctor", "Vector2i(a, b)", new Vector2I(7, -3), 7, -3);
        T("Vector2I.default", "Vector2i()", new Vector2I());
        T("Vector2I.X", "a.x", a.X, a);
        T("Vector2I.Y", "a.y", a.Y, a);
        T("Vector2I.indexer_get_0", "a[0]", a[0], a);
        T("Vector2I.indexer_get_1", "a[1]", a[1], a);
        Vector2I set = a;
        set[0] = 11;
        set[1] = -13;
        T("Vector2I.indexer_set", "Vector2i(a, b)", set, 11, -13);
        T("Vector2I.indexer_Axis", "a[Vector2i.AXIS_Y]", a[(int)Vector2I.Axis.Y], a);
        (int dx, int dy) = a;
        T("Vector2I.Deconstruct", "a", new Vector2I(dx, dy), a);

        // Static properties.
        T("Vector2I.MinValue", "Vector2i.MIN", Vector2I.MinValue);
        T("Vector2I.MaxValue", "Vector2i.MAX", Vector2I.MaxValue);
        T("Vector2I.Zero", "Vector2i.ZERO", Vector2I.Zero);
        T("Vector2I.One", "Vector2i.ONE", Vector2I.One);
        T("Vector2I.Up", "Vector2i.UP", Vector2I.Up);
        T("Vector2I.Down", "Vector2i.DOWN", Vector2I.Down);
        T("Vector2I.Right", "Vector2i.RIGHT", Vector2I.Right);
        T("Vector2I.Left", "Vector2i.LEFT", Vector2I.Left);
        T("Vector2I.Axis_X", "Vector2i.AXIS_X", (long)Vector2I.Axis.X);
        T("Vector2I.Axis_Y", "Vector2i.AXIS_Y", (long)Vector2I.Axis.Y);

        // Methods.
        T("Vector2I.Abs", "a.abs()", a.Abs(), a);
        T("Vector2I.Aspect", "a.aspect()", a.Aspect(), a);
        T("Vector2I.Clamp", "a.clamp(b, c)", a.Clamp(new Vector2I(-1, -2), new Vector2I(5, 6)), a, new Vector2I(-1, -2), new Vector2I(5, 6));
        T("Vector2I.Clamp_inside", "a.clamp(b, c)", a.Clamp(new Vector2I(-10, -20), new Vector2I(50, 60)), a, new Vector2I(-10, -20), new Vector2I(50, 60));
        T("Vector2I.Clamp_scalar", "a.clampi(b, c)", a.Clamp(-1, 5), a, -1, 5);
        T("Vector2I.DistanceSquaredTo", "a.distance_squared_to(b)", a.DistanceSquaredTo(b), a, b);
        T("Vector2I.DistanceTo", "a.distance_to(b)", a.DistanceTo(b), a, b);
        T("Vector2I.Length", "a.length()", a.Length(), a);
        // The squares do not fit in 32 bits; the engine and Length() use 64 bits.
        T("Vector2I.Length_large", "a.length()", new Vector2I(60000, -80000).Length(), new Vector2I(60000, -80000));
        T("Vector2I.LengthSquared", "a.length_squared()", a.LengthSquared(), a);
        T("Vector2I.Max", "a.max(b)", a.Max(b), a, b);
        T("Vector2I.Max_scalar", "a.maxi(b)", a.Max(2), a, 2);
        T("Vector2I.Min", "a.min(b)", a.Min(b), a, b);
        T("Vector2I.Min_scalar", "a.mini(b)", a.Min(2), a, 2);
        T("Vector2I.MaxAxisIndex", "a.max_axis_index()", (long)a.MaxAxisIndex(), a);
        T("Vector2I.MaxAxisIndex_y", "a.max_axis_index()", (long)b.MaxAxisIndex(), b);
        T("Vector2I.MaxAxisIndex_equal", "a.max_axis_index()", (long)new Vector2I(3, 3).MaxAxisIndex(), new Vector2I(3, 3));
        T("Vector2I.MinAxisIndex", "a.min_axis_index()", (long)a.MinAxisIndex(), a);
        T("Vector2I.MinAxisIndex_x", "a.min_axis_index()", (long)b.MinAxisIndex(), b);
        T("Vector2I.MinAxisIndex_equal", "a.min_axis_index()", (long)new Vector2I(3, 3).MinAxisIndex(), new Vector2I(3, 3));
        T("Vector2I.Sign", "a.sign()", a.Sign(), a);
        T("Vector2I.Sign_zero", "a.sign()", new Vector2I(0, 12).Sign(), new Vector2I(0, 12));
        T("Vector2I.Snapped", "a.snapped(b)", a.Snapped(new Vector2I(4, 2)), a, new Vector2I(4, 2));
        T("Vector2I.Snapped_more", "a.snapped(b)", new Vector2I(-17, 23).Snapped(new Vector2I(5, 7)), new Vector2I(-17, 23), new Vector2I(5, 7));
        T("Vector2I.Snapped_zero_step", "a.snapped(b)", a.Snapped(new Vector2I(0, 5)), a, new Vector2I(0, 5));
        T("Vector2I.Snapped_scalar", "a.snappedi(b)", a.Snapped(4), a, 4);
        T("Vector2I.Snapped_scalar_more", "a.snappedi(b)", new Vector2I(-17, 23).Snapped(5), new Vector2I(-17, 23), 5);

        // Operators.
        T("Vector2I.op_Addition", "a + b", a + b, a, b);
        T("Vector2I.op_Subtraction", "a - b", a - b, a, b);
        // Unary plus returns the vector unchanged.
        T("Vector2I.op_UnaryPlus", "a", +a, a);
        T("Vector2I.op_UnaryNegation", "-a", -a, a);
        T("Vector2I.op_Multiply_scalar", "a * b", a * 3, a, 3);
        T("Vector2I.op_Multiply_scalar_left", "a * b", 3 * a, 3, a);
        T("Vector2I.op_Multiply_vector", "a * b", a * b, a, b);
        T("Vector2I.op_Division_scalar", "a / b", a / 2, a, 2);
        T("Vector2I.op_Division_scalar_negative", "a / b", a / -2, a, -2);
        T("Vector2I.op_Division_vector", "a / b", a / b, a, b);
        T("Vector2I.op_Modulus_scalar", "a % b", a % 2, a, 2);
        T("Vector2I.op_Modulus_scalar_negative", "a % b", a % -4, a, -4);
        T("Vector2I.op_Modulus_vector", "a % b", a % c, a, c);
        T("Vector2I.op_Modulus_vector_negative", "a % b", a % b, a, b);
        Vector2I same = new Vector2I(7, -3);
        Vector2I sameX = new Vector2I(7, 9);
        T("Vector2I.op_Equality", "a == b", a == same, a, same);
        T("Vector2I.op_Equality_false", "a == b", a == sameX, a, sameX);
        T("Vector2I.op_Inequality", "a != b", a != sameX, a, sameX);
        T("Vector2I.op_Inequality_false", "a != b", a != same, a, same);
        T("Vector2I.op_LessThan", "a < b", a < b, a, b);
        T("Vector2I.op_LessThan_reversed", "a < b", b < a, b, a);
        T("Vector2I.op_LessThan_same_x", "a < b", a < sameX, a, sameX);
        T("Vector2I.op_LessThan_equal", "a < b", a < same, a, same);
        T("Vector2I.op_GreaterThan", "a > b", a > b, a, b);
        T("Vector2I.op_GreaterThan_reversed", "a > b", b > a, b, a);
        T("Vector2I.op_GreaterThan_same_x", "a > b", sameX > a, sameX, a);
        T("Vector2I.op_GreaterThan_equal", "a > b", a > same, a, same);
        T("Vector2I.op_LessThanOrEqual", "a <= b", a <= b, a, b);
        T("Vector2I.op_LessThanOrEqual_reversed", "a <= b", b <= a, b, a);
        T("Vector2I.op_LessThanOrEqual_same_x", "a <= b", sameX <= a, sameX, a);
        T("Vector2I.op_LessThanOrEqual_equal", "a <= b", a <= same, a, same);
        T("Vector2I.op_GreaterThanOrEqual", "a >= b", a >= b, a, b);
        T("Vector2I.op_GreaterThanOrEqual_reversed", "a >= b", b >= a, b, a);
        T("Vector2I.op_GreaterThanOrEqual_same_x", "a >= b", a >= sameX, a, sameX);
        T("Vector2I.op_GreaterThanOrEqual_equal", "a >= b", a >= same, a, same);

        // Conversions.
        Vector2 asVector2 = a;
        T("Vector2I.op_Implicit_Vector2", "Vector2(a)", asVector2, a);
        // The conversion to integers truncates: (2, -3).
        T("Vector2I.op_Explicit_Vector2I", "Vector2i(a)", (Vector2I)new Vector2(2.7f, -3.9f), new Vector2(2.7f, -3.9f));
        T("Vector2I.op_Explicit_Vector2I_small", "Vector2i(a)", (Vector2I)new Vector2(-0.6f, 0.99f), new Vector2(-0.6f, 0.99f));

        // Equality.
        T("Vector2I.Equals", "a == b", a.Equals(same), a, same);
        T("Vector2I.Equals_false", "a == b", a.Equals(b), a, b);
        T("Vector2I.Equals_object", "a == b", a.Equals((object)same), a, same);
        T("Vector2I.Equals_object_other_type", "false", a.Equals((object)"(7, -3)"));
        T("Vector2I.Equals_zero", "a == Vector2i.ZERO", zero.Equals(new Vector2I()), zero);
        // GetHashCode has no counterpart: equal vectors have equal hash codes.
        T("Vector2I.GetHashCode", "true", a.GetHashCode() == same.GetHashCode());

        T("Vector2I.ToString", "str(a)", a.ToString(), a);
        T("Vector2I.ToString_format", "\"(%03d, %03d)\" % [a.x, a.y]", new Vector2I(7, 42).ToString("D3"), new Vector2I(7, 42));
    }

    private void RunVector3()
    {
        Vector3 a = new Vector3(1.5f, -2f, 0.25f);
        Vector3 b = new Vector3(-0.5f, 4f, 3f);
        Vector3 c = new Vector3(2.25f, 0.75f, -1.5f);
        Vector3 d = new Vector3(-3f, 1.25f, 0.5f);
        // Unit vectors, computed here so that the engine gets exactly the same numbers.
        Vector3 n = new Vector3(2f, -1f, 2f) / 3f;
        Vector3 m = new Vector3(1f, 2f, -2f) / 3f;
        real_t w = 0.35f;

        // Construction, fields, indexer.
        T("Vector3.ctor", "Vector3(a, b, c)", new Vector3(1.5f, -2f, 0.25f), 1.5f, -2f, 0.25f);
        T("Vector3.X", "a.x", a.X, a);
        T("Vector3.Y", "a.y", a.Y, a);
        T("Vector3.Z", "a.z", a.Z, a);
        T("Vector3.indexer_get_0", "a[b]", a[0], a, 0);
        T("Vector3.indexer_get_1", "a[b]", a[1], a, 1);
        T("Vector3.indexer_get_2", "a[b]", a[2], a, 2);
        T("Vector3.indexer_get_axis", "a[Vector3.AXIS_Y]", a[(int)Vector3.Axis.Y], a);
        Vector3 set = a;
        set[0] = 7.5f;
        set[1] = -8.25f;
        set[2] = 9.125f;
        T("Vector3.indexer_set", "Vector3(a, b, c)", set, 7.5f, -8.25f, 9.125f);
        T("Vector3.Axis_X", "Vector3.AXIS_X", (long)Vector3.Axis.X);
        T("Vector3.Axis_Y", "Vector3.AXIS_Y", (long)Vector3.Axis.Y);
        T("Vector3.Axis_Z", "Vector3.AXIS_Z", (long)Vector3.Axis.Z);
        (real_t dx, real_t dy, real_t dz) = a;
        T("Vector3.Deconstruct", "a.x + 2.0 * a.y + 4.0 * a.z", dx + 2f * dy + 4f * dz, a);

        // Methods.
        T("Vector3.Abs", "a.abs()", a.Abs(), a);
        T("Vector3.AngleTo", "a.angle_to(b)", a.AngleTo(b), a, b);
        T("Vector3.Bounce", "a.bounce(b)", a.Bounce(n), a, n);
        T("Vector3.Ceil", "a.ceil()", new Vector3(1.5f, -2.5f, 0.25f).Ceil(), new Vector3(1.5f, -2.5f, 0.25f));
        T("Vector3.Clamp_vector", "a.clamp(b, c)", b.Clamp(new Vector3(-0.25f, 1f, -2f), new Vector3(1f, 3.5f, 2.5f)), b, new Vector3(-0.25f, 1f, -2f), new Vector3(1f, 3.5f, 2.5f));
        T("Vector3.Clamp_scalar", "a.clampf(b, c)", b.Clamp(-0.25f, 3.5f), b, -0.25f, 3.5f);
        T("Vector3.Cross", "a.cross(b)", a.Cross(b), a, b);
        T("Vector3.CubicInterpolate", "a.cubic_interpolate(b, c, d, 0.35)", a.CubicInterpolate(b, c, d, w), a, b, c, d);
        T("Vector3.CubicInterpolateInTime", "a.cubic_interpolate_in_time(b, c, d, 0.35, 1.0, -0.5, 1.75)", a.CubicInterpolateInTime(b, c, d, w, 1.0f, -0.5f, 1.75f), a, b, c, d);
        T("Vector3.BezierInterpolate", "a.bezier_interpolate(b, c, d, 0.35)", a.BezierInterpolate(b, c, d, w), a, b, c, d);
        T("Vector3.BezierDerivative", "a.bezier_derivative(b, c, d, 0.35)", a.BezierDerivative(b, c, d, w), a, b, c, d);
        T("Vector3.DirectionTo", "a.direction_to(b)", a.DirectionTo(b), a, b);
        T("Vector3.DistanceSquaredTo", "a.distance_squared_to(b)", a.DistanceSquaredTo(b), a, b);
        T("Vector3.DistanceTo", "a.distance_to(b)", a.DistanceTo(b), a, b);
        T("Vector3.Dot", "a.dot(b)", a.Dot(b), a, b);
        T("Vector3.Floor", "a.floor()", new Vector3(1.5f, -2.5f, 0.25f).Floor(), new Vector3(1.5f, -2.5f, 0.25f));
        T("Vector3.Inverse", "a.inverse()", a.Inverse(), a);
        T("Vector3.IsFinite_true", "a.is_finite()", a.IsFinite(), a);
        T("Vector3.IsFinite_false", "Vector3(1.0, INF, 0.0).is_finite()", new Vector3(1f, Mathf.Inf, 0f).IsFinite());
        T("Vector3.IsNormalized_true", "a.is_normalized()", n.IsNormalized(), n);
        T("Vector3.IsNormalized_false", "a.is_normalized()", a.IsNormalized(), a);
        T("Vector3.Length", "a.length()", a.Length(), a);
        T("Vector3.LengthSquared", "a.length_squared()", a.LengthSquared(), a);
        T("Vector3.Lerp", "a.lerp(b, c)", a.Lerp(b, w), a, b, w);
        T("Vector3.LimitLength_default", "a.limit_length()", a.LimitLength(), a);
        T("Vector3.LimitLength", "a.limit_length(b)", b.LimitLength(2.5f), b, 2.5f);
        T("Vector3.LimitLength_longer", "a.limit_length(b)", a.LimitLength(10f), a, 10f);
        T("Vector3.Max_vector", "a.max(b)", a.Max(b), a, b);
        T("Vector3.Max_scalar", "a.maxf(b)", a.Max(0.5f), a, 0.5f);
        T("Vector3.Min_vector", "a.min(b)", a.Min(b), a, b);
        T("Vector3.Min_scalar", "a.minf(b)", a.Min(0.5f), a, 0.5f);
        T("Vector3.MaxAxisIndex_a", "a.max_axis_index()", (long)a.MaxAxisIndex(), a);
        T("Vector3.MaxAxisIndex_b", "a.max_axis_index()", (long)b.MaxAxisIndex(), b);
        T("Vector3.MaxAxisIndex_c", "a.max_axis_index()", (long)new Vector3(1f, 2f, 5f).MaxAxisIndex(), new Vector3(1f, 2f, 5f));
        T("Vector3.MaxAxisIndex_equal", "a.max_axis_index()", (long)new Vector3(2f, 2f, 2f).MaxAxisIndex(), new Vector3(2f, 2f, 2f));
        T("Vector3.MinAxisIndex_a", "a.min_axis_index()", (long)a.MinAxisIndex(), a);
        T("Vector3.MinAxisIndex_b", "a.min_axis_index()", (long)b.MinAxisIndex(), b);
        T("Vector3.MinAxisIndex_c", "a.min_axis_index()", (long)new Vector3(3f, 2f, -5f).MinAxisIndex(), new Vector3(3f, 2f, -5f));
        T("Vector3.MinAxisIndex_equal", "a.min_axis_index()", (long)new Vector3(2f, 2f, 2f).MinAxisIndex(), new Vector3(2f, 2f, 2f));
        T("Vector3.MoveToward", "a.move_toward(b, c)", a.MoveToward(b, 1.25f), a, b, 1.25f);
        T("Vector3.MoveToward_reached", "a.move_toward(b, c)", a.MoveToward(b, 100f), a, b, 100f);
        T("Vector3.Normalized", "a.normalized()", a.Normalized(), a);
        T("Vector3.Normalized_zero", "a.normalized()", new Vector3(0f, 0f, 0f).Normalized(), new Vector3(0f, 0f, 0f));
        T("Vector3.Outer", "a.outer(b)", a.Outer(b), a, b);
        T("Vector3.PosMod_scalar", "a.posmod(b)", a.PosMod(0.75f), a, 0.75f);
        T("Vector3.PosMod_vector", "a.posmodv(b)", a.PosMod(new Vector3(0.75f, 1.5f, -0.2f)), a, new Vector3(0.75f, 1.5f, -0.2f));
        T("Vector3.Project", "a.project(b)", a.Project(b), a, b);
        T("Vector3.Reflect", "a.reflect(b)", a.Reflect(n), a, n);
        T("Vector3.Rotated", "a.rotated(b, c)", a.Rotated(n, 0.7f), a, n, 0.7f);
        T("Vector3.Rotated_negative", "a.rotated(b, c)", b.Rotated(m, -2.2f), b, m, -2.2f);
        T("Vector3.Round", "a.round()", new Vector3(1.5f, -2.5f, 0.25f).Round(), new Vector3(1.5f, -2.5f, 0.25f));
        T("Vector3.Round_halves", "a.round()", new Vector3(2.5f, -0.5f, 3.5f).Round(), new Vector3(2.5f, -0.5f, 3.5f));
        T("Vector3.Sign", "a.sign()", new Vector3(1.5f, -2f, 0f).Sign(), new Vector3(1.5f, -2f, 0f));
        T("Vector3.SignedAngleTo", "a.signed_angle_to(b, c)", a.SignedAngleTo(b, c), a, b, c);
        T("Vector3.SignedAngleTo_negative", "a.signed_angle_to(b, c)", a.SignedAngleTo(b, -c), a, b, -c);
        T("Vector3.Slerp", "a.slerp(b, c)", a.Slerp(b, w), a, b, w);
        T("Vector3.Slerp_unit", "a.slerp(b, c)", n.Slerp(m, 0.8f), n, m, 0.8f);
        T("Vector3.Slerp_colinear", "a.slerp(b, c)", a.Slerp(a * 2f, w), a, a * 2f, w);
        T("Vector3.Slerp_zero", "a.slerp(b, c)", new Vector3(0f, 0f, 0f).Slerp(b, w), new Vector3(0f, 0f, 0f), b, w);
        T("Vector3.Slide", "a.slide(b)", a.Slide(n), a, n);
        T("Vector3.Snapped_vector", "a.snapped(b)", new Vector3(1.4f, -2.3f, 0.3f).Snapped(new Vector3(0.5f, 0.25f, 0f)), new Vector3(1.4f, -2.3f, 0.3f), new Vector3(0.5f, 0.25f, 0f));
        T("Vector3.Snapped_scalar", "a.snappedf(b)", new Vector3(1.4f, -2.3f, 0.3f).Snapped(0.75f), new Vector3(1.4f, -2.3f, 0.3f), 0.75f);
        T("Vector3.OctahedronEncode", "a.octahedron_encode()", n.OctahedronEncode(), n);
        T("Vector3.OctahedronEncode_negative_z", "a.octahedron_encode()", m.OctahedronEncode(), m);
        T("Vector3.OctahedronDecode", "Vector3.octahedron_decode(a)", Vector3.OctahedronDecode(new Vector2(0.3f, 0.7f)), new Vector2(0.3f, 0.7f));
        T("Vector3.OctahedronDecode_negative_z", "Vector3.octahedron_decode(a)", Vector3.OctahedronDecode(new Vector2(0.05f, 0.9f)), new Vector2(0.05f, 0.9f));
        T("Vector3.OctahedronDecode_roundtrip", "Vector3.octahedron_decode(a.octahedron_encode())", Vector3.OctahedronDecode(m.OctahedronEncode()), m);

        // Constants.
        T("Vector3.Zero", "Vector3.ZERO", Vector3.Zero);
        T("Vector3.One", "Vector3.ONE", Vector3.One);
        T("Vector3.Inf", "Vector3.INF.x == INF and Vector3.INF.y == INF and Vector3.INF.z == INF", real_t.IsPositiveInfinity(Vector3.Inf.X) && real_t.IsPositiveInfinity(Vector3.Inf.Y) && real_t.IsPositiveInfinity(Vector3.Inf.Z));
        T("Vector3.Up", "Vector3.UP", Vector3.Up);
        T("Vector3.Down", "Vector3.DOWN", Vector3.Down);
        T("Vector3.Right", "Vector3.RIGHT", Vector3.Right);
        T("Vector3.Left", "Vector3.LEFT", Vector3.Left);
        T("Vector3.Forward", "Vector3.FORWARD", Vector3.Forward);
        T("Vector3.Back", "Vector3.BACK", Vector3.Back);
        T("Vector3.ModelLeft", "Vector3.MODEL_LEFT", Vector3.ModelLeft);
        T("Vector3.ModelRight", "Vector3.MODEL_RIGHT", Vector3.ModelRight);
        T("Vector3.ModelTop", "Vector3.MODEL_TOP", Vector3.ModelTop);
        T("Vector3.ModelBottom", "Vector3.MODEL_BOTTOM", Vector3.ModelBottom);
        T("Vector3.ModelFront", "Vector3.MODEL_FRONT", Vector3.ModelFront);
        T("Vector3.ModelRear", "Vector3.MODEL_REAR", Vector3.ModelRear);

        // Operators.
        T("Vector3.op_Addition", "a + b", a + b, a, b);
        T("Vector3.op_Subtraction", "a - b", a - b, a, b);
        T("Vector3.op_UnaryPlus", "+a", +a, a);
        T("Vector3.op_UnaryNegation", "-a", -a, a);
        T("Vector3.op_Multiply_scalar", "a * b", a * 2.5f, a, 2.5f);
        T("Vector3.op_Multiply_scalar_left", "a * b", -1.75f * a, -1.75f, a);
        T("Vector3.op_Multiply_vector", "a * b", a * b, a, b);
        T("Vector3.op_Division_scalar", "a / b", a / 2.5f, a, 2.5f);
        T("Vector3.op_Division_vector", "a / b", a / b, a, b);
        // GDScript has no % for Vector3: the engine's fmod is the same operation (the sign follows the dividend).
        T("Vector3.op_Modulus_scalar", "Vector3(fmod(a.x, b), fmod(a.y, b), fmod(a.z, b))", a % 0.75f, a, 0.75f);
        T("Vector3.op_Modulus_vector", "Vector3(fmod(a.x, b.x), fmod(a.y, b.y), fmod(a.z, b.z))", b % new Vector3(0.75f, -1.5f, 0.4f), b, new Vector3(0.75f, -1.5f, 0.4f));
        Vector3 a2 = new Vector3(1.5f, -2f, 0.25f);
        Vector3 sameX = new Vector3(1.5f, 3f, -1f);
        Vector3 sameXY = new Vector3(1.5f, -2f, 0.5f);
        T("Vector3.op_Equality_true", "a == b", a == a2, a, a2);
        T("Vector3.op_Equality_false", "a == b", a == sameXY, a, sameXY);
        T("Vector3.op_Inequality_true", "a != b", a != sameXY, a, sameXY);
        T("Vector3.op_Inequality_false", "a != b", a != a2, a, a2);
        T("Vector3.op_LessThan_x", "a < b", a < b, a, b);
        T("Vector3.op_LessThan_y", "a < b", a < sameX, a, sameX);
        T("Vector3.op_LessThan_z", "a < b", a < sameXY, a, sameXY);
        T("Vector3.op_LessThan_equal", "a < b", a < a2, a, a2);
        T("Vector3.op_GreaterThan_x", "a > b", a > b, a, b);
        T("Vector3.op_GreaterThan_y", "a > b", sameX > a, sameX, a);
        T("Vector3.op_GreaterThan_z", "a > b", a > sameXY, a, sameXY);
        T("Vector3.op_GreaterThan_equal", "a > b", a > a2, a, a2);
        T("Vector3.op_LessThanOrEqual_x", "a <= b", a <= b, a, b);
        T("Vector3.op_LessThanOrEqual_y", "a <= b", sameX <= a, sameX, a);
        T("Vector3.op_LessThanOrEqual_z", "a <= b", a <= sameXY, a, sameXY);
        T("Vector3.op_LessThanOrEqual_equal", "a <= b", a <= a2, a, a2);
        T("Vector3.op_GreaterThanOrEqual_x", "a >= b", a >= b, a, b);
        T("Vector3.op_GreaterThanOrEqual_y", "a >= b", a >= sameX, a, sameX);
        T("Vector3.op_GreaterThanOrEqual_z", "a >= b", sameXY >= a, sameXY, a);
        T("Vector3.op_GreaterThanOrEqual_equal", "a >= b", a >= a2, a, a2);

        // Equality and approximate comparisons.
        T("Vector3.Equals_true", "a == b", a.Equals(a2), a, a2);
        T("Vector3.Equals_false", "a == b", a.Equals(b), a, b);
        T("Vector3.Equals_object_true", "a == b", a.Equals((object)a2), a, a2);
        T("Vector3.Equals_object_false", "a == b", a.Equals((object)sameX), a, sameX);
        T("Vector3.Equals_object_other_type", "false", a.Equals((object)"text"));
        T("Vector3.IsEqualApprox_true", "a.is_equal_approx(b)", a.IsEqualApprox(a2), a, a2);
        T("Vector3.IsEqualApprox_false", "a.is_equal_approx(b)", a.IsEqualApprox(a + new Vector3(0f, 0.01f, 0f)), a, a + new Vector3(0f, 0.01f, 0f));
        T("Vector3.IsZeroApprox_true", "a.is_zero_approx()", new Vector3(1e-20f, 0f, -1e-20f).IsZeroApprox(), new Vector3(1e-20f, 0f, -1e-20f));
        T("Vector3.IsZeroApprox_false", "a.is_zero_approx()", new Vector3(0f, 0.01f, 0f).IsZeroApprox(), new Vector3(0f, 0.01f, 0f));
        // The same value gives the same hash; GDScript has no counterpart of the hash value itself.
        T("Vector3.GetHashCode", "a == b", a.GetHashCode() == a2.GetHashCode(), a, a2);
        // ToString() and ToString(format) are not compared: the engine writes "(1.5, -2.0, 0.25)" (a ".0" on
        // whole numbers), and .NET follows the culture of the thread.
    }

    private void RunVector3I()
    {
        Vector3I a = new Vector3I(7, -3, 12);
        Vector3I b = new Vector3I(-2, 5, 4);

        // Construction, fields, indexer.
        T("Vector3I.ctor", "Vector3i(a, b, c)", new Vector3I(7, -3, 12), 7, -3, 12);
        T("Vector3I.X", "a.x", a.X, a);
        T("Vector3I.Y", "a.y", a.Y, a);
        T("Vector3I.Z", "a.z", a.Z, a);
        T("Vector3I.indexer_get_0", "a[b]", a[0], a, 0);
        T("Vector3I.indexer_get_1", "a[b]", a[1], a, 1);
        T("Vector3I.indexer_get_2", "a[b]", a[2], a, 2);
        T("Vector3I.indexer_get_axis", "a[Vector3i.AXIS_Z]", a[(int)Vector3I.Axis.Z], a);
        Vector3I set = a;
        set[0] = 21;
        set[1] = -22;
        set[2] = 23;
        T("Vector3I.indexer_set", "Vector3i(a, b, c)", set, 21, -22, 23);
        T("Vector3I.Axis_X", "Vector3i.AXIS_X", (long)Vector3I.Axis.X);
        T("Vector3I.Axis_Y", "Vector3i.AXIS_Y", (long)Vector3I.Axis.Y);
        T("Vector3I.Axis_Z", "Vector3i.AXIS_Z", (long)Vector3I.Axis.Z);
        (int dx, int dy, int dz) = a;
        T("Vector3I.Deconstruct", "a.x + 100 * a.y + 10000 * a.z", dx + 100 * dy + 10000 * dz, a);

        // Methods.
        T("Vector3I.Abs", "a.abs()", a.Abs(), a);
        T("Vector3I.Clamp_vector", "a.clamp(b, c)", a.Clamp(new Vector3I(-1, 0, 2), new Vector3I(5, 4, 9)), a, new Vector3I(-1, 0, 2), new Vector3I(5, 4, 9));
        T("Vector3I.Clamp_scalar", "a.clampi(b, c)", a.Clamp(-1, 9), a, -1, 9);
        T("Vector3I.DistanceSquaredTo", "a.distance_squared_to(b)", a.DistanceSquaredTo(b), a, b);
        T("Vector3I.DistanceTo", "a.distance_to(b)", a.DistanceTo(b), a, b);
        T("Vector3I.Length", "a.length()", a.Length(), a);
        T("Vector3I.Length_large", "a.length()", new Vector3I(40000, -30000, 20000).Length(), new Vector3I(40000, -30000, 20000));
        T("Vector3I.LengthSquared", "a.length_squared()", a.LengthSquared(), a);
        T("Vector3I.Max_vector", "a.max(b)", a.Max(b), a, b);
        T("Vector3I.Max_scalar", "a.maxi(b)", a.Max(5), a, 5);
        T("Vector3I.Min_vector", "a.min(b)", a.Min(b), a, b);
        T("Vector3I.Min_scalar", "a.mini(b)", a.Min(5), a, 5);
        T("Vector3I.MaxAxisIndex_a", "a.max_axis_index()", (long)a.MaxAxisIndex(), a);
        T("Vector3I.MaxAxisIndex_b", "a.max_axis_index()", (long)b.MaxAxisIndex(), b);
        T("Vector3I.MaxAxisIndex_c", "a.max_axis_index()", (long)new Vector3I(9, 2, 5).MaxAxisIndex(), new Vector3I(9, 2, 5));
        T("Vector3I.MaxAxisIndex_equal", "a.max_axis_index()", (long)new Vector3I(2, 2, 2).MaxAxisIndex(), new Vector3I(2, 2, 2));
        T("Vector3I.MinAxisIndex_a", "a.min_axis_index()", (long)a.MinAxisIndex(), a);
        T("Vector3I.MinAxisIndex_b", "a.min_axis_index()", (long)b.MinAxisIndex(), b);
        T("Vector3I.MinAxisIndex_c", "a.min_axis_index()", (long)new Vector3I(3, 2, -5).MinAxisIndex(), new Vector3I(3, 2, -5));
        T("Vector3I.MinAxisIndex_equal", "a.min_axis_index()", (long)new Vector3I(2, 2, 2).MinAxisIndex(), new Vector3I(2, 2, 2));
        T("Vector3I.Sign", "a.sign()", new Vector3I(7, -3, 0).Sign(), new Vector3I(7, -3, 0));
        // The inputs are not halfway between two multiples of the step.
        T("Vector3I.Snapped_vector", "a.snapped(b)", a.Snapped(new Vector3I(5, 4, 0)), a, new Vector3I(5, 4, 0));
        T("Vector3I.Snapped_scalar", "a.snappedi(b)", a.Snapped(4), a, 4);

        // Constants.
        T("Vector3I.MinValue", "Vector3i.MIN", Vector3I.MinValue);
        T("Vector3I.MaxValue", "Vector3i.MAX", Vector3I.MaxValue);
        T("Vector3I.Zero", "Vector3i.ZERO", Vector3I.Zero);
        T("Vector3I.One", "Vector3i.ONE", Vector3I.One);
        T("Vector3I.Up", "Vector3i.UP", Vector3I.Up);
        T("Vector3I.Down", "Vector3i.DOWN", Vector3I.Down);
        T("Vector3I.Right", "Vector3i.RIGHT", Vector3I.Right);
        T("Vector3I.Left", "Vector3i.LEFT", Vector3I.Left);
        T("Vector3I.Forward", "Vector3i.FORWARD", Vector3I.Forward);
        T("Vector3I.Back", "Vector3i.BACK", Vector3I.Back);

        // Operators.
        T("Vector3I.op_Addition", "a + b", a + b, a, b);
        T("Vector3I.op_Subtraction", "a - b", a - b, a, b);
        T("Vector3I.op_UnaryPlus", "+a", +a, a);
        T("Vector3I.op_UnaryNegation", "-a", -a, a);
        T("Vector3I.op_Multiply_scalar", "a * b", a * 3, a, 3);
        T("Vector3I.op_Multiply_scalar_left", "a * b", -4 * a, -4, a);
        T("Vector3I.op_Multiply_vector", "a * b", a * b, a, b);
        T("Vector3I.op_Division_scalar", "a / b", a / 2, a, 2);
        T("Vector3I.op_Division_vector", "a / b", a / b, a, b);
        T("Vector3I.op_Modulus_scalar", "a % b", a % 5, a, 5);
        T("Vector3I.op_Modulus_vector", "a % b", a % b, a, b);
        Vector3I a2 = new Vector3I(7, -3, 12);
        Vector3I sameX = new Vector3I(7, 4, -1);
        Vector3I sameXY = new Vector3I(7, -3, 13);
        T("Vector3I.op_Equality_true", "a == b", a == a2, a, a2);
        T("Vector3I.op_Equality_false", "a == b", a == sameXY, a, sameXY);
        T("Vector3I.op_Inequality_true", "a != b", a != sameXY, a, sameXY);
        T("Vector3I.op_Inequality_false", "a != b", a != a2, a, a2);
        T("Vector3I.op_LessThan_x", "a < b", a < b, a, b);
        T("Vector3I.op_LessThan_y", "a < b", a < sameX, a, sameX);
        T("Vector3I.op_LessThan_z", "a < b", a < sameXY, a, sameXY);
        T("Vector3I.op_LessThan_equal", "a < b", a < a2, a, a2);
        T("Vector3I.op_GreaterThan_x", "a > b", a > b, a, b);
        T("Vector3I.op_GreaterThan_y", "a > b", sameX > a, sameX, a);
        T("Vector3I.op_GreaterThan_z", "a > b", a > sameXY, a, sameXY);
        T("Vector3I.op_GreaterThan_equal", "a > b", a > a2, a, a2);
        T("Vector3I.op_LessThanOrEqual_x", "a <= b", a <= b, a, b);
        T("Vector3I.op_LessThanOrEqual_y", "a <= b", sameX <= a, sameX, a);
        T("Vector3I.op_LessThanOrEqual_z", "a <= b", a <= sameXY, a, sameXY);
        T("Vector3I.op_LessThanOrEqual_equal", "a <= b", a <= a2, a, a2);
        T("Vector3I.op_GreaterThanOrEqual_x", "a >= b", a >= b, a, b);
        T("Vector3I.op_GreaterThanOrEqual_y", "a >= b", a >= sameX, a, sameX);
        T("Vector3I.op_GreaterThanOrEqual_z", "a >= b", sameXY >= a, sameXY, a);
        T("Vector3I.op_GreaterThanOrEqual_equal", "a >= b", a >= a2, a, a2);

        // Conversions.
        Vector3 asVector3 = a;
        T("Vector3I.op_Implicit_Vector3", "Vector3(a)", asVector3, a);
        T("Vector3I.op_Explicit_Vector3I", "Vector3i(a)", (Vector3I)new Vector3(1.75f, -2.75f, 0.25f), new Vector3(1.75f, -2.75f, 0.25f));

        // Equality, hash, text.
        T("Vector3I.Equals_true", "a == b", a.Equals(a2), a, a2);
        T("Vector3I.Equals_false", "a == b", a.Equals(b), a, b);
        T("Vector3I.Equals_object_true", "a == b", a.Equals((object)a2), a, a2);
        T("Vector3I.Equals_object_false", "a == b", a.Equals((object)sameX), a, sameX);
        T("Vector3I.Equals_object_other_type", "false", a.Equals((object)"text"));
        // The same value gives the same hash; GDScript has no counterpart of the hash value itself.
        T("Vector3I.GetHashCode", "a == b", a.GetHashCode() == a2.GetHashCode(), a, a2);
        T("Vector3I.ToString", "str(a)", a.ToString(), a);
        T("Vector3I.ToString_format", "\"(%03d, %03d, %03d)\" % [a.x, a.y, a.z]", new Vector3I(7, 3, 12).ToString("D3"), new Vector3I(7, 3, 12));
    }

    private void RunVector4()
    {
        // All components are exact in binary, so 32 and 64 bit floats see the same inputs.
        Vector4 a = new Vector4(1.5f, -2.25f, 0.75f, 4f);
        Vector4 b = new Vector4(-0.5f, 3f, 2.5f, -1.25f);
        Vector4 c = new Vector4(2f, -1f, 0.25f, 6f);
        Vector4 d = new Vector4(-3f, 0.5f, 1.75f, -2f);

        // Constructor, fields, indexer, Deconstruct, Axis.
        T("Vector4.ctor", "Vector4(1.5, -2.25, 0.75, 4.0)", new Vector4(1.5f, -2.25f, 0.75f, 4f));
        T("Vector4.default", "Vector4()", default(Vector4));
        T("Vector4.X", "a.x", a.X, a);
        T("Vector4.Y", "a.y", a.Y, a);
        T("Vector4.Z", "a.z", a.Z, a);
        T("Vector4.W", "a.w", a.W, a);
        T("Vector4.indexer_get_0", "a[0]", a[0], a);
        T("Vector4.indexer_get_1", "a[1]", a[1], a);
        T("Vector4.indexer_get_2", "a[2]", a[2], a);
        T("Vector4.indexer_get_3", "a[3]", a[3], a);
        Vector4 set = a;
        set[0] = 7.5f;
        set[1] = -8.5f;
        set[2] = 9.25f;
        set[3] = -10.75f;
        T("Vector4.indexer_set", "Vector4(7.5, -8.5, 9.25, -10.75)", set);
        Vector4 setAxis = a;
        setAxis[(int)Vector4.Axis.Z] = 5f;
        T("Vector4.indexer_set_axis", "Vector4(a.x, a.y, 5.0, a.w)", setAxis, a);
        var (dx, dy, dz, dw) = a;
        T("Vector4.Deconstruct", "a.x + a.y * 2.0 + a.z * 4.0 + a.w * 8.0", dx + dy * 2f + dz * 4f + dw * 8f, a);
        T("Vector4.Axis_X", "Vector4.AXIS_X", (long)Vector4.Axis.X);
        T("Vector4.Axis_Y", "Vector4.AXIS_Y", (long)Vector4.Axis.Y);
        T("Vector4.Axis_Z", "Vector4.AXIS_Z", (long)Vector4.Axis.Z);
        T("Vector4.Axis_W", "Vector4.AXIS_W", (long)Vector4.Axis.W);

        // Static properties. Inf is checked by its parts, because an infinite result cannot be compared.
        T("Vector4.Zero", "Vector4.ZERO", Vector4.Zero);
        T("Vector4.One", "Vector4.ONE", Vector4.One);
        Vector4 inf = Vector4.Inf;
        T("Vector4.Inf", "is_inf(Vector4.INF.x) and is_inf(Vector4.INF.y) and is_inf(Vector4.INF.z) and is_inf(Vector4.INF.w) and Vector4.INF.x > 0.0",
            Mathf.IsInf(inf.X) && Mathf.IsInf(inf.Y) && Mathf.IsInf(inf.Z) && Mathf.IsInf(inf.W) && inf.X > 0f);

        // Methods.
        T("Vector4.Abs", "a.abs()", a.Abs(), a);
        T("Vector4.Ceil", "a.ceil()", new Vector4(1.5f, -2.25f, 0.75f, -0.5f).Ceil(), new Vector4(1.5f, -2.25f, 0.75f, -0.5f));
        Vector4 min = new Vector4(-1f, -1f, 1f, 0f);
        Vector4 max = new Vector4(1f, 2f, 3f, 3f);
        T("Vector4.Clamp_vector", "a.clamp(b, c)", a.Clamp(min, max), a, min, max);
        T("Vector4.Clamp_scalar", "a.clampf(b, c)", a.Clamp(-1.25f, 2.5f), a, -1.25f, 2.5f);
        T("Vector4.CubicInterpolate", "a.cubic_interpolate(b, c, d, 0.3)", a.CubicInterpolate(b, c, d, 0.3f), a, b, c, d);
        T("Vector4.CubicInterpolateInTime", "a.cubic_interpolate_in_time(b, c, d, 0.3, 0.8, -0.5, 1.6)",
            a.CubicInterpolateInTime(b, c, d, 0.3f, 0.8f, -0.5f, 1.6f), a, b, c, d);
        T("Vector4.DirectionTo", "a.direction_to(b)", a.DirectionTo(b), a, b);
        T("Vector4.DirectionTo_same", "a.direction_to(b)", a.DirectionTo(a), a, a);
        T("Vector4.DistanceSquaredTo", "a.distance_squared_to(b)", a.DistanceSquaredTo(b), a, b);
        T("Vector4.DistanceTo", "a.distance_to(b)", a.DistanceTo(b), a, b);
        T("Vector4.Dot", "a.dot(b)", a.Dot(b), a, b);
        T("Vector4.Floor", "a.floor()", new Vector4(1.5f, -2.25f, 0.75f, -0.5f).Floor(), new Vector4(1.5f, -2.25f, 0.75f, -0.5f));
        T("Vector4.Inverse", "a.inverse()", a.Inverse(), a);
        T("Vector4.IsFinite_true", "a.is_finite()", a.IsFinite(), a);
        T("Vector4.IsFinite_inf", "Vector4.INF.is_finite()", Vector4.Inf.IsFinite());
        T("Vector4.IsFinite_one_inf", "Vector4(1.0, 2.0, INF, 4.0).is_finite()", new Vector4(1f, 2f, float.PositiveInfinity, 4f).IsFinite());
        T("Vector4.IsFinite_nan", "Vector4(1.0, NAN, 3.0, 4.0).is_finite()", new Vector4(1f, float.NaN, 3f, 4f).IsFinite());
        T("Vector4.IsNormalized_true", "a.normalized().is_normalized()", a.Normalized().IsNormalized(), a);
        T("Vector4.IsNormalized_false", "a.is_normalized()", a.IsNormalized(), a);
        T("Vector4.IsNormalized_axis", "a.is_normalized()", new Vector4(0f, 0f, -1f, 0f).IsNormalized(), new Vector4(0f, 0f, -1f, 0f));
        T("Vector4.Length", "a.length()", a.Length(), a);
        T("Vector4.LengthSquared", "a.length_squared()", a.LengthSquared(), a);
        T("Vector4.Lerp", "a.lerp(b, c)", a.Lerp(b, 0.3f), a, b, 0.3f);
        T("Vector4.Lerp_outside", "a.lerp(b, c)", a.Lerp(b, -1.5f), a, b, -1.5f);
        T("Vector4.Max_vector", "a.max(b)", a.Max(b), a, b);
        T("Vector4.Max_scalar", "a.maxf(b)", a.Max(1f), a, 1f);
        T("Vector4.Min_vector", "a.min(b)", a.Min(b), a, b);
        T("Vector4.Min_scalar", "a.minf(b)", a.Min(1f), a, 1f);
        T("Vector4.MaxAxisIndex", "a.max_axis_index()", (long)a.MaxAxisIndex(), a);
        T("Vector4.MaxAxisIndex_b", "a.max_axis_index()", (long)b.MaxAxisIndex(), b);
        T("Vector4.MaxAxisIndex_tie", "a.max_axis_index()", (long)new Vector4(2f, 2f, 2f, 2f).MaxAxisIndex(), new Vector4(2f, 2f, 2f, 2f));
        T("Vector4.MinAxisIndex", "a.min_axis_index()", (long)a.MinAxisIndex(), a);
        T("Vector4.MinAxisIndex_b", "a.min_axis_index()", (long)b.MinAxisIndex(), b);
        T("Vector4.MinAxisIndex_tie", "a.min_axis_index()", (long)new Vector4(2f, 2f, 2f, 2f).MinAxisIndex(), new Vector4(2f, 2f, 2f, 2f));
        T("Vector4.Normalized", "a.normalized()", a.Normalized(), a);
        T("Vector4.Normalized_zero", "Vector4().normalized()", new Vector4(0f, 0f, 0f, 0f).Normalized());
        T("Vector4.PosMod_scalar", "a.posmod(b)", a.PosMod(1.25f), a, 1.25f);
        T("Vector4.PosMod_scalar_negative", "a.posmod(b)", a.PosMod(-1.25f), a, -1.25f);
        T("Vector4.PosMod_vector", "a.posmodv(b)", a.PosMod(b), a, b);
        T("Vector4.Round_halves", "a.round()", new Vector4(2.5f, -2.5f, 0.5f, -1.5f).Round(), new Vector4(2.5f, -2.5f, 0.5f, -1.5f));
        T("Vector4.Round", "a.round()", new Vector4(2.4f, -2.6f, 0.49f, -0.51f).Round(), new Vector4(2.4f, -2.6f, 0.49f, -0.51f));
        T("Vector4.Sign", "a.sign()", new Vector4(1.5f, -2.25f, 0f, 4f).Sign(), new Vector4(1.5f, -2.25f, 0f, 4f));
        Vector4 toSnap = new Vector4(1.3f, -2.6f, 0.74f, 4.1f);
        Vector4 step = new Vector4(0.5f, 0.25f, 0.1f, 2f);
        T("Vector4.Snapped_vector", "a.snapped(b)", toSnap.Snapped(step), toSnap, step);
        T("Vector4.Snapped_vector_zero_step", "a.snapped(b)", toSnap.Snapped(new Vector4(0.5f, 0f, 0.1f, 0f)), toSnap, new Vector4(0.5f, 0f, 0.1f, 0f));
        T("Vector4.Snapped_scalar", "a.snappedf(b)", toSnap.Snapped(0.25f), toSnap, 0.25f);

        // Operators.
        T("Vector4.op_Addition", "a + b", a + b, a, b);
        T("Vector4.op_Subtraction", "a - b", a - b, a, b);
        T("Vector4.op_UnaryPlus", "+a", +a, a);
        T("Vector4.op_UnaryNegation", "-a", -a, a);
        T("Vector4.op_Multiply_scalar", "a * b", a * 2.5f, a, 2.5f);
        T("Vector4.op_Multiply_scalar_left", "a * b", 2.5f * a, 2.5f, a);
        T("Vector4.op_Multiply_vector", "a * b", a * b, a, b);
        T("Vector4.op_Division_scalar", "a / b", a / 2.5f, a, 2.5f);
        T("Vector4.op_Division_vector", "a / b", a / b, a, b);
        // GDScript has no % for Vector4: the remainder with the sign of the dividend is fmod.
        T("Vector4.op_Modulus_scalar", "Vector4(fmod(a.x, b), fmod(a.y, b), fmod(a.z, b), fmod(a.w, b))", a % 1.25f, a, 1.25f);
        T("Vector4.op_Modulus_vector", "Vector4(fmod(a.x, b.x), fmod(a.y, b.y), fmod(a.z, b.z), fmod(a.w, b.w))", a % b, a, b);

        Vector4 same = new Vector4(1.5f, -2.25f, 0.75f, 4f);
        Vector4 lastBigger = new Vector4(1.5f, -2.25f, 0.75f, 4.5f);
        Vector4 thirdSmaller = new Vector4(1.5f, -2.25f, 0.5f, 9f);
        Vector4 secondBigger = new Vector4(1.5f, -2f, 0f, 0f);
        T("Vector4.op_Equality_true", "a == b", a == same, a, same);
        T("Vector4.op_Equality_false", "a == b", a == lastBigger, a, lastBigger);
        T("Vector4.op_Inequality_true", "a != b", a != lastBigger, a, lastBigger);
        T("Vector4.op_Inequality_false", "a != b", a != same, a, same);
        T("Vector4.op_LessThan_x", "a < b", a < b, a, b);
        T("Vector4.op_LessThan_y", "a < b", a < secondBigger, a, secondBigger);
        T("Vector4.op_LessThan_z", "a < b", a < thirdSmaller, a, thirdSmaller);
        T("Vector4.op_LessThan_w", "a < b", a < lastBigger, a, lastBigger);
        T("Vector4.op_LessThan_same", "a < b", a < same, a, same);
        T("Vector4.op_GreaterThan_x", "a > b", a > b, a, b);
        T("Vector4.op_GreaterThan_y", "a > b", a > secondBigger, a, secondBigger);
        T("Vector4.op_GreaterThan_z", "a > b", a > thirdSmaller, a, thirdSmaller);
        T("Vector4.op_GreaterThan_w", "a > b", a > lastBigger, a, lastBigger);
        T("Vector4.op_GreaterThan_same", "a > b", a > same, a, same);
        T("Vector4.op_LessThanOrEqual_x", "a <= b", a <= b, a, b);
        T("Vector4.op_LessThanOrEqual_y", "a <= b", a <= secondBigger, a, secondBigger);
        T("Vector4.op_LessThanOrEqual_z", "a <= b", a <= thirdSmaller, a, thirdSmaller);
        T("Vector4.op_LessThanOrEqual_w", "a <= b", a <= lastBigger, a, lastBigger);
        T("Vector4.op_LessThanOrEqual_same", "a <= b", a <= same, a, same);
        T("Vector4.op_GreaterThanOrEqual_x", "a >= b", a >= b, a, b);
        T("Vector4.op_GreaterThanOrEqual_y", "a >= b", a >= secondBigger, a, secondBigger);
        T("Vector4.op_GreaterThanOrEqual_z", "a >= b", a >= thirdSmaller, a, thirdSmaller);
        T("Vector4.op_GreaterThanOrEqual_w", "a >= b", a >= lastBigger, a, lastBigger);
        T("Vector4.op_GreaterThanOrEqual_same", "a >= b", a >= same, a, same);

        // Equality, approximate equality, hash code.
        T("Vector4.Equals_true", "a == b", a.Equals(same), a, same);
        T("Vector4.Equals_false", "a == b", a.Equals(lastBigger), a, lastBigger);
        object boxed = same;
        T("Vector4.Equals_object_true", "a == b", a.Equals(boxed), a, same);
        object boxedOther = lastBigger;
        T("Vector4.Equals_object_false", "a == b", a.Equals(boxedOther), a, lastBigger);
        T("Vector4.Equals_object_other_type", "false", a.Equals("(1.5, -2.25, 0.75, 4)"));
        T("Vector4.GetHashCode", "a == b", a.GetHashCode() == same.GetHashCode(), a, same);

        // A difference of a few units in the last place: equal in 32 bit, and within every tolerance in 64 bit.
        Vector4 near = a;
        near.X += near.X * 2e-16f;
        near.W -= near.W * 2e-16f;
        T("Vector4.IsEqualApprox_true", "a.is_equal_approx(b)", a.IsEqualApprox(near), a, near);
        T("Vector4.IsEqualApprox_false", "a.is_equal_approx(b)", a.IsEqualApprox(lastBigger), a, lastBigger);
        Vector4 tiny = new Vector4(1e-16f, -1e-16f, 0f, 1e-17f);
        T("Vector4.IsZeroApprox_true", "a.is_zero_approx()", tiny.IsZeroApprox(), tiny);
        T("Vector4.IsZeroApprox_false", "a.is_zero_approx()", new Vector4(0f, 0f, 0.01f, 0f).IsZeroApprox(), new Vector4(0f, 0f, 0.01f, 0f));

        // ToString() has no test: the engine writes "(1.5, -2.25, 0.75, 4.0)", and float.ToString() follows the culture.
        // The conversions to and from Vector4I are tested in RunVector4I.
    }

    private void RunVector4I()
    {
        Vector4I a = new Vector4I(7, -3, 12, -8);
        Vector4I b = new Vector4I(2, 5, -4, 3);

        // Constructor, fields, indexer, Deconstruct, Axis.
        T("Vector4I.ctor", "Vector4i(7, -3, 12, -8)", new Vector4I(7, -3, 12, -8));
        T("Vector4I.default", "Vector4i()", default(Vector4I));
        T("Vector4I.X", "a.x", a.X, a);
        T("Vector4I.Y", "a.y", a.Y, a);
        T("Vector4I.Z", "a.z", a.Z, a);
        T("Vector4I.W", "a.w", a.W, a);
        T("Vector4I.indexer_get_0", "a[0]", a[0], a);
        T("Vector4I.indexer_get_1", "a[1]", a[1], a);
        T("Vector4I.indexer_get_2", "a[2]", a[2], a);
        T("Vector4I.indexer_get_3", "a[3]", a[3], a);
        Vector4I set = a;
        set[0] = 21;
        set[1] = -22;
        set[2] = 23;
        set[3] = -24;
        T("Vector4I.indexer_set", "Vector4i(21, -22, 23, -24)", set);
        Vector4I setAxis = a;
        setAxis[(int)Vector4I.Axis.Y] = 5;
        T("Vector4I.indexer_set_axis", "Vector4i(a.x, 5, a.z, a.w)", setAxis, a);
        var (dx, dy, dz, dw) = a;
        T("Vector4I.Deconstruct", "a.x + a.y * 10 + a.z * 100 + a.w * 1000", dx + dy * 10 + dz * 100 + dw * 1000, a);
        T("Vector4I.Axis_X", "Vector4i.AXIS_X", (long)Vector4I.Axis.X);
        T("Vector4I.Axis_Y", "Vector4i.AXIS_Y", (long)Vector4I.Axis.Y);
        T("Vector4I.Axis_Z", "Vector4i.AXIS_Z", (long)Vector4I.Axis.Z);
        T("Vector4I.Axis_W", "Vector4i.AXIS_W", (long)Vector4I.Axis.W);

        // Static properties.
        T("Vector4I.Zero", "Vector4i.ZERO", Vector4I.Zero);
        T("Vector4I.One", "Vector4i.ONE", Vector4I.One);
        T("Vector4I.MinValue", "Vector4i.MIN", Vector4I.MinValue);
        T("Vector4I.MaxValue", "Vector4i.MAX", Vector4I.MaxValue);

        // Methods.
        T("Vector4I.Abs", "a.abs()", a.Abs(), a);
        Vector4I min = new Vector4I(-1, -1, 13, -20);
        Vector4I max = new Vector4I(5, 2, 30, -10);
        T("Vector4I.Clamp_vector", "a.clamp(b, c)", a.Clamp(min, max), a, min, max);
        T("Vector4I.Clamp_scalar", "a.clampi(b, c)", a.Clamp(-5, 9), a, -5, 9);
        T("Vector4I.DistanceSquaredTo", "a.distance_squared_to(b)", a.DistanceSquaredTo(b), a, b);
        T("Vector4I.DistanceTo", "a.distance_to(b)", a.DistanceTo(b), a, b);
        T("Vector4I.Length", "a.length()", a.Length(), a);
        // The sum of the squares is above the range of a 32 bit integer; Length() must not overflow.
        // (LengthSquared() returns an int in Godot's C#, so it is not compared for this input.)
        Vector4I large = new Vector4I(60000, 70000, -80000, 90000);
        T("Vector4I.Length_large", "a.length()", large.Length(), large);
        T("Vector4I.DistanceTo_large", "a.distance_to(b)", large.DistanceTo(-large / 2), large, -large / 2);
        T("Vector4I.LengthSquared", "a.length_squared()", a.LengthSquared(), a);
        T("Vector4I.Max_vector", "a.max(b)", a.Max(b), a, b);
        T("Vector4I.Max_scalar", "a.maxi(b)", a.Max(4), a, 4);
        T("Vector4I.Min_vector", "a.min(b)", a.Min(b), a, b);
        T("Vector4I.Min_scalar", "a.mini(b)", a.Min(4), a, 4);
        T("Vector4I.MaxAxisIndex", "a.max_axis_index()", (long)a.MaxAxisIndex(), a);
        T("Vector4I.MaxAxisIndex_b", "a.max_axis_index()", (long)b.MaxAxisIndex(), b);
        T("Vector4I.MaxAxisIndex_tie", "a.max_axis_index()", (long)new Vector4I(2, 2, 2, 2).MaxAxisIndex(), new Vector4I(2, 2, 2, 2));
        T("Vector4I.MinAxisIndex", "a.min_axis_index()", (long)a.MinAxisIndex(), a);
        T("Vector4I.MinAxisIndex_b", "a.min_axis_index()", (long)b.MinAxisIndex(), b);
        T("Vector4I.MinAxisIndex_tie", "a.min_axis_index()", (long)new Vector4I(2, 2, 2, 2).MinAxisIndex(), new Vector4I(2, 2, 2, 2));
        T("Vector4I.Sign", "a.sign()", new Vector4I(7, -3, 0, -8).Sign(), new Vector4I(7, -3, 0, -8));
        Vector4I toSnap = new Vector4I(7, -3, 13, -8);
        Vector4I step = new Vector4I(2, 5, 4, 3);
        T("Vector4I.Snapped_vector", "a.snapped(b)", toSnap.Snapped(step), toSnap, step);
        T("Vector4I.Snapped_vector_zero_step", "a.snapped(b)", toSnap.Snapped(new Vector4I(0, 5, 0, 3)), toSnap, new Vector4I(0, 5, 0, 3));
        T("Vector4I.Snapped_scalar", "a.snappedi(b)", toSnap.Snapped(5), toSnap, 5);
        T("Vector4I.Snapped_scalar_half", "a.snappedi(b)", new Vector4I(5, -5, 15, -15).Snapped(10), new Vector4I(5, -5, 15, -15), 10);

        // Operators.
        T("Vector4I.op_Addition", "a + b", a + b, a, b);
        T("Vector4I.op_Subtraction", "a - b", a - b, a, b);
        T("Vector4I.op_UnaryPlus", "+a", +a, a);
        T("Vector4I.op_UnaryNegation", "-a", -a, a);
        T("Vector4I.op_Multiply_scalar", "a * b", a * 3, a, 3);
        T("Vector4I.op_Multiply_scalar_left", "a * b", 3 * a, 3, a);
        T("Vector4I.op_Multiply_vector", "a * b", a * b, a, b);
        T("Vector4I.op_Division_scalar", "a / b", a / 3, a, 3);
        T("Vector4I.op_Division_scalar_negative", "a / b", a / -3, a, -3);
        T("Vector4I.op_Division_scalar_minus_one", "a / b", a / -1, a, -1);
        T("Vector4I.op_Division_vector", "a / b", a / b, a, b);
        T("Vector4I.op_Modulus_scalar", "a % b", a % 5, a, 5);
        T("Vector4I.op_Modulus_scalar_negative", "a % b", a % -5, a, -5);
        T("Vector4I.op_Modulus_scalar_minus_one", "a % b", a % -1, a, -1);
        T("Vector4I.op_Modulus_vector", "a % b", a % b, a, b);
        // int.MinValue / -1 and int.MinValue % -1 are left out: C# follows today's engine (int.MinValue and 0),
        // but an engine without that guard would stop on the division.

        Vector4I same = new Vector4I(7, -3, 12, -8);
        Vector4I lastBigger = new Vector4I(7, -3, 12, -7);
        Vector4I thirdSmaller = new Vector4I(7, -3, 11, 99);
        Vector4I secondBigger = new Vector4I(7, -2, 0, 0);
        T("Vector4I.op_Equality_true", "a == b", a == same, a, same);
        T("Vector4I.op_Equality_false", "a == b", a == lastBigger, a, lastBigger);
        T("Vector4I.op_Inequality_true", "a != b", a != lastBigger, a, lastBigger);
        T("Vector4I.op_Inequality_false", "a != b", a != same, a, same);
        T("Vector4I.op_LessThan_x", "a < b", a < b, a, b);
        T("Vector4I.op_LessThan_y", "a < b", a < secondBigger, a, secondBigger);
        T("Vector4I.op_LessThan_z", "a < b", a < thirdSmaller, a, thirdSmaller);
        T("Vector4I.op_LessThan_w", "a < b", a < lastBigger, a, lastBigger);
        T("Vector4I.op_LessThan_same", "a < b", a < same, a, same);
        T("Vector4I.op_GreaterThan_x", "a > b", a > b, a, b);
        T("Vector4I.op_GreaterThan_y", "a > b", a > secondBigger, a, secondBigger);
        T("Vector4I.op_GreaterThan_z", "a > b", a > thirdSmaller, a, thirdSmaller);
        T("Vector4I.op_GreaterThan_w", "a > b", a > lastBigger, a, lastBigger);
        T("Vector4I.op_GreaterThan_same", "a > b", a > same, a, same);
        T("Vector4I.op_LessThanOrEqual_x", "a <= b", a <= b, a, b);
        T("Vector4I.op_LessThanOrEqual_y", "a <= b", a <= secondBigger, a, secondBigger);
        T("Vector4I.op_LessThanOrEqual_z", "a <= b", a <= thirdSmaller, a, thirdSmaller);
        T("Vector4I.op_LessThanOrEqual_w", "a <= b", a <= lastBigger, a, lastBigger);
        T("Vector4I.op_LessThanOrEqual_same", "a <= b", a <= same, a, same);
        T("Vector4I.op_GreaterThanOrEqual_x", "a >= b", a >= b, a, b);
        T("Vector4I.op_GreaterThanOrEqual_y", "a >= b", a >= secondBigger, a, secondBigger);
        T("Vector4I.op_GreaterThanOrEqual_z", "a >= b", a >= thirdSmaller, a, thirdSmaller);
        T("Vector4I.op_GreaterThanOrEqual_w", "a >= b", a >= lastBigger, a, lastBigger);
        T("Vector4I.op_GreaterThanOrEqual_same", "a >= b", a >= same, a, same);

        // Conversions between Vector4I and Vector4.
        Vector4 widened = a;
        T("Vector4I.op_Implicit_Vector4", "Vector4(a)", widened, a);
        Vector4 fractions = new Vector4(2.75f, -2.75f, 0.5f, -0.5f);
        T("Vector4I.op_Explicit_Vector4", "Vector4i(a)", (Vector4I)fractions, fractions);
        Vector4 wholes = new Vector4(-12f, 0f, 1000000f, 3f);
        T("Vector4I.op_Explicit_Vector4_whole", "Vector4i(a)", (Vector4I)wholes, wholes);

        // Equality, hash code, ToString.
        T("Vector4I.Equals_true", "a == b", a.Equals(same), a, same);
        T("Vector4I.Equals_false", "a == b", a.Equals(lastBigger), a, lastBigger);
        object boxed = same;
        T("Vector4I.Equals_object_true", "a == b", a.Equals(boxed), a, same);
        object boxedOther = lastBigger;
        T("Vector4I.Equals_object_false", "a == b", a.Equals(boxedOther), a, lastBigger);
        T("Vector4I.Equals_object_other_type", "false", a.Equals("(7, -3, 12, -8)"));
        T("Vector4I.GetHashCode", "a == b", a.GetHashCode() == same.GetHashCode(), a, same);
        T("Vector4I.ToString", "str(a)", a.ToString(), a);
        // Without a format string, so the test does not depend on the format strings a runtime supports.
        T("Vector4I.ToString_format_null", "str(a)", a.ToString(null), a);
    }

    private void RunRect2()
    {
        Rect2 a = new Rect2(1.5f, -2f, 4f, 3f); // end (5.5, 1)
        Rect2 b = new Rect2(3f, -1f, 5f, 1.5f); // end (8, 0.5), overlaps a
        Rect2 far = new Rect2(10f, 10.5f, 1f, 1.25f);
        Rect2 negative = new Rect2(5f, 4f, -3f, -2.5f);
        Rect2 inner = new Rect2(2f, -1.5f, 1f, 1.25f);
        Rect2 touching = new Rect2(5.5f, -2f, 2f, 3f); // shares a's right edge
        Vector2 p = new Vector2(7f, -3.5f);

        // Constructors and fields.
        T("Rect2.ctor_position_size", "Rect2(a, b)", new Rect2(new Vector2(1.5f, -2f), new Vector2(4f, 3f)), new Vector2(1.5f, -2f), new Vector2(4f, 3f));
        T("Rect2.ctor_position_width_height", "Rect2(a, Vector2(b, c))", new Rect2(new Vector2(1.5f, -2f), 4f, 3f), new Vector2(1.5f, -2f), 4f, 3f);
        T("Rect2.ctor_x_y_size", "Rect2(Vector2(a, b), c)", new Rect2(1.5f, -2f, new Vector2(4f, 3f)), 1.5f, -2f, new Vector2(4f, 3f));
        T("Rect2.ctor_x_y_width_height", "Rect2(a, b, c, d)", new Rect2(1.5f, -2f, 4f, 3f), 1.5f, -2f, 4f, 3f);
        T("Rect2.default", "Rect2()", new Rect2());
        T("Rect2.Position", "a.position", a.Position, a);
        T("Rect2.Size", "a.size", a.Size, a);
        Rect2 set = a;
        set.Position = new Vector2(-1f, 0.5f);
        set.Size = new Vector2(2f, 6f);
        T("Rect2.Position_Size_set", "Rect2(a, b)", set, new Vector2(-1f, 0.5f), new Vector2(2f, 6f));

        // Properties.
        T("Rect2.End", "a.end", a.End, a);
        T("Rect2.End_negative", "a.end", negative.End, negative);
        Rect2 endSet = a;
        endSet.End = new Vector2(7f, 2.5f);
        T("Rect2.End_set", "Rect2(a.position, b - a.position)", endSet, a, new Vector2(7f, 2.5f));
        T("Rect2.Area", "a.get_area()", a.Area, a);
        T("Rect2.Area_other", "a.get_area()", b.Area, b);

        // Methods.
        T("Rect2.Abs", "a.abs()", negative.Abs(), negative);
        T("Rect2.Abs_mixed", "a.abs()", new Rect2(1f, 2f, -3f, 4.5f).Abs(), new Rect2(1f, 2f, -3f, 4.5f));
        T("Rect2.Abs_positive", "a.abs()", a.Abs(), a);
        T("Rect2.Intersection", "a.intersection(b)", a.Intersection(b), a, b);
        T("Rect2.Intersection_reversed", "a.intersection(b)", b.Intersection(a), b, a);
        T("Rect2.Intersection_enclosed", "a.intersection(b)", a.Intersection(inner), a, inner);
        T("Rect2.Intersection_none", "a.intersection(b)", a.Intersection(far), a, far);
        T("Rect2.IsFinite", "a.is_finite()", a.IsFinite(), a);
        T("Rect2.IsFinite_inf", "Rect2(0.0, 0.0, INF, 1.0).is_finite()", new Rect2(0f, 0f, Mathf.Inf, 1f).IsFinite());
        T("Rect2.Encloses", "a.encloses(b)", a.Encloses(inner), a, inner);
        T("Rect2.Encloses_reversed", "a.encloses(b)", inner.Encloses(a), inner, a);
        T("Rect2.Encloses_overlapping", "a.encloses(b)", a.Encloses(b), a, b);
        T("Rect2.Encloses_self", "a.encloses(b)", a.Encloses(a), a, a);
        T("Rect2.Expand", "a.expand(b)", a.Expand(p), a, p);
        T("Rect2.Expand_lower", "a.expand(b)", a.Expand(new Vector2(-4f, 2.5f)), a, new Vector2(-4f, 2.5f));
        T("Rect2.Expand_inside", "a.expand(b)", a.Expand(new Vector2(2f, -1f)), a, new Vector2(2f, -1f));
        T("Rect2.GetCenter", "a.get_center()", a.GetCenter(), a);
        T("Rect2.GetSupport", "a.get_support(b)", a.GetSupport(new Vector2(1f, -0.5f)), a, new Vector2(1f, -0.5f));
        T("Rect2.GetSupport_other", "a.get_support(b)", a.GetSupport(new Vector2(-2f, 3f)), a, new Vector2(-2f, 3f));
        T("Rect2.GetSupport_both", "a.get_support(b)", a.GetSupport(new Vector2(0.25f, 0.5f)), a, new Vector2(0.25f, 0.5f));
        T("Rect2.Grow", "a.grow(b)", a.Grow(0.75f), a, 0.75f);
        T("Rect2.Grow_negative", "a.grow(b)", a.Grow(-0.5f), a, -0.5f);
        T("Rect2.GrowIndividual", "a.grow_individual(b, c, d, 0.75)", a.GrowIndividual(0.5f, -1.25f, 2f, 0.75f), a, 0.5f, -1.25f, 2f);
        T("Rect2.GrowSide_left", "a.grow_side(b, c)", a.GrowSide(Side.Left, 1.25f), a, (long)Side.Left, 1.25f);
        T("Rect2.GrowSide_top", "a.grow_side(b, c)", a.GrowSide(Side.Top, 1.25f), a, (long)Side.Top, 1.25f);
        T("Rect2.GrowSide_right", "a.grow_side(b, c)", a.GrowSide(Side.Right, 1.25f), a, (long)Side.Right, 1.25f);
        T("Rect2.GrowSide_bottom", "a.grow_side(b, c)", a.GrowSide(Side.Bottom, -0.5f), a, (long)Side.Bottom, -0.5f);
        T("Rect2.GrowSide_constant", "a.grow_side(SIDE_TOP, b)", a.GrowSide(Side.Top, 2.5f), a, 2.5f);
        T("Rect2.HasArea", "a.has_area()", a.HasArea(), a);
        T("Rect2.HasArea_negative", "a.has_area()", negative.HasArea(), negative);
        T("Rect2.HasArea_flat", "a.has_area()", new Rect2(1f, 2f, 3f, 0f).HasArea(), new Rect2(1f, 2f, 3f, 0f));
        T("Rect2.HasPoint", "a.has_point(b)", a.HasPoint(new Vector2(2f, -1f)), a, new Vector2(2f, -1f));
        T("Rect2.HasPoint_outside", "a.has_point(b)", a.HasPoint(p), a, p);
        T("Rect2.HasPoint_top_left", "a.has_point(b)", a.HasPoint(a.Position), a, a.Position);
        T("Rect2.HasPoint_bottom_right", "a.has_point(b)", a.HasPoint(a.End), a, a.End);
        T("Rect2.HasPoint_right_edge", "a.has_point(b)", a.HasPoint(new Vector2(5.5f, 0f)), a, new Vector2(5.5f, 0f));
        T("Rect2.HasPoint_above", "a.has_point(b)", a.HasPoint(new Vector2(2f, -2.5f)), a, new Vector2(2f, -2.5f));
        T("Rect2.Intersects", "a.intersects(b)", a.Intersects(b), a, b);
        T("Rect2.Intersects_far", "a.intersects(b)", a.Intersects(far), a, far);
        T("Rect2.Intersects_touching", "a.intersects(b)", a.Intersects(touching), a, touching);
        T("Rect2.Intersects_touching_borders", "a.intersects(b, true)", a.Intersects(touching, true), a, touching);
        T("Rect2.Intersects_touching_borders_reversed", "a.intersects(b, true)", touching.Intersects(a, true), touching, a);
        T("Rect2.Intersects_borders", "a.intersects(b, c)", a.Intersects(b, true), a, b, true);
        T("Rect2.Intersects_far_borders", "a.intersects(b, c)", a.Intersects(far, true), a, far, true);
        T("Rect2.Intersects_far_borders_reversed", "a.intersects(b, c)", far.Intersects(a, true), far, a, true);
        T("Rect2.Merge", "a.merge(b)", a.Merge(b), a, b);
        T("Rect2.Merge_far", "a.merge(b)", a.Merge(far), a, far);
        T("Rect2.Merge_inner", "a.merge(b)", a.Merge(inner), a, inner);

        // Operators and comparisons.
        Rect2 same = new Rect2(1.5f, -2f, 4f, 3f);
        T("Rect2.op_Equality", "a == b", a == same, a, same);
        T("Rect2.op_Equality_false", "a == b", a == b, a, b);
        T("Rect2.op_Inequality", "a != b", a != b, a, b);
        T("Rect2.op_Inequality_false", "a != b", a != same, a, same);
        T("Rect2.Equals", "a == b", a.Equals(same), a, same);
        T("Rect2.Equals_false", "a == b", a.Equals(new Rect2(1.5f, -2f, 4f, 3.5f)), a, new Rect2(1.5f, -2f, 4f, 3.5f));
        T("Rect2.Equals_object", "a == b", a.Equals((object)same), a, same);
        T("Rect2.Equals_object_other_type", "false", a.Equals((object)a.Position));
        // With real_t = double Mathf.Epsilon is 1e-14 (the engine keeps 1e-5), so the "nearly equal"
        // input is used in single precision only.
        bool singlePrecision = Mathf.Epsilon > (real_t)1e-10;
        Rect2 near = singlePrecision ? new Rect2(1.5000001f, -2f, 4f, 3f) : same;
        Rect2 notNear = new Rect2(1.5f, -2f, 4f, 3.01f);
        T("Rect2.IsEqualApprox", "a.is_equal_approx(b)", a.IsEqualApprox(near), a, near);
        T("Rect2.IsEqualApprox_false", "a.is_equal_approx(b)", a.IsEqualApprox(notNear), a, notNear);
        // GetHashCode has no counterpart: equal rectangles have equal hash codes.
        T("Rect2.GetHashCode", "true", a.GetHashCode() == same.GetHashCode());

        // ToString: Godot's C# writes "position, size", the engine "[P: ..., S: ...]". Components that are
        // not whole numbers are written the same way by both (with a culture that writes a decimal point).
        Rect2 text = new Rect2(1.5f, -2.25f, 4.5f, 3.75f);
        T("Rect2.ToString", "str(a.position) + \", \" + str(a.size)", text.ToString(), text);
        T("Rect2.ToString_format", "\"(%.2f, %.2f), (%.2f, %.2f)\" % [a.position.x, a.position.y, a.size.x, a.size.y]", text.ToString("F2"), text);
    }

    private void RunRect2I()
    {
        Rect2I a = new Rect2I(2, -3, 6, 5); // end (8, 2)
        Rect2I b = new Rect2I(5, -1, 7, 2); // end (12, 1), overlaps a
        Rect2I far = new Rect2I(20, 21, 3, 4);
        Rect2I negative = new Rect2I(9, 7, -4, -5);
        Rect2I inner = new Rect2I(3, -2, 2, 3);
        Rect2I touching = new Rect2I(8, -3, 2, 5); // shares a's right edge
        Vector2I p = new Vector2I(11, -6);

        // Constructors and fields.
        T("Rect2I.ctor_position_size", "Rect2i(a, b)", new Rect2I(new Vector2I(2, -3), new Vector2I(6, 5)), new Vector2I(2, -3), new Vector2I(6, 5));
        T("Rect2I.ctor_position_width_height", "Rect2i(a, Vector2i(b, c))", new Rect2I(new Vector2I(2, -3), 6, 5), new Vector2I(2, -3), 6, 5);
        T("Rect2I.ctor_x_y_size", "Rect2i(Vector2i(a, b), c)", new Rect2I(2, -3, new Vector2I(6, 5)), 2, -3, new Vector2I(6, 5));
        T("Rect2I.ctor_x_y_width_height", "Rect2i(a, b, c, d)", new Rect2I(2, -3, 6, 5), 2, -3, 6, 5);
        T("Rect2I.default", "Rect2i()", new Rect2I());
        T("Rect2I.Position", "a.position", a.Position, a);
        T("Rect2I.Size", "a.size", a.Size, a);
        Rect2I set = a;
        set.Position = new Vector2I(-1, 4);
        set.Size = new Vector2I(2, 9);
        T("Rect2I.Position_Size_set", "Rect2i(a, b)", set, new Vector2I(-1, 4), new Vector2I(2, 9));

        // Properties.
        T("Rect2I.End", "a.end", a.End, a);
        T("Rect2I.End_negative", "a.end", negative.End, negative);
        Rect2I endSet = a;
        endSet.End = new Vector2I(13, 1);
        T("Rect2I.End_set", "Rect2i(a.position, b - a.position)", endSet, a, new Vector2I(13, 1));
        T("Rect2I.Area", "a.get_area()", a.Area, a);
        T("Rect2I.Area_other", "a.get_area()", b.Area, b);

        // Methods.
        T("Rect2I.Abs", "a.abs()", negative.Abs(), negative);
        T("Rect2I.Abs_mixed", "a.abs()", new Rect2I(1, 2, -3, 4).Abs(), new Rect2I(1, 2, -3, 4));
        T("Rect2I.Abs_positive", "a.abs()", a.Abs(), a);
        T("Rect2I.Intersection", "a.intersection(b)", a.Intersection(b), a, b);
        T("Rect2I.Intersection_reversed", "a.intersection(b)", b.Intersection(a), b, a);
        T("Rect2I.Intersection_enclosed", "a.intersection(b)", a.Intersection(inner), a, inner);
        T("Rect2I.Intersection_none", "a.intersection(b)", a.Intersection(far), a, far);
        T("Rect2I.Intersection_touching", "a.intersection(b)", a.Intersection(touching), a, touching);
        T("Rect2I.Encloses", "a.encloses(b)", a.Encloses(inner), a, inner);
        T("Rect2I.Encloses_reversed", "a.encloses(b)", inner.Encloses(a), inner, a);
        T("Rect2I.Encloses_overlapping", "a.encloses(b)", a.Encloses(b), a, b);
        T("Rect2I.Encloses_self", "a.encloses(b)", a.Encloses(a), a, a);
        T("Rect2I.Expand", "a.expand(b)", a.Expand(p), a, p);
        T("Rect2I.Expand_lower", "a.expand(b)", a.Expand(new Vector2I(-4, 7)), a, new Vector2I(-4, 7));
        T("Rect2I.Expand_inside", "a.expand(b)", a.Expand(new Vector2I(4, 0)), a, new Vector2I(4, 0));
        // The size (6, 5) is halved with an integer division: (2, -3) + (3, 2).
        T("Rect2I.GetCenter", "a.get_center()", a.GetCenter(), a);
        T("Rect2I.GetCenter_other", "a.get_center()", b.GetCenter(), b);
        T("Rect2I.Grow", "a.grow(b)", a.Grow(3), a, 3);
        T("Rect2I.Grow_negative", "a.grow(b)", a.Grow(-2), a, -2);
        T("Rect2I.GrowIndividual", "a.grow_individual(b, c, d, 7)", a.GrowIndividual(1, -2, 4, 7), a, 1, -2, 4);
        T("Rect2I.GrowSide_left", "a.grow_side(b, c)", a.GrowSide(Side.Left, 3), a, (long)Side.Left, 3);
        T("Rect2I.GrowSide_top", "a.grow_side(b, c)", a.GrowSide(Side.Top, 3), a, (long)Side.Top, 3);
        T("Rect2I.GrowSide_right", "a.grow_side(b, c)", a.GrowSide(Side.Right, 3), a, (long)Side.Right, 3);
        T("Rect2I.GrowSide_bottom", "a.grow_side(b, c)", a.GrowSide(Side.Bottom, -2), a, (long)Side.Bottom, -2);
        T("Rect2I.GrowSide_constant", "a.grow_side(SIDE_RIGHT, b)", a.GrowSide(Side.Right, 5), a, 5);
        T("Rect2I.HasArea", "a.has_area()", a.HasArea(), a);
        T("Rect2I.HasArea_negative", "a.has_area()", negative.HasArea(), negative);
        T("Rect2I.HasArea_flat", "a.has_area()", new Rect2I(1, 2, 3, 0).HasArea(), new Rect2I(1, 2, 3, 0));
        T("Rect2I.HasPoint", "a.has_point(b)", a.HasPoint(new Vector2I(4, 0)), a, new Vector2I(4, 0));
        T("Rect2I.HasPoint_outside", "a.has_point(b)", a.HasPoint(p), a, p);
        T("Rect2I.HasPoint_top_left", "a.has_point(b)", a.HasPoint(a.Position), a, a.Position);
        T("Rect2I.HasPoint_bottom_right", "a.has_point(b)", a.HasPoint(a.End), a, a.End);
        T("Rect2I.HasPoint_last_inside", "a.has_point(b)", a.HasPoint(a.End - Vector2I.One), a, a.End - Vector2I.One);
        T("Rect2I.HasPoint_above", "a.has_point(b)", a.HasPoint(new Vector2I(4, -4)), a, new Vector2I(4, -4));
        T("Rect2I.Intersects", "a.intersects(b)", a.Intersects(b), a, b);
        T("Rect2I.Intersects_reversed", "a.intersects(b)", b.Intersects(a), b, a);
        T("Rect2I.Intersects_far", "a.intersects(b)", a.Intersects(far), a, far);
        T("Rect2I.Intersects_far_reversed", "a.intersects(b)", far.Intersects(a), far, a);
        T("Rect2I.Intersects_touching", "a.intersects(b)", a.Intersects(touching), a, touching);
        T("Rect2I.Merge", "a.merge(b)", a.Merge(b), a, b);
        T("Rect2I.Merge_far", "a.merge(b)", a.Merge(far), a, far);
        T("Rect2I.Merge_inner", "a.merge(b)", a.Merge(inner), a, inner);

        // Operators and comparisons.
        Rect2I same = new Rect2I(2, -3, 6, 5);
        T("Rect2I.op_Equality", "a == b", a == same, a, same);
        T("Rect2I.op_Equality_false", "a == b", a == b, a, b);
        T("Rect2I.op_Inequality", "a != b", a != b, a, b);
        T("Rect2I.op_Inequality_false", "a != b", a != same, a, same);
        T("Rect2I.Equals", "a == b", a.Equals(same), a, same);
        T("Rect2I.Equals_false", "a == b", a.Equals(new Rect2I(2, -3, 6, 4)), a, new Rect2I(2, -3, 6, 4));
        T("Rect2I.Equals_object", "a == b", a.Equals((object)same), a, same);
        T("Rect2I.Equals_object_other_type", "false", a.Equals((object)a.Position));
        // GetHashCode has no counterpart: equal rectangles have equal hash codes.
        T("Rect2I.GetHashCode", "true", a.GetHashCode() == same.GetHashCode());

        // Conversions.
        Rect2 asRect2 = a;
        T("Rect2I.op_Implicit_Rect2", "Rect2(a)", asRect2, a);
        // The conversion to integers truncates: position (2, -3), size (6, 5).
        T("Rect2I.op_Explicit_Rect2I", "Rect2i(a)", (Rect2I)new Rect2(2.7f, -3.9f, 6.2f, 5.99f), new Rect2(2.7f, -3.9f, 6.2f, 5.99f));

        // ToString: Godot's C# writes "position, size", the engine "[P: ..., S: ...]".
        T("Rect2I.ToString", "str(a.position) + \", \" + str(a.size)", a.ToString(), a);
        T("Rect2I.ToString_format", "\"(%03d, %03d), (%03d, %03d)\" % [a.position.x, a.position.y, a.size.x, a.size.y]", new Rect2I(2, 13, 6, 5).ToString("D3"), new Rect2I(2, 13, 6, 5));
    }

    private void RunAabb()
    {
        Aabb a = new Aabb(new Vector3(1f, -2f, 0.5f), new Vector3(3f, 4f, 2.5f));
        Aabb b = new Aabb(new Vector3(2f, 0f, 1f), new Vector3(4f, 1.5f, 1f));
        Aabb inside = new Aabb(new Vector3(1.5f, -1f, 1f), new Vector3(1f, 2f, 1.5f));
        Aabb apart = new Aabb(new Vector3(10f, 10f, 10f), new Vector3(1f, 2f, 3f));
        Aabb negative = new Aabb(new Vector3(1f, -2f, 0.5f), new Vector3(-3f, 4f, -2.5f));
        Aabb flat = new Aabb(new Vector3(1f, -2f, 0.5f), new Vector3(3f, 0f, 2.5f));
        Aabb empty = new Aabb(new Vector3(1f, -2f, 0.5f), new Vector3(0f, 0f, 0f));

        // Construction, fields, properties.
        T("Aabb.ctor_position_size", "AABB(a, b)", new Aabb(new Vector3(1f, -2f, 0.5f), new Vector3(3f, 4f, 2.5f)), new Vector3(1f, -2f, 0.5f), new Vector3(3f, 4f, 2.5f));
        T("Aabb.ctor_position_whd", "AABB(a, Vector3(b, c, d))", new Aabb(new Vector3(1f, -2f, 0.5f), 3f, 4f, 2.5f), new Vector3(1f, -2f, 0.5f), 3f, 4f, 2.5f);
        T("Aabb.ctor_xyz_size", "AABB(Vector3(a, b, c), d)", new Aabb(1f, -2f, 0.5f, new Vector3(3f, 4f, 2.5f)), 1f, -2f, 0.5f, new Vector3(3f, 4f, 2.5f));
        T("Aabb.ctor_xyz_whd", "AABB(a, b)", new Aabb(1f, -2f, 0.5f, 3f, 4f, 2.5f), new Vector3(1f, -2f, 0.5f), new Vector3(3f, 4f, 2.5f));
        T("Aabb.default", "AABB()", new Aabb());
        T("Aabb.Position", "a.position", a.Position, a);
        T("Aabb.Size", "a.size", a.Size, a);
        T("Aabb.End_get", "a.end", a.End, a);
        Aabb withEnd = a;
        withEnd.End = new Vector3(5f, 0f, 9f);
        T("Aabb.End_set", "AABB(a.position, b - a.position)", withEnd, a, new Vector3(5f, 0f, 9f));
        T("Aabb.Volume", "a.get_volume()", a.Volume, a);

        // Methods.
        T("Aabb.Abs", "a.abs()", negative.Abs(), negative);
        T("Aabb.GetCenter", "a.get_center()", a.GetCenter(), a);
        T("Aabb.Encloses_true", "a.encloses(b)", a.Encloses(inside), a, inside);
        T("Aabb.Encloses_false", "a.encloses(b)", a.Encloses(b), a, b);
        T("Aabb.Expand_outside", "a.expand(b)", a.Expand(new Vector3(6f, -3f, 1f)), a, new Vector3(6f, -3f, 1f));
        T("Aabb.Expand_inside", "a.expand(b)", a.Expand(new Vector3(2f, 0f, 1f)), a, new Vector3(2f, 0f, 1f));
        T("Aabb.Expand_below", "a.expand(b)", a.Expand(new Vector3(-1f, 5f, -4f)), a, new Vector3(-1f, 5f, -4f));
        for (int i = 0; i < 8; i++)
        {
            T("Aabb.GetEndpoint_" + i.ToString(), "a.get_endpoint(b)", a.GetEndpoint(i), a, i);
        }
        T("Aabb.GetLongestAxis", "a.get_longest_axis()", a.GetLongestAxis(), a);
        T("Aabb.GetLongestAxis_b", "a.get_longest_axis()", b.GetLongestAxis(), b);
        T("Aabb.GetLongestAxis_apart", "a.get_longest_axis()", apart.GetLongestAxis(), apart);
        T("Aabb.GetLongestAxisIndex", "a.get_longest_axis_index()", (long)a.GetLongestAxisIndex(), a);
        T("Aabb.GetLongestAxisIndex_b", "a.get_longest_axis_index()", (long)b.GetLongestAxisIndex(), b);
        T("Aabb.GetLongestAxisIndex_apart", "a.get_longest_axis_index()", (long)apart.GetLongestAxisIndex(), apart);
        T("Aabb.GetLongestAxisSize", "a.get_longest_axis_size()", a.GetLongestAxisSize(), a);
        T("Aabb.GetLongestAxisSize_apart", "a.get_longest_axis_size()", apart.GetLongestAxisSize(), apart);
        T("Aabb.GetShortestAxis", "a.get_shortest_axis()", a.GetShortestAxis(), a);
        T("Aabb.GetShortestAxis_b", "a.get_shortest_axis()", b.GetShortestAxis(), b);
        T("Aabb.GetShortestAxis_flat", "a.get_shortest_axis()", flat.GetShortestAxis(), flat);
        T("Aabb.GetShortestAxisIndex", "a.get_shortest_axis_index()", (long)a.GetShortestAxisIndex(), a);
        T("Aabb.GetShortestAxisIndex_b", "a.get_shortest_axis_index()", (long)b.GetShortestAxisIndex(), b);
        T("Aabb.GetShortestAxisIndex_flat", "a.get_shortest_axis_index()", (long)flat.GetShortestAxisIndex(), flat);
        T("Aabb.GetShortestAxisSize", "a.get_shortest_axis_size()", a.GetShortestAxisSize(), a);
        T("Aabb.GetShortestAxisSize_b", "a.get_shortest_axis_size()", b.GetShortestAxisSize(), b);
        T("Aabb.GetSupport", "a.get_support(b)", a.GetSupport(new Vector3(0.5f, -1f, 2f)), a, new Vector3(0.5f, -1f, 2f));
        T("Aabb.GetSupport_other", "a.get_support(b)", a.GetSupport(new Vector3(-1f, 3f, -0.25f)), a, new Vector3(-1f, 3f, -0.25f));
        T("Aabb.Grow", "a.grow(b)", a.Grow(0.75f), a, 0.75f);
        T("Aabb.Grow_negative", "a.grow(b)", a.Grow(-0.5f), a, -0.5f);
        T("Aabb.HasPoint_true", "a.has_point(b)", a.HasPoint(new Vector3(2f, 0f, 1f)), a, new Vector3(2f, 0f, 1f));
        T("Aabb.HasPoint_false", "a.has_point(b)", a.HasPoint(new Vector3(2f, 3f, 1f)), a, new Vector3(2f, 3f, 1f));
        T("Aabb.HasPoint_below", "a.has_point(b)", a.HasPoint(new Vector3(2f, 0f, 0.25f)), a, new Vector3(2f, 0f, 0.25f));
        T("Aabb.HasSurface_true", "a.has_surface()", flat.HasSurface(), flat);
        T("Aabb.HasSurface_false", "a.has_surface()", empty.HasSurface(), empty);
        T("Aabb.HasVolume_true", "a.has_volume()", a.HasVolume(), a);
        T("Aabb.HasVolume_false", "a.has_volume()", flat.HasVolume(), flat);
        T("Aabb.Intersection", "a.intersection(b)", a.Intersection(b), a, b);
        T("Aabb.Intersection_inside", "a.intersection(b)", a.Intersection(inside), a, inside);
        T("Aabb.Intersection_none", "a.intersection(b)", a.Intersection(apart), a, apart);
        T("Aabb.Intersects_true", "a.intersects(b)", a.Intersects(b), a, b);
        T("Aabb.Intersects_false", "a.intersects(b)", a.Intersects(apart), a, apart);
        Plane cutting = new Plane(new Vector3(2f, -1f, 2f) / 3f, 1.5f);
        Plane away = new Plane(new Vector3(0f, 1f, 0f), 20f);
        T("Aabb.IntersectsPlane_true", "a.intersects_plane(b)", a.IntersectsPlane(cutting), a, cutting);
        T("Aabb.IntersectsPlane_false", "a.intersects_plane(b)", a.IntersectsPlane(away), a, away);
        // In GDScript intersects_segment() returns the point of intersection, or null.
        T("Aabb.IntersectsSegment_true", "a.intersects_segment(b, c) != null", a.IntersectsSegment(new Vector3(-2f, -3f, 0f), new Vector3(5f, 3f, 3.5f)), a, new Vector3(-2f, -3f, 0f), new Vector3(5f, 3f, 3.5f));
        T("Aabb.IntersectsSegment_reversed", "a.intersects_segment(b, c) != null", a.IntersectsSegment(new Vector3(5f, 3f, 3.5f), new Vector3(-2f, -3f, 0f)), a, new Vector3(5f, 3f, 3.5f), new Vector3(-2f, -3f, 0f));
        T("Aabb.IntersectsSegment_short", "a.intersects_segment(b, c) != null", a.IntersectsSegment(new Vector3(-2f, -3f, 0f), new Vector3(0f, -2.5f, 0.25f)), a, new Vector3(-2f, -3f, 0f), new Vector3(0f, -2.5f, 0.25f));
        T("Aabb.IntersectsSegment_miss", "a.intersects_segment(b, c) != null", a.IntersectsSegment(new Vector3(-2f, 1f, 0f), new Vector3(2f, 6f, 1f)), a, new Vector3(-2f, 1f, 0f), new Vector3(2f, 6f, 1f));
        T("Aabb.IsFinite_true", "a.is_finite()", a.IsFinite(), a);
        T("Aabb.IsFinite_false", "AABB(Vector3(0.0, INF, 0.0), Vector3(1.0, 1.0, 1.0)).is_finite()", new Aabb(new Vector3(0f, Mathf.Inf, 0f), new Vector3(1f, 1f, 1f)).IsFinite());
        T("Aabb.Merge", "a.merge(b)", a.Merge(b), a, b);
        T("Aabb.Merge_apart", "a.merge(b)", a.Merge(apart), a, apart);

        // Operators, equality.
        Aabb a2 = new Aabb(new Vector3(1f, -2f, 0.5f), new Vector3(3f, 4f, 2.5f));
        T("Aabb.op_Equality_true", "a == b", a == a2, a, a2);
        T("Aabb.op_Equality_false", "a == b", a == b, a, b);
        T("Aabb.op_Inequality_true", "a != b", a != flat, a, flat);
        T("Aabb.op_Inequality_false", "a != b", a != a2, a, a2);
        T("Aabb.Equals_true", "a == b", a.Equals(a2), a, a2);
        T("Aabb.Equals_false", "a == b", a.Equals(flat), a, flat);
        T("Aabb.Equals_object_true", "a == b", a.Equals((object)a2), a, a2);
        T("Aabb.Equals_object_false", "a == b", a.Equals((object)b), a, b);
        T("Aabb.Equals_object_other_type", "false", a.Equals((object)"text"));
        T("Aabb.IsEqualApprox_true", "a.is_equal_approx(b)", a.IsEqualApprox(a2), a, a2);
        T("Aabb.IsEqualApprox_false", "a.is_equal_approx(b)", a.IsEqualApprox(a.Grow(0.01f)), a, a.Grow(0.01f));
        // The same value gives the same hash; GDScript has no counterpart of the hash value itself.
        T("Aabb.GetHashCode", "a == b", a.GetHashCode() == a2.GetHashCode(), a, a2);
        // ToString() and ToString(format) are not compared: the engine writes "[P: (1.0, -2.0, 0.5), S: (3.0, 4.0, 2.5)]",
        // Godot's C# writes "(1, -2, 0.5), (3, 4, 2.5)".
    }

    private void RunPlane()
    {
        // Unit normals, computed here so that the engine gets exactly the same numbers.
        Vector3 n = new Vector3(2f, -1f, 2f) / 3f;
        Vector3 m = new Vector3(1f, 2f, -2f) / 3f;
        Plane p = new Plane(n, 1.5f);
        Plane q = new Plane(m, -0.75f);
        Plane r = new Plane(new Vector3(0f, 1f, 0f), 2f);
        Vector3 v = new Vector3(1.5f, -2f, 0.25f);
        Vector3 u = new Vector3(-0.5f, 4f, 3f);

        // Construction, fields, properties.
        T("Plane.ctor_abcd", "Plane(a, b, c, d)", new Plane(0.5f, -0.25f, 0.75f, 1.5f), 0.5f, -0.25f, 0.75f, 1.5f);
        T("Plane.ctor_normal", "Plane(a)", new Plane(n), n);
        T("Plane.ctor_normal_d", "Plane(a, b)", new Plane(n, 1.5f), n, 1.5f);
        T("Plane.ctor_normal_point", "Plane(a, b)", new Plane(n, v), n, v);
        T("Plane.ctor_three_points", "Plane(a, b, c)", new Plane(v, u, new Vector3(2f, 1f, -1f)), v, u, new Vector3(2f, 1f, -1f));
        T("Plane.default", "Plane()", new Plane());
        T("Plane.Normal", "a.normal", p.Normal, p);
        T("Plane.D", "a.d", p.D, p);
        T("Plane.X_get", "a.x", p.X, p);
        T("Plane.Y_get", "a.y", p.Y, p);
        T("Plane.Z_get", "a.z", p.Z, p);
        Plane changed = p;
        changed.X = 0.25f;
        changed.Y = -0.5f;
        changed.Z = 0.125f;
        T("Plane.XYZ_set", "Plane(b, c, d, a.d)", changed, p, 0.25f, -0.5f, 0.125f);

        // Methods.
        T("Plane.DistanceTo", "a.distance_to(b)", p.DistanceTo(v), p, v);
        T("Plane.DistanceTo_under", "a.distance_to(b)", p.DistanceTo(u), p, u);
        T("Plane.GetCenter", "a.get_center()", p.GetCenter(), p);
        T("Plane.HasPoint_default_true", "a.has_point(b)", r.HasPoint(new Vector3(3f, 2f, -1f)), r, new Vector3(3f, 2f, -1f));
        T("Plane.HasPoint_default_false", "a.has_point(b)", p.HasPoint(v), p, v);
        T("Plane.HasPoint_tolerance_true", "a.has_point(b, c)", r.HasPoint(new Vector3(3f, 2.25f, -1f), 0.5f), r, new Vector3(3f, 2.25f, -1f), 0.5f);
        T("Plane.HasPoint_tolerance_false", "a.has_point(b, c)", r.HasPoint(new Vector3(3f, 2.75f, -1f), 0.5f), r, new Vector3(3f, 2.75f, -1f), 0.5f);
        // In GDScript the three intersection methods return the point, or null when there is none.
        Vector3? three = p.Intersect3(q, r);
        T("Plane.Intersect3_hit", "a.intersect_3(b, c) != null", three.HasValue, p, q, r);
        T("Plane.Intersect3", "a.intersect_3(b, c)", three.GetValueOrDefault(), p, q, r);
        T("Plane.Intersect3_none", "a.intersect_3(b, c) == null", !p.Intersect3(q, new Plane(n, 4f)).HasValue, p, q, new Plane(n, 4f));
        Vector3 rayFrom = new Vector3(1f, 5f, -2f);
        Vector3 rayDir = new Vector3(0.5f, -1f, 0.25f);
        Vector3? ray = r.IntersectsRay(rayFrom, rayDir);
        T("Plane.IntersectsRay_hit", "a.intersects_ray(b, c) != null", ray.HasValue, r, rayFrom, rayDir);
        T("Plane.IntersectsRay", "a.intersects_ray(b, c)", ray.GetValueOrDefault(), r, rayFrom, rayDir);
        Vector3? ray2 = p.IntersectsRay(u, new Vector3(1f, -2f, 0.5f));
        T("Plane.IntersectsRay_slanted_hit", "a.intersects_ray(b, c) != null", ray2.HasValue, p, u, new Vector3(1f, -2f, 0.5f));
        T("Plane.IntersectsRay_slanted", "a.intersects_ray(b, c)", ray2.GetValueOrDefault(), p, u, new Vector3(1f, -2f, 0.5f));
        T("Plane.IntersectsRay_away", "a.intersects_ray(b, c) == null", !r.IntersectsRay(rayFrom, -rayDir).HasValue, r, rayFrom, -rayDir);
        T("Plane.IntersectsRay_parallel", "a.intersects_ray(b, c) == null", !r.IntersectsRay(rayFrom, new Vector3(1f, 0f, 2f)).HasValue, r, rayFrom, new Vector3(1f, 0f, 2f));
        Vector3? segment = p.IntersectsSegment(v, u);
        T("Plane.IntersectsSegment_hit", "a.intersects_segment(b, c) != null", segment.HasValue, p, v, u);
        T("Plane.IntersectsSegment", "a.intersects_segment(b, c)", segment.GetValueOrDefault(), p, v, u);
        T("Plane.IntersectsSegment_short", "a.intersects_segment(b, c) == null", !p.IntersectsSegment(v, v + new Vector3(0.1f, 0.1f, 0.1f)).HasValue, p, v, v + new Vector3(0.1f, 0.1f, 0.1f));
        T("Plane.IntersectsSegment_parallel", "a.intersects_segment(b, c) == null", !r.IntersectsSegment(rayFrom, rayFrom + new Vector3(1f, 0f, 2f)).HasValue, r, rayFrom, rayFrom + new Vector3(1f, 0f, 2f));
        T("Plane.IsFinite_true", "a.is_finite()", p.IsFinite(), p);
        T("Plane.IsFinite_false", "Plane(0.0, 1.0, 0.0, INF).is_finite()", new Plane(0f, 1f, 0f, Mathf.Inf).IsFinite());
        T("Plane.IsPointOver_true", "a.is_point_over(b)", p.IsPointOver(v), p, v);
        T("Plane.IsPointOver_false", "a.is_point_over(b)", p.IsPointOver(u), p, u);
        Plane notNormalized = new Plane(2f, -1f, 2f, 6f);
        T("Plane.Normalized", "a.normalized()", notNormalized.Normalized(), notNormalized);
        T("Plane.Normalized_zero", "a.normalized()", new Plane(0f, 0f, 0f, 3f).Normalized(), new Plane(0f, 0f, 0f, 3f));
        T("Plane.Project", "a.project(b)", p.Project(v), p, v);
        T("Plane.Project_under", "a.project(b)", q.Project(u), q, u);

        // Constants.
        T("Plane.PlaneYZ", "Plane.PLANE_YZ", Plane.PlaneYZ);
        T("Plane.PlaneXZ", "Plane.PLANE_XZ", Plane.PlaneXZ);
        T("Plane.PlaneXY", "Plane.PLANE_XY", Plane.PlaneXY);

        // Operators, equality.
        Plane p2 = new Plane(n, 1.5f);
        T("Plane.op_UnaryPlus", "+a", +p, p);
        T("Plane.op_UnaryNegation", "-a", -p, p);
        T("Plane.op_Equality_true", "a == b", p == p2, p, p2);
        T("Plane.op_Equality_false", "a == b", p == q, p, q);
        T("Plane.op_Inequality_true", "a != b", p != new Plane(n, 1.75f), p, new Plane(n, 1.75f));
        T("Plane.op_Inequality_false", "a != b", p != p2, p, p2);
        T("Plane.Equals_true", "a == b", p.Equals(p2), p, p2);
        T("Plane.Equals_false", "a == b", p.Equals(new Plane(n, 1.75f)), p, new Plane(n, 1.75f));
        T("Plane.Equals_object_true", "a == b", p.Equals((object)p2), p, p2);
        T("Plane.Equals_object_false", "a == b", p.Equals((object)q), p, q);
        T("Plane.Equals_object_other_type", "false", p.Equals((object)"text"));
        T("Plane.IsEqualApprox_true", "a.is_equal_approx(b)", p.IsEqualApprox(p2), p, p2);
        T("Plane.IsEqualApprox_false", "a.is_equal_approx(b)", p.IsEqualApprox(new Plane(n, 1.51f)), p, new Plane(n, 1.51f));
        // The same value gives the same hash; GDScript has no counterpart of the hash value itself.
        T("Plane.GetHashCode", "a == b", p.GetHashCode() == p2.GetHashCode(), p, p2);
        // ToString() and ToString(format) are not compared: the engine writes "[N: (0.666667, -0.333333, 0.666667), D: 1.5]",
        // Godot's C# writes "(0.6666667, -0.33333334, 0.6666667), 1.5".
    }

    // Color and Colors. Expressions of the form "Color.x" (static methods and constants of Color) need GDScript itself.
    private void RunColor()
    {
        Color a = new Color(0.2f, 0.45f, 0.82f, 0.6f);
        Color b = new Color(0.9f, 0.3f, 0.15f, 0.35f);
        Color greenMax = new Color(0.3f, 0.8f, 0.5f, 1.0f);
        Color hdr = new Color(1.4f, -0.2f, 0.5f, 2.0f);
        Color sameRg = new Color(0.2f, 0.45f, 0.1f, 0.9f);
        Color sameRgb = new Color(0.2f, 0.45f, 0.82f, 0.9f);

        // Constructors.
        T("Color.ctor_rgba", "Color(a, b, c, d)", new Color(0.1f, 0.25f, 0.7f, 0.4f), 0.1f, 0.25f, 0.7f, 0.4f);
        T("Color.ctor_rgb", "Color(a, b, c)", new Color(0.1f, 0.25f, 0.7f), 0.1f, 0.25f, 0.7f);
        T("Color.ctor_color_alpha", "Color(a, b)", new Color(a, 0.3f), a, 0.3f);
        T("Color.ctor_color", "Color(a, 1.0)", new Color(a), a);
        T("Color.ctor_uint", "Color.hex(a)", new Color(0x336699CCu), 0x336699CCL);
        T("Color.ctor_ulong", "Color.hex64(a)", new Color(0x7FFF4000C000FFFFul), 0x7FFF4000C000FFFFL);
        T("Color.ctor_string_html", "Color(a)", new Color("#336699cc"), "#336699cc");
        T("Color.ctor_string_named", "Color(a)", new Color("Medium sea_green"), "Medium sea_green");
        T("Color.ctor_string_alpha", "Color(a, b)", new Color("rebeccapurple", 0.25f), "rebeccapurple", 0.25f);
        T("Color.ctor_string_html_alpha", "Color(a, b)", new Color("fa3", 0.75f), "fa3", 0.75f);

        // The 8 bit components.
        T("Color.R8_get", "a.r8", a.R8, a);
        T("Color.G8_get", "a.g8", a.G8, a);
        T("Color.B8_get", "a.b8", a.B8, a);
        T("Color.A8_get", "a.a8", a.A8, a);
        T("Color.R8_get_above_1", "a.r8", hdr.R8, hdr);
        T("Color.G8_get_below_0", "a.g8", hdr.G8, hdr);
        T("Color.A8_get_above_1", "a.a8", hdr.A8, hdr);
        Color set8 = a;
        set8.R8 = 200;
        T("Color.R8_set", "Color(b / 255.0, a.g, a.b, a.a)", set8, a, 200);
        set8 = a;
        set8.G8 = 17;
        T("Color.G8_set", "Color(a.r, b / 255.0, a.b, a.a)", set8, a, 17);
        set8 = a;
        set8.B8 = 128;
        T("Color.B8_set", "Color(a.r, a.g, b / 255.0, a.a)", set8, a, 128);
        set8 = a;
        set8.A8 = 255;
        T("Color.A8_set", "Color(a.r, a.g, a.b, b / 255.0)", set8, a, 255);

        // Hue, saturation and value.
        T("Color.H_get_blue_max", "a.h", a.H, a);
        T("Color.H_get_red_max", "a.h", b.H, b);
        T("Color.H_get_green_max", "a.h", greenMax.H, greenMax);
        T("Color.H_get_negative_before_wrap", "a.h", new Color(0.9f, 0.1f, 0.4f).H, new Color(0.9f, 0.1f, 0.4f));
        T("Color.H_get_gray", "a.h", new Color(0.4f, 0.4f, 0.4f).H, new Color(0.4f, 0.4f, 0.4f));
        T("Color.S_get", "a.s", a.S, a);
        T("Color.S_get_2", "a.s", b.S, b);
        T("Color.S_get_black", "a.s", new Color(0, 0, 0).S, new Color(0, 0, 0));
        T("Color.V_get", "a.v", a.V, a);
        T("Color.V_get_2", "a.v", greenMax.V, greenMax);
        Color setHsv = a;
        setHsv.H = 0.35f;
        T("Color.H_set", "Color.from_hsv(b, a.s, a.v, a.a)", setHsv, a, 0.35f);
        setHsv = a;
        setHsv.S = 0.25f;
        T("Color.S_set", "Color.from_hsv(a.h, b, a.v, a.a)", setHsv, a, 0.25f);
        setHsv = a;
        setHsv.V = 0.5f;
        T("Color.V_set", "Color.from_hsv(a.h, a.s, b, a.a)", setHsv, a, 0.5f);

        T("Color.Luminance", "a.get_luminance()", a.Luminance, a);

        // Indexer.
        T("Color.indexer_get_0", "a[0]", a[0], a);
        T("Color.indexer_get_1", "a[1]", a[1], a);
        T("Color.indexer_get_2", "a[2]", a[2], a);
        T("Color.indexer_get_3", "a[3]", a[3], a);
        Color setIndex = a;
        setIndex[0] = 0.7f;
        T("Color.indexer_set_0", "Color(b, a.g, a.b, a.a)", setIndex, a, 0.7f);
        setIndex = a;
        setIndex[1] = 0.7f;
        T("Color.indexer_set_1", "Color(a.r, b, a.b, a.a)", setIndex, a, 0.7f);
        setIndex = a;
        setIndex[2] = 0.7f;
        T("Color.indexer_set_2", "Color(a.r, a.g, b, a.a)", setIndex, a, 0.7f);
        setIndex = a;
        setIndex[3] = 0.7f;
        T("Color.indexer_set_3", "Color(a.r, a.g, a.b, b)", setIndex, a, 0.7f);

        // Methods.
        T("Color.Blend", "a.blend(b)", a.Blend(b), a, b);
        T("Color.Blend_reversed", "a.blend(b)", b.Blend(a), b, a);
        T("Color.Blend_both_transparent", "a.blend(b)", new Color(0.5f, 0.6f, 0.7f, 0).Blend(new Color(0.1f, 0.2f, 0.3f, 0)), new Color(0.5f, 0.6f, 0.7f, 0), new Color(0.1f, 0.2f, 0.3f, 0));
        T("Color.Clamp_default", "a.clamp()", hdr.Clamp(), hdr);
        T("Color.Clamp_min_max", "a.clamp(b, c)", hdr.Clamp(new Color(0.1f, 0.1f, 0.6f, 0.2f), new Color(0.9f, 0.8f, 0.7f, 0.5f)), hdr, new Color(0.1f, 0.1f, 0.6f, 0.2f), new Color(0.9f, 0.8f, 0.7f, 0.5f));
        T("Color.Clamp_min", "a.clamp(b)", hdr.Clamp(new Color(0.1f, 0.1f, 0.6f, 0.2f)), hdr, new Color(0.1f, 0.1f, 0.6f, 0.2f));
        T("Color.Darkened", "a.darkened(b)", a.Darkened(0.3f), a, 0.3f);
        T("Color.Inverted", "a.inverted()", a.Inverted(), a);
        T("Color.Lightened", "a.lightened(b)", a.Lightened(0.3f), a, 0.3f);
        T("Color.Lerp", "a.lerp(b, c)", a.Lerp(b, 0.35f), a, b, 0.35f);
        T("Color.Lerp_outside", "a.lerp(b, c)", a.Lerp(b, 1.5f), a, b, 1.5f);
        T("Color.LinearToSrgb", "a.linear_to_srgb()", a.LinearToSrgb(), a);
        T("Color.LinearToSrgb_small", "a.linear_to_srgb()", new Color(0.002f, 0.5f, 0.9f, 0.3f).LinearToSrgb(), new Color(0.002f, 0.5f, 0.9f, 0.3f));
        T("Color.SrgbToLinear", "a.srgb_to_linear()", a.SrgbToLinear(), a);
        T("Color.SrgbToLinear_small", "a.srgb_to_linear()", new Color(0.03f, 0.5f, 0.9f, 0.3f).SrgbToLinear(), new Color(0.03f, 0.5f, 0.9f, 0.3f));

        // Integers. GDScript's integers are signed 64 bit, so the unsigned results are compared as long.
        T("Color.ToAbgr32", "a.to_abgr32()", (long)a.ToAbgr32(), a);
        T("Color.ToArgb32", "a.to_argb32()", (long)a.ToArgb32(), a);
        T("Color.ToRgba32", "a.to_rgba32()", (long)a.ToRgba32(), a);
        T("Color.ToRgba32_2", "a.to_rgba32()", (long)b.ToRgba32(), b);
        T("Color.ToAbgr64", "a.to_abgr64()", (long)a.ToAbgr64(), a);
        T("Color.ToArgb64", "a.to_argb64()", (long)a.ToArgb64(), a);
        T("Color.ToRgba64", "a.to_rgba64()", (long)a.ToRgba64(), a);
        T("Color.ToRgba64_top_bit", "a.to_rgba64()", (long)b.ToRgba64(), b);
        T("Color.ToRgba32_roundtrip", "Color.hex(a).to_rgba32()", (long)new Color(0x336699CCu).ToRgba32(), 0x336699CCL);
        T("Color.ToRgba64_roundtrip", "Color.hex64(a).to_rgba64()", (long)new Color(0x7FFF4000C000FFFFul).ToRgba64(), 0x7FFF4000C000FFFFL);

        // HTML.
        T("Color.ToHtml", "a.to_html()", a.ToHtml(), a);
        T("Color.ToHtml_no_alpha", "a.to_html(b)", a.ToHtml(false), a, false);
        T("Color.ToHtml_with_alpha", "a.to_html(b)", b.ToHtml(true), b, true);
        T("Color.ToHtml_out_of_range", "a.to_html()", hdr.ToHtml(), hdr);
        T("Color.FromHtml_3", "Color.html(a)", Color.FromHtml("#abc"), "#abc");
        T("Color.FromHtml_4", "Color.html(a)", Color.FromHtml("aBcD"), "aBcD");
        T("Color.FromHtml_6", "Color.html(a)", Color.FromHtml("336699"), "336699");
        T("Color.FromHtml_8", "Color.html(a)", Color.FromHtml("#336699CC"), "#336699CC");
        T("Color.FromHtml_empty", "Color.html(a)", Color.FromHtml(""), "");
        T("Color.HtmlIsValid_6", "Color.html_is_valid(a)", Color.HtmlIsValid("#55aaFF"), "#55aaFF");
        T("Color.HtmlIsValid_8", "Color.html_is_valid(a)", Color.HtmlIsValid("55AAFF20"), "55AAFF20");
        T("Color.HtmlIsValid_3", "Color.html_is_valid(a)", Color.HtmlIsValid("#fab"), "#fab");
        T("Color.HtmlIsValid_4", "Color.html_is_valid(a)", Color.HtmlIsValid("fabc"), "fabc");
        T("Color.HtmlIsValid_bad_digit", "Color.html_is_valid(a)", Color.HtmlIsValid("55aaFG"), "55aaFG");
        T("Color.HtmlIsValid_bad_length", "Color.html_is_valid(a)", Color.HtmlIsValid("#12345"), "#12345");
        T("Color.HtmlIsValid_hash_only", "Color.html_is_valid(a)", Color.HtmlIsValid("#"), "#");
        T("Color.HtmlIsValid_empty", "Color.html_is_valid(a)", Color.HtmlIsValid(""), "");
        T("Color.FromString_html", "Color.from_string(a, b)", Color.FromString("#abc", b), "#abc", b);
        T("Color.FromString_named", "Color.from_string(a, b)", Color.FromString("Dark slate-gray", b), "Dark slate-gray", b);
        T("Color.FromString_default", "Color.from_string(a, b)", Color.FromString("not a color", b), "not a color", b);

        // Static makers.
        T("Color.Color8", "Color.from_rgba8(a, b, c, d)", Color.Color8(12, 200, 99, 180), 12, 200, 99, 180);
        T("Color.Color8_opaque", "Color.from_rgba8(a, b, c)", Color.Color8(255, 0, 1), 255, 0, 1);
        T("Color.FromHsv_sector0", "Color.from_hsv(a, b, c, d)", Color.FromHsv(0.05f, 0.65f, 0.8f, 0.5f), 0.05f, 0.65f, 0.8f, 0.5f);
        T("Color.FromHsv_sector1", "Color.from_hsv(a, b, c, d)", Color.FromHsv(0.2f, 0.65f, 0.8f, 0.5f), 0.2f, 0.65f, 0.8f, 0.5f);
        T("Color.FromHsv_sector2", "Color.from_hsv(a, b, c, d)", Color.FromHsv(0.4f, 0.65f, 0.8f, 0.5f), 0.4f, 0.65f, 0.8f, 0.5f);
        T("Color.FromHsv_sector3", "Color.from_hsv(a, b, c, d)", Color.FromHsv(0.55f, 0.65f, 0.8f, 0.5f), 0.55f, 0.65f, 0.8f, 0.5f);
        T("Color.FromHsv_sector4", "Color.from_hsv(a, b, c, d)", Color.FromHsv(0.7f, 0.65f, 0.8f, 0.5f), 0.7f, 0.65f, 0.8f, 0.5f);
        T("Color.FromHsv_sector5", "Color.from_hsv(a, b, c, d)", Color.FromHsv(0.9f, 0.65f, 0.8f, 0.5f), 0.9f, 0.65f, 0.8f, 0.5f);
        T("Color.FromHsv_hue_above_1", "Color.from_hsv(a, b, c, d)", Color.FromHsv(1.3f, 0.65f, 0.8f, 0.5f), 1.3f, 0.65f, 0.8f, 0.5f);
        T("Color.FromHsv_hue_negative", "Color.from_hsv(a, b, c, d)", Color.FromHsv(-0.4f, 0.65f, 0.8f, 0.5f), -0.4f, 0.65f, 0.8f, 0.5f);
        T("Color.FromHsv_gray", "Color.from_hsv(a, b, c, d)", Color.FromHsv(0.3f, 0.0f, 0.8f, 0.5f), 0.3f, 0.0f, 0.8f, 0.5f);
        T("Color.FromHsv_opaque", "Color.from_hsv(a, b, c)", Color.FromHsv(0.62f, 0.4f, 0.9f), 0.62f, 0.4f, 0.9f);
        T("Color.FromHsv_roundtrip", "Color.from_hsv(a.h, a.s, a.v, a.a)", Color.FromHsv(a.H, a.S, a.V, a.A), a);
        a.ToHsv(out float hue, out float saturation, out float value);
        T("Color.ToHsv_hue", "a.h", hue, a);
        T("Color.ToHsv_saturation", "a.s", saturation, a);
        T("Color.ToHsv_value", "a.v", value, a);
        b.ToHsv(out hue, out saturation, out value);
        T("Color.ToHsv_hue_2", "a.h", hue, b);
        T("Color.ToHsv_saturation_2", "a.s", saturation, b);
        T("Color.ToHsv_value_2", "a.v", value, b);
        uint rgbe = (16u << 27) | (300u << 18) | (200u << 9) | 100u;
        T("Color.FromRgbe9995", "Color.from_rgbe9995(a)", Color.FromRgbe9995(rgbe), (long)rgbe);
        T("Color.FromRgbe9995_small_exponent", "Color.from_rgbe9995(a)", Color.FromRgbe9995((3u << 27) | (511u << 18) | (1u << 9) | 77u), (long)((3u << 27) | (511u << 18) | (1u << 9) | 77u));
        T("Color.FromRgbe9995_all_bits", "Color.from_rgbe9995(a)", Color.FromRgbe9995(0xFFFFFFFFu), 0xFFFFFFFFL);

        // Comparisons.
        Color nearA = new Color(0.2f + 1e-7f, 0.45f, 0.82f - 1e-7f, 0.6f);
        T("Color.IsEqualApprox_true", "a.is_equal_approx(b)", a.IsEqualApprox(nearA), a, nearA);
        T("Color.IsEqualApprox_false", "a.is_equal_approx(b)", a.IsEqualApprox(sameRgb), a, sameRgb);
        T("Color.Equals_true", "a == b", a.Equals(new Color(0.2f, 0.45f, 0.82f, 0.6f)), a, new Color(0.2f, 0.45f, 0.82f, 0.6f));
        T("Color.Equals_false", "a == b", a.Equals(sameRgb), a, sameRgb);
        T("Color.Equals_object", "a == b", a.Equals((object)new Color(0.2f, 0.45f, 0.82f, 0.6f)), a, new Color(0.2f, 0.45f, 0.82f, 0.6f));
        T("Color.op_Equality_true", "a == b", a == new Color(0.2f, 0.45f, 0.82f, 0.6f), a, new Color(0.2f, 0.45f, 0.82f, 0.6f));
        T("Color.op_Equality_false", "a == b", a == b, a, b);
        T("Color.op_Inequality_true", "a != b", a != b, a, b);
        T("Color.op_Inequality_false", "a != b", a != new Color(0.2f, 0.45f, 0.82f, 0.6f), a, new Color(0.2f, 0.45f, 0.82f, 0.6f));
        // GDScript has no ordering of colors: the arrays of the components compare the same way, in the order R, G, B, A.
        string less = "[a.r, a.g, a.b, a.a] < [b.r, b.g, b.b, b.a]";
        string lessEqual = "[a.r, a.g, a.b, a.a] <= [b.r, b.g, b.b, b.a]";
        string greater = "[a.r, a.g, a.b, a.a] > [b.r, b.g, b.b, b.a]";
        string greaterEqual = "[a.r, a.g, a.b, a.a] >= [b.r, b.g, b.b, b.a]";
        T("Color.op_LessThan_r", less, a < b, a, b);
        T("Color.op_LessThan_b", less, a < sameRg, a, sameRg);
        T("Color.op_LessThan_a", less, a < sameRgb, a, sameRgb);
        T("Color.op_LessThan_same", less, a < new Color(0.2f, 0.45f, 0.82f, 0.6f), a, new Color(0.2f, 0.45f, 0.82f, 0.6f));
        T("Color.op_LessThanOrEqual_r", lessEqual, b <= a, b, a);
        T("Color.op_LessThanOrEqual_b", lessEqual, a <= sameRg, a, sameRg);
        T("Color.op_LessThanOrEqual_a", lessEqual, sameRgb <= a, sameRgb, a);
        T("Color.op_LessThanOrEqual_same", lessEqual, a <= new Color(0.2f, 0.45f, 0.82f, 0.6f), a, new Color(0.2f, 0.45f, 0.82f, 0.6f));
        T("Color.op_GreaterThan_r", greater, a > b, a, b);
        T("Color.op_GreaterThan_b", greater, a > sameRg, a, sameRg);
        T("Color.op_GreaterThan_a", greater, sameRgb > a, sameRgb, a);
        T("Color.op_GreaterThan_same", greater, a > new Color(0.2f, 0.45f, 0.82f, 0.6f), a, new Color(0.2f, 0.45f, 0.82f, 0.6f));
        T("Color.op_GreaterThanOrEqual_r", greaterEqual, b >= a, b, a);
        T("Color.op_GreaterThanOrEqual_b", greaterEqual, sameRg >= a, sameRg, a);
        T("Color.op_GreaterThanOrEqual_a", greaterEqual, a >= sameRgb, a, sameRgb);
        T("Color.op_GreaterThanOrEqual_same", greaterEqual, a >= new Color(0.2f, 0.45f, 0.82f, 0.6f), a, new Color(0.2f, 0.45f, 0.82f, 0.6f));

        // Arithmetic.
        T("Color.op_Addition", "a + b", a + b, a, b);
        T("Color.op_Subtraction", "a - b", a - b, a, b);
        T("Color.op_UnaryPlus", "a", +a, a);
        T("Color.op_UnaryNegation", "-a", -a, a);
        T("Color.op_Multiply_scalar", "a * b", a * 2.5f, a, 2.5f);
        T("Color.op_Multiply_scalar_left", "a * b", 2.5f * a, 2.5f, a);
        T("Color.op_Multiply_color", "a * b", a * b, a, b);
        T("Color.op_Division_scalar", "a / b", a / 2.5f, a, 2.5f);
        T("Color.op_Division_color", "a / b", a / b, a, b);

        // GetHashCode has no counterpart in the engine. ToString is not compared: the engine writes 4 decimals,
        // and float.ToString() follows the runtime.

        // The named colors: each constant, and each found by its name.
        T("Colors.AliceBlue", "Color.ALICE_BLUE", Colors.AliceBlue);
        T("Colors.byName.AliceBlue", "Color(a)", new Color("alice_blue"), "alice_blue");
        T("Colors.AntiqueWhite", "Color.ANTIQUE_WHITE", Colors.AntiqueWhite);
        T("Colors.byName.AntiqueWhite", "Color(a)", new Color("antique_white"), "antique_white");
        T("Colors.Aqua", "Color.AQUA", Colors.Aqua);
        T("Colors.byName.Aqua", "Color(a)", new Color("aqua"), "aqua");
        T("Colors.Aquamarine", "Color.AQUAMARINE", Colors.Aquamarine);
        T("Colors.byName.Aquamarine", "Color(a)", new Color("aquamarine"), "aquamarine");
        T("Colors.Azure", "Color.AZURE", Colors.Azure);
        T("Colors.byName.Azure", "Color(a)", new Color("azure"), "azure");
        T("Colors.Beige", "Color.BEIGE", Colors.Beige);
        T("Colors.byName.Beige", "Color(a)", new Color("beige"), "beige");
        T("Colors.Bisque", "Color.BISQUE", Colors.Bisque);
        T("Colors.byName.Bisque", "Color(a)", new Color("bisque"), "bisque");
        T("Colors.Black", "Color.BLACK", Colors.Black);
        T("Colors.byName.Black", "Color(a)", new Color("black"), "black");
        T("Colors.BlanchedAlmond", "Color.BLANCHED_ALMOND", Colors.BlanchedAlmond);
        T("Colors.byName.BlanchedAlmond", "Color(a)", new Color("blanched_almond"), "blanched_almond");
        T("Colors.Blue", "Color.BLUE", Colors.Blue);
        T("Colors.byName.Blue", "Color(a)", new Color("blue"), "blue");
        T("Colors.BlueViolet", "Color.BLUE_VIOLET", Colors.BlueViolet);
        T("Colors.byName.BlueViolet", "Color(a)", new Color("blue_violet"), "blue_violet");
        T("Colors.Brown", "Color.BROWN", Colors.Brown);
        T("Colors.byName.Brown", "Color(a)", new Color("brown"), "brown");
        T("Colors.Burlywood", "Color.BURLYWOOD", Colors.Burlywood);
        T("Colors.byName.Burlywood", "Color(a)", new Color("burlywood"), "burlywood");
        T("Colors.CadetBlue", "Color.CADET_BLUE", Colors.CadetBlue);
        T("Colors.byName.CadetBlue", "Color(a)", new Color("cadet_blue"), "cadet_blue");
        T("Colors.Chartreuse", "Color.CHARTREUSE", Colors.Chartreuse);
        T("Colors.byName.Chartreuse", "Color(a)", new Color("chartreuse"), "chartreuse");
        T("Colors.Chocolate", "Color.CHOCOLATE", Colors.Chocolate);
        T("Colors.byName.Chocolate", "Color(a)", new Color("chocolate"), "chocolate");
        T("Colors.Coral", "Color.CORAL", Colors.Coral);
        T("Colors.byName.Coral", "Color(a)", new Color("coral"), "coral");
        T("Colors.CornflowerBlue", "Color.CORNFLOWER_BLUE", Colors.CornflowerBlue);
        T("Colors.byName.CornflowerBlue", "Color(a)", new Color("cornflower_blue"), "cornflower_blue");
        T("Colors.Cornsilk", "Color.CORNSILK", Colors.Cornsilk);
        T("Colors.byName.Cornsilk", "Color(a)", new Color("cornsilk"), "cornsilk");
        T("Colors.Crimson", "Color.CRIMSON", Colors.Crimson);
        T("Colors.byName.Crimson", "Color(a)", new Color("crimson"), "crimson");
        T("Colors.Cyan", "Color.CYAN", Colors.Cyan);
        T("Colors.byName.Cyan", "Color(a)", new Color("cyan"), "cyan");
        T("Colors.DarkBlue", "Color.DARK_BLUE", Colors.DarkBlue);
        T("Colors.byName.DarkBlue", "Color(a)", new Color("dark_blue"), "dark_blue");
        T("Colors.DarkCyan", "Color.DARK_CYAN", Colors.DarkCyan);
        T("Colors.byName.DarkCyan", "Color(a)", new Color("dark_cyan"), "dark_cyan");
        T("Colors.DarkGoldenrod", "Color.DARK_GOLDENROD", Colors.DarkGoldenrod);
        T("Colors.byName.DarkGoldenrod", "Color(a)", new Color("dark_goldenrod"), "dark_goldenrod");
        T("Colors.DarkGray", "Color.DARK_GRAY", Colors.DarkGray);
        T("Colors.byName.DarkGray", "Color(a)", new Color("dark_gray"), "dark_gray");
        T("Colors.DarkGreen", "Color.DARK_GREEN", Colors.DarkGreen);
        T("Colors.byName.DarkGreen", "Color(a)", new Color("dark_green"), "dark_green");
        T("Colors.DarkKhaki", "Color.DARK_KHAKI", Colors.DarkKhaki);
        T("Colors.byName.DarkKhaki", "Color(a)", new Color("dark_khaki"), "dark_khaki");
        T("Colors.DarkMagenta", "Color.DARK_MAGENTA", Colors.DarkMagenta);
        T("Colors.byName.DarkMagenta", "Color(a)", new Color("dark_magenta"), "dark_magenta");
        T("Colors.DarkOliveGreen", "Color.DARK_OLIVE_GREEN", Colors.DarkOliveGreen);
        T("Colors.byName.DarkOliveGreen", "Color(a)", new Color("dark_olive_green"), "dark_olive_green");
        T("Colors.DarkOrange", "Color.DARK_ORANGE", Colors.DarkOrange);
        T("Colors.byName.DarkOrange", "Color(a)", new Color("dark_orange"), "dark_orange");
        T("Colors.DarkOrchid", "Color.DARK_ORCHID", Colors.DarkOrchid);
        T("Colors.byName.DarkOrchid", "Color(a)", new Color("dark_orchid"), "dark_orchid");
        T("Colors.DarkRed", "Color.DARK_RED", Colors.DarkRed);
        T("Colors.byName.DarkRed", "Color(a)", new Color("dark_red"), "dark_red");
        T("Colors.DarkSalmon", "Color.DARK_SALMON", Colors.DarkSalmon);
        T("Colors.byName.DarkSalmon", "Color(a)", new Color("dark_salmon"), "dark_salmon");
        T("Colors.DarkSeaGreen", "Color.DARK_SEA_GREEN", Colors.DarkSeaGreen);
        T("Colors.byName.DarkSeaGreen", "Color(a)", new Color("dark_sea_green"), "dark_sea_green");
        T("Colors.DarkSlateBlue", "Color.DARK_SLATE_BLUE", Colors.DarkSlateBlue);
        T("Colors.byName.DarkSlateBlue", "Color(a)", new Color("dark_slate_blue"), "dark_slate_blue");
        T("Colors.DarkSlateGray", "Color.DARK_SLATE_GRAY", Colors.DarkSlateGray);
        T("Colors.byName.DarkSlateGray", "Color(a)", new Color("dark_slate_gray"), "dark_slate_gray");
        T("Colors.DarkTurquoise", "Color.DARK_TURQUOISE", Colors.DarkTurquoise);
        T("Colors.byName.DarkTurquoise", "Color(a)", new Color("dark_turquoise"), "dark_turquoise");
        T("Colors.DarkViolet", "Color.DARK_VIOLET", Colors.DarkViolet);
        T("Colors.byName.DarkViolet", "Color(a)", new Color("dark_violet"), "dark_violet");
        T("Colors.DeepPink", "Color.DEEP_PINK", Colors.DeepPink);
        T("Colors.byName.DeepPink", "Color(a)", new Color("deep_pink"), "deep_pink");
        T("Colors.DeepSkyBlue", "Color.DEEP_SKY_BLUE", Colors.DeepSkyBlue);
        T("Colors.byName.DeepSkyBlue", "Color(a)", new Color("deep_sky_blue"), "deep_sky_blue");
        T("Colors.DimGray", "Color.DIM_GRAY", Colors.DimGray);
        T("Colors.byName.DimGray", "Color(a)", new Color("dim_gray"), "dim_gray");
        T("Colors.DodgerBlue", "Color.DODGER_BLUE", Colors.DodgerBlue);
        T("Colors.byName.DodgerBlue", "Color(a)", new Color("dodger_blue"), "dodger_blue");
        T("Colors.Firebrick", "Color.FIREBRICK", Colors.Firebrick);
        T("Colors.byName.Firebrick", "Color(a)", new Color("firebrick"), "firebrick");
        T("Colors.FloralWhite", "Color.FLORAL_WHITE", Colors.FloralWhite);
        T("Colors.byName.FloralWhite", "Color(a)", new Color("floral_white"), "floral_white");
        T("Colors.ForestGreen", "Color.FOREST_GREEN", Colors.ForestGreen);
        T("Colors.byName.ForestGreen", "Color(a)", new Color("forest_green"), "forest_green");
        T("Colors.Fuchsia", "Color.FUCHSIA", Colors.Fuchsia);
        T("Colors.byName.Fuchsia", "Color(a)", new Color("fuchsia"), "fuchsia");
        T("Colors.Gainsboro", "Color.GAINSBORO", Colors.Gainsboro);
        T("Colors.byName.Gainsboro", "Color(a)", new Color("gainsboro"), "gainsboro");
        T("Colors.GhostWhite", "Color.GHOST_WHITE", Colors.GhostWhite);
        T("Colors.byName.GhostWhite", "Color(a)", new Color("ghost_white"), "ghost_white");
        T("Colors.Gold", "Color.GOLD", Colors.Gold);
        T("Colors.byName.Gold", "Color(a)", new Color("gold"), "gold");
        T("Colors.Goldenrod", "Color.GOLDENROD", Colors.Goldenrod);
        T("Colors.byName.Goldenrod", "Color(a)", new Color("goldenrod"), "goldenrod");
        T("Colors.Gray", "Color.GRAY", Colors.Gray);
        T("Colors.byName.Gray", "Color(a)", new Color("gray"), "gray");
        T("Colors.Green", "Color.GREEN", Colors.Green);
        T("Colors.byName.Green", "Color(a)", new Color("green"), "green");
        T("Colors.GreenYellow", "Color.GREEN_YELLOW", Colors.GreenYellow);
        T("Colors.byName.GreenYellow", "Color(a)", new Color("green_yellow"), "green_yellow");
        T("Colors.Honeydew", "Color.HONEYDEW", Colors.Honeydew);
        T("Colors.byName.Honeydew", "Color(a)", new Color("honeydew"), "honeydew");
        T("Colors.HotPink", "Color.HOT_PINK", Colors.HotPink);
        T("Colors.byName.HotPink", "Color(a)", new Color("hot_pink"), "hot_pink");
        T("Colors.IndianRed", "Color.INDIAN_RED", Colors.IndianRed);
        T("Colors.byName.IndianRed", "Color(a)", new Color("indian_red"), "indian_red");
        T("Colors.Indigo", "Color.INDIGO", Colors.Indigo);
        T("Colors.byName.Indigo", "Color(a)", new Color("indigo"), "indigo");
        T("Colors.Ivory", "Color.IVORY", Colors.Ivory);
        T("Colors.byName.Ivory", "Color(a)", new Color("ivory"), "ivory");
        T("Colors.Khaki", "Color.KHAKI", Colors.Khaki);
        T("Colors.byName.Khaki", "Color(a)", new Color("khaki"), "khaki");
        T("Colors.Lavender", "Color.LAVENDER", Colors.Lavender);
        T("Colors.byName.Lavender", "Color(a)", new Color("lavender"), "lavender");
        T("Colors.LavenderBlush", "Color.LAVENDER_BLUSH", Colors.LavenderBlush);
        T("Colors.byName.LavenderBlush", "Color(a)", new Color("lavender_blush"), "lavender_blush");
        T("Colors.LawnGreen", "Color.LAWN_GREEN", Colors.LawnGreen);
        T("Colors.byName.LawnGreen", "Color(a)", new Color("lawn_green"), "lawn_green");
        T("Colors.LemonChiffon", "Color.LEMON_CHIFFON", Colors.LemonChiffon);
        T("Colors.byName.LemonChiffon", "Color(a)", new Color("lemon_chiffon"), "lemon_chiffon");
        T("Colors.LightBlue", "Color.LIGHT_BLUE", Colors.LightBlue);
        T("Colors.byName.LightBlue", "Color(a)", new Color("light_blue"), "light_blue");
        T("Colors.LightCoral", "Color.LIGHT_CORAL", Colors.LightCoral);
        T("Colors.byName.LightCoral", "Color(a)", new Color("light_coral"), "light_coral");
        T("Colors.LightCyan", "Color.LIGHT_CYAN", Colors.LightCyan);
        T("Colors.byName.LightCyan", "Color(a)", new Color("light_cyan"), "light_cyan");
        T("Colors.LightGoldenrod", "Color.LIGHT_GOLDENROD", Colors.LightGoldenrod);
        T("Colors.byName.LightGoldenrod", "Color(a)", new Color("light_goldenrod"), "light_goldenrod");
        T("Colors.LightGray", "Color.LIGHT_GRAY", Colors.LightGray);
        T("Colors.byName.LightGray", "Color(a)", new Color("light_gray"), "light_gray");
        T("Colors.LightGreen", "Color.LIGHT_GREEN", Colors.LightGreen);
        T("Colors.byName.LightGreen", "Color(a)", new Color("light_green"), "light_green");
        T("Colors.LightPink", "Color.LIGHT_PINK", Colors.LightPink);
        T("Colors.byName.LightPink", "Color(a)", new Color("light_pink"), "light_pink");
        T("Colors.LightSalmon", "Color.LIGHT_SALMON", Colors.LightSalmon);
        T("Colors.byName.LightSalmon", "Color(a)", new Color("light_salmon"), "light_salmon");
        T("Colors.LightSeaGreen", "Color.LIGHT_SEA_GREEN", Colors.LightSeaGreen);
        T("Colors.byName.LightSeaGreen", "Color(a)", new Color("light_sea_green"), "light_sea_green");
        T("Colors.LightSkyBlue", "Color.LIGHT_SKY_BLUE", Colors.LightSkyBlue);
        T("Colors.byName.LightSkyBlue", "Color(a)", new Color("light_sky_blue"), "light_sky_blue");
        T("Colors.LightSlateGray", "Color.LIGHT_SLATE_GRAY", Colors.LightSlateGray);
        T("Colors.byName.LightSlateGray", "Color(a)", new Color("light_slate_gray"), "light_slate_gray");
        T("Colors.LightSteelBlue", "Color.LIGHT_STEEL_BLUE", Colors.LightSteelBlue);
        T("Colors.byName.LightSteelBlue", "Color(a)", new Color("light_steel_blue"), "light_steel_blue");
        T("Colors.LightYellow", "Color.LIGHT_YELLOW", Colors.LightYellow);
        T("Colors.byName.LightYellow", "Color(a)", new Color("light_yellow"), "light_yellow");
        T("Colors.Lime", "Color.LIME", Colors.Lime);
        T("Colors.byName.Lime", "Color(a)", new Color("lime"), "lime");
        T("Colors.LimeGreen", "Color.LIME_GREEN", Colors.LimeGreen);
        T("Colors.byName.LimeGreen", "Color(a)", new Color("lime_green"), "lime_green");
        T("Colors.Linen", "Color.LINEN", Colors.Linen);
        T("Colors.byName.Linen", "Color(a)", new Color("linen"), "linen");
        T("Colors.Magenta", "Color.MAGENTA", Colors.Magenta);
        T("Colors.byName.Magenta", "Color(a)", new Color("magenta"), "magenta");
        T("Colors.Maroon", "Color.MAROON", Colors.Maroon);
        T("Colors.byName.Maroon", "Color(a)", new Color("maroon"), "maroon");
        T("Colors.MediumAquamarine", "Color.MEDIUM_AQUAMARINE", Colors.MediumAquamarine);
        T("Colors.byName.MediumAquamarine", "Color(a)", new Color("medium_aquamarine"), "medium_aquamarine");
        T("Colors.MediumBlue", "Color.MEDIUM_BLUE", Colors.MediumBlue);
        T("Colors.byName.MediumBlue", "Color(a)", new Color("medium_blue"), "medium_blue");
        T("Colors.MediumOrchid", "Color.MEDIUM_ORCHID", Colors.MediumOrchid);
        T("Colors.byName.MediumOrchid", "Color(a)", new Color("medium_orchid"), "medium_orchid");
        T("Colors.MediumPurple", "Color.MEDIUM_PURPLE", Colors.MediumPurple);
        T("Colors.byName.MediumPurple", "Color(a)", new Color("medium_purple"), "medium_purple");
        T("Colors.MediumSeaGreen", "Color.MEDIUM_SEA_GREEN", Colors.MediumSeaGreen);
        T("Colors.byName.MediumSeaGreen", "Color(a)", new Color("medium_sea_green"), "medium_sea_green");
        T("Colors.MediumSlateBlue", "Color.MEDIUM_SLATE_BLUE", Colors.MediumSlateBlue);
        T("Colors.byName.MediumSlateBlue", "Color(a)", new Color("medium_slate_blue"), "medium_slate_blue");
        T("Colors.MediumSpringGreen", "Color.MEDIUM_SPRING_GREEN", Colors.MediumSpringGreen);
        T("Colors.byName.MediumSpringGreen", "Color(a)", new Color("medium_spring_green"), "medium_spring_green");
        T("Colors.MediumTurquoise", "Color.MEDIUM_TURQUOISE", Colors.MediumTurquoise);
        T("Colors.byName.MediumTurquoise", "Color(a)", new Color("medium_turquoise"), "medium_turquoise");
        T("Colors.MediumVioletRed", "Color.MEDIUM_VIOLET_RED", Colors.MediumVioletRed);
        T("Colors.byName.MediumVioletRed", "Color(a)", new Color("medium_violet_red"), "medium_violet_red");
        T("Colors.MidnightBlue", "Color.MIDNIGHT_BLUE", Colors.MidnightBlue);
        T("Colors.byName.MidnightBlue", "Color(a)", new Color("midnight_blue"), "midnight_blue");
        T("Colors.MintCream", "Color.MINT_CREAM", Colors.MintCream);
        T("Colors.byName.MintCream", "Color(a)", new Color("mint_cream"), "mint_cream");
        T("Colors.MistyRose", "Color.MISTY_ROSE", Colors.MistyRose);
        T("Colors.byName.MistyRose", "Color(a)", new Color("misty_rose"), "misty_rose");
        T("Colors.Moccasin", "Color.MOCCASIN", Colors.Moccasin);
        T("Colors.byName.Moccasin", "Color(a)", new Color("moccasin"), "moccasin");
        T("Colors.NavajoWhite", "Color.NAVAJO_WHITE", Colors.NavajoWhite);
        T("Colors.byName.NavajoWhite", "Color(a)", new Color("navajo_white"), "navajo_white");
        T("Colors.NavyBlue", "Color.NAVY_BLUE", Colors.NavyBlue);
        T("Colors.byName.NavyBlue", "Color(a)", new Color("navy_blue"), "navy_blue");
        T("Colors.OldLace", "Color.OLD_LACE", Colors.OldLace);
        T("Colors.byName.OldLace", "Color(a)", new Color("old_lace"), "old_lace");
        T("Colors.Olive", "Color.OLIVE", Colors.Olive);
        T("Colors.byName.Olive", "Color(a)", new Color("olive"), "olive");
        T("Colors.OliveDrab", "Color.OLIVE_DRAB", Colors.OliveDrab);
        T("Colors.byName.OliveDrab", "Color(a)", new Color("olive_drab"), "olive_drab");
        T("Colors.Orange", "Color.ORANGE", Colors.Orange);
        T("Colors.byName.Orange", "Color(a)", new Color("orange"), "orange");
        T("Colors.OrangeRed", "Color.ORANGE_RED", Colors.OrangeRed);
        T("Colors.byName.OrangeRed", "Color(a)", new Color("orange_red"), "orange_red");
        T("Colors.Orchid", "Color.ORCHID", Colors.Orchid);
        T("Colors.byName.Orchid", "Color(a)", new Color("orchid"), "orchid");
        T("Colors.PaleGoldenrod", "Color.PALE_GOLDENROD", Colors.PaleGoldenrod);
        T("Colors.byName.PaleGoldenrod", "Color(a)", new Color("pale_goldenrod"), "pale_goldenrod");
        T("Colors.PaleGreen", "Color.PALE_GREEN", Colors.PaleGreen);
        T("Colors.byName.PaleGreen", "Color(a)", new Color("pale_green"), "pale_green");
        T("Colors.PaleTurquoise", "Color.PALE_TURQUOISE", Colors.PaleTurquoise);
        T("Colors.byName.PaleTurquoise", "Color(a)", new Color("pale_turquoise"), "pale_turquoise");
        T("Colors.PaleVioletRed", "Color.PALE_VIOLET_RED", Colors.PaleVioletRed);
        T("Colors.byName.PaleVioletRed", "Color(a)", new Color("pale_violet_red"), "pale_violet_red");
        T("Colors.PapayaWhip", "Color.PAPAYA_WHIP", Colors.PapayaWhip);
        T("Colors.byName.PapayaWhip", "Color(a)", new Color("papaya_whip"), "papaya_whip");
        T("Colors.PeachPuff", "Color.PEACH_PUFF", Colors.PeachPuff);
        T("Colors.byName.PeachPuff", "Color(a)", new Color("peach_puff"), "peach_puff");
        T("Colors.Peru", "Color.PERU", Colors.Peru);
        T("Colors.byName.Peru", "Color(a)", new Color("peru"), "peru");
        T("Colors.Pink", "Color.PINK", Colors.Pink);
        T("Colors.byName.Pink", "Color(a)", new Color("pink"), "pink");
        T("Colors.Plum", "Color.PLUM", Colors.Plum);
        T("Colors.byName.Plum", "Color(a)", new Color("plum"), "plum");
        T("Colors.PowderBlue", "Color.POWDER_BLUE", Colors.PowderBlue);
        T("Colors.byName.PowderBlue", "Color(a)", new Color("powder_blue"), "powder_blue");
        T("Colors.Purple", "Color.PURPLE", Colors.Purple);
        T("Colors.byName.Purple", "Color(a)", new Color("purple"), "purple");
        T("Colors.RebeccaPurple", "Color.REBECCA_PURPLE", Colors.RebeccaPurple);
        T("Colors.byName.RebeccaPurple", "Color(a)", new Color("rebecca_purple"), "rebecca_purple");
        T("Colors.Red", "Color.RED", Colors.Red);
        T("Colors.byName.Red", "Color(a)", new Color("red"), "red");
        T("Colors.RosyBrown", "Color.ROSY_BROWN", Colors.RosyBrown);
        T("Colors.byName.RosyBrown", "Color(a)", new Color("rosy_brown"), "rosy_brown");
        T("Colors.RoyalBlue", "Color.ROYAL_BLUE", Colors.RoyalBlue);
        T("Colors.byName.RoyalBlue", "Color(a)", new Color("royal_blue"), "royal_blue");
        T("Colors.SaddleBrown", "Color.SADDLE_BROWN", Colors.SaddleBrown);
        T("Colors.byName.SaddleBrown", "Color(a)", new Color("saddle_brown"), "saddle_brown");
        T("Colors.Salmon", "Color.SALMON", Colors.Salmon);
        T("Colors.byName.Salmon", "Color(a)", new Color("salmon"), "salmon");
        T("Colors.SandyBrown", "Color.SANDY_BROWN", Colors.SandyBrown);
        T("Colors.byName.SandyBrown", "Color(a)", new Color("sandy_brown"), "sandy_brown");
        T("Colors.SeaGreen", "Color.SEA_GREEN", Colors.SeaGreen);
        T("Colors.byName.SeaGreen", "Color(a)", new Color("sea_green"), "sea_green");
        T("Colors.Seashell", "Color.SEASHELL", Colors.Seashell);
        T("Colors.byName.Seashell", "Color(a)", new Color("seashell"), "seashell");
        T("Colors.Sienna", "Color.SIENNA", Colors.Sienna);
        T("Colors.byName.Sienna", "Color(a)", new Color("sienna"), "sienna");
        T("Colors.Silver", "Color.SILVER", Colors.Silver);
        T("Colors.byName.Silver", "Color(a)", new Color("silver"), "silver");
        T("Colors.SkyBlue", "Color.SKY_BLUE", Colors.SkyBlue);
        T("Colors.byName.SkyBlue", "Color(a)", new Color("sky_blue"), "sky_blue");
        T("Colors.SlateBlue", "Color.SLATE_BLUE", Colors.SlateBlue);
        T("Colors.byName.SlateBlue", "Color(a)", new Color("slate_blue"), "slate_blue");
        T("Colors.SlateGray", "Color.SLATE_GRAY", Colors.SlateGray);
        T("Colors.byName.SlateGray", "Color(a)", new Color("slate_gray"), "slate_gray");
        T("Colors.Snow", "Color.SNOW", Colors.Snow);
        T("Colors.byName.Snow", "Color(a)", new Color("snow"), "snow");
        T("Colors.SpringGreen", "Color.SPRING_GREEN", Colors.SpringGreen);
        T("Colors.byName.SpringGreen", "Color(a)", new Color("spring_green"), "spring_green");
        T("Colors.SteelBlue", "Color.STEEL_BLUE", Colors.SteelBlue);
        T("Colors.byName.SteelBlue", "Color(a)", new Color("steel_blue"), "steel_blue");
        T("Colors.Tan", "Color.TAN", Colors.Tan);
        T("Colors.byName.Tan", "Color(a)", new Color("tan"), "tan");
        T("Colors.Teal", "Color.TEAL", Colors.Teal);
        T("Colors.byName.Teal", "Color(a)", new Color("teal"), "teal");
        T("Colors.Thistle", "Color.THISTLE", Colors.Thistle);
        T("Colors.byName.Thistle", "Color(a)", new Color("thistle"), "thistle");
        T("Colors.Tomato", "Color.TOMATO", Colors.Tomato);
        T("Colors.byName.Tomato", "Color(a)", new Color("tomato"), "tomato");
        T("Colors.Transparent", "Color.TRANSPARENT", Colors.Transparent);
        T("Colors.byName.Transparent", "Color(a)", new Color("transparent"), "transparent");
        T("Colors.Turquoise", "Color.TURQUOISE", Colors.Turquoise);
        T("Colors.byName.Turquoise", "Color(a)", new Color("turquoise"), "turquoise");
        T("Colors.Violet", "Color.VIOLET", Colors.Violet);
        T("Colors.byName.Violet", "Color(a)", new Color("violet"), "violet");
        T("Colors.WebGray", "Color.WEB_GRAY", Colors.WebGray);
        T("Colors.byName.WebGray", "Color(a)", new Color("web_gray"), "web_gray");
        T("Colors.WebGreen", "Color.WEB_GREEN", Colors.WebGreen);
        T("Colors.byName.WebGreen", "Color(a)", new Color("web_green"), "web_green");
        T("Colors.WebMaroon", "Color.WEB_MAROON", Colors.WebMaroon);
        T("Colors.byName.WebMaroon", "Color(a)", new Color("web_maroon"), "web_maroon");
        T("Colors.WebPurple", "Color.WEB_PURPLE", Colors.WebPurple);
        T("Colors.byName.WebPurple", "Color(a)", new Color("web_purple"), "web_purple");
        T("Colors.Wheat", "Color.WHEAT", Colors.Wheat);
        T("Colors.byName.Wheat", "Color(a)", new Color("wheat"), "wheat");
        T("Colors.White", "Color.WHITE", Colors.White);
        T("Colors.byName.White", "Color(a)", new Color("white"), "white");
        T("Colors.WhiteSmoke", "Color.WHITE_SMOKE", Colors.WhiteSmoke);
        T("Colors.byName.WhiteSmoke", "Color(a)", new Color("white_smoke"), "white_smoke");
        T("Colors.Yellow", "Color.YELLOW", Colors.Yellow);
        T("Colors.byName.Yellow", "Color(a)", new Color("yellow"), "yellow");
        T("Colors.YellowGreen", "Color.YELLOW_GREEN", Colors.YellowGreen);
        T("Colors.byName.YellowGreen", "Color(a)", new Color("yellow_green"), "yellow_green");
    }
}
