using System;
using Godot;
using Array = Godot.Collections.Array;
using Dictionary = Godot.Collections.Dictionary;

/// <summary>
/// <see cref="Callable"/> both ways: C# calls a callable of Godot, and Godot calls a
/// C# method or lambda, with typed arguments and results; that a delegate comes back
/// as itself, is let go when Godot frees the callable, and that an exception inside
/// one is caught. Then the methods with any number of arguments (Call, CallDeferred,
/// EmitSignal, Rpc, CallGroup).
/// The other side is a node with a GDScript, tests/callables/callables_helper.gd.
/// </summary>
public partial class CallablesTest : TestCase
{
    private Node _helper = null!;
    private int _heldAtStart;
    private int _frame;
    private int _deferredHits;
    private bool _tweened;

    protected override string Area => "callables";

    protected override bool FinishesInReady => false;

    /// <summary>Set and called by GDScript.</summary>
    [Export]
    public Callable Handler { get; set; }

    protected override void Run()
    {
        _helper = GetNode("Helper");
        _heldAtStart = Callable.DelegatesHeldByGodot;
        Guard(CallGodot);
        Guard(GodotCallsCSharp);
        Guard(Arguments);
        Guard(Identity);
        Guard(Release);
        Guard(Exceptions);
        Guard(ConnectAndEmit);
        Guard(FreedListener);
        Guard(ManyArguments);
        Guard(Exported);
        Guard(Deferred);
    }

    private Array Log => _helper.Get("log").AsGodotArray()!;

    // ---- C# calls Godot ----

    private void CallGodot()
    {
        var add = new Callable(_helper, "add");
        Check("godot.method", add.Call(1, 2).AsInt32() == 3 && add.Call("a", "b").AsString() == "ab");
        Check("godot.method_parts", add.Target == _helper && add.Method == new StringName("add") && add.Delegate == null);
        Check("godot.method_kind", add.IsStandard && !add.IsCustom && !add.IsNull && add.IsValid() && add.GetArgumentCount() == 2 && add.GetObjectId() == _helper.GetInstanceId());
        Check("godot.default_is_null", default(Callable).IsNull && !default(Callable).IsValid() && default(Callable).Call().VariantType == Variant.Type.Nil);
        Check("godot.missing_method_is_invalid", !new Callable(_helper, "no_such_method").IsValid());

        Callable method = _helper.Call("make_method").AsCallable();
        Check("godot.method_from_gdscript", method.Target == _helper && method.Method == new StringName("add") && method == add && method.Call(2, 3).AsInt32() == 5);

        Callable lambda = _helper.Call("make_lambda").AsCallable();
        Check("godot.lambda_from_gdscript", lambda.Call(21).AsInt32() == 42 && lambda.IsCustom && !lambda.IsNull && lambda.Target == null && lambda.Delegate == null);
        Check("godot.lambda_goes_back", _helper.Call("call1", lambda, 4).AsInt32() == 8);
        Callable sameLambda = lambda;
        Check("godot.lambda_equals_itself", lambda == sameLambda && lambda != add);

        Callable bound = _helper.Call("make_bound").AsCallable();
        Check("godot.bound_from_gdscript", bound.Call(1).AsInt32() == 11 && bound.GetBoundArgumentsCount() == 1 && bound.GetBoundArguments()[0].AsInt32() == 10);

        Check("godot.null_from_gdscript", _helper.Call("make_null").AsCallable().IsNull && _helper.Call("make_null").VariantType == Variant.Type.Callable);

        Check("godot.callv", add.Callv(new Array(new Variant[] { 4, 5 })).AsInt32() == 9);
        Check("godot.bind", add.Bind(100).Call(1).AsInt32() == 101 && add.Bind(1, 2).Call().AsInt32() == 3);
        Check("godot.unbind", add.Unbind(1).Call(1, 2, 99).AsInt32() == 3);
        Check("godot.to_string", add.ToString() == _helper.Call("text", add).AsString() && add.ToString().Contains("add"));
        Check("godot.variant", ((Variant)add).VariantType == Variant.Type.Callable && ((Variant)add).As<Callable>() == add && Variant.From(add).AsCallable() == add);
    }

