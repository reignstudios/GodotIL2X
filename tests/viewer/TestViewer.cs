using System.Text;
using Godot;

/// <summary>
/// Shows one test scene to a person: runs it as the runner does, alone, and writes
/// on screen how many checks passed and failed and which failed. Escape goes back
/// to the main scene.
///
/// The menu of the main scene (<see cref="TestMenu"/>) says which scene through
/// <see cref="ScenePath"/> and then changes to the scene of this node. It works for
/// every test scene, whatever its root is: the root has the two properties the
/// runner reads, "finished" and "results".
/// </summary>
public partial class TestViewer : Node
{
    public const string MainScene = "res://main.tscn";

    /// <summary>The test scene the next viewer shows. It is used once.</summary>
    public static string ScenePath = "";

    /// <summary>The test scene to show when <see cref="ScenePath"/> names none.</summary>
    [Export]
    public string Scene { get; set; } = "";

    /// <summary>False when Escape is to do nothing, as the test of the viewer wants.</summary>
    public bool GoesBack { get; set; } = true;

    private Label _label = null!;
    private Node? _scene;
    private string _name = "";
    private bool _done;

    /// <summary>What is on screen.</summary>
    public string Shown => _label.Text;

    /// <summary>True when the test scene has finished and its results are on screen.</summary>
    public bool Done => _done;

    public override void _Ready()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        _label = new Label();
        _label.Position = new Vector2(16f, 12f);
        _label.AddThemeFontSizeOverride("font_size", 22);
        _label.AddThemeConstantOverride("outline_size", 6);
        _label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 1f));
        layer.AddChild(_label);

        string path = ScenePath.Length > 0 ? ScenePath : Scene;
        ScenePath = "";
        if (path.Length == 0)
        {
            Finish("No test scene was chosen.");
            return;
        }
        _name = TestMenu.NameOf(path);
        PackedScene? packed = GD.Load<PackedScene>(path);
        if (packed == null)
        {
            Finish(_name + ": the scene cannot be loaded");
            return;
        }
        _scene = packed.Instantiate();
        AddChild(_scene);
        if (_scene.FindChildren("*", "Camera3D", true, false).Count == 0)
        {
            // A test scene made for the runner has nothing to look through.
            var camera = new Camera3D();
            camera.Position = new Vector3(0f, 5f, 12f);
            camera.RotationDegrees = new Vector3(-20f, 0f, 0f);
            AddChild(camera);
            var light = new DirectionalLight3D();
            light.RotationDegrees = new Vector3(-50f, 30f, 0f);
            AddChild(light);
        }
        _label.Text = _name + ": running ...";
    }

    public override void _Process(double delta)
    {
        if (GoesBack && Input.IsActionJustPressed("ui_cancel"))
        {
            GetTree().ChangeSceneToFile(MainScene);
            return;
        }
        if (!_done && _scene != null && _scene.Get("finished").AsBool())
        {
            Finish(Summary(_name, _scene.Get("results").AsString()));
        }
    }

    private void Finish(string text)
    {
        _done = true;
        _label.Text = text + (GoesBack ? "\n\nEscape: back to the car" : "");
    }

    /// <summary>The counts first, then every line that is not a passed check.</summary>
    public static string Summary(string name, string results)
    {
        int passed = 0;
        int failed = 0;
        var others = new StringBuilder();
        foreach (string line in results.Split('\n'))
        {
            if (line.StartsWith("PASS "))
            {
                passed++;
            }
            else if (line.Length > 0)
            {
                if (line.StartsWith("FAIL "))
                {
                    failed++;
                }
                others.Append('\n').Append(line);
            }
        }
        return name + ": " + passed.ToString() + " passed, " + failed.ToString() + " failed" + others.ToString();
    }
}
