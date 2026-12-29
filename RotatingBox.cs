using Godot;

public partial class RotatingBox : MeshInstance3D
{
    /// <summary>Rotation speed in radians per second.</summary>
    [Export]
    public float Speed { get; set; } = 1.0f;

    public override void _Process(double delta) => RotateY(Speed * (float)delta);
}
