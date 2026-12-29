using Godot;

/// <summary>
/// Drives the car of the main scene without a window: the keys are pressed through
/// <see cref="Input"/> for a fixed number of physics frames, and the car has to be
/// where it was when this test was written.
///
/// The physics engine gives the same result for the same input, but the car's own
/// arithmetic runs in C#, where the last digits can differ between runtimes. So the
/// positions are compared with a tolerance of one centimeter.
/// </summary>
public partial class CarTest : TestCase
{
    private const float Tolerance = 0.01f;

    private Car _car = null!;
    private int _frame;
    private Vector3 _stopped;
    private CarTuning? _kit;
    private int _waited;

    protected override string Area => "car";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _car = GetNode<Car>("Car");
        Check("actions_exist", InputMap.HasAction(Car.Forward) && InputMap.HasAction(Car.Back) && InputMap.HasAction(Car.Left) && InputMap.HasAction(Car.Right) && InputMap.HasAction(Car.Brake));
        Check("physics_rate", Engine.PhysicsTicksPerSecond == 60);

        // The settings of the car, as a scene without changes has them.
        Check("settings.defaults", _car.Tuning == null && _car.Handling == Car.HandlingMode.Normal && _car.MaxSpeed == 22f && _car.TopSpeed == 22f && _car.Paint == new Color(0.85f, 0.12f, 0.1f));
        Check("settings.seen_by_godot", _car.Get(Car.PropertyName.Handling).AsInt32() == 0 && _car.Get("max_speed").AsSingle() == 22f &&
            ClassDB.ClassGetIntegerConstant("Car", "ICE") == 2 && ClassDB.ClassGetEnumConstants("Car", "HandlingMode").Length == 3);
        // A second car with another paint gets a material of its own; it is gone again before the physics runs.
        var blue = GD.Load<PackedScene>("res://car/car.tscn").Instantiate<Car>();
        blue.Paint = Colors.Blue;
        AddChild(blue);
        Check("settings.paint", blue.GetNode<MeshInstance3D>("Body/Hull").GetSurfaceOverrideMaterial(0) is StandardMaterial3D paint && paint.AlbedoColor == Colors.Blue &&
            _car.GetNode<MeshInstance3D>("Body/Hull").GetSurfaceOverrideMaterial(0) == null);
        blue.Free();
        _kit = GD.Load<CarTuning>("res://car/tuning_sport.tres");
        Check("settings.tuning_kit_is_a_csharp_resource", _kit != null && _kit.GetClass() == "CarTuning" && _kit.Label == "Sport kit" && _kit.SpeedFactor == 1.5f && _kit.TurnFactor == 1.2f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Finished)
        {
            return;
        }
        // This node comes before the car in the tree, so a key pressed here counts in the same frame.
        _frame++;
        Guard(Step);
    }

    private void Step()
    {
        Vector3 position = _car.GlobalPosition;
        if (_frame == 30)
        {
            // Half a second to settle on the ground.
            Check("rests_on_the_ground", _car.IsOnFloor() && Mathf.Abs(position.X) < Tolerance && Mathf.Abs(position.Z) < Tolerance && Mathf.Abs(position.Y) < 0.05f && _car.Speed == 0f);
            Input.ActionPress(Car.Forward);
        }
        else if (_frame == 150)
        {
            // Two seconds of full throttle, straight ahead: the nose points along -Z.
            GD.Print("CarTest: forward ", position.X, " ", position.Y, " ", position.Z, " speed ", _car.Speed);
            Check("drives_forward", Near(position.Z, ExpectedForwardZ) && Mathf.Abs(position.X) < Tolerance && _car.IsOnFloor());
            Check("reaches_top_speed", Near(_car.Speed, _car.MaxSpeed));
            Input.ActionPress(Car.Left);
        }
        else if (_frame == 210)
        {
            // One second of steering to the left at full speed.
            GD.Print("CarTest: left ", position.X, " ", position.Z, " heading ", _car.Rotation.Y);
            Check("turns_left", Near(_car.Rotation.Y, ExpectedHeading) && Near(position.X, ExpectedTurnX) && Near(position.Z, ExpectedTurnZ));
            Input.ActionRelease(Car.Left);
            Input.ActionRelease(Car.Forward);
            Input.ActionPress(Car.Brake);
        }
        else if (_frame == 270)
        {
            Check("brakes_to_a_stop", _car.Speed == 0f);
            _stopped = position;
        }
        else if (_frame == 280)
        {
            Check("stays_where_it_stopped", Near(position.X, _stopped.X) && Near(position.Z, _stopped.Z));
            Input.ActionRelease(Car.Brake);
            Input.ActionPress(Car.Back);
        }
        else if (_frame == 340)
        {
            // One second in reverse: back along its own nose.
            Vector3 nose = -_car.GlobalTransform.Basis.Z;
            float along = (position - _stopped).Dot(nose);
            GD.Print("CarTest: reverse ", along, " speed ", _car.Speed);
            Check("reverses", Near(along, ExpectedReverse) && Near(_car.Speed, -_car.MaxReverseSpeed));
            Input.ActionRelease(Car.Back);
        }
        else if (_frame == 420)
        {
            Check("rolls_out", _car.Speed == 0f && _car.IsOnFloor());
            // What the inspector sets: a tuning kit, and the handling for ice.
            _car.Tuning = _kit;
            _car.Handling = Car.HandlingMode.Ice;
            Input.ActionPress(Car.Forward);
        }
        else if (_frame > 420 && _waited == 0)
        {
            // Full throttle until the car is as fast as the kit lets it be: half as fast again.
            if (Near(_car.Speed, 33f) || _frame > 1000)
            {
                Check("tuning_kit_raises_the_top_speed", Near(_car.Speed, 33f) && Near(_car.TopSpeed, 33f), _car.Speed.ToString());
                Input.ActionRelease(Car.Forward);
                _waited = 1;
            }
        }
        else if (_waited > 0 && ++_waited == 32)
        {
            // Half a second without a key: on ice the car has lost about 0.6 m/s, on the road it would have lost 3.
            GD.Print("CarTest: on ice ", _car.Speed);
            Check("ice_keeps_it_rolling", _car.Speed > 32f && _car.Speed < 33f, _car.Speed.ToString());
            Finish();
        }
    }

    // Read from a run on .NET when the test was written; see the tolerance above.
    private const float ExpectedForwardZ = -26.897242f;
    private const float ExpectedHeading = 1.9433336f;
    private const float ExpectedTurnX = -13.934173f;
    private const float ExpectedTurnZ = -38.520107f;
    private const float ExpectedReverse = -5.7805347f;

    private static bool Near(float actual, float expected)
    {
        return Mathf.Abs(actual - expected) <= Tolerance;
    }
}
