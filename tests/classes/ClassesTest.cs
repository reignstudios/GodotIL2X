using System;
using Game.Things;
using Godot;
using Godot.Collections;

/// <summary>
/// The kinds of C# classes Godot can know: classes that derive from other C# classes over
/// several levels, an abstract class, classes that derive from Object, RefCounted and
/// Resource, a class in a namespace, classes below a generic class, and a GDScript on a
/// node of a C# class. And identity: however an object is made and however C# gets it,
/// one object of Godot is one C# object.
/// The other side is a node with a GDScript, tests/classes/classes_helper.gd.
/// </summary>
public partial class ClassesTest : TestCase
{
    private const string UserFile = "user://godot_il2x_classes_test.res";

    private Node _helper = null!;

    protected override string Area => "classes";

    protected override void Run()
    {
        _helper = GetNode("Helper");
        Guard(Hierarchy);
        Guard(Kinds);
        Guard(GenericBase);
        Guard(Scripted);
        Guard(Identity);
        Guard(Freed);
        Guard(Counted);
        Guard(Scene);
        Guard(SavedResource);
        Guard(EditorClasses);
    }

    /// <summary>
    /// The classes of the editor are part of the bindings, and the project has a plugin of
    /// the editor written in C# (tests/editor/ProbePlugin.cs). A game runs without them:
    /// nothing makes the plugin, and the editor's interface is not there. (Whether Godot
    /// knows the classes at all differs: an exported game does not, the editor's own
    /// program does also when it runs the game. So no check asks that.)
    /// </summary>
    private void EditorClasses()
    {
        Check("editor_classes.no_plugin_in_a_game", !Engine.IsEditorHint() && GetTree().Root.FindChildren("*", "ProbePlugin", true, false).Count == 0);
        string message = "";
        try
        {
            EditorInterface.GetEditorScale();
        }
        catch (InvalidOperationException exception)
        {
            message = exception.Message;
        }
        Check("editor_classes.singleton_use_throws", message == "Godot has no singleton named EditorInterface now.", message);
    }

    private void Hierarchy()
    {
        string chain = _helper.Call("chain", "KindLeaf").AsString();
        Check("hierarchy.as_godot_sees_it", chain == "KindLeaf < KindMiddle < KindBase < Node3D", chain);
        string facts = _helper.Call("facts").AsString();
        Check("hierarchy.facts", facts == "false true true false true true", facts);

        var leaf = GetNode<KindLeaf>("Leaf");
        Check("hierarchy.ready_runs_once_through_base_calls", leaf.Log == "base middle leaf ", leaf.Log);
        Check("hierarchy.override_called_by_godot", leaf.Call("describe").AsString() == "leaf of middle of base" && leaf.Call(KindBase.MethodName.Rank).AsInt32() == 3);
        Check("hierarchy.method_is_registered_once", ClassDB.ClassHasMethod("KindBase", "describe", true) && !ClassDB.ClassHasMethod("KindMiddle", "describe", true) &&
            !ClassDB.ClassHasMethod("KindLeaf", "describe", true) && ClassDB.ClassHasMethod("KindLeaf", "describe"));
        Check("hierarchy.csharp_virtual_call", ((KindBase)leaf).OnlyCSharp() == "middle of base" && ((KindBase)leaf).Describe() == "leaf of middle of base");
        string typed = _helper.Call("typed", leaf).AsString();
        Check("hierarchy.script_with_types", typed == "leaf of middle of base 3 1 2", typed);
        string types = _helper.Call("types_of", leaf).AsString();
        Check("hierarchy.is_in_a_script", types == "true true true true false", types);

        var middle = new KindMiddle();
        Check("hierarchy.middle_class", middle.Call("describe").AsString() == "middle of base" && middle.Call("rank").AsInt32() == 2 && middle.GetClass() == "KindMiddle");
        middle.Free();
        Check("hierarchy.abstract_class_is_not_made", ClassDB.ClassExists("KindBase") && !ClassDB.CanInstantiate("KindBase") && ClassDB.CanInstantiate("KindMiddle"));
    }

