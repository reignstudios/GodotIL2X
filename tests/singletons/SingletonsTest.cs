using Godot;

/// <summary>
/// The engine's singletons as static classes (Engine, Input, OS, Time, ...) and
/// Godot's global functions in GD.
/// </summary>
public partial class SingletonsTest : TestCase
{
    protected override string Area => "singletons";

    protected override void Run()
    {
        Node helper = GetNode("Helper");

        // The static class stands for the one instance.
        Check("instance.is_the_same_each_time", ReferenceEquals(Engine.Singleton, Engine.Singleton) && Engine.Singleton.GetClass() == "Engine");
        Check("instance.by_name", ReferenceEquals(Engine.GetSingleton("Input"), Input.Singleton) && Engine.HasSingleton("Time") && !Engine.HasSingleton("NoSuchThing"));
        Check("instance.is_an_object", IsInstanceValid(OS.Singleton) && OS.Singleton.IsClass("Object") && !(((GodotObject)OS.Singleton) is RefCounted));

        // Engine.
        Check("engine.reads", !Engine.IsEditorHint() && Engine.PhysicsTicksPerSecond == helper.Call("physics_ticks").AsInt32() && Engine.GetFramesDrawn() >= 0 && Engine.GetPhysicsFrames() > 0);
        double scale = Engine.TimeScale;
        Engine.TimeScale = 0.5;
        Check("engine.property_written", Engine.TimeScale == 0.5 && Engine.Singleton.TimeScale == 0.5 && Engine.Singleton.Get("time_scale").AsDouble() == 0.5);
        Engine.TimeScale = scale;
        Check("engine.main_loop", Engine.GetMainLoop() is SceneTree tree && ReferenceEquals(tree, GetTree()) && tree.Root.GetChildCount() > 0);

        // OS and Time.
        Check("os.reads", OS.GetName().Length > 0 && OS.GetProcessId() > 0 && OS.GetProcessorCount() > 0 && OS.HasEnvironment("PATH") && OS.GetEnvironment("PATH").Length > 0 && !OS.HasEnvironment("GODOT_IL2X_NO_SUCH_VARIABLE"));
        ulong ticks = Time.GetTicksUsec();
        Check("time.reads", Time.GetTicksMsec() >= ticks / 1000 && Time.GetUnixTimeFromSystem() > 1700000000.0 && Time.GetDateStringFromSystem().Length == 10);
        Check("time.enum_of_the_static_class", (long)Time.Month.January == 1 && (long)Time.Weekday.Saturday == 6);

        // The settings of the project.
        Check("project_settings", ProjectSettings.GetSetting("application/config/name").AsString() == "GodotIL2X" && ProjectSettings.HasSetting("application/run/main_scene") && !ProjectSettings.HasSetting("no/such/setting") && ProjectSettings.GetSetting("no/such/setting", 5).AsInt32() == 5);

        // Input and its map.
        StringName action = "singletons_test_action";
        InputMap.AddAction(action);
        Check("input_map.add", InputMap.HasAction(action) && InputMap.HasAction("ui_cancel") && !InputMap.HasAction("no_such_action"));
        Check("input.not_pressed", !Input.IsActionPressed(action) && Input.GetActionStrength(action) == 0f);
        Input.ActionPress(action, 0.75f);
        Check("input.pressed", Input.IsActionPressed(action) && Input.GetActionStrength(action) == 0.75f && Input.GetAxis("ui_left", action) == 0.75f);
        Input.ActionRelease(action);
        Check("input.released", !Input.IsActionPressed(action));
        InputMap.EraseAction(action);
        Check("input_map.erase", !InputMap.HasAction(action));
        Check("input.enum_and_property", Input.MouseMode == Input.MouseModeEnum.Visible && (long)Input.MouseModeEnum.Captured == 2);

        // ClassDB and the loader.
        Check("class_db", ClassDB.ClassExists("Node3D") && !ClassDB.ClassExists("NoSuchClass") && ClassDB.IsParentClass("Node3D", "Node") && (string)ClassDB.GetParentClass("Node3D") == "Node" && ClassDB.CanInstantiate("Node") && ClassDB.ClassExists("SingletonsTest"));
        Variant made = ClassDB.Instantiate("Node3D");
        Check("class_db.instantiate", made.AsGodotObject() is Node3D node && FreeNow(node));
        Check("resource_loader", ResourceLoader.Exists("res://main.tscn") && ResourceLoader.Load("res://main.tscn") is PackedScene);

        // A server: ids of things that are no objects.
        Rid body = PhysicsServer3D.BodyCreate();
        Check("server.rid", body.IsValid && body.Id != 0);
        PhysicsServer3D.BodySetMode(body, PhysicsServer3D.BodyMode.Static);
        Check("server.call_with_rid", PhysicsServer3D.BodyGetMode(body) == PhysicsServer3D.BodyMode.Static);
        PhysicsServer3D.FreeRid(body);

        // Global functions.
        GD.Seed(1234);
        long first = GD.Randi();
        Check("gd.seed_and_randi", first == helper.Call("first_random_after_seed", 1234).AsInt64());
        GD.Randomize();
        bool inRange = true;
        for (int i = 0; i < 100; i++)
        {
            double f = GD.Randf();
            long n = GD.RandRange(-2, 3);
            double r = GD.RandRange(1.5, 2.5);
            inRange &= f >= 0.0 && f <= 1.0 && n >= -2 && n <= 3 && r >= 1.5 && r <= 2.5;
        }
        Check("gd.random_ranges", inRange);
        Check("gd.str", GD.Str(1, "a", 2.5, new Vector2(1f, 2f), true) == "1a2.5(1.0, 2.0)true" && GD.Str() == "");
        Check("gd.var_to_str", GD.VarToStr(new Vector2(1f, 2f)) == helper.Call("text_of", new Vector2(1f, 2f)).AsString() && GD.VarToStr("a") == "\"a\"" && GD.VarToStr(5) == "5");
        Check("gd.str_to_var", GD.StrToVar("Vector3(1, 2, 3)").AsVector3() == new Vector3(1f, 2f, 3f) && GD.StrToVar("12").VariantType == Variant.Type.Int);
        Check("gd.hash", GD.Hash("abc") == helper.Call("hash_of", "abc").AsInt64() && GD.Hash(5) == helper.Call("hash_of", 5).AsInt64() && GD.Hash("abc") != GD.Hash("abd"));
        Check("gd.type_names", GD.TypeString((long)Variant.Type.Int) == "int" && GD.TypeString((long)Variant.Type.Vector3) == "Vector3" && GD.ErrorString((long)Error.Failed) == "Failed" && GD.ErrorString((long)Error.Ok) == "OK");
        Check("gd.type_convert", GD.TypeConvert("5", (long)Variant.Type.Int) == (Variant)5 && GD.TypeConvert(2.75, (long)Variant.Type.String).AsString() == "2.75");
        Check("gd.is_same", GD.IsSame(5, 5) && !GD.IsSame(5, 5.0) && GD.IsSame(helper, helper) && !GD.IsSame(helper, this));
        ulong id = helper.GetInstanceId();
        Check("gd.instances", GD.IsInstanceIdValid((long)id) && ReferenceEquals(GD.InstanceFromId((long)id), helper) && GD.IsInstanceValid(helper) && !GD.IsInstanceValid(5) && !GD.IsInstanceIdValid(1));
        Check("gd.rid", GD.RidFromInt64(77).Id == 77 && GD.RidAllocateId() != GD.RidAllocateId());
        Variant weak = GD.WeakRef(helper);
        Check("gd.weak_ref", weak.AsGodotObject() is WeakRef reference && ReferenceEquals(reference.GetRef().AsGodotObject(), helper));

        // The printing functions write to the output; that they return is the check.
        GD.PrintRich("[b]singletons test[/b]: ", 1);
        GD.PrintT("tab", 1, 2.5);
        GD.PrintS("space", 1, 2.5);
        GD.PrintRaw("raw", 1, "\n");
        GD.PrintVerbose("only with --verbose");
        GD.Print("print ", 1, " ", new Vector2(1f, 2f));
        Check("gd.print_functions_return", true);
    }

    private static bool FreeNow(Node node)
    {
        node.Free();
        return true;
    }
}
