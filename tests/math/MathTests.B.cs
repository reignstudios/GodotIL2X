// Checks of Quaternion, Basis, Transform2D, Transform3D and Projection against the engine.
// Every check gives the engine the same inputs (as a, b, c, d) and compares the results.
//
// Notes for the reader of a failure:
// - In GDScript `basis.x` and `projection.x` are columns, as X is here.
// - Checks named "..._Equivalent" have no direct GDScript counterpart and are compared with an
//   expression that has to give the same value.
// - Members without any counterpart in the engine (Equals(object), GetHashCode, Projection.ToString,
//   whose C# shape is not the engine's) are not checked here.

namespace Godot;

public partial class MathTests
{
    private void RunQuaternion()
    {
        Vector3 axisA = new Vector3(0.3f, 1f, -0.2f).Normalized();
        Vector3 axisB = new Vector3(-0.6f, 0.2f, 0.75f).Normalized();
        Quaternion a = new Quaternion(axisA, 0.8f);
        Quaternion b = new Quaternion(axisB, -1.3f);
        Quaternion c = new Quaternion(new Vector3(0.1f, -0.4f, 0.9f).Normalized(), 2.1f);
        Quaternion d = new Quaternion(new Vector3(0.7f, 0.7f, 0.1f).Normalized(), 0.4f);
        Vector3 v = new Vector3(1f, 2f, 3f);

        // Constructors and constants.
        T("Quaternion.ctor_Xyzw", "Quaternion(a, b, c, d)", new Quaternion(0.1f, -0.2f, 0.3f, 0.4f), 0.1f, -0.2f, 0.3f, 0.4f);
        T("Quaternion.ctor_AxisAngle", "Quaternion(a, b)", new Quaternion(axisA, 0.8f), axisA, 0.8f);
        T("Quaternion.ctor_AxisAngle_Negative", "Quaternion(a, b)", new Quaternion(axisB, -4.4f), axisB, -4.4f);
        T("Quaternion.ctor_Arc", "Quaternion(a, b)", new Quaternion(new Vector3(1f, 2f, 3f), new Vector3(-2f, 0.5f, 1f)), new Vector3(1f, 2f, 3f), new Vector3(-2f, 0.5f, 1f));
        T("Quaternion.ctor_Arc_Same", "Quaternion(a, b)", new Quaternion(new Vector3(1f, 2f, 3f), new Vector3(2f, 4f, 6f)), new Vector3(1f, 2f, 3f), new Vector3(2f, 4f, 6f));
        T("Quaternion.ctor_Arc_Opposite", "Quaternion(a, b)", new Quaternion(new Vector3(1f, 2f, 3f), new Vector3(-1f, -2f, -3f)), new Vector3(1f, 2f, 3f), new Vector3(-1f, -2f, -3f));
        T("Quaternion.ctor_Arc_Opposite_LargeX", "Quaternion(a, b)", new Quaternion(new Vector3(3f, 0.5f, 2f), new Vector3(-3f, -0.5f, -2f)), new Vector3(3f, 0.5f, 2f), new Vector3(-3f, -0.5f, -2f));
        T("Quaternion.Identity", "Quaternion(0, 0, 0, 1)", Quaternion.Identity);

        // From a basis: the four branches (trace above zero, and each axis as the largest of the diagonal).
        Basis rotation = new Basis(axisA, 0.8f);
        T("Quaternion.ctor_Basis", "Quaternion(a)", new Quaternion(rotation), rotation);
        Basis nearX = new Basis(new Vector3(1f, 0.1f, -0.15f).Normalized(), 3f);
        Basis nearY = new Basis(new Vector3(0.12f, 1f, 0.2f).Normalized(), 2.9f);
        Basis nearZ = new Basis(new Vector3(-0.1f, 0.14f, 1f).Normalized(), -3.05f);
        T("Quaternion.ctor_Basis_LargestX", "Quaternion(a)", new Quaternion(nearX), nearX);
        T("Quaternion.ctor_Basis_LargestY", "Quaternion(a)", new Quaternion(nearY), nearY);
        T("Quaternion.ctor_Basis_LargestZ", "Quaternion(a)", new Quaternion(nearZ), nearZ);

        // Components.
        T("Quaternion.X", "a.x", a.X, a);
        T("Quaternion.Y", "a.y", a.Y, a);
        T("Quaternion.Z", "a.z", a.Z, a);
        T("Quaternion.W", "a.w", a.W, a);
        T("Quaternion.indexer_get_0", "a[0]", a[0], a);
        T("Quaternion.indexer_get_1", "a[1]", a[1], a);
        T("Quaternion.indexer_get_2", "a[2]", a[2], a);
        T("Quaternion.indexer_get_3", "a[3]", a[3], a);
        Quaternion changed = a;
        changed[0] = 0.25f;
        changed[3] = -0.5f;
        T("Quaternion.indexer_set", "Quaternion(b, a.y, a.z, c)", changed, a, 0.25f, -0.5f);
        changed = a;
        changed[1] = 0.75f;
        changed[2] = -0.125f;
        T("Quaternion.indexer_set_YZ", "Quaternion(a.x, b, c, a.w)", changed, a, 0.75f, -0.125f);

        // Methods.
        T("Quaternion.AngleTo", "a.angle_to(b)", a.AngleTo(b), a, b);
        T("Quaternion.AngleTo_Other", "a.angle_to(b)", c.AngleTo(d), c, d);
        T("Quaternion.Dot", "a.dot(b)", a.Dot(b), a, b);
        Quaternion logOfA = a.Log();
        T("Quaternion.Log", "a.log()", logOfA, a);
        T("Quaternion.Log_NearIdentity", "a.log()", new Quaternion(axisB, 0.002f).Log(), new Quaternion(axisB, 0.002f));
        T("Quaternion.Exp", "a.exp()", logOfA.Exp(), logOfA);
        T("Quaternion.Exp_Other", "a.exp()", new Quaternion(0.4f, -1.1f, 0.3f, 0f).Exp(), new Quaternion(0.4f, -1.1f, 0.3f, 0f));
        T("Quaternion.Exp_Zero", "a.exp()", new Quaternion(0f, 0f, 0f, 0f).Exp(), new Quaternion(0f, 0f, 0f, 0f));
        T("Quaternion.GetAngle", "a.get_angle()", a.GetAngle(), a);
        T("Quaternion.GetAngle_Negative", "a.get_angle()", b.GetAngle(), b);
        T("Quaternion.GetAxis", "a.get_axis()", a.GetAxis(), a);
        T("Quaternion.GetAxis_Negative", "a.get_axis()", b.GetAxis(), b);
        T("Quaternion.GetEuler", "a.get_euler()", a.GetEuler(), a);
        T("Quaternion.GetEuler_Xyz", "a.get_euler(EULER_ORDER_XYZ)", b.GetEuler(EulerOrder.Xyz), b);
        T("Quaternion.GetEuler_Xzy", "a.get_euler(EULER_ORDER_XZY)", b.GetEuler(EulerOrder.Xzy), b);
        T("Quaternion.GetEuler_Yxz", "a.get_euler(EULER_ORDER_YXZ)", b.GetEuler(EulerOrder.Yxz), b);
        T("Quaternion.GetEuler_Yzx", "a.get_euler(EULER_ORDER_YZX)", b.GetEuler(EulerOrder.Yzx), b);
        T("Quaternion.GetEuler_Zxy", "a.get_euler(EULER_ORDER_ZXY)", b.GetEuler(EulerOrder.Zxy), b);
        T("Quaternion.GetEuler_Zyx", "a.get_euler(EULER_ORDER_ZYX)", b.GetEuler(EulerOrder.Zyx), b);
        T("Quaternion.FromEuler", "Quaternion.from_euler(a)", Quaternion.FromEuler(new Vector3(0.4f, -1.2f, 2.5f)), new Vector3(0.4f, -1.2f, 2.5f));
        T("Quaternion.Inverse", "a.inverse()", a.Inverse(), a);
        T("Quaternion.IsFinite", "a.is_finite()", a.IsFinite(), a);
        T("Quaternion.IsNormalized_True", "a.is_normalized()", a.IsNormalized(), a);
        T("Quaternion.IsNormalized_False", "a.is_normalized()", (a * 1.5f).IsNormalized(), a * 1.5f);
        T("Quaternion.Length", "a.length()", (a * 1.5f + b).Length(), a * 1.5f + b);
        T("Quaternion.LengthSquared", "a.length_squared()", (a * 1.5f + b).LengthSquared(), a * 1.5f + b);
        T("Quaternion.Normalized", "a.normalized()", (a * 1.5f + b).Normalized(), a * 1.5f + b);
        T("Quaternion.Slerp", "a.slerp(b, c)", a.Slerp(b, 0.3f), a, b, 0.3f);
        T("Quaternion.Slerp_LongWay", "a.slerp(b, c)", a.Slerp(-c, 0.65f), a, -c, 0.65f);
        T("Quaternion.Slerp_Close", "a.slerp(b, c)", a.Slerp(a, 0.4f), a, a, 0.4f);
        T("Quaternion.Slerpni", "a.slerpni(b, c)", a.Slerpni(b, 0.3f), a, b, 0.3f);
        T("Quaternion.Slerpni_LongWay", "a.slerpni(b, c)", a.Slerpni(-c, 0.65f), a, -c, 0.65f);
        T("Quaternion.SphericalCubicInterpolate", "a.spherical_cubic_interpolate(b, c, d, 0.35)", a.SphericalCubicInterpolate(b, c, d, 0.35f), a, b, c, d);
        T("Quaternion.SphericalCubicInterpolate_Flipped", "a.spherical_cubic_interpolate(b, c, d, 0.8)", a.SphericalCubicInterpolate(-b, -c, d, 0.8f), a, -b, -c, d);
        T("Quaternion.SphericalCubicInterpolateInTime", "a.spherical_cubic_interpolate_in_time(b, c, d, 0.35, 1.0, -0.5, 1.8)", a.SphericalCubicInterpolateInTime(b, c, d, 0.35f, 1.0f, -0.5f, 1.8f), a, b, c, d);
        T("Quaternion.IsEqualApprox_True", "a.is_equal_approx(b)", a.IsEqualApprox(a), a, a);
        T("Quaternion.IsEqualApprox_False", "a.is_equal_approx(b)", a.IsEqualApprox(b), a, b);

        // Operators.
        T("Quaternion.op_Multiply", "a * b", a * b, a, b);
        T("Quaternion.op_Multiply_Vector3", "a * b", a * v, a, v);
        T("Quaternion.op_Multiply_Vector3_Quaternion", "a * b", v * a, v, a);
        T("Quaternion.op_Addition", "a + b", a + b, a, b);
        T("Quaternion.op_Subtraction", "a - b", a - b, a, b);
        T("Quaternion.op_UnaryPlus", "+a", +a, a);
        T("Quaternion.op_UnaryNegation", "-a", -a, a);
        T("Quaternion.op_Multiply_Real", "a * b", a * 2.5f, a, 2.5f);
        T("Quaternion.op_Multiply_Real_Quaternion", "a * b", 2.5f * a, 2.5f, a);
        T("Quaternion.op_Division_Real", "a / b", a / 2.5f, a, 2.5f);
        T("Quaternion.op_Equality_True", "a == b", a == new Quaternion(a.X, a.Y, a.Z, a.W), a, a);
        T("Quaternion.op_Equality_False", "a == b", a == b, a, b);
        T("Quaternion.op_Inequality_True", "a != b", a != b, a, b);
        T("Quaternion.op_Inequality_False", "a != b", a != new Quaternion(a.X, a.Y, a.Z, a.W), a, a);
        T("Quaternion.Equals", "a == b", a.Equals(b), a, b);

        // The numbers are chosen so that both sides print them the same way.
        Quaternion printed = new Quaternion(0.5f, -0.25f, 1.5f, 0.125f);
        T("Quaternion.ToString", "str(a)", printed.ToString(), printed);
    }