    private void Kinds()
    {
        Godot.Collections.Array made = _helper.Call("make_all").AsGodotArray()!;
        Check("kinds.made_by_a_script", made.Count == 7 && made[0].AsGodotObject() is KindLeaf && made[1].AsGodotObject() is KindObject && made[2].AsGodotObject() is KindCounted &&
            made[3].AsGodotObject() is KindResource && made[4].AsGodotObject() is KindSpaced && made[5].AsGodotObject() is KindOfInt && made[6].AsGodotObject() is KindOfText);
        var spaced = (KindSpaced)made[4].AsGodotObject()!;
        Check("kinds.namespace_is_not_part_of_the_name", spaced.GetClass() == "KindSpaced" && spaced.Value == 5 && spaced.Get("value").AsInt32() == 5);
        var plain = (KindObject)made[1].AsGodotObject()!;
        Check("kinds.object", plain.GetClass() == "KindObject" && plain.Call("twice").AsInt32() == 8 && !plain.IsClass("RefCounted"));
        var counted = (KindCounted)made[2].AsGodotObject()!;
        Check("kinds.reference_counted", counted.GetClass() == "KindCounted" && counted.IsClass("RefCounted") && counted.Value == 6);
        var resource = (KindResource)made[3].AsGodotObject()!;
        Check("kinds.resource", resource.GetClass() == "KindResource" && resource.IsClass("Resource"));

        // What is not reference counted lives until it is freed.
        ((Node)made[0].AsGodotObject()!).Free();
        plain.Free();
        spaced.Free();
        ((Node)made[5].AsGodotObject()!).Free();
        ((Node)made[6].AsGodotObject()!).Free();
        Check("kinds.freed", !IsInstanceValid(plain) && !IsInstanceValid(spaced) && IsInstanceValid(counted));
    }

    private void GenericBase()
    {
        var number = GetNode<KindOfInt>("Number");
        number.Item = 42;
        Check("generic.class_below_is_registered", number.GetClass() == "KindOfInt" && _helper.Call("chain", "KindOfInt").AsString() == "KindOfInt < Node");
        Check("generic.exported_members_of_the_base", number.Get("shared").AsInt32() == 7 && number.Call("item_text").AsString() == "42");
        Check("generic.override_of_the_base", number.ReadyRuns == 1);
        var text = new KindOfText { Item = "four" };
        Check("generic.second_class_below", text.Call("item_text").AsString() == "four" && text.Call("length").AsInt32() == 4 && text.Get("shared").AsInt32() == 7);
        text.Free();
    }

    private void Scripted()
    {
        var scripted = GetNode<KindLeaf>("Scripted");
        string seen = scripted.Call("from_script").AsString();
        Check("script.on_a_csharp_node", seen == "script sees leaf of middle of base 3 1", seen);
        // A method of the script takes the place of the method of the class, as on any node of the engine.
        Check("script.its_ready_replaces_the_one_of_the_class", scripted.Get("script_ready").AsBool() && scripted.Log == "", scripted.Log);
    }

    private void Identity()
    {
        var leaf = GetNode<KindLeaf>("Leaf");
        leaf.Mark = 99;
        Node plain = GetNode("Leaf");
        Check("identity.get_node", ReferenceEquals(plain, leaf) && ReferenceEquals(GetNode<KindBase>("Leaf"), leaf) && ReferenceEquals(GetNode<Node3D>("Leaf"), leaf));
        Check("identity.casts", plain is KindLeaf && plain is KindMiddle && plain is KindBase && plain is Node3D && plain as KindSpaced == null && ((KindLeaf)plain).Mark == 99);
        Check("identity.get_child_and_parent", ReferenceEquals(GetChild(leaf.GetIndex()), leaf) && ReferenceEquals(leaf.GetParent(), this));
        Check("identity.through_a_script", ReferenceEquals(_helper.Call("echo", leaf).AsGodotObject(), leaf) && _helper.Call("echo", leaf).As<KindLeaf>().Mark == 99);
        Check("identity.state_seen_by_godot", leaf.Call("read_mark").AsInt32() == 99);

        var made = new KindLeaf();
        made.Mark = 5;
        AddChild(made);
        Check("identity.new_in_csharp", made.Log == "base middle leaf " && ReferenceEquals(GetChild(GetChildCount() - 1), made) &&
            ReferenceEquals(_helper.Call("echo", made).AsGodotObject(), made) && made.Call("read_mark").AsInt32() == 5);
        made.Free();

        GodotObject fromScript = _helper.Call("make_and_keep").AsGodotObject()!;
        Check("identity.new_in_a_script", fromScript is KindLeaf scriptLeaf && scriptLeaf.Mark == 41 && scriptLeaf.Level == 1);
        Check("identity.same_object_again", ReferenceEquals(_helper.Call("get_kept").AsGodotObject(), fromScript) && ReferenceEquals(_helper.Get("kept").AsGodotObject(), fromScript));

        GodotObject fromClassDb = ClassDB.Instantiate("KindLeaf").AsGodotObject()!;
        Check("identity.made_by_class_db", fromClassDb is KindLeaf && !ReferenceEquals(fromClassDb, fromScript));
        fromClassDb.Free();
    }

