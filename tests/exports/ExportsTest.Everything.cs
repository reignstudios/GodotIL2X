using Godot;
using Godot.Collections;

// The second half of the exports test: members of every kind, what Godot is told
// about them (asked through GDScript), and what a scene and a resource file keep.
public partial class ExportsTest
{
    // One line for each property: name|type|hint|hint string|usage|class name.
    // The hints are those GDScript gives its own exported variables of the same types.
    private const string Everything =
        "small|2|0||6|\n" +
        "big|2|0||6|\n" +
        "ratio|3|1|0,1,0.01|6|\n" +
        "precise|3|0||6|\n" +
        "flag|1|0||6|\n" +
        "text|4|0||6|\n" +
        "notes|4|18||6|\n" +
        "picture|4|13|*.png|6|\n" +
        "tag|21|0||6|\n" +
        "path|22|0||6|\n" +
        "v2|5|0||6|\n" +
        "v2_i|6|0||6|\n" +
        "r2|7|0||6|\n" +
        "r2_i|8|0||6|\n" +
        "v3|9|0||6|\n" +
        "v3_i|10|0||6|\n" +
        "t2_d|11|0||6|\n" +
        "v4|12|0||6|\n" +
        "v4_i|13|0||6|\n" +
        "plane|14|0||6|\n" +
        "quat|15|0||6|\n" +
        "box|16|0||6|\n" +
        "basis|17|0||6|\n" +
        "t3_d|18|0||6|\n" +
        "projection|19|0||6|\n" +
        "color|20|0||6|\n" +
        "opaque|20|21||6|\n" +
        "rid|23|0||6|\n" +
        "current_state|2|2|Idle:0,Running:1,When Paused:5|6|\n" +
        "affinity|2|6|Fire:1,Water:2,Earth:4|6|\n" +
        "mode|2|2|Inherit:0,Pausable:1,When Paused:2,Always:3,Disabled:4|6|\n" +
        "side|2|2|Left,Right|6|\n" +
        "layers|2|11||6|\n" +
        "any_node|24|34|Node|6|Node\n" +
        "spatial|24|34|Node3D|6|Node3D\n" +
        "sample|24|34|ExportSample|6|ExportSample\n" +
        "any_resource|24|17|Resource|6|Resource\n" +
        "texture|24|17|Texture2D|6|Texture2D\n" +
        "data|24|17|ExportData|6|ExportData\n" +
        "any_array|28|0||6|\n" +
        "numbers|28|23|2:|6|\n" +
        "words|28|23|4:|6|\n" +
        "levels|28|23|3/1:0,10,0.5|6|\n" +
        "places|28|23|9:|6|\n" +
        "states|28|23|2/2:Idle:0,Running:1,When Paused:5|6|\n" +
        "nodes|28|23|24/34:Node|6|\n" +
        "datas|28|23|24/17:ExportData|6|\n" +
        "rows|28|23|28:2:|6|\n" +
        "any_dictionary|27|0||6|\n" +
        "prices|27|23|4:;2:|6|\n" +
        "named|27|23|21:;24/17:ExportData|6|\n" +
        "bytes|29|23|2:|6|\n" +
        "ints|30|23|2:|6|\n" +
        "longs|31|23|2:|6|\n" +
        "floats|32|23|3:|6|\n" +
        "doubles|33|23|3:|6|\n" +
        "names|34|23|4:|6|\n" +
        "points2|35|23|5:|6|\n" +
        "points|36|23|9:|6|\n" +
        "colors|37|23|20:|6|\n" +
        "points4|38|23|12:|6|\n" +
        "action|25|0||6|\n" +
        "anything|0|0||131078|\n" +
        "stored|2|0||2|\n" +
        "shown|2|0||4|\n" +
        "for_scripts|2|0||0|\n" +
        "Engine|0|0|engine_|64|\n" +
        "engine_power|3|0||6|\n" +
        "Fine|0|0||256|\n" +
        "engine_idle|3|0||6|\n" +
        "Wheels|0|0||64|\n" +
        "wheel_count|2|0||6|\n" +
        "Extras|0|0||128|\n" +
        "car_horn|1|0||6|\n";

    private const string Data =
        "title|4|0||6|\n" +
        "amount|2|0||6|\n" +
        "level|2|2|Low:0,Medium:1,High:2|6|\n" +
        "tint|20|0||6|\n" +
        "next|24|17|ExportData|6|ExportData\n" +
        "parts|28|23|24/17:ExportData|6|\n" +
        "curve|32|23|3:|6|\n";

    private const string ToolButton = "press_button|25|39|Press me,Reload|4|\n";

    private const string UserFile = "user://godot_il2x_exports_test.tres";

