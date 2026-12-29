using Godot;

/// <summary>A resource class that the test attaches to a plain Resource as a script.</summary>
public partial class ScriptNote : Resource
{
    [Export]
    public string Text { get; set; } = "";

    [Export]
    public int Pages { get; set; } = 1;

    [Export]
    public string Summary() => Text + " (" + Pages + ")";
}