    private void Freed()
    {
        var kept = (KindLeaf)_helper.Call("get_kept").AsGodotObject()!;
        Check("freed.valid_before", IsInstanceValid(kept) && _helper.Call("kept_is_valid").AsBool());
        _helper.Call("free_kept");
        Check("freed.by_a_script", !IsInstanceValid(kept) && !_helper.Call("kept_is_valid").AsBool());
        bool threw = false;
        string message = "";
        try
        {
            kept.GetName();
        }
        catch (ObjectDisposedException exception)
        {
            threw = true;
            message = exception.Message;
        }
        Check("freed.use_throws_a_clear_exception", threw && message.Contains("The Godot object was freed"), message);
        Check("freed.csharp_state_is_still_there", kept.Mark == 41);

        var mine = new KindObject();
        Check("freed.is_valid_in_a_script", _helper.Call("is_valid", mine).AsBool());
        _helper.Call("free_object", mine);
        Check("freed.object_by_a_script", !IsInstanceValid(mine));
        Check("freed.null_is_not_valid", !IsInstanceValid(null));
    }

    private void Counted()
    {
        var counted = _helper.Call("make_counted").As<KindCounted>();
        Check("counted.csharp_object_keeps_it", counted != null && counted.Mark == 17 && counted.GetReferenceCount() == 1);
        Check("counted.same_object_through_a_script", ReferenceEquals(_helper.Call("echo", counted!).AsGodotObject(), counted) && counted!.GetReferenceCount() == 1);
    }

    private void Scene()
    {
        var scene = GD.Load<PackedScene>("res://tests/classes/kind_scene.tscn");
        var root = scene.Instantiate<KindLeaf>();
        Check("scene.instantiate_typed", root != null && root.Level == 7 && root.Extra == 9 && root.Mark == 0);
        var spaced = root!.GetNode<KindSpaced>("Spaced");
        var number = root.GetNode<KindOfInt>("Number");
        Check("scene.children_are_csharp_objects", spaced.Value == 50 && number.Shared == 70 && ReferenceEquals(root.GetChild(0), spaced));
        Check("scene.not_ready_outside_the_tree", root.Log == "");
        AddChild(root);
        Check("scene.ready_in_the_tree", root.Log == "base middle leaf " && number.ReadyRuns == 1);
        Node second = scene.Instantiate();
        Check("scene.second_instance_is_another_object", second is KindLeaf && !ReferenceEquals(second, root));
        second.Free();
        root.Free();
    }

    private void SavedResource()
    {
        var resource = new KindResource { Title = "outer", Inner = new KindResource { Title = "inner" } };
        Error saved = ResourceSaver.Save(resource, UserFile);
        Resource? loaded = saved == Error.Ok ? ResourceLoader.Load(UserFile, "", ResourceLoader.CacheMode.Ignore) : null;
        Check("resource.binary_file", saved == Error.Ok && loaded is KindResource again && !ReferenceEquals(again, resource) && again.Title == "outer" && again.Inner != null && again.Inner.Title == "inner");
        DirAccess.RemoveAbsolute(UserFile);
        Check("resource.file_removed", !FileAccess.FileExists(UserFile));
    }
}
