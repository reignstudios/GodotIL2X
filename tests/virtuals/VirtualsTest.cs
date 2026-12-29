using System;
using Godot;
using Godot.Collections;

/// <summary>
/// The virtual methods of the engine that a C# class overrides, each called by the engine:
/// those of a node (tree, frames, input), of a control, of the physics, of resources, of a
/// loader and a saver of a file format. And Godot's own handling of an object:
/// _Notification, _Get, _Set, _GetPropertyList, _PropertyCanRevert, _PropertyGetRevert,
/// _ValidateProperty and _ToString, asked by a script (tests/virtuals/virtuals_helper.gd).
/// </summary>
public partial class VirtualsTest : TestCase
{
    private const string NoteFile = "user://godot_il2x_virtuals_test.il2xnote";
    private const int MaxFrames = 600;

    private Node _helper = null!;
    private VirtualNode _node = null!;
    private VirtualControl _control = null!;
    private VirtualBody _body = null!;
    private int _frame;
    private bool _clicked;

    protected override string Area => "virtuals";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _helper = GetNode("Helper");
        Guard(NodeInTree);
        Guard(Controls);
        Guard(Resources);
        Guard(LoaderAndSaver);
        Guard(Notifications);
        Guard(Properties);
        Guard(Texts);
        Guard(SavedInAScene);

        _body = new VirtualBody();
        var shape = new CollisionShape3D();
        shape.Shape = new SphereShape3D();
        _body.AddChild(shape);
        AddChild(_body);