    // ---- Godot calls C# ----

    private static long Twice(long value) => value * 2;

    private void GodotCallsCSharp()
    {
        int hits = 0;
        Callable action = Callable.From(() => { hits++; });
        Variant nothing = _helper.Call("call0", action);
        Check("csharp.action", hits == 1 && nothing.VariantType == Variant.Type.Nil);
        Check("csharp.function", _helper.Call("call2", Callable.From<long, long, long>((a, b) => a * b), 6, 7).AsInt64() == 42);
        Check("csharp.method_group", _helper.Call("call1", Callable.From<long, long>(Twice), 21).AsInt64() == 42);
        Check("csharp.callv", _helper.Call("call_with", Callable.From<string, string, string, string>((a, b, c) => a + b + c), new Array(new Variant[] { "x", "y", "z" })).AsString() == "xyz");
        Check("csharp.kind", _helper.Call("describe", Callable.From<long, long, long>((a, b) => a + b)).AsString() == "true/true/false/2");

        // Godot converts as it does for a method: a float for an integer parameter.
        Check("csharp.argument_is_converted", _helper.Call("call1", Callable.From<long, long>(Twice), 2.0).AsInt64() == 4);

        // Called from C#, a delegate is called directly.
        Callable direct = Callable.From<long, long>(Twice);
        Check("csharp.call_from_csharp", direct.Call(5).AsInt64() == 10 && direct.IsCustom && !direct.IsNull && direct.IsValid() && direct.GetArgumentCount() == 1);
        Check("csharp.wrong_count_throws", Throws<ArgumentException>(() => direct.Call()) && Throws<ArgumentException>(() => direct.Call(1, 2)));
        Check("csharp.bind", direct.Bind(8).Call().AsInt64() == 16);
        Check("csharp.nine_arguments", _helper.Call("call_with",
            Callable.From<long, long, long, long, long, long, long, long, long, long>((a, b, c, d, e, f, g, h, i) => a + b + c + d + e + f + g + h + i),
            new Array(new Variant[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })).AsInt64() == 45);
    }

    private void Arguments()
    {
        // One typed parameter of each kind, there and back.
        Check("argument.bool", Echo(Callable.From<bool, bool>(v => v), true).AsBool());
        Check("argument.int", Echo(Callable.From<int, int>(v => v), -5).AsInt32() == -5);
        Check("argument.float", Echo(Callable.From<float, float>(v => v), 1.5f).AsSingle() == 1.5f);
        Check("argument.double", Echo(Callable.From<double, double>(v => v), 0.1).AsDouble() == 0.1);
        Check("argument.string", Echo(Callable.From<string, string>(v => v), "héllo").AsString() == "héllo");
        Check("argument.string_name", Echo(Callable.From<StringName, StringName>(v => v), new StringName("n")).AsStringName() == new StringName("n"));
        Check("argument.node_path", Echo(Callable.From<NodePath, NodePath>(v => v), new NodePath("A/B")).AsNodePath() == new NodePath("A/B"));
        Check("argument.vector2", Echo(Callable.From<Vector2, Vector2>(v => v), new Vector2(1f, 2f)).AsVector2() == new Vector2(1f, 2f));
        Check("argument.vector3i", Echo(Callable.From<Vector3I, Vector3I>(v => v), new Vector3I(1, 2, 3)).AsVector3I() == new Vector3I(1, 2, 3));
        Check("argument.transform3d", Echo(Callable.From<Transform3D, Transform3D>(v => v), Transform3D.Identity).AsTransform3D() == Transform3D.Identity);
        Check("argument.color", Echo(Callable.From<Color, Color>(v => v), Colors.Red).AsColor() == Colors.Red);
        Check("argument.enum", Echo(Callable.From<Error, Error>(v => v), (long)Error.Busy).AsInt64() == (long)Error.Busy);
        Check("argument.object", Echo(Callable.From<Node, Node>(v => v), _helper).AsGodotObject() == _helper);
        Check("argument.null_object", Echo(Callable.From<Node, bool>(v => v == null), default).AsBool());
        Check("argument.variant", Echo(Callable.From<Variant, Variant>(v => v), "any").AsString() == "any");
        Check("argument.array", Echo(Callable.From<Array, int>(v => v.Count), new Array(new Variant[] { 1, 2 })).AsInt32() == 2);
        Check("argument.typed_array", Echo(Callable.From<Godot.Collections.Array<long>, long>(v => v[1]), new Array(new Variant[] { 1, 2 })).AsInt64() == 2);
        Check("argument.dictionary", Echo(Callable.From<Dictionary, Dictionary>(v => v), new Dictionary { { "k", 1 } }).AsGodotDictionary()!["k"].AsInt32() == 1);
        Check("argument.packed", Echo(Callable.From<int[], int>(v => v.Length), new[] { 1, 2, 3 }).AsInt32() == 3);
        Check("argument.packed_result", Echo(Callable.From<long, string[]>(v => new[] { "a", v.ToString() }), 7).AsStringArray()[1] == "7");
        Check("argument.callable", Echo(Callable.From<Callable, Variant>(v => v.Call(20, 22)), new Callable(_helper, "add")).AsInt32() == 42);
    }

