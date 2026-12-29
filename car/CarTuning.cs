using Godot;

/// <summary>
/// A tuning kit for the car: a resource written in C#. Make one in the editor (a new
/// resource of the type CarTuning), save it as a .tres file and put it into the car's
/// "Tuning" setting; car/tuning_sport.tres is one. The car multiplies its own settings
/// with the factors, so one kit fits every car.
/// </summary>
public partial class CarTuning : Resource
{
    /// <summary>The name of the kit, shown on screen next to the speed.</summary>
    [Export]
    public string Label { get; set; } = "";

    [Export(PropertyHint.Range, "0.25,3,0.05")]
    public float SpeedFactor { get; set; } = 1f;

    [Export(PropertyHint.Range, "0.25,3,0.05")]
    public float AccelerationFactor { get; set; } = 1f;

    [Export(PropertyHint.Range, "0.25,3,0.05")]
    public float BrakeFactor { get; set; } = 1f;

    [Export(PropertyHint.Range, "0.25,3,0.05")]
    public float TurnFactor { get; set; } = 1f;
}
