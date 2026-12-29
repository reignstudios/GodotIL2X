// The test files MathTests.A.cs and MathTests.B.cs name the number type of the
// vectors as the bindings do. This Godot has single precision.
global using real_t = System.Single;

namespace Godot;

/// <summary>
/// The value types (Vector3, Basis, Color, ...) and Mathf compute in C#. Each check
/// here computes a value in C# and has GDScript compute the same from the same
/// inputs: see tests/math/math_helper.gd for how they are compared.
/// </summary>
public partial class MathTests : TestCase
{
    private Node _helper = null!;

    protected override string Area => "math";

    protected override void Run()
    {
        _helper = GetNode("Helper");
        Guard(RunMathf);
        Guard(RunVector2);
        Guard(RunVector2I);
        Guard(RunVector3);
        Guard(RunVector3I);
        Guard(RunVector4);
        Guard(RunVector4I);
        Guard(RunRect2);
        Guard(RunRect2I);
        Guard(RunAabb);
        Guard(RunPlane);
        Guard(RunColor);
        Guard(RunQuaternion);
        Guard(RunBasis);
        Guard(RunTransform2D);
        Guard(RunTransform3D);
        Guard(RunProjection);
    }

    /// <summary>
    /// One check: <paramref name="actual"/> was computed in C#, and
    /// <paramref name="godotExpression"/> is GDScript that computes the same from
    /// the inputs a, b, c and d.
    /// </summary>
    private void T(string name, string godotExpression, Variant actual, Variant a = default, Variant b = default, Variant c = default, Variant d = default)
    {
        string difference = _helper.Call("check", godotExpression, actual, a, b, c, d).AsString();
        Check(name, difference.Length == 0, difference);
    }
}
