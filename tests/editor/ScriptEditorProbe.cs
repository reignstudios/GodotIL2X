using Godot;

/// <summary>
/// A script without [Tool], for the editor test: in the editor a node with it gets
/// Godot's stand-in, which shows and keeps the exported properties and runs no code.
/// </summary>
public partial class ScriptEditorProbe : Node3D
{
	[Export]
	public int Amount { get; set; } = 5;

	[Export(PropertyHint.Range, "0,1,0.05")]
	public float Ratio = 0.25f;

	[ExportGroup("More")]
	[Export]
	public string Note { get; set; } = "default note";

	public override void _Ready()
	{
		// Never in the editor.
		Amount = 1000;
	}

	[Export]
	public string Ran() => "ran";
}