    private Variant Echo(Callable callable, Variant value) => _helper.Call("call1", callable, value);

    // ---- A delegate stays itself ----

    private void Identity()
    {
        int hits = 0;
        Action action = () => { hits++; };
        Callable callable = Callable.From(action);
        _helper.Call("keep", callable);
        Callable back = _helper.Get("kept").AsCallable();
        Check("identity.delegate_comes_back", ReferenceEquals(back.Delegate, action) && back == callable);
        back.Call();
        _helper.Call("call_kept_none");
        Check("identity.gdscript_compares_equal", _helper.Call("is_kept", Callable.From(action)).AsBool());
        Action other = () => { hits += 10; };
        Check("identity.gdscript_compares_different", !_helper.Call("is_kept", Callable.From(other)).AsBool());
        _helper.Call("keep", default(Variant));

        // Two delegates of the same method on the same object are equal, as in C#.
        Check("identity.method_groups_are_equal", Callable.From<long, long>(Twice) == Callable.From<long, long>(Twice) && Callable.From(action) != Callable.From(other)
            && Callable.From<long, long>(Twice).GetHashCode() == Callable.From<long, long>(Twice).GetHashCode());
        Check("identity.called_by_both", hits == 2);
    }

    // ---- Godot says when it lets go ----

    private void Release()
    {
        int before = Callable.DelegatesHeldByGodot;
        Callable callable = Callable.From<long, long>(Twice);

        // For the time of a call only.
        _helper.Call("call1", callable, 1);
        Check("release.after_a_call", Callable.DelegatesHeldByGodot == before);

        // As long as GDScript keeps it.
        _helper.Call("keep", callable);
        Check("release.held_while_kept", Callable.DelegatesHeldByGodot == before + 1 && _helper.Call("call_kept", 4).AsInt64() == 8);
        // Reading it back, comparing it and asking about it leave nothing behind.
        Callable back = _helper.Get("kept").AsCallable();
        bool same = back == callable && back.IsValid() && _helper.Call("is_kept", callable).AsBool();
        Check("release.reading_leaves_nothing", same && Callable.DelegatesHeldByGodot == before + 1);
        _helper.Call("keep", default(Variant));
        Check("release.let_go_when_dropped", Callable.DelegatesHeldByGodot == before);

        // A callable with bound arguments holds the delegate until it goes.
        Callable bound = callable.Bind(3);
        Check("release.held_by_bound", Callable.DelegatesHeldByGodot == before + 1);
        Check("release.bound_calls", bound.Call().AsInt64() == 6);
    }

    // ---- An exception does not reach Godot ----