    private void RunEverything()
    {
        Node observer = GetNode("Observer");
        Check("everything.property_list", Same(observer.Call("describe", "ExportEverything").AsString(), Everything, out string what), what);
        Check("resource.property_list", Same(observer.Call("describe", "ExportData").AsString(), Data, out what), what);
        Check("tool_button.property_list", Same(observer.Call("describe", "ExportToolSample").AsString(), ToolButton, out what), what);

        var node = new ExportEverything();
        AddChild(node);
        string listed = observer.Call("names_listed_by", node, "ExportEverything").AsString();
        Check("everything.listed_in_the_order_of_the_class", listed.StartsWith("small big ratio precise flag text ") && listed.EndsWith(" Engine engine_power Fine engine_idle Wheels wheel_count Extras car_horn"), listed);

        // The default values: Godot reads them from an instance it makes for that purpose.
        Check("default.number", observer.Call("default_of", "ExportEverything", "small").AsInt32() == 1 && observer.Call("default_of", "ExportEverything", "ratio").AsSingle() == 0.25f);
        Check("default.vector3", observer.Call("default_of", "ExportEverything", "v3").AsVector3() == new Vector3(1f, 2f, 3f));
        Check("default.enums", observer.Call("default_of", "ExportEverything", "current_state").AsInt32() == 0 && observer.Call("default_of", "ExportEverything", "affinity").AsInt32() == 2 && observer.Call("default_of", "ExportEverything", "mode").AsInt32() == 3);
        Check("default.object_is_null", observer.Call("default_of", "ExportEverything", "data").AsGodotObject() == null);
        Variant defaultNumbers = observer.Call("default_of", "ExportEverything", "numbers");
        Check("default.typed_array", defaultNumbers.VariantType == Variant.Type.Array && defaultNumbers.AsGodotArray()!.IsTyped && defaultNumbers.AsGodotArray()!.Count == 0);
        Check("default.of_a_field", observer.Call("default_of", "ExportEverything", "wheel_count").AsInt32() == 4);

        // A script writes a value of every kind and reads it back.
        var other = new Node3D();
        AddChild(other);
        var data = new ExportData();
        string read = observer.Call("write_everything", node, other, data).AsString();
        Check("script.reads_back", read == "5 ; 1099511627776 ; 0.5 ; from GDScript ; (1.0, 0.0, 0.0, 1.0) ; 5 ; 3 ; true ; true ; [1, \"two\"] ; [4, 5, 6] ; true ; 1 ; { \"a\": 1 } ; { \"tea\": 2 } ; [1, 2, 3] ; [\"x\", \"y\"] ; [(1.0, 2.0, 3.0)] ; 77 ; (3, 4)", read);
        Check("script.numbers_and_text", node.Small == 5 && node.Big == 1L << 40 && node.Ratio == 0.5f && node.Text == "from GDScript" && node.Color == new Color(1f, 0f, 0f, 1f));
        Check("script.enums", node.CurrentState == ExportEverything.State.WhenPaused && node.Affinity == (ExportEverything.Elements.Fire | ExportEverything.Elements.Water));
        Check("script.objects", ReferenceEquals(node.AnyNode, other) && ReferenceEquals(node.Data, data));
        Check("script.collections", node.AnyArray.Count == 2 && node.Numbers.Count == 3 && node.Numbers[2] == 6 && node.Nodes.Count == 1 && ReferenceEquals(node.Nodes[0], other) && node.AnyDictionary["a"].AsInt32() == 1 && node.Prices["tea"] == 2);
        Check("script.packed_arrays", node.Bytes.Length == 3 && node.Bytes[2] == 3 && node.Names.Length == 2 && node.Names[1] == "y" && node.Points.Length == 1 && node.Points[0] == new Vector3(1f, 2f, 3f));
        Check("script.callable_and_variant", node.Action.Call().AsInt32() == 77 && node.Anything.VariantType == Variant.Type.Vector2I && node.Anything.AsVector2I() == new Vector2I(3, 4));
        Check("script.wrong_type_is_refused", observer.Call("write_wrong_type", node).AsBool() && node.Small == 5);
        node.Set("car_horn", true);
        node.Set("for_scripts", 55);
        Check("name_given_by_the_attribute", node.Horn && node.Get("car_horn").AsBool());
        Check("usage_none_is_still_a_property", node.ForScripts == 55 && node.Get("for_scripts").AsInt32() == 55);
        Check("category_has_no_value", node.Get("Extras").VariantType == Variant.Type.Nil);
        node.Free();
        other.Free();

        Guard(SceneRoundTrip);
        Guard(ResourceRoundTrip);

        var tool = new ExportToolSample();
        Variant button = tool.Get("press_button");
        Check("tool_button.is_a_callable", button.VariantType == Variant.Type.Callable);
        button.AsCallable().Call();
        Check("tool_button.runs_the_method", tool.Pressed == 1);
        tool.Free();
    }