        var pressed = new InputEventKey();
        pressed.Keycode = VirtualNode.TestKey;
        pressed.PhysicalKeycode = VirtualNode.TestKey;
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
        if (_frame == 3 && !_clicked)
        {
            // A click inside the control, as the window would send it.
            _clicked = true;
            var click = new InputEventMouseButton();
            click.ButtonIndex = MouseButton.Left;
            click.Pressed = true;
            click.Position = new Vector2(5f, 5f);
            click.GlobalPosition = new Vector2(5f, 5f);
            GetViewport().PushInput(click, true);
        }
        bool done = _node.Processed > 0 && _node.Physics > 0 && _node.Inputs.Contains("unhandled") && _body.Integrations > 0 && _control.Draws > 0 && _clicked;
        if (!done && _frame < MaxFrames)
        {
            return;
        }
        Check("node.process_every_frame", _node.Processed > 0 && _node.LastDelta > 0.0);
        Check("node.physics_process", _node.Physics > 0);
        Check("node.input_in_godots_order", _node.Inputs == "input shortcut key unhandled ", _node.Inputs);
        Check("physics.integrate_forces", _body.Integrations > 0 && _body.GotState);
        Check("control.draw", _control.Draws > 0);
        Check("control.gui_input", _control.Clicks == 1, _control.Clicks.ToString());
        RemoveChild(_node);
        Check("node.exit_tree", _node.Log == "enter ready exit ", _node.Log);
        _node.Free();
        Finish();
    }

    private void NodeInTree()
    {
        _node = new VirtualNode();
        Check("node.nothing_before_the_tree", _node.Log == "");
        AddChild(_node);
        Check("node.enter_tree_then_ready", _node.Log == "enter ready ", _node.Log);
        Check("node.overrides_switch_the_callbacks_on", _node.IsProcessing() && _node.IsPhysicsProcessing() && _node.IsProcessingInput() && _node.IsProcessingUnhandledInput() &&
            _node.IsProcessingShortcutInput() && _node.IsProcessingUnhandledKeyInput());

        var empty = new VirtualEmpty();
        AddChild(empty);
        Check("node.empty_class_is_not_called", !empty.IsProcessing() && !empty.IsPhysicsProcessing() && !empty.IsProcessingInput() && !empty.IsProcessingUnhandledInput() &&
            !empty.IsProcessingShortcutInput() && !empty.IsProcessingUnhandledKeyInput());
        empty.Free();
    }

    private void Controls()
    {
        _control = new VirtualControl();
        AddChild(_control);
        Check("control.minimum_size", _control.GetMinimumSize() == new Vector2(120f, 34f) && _control.GetCombinedMinimumSize() == new Vector2(120f, 34f));
        Check("control.tooltip", _control.GetTooltip(new Vector2(3f, 4f)) == "tip at 3,4", _control.GetTooltip(new Vector2(3f, 4f)));
        _control.Size = new Vector2(200f, 100f);
    }

    private void Resources()
    {
        var texture = new VirtualTexture();
        Check("resource.numbers", texture.GetWidth() == 64 && texture.GetHeight() == 32 && texture.GetSize() == new Vector2(64f, 32f) && texture.HasAlpha());

        var box = new VirtualStyleBox();
        Check("resource.vector", box.GetMinimumSize() == new Vector2(7f, 9f));
        Check("resource.arguments", box.TestMask(new Vector2(5f, 0f), new Rect2(1f, 0f, 9f, 9f)) && !box.TestMask(new Vector2(0f, 0f), new Rect2(1f, 0f, 9f, 9f)));

        var mesh = new VirtualMesh();
        Godot.Collections.Array arrays = mesh.GetMeshArrays();
        Check("resource.array", mesh.Created > 0 && arrays.Count == (int)Mesh.ArrayType.Max && arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length == 3);
        Check("resource.mesh_of_the_engine", mesh.GetSurfaceCount() == 1 && mesh.GetAabb().Size == new Vector3(1f, 1f, 0f));
    }

    private void LoaderAndSaver()
    {
        var loader = new NoteLoader();
        var saver = new NoteSaver();
        ResourceLoader.AddResourceFormatLoader(loader);
        ResourceSaver.AddResourceFormatSaver(saver);
        try
        {
            var note = new NoteResource { Text = "a note in a format of its own" };
            Error saved = ResourceSaver.Save(note, NoteFile);
            Check("saver.saves", saved == Error.Ok && ReferenceEquals(saver.Saved, note), saved.ToString());
            Check("saver.wrote_the_file", FileAccess.GetFileAsString(NoteFile) == "a note in a format of its own");
            Resource? loaded = ResourceLoader.Load(NoteFile, "", ResourceLoader.CacheMode.Ignore);
            Check("loader.loads", loader.Loads == 1 && loaded is NoteResource again && !ReferenceEquals(again, note) && again.Text == "a note in a format of its own");
            Check("loader.is_asked_for_its_files", ResourceLoader.Exists(NoteFile, "NoteResource"));
        }
        finally
        {
            ResourceLoader.RemoveResourceFormatLoader(loader);
            ResourceSaver.RemoveResourceFormatSaver(saver);
            DirAccess.RemoveAbsolute(NoteFile);
        }
        Check("saver.file_removed", !FileAccess.FileExists(NoteFile));
    }

    private void Notifications()
    {
        var sample = new ProtocolSample();
        Check("notification.postinitialize", sample.Notifications.Count == 1 && sample.Notifications[0] == NotificationPostinitialize, string.Join(",", sample.Notifications));
        sample.Notifications.Clear();
        AddChild(sample);
        string entering = string.Join(",", sample.Notifications);
        Check("notification.entering_the_tree", sample.Notifications.IndexOf((int)NotificationParented) == 0 &&
            sample.Notifications.IndexOf((int)NotificationEnterTree) > 0 && sample.Notifications.IndexOf((int)NotificationReady) > sample.Notifications.IndexOf((int)NotificationEnterTree), entering);
        sample.Notifications.Clear();
        _helper.Call("notify", sample, 1234);
        sample.Notification(4321);
        Check("notification.sent_by_a_script", sample.Notifications.Count == 2 && sample.Notifications[0] == 1234 && sample.Notifications[1] == 4321, string.Join(",", sample.Notifications));
        sample.Notifications.Clear();
        RemoveChild(sample);
        Check("notification.leaving_the_tree", sample.Notifications.Contains((int)NotificationExitTree) && sample.Notifications.Contains((int)NotificationUnparented), string.Join(",", sample.Notifications));
        sample.Notifications.Clear();
        sample.Free();
        Check("notification.predelete", ProtocolSample.LastWords == ((int)NotificationPredelete).ToString(), ProtocolSample.LastWords);

        var child = GetNode<ProtocolChild>("Child");
        child.Notifications.Clear();
        child.Notification(77);
        Check("notification.class_below", child.Notifications.Count == 1 && child.Notifications[0] == 77);
    }

    private void Properties()
    {
        const string Listed = "locked:2:0::268435462 free_:2:0::6 dyn_speed:3:1:0,10:6 dyn_label:4:0::2";
        var sample = GetNode<ProtocolSample>("Protocol");
        var child = GetNode<ProtocolChild>("Child");
        var grandChild = GetNode<ProtocolGrandChild>("GrandChild");

        string listed = _helper.Call("listed", sample).AsString();
        Check("property_list", listed == Listed, listed);
        listed = _helper.Call("listed", child).AsString();
        Check("property_list.class_below_lists_once", listed == Listed, listed);
        listed = _helper.Call("listed", grandChild).AsString();
        Check("property_list.override_below_adds", listed == Listed + " dyn_extra:4:0::6", listed);

        string read = _helper.Call("read_write", sample).AsString();
        Check("get_and_set", read == "5.0 2.5 label <null> <null> true 3", read);
        read = _helper.Call("read_write", child).AsString();
        Check("get_and_set.class_below", read == "5.0 2.5 label <null> <null> true 3", read);
        Check("get.override_below", grandChild.Get("dyn_extra").AsString() == "extra" && grandChild.Get("dyn_speed").AsSingle() == 5f);
        sample.Set("dyn_count", 12);
        Check("get_and_set.from_csharp", sample.Get("dyn_count").AsInt32() == 12 && sample.Get("dyn_label").AsString() == "label" && sample.Get("locked").AsInt32() == 3);
        sample.Set("locked", 8);
        Check("set.exported_property_is_not_asked", sample.Locked == 8);

        string revert = _helper.Call("revert", sample).AsString();
        Check("revert", revert == "true 5.0 false", revert);
        revert = _helper.Call("revert", child).AsString();
        Check("revert.class_below", revert == "true 5.0 false", revert);
        Check("revert.from_csharp", sample.PropertyCanRevert("dyn_speed") && sample.PropertyGetRevert("dyn_speed").AsSingle() == 5f && !sample.PropertyCanRevert("locked"));
    }

    private void Texts()
    {
        var sample = GetNode<ProtocolSample>("Protocol");
        Check("to_string.script", _helper.Call("text_of", sample).AsString() == "ProtocolSample(Protocol)", _helper.Call("text_of", sample).AsString());
        Check("to_string.csharp", sample.ToString() == "ProtocolSample(Protocol)");
        Check("to_string.class_below", _helper.Call("text_of", GetNode("Child")).AsString() == "ProtocolSample(Child)");
        Check("to_string.override_below", GetNode("GrandChild").ToString() == "GrandChild of ProtocolSample(GrandChild)", GetNode("GrandChild").ToString());

        var number = new ProtocolNumber { Value = 42 };
        Check("to_string.from_a_generic_base", _helper.Call("text_of", number).AsString() == "Generic(42)", _helper.Call("text_of", number).AsString());
        Check("get.from_a_generic_base", number.Get("kind").AsString() == "Int32", number.Get("kind").AsString());

        var plain = new ProtocolPlain();
        string text = _helper.Call("text_of", plain).AsString();
        Check("to_string.godots_own_without_override", text.StartsWith("<ProtocolPlain#") && text == plain.ToString(), text.Substring(0, Math.Min(text.Length, 15)));
    }

    /// <summary>The properties of _GetPropertyList are saved with a scene, and what equals the revert value is not.</summary>
    private void SavedInAScene()
    {
        var root = new ProtocolSample();
        root.Name = "Root";
        root.Set("dyn_label", "kept");
        var packed = new PackedScene();
        Check("scene.packed", packed.Pack(root) == Error.Ok);
        SceneState state = packed.GetState();
        var names = new System.Collections.Generic.List<string>();
        for (int i = 0; i < state.GetNodePropertyCount(0); i++)
        {
            names.Add(state.GetNodePropertyName(0, i).ToString());
        }
        names.Sort(string.CompareOrdinal);
        Check("scene.stores_what_differs", string.Join(" ", names) == "dyn_label", string.Join(" ", names));

        root.Set("dyn_speed", 7.5f);
        Check("scene.packed_again", packed.Pack(root) == Error.Ok);
        var copy = (ProtocolSample)packed.Instantiate();
        Check("scene.gives_the_values_back", copy.Get("dyn_label").AsString() == "kept" && copy.Get("dyn_speed").AsSingle() == 7.5f);
        copy.Free();
        root.Free();
    }
}
