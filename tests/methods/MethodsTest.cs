using System;
using Godot;
using Godot.Collections;

/// <summary>
/// The methods, constants and enums a C# class gives to Godot with [Export], and [Rpc]:
/// what Godot is told about them, calls with typed values and by name, default values,
/// static methods, methods as the target of a signal and of a deferred call.
/// The other side is a node with a GDScript, tests/methods/methods_helper.gd.
/// </summary>
public partial class MethodsTest : TestCase
{
    private Node _helper = null!;
    private MethodsSample _sample = null!;
    private MethodsChild _child = null!;
    private Node _other = null!;
    private int _frame;

    protected override string Area => "methods";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _helper = GetNode("Helper");
        _sample = GetNode<MethodsSample>("Sample");
        _child = GetNode<MethodsChild>("Child");
        _other = GetNode("Other");
        Guard(Registered);
        Guard(Constants);
        Guard(Calls);
        Guard(FromCSharp);
        Guard(Signals);
        Guard(Rpcs);
        _helper.Call("call_later", _sample);
        Check("deferred.not_called_yet", _sample.Calls == 1110);
    }

    public override void _Process(double delta)
    {
        if (Finished)
        {
            return;
        }
        _frame++;
        if (_frame == 2)
        {
            Check("deferred.called_twice", _sample.Calls == 1112);
            Finish();
        }
    }

    private void Registered()
    {
        Check("method_list", Same(_helper.Call("describe_methods", "MethodsSample").AsString(), SampleMethods, out string what), what);
        Check("method_list.reference_counted_class", Same(_helper.Call("describe_methods", "MethodsData").AsString(), DataMethods, out what), what);
        Check("method_list.derived_class", Same(_helper.Call("describe_methods", "MethodsChild").AsString(), ChildMethods, out what), what);
        Check("names.methods", MethodsSample.MethodName.Add == "add" && MethodsSample.MethodName.WithAnotherName == "other_name" && MethodsSample.MethodName.TakeHit == "take_hit");
        Check("names.properties", MethodsSample.PropertyName.CurrentState == "current_state");
        Check("names.derived_class", MethodsChild.MethodName.ChildOnly == "child_only" && MethodsChild.MethodName.Add == "add" && MethodsChild.PropertyName.Affinity == "affinity");
    }

    private void Constants()
    {
        Check("constant_list", Same(_helper.Call("describe_constants", "MethodsSample").AsString(), SampleConstants, out string what), what);
        Check("constant_list.derived_class", Same(_helper.Call("describe_constants", "MethodsChild").AsString(), "CHILD_LIMIT=9 ", out what), what);
        string seen = _helper.Call("constants").AsString();
        Check("constants.by_name_in_a_script", seen == "120 1099511627776 42 5 1 4 9 120", seen);
        Check("constants.unmarked_are_not_given", !ClassDB.ClassHasIntegerConstant("MethodsSample", "NOT_EXPORTED") && !ClassDB.ClassHasEnum("MethodsSample", "Hidden"));
        string properties = GetNode("Helper").Call("describe_properties", "MethodsSample").AsString();
        Check("enum_property.names_its_enum", Same(properties, SampleProperties, out what), what);
    }

    private void Calls()
    {
        string typed = _helper.Call("typed_calls", _sample, _other).AsString();
        Check("typed_calls", Same(typed.Replace(" ; ", "\n"), TypedCalls, out string what), what);
        string dynamic = _helper.Call("dynamic_calls", _sample, _other).AsString();
        Check("calls_by_name", Same(dynamic.Replace(" ; ", "\n"), DynamicCalls, out what), what);
        string inherited = _helper.Call("dynamic_calls", _child, _other).AsString();
        Check("calls_by_name.derived_class", Same(inherited.Replace(" ; ", "\n"), DynamicCalls, out what), what);
        Check("derived_class.own_method", _child.Call("child_only").AsInt32() == 3);

        Variant failed = _helper.Call("call_failing", _sample);
        Check("exception_is_caught", failed.VariantType == Variant.Type.Nil);
    }

    private void FromCSharp()
    {
        Check("csharp.call", _sample.Call(MethodsSample.MethodName.Add, 20, 22).AsInt32() == 42);
        Check("csharp.call_with_defaults", _sample.Call("greet").AsString() == "hello world" && _sample.Call("greet", "you", 2).AsString() == "hello youhello you");
        Check("csharp.callable", new Callable(_sample, MethodsSample.MethodName.Greet).Call("there").AsString() == "hello there");
        Check("csharp.has_method", _sample.HasMethod("add") && _sample.HasMethod("secret") && !_sample.HasMethod("not_given"));
        Check("csharp.static", ClassDB.ClassCallStatic("MethodsSample", "twice", 8).AsInt32() == 16);

        var made = _sample.Call("make_counted").As<RefCounted>();
        Check("csharp.result_holds_one_reference", made != null && made.GetReferenceCount() == 1);
        var data = _sample.Call("make_data", 5).As<MethodsData>();
        Check("csharp.result_is_the_csharp_object", data != null && data.Amount == 5 && data.GetReferenceCount() == 1 && data.Call("triple").AsInt32() == 15);
        Check("csharp.object_argument", _sample.Call("read_data", data!).AsInt32() == 5 && data!.GetReferenceCount() == 1);
        Check("csharp.same_node_back", ReferenceEquals(_sample.Call("echo", _other).AsGodotObject(), _other));
    }

    private void Signals()
    {
        var button = new Button();
        button.ToggleMode = true;
        AddChild(button);
        button.Connect(BaseButton.SignalName.Pressed, new Callable(_sample, MethodsSample.MethodName.Touch));
        _helper.Call("connect_button", button, _sample);
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Check("signal.calls_methods", _sample.Calls == 11, _sample.Calls.ToString());
        button.EmitSignal(BaseButton.SignalName.Toggled, true);
        button.EmitSignal(BaseButton.SignalName.Toggled, false);
        Check("signal.passes_arguments", _sample.Calls == 1111, _sample.Calls.ToString());
        Check("signal.is_connected", button.IsConnected(BaseButton.SignalName.Pressed, new Callable(_sample, "on_pressed")));
        button.Free();
        _sample.Calls = 1110;
    }

    private void Rpcs()
    {
        Dictionary config = _helper.Call("rpc_config_of", _sample).AsGodotDictionary()!;
        Check("rpc.methods", config.Count == 3 && config.ContainsKey("take_hit") && config.ContainsKey("sync") && config.ContainsKey("say"), config.ToString());
        Dictionary hit = config["take_hit"].AsGodotDictionary()!;
        Check("rpc.options", hit["rpc_mode"].AsInt32() == (int)MultiplayerApi.RpcMode.AnyPeer && hit["call_local"].AsBool() &&
            hit["transfer_mode"].AsInt32() == (int)MultiplayerPeer.TransferModeEnum.Unreliable && hit["channel"].AsInt32() == 2, hit.ToString());
        Dictionary sync = config["sync"].AsGodotDictionary()!;
        Check("rpc.defaults", sync["rpc_mode"].AsInt32() == (int)MultiplayerApi.RpcMode.Authority && !sync["call_local"].AsBool() &&
            sync["transfer_mode"].AsInt32() == (int)MultiplayerPeer.TransferModeEnum.Reliable && sync["channel"].AsInt32() == 0, sync.ToString());
        Check("rpc.method_is_registered", _sample.HasMethod("take_hit") && _sample.HasMethod("sync"));
        Dictionary childConfig = _child.GetNodeRpcConfig().AsGodotDictionary()!;
        Check("rpc.derived_class", childConfig.Count == 4 && childConfig.ContainsKey("child_sync") && childConfig.ContainsKey("take_hit"), childConfig.ToString());
        Check("rpc.made_in_csharp", new MethodsSampleHolder().Count == 3);

        // Without a network the only peer is this one: a call that is also local runs here.
        _sample.Rpc(MethodsSample.MethodName.TakeHit, 4);
        _sample.Rpc(MethodsSample.MethodName.Say, "hi");
        Check("rpc.local_call_runs", _sample.Hits == 4 && _sample.Said == "hi", _sample.Hits.ToString() + " '" + _sample.Said + "'");
    }

    /// <summary>A node made with new in C#, not by Godot, has its [Rpc] methods too.</summary>
    private readonly struct MethodsSampleHolder
    {
        public MethodsSampleHolder()
        {
            var node = new MethodsSample();
            Count = node.GetNodeRpcConfig().AsGodotDictionary()!.Count;
            node.Free();
        }

        public int Count { get; }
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
