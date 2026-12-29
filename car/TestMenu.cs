using System.Collections.Generic;
using Godot;

/// <summary>
/// The menu of test scenes in the main scene. Tab or F1 opens and closes it, the
/// arrow keys choose, Enter opens the chosen scene, Escape closes the menu. While
/// it is open the game is paused.
///
/// The menu is made of Godot's own UI nodes, built here, and hears of what happens
/// through signals: each button's <c>pressed</c> is a C# event. The scenes are
/// those of the test runner (the list <c>TESTS</c> of self_test.gd), so a new test
/// scene shows up here by itself. A chosen scene is shown by
/// <see cref="TestViewer"/>, which leads back here with Escape.
/// </summary>
public partial class TestMenu : Control
{
    public const string ViewerScene = "res://tests/viewer/test_viewer.tscn";

    /// <summary>Emitted when a scene was chosen, with its path.</summary>
    [Signal]
    public delegate void SceneChosenEventHandler(string path);

    /// <summary>False when the chosen scene is only to be told through the signal, as the test of the menu wants.</summary>
    public bool OpensChosenScene { get; set; } = true;

    /// <summary>False when the game is to go on behind the open menu.</summary>
    public bool PausesGame { get; set; } = true;

    private readonly List<Button> _buttons = new List<Button>();
    private readonly List<string> _paths = new List<string>();
    private VBoxContainer _list = null!;
    private Label _hint = null!;
    // The frame from which on the game runs again after the menu was closed, or 0.
    private ulong _resumeFrame;

    public int SceneCount => _buttons.Count;

    public Button GetButton(int index) => _buttons[index];

    public string GetScenePath(int index) => _paths[index];

    public override void _Ready()
    {
        // The menu has to work while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
        Build();
        SetScenes(FindScenes());
    }

    private void Build()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var shade = new ColorRect();
        shade.Color = new Color(0f, 0f, 0f, 0.6f);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer();
        center.AddChild(panel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 28);
        margin.AddThemeConstantOverride("margin_right", 28);
        margin.AddThemeConstantOverride("margin_top", 20);
        margin.AddThemeConstantOverride("margin_bottom", 20);
        panel.AddChild(margin);

        _list = new VBoxContainer();
        _list.AddThemeConstantOverride("separation", 6);
        margin.AddChild(_list);

        var title = new Label();
        title.Text = "Test scenes";
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.AddThemeFontSizeOverride("font_size", 28);
        _list.AddChild(title);

        _hint = new Label();
        _hint.Text = "Up and Down: choose    Enter: open    Escape: close";
        _hint.HorizontalAlignment = HorizontalAlignment.Center;
        _list.AddChild(_hint);
    }

    /// <summary>The scenes of the test runner: the constant TESTS of the script on the root of the main scene.</summary>
    private string[] FindScenes()
    {
        Node? root = GetTree().CurrentScene;
        if (root == null || root.GetScript().AsGodotObject() is not Script script)
        {
            return System.Array.Empty<string>();
        }
        Godot.Collections.Dictionary constants = script.GetScriptConstantMap();
        if (!constants.TryGetValue("TESTS", out Variant tests) || tests.VariantType != Variant.Type.Array)
        {
            return System.Array.Empty<string>();
        }
        Godot.Collections.Array list = tests.AsGodotArray()!;
        var paths = new string[list.Count];
        for (int i = 0; i < paths.Length; i++)
        {
            paths[i] = list[i].AsString();
        }
        return paths;
    }

    /// <summary>Makes one button for each scene, in place of those there were.</summary>
    public void SetScenes(string[] paths)
    {
        foreach (Button old in _buttons)
        {
            old.Free();
        }
        _buttons.Clear();
        _paths.Clear();
        foreach (string path in paths)
        {
            var button = new Button();
            button.Text = NameOf(path);
            button.CustomMinimumSize = new Vector2(320f, 0f);
            // The signal "pressed" of the button, as a C# event.
            button.Pressed += () => Choose(path);
            _list.AddChild(button);
            _buttons.Add(button);
            _paths.Add(path);
        }
        // The keys stay the last line.
        _list.MoveChild(_hint, _list.GetChildCount() - 1);
    }

    /// <summary>"res://tests/signals/signals_test.tscn" gives "signals".</summary>
    public static string NameOf(string path)
    {
        string name = path.Substring(path.LastIndexOf('/') + 1);
        int dot = name.LastIndexOf('.');
        if (dot >= 0)
        {
            name = name.Substring(0, dot);
        }
        const string Suffix = "_test";
        if (name.EndsWith(Suffix))
        {
            name = name.Substring(0, name.Length - Suffix.Length);
        }
        return name.Replace('_', ' ');
    }

    public void Open()
    {
        if (Visible)
        {
            return;
        }
        Visible = true;
        _resumeFrame = 0;
        if (PausesGame)
        {
            GetTree().Paused = true;
        }
        if (_buttons.Count > 0)
        {
            _buttons[0].GrabFocus();
        }
    }

    public void Close()
    {
        if (!Visible)
        {
            return;
        }
        Visible = false;
        // The game goes on one frame later, when the key that closed the menu is no longer
        // "just pressed": Escape closes the menu here and ends the game there.
        _resumeFrame = Engine.GetProcessFrames() + 1;
    }

    private void Choose(string path)
    {
        EmitSignalSceneChosen(path);
        if (!OpensChosenScene)
        {
            return;
        }
        TestViewer.ScenePath = path;
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile(ViewerScene);
    }

    public override void _Process(double delta)
    {
        if (_resumeFrame != 0 && Engine.GetProcessFrames() >= _resumeFrame)
        {
            _resumeFrame = 0;
            if (PausesGame && !Visible)
            {
                GetTree().Paused = false;
            }
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey key || !key.Pressed || key.Echo)
        {
            return;
        }
        Key code = key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;
        if (code == Key.Tab || code == Key.F1)
        {
            if (Visible)
            {
                Close();
            }
            else
            {
                Open();
            }
            GetViewport().SetInputAsHandled();
        }
        else if (code == Key.Escape && Visible)
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }
}