    /// <summary>A scene packed from nodes keeps what differs from the defaults, and gives it back.</summary>
    private void SceneRoundTrip()
    {
        var root = new ExportEverything();
        root.Name = "Root";
        var child = new Node3D();
        child.Name = "Child";
        root.AddChild(child);
        child.Owner = root;

        root.Small = 9;
        root.Text = "packed";
        root.CurrentState = ExportEverything.State.Running;
        root.Spatial = child;
        root.Nodes = new Array<Node> { child };
        root.Numbers = new Array<int> { 1, 2 };
        root.Data = new ExportData { Amount = 5 };
        root.Prices["a"] = 1;
        root.Points = new[] { new Vector3(4f, 5f, 6f) };
        root.WheelCount = 6;
        root.Anything = "anything";
        root.Stored = 30;
        root.Shown = 40;
        root.ForScripts = 50;

        var packed = new PackedScene();
        Check("scene.packed", packed.Pack(root) == Error.Ok);
        SceneState state = packed.GetState();
        var stored = new System.Collections.Generic.List<string>();
        for (int i = 0; i < state.GetNodePropertyCount(0); i++)
        {
            stored.Add(state.GetNodePropertyName(0, i).ToString());
        }
        stored.Sort(string.CompareOrdinal);
        string names = string.Join(" ", stored);
        // Not stored: what has its default value, what is only shown ("shown") and what is for scripts only.
        Check("scene.stores_only_what_differs", names == "anything current_state data nodes numbers points prices small spatial stored text wheel_count", names);

        var copy = (ExportEverything)packed.Instantiate();
        Check("scene.values", copy.Small == 9 && copy.Text == "packed" && copy.CurrentState == ExportEverything.State.Running && copy.WheelCount == 6 && copy.Stored == 30 && copy.Anything.AsString() == "anything");
        Check("scene.defaults", copy.Big == 2 && copy.Ratio == 0.25f && copy.V3 == new Vector3(1f, 2f, 3f) && copy.Shown == 4 && copy.ForScripts == 5 && copy.EnginePower == 100f);
        Check("scene.collections", copy.Numbers.Count == 2 && copy.Numbers[1] == 2 && copy.Prices["a"] == 1 && copy.Points.Length == 1 && copy.Points[0] == new Vector3(4f, 5f, 6f));
        Check("scene.resource", copy.Data != null && copy.Data.Amount == 5);
        Node copiedChild = copy.GetNode("Child");
        Check("scene.node_is_the_one_of_the_copy", ReferenceEquals(copy.Spatial, copiedChild) && !ReferenceEquals(copiedChild, child));
        Check("scene.array_of_nodes", copy.Nodes.Count == 1 && ReferenceEquals(copy.Nodes[0], copiedChild));
        copy.Free();
        root.Free();
    }

    /// <summary>A resource written in C# is saved as text, loaded again, and loaded from a file of the project.</summary>
    private void ResourceRoundTrip()
    {
        var data = new ExportData { Title = "saved", Level = ExportData.Quality.High, Curve = new[] { 0f, 1f } };
        data.Next = new ExportData { Amount = 7 };
        data.Parts.Add(data.Next);

        Error saved = ResourceSaver.Save(data, UserFile);
        string text = saved == Error.Ok ? FileAccess.GetFileAsString(UserFile) : "";
        Check("resource.saved_as_text", saved == Error.Ok && text.Contains("[gd_resource type=\"ExportData\"") && text.Contains("title = \"saved\"") && text.Contains("level = 2") && text.Contains("amount = 7"), text);
        Check("resource.defaults_are_not_saved", saved == Error.Ok && !text.Contains("amount = 1") && !text.Contains("tint") && !text.Contains("untitled"), text);

        Resource? loaded = ResourceLoader.Load(UserFile, "", ResourceLoader.CacheMode.Ignore);
        Check("resource.loaded_again", loaded is ExportData again && !ReferenceEquals(again, data) && again.Title == "saved" && again.Amount == 1 && again.Level == ExportData.Quality.High &&
            again.Next != null && again.Next.Amount == 7 && again.Parts.Count == 1 && ReferenceEquals(again.Parts[0], again.Next) && again.Curve.Length == 2 && again.Curve[1] == 1f);
        DirAccess.RemoveAbsolute(UserFile);
        Check("resource.file_removed", !FileAccess.FileExists(UserFile));

        var fromProject = GD.Load<ExportData>("res://tests/exports/export_data.tres");
        Check("resource.loaded_from_the_project", fromProject != null && fromProject.Title == "from a file" && fromProject.Amount == 12 && fromProject.Tint == new Color(1f, 0.5f, 0f, 1f) &&
            fromProject.Next != null && fromProject.Next.Title == "a part" && fromProject.Next.Level == ExportData.Quality.High &&
            fromProject.Parts.Count == 1 && ReferenceEquals(fromProject.Parts[0], fromProject.Next) && fromProject.Curve.Length == 3 && fromProject.Curve[1] == 0.5f);
    }

    /// <summary>Compares line by line and names the first line that differs.</summary>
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