    private void Exceptions()
    {
        Callable throws = Callable.From(() => throw new InvalidOperationException("deliberate, thrown by the test callables.exception_is_caught"));
        Variant result = _helper.Call("call0", throws);
        Check("exception_is_caught", result.VariantType == Variant.Type.Nil);
        Check("exception_from_csharp_call_throws", Throws<InvalidOperationException>(() => throws.Call()));
    }

    // ---- Signals by name, with a Callable ----

    private void ConnectAndEmit()
    {
        long received = 0;
        Action<long> onCustom = value => { received += value; };
        Callable callable = Callable.From(onCustom);
        Check("connect.connect", _helper.Connect("custom", callable) == Error.Ok && _helper.IsConnected("custom", callable) && _helper.IsConnected("custom", Callable.From(onCustom)));
        Check("connect.emit", _helper.EmitSignal("custom", 5) == Error.Ok && received == 5);
        _helper.Disconnect("custom", Callable.From(onCustom));
        _helper.EmitSignal("custom", 5);
        Check("connect.disconnect", received == 5 && !_helper.IsConnected("custom", callable));

        // A signal made in C#, received by GDScript.
        _helper.AddUserSignal("from_csharp");
        _helper.Connect("from_csharp", new Callable(_helper, "record"));
        _helper.EmitSignal("from_csharp", 7);
        Check("connect.user_signal_to_gdscript", Log.Count == 1 && Log[0].AsInt32() == 7);

        // Connected once: Godot drops the connection after the first emit.
        int once = 0;
        _helper.Connect("custom", Callable.From<long>(value => { once++; }), (uint)GodotObject.ConnectFlags.OneShot);
        _helper.EmitSignal("custom", 1);
        _helper.EmitSignal("custom", 1);
        Check("connect.one_shot", once == 1);
    }

    private void FreedListener()
    {
        var listener = new CallablesListener();
        AddChild(listener);
        Callable callable = Callable.From<long>(listener.OnCustom);
        _helper.Connect("custom", callable);
        Check("listener.belongs_to_the_object", _helper.Call("object_of", callable).AsGodotObject() == listener && callable.GetObjectId() == listener.GetInstanceId());
        _helper.EmitSignal("custom", 3);
        Check("listener.receives", listener.Received == 3);

        // The node is freed while connected: Godot drops the connection, and an emit calls nothing.
        listener.Free();
        Check("listener.connection_gone_with_the_object", _helper.GetSignalConnectionList("custom").Count == 0 && !callable.IsValid());
        Check("listener.emit_after_free", _helper.EmitSignal("custom", 4) == Error.Ok && listener.Received == 3);
    }

    // ---- Methods with any number of arguments ----

