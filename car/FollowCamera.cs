using Godot;

/// <summary>A camera that stays behind and above a node and looks at it.</summary>
public partial class FollowCamera : Camera3D
{
    /// <summary>The node to follow.</summary>
    [Export]
    public NodePath Target { get; set; } = new NodePath();

    [Export]
    public float Distance { get; set; } = 9f;

    [Export]
    public float Height { get; set; } = 4.5f;

    /// <summary>How quickly the camera catches up. Higher is stiffer.</summary>
    [Export]
    public float Stiffness { get; set; } = 4f;

    private Node3D? _target;

    public override void _Ready()
    {
        _target = GetNodeOrNull<Node3D>(Target);
        if (_target != null)
        {
            GlobalPosition = Wanted(_target);
            LookAt(_target.GlobalPosition + new Vector3(0f, 1f, 0f));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_target == null || !IsInstanceValid(_target))
        {
            return;
        }
        float weight = Mathf.Clamp(Stiffness * (float)delta, 0f, 1f);
        GlobalPosition = GlobalPosition.Lerp(Wanted(_target), weight);
        LookAt(_target.GlobalPosition + new Vector3(0f, 1f, 0f));
    }

    private Vector3 Wanted(Node3D target)
    {
        Transform3D transform = target.GlobalTransform;
        // Behind the target: its nose points along -Z.
        return transform.Origin + transform.Basis.Z * Distance + new Vector3(0f, Height, 0f);
    }
}