    private void RunBasis()
    {
        Vector3 axisA = new Vector3(0.3f, 1f, -0.2f).Normalized();
        Vector3 axisB = new Vector3(-0.6f, 0.2f, 0.75f).Normalized();
        Basis rotationA = new Basis(axisA, 0.8f);
        Basis rotationB = new Basis(axisB, -1.3f);
        Basis a = rotationA.Scaled(new Vector3(1.5f, 0.5f, 2f));
        Basis b = rotationB.Scaled(new Vector3(0.8f, 1.25f, -1.1f));
        Vector3 v = new Vector3(1f, 2f, 3f);

        // Constructors and constants.
        T("Basis.ctor_AxisAngle", "Basis(a, b)", new Basis(axisA, 0.8f), axisA, 0.8f);
        T("Basis.ctor_AxisAngle_Negative", "Basis(a, b)", new Basis(axisB, -1.3f), axisB, -1.3f);
        T("Basis.ctor_Quaternion", "Basis(a)", new Basis(new Quaternion(axisB, 2.2f)), new Quaternion(axisB, 2.2f));
        T("Basis.ctor_Columns", "Basis(a, b, c)", new Basis(new Vector3(1f, 2f, 3f), new Vector3(-4f, 5f, 6f), new Vector3(7f, -8f, 9.5f)), new Vector3(1f, 2f, 3f), new Vector3(-4f, 5f, 6f), new Vector3(7f, -8f, 9.5f));
        T("Basis.ctor_Numbers", "Basis(Vector3(1, 4, 7), Vector3(2, 5, 8), Vector3(3, 6, 9.5))", new Basis(1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9.5f));
        T("Basis.Identity", "Basis(Vector3(1, 0, 0), Vector3(0, 1, 0), Vector3(0, 0, 1))", Basis.Identity);
        T("Basis.FlipX", "Basis(Vector3(-1, 0, 0), Vector3(0, 1, 0), Vector3(0, 0, 1))", Basis.FlipX);
        T("Basis.FlipY", "Basis(Vector3(1, 0, 0), Vector3(0, -1, 0), Vector3(0, 0, 1))", Basis.FlipY);
        T("Basis.FlipZ", "Basis(Vector3(1, 0, 0), Vector3(0, 1, 0), Vector3(0, 0, -1))", Basis.FlipZ);

        // Columns, rows and elements.
        T("Basis.X", "a.x", a.X, a);
        T("Basis.Y", "a.y", a.Y, a);
        T("Basis.Z", "a.z", a.Z, a);
        T("Basis.Column0", "a.x", a.Column0, a);
        T("Basis.Column1", "a.y", a.Column1, a);
        T("Basis.Column2", "a.z", a.Column2, a);
        T("Basis.Row0", "Vector3(a.x.x, a.y.x, a.z.x)", a.Row0, a);
        T("Basis.Row1", "Vector3(a.x.y, a.y.y, a.z.y)", a.Row1, a);
        T("Basis.Row2", "Vector3(a.x.z, a.y.z, a.z.z)", a.Row2, a);
        T("Basis.indexer_get_Column", "a[1]", a[1], a);
        T("Basis.indexer_get_Element", "a[2][0]", a[2, 0], a);
        T("Basis.indexer_get_Element_Other", "a[0][1]", a[0, 1], a);
        Basis changed = a;
        changed.X = v;
        T("Basis.X_set", "Basis(b, a.y, a.z)", changed, a, v);
        changed = a;
        changed.Y = v;
        T("Basis.Y_set", "Basis(a.x, b, a.z)", changed, a, v);
        changed = a;
        changed.Z = v;
        T("Basis.Z_set", "Basis(a.x, a.y, b)", changed, a, v);
        changed = a;
        changed.Column0 = v;
        changed.Column2 = -v;
        T("Basis.Column_set", "Basis(b, a.y, -b)", changed, a, v);
        changed = a;
        changed.Column1 = v;
        T("Basis.Column1_set", "Basis(a.x, b, a.z)", changed, a, v);
        changed = a;
        changed[2] = v;
        T("Basis.indexer_set_Column", "Basis(a.x, a.y, b)", changed, a, v);
        changed = a;
        changed[0] = v;
        changed[1] = -v;
        T("Basis.indexer_set_Columns", "Basis(b, -b, a.z)", changed, a, v);
        changed = a;
        changed[1, 2] = 7.5f;
        T("Basis.indexer_set_Element", "Basis(a.x, Vector3(a.y.x, a.y.y, b), a.z)", changed, a, 7.5f);
        changed = a;
        changed.Row1 = v;
        T("Basis.Row1_set", "Basis(Vector3(a.x.x, b.x, a.x.z), Vector3(a.y.x, b.y, a.y.z), Vector3(a.z.x, b.z, a.z.z))", changed, a, v);

        // Properties and methods.
        T("Basis.Scale", "a.get_scale()", a.Scale, a);
        T("Basis.Scale_Flipped", "a.get_scale()", b.Scale, b);
        T("Basis.Determinant", "a.determinant()", a.Determinant(), a);
        T("Basis.Determinant_Flipped", "a.determinant()", b.Determinant(), b);
        T("Basis.GetEuler", "a.get_euler()", rotationA.GetEuler(), rotationA);
        T("Basis.GetEuler_Xyz", "a.get_euler(EULER_ORDER_XYZ)", rotationB.GetEuler(EulerOrder.Xyz), rotationB);
        T("Basis.GetEuler_Xzy", "a.get_euler(EULER_ORDER_XZY)", rotationB.GetEuler(EulerOrder.Xzy), rotationB);
        T("Basis.GetEuler_Yxz", "a.get_euler(EULER_ORDER_YXZ)", rotationB.GetEuler(EulerOrder.Yxz), rotationB);
        T("Basis.GetEuler_Yzx", "a.get_euler(EULER_ORDER_YZX)", rotationB.GetEuler(EulerOrder.Yzx), rotationB);
        T("Basis.GetEuler_Zxy", "a.get_euler(EULER_ORDER_ZXY)", rotationB.GetEuler(EulerOrder.Zxy), rotationB);
        T("Basis.GetEuler_Zyx", "a.get_euler(EULER_ORDER_ZYX)", rotationB.GetEuler(EulerOrder.Zyx), rotationB);

        // Euler angles of pure rotations around one axis (the "simplest form" branches).
        Basis pureX = new Basis(new Vector3(1f, 0f, 0f), 0.6f);
        Basis pureY = new Basis(new Vector3(0f, 1f, 0f), -2.2f);
        T("Basis.GetEuler_Yxz_PureX", "a.get_euler(EULER_ORDER_YXZ)", pureX.GetEuler(EulerOrder.Yxz), pureX);
        T("Basis.GetEuler_Xyz_PureY", "a.get_euler(EULER_ORDER_XYZ)", pureY.GetEuler(EulerOrder.Xyz), pureY);

        // Euler angles at the two poles of every order (gimbal lock).
        real_t quarter = Mathf.Pi * 0.5f;
        Basis lockXyz = Basis.FromEuler(new Vector3(0.3f, quarter, 0.5f), EulerOrder.Xyz);
        Basis lockXzy = Basis.FromEuler(new Vector3(0.3f, 0.5f, quarter), EulerOrder.Xzy);
        Basis lockYxz = Basis.FromEuler(new Vector3(quarter, 0.3f, 0.5f), EulerOrder.Yxz);
        Basis lockYzx = Basis.FromEuler(new Vector3(0.3f, 0.5f, quarter), EulerOrder.Yzx);
        Basis lockZxy = Basis.FromEuler(new Vector3(quarter, 0.3f, 0.5f), EulerOrder.Zxy);
        Basis lockZyx = Basis.FromEuler(new Vector3(0.3f, quarter, 0.5f), EulerOrder.Zyx);
        T("Basis.GetEuler_Xyz_Lock", "a.get_euler(EULER_ORDER_XYZ)", lockXyz.GetEuler(EulerOrder.Xyz), lockXyz);
        T("Basis.GetEuler_Xzy_Lock", "a.get_euler(EULER_ORDER_XZY)", lockXzy.GetEuler(EulerOrder.Xzy), lockXzy);
        T("Basis.GetEuler_Yxz_Lock", "a.get_euler(EULER_ORDER_YXZ)", lockYxz.GetEuler(EulerOrder.Yxz), lockYxz);
        T("Basis.GetEuler_Yzx_Lock", "a.get_euler(EULER_ORDER_YZX)", lockYzx.GetEuler(EulerOrder.Yzx), lockYzx);
        T("Basis.GetEuler_Zxy_Lock", "a.get_euler(EULER_ORDER_ZXY)", lockZxy.GetEuler(EulerOrder.Zxy), lockZxy);
        T("Basis.GetEuler_Zyx_Lock", "a.get_euler(EULER_ORDER_ZYX)", lockZyx.GetEuler(EulerOrder.Zyx), lockZyx);
        Basis lockXyzNegative = Basis.FromEuler(new Vector3(0.3f, -quarter, 0.5f), EulerOrder.Xyz);
        Basis lockXzyNegative = Basis.FromEuler(new Vector3(0.3f, 0.5f, -quarter), EulerOrder.Xzy);
        Basis lockYxzNegative = Basis.FromEuler(new Vector3(-quarter, 0.3f, 0.5f), EulerOrder.Yxz);
        Basis lockYzxNegative = Basis.FromEuler(new Vector3(0.3f, 0.5f, -quarter), EulerOrder.Yzx);
        Basis lockZxyNegative = Basis.FromEuler(new Vector3(-quarter, 0.3f, 0.5f), EulerOrder.Zxy);
        Basis lockZyxNegative = Basis.FromEuler(new Vector3(0.3f, -quarter, 0.5f), EulerOrder.Zyx);
        T("Basis.GetEuler_Xyz_LockNegative", "a.get_euler(EULER_ORDER_XYZ)", lockXyzNegative.GetEuler(EulerOrder.Xyz), lockXyzNegative);
        T("Basis.GetEuler_Xzy_LockNegative", "a.get_euler(EULER_ORDER_XZY)", lockXzyNegative.GetEuler(EulerOrder.Xzy), lockXzyNegative);
        T("Basis.GetEuler_Yxz_LockNegative", "a.get_euler(EULER_ORDER_YXZ)", lockYxzNegative.GetEuler(EulerOrder.Yxz), lockYxzNegative);
        T("Basis.GetEuler_Yzx_LockNegative", "a.get_euler(EULER_ORDER_YZX)", lockYzxNegative.GetEuler(EulerOrder.Yzx), lockYzxNegative);
        T("Basis.GetEuler_Zxy_LockNegative", "a.get_euler(EULER_ORDER_ZXY)", lockZxyNegative.GetEuler(EulerOrder.Zxy), lockZxyNegative);
        T("Basis.GetEuler_Zyx_LockNegative", "a.get_euler(EULER_ORDER_ZYX)", lockZyxNegative.GetEuler(EulerOrder.Zyx), lockZyxNegative);

        Vector3 euler = new Vector3(0.4f, -1.2f, 2.5f);
        T("Basis.FromEuler", "Basis.from_euler(a)", Basis.FromEuler(euler), euler);
        T("Basis.FromEuler_Xyz", "Basis.from_euler(a, EULER_ORDER_XYZ)", Basis.FromEuler(euler, EulerOrder.Xyz), euler);
        T("Basis.FromEuler_Xzy", "Basis.from_euler(a, EULER_ORDER_XZY)", Basis.FromEuler(euler, EulerOrder.Xzy), euler);
        T("Basis.FromEuler_Yxz", "Basis.from_euler(a, EULER_ORDER_YXZ)", Basis.FromEuler(euler, EulerOrder.Yxz), euler);
        T("Basis.FromEuler_Yzx", "Basis.from_euler(a, EULER_ORDER_YZX)", Basis.FromEuler(euler, EulerOrder.Yzx), euler);
        T("Basis.FromEuler_Zxy", "Basis.from_euler(a, EULER_ORDER_ZXY)", Basis.FromEuler(euler, EulerOrder.Zxy), euler);
        T("Basis.FromEuler_Zyx", "Basis.from_euler(a, EULER_ORDER_ZYX)", Basis.FromEuler(euler, EulerOrder.Zyx), euler);
        T("Basis.FromScale", "Basis.from_scale(a)", Basis.FromScale(new Vector3(1.5f, -0.5f, 2f)), new Vector3(1.5f, -0.5f, 2f));

        T("Basis.GetRotationQuaternion", "a.get_rotation_quaternion()", a.GetRotationQuaternion(), a);
        T("Basis.GetRotationQuaternion_Flipped", "a.get_rotation_quaternion()", b.GetRotationQuaternion(), b);
        Basis nearX = new Basis(new Vector3(1f, 0.1f, -0.15f).Normalized(), 3f).Scaled(new Vector3(2f, 2f, 2f));
        Basis nearY = new Basis(new Vector3(0.12f, 1f, 0.2f).Normalized(), 2.9f).Scaled(new Vector3(0.5f, 3f, 1f));
        Basis nearZ = new Basis(new Vector3(-0.1f, 0.14f, 1f).Normalized(), -3.05f);
        T("Basis.GetRotationQuaternion_LargestX", "a.get_rotation_quaternion()", nearX.GetRotationQuaternion(), nearX);
        T("Basis.GetRotationQuaternion_LargestY", "a.get_rotation_quaternion()", nearY.GetRotationQuaternion(), nearY);
        T("Basis.GetRotationQuaternion_LargestZ", "a.get_rotation_quaternion()", nearZ.GetRotationQuaternion(), nearZ);
        T("Basis.Inverse", "a.inverse()", a.Inverse(), a);
        T("Basis.Inverse_Flipped", "a.inverse()", b.Inverse(), b);
        T("Basis.IsFinite", "a.is_finite()", a.IsFinite(), a);
        T("Basis.Orthonormalized", "a.orthonormalized()", a.Orthonormalized(), a);
        Basis sheared = new Basis(new Vector3(1f, 0.2f, 0.1f), new Vector3(0.5f, 2f, -0.3f), new Vector3(-0.4f, 0.7f, 1.5f));
        T("Basis.Orthonormalized_Sheared", "a.orthonormalized()", sheared.Orthonormalized(), sheared);
        T("Basis.Rotated", "a.rotated(b, c)", a.Rotated(axisB, 1.1f), a, axisB, 1.1f);
        T("Basis.Scaled", "a.scaled(b)", a.Scaled(new Vector3(2f, -3f, 0.5f)), a, new Vector3(2f, -3f, 0.5f));
        // The local scale is the product with the scale matrix from the right.
        T("Basis.ScaledLocal_Equivalent", "a * Basis.from_scale(b)", a.ScaledLocal(new Vector3(2f, -3f, 0.5f)), a, new Vector3(2f, -3f, 0.5f));
        T("Basis.Slerp", "a.slerp(b, c)", rotationA.Slerp(rotationB, 0.3f), rotationA, rotationB, 0.3f);
        T("Basis.Slerp_Other", "a.slerp(b, c)", rotationB.Slerp(rotationA, 0.85f), rotationB, rotationA, 0.85f);
        T("Basis.Tdotx", "a.tdotx(b)", a.Tdotx(v), a, v);
        T("Basis.Tdoty", "a.tdoty(b)", a.Tdoty(v), a, v);
        T("Basis.Tdotz", "a.tdotz(b)", a.Tdotz(v), a, v);
        T("Basis.Transposed", "a.transposed()", a.Transposed(), a);
        T("Basis.IsEqualApprox_True", "a.is_equal_approx(b)", a.IsEqualApprox(a), a, a);
        T("Basis.IsEqualApprox_False", "a.is_equal_approx(b)", a.IsEqualApprox(b), a, b);

        Vector3 target = new Vector3(2f, -1f, 3f);
        Vector3 up = new Vector3(0.2f, 1f, -0.1f);
        T("Basis.LookingAt", "Basis.looking_at(a)", Basis.LookingAt(target), target);
        T("Basis.LookingAt_Up", "Basis.looking_at(a, b)", Basis.LookingAt(target, up), target, up);
        T("Basis.LookingAt_UpNullable", "Basis.looking_at(a, b)", Basis.LookingAt(target, (Vector3?)up), target, up);
        T("Basis.LookingAt_ModelFront", "Basis.looking_at(a, b, true)", Basis.LookingAt(target, up, true), target, up);

        // Operators.
        T("Basis.op_Multiply", "a * b", a * b, a, b);
        T("Basis.op_Multiply_Vector3", "a * b", a * v, a, v);
        T("Basis.op_Multiply_Vector3_Basis", "a * b", v * a, v, a);
        T("Basis.op_Equality_True", "a == b", a == rotationA.Scaled(new Vector3(1.5f, 0.5f, 2f)), a, a);
        T("Basis.op_Equality_False", "a == b", a == b, a, b);
        T("Basis.op_Inequality_True", "a != b", a != b, a, b);
        T("Basis.op_Inequality_False", "a != b", a != rotationA.Scaled(new Vector3(1.5f, 0.5f, 2f)), a, a);
        T("Basis.Equals", "a == b", a.Equals(b), a, b);

        // The numbers are chosen so that both sides print them the same way.
        Basis printed = new Basis(new Vector3(0.5f, -0.25f, 1.5f), new Vector3(2.5f, 0.125f, -3.5f), new Vector3(0.75f, 4.5f, -0.5f));
        T("Basis.ToString", "str(a)", printed.ToString(), printed);

        // Target and up on one line: the engine picks an axis as Basis.LookingAt does, and prints a warning, so it is not asked here.
    }

