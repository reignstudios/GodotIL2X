using Godot;

/// <summary>
/// A box car to drive around: W/S or the up and down arrows drive, A/D or left and
/// right steer, Space brakes. Simple and fun rather than realistic: the car has
/// one speed along its nose, turns faster the faster it goes, and slides along
/// whatever it hits.
/// </summary>
public partial class Car : CharacterBody3D
{
    public const string Forward = "drive_forward";
    public const string Back = "drive_back";
    public const string Left = "steer_left";
    public const string Right = "steer_right";
    public const string Brake = "drive_brake";

    [Export]
    public float MaxSpeed { get; set; } = 22f;

    [Export]
    public float MaxReverseSpeed { get; set; } = 8f;

    [Export]
    public float Acceleration { get; set; } = 14f;

    [Export]
    public float BrakePower { get; set; } = 30f;

    /// <summary>How fast the car slows down when nothing is pressed.</summary>
    [Export]
    public float Drag { get; set; } = 6f;

    /// <summary>Radians per second at full lock and speed.</summary>
    [Export]
    public float TurnRate { get; set; } = 2.2f;

    [Export]
    public float FallAcceleration { get; set; } = 25f;

    private float _speed;
    private float _steer;
    private float _fall;
    private Node3D? _frontLeft;
    private Node3D? _frontRight;
    private Node3D? _body;

    /// <summary>The speed along the nose, in meters per second. Negative in reverse.</summary>
    public float Speed => _speed;

    public override void _Ready()
    {
        AddKeys(Forward, Key.W, Key.Up);
        AddKeys(Back, Key.S, Key.Down);
        AddKeys(Left, Key.A, Key.Left);
        AddKeys(Right, Key.D, Key.Right);
        AddKeys(Brake, Key.Space, Key.None);
        _frontLeft = GetNodeOrNull<Node3D>("WheelFrontLeft");
        _frontRight = GetNodeOrNull<Node3D>("WheelFrontRight");
        _body = GetNodeOrNull<Node3D>("Body");
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        float throttle = Input.GetAxis(Back, Forward);
        float steer = Input.GetAxis(Right, Left);

        if (Input.IsActionPressed(Brake))
        {
            _speed = Mathf.MoveToward(_speed, 0f, BrakePower * dt);
        }
        else if (throttle != 0f)
        {
            // Against the direction of travel the pedal is the brake.
            bool braking = throttle * _speed < 0f;
            _speed += throttle * (braking ? BrakePower : Acceleration) * dt;
        }
        else
        {
            _speed = Mathf.MoveToward(_speed, 0f, Drag * dt);
        }
        _speed = Mathf.Clamp(_speed, -MaxReverseSpeed, MaxSpeed);

        // The wheels turn a little slower than the keys, and a standing car does not turn.
        _steer = Mathf.MoveToward(_steer, steer, 4f * dt);
        float grip = Mathf.Clamp(_speed / 6f, -1f, 1f);
        RotateY(_steer * TurnRate * grip * dt);

        Vector3 nose = -GlobalTransform.Basis.Z;
        _fall = IsOnFloor() ? 0f : _fall - FallAcceleration * dt;
        Velocity = new Vector3(nose.X * _speed, _fall, nose.Z * _speed);
        MoveAndSlide();

        // What is left of the speed after sliding along a wall.
        Vector3 moved = Velocity;
        float along = moved.X * nose.X + moved.Z * nose.Z;
        if (Mathf.Abs(along) < Mathf.Abs(_speed))
        {
            _speed = along;
        }

        // For the eye only: the front wheels steer and the body leans into the curve.
        if (_frontLeft != null && _frontRight != null)
        {
            Vector3 wheel = new Vector3(0f, _steer * 0.5f, 0f);
            _frontLeft.Rotation = wheel;
            _frontRight.Rotation = wheel;
        }
        if (_body != null)
        {
            _body.Rotation = new Vector3(0f, 0f, -_steer * grip * 0.06f);
        }
    }

    /// <summary>Makes the action when the project has none of that name, with up to two keys.</summary>
    private static void AddKeys(string action, Key first, Key second)
    {
        StringName name = action;
        if (InputMap.HasAction(name))
        {
            return;
        }
        InputMap.AddAction(name);
        AddKey(name, first);
        AddKey(name, second);
    }

    private static void AddKey(StringName action, Key key)
    {
        if (key == Key.None)
        {
            return;
        }
        var pressed = new InputEventKey();
        // The place of the key on the keyboard, so W/A/S/D is the same block on every layout.
        pressed.PhysicalKeycode = key;
        InputMap.ActionAddEvent(action, pressed);
    }
}
