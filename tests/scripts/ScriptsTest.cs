using System;
using Godot;

/// <summary>
/// C# classes as scripts: a .cs file attached to a node in a scene, from GDScript with
/// set_script and from C# with SetScript, taken off again, a scene with a script made
/// twice, a script whose class derives from another script's class, a resource with a
/// script, and what Godot refuses. The other side is tests/scripts/scripts_helper.gd.
///
/// The classes of the scripts (ScriptEnemy, ScriptBoss, ScriptNote, ScriptDynamic) are
/// ordinary C# classes of this folder, each in the file that is named after it.
/// </summary>
public partial class ScriptsTest : TestCase
{
    private const string EnemyPath = "res://tests/scripts/ScriptEnemy.cs";
    private const string BossPath = "res://tests/scripts/ScriptBoss.cs";
    private const string NotePath = "res://tests/scripts/ScriptNote.cs";
    private const string NoteFile = "user://godot_il2x_script_note.tres";

    private Node _helper = null!;
    private ScriptEnemy _enemy = null!;
    private ScriptEnemy? _instance;
    private int _frame;
    private int _stage;

    protected override string Area => "scripts";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _helper = GetNode("Helper");
        Guard(InScene);
        Guard(FromGDScript);
        Guard(Properties);
        Guard(Attach);
        Guard(Derived);
        Guard(Refused);
        Guard(Resources);
        Guard(Dynamic);
        Guard(Instances);
    }

    public override void _Process(double delta)
    {
        if (Finished)
        {
            return;
        }
        _frame++;
        if (_stage == 0)
        {
            // Godot calls _Process and _PhysicsProcess of a script because the class overrides them.
            bool ran = _enemy != null && _enemy.ProcessCalls > 0 && _enemy.PhysicsCalls > 0 && _instance != null && _instance.ProcessCalls > 0;
            if (ran || _frame > 600)
            {
                Check("process.called", ran);
                Check("process.seen_by_gdscript", _enemy != null && _helper.Call("counts", _enemy).AsString() == "1 processed 20001");
                _instance?.QueueFree();
                _stage = 1;
                _frame = 0;
            }
        }
        else if (_instance == null || !IsInstanceValid(_instance) || _frame > 600)
        {
            Check("free.queue_free", _instance != null && !IsInstanceValid(_instance) && Throws(() => _instance.GetName(), "freed"));
            Check("free.fields_stay", _instance != null && _instance.Health == 100);
            Finish();
        }
    }

    private void InScene()
    {
        Node node = GetNode("Enemy");
        Check("scene.is_the_class", node is ScriptEnemy);
        _enemy = (ScriptEnemy)node;
        Check("scene.one_object", ReferenceEquals(GetNode<ScriptEnemy>("Enemy"), _enemy) && ReferenceEquals(GetChild(1), _enemy) &&
            ReferenceEquals(InstanceFromId(_enemy.GetInstanceId()), _enemy));
        Check("scene.values", _enemy.Health == 7 && _enemy.Title == "from scene" && _enemy.Speed == 2.5f && _enemy.Coins.Count == 2 && _enemy.Coins[1] == 5);
        Check("scene.ready_called_once", _enemy.ReadyCalls == 1);
        // To Godot the node is of the class the scene names: the script adds to it.
        Check("scene.class_inside_godot", _enemy.GetClass() == "CharacterBody3D" && _enemy.IsClass("CharacterBody3D") && !_enemy.IsClass("ScriptEnemy"));
        Check("scene.script", _helper.Call("script_path", _enemy).AsString() == EnemyPath && _enemy.GetScript().AsGodotObject() is CSharpScript);
        var typed = GetNode<ScriptEnemy>("Typed");
        Check("scene.is_in_gdscript", !_helper.Call("is_enemy_class", _enemy).AsBool() && _helper.Call("is_enemy_class", typed).AsBool());
        _enemy.Velocity = new Vector3(1, 2, 3);
        Check("scene.engine_members", _enemy.Velocity == new Vector3(1, 2, 3) && _enemy.Name == "Enemy" && ReferenceEquals(_enemy.GetParent(), this) && _enemy.IsInsideTree());
        Check("scene.to_string", _helper.Call("text_of", _enemy).AsString() == "ScriptEnemy(from scene)" && _enemy.ToString() == "ScriptEnemy(from scene)");
        Check("scene.script_facts", Same(_helper.Call("script_facts", EnemyPath).AsString(),
            "CSharpScript base= type=CharacterBody3D tool=false can=true signal=true default=10", out string what), what);
    }

    private void FromGDScript()
    {
        Check("call.method", _helper.Call("hit", _enemy, 3).AsInt32() == 4 && _enemy.Health == 4);
        Check("call.default_argument", _helper.Call("hit_default", _enemy).AsInt32() == 3);
        Check("call.has_method", _helper.Call("has", _enemy, "take_hit").AsBool() && _helper.Call("has", _enemy, "move_and_slide").AsBool() &&
            !_helper.Call("has", _enemy, "nothing_here").AsBool());
        _helper.Call("listen", _enemy);
        int got = -1;
        ScriptEnemy.HitEventHandler handler = (left, title) => got = left;
        _enemy.Hit += handler;
        _enemy.TakeHit(1);
        Check("signal.from_csharp", _helper.Call("heard").AsString() == "from scene 2" && got == 2);
        _helper.Call("hit", _enemy, 1);
        Check("signal.from_gdscript", _helper.Call("heard").AsString() == "from scene 2, from scene 1" && got == 1);
        _enemy.Hit -= handler;
        Check("signal.known_to_godot", _enemy.HasSignal("hit") && _enemy.IsConnected("hit", new Callable(_helper, "_on_hit")));
        Check("call.by_name", _enemy.Call(ScriptEnemy.MethodName.TakeHit, 0).AsInt32() == 1 && new Callable(_enemy, "take_hit").Call(0).AsInt32() == 1 && got == 1);
        Check("call.virtual_method_of_the_class", _enemy.Call("describe").AsString() == "enemy from scene 1");
        _helper.Call("send", _enemy, 20001);
        Check("notification", _enemy.LastNotification == 20001);
        Check("rpc.config_of_the_script", Same(_helper.Call("rpc_names", _enemy).AsString(), "[&\"shout\"] channel=2 local=true", out string what), what);
    }

    private void Properties()
    {
        Check("properties.list", Same(_helper.Call("describe", _enemy).AsString(), EnemyProperties, out string what), what);
        Check("properties.read", Same(_helper.Call("read", _enemy).AsString(), "1 from scene 2.5 [4, 5]", out what), what);
        _helper.Call("write", _enemy);
        Check("properties.write", _enemy.Health == 55 && _enemy.Title == "written" && _enemy.Speed == 7.5f && _enemy.Coins.Count == 3 && _enemy.Coins[2] == 3);
        _enemy.Set("health", 8);
        Check("properties.by_name", _enemy.Health == 8 && _enemy.Get("health").AsInt32() == 8 && _enemy.Get(ScriptEnemy.PropertyName.Title).AsString() == "written");
        _enemy.Title = "from scene";
        _enemy.Health = 1;
    }

    private void Attach()
    {
        // From GDScript. The C# object the node had before stands for nothing afterwards.
        var plain = GetNode<CharacterBody3D>("Plain");
        ulong id = plain.GetInstanceId();
        _helper.Call("attach", plain, EnemyPath);
        Check("attach.earlier_object", !IsInstanceValid(plain) && Throws(() => plain.GetName(), "script"));
        var attached = InstanceFromId(id) as ScriptEnemy;
        Check("attach.new_object", attached != null && ReferenceEquals(GetNode("Plain"), attached));
        Check("attach.default_values", attached != null && attached.Health == 10 && attached.Title == "enemy" && attached.ReadyCalls == 0);
        Check("attach.works", attached != null && _helper.Call("hit", attached, 4).AsInt32() == 6);

        // From C#.
        var second = GetNode<CharacterBody3D>("Second");
        id = second.GetInstanceId();
        second.SetScript(GD.Load(EnemyPath));
        var fromCSharp = InstanceFromId(id) as ScriptEnemy;
        Check("attach.from_csharp", fromCSharp != null && !IsInstanceValid(second) && fromCSharp.Health == 10 &&
            ReferenceEquals(fromCSharp.GetScript().AsGodotObject(), _enemy.GetScript().AsGodotObject()));
        if (fromCSharp == null)
        {
            return;
        }

        // Taken off again: the node is a plain node as before, and the C# object keeps only its fields.
        fromCSharp.Health = 77;
        _helper.Call("detach", fromCSharp);
        Check("remove.earlier_object", !IsInstanceValid(fromCSharp) && fromCSharp.Health == 77 && Throws(() => fromCSharp.GetName(), "taken off"));
        GodotObject? after = InstanceFromId(id);
        Check("remove.plain_again", after is CharacterBody3D && after is not ScriptEnemy && after.GetScript().VariantType == Variant.Type.Nil &&
            ((Node)after).IsInsideTree() && !_helper.Call("has", after, "take_hit").AsBool());
        after!.SetScript(GD.Load(EnemyPath));
        var again = InstanceFromId(id) as ScriptEnemy;
        Check("remove.attached_again", again != null && !ReferenceEquals(again, fromCSharp) && again.Health == 10);
        again?.SetScript(default);
        Check("remove.from_csharp", again != null && !IsInstanceValid(again) && InstanceFromId(id) is CharacterBody3D);
    }

    private void Derived()
    {
        var boss = GetNode("Boss") as ScriptBoss;
        Check("derived.is_both_classes", boss != null && boss is ScriptEnemy);
        if (boss == null)
        {
            return;
        }
        Check("derived.values", boss.Phase == 2 && boss.Title == "big" && boss.Health == 10);
        Check("derived.base_ready", boss.BossReady && boss.ReadyCalls == 1);
        Check("derived.inherited_method", _helper.Call("hit", boss, 1).AsInt32() == 9);
        Check("derived.override", boss.Call("describe").AsString() == "boss big phase 2");
        Check("derived.script_facts", Same(_helper.Call("script_facts", BossPath).AsString(),
            "CSharpScript base=res://tests/scripts/ScriptEnemy.cs type=CharacterBody3D tool=false can=true signal=true default=10", out string what), what);
        Check("derived.rpc", Same(_helper.Call("rpc_names", boss).AsString(), "[&\"roar\", &\"shout\"] channel=2 local=true", out what), what);
        Check("derived.properties", Same(_helper.Call("describe", boss).AsString(), EnemyProperties + "\nphase:2:0::4102", out what), what);
    }

    /// <summary>Two attachments Godot is told to refuse; each prints an error.</summary>
    private void Refused()
    {
        // An object of a C# class has its C# object already.
        var typed = GetNode<ScriptEnemy>("Typed");
        typed.Health = 31;
        _helper.Call("attach", typed, BossPath);
        Check("refused.object_of_a_csharp_class", _helper.Call("script_path", typed).AsString() == "" && IsInstanceValid(typed) && typed.Health == 31 &&
            ReferenceEquals(GetNode("Typed"), typed));
        // A script is for objects of the class its C# class derives from.
        Node justNode = GetNode("JustNode");
        _helper.Call("attach", justNode, EnemyPath);
        Check("refused.other_class", _helper.Call("script_path", justNode).AsString() == "" && IsInstanceValid(justNode) && justNode.Name == "JustNode");
    }

    private void Resources()
    {
        var plain = new Resource();
        ulong id = plain.GetInstanceId();
        plain.SetScript(GD.Load(NotePath));
        var note = InstanceFromId(id) as ScriptNote;
        Check("resource.attach", note != null && !IsInstanceValid(plain) && note.GetClass() == "Resource");
        if (note == null)
        {
            return;
        }
        note.Text = "hello";
        note.Pages = 3;
        Check("resource.method", note.Call("summary").AsString() == "hello (3)");
        Error saved = ResourceSaver.Save(note, NoteFile);
        string text = FileAccess.GetFileAsString(NoteFile);
        // The file names the class of the engine and the script, as for a resource with a GDScript.
        Check("resource.saved_with_its_script", saved == Error.Ok && text.Contains("[gd_resource type=\"Resource\"") && text.Contains("path=\"" + NotePath + "\"") &&
            text.Contains("script = ExtResource(") && text.Contains("text = \"hello\"") && text.Contains("pages = 3"));
        var loaded = ResourceLoader.Load(NoteFile, "", ResourceLoader.CacheMode.Ignore) as ScriptNote;
        Check("resource.loaded", loaded != null && !ReferenceEquals(loaded, note) && loaded.Text == "hello" && loaded.Pages == 3 && loaded.GetClass() == "Resource");
        DirAccess.RemoveAbsolute(NoteFile);
    }

    private void Dynamic()
    {
        var dynamic = GetNode("Dynamic") as ScriptDynamic;
        Check("dynamic.attached", dynamic != null);
        if (dynamic == null)
        {
            return;
        }
        Check("dynamic.get_set_revert", Same(_helper.Call("dynamic", dynamic).AsString(), "5 9 3 true 42", out string what), what);
        Check("dynamic.property_list", Same(_helper.Call("describe", dynamic).AsString(), "fixed:2:0::268439558\ndyn_a:2:0::6\ndyn_b:2:0::6", out what), what);
    }

    private void Instances()
    {
        var scene = GD.Load<PackedScene>("res://tests/scripts/script_enemy.tscn");
        var first = scene.Instantiate() as ScriptEnemy;
        ScriptEnemy? second = scene.Instantiate<ScriptEnemy>();
        Check("instances.two_objects", first != null && second != null && !ReferenceEquals(first, second) && first.Health == 3 && second.Health == 3);
        if (first == null || second == null)
        {
            return;
        }
        first.Health = 100;
        Check("instances.own_state", second.Health == 3 && first.ReadyCalls == 0);
        AddChild(first);
        Check("instances.ready_in_the_tree", first.ReadyCalls == 1 && second.ReadyCalls == 0);
        second.Free();
        Check("instances.free", !IsInstanceValid(second) && IsInstanceValid(first) && Throws(() => second.GetName(), "freed"));
        _instance = first;
        ExportedFiles();
    }

    /// <summary>
    /// An exported game has the path of a script and not its text, and nothing of a .cs file
    /// that is no script. In the project the files are simply there.
    /// </summary>
    private void ExportedFiles()
    {
        const string script = "res://tests/scripts/ScriptEnemy.cs";
        const string plain = "res://tests/classes/ClassKinds.cs";
        bool exported = OS.HasFeature("template");
        Check("export.script_is_found_by_its_path", ResourceLoader.Exists(script) && GD.Load<Script>(script) is CSharpScript found && found.CanInstantiate());
        Check("export.no_source_text", !exported || (FileAccess.GetFileAsString(script).Trim().Length == 0 && !FileAccess.FileExists(plain)));
    }

    private static bool Throws(Action action, string inMessage)
    {
        try
        {
            action();
            return false;
        }
        catch (ObjectDisposedException exception)
        {
            return exception.Message.Contains(inMessage);
        }
    }

    private const string EnemyProperties =
        "health:2:0::4102\n" +
        "title:4:0::4102\n" +
        "speed:3:1:0,10,0.5:4102\n" +
        "Loot:0:0::64\n" +
        "drop:24:17:Resource:4102\n" +
        "coins:28:23:2::4102";

    private static bool Same(string actual, string expected, out string what)
    {
        string[] actualLines = actual.Trim().Split('\n');
        string[] expectedLines = expected.Trim().Split('\n');
        for (int i = 0; i < actualLines.Length || i < expectedLines.Length; i++)
        {
            string a = i < actualLines.Length ? actualLines[i] : "<nothing>";
            string e = i < expectedLines.Length ? expectedLines[i] : "<nothing>";
            if (a != e)
            {
                what = "line " + (i + 1).ToString() + " is '" + a + "', expected '" + e + "'";
                return false;
            }
        }
        what = "";
        return true;
    }
}