    private void RunTransform2D()
    {
        Transform2D a = new Transform2D(0.7f, new Vector2(1.5f, 0.5f), 0.3f, new Vector2(3f, -2f));
        Transform2D b = new Transform2D(-1.1f, new Vector2(0.8f, -1.25f), -0.2f, new Vector2(-4f, 5f));
        Transform2D rotation = new Transform2D(2.4f, new Vector2(-1.5f, 0.75f));
        Vector2 v = new Vector2(1.5f, -2.5f);
        Rect2 rect = new Rect2(new Vector2(-1f, 0.5f), new Vector2(3f, 1.5f));

        // Constructors and constants.
        T("Transform2D.ctor_RotationOrigin", "Transform2D(a, b)", new Transform2D(2.4f, new Vector2(-1.5f, 0.75f)), 2.4f, new Vector2(-1.5f, 0.75f));
        T("Transform2D.ctor_RotationScaleSkewOrigin", "Transform2D(a, b, c, d)", new Transform2D(0.7f, new Vector2(1.5f, 0.5f), 0.3f, new Vector2(3f, -2f)), 0.7f, new Vector2(1.5f, 0.5f), 0.3f, new Vector2(3f, -2f));
        T("Transform2D.ctor_Columns", "Transform2D(a, b, c)", new Transform2D(new Vector2(1f, 2f), new Vector2(-3f, 4f), new Vector2(5f, -6.5f)), new Vector2(1f, 2f), new Vector2(-3f, 4f), new Vector2(5f, -6.5f));
        T("Transform2D.ctor_Numbers", "Transform2D(Vector2(1, 2), Vector2(-3, 4), Vector2(5, -6.5))", new Transform2D(1f, 2f, -3f, 4f, 5f, -6.5f));
        T("Transform2D.Identity", "Transform2D(Vector2(1, 0), Vector2(0, 1), Vector2(0, 0))", Transform2D.Identity);
        T("Transform2D.FlipX", "Transform2D(Vector2(-1, 0), Vector2(0, 1), Vector2(0, 0))", Transform2D.FlipX);
        T("Transform2D.FlipY", "Transform2D(Vector2(1, 0), Vector2(0, -1), Vector2(0, 0))", Transform2D.FlipY);

        // Columns and elements.
        T("Transform2D.X", "a.x", a.X, a);
        T("Transform2D.Y", "a.y", a.Y, a);
        T("Transform2D.Origin", "a.origin", a.Origin, a);
        T("Transform2D.indexer_get_Column0", "a[0]", a[0], a);
        T("Transform2D.indexer_get_Column1", "a[1]", a[1], a);
        T("Transform2D.indexer_get_Column2", "a[2]", a[2], a);
        T("Transform2D.indexer_get_Element", "a[1][0]", a[1, 0], a);
        T("Transform2D.indexer_get_Element_Origin", "a[2][1]", a[2, 1], a);
        Transform2D changed = a;
        changed[0] = v;
        T("Transform2D.indexer_set_Column0", "Transform2D(b, a.y, a.origin)", changed, a, v);
        changed = a;
        changed[1] = v;
        changed[2] = -v;
        T("Transform2D.indexer_set_Columns", "Transform2D(a.x, b, -b)", changed, a, v);
        changed = a;
        changed[1, 0] = 7.5f;
        changed[2, 1] = -8.5f;
        T("Transform2D.indexer_set_Element", "Transform2D(a.x, Vector2(b, a.y.y), Vector2(a.origin.x, c))", changed, a, 7.5f, -8.5f);

        // Properties and methods.
        T("Transform2D.Rotation", "a.get_rotation()", a.Rotation, a);
        T("Transform2D.Scale", "a.get_scale()", a.Scale, a);
        T("Transform2D.Scale_Flipped", "a.get_scale()", b.Scale, b);
        T("Transform2D.Skew", "a.get_skew()", a.Skew, a);
        T("Transform2D.Skew_Flipped", "a.get_skew()", b.Skew, b);
        T("Transform2D.Determinant", "a.determinant()", a.Determinant(), a);
        T("Transform2D.Determinant_Flipped", "a.determinant()", b.Determinant(), b);
        T("Transform2D.AffineInverse", "a.affine_inverse()", a.AffineInverse(), a);
        T("Transform2D.AffineInverse_Flipped", "a.affine_inverse()", b.AffineInverse(), b);
        T("Transform2D.Inverse", "a.inverse()", rotation.Inverse(), rotation);
        T("Transform2D.BasisXform", "a.basis_xform(b)", a.BasisXform(v), a, v);
        T("Transform2D.BasisXformInv", "a.basis_xform_inv(b)", rotation.BasisXformInv(v), rotation, v);
        T("Transform2D.BasisXformInv_Scaled", "a.basis_xform_inv(b)", a.BasisXformInv(v), a, v);
        T("Transform2D.InterpolateWith", "a.interpolate_with(b, c)", a.InterpolateWith(rotation, 0.3f), a, rotation, 0.3f);
        T("Transform2D.InterpolateWith_Flipped", "a.interpolate_with(b, c)", a.InterpolateWith(b, 0.6f), a, b, 0.6f);
        T("Transform2D.IsFinite", "a.is_finite()", a.IsFinite(), a);
        T("Transform2D.Orthonormalized", "a.orthonormalized()", a.Orthonormalized(), a);
        T("Transform2D.Orthonormalized_Flipped", "a.orthonormalized()", b.Orthonormalized(), b);
        T("Transform2D.Rotated", "a.rotated(b)", a.Rotated(1.1f), a, 1.1f);
        T("Transform2D.RotatedLocal", "a.rotated_local(b)", a.RotatedLocal(1.1f), a, 1.1f);
        T("Transform2D.Scaled", "a.scaled(b)", a.Scaled(new Vector2(2f, -0.5f)), a, new Vector2(2f, -0.5f));
        T("Transform2D.ScaledLocal", "a.scaled_local(b)", a.ScaledLocal(new Vector2(2f, -0.5f)), a, new Vector2(2f, -0.5f));
        T("Transform2D.Translated", "a.translated(b)", a.Translated(v), a, v);
        T("Transform2D.TranslatedLocal", "a.translated_local(b)", a.TranslatedLocal(v), a, v);
        T("Transform2D.IsEqualApprox_True", "a.is_equal_approx(b)", a.IsEqualApprox(a), a, a);
        T("Transform2D.IsEqualApprox_False", "a.is_equal_approx(b)", a.IsEqualApprox(b), a, b);

        // Operators.
        T("Transform2D.op_Multiply", "a * b", a * b, a, b);
        T("Transform2D.op_Multiply_Other", "a * b", b * rotation, b, rotation);
        T("Transform2D.op_Multiply_Vector2", "a * b", a * v, a, v);
        T("Transform2D.op_Multiply_Vector2_Transform2D", "a * b", v * rotation, v, rotation);
        T("Transform2D.op_Multiply_Vector2_Transform2D_Scaled", "a * b", v * a, v, a);
        T("Transform2D.op_Multiply_Rect2", "a * b", a * rect, a, rect);
        T("Transform2D.op_Multiply_Rect2_Flipped", "a * b", b * rect, b, rect);
        T("Transform2D.op_Multiply_Rect2_Transform2D", "a * b", rect * rotation, rect, rotation);
        T("Transform2D.op_Multiply_Rect2_Transform2D_Scaled", "a * b", rect * a, rect, a);
        Vector2[] points = new Vector2[] { new Vector2(1f, 2f), new Vector2(-3f, 0.5f), new Vector2(4f, -5f) };
        Vector2[] transformed = a * points;
        T("Transform2D.op_Multiply_Array_Length", "3", transformed.Length);
        T("Transform2D.op_Multiply_Array_0", "(a * PackedVector2Array([b, c, d]))[0]", transformed[0], a, points[0], points[1], points[2]);
        T("Transform2D.op_Multiply_Array_1", "(a * PackedVector2Array([b, c, d]))[1]", transformed[1], a, points[0], points[1], points[2]);
        T("Transform2D.op_Multiply_Array_2", "(a * PackedVector2Array([b, c, d]))[2]", transformed[2], a, points[0], points[1], points[2]);
        transformed = points * rotation;
        T("Transform2D.op_Multiply_Array_Transform2D_Length", "3", transformed.Length);
        T("Transform2D.op_Multiply_Array_Transform2D_0", "(PackedVector2Array([b, c, d]) * a)[0]", transformed[0], rotation, points[0], points[1], points[2]);
        T("Transform2D.op_Multiply_Array_Transform2D_1", "(PackedVector2Array([b, c, d]) * a)[1]", transformed[1], rotation, points[0], points[1], points[2]);
        T("Transform2D.op_Multiply_Array_Transform2D_2", "(PackedVector2Array([b, c, d]) * a)[2]", transformed[2], rotation, points[0], points[1], points[2]);
        T("Transform2D.op_Equality_True", "a == b", a == new Transform2D(a.X, a.Y, a.Origin), a, a);
        T("Transform2D.op_Equality_False", "a == b", a == b, a, b);
        T("Transform2D.op_Inequality_True", "a != b", a != b, a, b);
        T("Transform2D.op_Inequality_False", "a != b", a != new Transform2D(a.X, a.Y, a.Origin), a, a);
        T("Transform2D.Equals", "a == b", a.Equals(b), a, b);

        // The numbers are chosen so that both sides print them the same way.
        Transform2D printed = new Transform2D(new Vector2(0.5f, -0.25f), new Vector2(1.5f, 2.5f), new Vector2(-0.125f, 0.75f));
        T("Transform2D.ToString", "str(a)", printed.ToString(), printed);
    }

