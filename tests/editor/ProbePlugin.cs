using Godot;

// A plugin of the editor written in C#, for the editor test. The editor makes one
// instance of it when it starts: there is no plugin.cfg and no GDScript. In the game
// these classes are not registered at all, because their base classes exist only in
// the editor.

/// <summary>
/// Adds an entry to the menu Project > Tools, and an inspector plugin. Open the project
/// in the editor to see both.
/// </summary>
[Tool]
public partial class ProbePlugin : EditorPlugin
{
    public const string MenuText = "GodotIL2X: count (a C# plugin)";

    private ProbeInspectorPlugin? _inspector;

    /// <summary>How often the editor put the plugin into its tree.</summary>
    [Export] public int Entered { get; set; }

    /// <summary>How often the menu entry was chosen.</summary>
    [Export] public int MenuRuns { get; set; }

    public override void _EnterTree()
    {
        Entered++;
        AddToolMenuItem(MenuText, Callable.From(OnMenu));
        _inspector = new ProbeInspectorPlugin();
        AddInspectorPlugin(_inspector);
    }

    public override void _ExitTree()
    {
        RemoveToolMenuItem(MenuText);
        if (_inspector != null)
        {
            RemoveInspectorPlugin(_inspector);
            _inspector = null;
        }
    }

    private void OnMenu()
    {
        MenuRuns++;
        GD.Print("GodotIL2X: the menu entry of the C# plugin was chosen ", MenuRuns, " times, on the runtime ", CSharpRuntime.Name, ".");
    }

    /// <summary>What the editor's interface says to a C# plugin: its scale, for the test.</summary>
    [Export]
    public bool EditorAnswers() => EditorInterface.GetEditorScale() > 0f && EditorInterface.Singleton.GetBaseControl() != null;
}

/// <summary>Puts a line of text on top of the inspector of a node of the class EditorProbeTool.</summary>
[Tool]
public partial class ProbeInspectorPlugin : EditorInspectorPlugin
{
    public const string NoteName = "CSharpInspectorNote";

    public override bool _CanHandle(GodotObject @object) => @object is EditorProbeTool;

    public override void _ParseBegin(GodotObject @object)
    {
        var note = new Label();
        note.Name = NoteName;
        note.Text = "Speed " + ((EditorProbeTool)@object).Speed + ": says an inspector plugin written in C#";
        AddCustomControl(note);
    }
}
