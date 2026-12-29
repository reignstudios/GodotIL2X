using Godot;

/// <summary>
/// The menu of test scenes of the main scene and the viewer it opens, without a
/// person: keys are sent as input events, a button is pressed through its signal,
/// and the viewer is given a test scene and read.
/// </summary>
public partial class MenuTest : TestCase
{
    private TestMenu _menu = null!;
    private TestViewer _viewer = null!;
    private string _chosen = "";
    private int _frame;

    protected override string Area => "menu";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _menu = new TestMenu();
        _menu.OpensChosenScene = false;
        // The runner must go on while the menu is open.
        _menu.PausesGame = false;
        _menu.SceneChosen += path => { _chosen = path; };
        AddChild(_menu);

        bool hasSignals = false;
        for (int i = 0; i < _menu.SceneCount; i++)
        {
            hasSignals |= _menu.GetScenePath(i) == "res://tests/signals/signals_test.tscn" && _menu.GetButton(i).Text == "signals";
        }
        Check("lists_the_scenes_of_the_runner", _menu.SceneCount >= 14 && hasSignals);
        Check("starts_closed", !_menu.Visible);
        Check("names", TestMenu.NameOf("res://tests/rotating_box/rotating_box_test.tscn") == "rotating box");
        Check("chosen_is_a_signal", _menu.HasSignal("scene_chosen") && _menu.HasSignal(TestMenu.SignalName.SceneChosen));

        Check("summary", TestViewer.Summary("area", "PASS area.a\nFAIL area.b: what\nPASS area.c\n") == "area: 2 passed, 1 failed\nFAIL area.b: what");

        _viewer = new TestViewer();
        _viewer.Scene = "res://tests/exports/exports_test.tscn";
        _viewer.GoesBack = false;
        AddChild(_viewer);
        Check("viewer.runs_the_scene", !_viewer.Done && _viewer.Shown == "exports: running ...");

        Press(Key.F1);
    }

    private void Press(Key key)
    {
        var pressed = new InputEventKey();
        pressed.PhysicalKeycode = key;
        pressed.Keycode = key;
        pressed.Pressed = true;
        Input.ParseInputEvent(pressed);
    }

    public override void _Process(double delta)
    {
        if (Finished)
        {
            return;
        }
        _frame++;
        if (_frame == 3)
        {
            Check("f1_opens", _menu.Visible);
            // Pressing a button, as a click or Enter does.
            _menu.GetButton(1).EmitSignal(BaseButton.SignalName.Pressed);
            Check("button_chooses", _chosen == _menu.GetScenePath(1) && _chosen.Length > 0);
            Press(Key.Escape);
        }
        else if (_frame == 6)
        {
            Check("escape_closes", !_menu.Visible);
            Press(Key.Tab);
        }
        else if (_frame == 9)
        {
            Check("tab_opens", _menu.Visible);
            Press(Key.Tab);
        }
        else if (_frame == 12)
        {
            Check("tab_closes", !_menu.Visible);
            string shown = _viewer.Shown;
            Check("viewer.shows_the_results", _viewer.Done && shown.StartsWith("exports: ") && shown.EndsWith(" passed, 0 failed"), shown);
            Finish();
        }
    }
}
