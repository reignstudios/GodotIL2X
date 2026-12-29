using Godot;

// The classes of the editor test (tests/editor/editor_test.gd, run with tests/run.ps1 -Editor).

/// <summary>
/// A class without [Tool]: in the editor Godot shows a stand-in for it that has its
/// exported properties and runs none of its code. In the game it is a class like any other.
/// </summary>
public partial class EditorProbe : Node
{
    [Export] public int Speed { get; set; } = 3;

    [Export] public int ReadyRuns { get; set; }

    public override void _Ready() { ReadyRuns++; }

    [Export] public int Twice() => Speed * 2;
}

/// <summary>The same class with [Tool]: its code runs in the editor too.</summary>
[Tool]
[Icon("res://tests/editor/probe_icon.svg")]
public partial class EditorProbeTool : Node
{
    [Export] public int Speed { get; set; } = 3;

    [Export] public int ReadyRuns { get; set; }

    public override void _Ready() { ReadyRuns++; }

    [Export] public int Twice() => Speed * 2;

    [ExportToolButton("Count", Icon = "Add")]
    public Callable CountButton => Callable.From(() => { ReadyRuns += 10; });
}