    private void RunTransform3D()
    {
        Vector3 axisA = new Vector3(0.3f, 1f, -0.2f).Normalized();
        Vector3 axisB = new Vector3(-0.6f, 0.2f, 0.75f).Normalized();
        Transform3D a = new Transform3D(new Basis(axisA, 0.8f).Scaled(new Vector3(1.5f, 0.5f, 2f)), new Vector3(1f, -2f, 3f));
        Transform3D b = new Transform3D(new Basis(axisB, -1.3f).Scaled(new Vector3(0.8f, 1.25f, -1.1f)), new Vector3(-4f, 0.5f, 2f));
        Transform3D rotation = new Transform3D(new Basis(axisB, 2.2f), new Vector3(0.5f, 6f, -1.5f));
        Vector3 v = new Vector3(1.5f, -2.5f, 3.5f);
        Aabb box = new Aabb(new Vector3(-1f, 0.5f, 2f), new Vector3(3f, 1.5f, 0.75f));
        Plane plane = new Plane(new Vector3(0.2f, 0.9f, -0.4f).Normalized(), 1.7f);

        // Constructors and constants.
        T("Transform3D.ctor_BasisOrigin", "Transform3D(a, b)", new Transform3D(a.Basis, v), a.Basis, v);
        T("Transform3D.ctor_Columns", "Transform3D(a, b, c, d)", new Transform3D(new Vector3(1f, 2f, 3f), new Vector3(-4f, 5f, 6f), new Vector3(7f, -8f, 9.5f), new Vector3(10f, 11f, -12f)), new Vector3(1f, 2f, 3f), new Vector3(-4f, 5f, 6f), new Vector3(7f, -8f, 9.5f), new Vector3(10f, 11f, -12f));
        T("Transform3D.ctor_Numbers", "Transform3D(Vector3(1, 4, 7), Vector3(2, 5, 8), Vector3(3, 6, 9.5), Vector3(10, 11, -12))", new Transform3D(1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9.5f, 10f, 11f, -12f));
        Projection projection = new Projection(new Vector4(1f, 2f, 3f, 4f), new Vector4(-5f, 6f, 7f, 8f), new Vector4(9f, -10f, 11f, 12f), new Vector4(13f, 14f, -15f, 16f));
        T("Transform3D.ctor_Projection", "Transform3D(a)", new Transform3D(projection), projection);
        T("Transform3D.Identity", "Transform3D(Vector3(1, 0, 0), Vector3(0, 1, 0), Vector3(0, 0, 1), Vector3(0, 0, 0))", Transform3D.Identity);
        T("Transform3D.FlipX", "Transform3D(Vector3(-1, 0, 0), Vector3(0, 1, 0), Vector3(0, 0, 1), Vector3(0, 0, 0))", Transform3D.FlipX);
        T("Transform3D.FlipY", "Transform3D(Vector3(1, 0, 0), Vector3(0, -1, 0), Vector3(0, 0, 1), Vector3(0, 0, 0))", Transform3D.FlipY);
        T("Transform3D.FlipZ", "Transform3D(Vector3(1, 0, 0), Vector3(0, 1, 0), Vector3(0, 0, -1), Vector3(0, 0, 0))", Transform3D.FlipZ);

        // Fields and elements. A Transform3D has no index operator in GDScript.
        T("Transform3D.Basis", "a.basis", a.Basis, a);
        T("Transform3D.Origin", "a.origin", a.Origin, a);
        T("Transform3D.indexer_get_Column0", "a.basis.x", a[0], a);
        T("Transform3D.indexer_get_Column1", "a.basis.y", a[1], a);
        T("Transform3D.indexer_get_Column2", "a.basis.z", a[2], a);
        T("Transform3D.indexer_get_Column3", "a.origin", a[3], a);
        T("Transform3D.indexer_get_Element", "a.basis.y.z", a[1, 2], a);
        T("Transform3D.indexer_get_Element_Origin", "a.origin.y", a[3, 1], a);
        Transform3D changed = a;
        changed[0] = v;
        changed[3] = -v;
        T("Transform3D.indexer_set_Columns", "Transform3D(b, a.basis.y, a.basis.z, -b)", changed, a, v);
        changed = a;
        changed[1] = v;
        changed[2] = -v;
        T("Transform3D.indexer_set_Columns_Other", "Transform3D(a.basis.x, b, -b, a.origin)", changed, a, v);
        changed = a;
        changed[2, 0] = 7.5f;
        changed[3, 2] = -8.5f;
        T("Transform3D.indexer_set_Element", "Transform3D(a.basis.x, a.basis.y, Vector3(b, a.basis.z.y, a.basis.z.z), Vector3(a.origin.x, a.origin.y, c))", changed, a, 7.5f, -8.5f);

        // Methods.
        T("Transform3D.AffineInverse", "a.affine_inverse()", a.AffineInverse(), a);
        T("Transform3D.AffineInverse_Flipped", "a.affine_inverse()", b.AffineInverse(), b);
        T("Transform3D.Inverse", "a.inverse()", rotation.Inverse(), rotation);
        T("Transform3D.InterpolateWith", "a.interpolate_with(b, c)", a.InterpolateWith(rotation, 0.3f), a, rotation, 0.3f);
        T("Transform3D.InterpolateWith_Flipped", "a.interpolate_with(b, c)", a.InterpolateWith(b, 0.6f), a, b, 0.6f);
        T("Transform3D.IsFinite", "a.is_finite()", a.IsFinite(), a);
        Vector3 target = new Vector3(4f, 1f, -2f);
        Vector3 up = new Vector3(0.2f, 1f, -0.1f);
        T("Transform3D.LookingAt", "a.looking_at(b)", a.LookingAt(target), a, target);
        T("Transform3D.LookingAt_Up", "a.looking_at(b, c)", a.LookingAt(target, up), a, target, up);
        T("Transform3D.LookingAt_UpNullable", "a.looking_at(b, c)", a.LookingAt(target, (Vector3?)up), a, target, up);
        T("Transform3D.LookingAt_ModelFront", "a.looking_at(b, c, true)", a.LookingAt(target, up, true), a, target, up);
        T("Transform3D.Orthonormalized", "a.orthonormalized()", a.Orthonormalized(), a);
        T("Transform3D.Rotated", "a.rotated(b, c)", a.Rotated(axisB, 1.1f), a, axisB, 1.1f);
        T("Transform3D.RotatedLocal", "a.rotated_local(b, c)", a.RotatedLocal(axisB, 1.1f), a, axisB, 1.1f);
        T("Transform3D.Scaled", "a.scaled(b)", a.Scaled(new Vector3(2f, -3f, 0.5f)), a, new Vector3(2f, -3f, 0.5f));
        T("Transform3D.ScaledLocal", "a.scaled_local(b)", a.ScaledLocal(new Vector3(2f, -3f, 0.5f)), a, new Vector3(2f, -3f, 0.5f));
        T("Transform3D.Translated", "a.translated(b)", a.Translated(v), a, v);
        T("Transform3D.TranslatedLocal", "a.translated_local(b)", a.TranslatedLocal(v), a, v);
        T("Transform3D.IsEqualApprox_True", "a.is_equal_approx(b)", a.IsEqualApprox(a), a, a);
        T("Transform3D.IsEqualApprox_False", "a.is_equal_approx(b)", a.IsEqualApprox(b), a, b);

        // Operators.
        T("Transform3D.op_Multiply", "a * b", a * b, a, b);
        T("Transform3D.op_Multiply_Other", "a * b", b * rotation, b, rotation);
        T("Transform3D.op_Multiply_Vector3", "a * b", a * v, a, v);
        T("Transform3D.op_Multiply_Vector3_Transform3D", "a * b", v * rotation, v, rotation);
        T("Transform3D.op_Multiply_Vector3_Transform3D_Scaled", "a * b", v * a, v, a);
        T("Transform3D.op_Multiply_Aabb", "a * b", a * box, a, box);
        T("Transform3D.op_Multiply_Aabb_Flipped", "a * b", b * box, b, box);
        T("Transform3D.op_Multiply_Aabb_Transform3D", "a * b", box * rotation, box, rotation);
        T("Transform3D.op_Multiply_Aabb_Transform3D_Scaled", "a * b", box * a, box, a);
        T("Transform3D.op_Multiply_Plane", "a * b", a * plane, a, plane);
        T("Transform3D.op_Multiply_Plane_Flipped", "a * b", b * plane, b, plane);
        T("Transform3D.op_Multiply_Plane_Transform3D", "a * b", plane * a, plane, a);
        T("Transform3D.op_Multiply_Plane_Transform3D_Rotation", "a * b", plane * rotation, plane, rotation);
        Vector3[] points = new Vector3[] { new Vector3(1f, 2f, 3f), new Vector3(-3f, 0.5f, 1f), new Vector3(4f, -5f, 0.25f) };
        Vector3[] transformed = a * points;
        T("Transform3D.op_Multiply_Array_Length", "3", transformed.Length);
        T("Transform3D.op_Multiply_Array_0", "(a * PackedVector3Array([b, c, d]))[0]", transformed[0], a, points[0], points[1], points[2]);
        T("Transform3D.op_Multiply_Array_1", "(a * PackedVector3Array([b, c, d]))[1]", transformed[1], a, points[0], points[1], points[2]);
        T("Transform3D.op_Multiply_Array_2", "(a * PackedVector3Array([b, c, d]))[2]", transformed[2], a, points[0], points[1], points[2]);
        transformed = points * rotation;
        T("Transform3D.op_Multiply_Array_Transform3D_Length", "3", transformed.Length);
        T("Transform3D.op_Multiply_Array_Transform3D_0", "(PackedVector3Array([b, c, d]) * a)[0]", transformed[0], rotation, points[0], points[1], points[2]);
        T("Transform3D.op_Multiply_Array_Transform3D_1", "(PackedVector3Array([b, c, d]) * a)[1]", transformed[1], rotation, points[0], points[1], points[2]);
        T("Transform3D.op_Multiply_Array_Transform3D_2", "(PackedVector3Array([b, c, d]) * a)[2]", transformed[2], rotation, points[0], points[1], points[2]);
        T("Transform3D.op_Equality_True", "a == b", a == new Transform3D(a.Basis, a.Origin), a, a);
        T("Transform3D.op_Equality_False", "a == b", a == b, a, b);
        T("Transform3D.op_Inequality_True", "a != b", a != b, a, b);
        T("Transform3D.op_Inequality_False", "a != b", a != new Transform3D(a.Basis, a.Origin), a, a);
        T("Transform3D.Equals", "a == b", a.Equals(b), a, b);

        // The numbers are chosen so that both sides print them the same way.
        Transform3D printed = new Transform3D(new Vector3(0.5f, -0.25f, 1.5f), new Vector3(2.5f, 0.125f, -3.5f), new Vector3(0.75f, 4.5f, -0.5f), new Vector3(-1.5f, 6.25f, 8.5f));
        T("Transform3D.ToString", "str(a)", printed.ToString(), printed);
    }

