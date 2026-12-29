using Godot;

/// <summary>A script with [Tool], for the editor test: its code runs in the editor too.</summary>
[Tool]
public partial class ScriptEditorTool : Node3D
{
    [Export]
    public string Label { get; set; } = "tool";

    private bool _wasReady;

    public override void _Ready()
    {
        _wasReady = true;
    }

    [Export]
    public string Report() => Label + (_wasReady ? " ready" : " not ready");
}
