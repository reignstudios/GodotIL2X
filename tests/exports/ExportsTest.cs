using Godot;

/// <summary>
/// [Export] members of a C# node class: their default values, and the values a
/// scene file gives them, which Godot sets through the registered properties.
/// </summary>
public partial class ExportsTest : TestCase
{
    protected override string Area => "exports";

    protected override void Run()
    {
        var defaults = (ExportSample)GetNode("Defaults");
        Check("default_double", defaults.MaxTurnRate == 90.0);
        Check("default_int", defaults.Count == 3);
        Check("default_string", defaults.Label == "spin");
        Check("default_bool", defaults.Enabled);
        Check("default_string_name", defaults.Tag == "tag");
        Check("default_node_path", defaults.Target.ToString() == "..");
        Check("default_long", defaults.HTTPPort2D == 8080);
        Check("default_vector3", defaults.Offset == new Vector3(0f, 0f, 0f));
        Check("default_enum", defaults.Mode == ExportSample.SampleMode.Slow);
        Check("default_float_field", defaults.Ratio == 0.5f);

        var scene = (ExportSample)GetNode("FromScene");
        Check("scene_double", scene.MaxTurnRate == 60.5);
        Check("scene_int", scene.Count == 7);
        Check("scene_string", scene.Label == "from the scene ünï");
        Check("scene_bool", !scene.Enabled);
        Check("scene_string_name", scene.Tag == "other");
        Check("scene_node_path", scene.Target.ToString() == "A/B");
        Check("scene_long", scene.HTTPPort2D == 9000000000L);
        Check("scene_vector3", scene.Offset == new Vector3(1f, 2f, 3f));
        Check("scene_enum", scene.Mode == ExportSample.SampleMode.Fast);
        Check("scene_float_field", scene.Ratio == 0.25f);

        Check("class_of_derived", scene.GetClass() == "ExportSample" && scene.IsClass("ExportBase") && scene.IsClass("Node3D"));
    }
}

/// <summary>An abstract C# class between the engine class and the node class: its members are exported too.</summary>
public abstract partial class ExportBase : Node3D
{
    [Export] public double MaxTurnRate { get; set; } = 90.0;
    [Export] public int Count { get; set; } = 3;
    [Export] public string Label { get; set; } = "spin";
    [Export] public bool Enabled { get; set; } = true;
    [Export] public StringName Tag { get; set; } = "tag";
    [Export] public NodePath Target { get; set; } = "..";
}

public partial class ExportSample : ExportBase
{
    public enum SampleMode
    {
        Slow,
        Normal,
        Fast,
    }

    [Export] public long HTTPPort2D { get; set; } = 8080;
    [Export] public Vector3 Offset { get; set; }
    [Export] public SampleMode Mode { get; set; } = SampleMode.Slow;
    [Export] public float Ratio = 0.5f;
}