    private void RunProjection()
    {
        Projection perspective = Projection.CreatePerspective(60f, 1.5f, 0.5f, 50f, false);
        Projection orthogonal = Projection.CreateOrthogonal(-2f, 3.3f, -1f, 4f, 0.5f, 50f);
        Projection frustum = Projection.CreateFrustum(-0.2f, 0.3f, -0.1f, 0.25f, 0.5f, 80f);
        Transform3D transform = new Transform3D(new Basis(new Vector3(0.3f, 1f, -0.2f).Normalized(), 0.8f).Scaled(new Vector3(1.5f, 0.5f, 2f)), new Vector3(1f, -2f, 3f));
        Projection general = new Projection(new Vector4(1f, 2f, 3f, 4f), new Vector4(-5f, 6f, 7f, 8f), new Vector4(9f, -10f, 11f, 12f), new Vector4(13f, 14f, -15f, 16.5f));
        Vector4 v4 = new Vector4(1.5f, -2.5f, 3.5f, 0.75f);
        Vector3 v3 = new Vector3(0.4f, -0.3f, -5f);

        // Constructors and constants.
        T("Projection.ctor_Columns", "Projection(a, b, c, d)", new Projection(new Vector4(1f, 2f, 3f, 4f), new Vector4(-5f, 6f, 7f, 8f), new Vector4(9f, -10f, 11f, 12f), new Vector4(13f, 14f, -15f, 16.5f)), new Vector4(1f, 2f, 3f, 4f), new Vector4(-5f, 6f, 7f, 8f), new Vector4(9f, -10f, 11f, 12f), new Vector4(13f, 14f, -15f, 16.5f));
        T("Projection.ctor_Numbers", "Projection(Vector4(1, 2, 3, 4), Vector4(-5, 6, 7, 8), Vector4(9, -10, 11, 12), Vector4(13, 14, -15, 16.5))", new Projection(1f, 2f, 3f, 4f, -5f, 6f, 7f, 8f, 9f, -10f, 11f, 12f, 13f, 14f, -15f, 16.5f));
        T("Projection.ctor_Transform3D", "Projection(a)", new Projection(transform), transform);
        T("Projection.Zero", "Projection(Vector4(0, 0, 0, 0), Vector4(0, 0, 0, 0), Vector4(0, 0, 0, 0), Vector4(0, 0, 0, 0))", Projection.Zero);
        T("Projection.Identity", "Projection(Vector4(1, 0, 0, 0), Vector4(0, 1, 0, 0), Vector4(0, 0, 1, 0), Vector4(0, 0, 0, 1))", Projection.Identity);
        T("Projection.op_Explicit_Transform3D", "Transform3D(a)", (Transform3D)general, general);

        // Columns and elements.
        T("Projection.X", "a.x", general.X, general);
        T("Projection.Y", "a.y", general.Y, general);
        T("Projection.Z", "a.z", general.Z, general);
        T("Projection.W", "a.w", general.W, general);
        T("Projection.indexer_get_Column0", "a[0]", general[0], general);
        T("Projection.indexer_get_Column1", "a[1]", general[1], general);
        T("Projection.indexer_get_Column2", "a[2]", general[2], general);
        T("Projection.indexer_get_Column3", "a[3]", general[3], general);
        T("Projection.indexer_get_Element", "a[1][2]", general[1, 2], general);
        T("Projection.indexer_get_Element_Other", "a[3][0]", general[3, 0], general);
        T("Projection.indexer_get_Element_First", "a[0][3]", general[0, 3], general);
        T("Projection.indexer_get_Element_Third", "a[2][1]", general[2, 1], general);
        Projection changed = general;
        changed[0] = v4;
        changed[3] = -v4;
        T("Projection.indexer_set_Columns", "Projection(b, a.y, a.z, -b)", changed, general, v4);
        changed = general;
        changed[1] = v4;
        changed[2] = -v4;
        T("Projection.indexer_set_Columns_Other", "Projection(a.x, b, -b, a.w)", changed, general, v4);
        changed = general;
        changed[0, 1] = 20.5f;
        changed[1, 3] = 21.5f;
        changed[2, 0] = 22.5f;
        changed[3, 2] = 23.5f;
        T("Projection.indexer_set_Element", "Projection(Vector4(a.x.x, 20.5, a.x.z, a.x.w), Vector4(a.y.x, a.y.y, a.y.z, 21.5), Vector4(22.5, a.z.y, a.z.z, a.z.w), Vector4(a.w.x, a.w.y, 23.5, a.w.w))", changed, general);

        // Creation.
        T("Projection.CreateDepthCorrection_True", "Projection.create_depth_correction(a)", Projection.CreateDepthCorrection(true), true);
        T("Projection.CreateDepthCorrection_False", "Projection.create_depth_correction(a)", Projection.CreateDepthCorrection(false), false);
        Aabb box = new Aabb(new Vector3(-1f, 0.5f, 2f), new Vector3(3f, 1.5f, 0.75f));
        T("Projection.CreateFitAabb", "Projection.create_fit_aabb(a)", Projection.CreateFitAabb(box), box);
        T("Projection.CreateForHmd_Left", "Projection.create_for_hmd(1, 1.2, 6.5, 14.5, 4.0, 1.5, 0.1, 60.0)", Projection.CreateForHmd(1, 1.2f, 6.5f, 14.5f, 4.0f, 1.5f, 0.1f, 60.0f));
        T("Projection.CreateForHmd_Right", "Projection.create_for_hmd(2, 1.2, 6.5, 14.5, 4.0, 1.5, 0.1, 60.0)", Projection.CreateForHmd(2, 1.2f, 6.5f, 14.5f, 4.0f, 1.5f, 0.1f, 60.0f));
        T("Projection.CreateForHmd_Mono", "Projection.create_for_hmd(0, 1.2, 6.5, 14.5, 4.0, 1.5, 0.1, 60.0)", Projection.CreateForHmd(0, 1.2f, 6.5f, 14.5f, 4.0f, 1.5f, 0.1f, 60.0f));
        T("Projection.CreateFrustum", "Projection.create_frustum(-0.2, 0.3, -0.1, 0.25, 0.5, 80.0)", Projection.CreateFrustum(-0.2f, 0.3f, -0.1f, 0.25f, 0.5f, 80f));
        T("Projection.CreateFrustumAspect", "Projection.create_frustum_aspect(0.6, 1.5, a, 0.5, 80.0, false)", Projection.CreateFrustumAspect(0.6f, 1.5f, new Vector2(0.05f, -0.02f), 0.5f, 80f, false), new Vector2(0.05f, -0.02f));
        T("Projection.CreateFrustumAspect_FlipFov", "Projection.create_frustum_aspect(0.6, 1.5, a, 0.5, 80.0, true)", Projection.CreateFrustumAspect(0.6f, 1.5f, new Vector2(0.05f, -0.02f), 0.5f, 80f, true), new Vector2(0.05f, -0.02f));
        Rect2 rect = new Rect2(new Vector2(0.25f, 0.5f), new Vector2(0.125f, 0.375f));
        T("Projection.CreateLightAtlasRect", "Projection.create_light_atlas_rect(a)", Projection.CreateLightAtlasRect(rect), rect);
        T("Projection.CreateOrthogonal", "Projection.create_orthogonal(-2.0, 3.3, -1.0, 4.0, 0.5, 50.0)", Projection.CreateOrthogonal(-2f, 3.3f, -1f, 4f, 0.5f, 50f));
        T("Projection.CreateOrthogonalAspect", "Projection.create_orthogonal_aspect(6.0, 1.5, 0.5, 50.0, false)", Projection.CreateOrthogonalAspect(6f, 1.5f, 0.5f, 50f, false));
        T("Projection.CreateOrthogonalAspect_FlipFov", "Projection.create_orthogonal_aspect(6.0, 1.5, 0.5, 50.0, true)", Projection.CreateOrthogonalAspect(6f, 1.5f, 0.5f, 50f, true));
        T("Projection.CreatePerspective", "Projection.create_perspective(60.0, 1.5, 0.5, 50.0, false)", Projection.CreatePerspective(60f, 1.5f, 0.5f, 50f, false));
        T("Projection.CreatePerspective_FlipFov", "Projection.create_perspective(60.0, 1.5, 0.5, 50.0, true)", Projection.CreatePerspective(60f, 1.5f, 0.5f, 50f, true));
        T("Projection.CreatePerspectiveHmd_Left", "Projection.create_perspective_hmd(60.0, 1.5, 0.5, 50.0, false, 1, 0.065, 2.5)", Projection.CreatePerspectiveHmd(60f, 1.5f, 0.5f, 50f, false, 1, 0.065f, 2.5f));
        T("Projection.CreatePerspectiveHmd_Right", "Projection.create_perspective_hmd(60.0, 1.5, 0.5, 50.0, true, 2, 0.065, 2.5)", Projection.CreatePerspectiveHmd(60f, 1.5f, 0.5f, 50f, true, 2, 0.065f, 2.5f));
        T("Projection.CreatePerspectiveHmd_Mono", "Projection.create_perspective_hmd(60.0, 1.5, 0.5, 50.0, false, 0, 0.065, 2.5)", Projection.CreatePerspectiveHmd(60f, 1.5f, 0.5f, 50f, false, 0, 0.065f, 2.5f));

        // Methods.
        T("Projection.Determinant", "a.determinant()", general.Determinant(), general);
        T("Projection.Determinant_Perspective", "a.determinant()", perspective.Determinant(), perspective);
        T("Projection.Determinant_Orthogonal", "a.determinant()", orthogonal.Determinant(), orthogonal);
        T("Projection.GetAspect", "a.get_aspect()", perspective.GetAspect(), perspective);
        T("Projection.GetAspect_Orthogonal", "a.get_aspect()", orthogonal.GetAspect(), orthogonal);
        T("Projection.GetFov", "a.get_fov()", perspective.GetFov(), perspective);
        T("Projection.GetFov_Asymmetrical", "a.get_fov()", frustum.GetFov(), frustum);
        T("Projection.GetFovy", "Projection.get_fovy(a, b)", Projection.GetFovy(75f, 0.625f), 75f, 0.625f);
        T("Projection.GetLodMultiplier", "a.get_lod_multiplier()", perspective.GetLodMultiplier(), perspective);
        T("Projection.GetLodMultiplier_Orthogonal", "a.get_lod_multiplier()", orthogonal.GetLodMultiplier(), orthogonal);
        T("Projection.GetPixelsPerMeter", "a.get_pixels_per_meter(b)", perspective.GetPixelsPerMeter(1900), perspective, 1900);
        T("Projection.GetPixelsPerMeter_Orthogonal", "a.get_pixels_per_meter(b)", orthogonal.GetPixelsPerMeter(1000), orthogonal, 1000);
        // The plane is given as a number (PLANE_NEAR = 0 ... PLANE_BOTTOM = 5).
        T("Projection.Planes_Values", "[Projection.PLANE_NEAR, Projection.PLANE_FAR, Projection.PLANE_LEFT, Projection.PLANE_TOP, Projection.PLANE_RIGHT, Projection.PLANE_BOTTOM] == [a, b, c, d, 4, 5]", (long)Projection.Planes.Right == 4 && (long)Projection.Planes.Bottom == 5, (long)Projection.Planes.Near, (long)Projection.Planes.Far, (long)Projection.Planes.Left, (long)Projection.Planes.Top);
        T("Projection.GetProjectionPlane_Near", "a.get_projection_plane(b)", perspective.GetProjectionPlane(Projection.Planes.Near), perspective, (long)Projection.Planes.Near);
        T("Projection.GetProjectionPlane_Far", "a.get_projection_plane(b)", perspective.GetProjectionPlane(Projection.Planes.Far), perspective, (long)Projection.Planes.Far);
        T("Projection.GetProjectionPlane_Left", "a.get_projection_plane(b)", perspective.GetProjectionPlane(Projection.Planes.Left), perspective, (long)Projection.Planes.Left);
        T("Projection.GetProjectionPlane_Top", "a.get_projection_plane(b)", perspective.GetProjectionPlane(Projection.Planes.Top), perspective, (long)Projection.Planes.Top);
        T("Projection.GetProjectionPlane_Right", "a.get_projection_plane(b)", perspective.GetProjectionPlane(Projection.Planes.Right), perspective, (long)Projection.Planes.Right);
        T("Projection.GetProjectionPlane_Bottom", "a.get_projection_plane(b)", perspective.GetProjectionPlane(Projection.Planes.Bottom), perspective, (long)Projection.Planes.Bottom);
        T("Projection.GetProjectionPlane_Frustum_Left", "a.get_projection_plane(b)", frustum.GetProjectionPlane(Projection.Planes.Left), frustum, (long)Projection.Planes.Left);
        T("Projection.GetProjectionPlane_Orthogonal_Top", "a.get_projection_plane(b)", orthogonal.GetProjectionPlane(Projection.Planes.Top), orthogonal, (long)Projection.Planes.Top);
        T("Projection.GetFarPlaneHalfExtents", "a.get_far_plane_half_extents()", perspective.GetFarPlaneHalfExtents(), perspective);
        T("Projection.GetFarPlaneHalfExtents_Orthogonal", "a.get_far_plane_half_extents()", orthogonal.GetFarPlaneHalfExtents(), orthogonal);
        T("Projection.GetViewportHalfExtents", "a.get_viewport_half_extents()", perspective.GetViewportHalfExtents(), perspective);
        T("Projection.GetViewportHalfExtents_Orthogonal", "a.get_viewport_half_extents()", orthogonal.GetViewportHalfExtents(), orthogonal);
        T("Projection.GetZFar", "a.get_z_far()", perspective.GetZFar(), perspective);
        T("Projection.GetZFar_Orthogonal", "a.get_z_far()", orthogonal.GetZFar(), orthogonal);
        T("Projection.GetZNear", "a.get_z_near()", perspective.GetZNear(), perspective);
        T("Projection.GetZNear_Orthogonal", "a.get_z_near()", orthogonal.GetZNear(), orthogonal);
        T("Projection.FlippedY", "a.flipped_y()", general.FlippedY(), general);
        T("Projection.PerspectiveZNearAdjusted", "a.perspective_znear_adjusted(b)", perspective.PerspectiveZNearAdjusted(2.5f), perspective, 2.5f);
        T("Projection.JitterOffseted", "a.jitter_offseted(b)", perspective.JitterOffseted(new Vector2(0.01f, -0.02f)), perspective, new Vector2(0.01f, -0.02f));
        T("Projection.Inverse", "a.inverse()", perspective.Inverse(), perspective);
        T("Projection.Inverse_Orthogonal", "a.inverse()", orthogonal.Inverse(), orthogonal);
        T("Projection.Inverse_Frustum", "a.inverse()", frustum.Inverse(), frustum);
        T("Projection.Inverse_General", "a.inverse()", general.Inverse(), general);
        Projection ofTransform = new Projection(transform);
        T("Projection.Inverse_Transform", "a.inverse()", ofTransform.Inverse(), ofTransform);
        T("Projection.IsOrthogonal_False", "a.is_orthogonal()", perspective.IsOrthogonal(), perspective);
        T("Projection.IsOrthogonal_True", "a.is_orthogonal()", orthogonal.IsOrthogonal(), orthogonal);

        // Operators.
        T("Projection.op_Multiply", "a * b", perspective * ofTransform, perspective, ofTransform);
        T("Projection.op_Multiply_General", "a * b", general * frustum, general, frustum);
        T("Projection.op_Multiply_Vector4", "a * b", general * v4, general, v4);
        T("Projection.op_Multiply_Vector4_Perspective", "a * b", perspective * v4, perspective, v4);
        T("Projection.op_Multiply_Vector4_Projection", "a * b", v4 * general, v4, general);
        // A Projection cannot be multiplied with a Vector3 in GDScript: the same with a Vector4 and the division by w.
        T("Projection.op_Multiply_Vector3_Equivalent", "Vector3((a * Vector4(b.x, b.y, b.z, 1.0)).x, (a * Vector4(b.x, b.y, b.z, 1.0)).y, (a * Vector4(b.x, b.y, b.z, 1.0)).z) / (a * Vector4(b.x, b.y, b.z, 1.0)).w", perspective * v3, perspective, v3);
        T("Projection.op_Multiply_Vector3_Equivalent_General", "Vector3((a * Vector4(b.x, b.y, b.z, 1.0)).x, (a * Vector4(b.x, b.y, b.z, 1.0)).y, (a * Vector4(b.x, b.y, b.z, 1.0)).z) / (a * Vector4(b.x, b.y, b.z, 1.0)).w", general * v3, general, v3);
        T("Projection.op_Equality_True", "a == b", general == new Projection(general.X, general.Y, general.Z, general.W), general, general);
        T("Projection.op_Equality_False", "a == b", general == perspective, general, perspective);
        T("Projection.op_Inequality_True", "a != b", general != perspective, general, perspective);
        T("Projection.op_Inequality_False", "a != b", general != new Projection(general.X, general.Y, general.Z, general.W), general, general);
        T("Projection.Equals", "a == b", general.Equals(perspective), general, perspective);
    }
}