    private void ManyArguments()
    {
        int before = Log.Count;
        Check("vararg.call", _helper.Call("add", 1, 2).AsInt32() == 3 && _helper.Call("make_null").VariantType == Variant.Type.Callable);

        _helper.AddToGroup("callables_group");
        GetTree().CallGroupFlags((long)SceneTree.GroupCallFlags.Default, "callables_group", "record", "group");
        Check("vararg.call_group", Log.Count == before + 1 && Log[before].AsString() == "group");

        Check("vararg.rpc", _helper.Rpc("remote", 9) == Error.Ok && Log.Count == before + 2 && Log[before + 1].AsString() == "rpc:9");

        var counted = new RefCounted();
        counted.Call("set_meta", "key", 5);
        Check("vararg.call_two_arguments", counted.GetMeta("key").AsInt32() == 5);

        // The arguments one by one, as an array, as a span, and none: the same call.
        var asArray = new Variant[] { 3, 4 };
        ReadOnlySpan<Variant> asSpan = asArray;
        Variant[]? noArray = null;
        Check("vararg.array_and_span", _helper.Call("add", asArray).AsInt32() == 7 && _helper.Call("add", asSpan).AsInt32() == 7
            && _helper.Call("make_null", noArray!).VariantType == Variant.Type.Callable);
        Callable add = Callable.From<int, int, int>((a, b) => a + b);
        Check("vararg.callable_array_and_span", add.Call(1, 2).AsInt32() == 3 && add.Call(asArray).AsInt32() == 7 && add.Call(asSpan).AsInt32() == 7);
        Check("vararg.global_function", GD.Str("a", 1, 2.5f) == "a12.5" && GD.Str(new Variant[] { "b", 2 }) == "b2" && Mathf.Max(1, 5) == 5);

        // A text where a name or a path is expected: the same text gives the same object, and Dispose leaves it usable.
        StringName first = "callables_shared_name";
        StringName second = "callables_shared_name";
        first.Dispose();
        counted.SetMeta(second, 8);
        Check("names.same_text_same_object", ReferenceEquals(first, second) && counted.GetMeta("callables_shared_name").AsInt32() == 8);
        NodePath path = "Helper";
        NodePath again = "Helper";
        path.Dispose();
        Check("names.same_path_same_object", ReferenceEquals(path, again) && ReferenceEquals(GetNode(again), _helper));
        // A name that comes from Godot is compared without its text, and gives its text when asked.
        StringName fromGodot = _helper.Name;
        var made = new StringName("Helper");
        Check("names.from_godot", fromGodot == "Helper" && fromGodot == made && fromGodot != "Other" && !fromGodot.IsEmpty
            && fromGodot.GetHashCode() == made.GetHashCode() && (string)fromGodot == "Helper" && fromGodot.Equals(made));
        fromGodot.Dispose();
        Check("names.text_after_dispose", fromGodot.ToString() == "Helper" && fromGodot == made && new StringName("") == new StringName() && new StringName().IsEmpty);
    }

    private void Exported()
    {
        Check("exported.set_and_called_by_gdscript", _helper.Call("use_exported", this).AsInt32() == 5 && Handler.Target == _helper && Handler.Method == new StringName("add"));
        Handler = Callable.From<long, long>(Twice);
        Check("exported.read_by_gdscript", _helper.Call("call1", Get("handler"), 8).AsInt64() == 16);
        Handler = default;

        var list = new Godot.Collections.Array<Callable> { new Callable(_helper, "add"), Callable.From<long, long>(Twice) };
        Check("collection_of_callables", list[0].Call(1, 1).AsInt32() == 2 && list[1].Call(4).AsInt64() == 8);
        list.Dispose();
    }

    // ---- Later in the frame, and in later frames ----

    private void Deferred()
    {
        int logged = Log.Count;
        _helper.CallDeferred("record", "deferred");
        new Callable(_helper, "record").CallDeferred("deferred callable");
        Callable.From(() => { _deferredHits++; }).CallDeferred();
        Callable.From<long>(value => { _deferredHits += (int)value; }).CallDeferred(10);
        Check("deferred.not_yet", Log.Count == logged && _deferredHits == 0);

        Tween tween = CreateTween();
        // The tree keeps the tween until it is done; the C# objects are not needed.
        tween.TweenCallback(Callable.From(() => { _tweened = true; })).Dispose();
        tween.Dispose();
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
            Array log = Log;
            Check("deferred.method_called", log.Contains("deferred") && log.Contains("deferred callable"));
            Check("deferred.delegates_called", _deferredHits == 11);
        }
        else if (_frame == 10)
        {
            Check("tween.callback_called", _tweened);
        }
        else if (_frame == 12)
        {
            // Two may still be held, by the two callables with bound arguments, until the collector finds those.
            int held = Callable.DelegatesHeldByGodot - _heldAtStart;
            Check("release.all_let_go", held >= 0 && held <= 2, held.ToString() + " still held");
            Finish();
        }
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return true;
        }
        catch (Exception)
        {
            return false;
        }
        return false;
    }
}

/// <summary>A C# node whose method is connected to a signal, and which is freed while connected.</summary>
public partial class CallablesListener : Node
{
    public long Received;

    public void OnCustom(long value)
    {
        Received = value;
    }
}
