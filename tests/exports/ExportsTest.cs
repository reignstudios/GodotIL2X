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

        // What Godot knows about the classes, asked through GDScript.
        Node observer = GetNode("Observer");
        Check("registered_properties_of_base", observer.Call("properties_of", "ExportBase").AsString() == "max_turn_rate:3 count:2 label:4 enabled:1 tag:21 target:22", observer.Call("properties_of", "ExportBase").AsString());
        Check("registered_properties_of_derived", observer.Call("properties_of", "ExportSample").AsString() == "http_port2_d:2 offset:9 mode:2 ratio:3", observer.Call("properties_of", "ExportSample").AsString());
        Check("parent_classes", observer.Call("parent_of", "ExportSample").AsString() == "ExportBase" && observer.Call("parent_of", "ExportBase").AsString() == "Node3D");
        Check("abstract_class_cannot_be_instantiated", !observer.Call("can_instantiate", "ExportBase").AsBool() && observer.Call("can_instantiate", "ExportSample").AsBool());

        // A script reads and writes the members.
        Check("read_by_script", observer.Call("read", scene, "count").AsInt32() == 7 && observer.Call("read", scene, "label").AsString() == "from the scene ünï" && observer.Call("read", scene, "offset").AsVector3() == new Vector3(1f, 2f, 3f) && observer.Call("read", scene, "tag").VariantType == Variant.Type.StringName && observer.Call("read", scene, "ratio").AsDouble() == 0.25);
        observer.Call("write", scene, "count", 9);
        observer.Call("write", scene, "label", "written");
        observer.Call("write", scene, "offset", new Vector3(4f, 5f, 6f));
        observer.Call("write", scene, "mode", 1);
        observer.Call("write", scene, "target", new NodePath("X/Y"));
        Check("written_by_script", scene.Count == 9 && scene.Label == "written" && scene.Offset == new Vector3(4f, 5f, 6f) && scene.Mode == ExportSample.SampleMode.Normal && scene.Target.ToString() == "X/Y");
        // An integer for a float member is converted by Godot.
        observer.Call("write", scene, "max_turn_rate", 45);
        Check("written_with_conversion", scene.MaxTurnRate == 45.0);
        Check("get_and_set_from_csharp", scene.Get("count").AsInt32() == 9 && SetWorks(scene));

        // Godot makes an instance of the C# class by its name.
        Variant made = observer.Call("make", "ExportSample");
        Check("instantiated_by_godot", made.AsGodotObject() is ExportSample sample && sample.Count == 3 && sample.GetClass() == "ExportSample");
        made.AsGodotObject()!.Free();

        Guard(RunEverything);
    }

    private static bool SetWorks(ExportSample sample)
    {
        sample.Set("enabled", true);
        sample.Set("http_port2_d", 1L << 40);
        return sample.Enabled && sample.HTTPPort2D == 1L << 40;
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
