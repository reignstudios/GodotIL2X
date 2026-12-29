using Godot;

/// <summary>
/// The text on screen: which C# runtime runs the game, the frames per second and
/// the keys. Escape ends the game. (The menu of test scenes is <see cref="TestMenu"/>.)
/// </summary>
public partial class Hud : Label
{
    /// <summary>The car whose speed is shown. May be empty.</summary>
    [Export]
    public NodePath Car { get; set; } = new NodePath();

    private Car? _car;
    private double _sinceUpdate = 1.0;

    public override void _Ready()
    {
        _car = GetNodeOrNull<Car>(Car);
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("ui_cancel"))
        {
            GetTree().Quit();
            return;
        }
        // A few times a second is enough, and easier to read.
        _sinceUpdate += delta;
        if (_sinceUpdate < 0.25)
        {
            return;
        }
        _sinceUpdate = 0.0;
        string text = "C# runtime: " + CSharpRuntime.Name + "\n" + ((int)Engine.GetFramesPerSecond()).ToString() + " frames per second";
        if (_car != null && IsInstanceValid(_car))
        {
            text += "\n" + ((int)Mathf.Round(Mathf.Abs(_car.Speed) * 3.6f)).ToString() + " km/h";
            // What was set in the inspector, when it is not the plain car.
            if (_car.Tuning != null && _car.Tuning.Label != "")
            {
                text += "  " + _car.Tuning.Label;
            }
            if (_car.Handling != global::Car.HandlingMode.Normal)
            {
                text += "  " + (_car.Handling == global::Car.HandlingMode.Sporty ? "sporty" : "on ice");
            }
        }
        Text = text + "\n\nW A S D or the arrow keys: drive\nSpace: brake\nTab or F1: test scenes\nEscape: quit";
    }
}
