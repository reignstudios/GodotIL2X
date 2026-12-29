using Godot;

/// <summary>
/// A box car to drive around: W/S or the up and down arrows drive, A/D or left and
/// right steer, Space brakes. Simple and fun rather than realistic: the car has
/// one speed along its nose, turns faster the faster it goes, and slides along
/// whatever it hits.
///
/// Its settings are exported: select the car in the editor (car/car.tscn, or the node
/// "Car" of main.tscn) and change them in the inspector. They are in groups, the numbers
/// have a range with a slider, the handling is a list to pick from, the paint a color,
/// and the tuning kit a resource written in C# (CarTuning).
/// </summary>
public partial class Car : CharacterBody3D
{
    public const string Forward = "drive_forward";
    public const string Back = "drive_back";
    public const string Left = "steer_left";
    public const string Right = "steer_right";
    public const string Brake = "drive_brake";

    /// <summary>How the car reacts. To GDScript the values are Car.HandlingMode.NORMAL and so on.</summary>
    [Export]
    public enum HandlingMode
    {
        /// <summary>The wheels follow the keys at an easy pace.</summary>
        Normal,
        /// <summary>The wheels follow the keys twice as fast.</summary>
        Sporty,
        /// <summary>Little grip: the car brakes and slows down badly and turns late.</summary>
        Ice,
    }

    /// <summary>A tuning kit, or nothing: its factors multiply the settings below.</summary>
    [Export]
    public CarTuning? Tuning { get; set; }

    [ExportGroup("Engine")]
    [Export(PropertyHint.Range, "5,60,0.5,suffix:m/s")]
    public float MaxSpeed { get; set; } = 22f;

    [Export(PropertyHint.Range, "1,30,0.5,suffix:m/s")]
    public float MaxReverseSpeed { get; set; } = 8f;

    [Export(PropertyHint.Range, "1,60,0.5,suffix:m/s\u00b2")]
    public float Acceleration { get; set; } = 14f;

    [ExportGroup("Brakes")]
    [Export(PropertyHint.Range, "5,100,1,suffix:m/s\u00b2")]
    public float BrakePower { get; set; } = 30f;

    /// <summary>How fast the car slows down when nothing is pressed.</summary>
    [Export(PropertyHint.Range, "0,30,0.5,suffix:m/s\u00b2")]
    public float Drag { get; set; } = 6f;

    /// <summary>Radians per second at full lock and speed.</summary>
    [ExportGroup("Steering")]
    [Export(PropertyHint.Range, "0.5,6,0.1,suffix:rad/s")]
    public float TurnRate { get; set; } = 2.2f;

    [Export]
    public HandlingMode Handling { get; set; } = HandlingMode.Normal;

    [ExportGroup("Body")]
    [Export]
    public Color Paint { get; set; } = new Color(0.85f, 0.12f, 0.1f);

    [Export(PropertyHint.Range, "5,60,0.5,suffix:m/s\u00b2")]
    public float FallAcceleration { get; set; } = 25f;

    private float _speed;
    private float _steer;
    private float _fall;
    private Node3D? _frontLeft;
    private Node3D? _frontRight;
    private Node3D? _body;

    /// <summary>The speed along the nose, in meters per second. Negative in reverse.</summary>
    public float Speed => _speed;

    /// <summary>The top speed with the tuning kit, in meters per second.</summary>
    public float TopSpeed => MaxSpeed * (Tuning != null ? Tuning.SpeedFactor : 1f);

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
        ApplyPaint();
    }

    /// <summary>
    /// Gives the hull the color of the setting. The material of the scene is shared by
    /// every car made from it, so this car gets a copy of its own.
    /// </summary>
    private void ApplyPaint()
    {
        var hull = GetNodeOrNull<MeshInstance3D>("Body/Hull");
        if (hull == null || hull.Mesh == null || hull.Mesh.GetSurfaceCount() == 0)
        {
            return;
        }
        if (hull.Mesh.SurfaceGetMaterial(0) is StandardMaterial3D shared && shared.AlbedoColor != Paint)
        {
            var paint = (StandardMaterial3D)shared.Duplicate();
            paint.AlbedoColor = Paint;
            hull.SetSurfaceOverrideMaterial(0, paint);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        float throttle = Input.GetAxis(Back, Forward);
        float steer = Input.GetAxis(Right, Left);

        // The settings with the tuning kit and the handling. Without a kit and with the
        // normal handling every factor is one, and the car drives by its settings alone.
        CarTuning? tuning = Tuning;
        bool ice = Handling == HandlingMode.Ice;
        float maxSpeed = MaxSpeed * (tuning != null ? tuning.SpeedFactor : 1f);
        float maxReverseSpeed = MaxReverseSpeed * (tuning != null ? tuning.SpeedFactor : 1f);
        float acceleration = Acceleration * (tuning != null ? tuning.AccelerationFactor : 1f);
        float brakePower = BrakePower * (tuning != null ? tuning.BrakeFactor : 1f) * (ice ? 0.25f : 1f);
        float drag = Drag * (ice ? 0.2f : 1f);
        float turnRate = TurnRate * (tuning != null ? tuning.TurnFactor : 1f);
        float wheelSpeed = Handling == HandlingMode.Sporty ? 8f : ice ? 1.5f : 4f;

        if (Input.IsActionPressed(Brake))
        {
            _speed = Mathf.MoveToward(_speed, 0f, brakePower * dt);
        }
        else if (throttle != 0f)
        {
            // Against the direction of travel the pedal is the brake.
            bool braking = throttle * _speed < 0f;
            _speed += throttle * (braking ? brakePower : acceleration) * dt;
        }
        else
        {
            _speed = Mathf.MoveToward(_speed, 0f, drag * dt);
        }
        _speed = Mathf.Clamp(_speed, -maxReverseSpeed, maxSpeed);

        // The wheels turn a little slower than the keys, and a standing car does not turn.
        _steer = Mathf.MoveToward(_steer, steer, wheelSpeed * dt);
        float grip = Mathf.Clamp(_speed / 6f, -1f, 1f);
        RotateY(_steer * turnRate * grip * dt);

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
