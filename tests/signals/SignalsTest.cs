using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using Array = Godot.Collections.Array;
using Dictionary = Godot.Collections.Dictionary;

/// <summary>
/// Signals: those of the engine as C# events, those a C# class declares with [Signal]
/// (seen, connected and emitted from GDScript and from C#, with an argument of every
/// kind), the Signal type, and awaiting a signal. And what happens to a connection when
/// the handler's object or the emitting object goes away.
/// The other side is a node with a GDScript, tests/signals/signals_helper.gd.
/// </summary>
public partial class SignalsTest : TestCase
{
    private Node _helper = null!;
    private SignalsEmitter _emitter = null!;
    private SignalsEmitterChild _emitterChild = null!;
    private int _frame;
    private int _pressed;
    private int _timeouts;
    private int _awaitedTimeouts;
    private long _awaited;
    private int _awaitedThread;
    private static int s_plainHits;

    protected override string Area => "signals";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _helper = GetNode("Helper");
        _emitter = GetNode<SignalsEmitter>("Emitter");
        _emitterChild = GetNode<SignalsEmitterChild>("EmitterChild");
        Guard(Names);
        Guard(EngineEvents);
        Guard(EngineEventArguments);
        Guard(Declared);
        Guard(Everything);
        Guard(Lifetime);
        Guard(SignalValues);
        Guard(Awaiting);
        Guard(Timers);
    }

    private Array Received => _helper.Get("received").AsGodotArray()!;

    private Array LastReceived
    {
        get
        {
            Array received = Received;
            return received.Count == 0 ? new Array() : received[received.Count - 1].AsGodotArray()!;
        }
    }

    // ---- The names ----

    private void Names()
    {
        Check("names.engine", (string)Timer.SignalName.Timeout == "timeout" && (string)BaseButton.SignalName.Toggled == "toggled");
        Check("names.inherited", ReferenceEquals(Button.SignalName.Pressed, BaseButton.SignalName.Pressed) && (string)Button.SignalName.Ready == "ready"
            && (string)Button.SignalName.ScriptChanged == "script_changed");
        Check("names.singleton", (string)Input.SignalName.JoyConnectionChanged == "joy_connection_changed");
        Check("names.declared", (string)SignalsEmitter.SignalName.HealthChanged == "health_changed" && (string)SignalsEmitter.SignalName.Plain == "plain");
        Check("names.declared_inherited", (string)SignalsEmitterChild.SignalName.Extra == "extra" && ReferenceEquals(SignalsEmitterChild.SignalName.HealthChanged, SignalsEmitter.SignalName.HealthChanged)
            && (string)SignalsEmitterChild.SignalName.TreeEntered == "tree_entered");
    }

    // ---- Signals of the engine as events ----

    private void OnPressed()
    {
        _pressed++;
    }

    private void EngineEvents()
    {
        var button = new Button();
        AddChild(button);

        // A lambda, kept in a variable so that it can be taken off again.
        int lambdaHits = 0;
        Action onPressed = () => { lambdaHits++; };
        button.Pressed += onPressed;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Check("event.lambda", lambdaHits == 1);
        button.Pressed -= onPressed;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Check("event.lambda_removed", lambdaHits == 1);
        // Taking off what is not connected does nothing.
        button.Pressed -= onPressed;
        Check("event.remove_twice", lambdaHits == 1 && !button.HasConnections(BaseButton.SignalName.Pressed));

        // A method of this node.
        button.Pressed += OnPressed;
        Check("event.is_connected", button.IsConnected(BaseButton.SignalName.Pressed, Callable.From(OnPressed)));
        button.EmitSignal(BaseButton.SignalName.Pressed);
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Check("event.method", _pressed == 2);
        button.Pressed -= OnPressed;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Check("event.method_removed", _pressed == 2 && !button.IsConnected(BaseButton.SignalName.Pressed, Callable.From(OnPressed)));

        // Two handlers on one signal.
        int first = 0;
        int second = 0;
        Action one = () => { first++; };
        Action two = () => { second += 10; };
        button.Pressed += one;
        button.Pressed += two;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        button.Pressed -= one;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Check("event.two_handlers", first == 1 && second == 20);
        button.Pressed -= two;

        // The engine emits by itself.
        bool? toggled = null;
        BaseButton.ToggledEventHandler onToggled = on => { toggled = on; };
        button.ToggleMode = true;
        button.Toggled += onToggled;
        button.ButtonPressed = true;
        Check("event.engine_emits", toggled == true);
        button.ButtonPressed = false;
        Check("event.engine_emits_again", toggled == false);
        button.Toggled -= onToggled;
        button.ButtonPressed = true;
        Check("event.engine_emits_removed", toggled == false);

        button.Free();
    }

    private void EngineEventArguments()
    {
        // No argument, emitted by the engine.
        var parent = new Node();
        AddChild(parent);
        int renamed = 0;
        Action onRenamed = () => { renamed++; };
        parent.Renamed += onRenamed;
        parent.Name = "Renamed";
        Check("argument.none", renamed == 1);

        // An object.
        Node? entered = null;
        Node? exiting = null;
        Node.ChildEnteredTreeEventHandler onEntered = node => { entered = node; };
        Node.ChildExitingTreeEventHandler onExiting = node => { exiting = node; };
        parent.ChildEnteredTree += onEntered;
        parent.ChildExitingTree += onExiting;
        var child = new Node3D();
        parent.AddChild(child);
        parent.RemoveChild(child);
        Check("argument.object", entered == child && exiting == child);

        Node? added = null;
        SceneTree.NodeAddedEventHandler onAdded = node => { added = node; };
        GetTree().NodeAdded += onAdded;
        parent.AddChild(child);
        GetTree().NodeAdded -= onAdded;
        Check("argument.object_of_tree", added == child);

        // A float. (A slider tells of its value only inside the tree.)
        double changed = 0.0;
        var slider = new HSlider();
        AddChild(slider);
        Godot.Range.ValueChangedEventHandler onChanged = value => { changed = value; };
        slider.ValueChanged += onChanged;
        slider.Value = 25.0;
        Check("argument.float", changed == 25.0);
        slider.Free();

        // A resource emits.
        int resourceChanged = 0;
        Action onResourceChanged = () => { resourceChanged++; };
        var gradient = new Gradient();
        gradient.Changed += onResourceChanged;
        gradient.EmitChanged();
        gradient.Changed -= onResourceChanged;
        gradient.EmitChanged();
        Check("argument.resource_changed", resourceChanged == 1);
        gradient.Dispose();

        // Integers, a string array and a byte array.
        var request = new HttpRequest();
        long gotResult = 0;
        long gotCode = 0;
        string[] gotHeaders = System.Array.Empty<string>();
        byte[] gotBody = System.Array.Empty<byte>();
        HttpRequest.RequestCompletedEventHandler onCompleted = (result, code, headers, body) =>
        {
            gotResult = result;
            gotCode = code;
            gotHeaders = headers;
            gotBody = body;
        };
        request.RequestCompleted += onCompleted;
        request.EmitSignal(HttpRequest.SignalName.RequestCompleted, 3, 200, new[] { "a: b", "c: d" }, new byte[] { 1, 2, 3 });
        Check("argument.integers_and_packed", gotResult == 3 && gotCode == 200 && gotHeaders.Length == 2 && gotHeaders[1] == "c: d" && gotBody.Length == 3 && gotBody[2] == 3);
        request.Free();

        // A StringName.
        var player = new AnimationPlayer();
        StringName? finished = null;
        AnimationMixer.AnimationFinishedEventHandler onFinished = name => { finished = name; };
        player.AnimationFinished += onFinished;
        player.EmitSignal(AnimationMixer.SignalName.AnimationFinished, new StringName("walk"));
        Check("argument.string_name", finished == new StringName("walk"));
        player.Free();

        // A singleton has static events.
        long device = -1;
        bool connected = false;
        Input.JoyConnectionChangedEventHandler onJoy = (d, c) =>
        {
            device = d;
            connected = c;
        };
        Input.JoyConnectionChanged += onJoy;
        Input.Singleton.EmitSignal(Input.SignalName.JoyConnectionChanged, 3, true);
        Input.JoyConnectionChanged -= onJoy;
        Input.Singleton.EmitSignal(Input.SignalName.JoyConnectionChanged, 4, false);
        Check("argument.singleton_event", device == 3 && connected);

        child.Free();
        parent.Free();
    }

    // ---- Signals a C# class declares ----

    private void Declared()
    {
        // Godot knows them.
        Check("declared.class_has_signal", ClassDB.ClassHasSignal("SignalsEmitter", "health_changed") && ClassDB.ClassHasSignal("SignalsEmitter", "plain")
            && _emitter.HasSignal("health_changed") && !_emitter.HasSignal("HealthChanged"));
        Check("declared.arguments", _helper.Call("signal_arguments", _emitter, "health_changed").AsString() == "old_value:2:,new_value:2:"
            && _helper.Call("signal_arguments", _emitter, "plain").AsString() == "");
        Check("declared.inherited", _emitterChild.HasSignal("health_changed") && _emitterChild.HasSignal("extra") && !_emitter.HasSignal("extra")
            && ClassDB.ClassHasSignal("SignalsEmitterChild", "extra"));

        // C# emits, C# receives.
        int oldSeen = 0;
        int newSeen = 0;
        SignalsEmitter.HealthChangedEventHandler onHealth = (oldValue, newValue) =>
        {
            oldSeen = oldValue;
            newSeen = newValue;
        };
        _emitter.HealthChanged += onHealth;
        _emitter.RaiseHealthChanged(10, 7);
        Check("declared.csharp_to_csharp", oldSeen == 10 && newSeen == 7);

        // C# emits, GDScript receives.
        Check("declared.gdscript_connects", _helper.Call("listen", _emitter, "health_changed").AsInt32() == 0);
        _emitter.RaiseHealthChanged(7, 4);
        Array last = LastReceived;
        Check("declared.csharp_to_gdscript", last.Count == 2 && last[0].AsInt32() == 7 && last[1].AsInt32() == 4 && oldSeen == 7);
        _helper.Call("unlisten", _emitter, "health_changed");

        // GDScript emits, C# receives.
        _helper.Call("emit_on", _emitter, "health_changed", new Array(new Variant[] { 4, 1 }));
        Check("declared.gdscript_to_csharp", oldSeen == 4 && newSeen == 1);

        // As GDScript writes it: the signal is a member of the object.
        int count = Received.Count;
        _helper.Call("listen_to_member", _emitter);
        _helper.Call("emit_member", _emitter, 1, 0);
        last = LastReceived;
        Check("declared.gdscript_member", Received.Count == count + 1 && last[0].AsInt32() == 1 && last[1].AsInt32() == 0 && oldSeen == 1 && newSeen == 0);
        _helper.Call("unlisten", _emitter, "health_changed");

        // Taken off.
        _emitter.HealthChanged -= onHealth;
        _emitter.RaiseHealthChanged(99, 98);
        Check("declared.removed", oldSeen == 1 && !_emitter.HasConnections(SignalsEmitter.SignalName.HealthChanged));

        // No argument.
        int plain = 0;
        SignalsEmitter.PlainEventHandler onPlain = () => { plain++; };
        _emitter.Plain += onPlain;
        _emitter.RaisePlain();
        _emitter.EmitSignal(SignalsEmitter.SignalName.Plain);
        _emitter.Plain -= onPlain;
        _emitter.RaisePlain();
        Check("declared.no_argument", plain == 2);

        // The signal of a base class and the one the derived class adds.
        string extra = "";
        int childHealth = 0;
        SignalsEmitterChild.ExtraEventHandler onExtra = text => { extra = text; };
        SignalsEmitter.HealthChangedEventHandler onChildHealth = (oldValue, newValue) => { childHealth = newValue; };
        _emitterChild.Extra += onExtra;
        _emitterChild.HealthChanged += onChildHealth;
        _emitterChild.RaiseExtra("more");
        _emitterChild.RaiseHealthChanged(1, 2);
        Check("declared.derived_class", extra == "more" && childHealth == 2);
        _emitterChild.Extra -= onExtra;
        _emitterChild.HealthChanged -= onChildHealth;

        // Wrong arguments from a script do not reach the handler.
        _emitter.HealthChanged += onHealth;
        _helper.Call("emit_on", _emitter, "health_changed", new Array(new Variant[] { 5 }));
        Check("declared.wrong_count_is_refused", oldSeen == 1);
        _emitter.HealthChanged -= onHealth;
    }

    private void Everything()
    {
        Check("everything.arguments", _helper.Call("signal_arguments", _emitter, "everything").AsString() ==
            "flag:1:,whole:2:,small:3:,real:3:,text:4:,name:21:,path:22:,point:5:,cell:10:,transform:18:,color:20:,rid:23:,error:2:," +
            "node:24:Node,resource:24:Resource,any:0:,list:28:,numbers:28:,map:27:,bytes:29:,words:34:,points:36:,callable:25:,signal:26:");

        var resource = new Gradient();
        var list = new Array(new Variant[] { 1, "two" });
        var numbers = new Godot.Collections.Array<long> { 5, 6 };
        var map = new Dictionary { { "key", 1.5 } };
        var transform = new Transform3D(Basis.Identity, new Vector3(1f, 2f, 3f));
        var callable = new Callable(_helper, "text");
        var signal = new Signal(_helper, "one");
        Rid rid = resource.GetRid();

        int calls = 0;
        bool typed = false;
        SignalsEmitter.EverythingEventHandler handler = (flag, whole, small, real, text, name, path, point, cell, gotTransform, color, gotRid, error,
            node, gotResource, any, gotList, gotNumbers, gotMap, bytes, words, points, gotCallable, gotSignal) =>
        {
            calls++;
            typed = flag && whole == -9000000000L && small == 0.5f && real == 0.1 && text == "tëxt" && name == new StringName("name") && path == new NodePath("A/B")
                && point == new Vector2(1f, 2f) && cell == new Vector3I(3, 4, 5) && gotTransform == transform && color == Colors.Red && gotRid == rid && error == Error.Busy
                && node == _helper && gotResource == resource && any.AsString() == "any"
                && gotList.Count == 2 && gotList[1].AsString() == "two" && gotNumbers.Count == 2 && gotNumbers[1] == 6 && gotMap["key"].AsDouble() == 1.5
                && bytes.Length == 3 && bytes[2] == 255 && words.Length == 2 && words[1] == "b" && points.Length == 1 && points[0] == new Vector3(7f, 8f, 9f)
                && gotCallable == callable && gotSignal == signal;
        };
        _emitter.Everything += handler;
        _helper.Call("listen", _emitter, "everything");

        // C# emits: the C# handler and GDScript both get every argument.
        _emitter.RaiseEverything(true, -9000000000L, 0.5f, 0.1, "tëxt", "name", "A/B", new Vector2(1f, 2f), new Vector3I(3, 4, 5), transform, Colors.Red, rid, Error.Busy,
            _helper, resource, "any", list, numbers, map, new byte[] { 0, 1, 255 }, new[] { "a", "b" }, new[] { new Vector3(7f, 8f, 9f) }, callable, signal);
        Check("everything.csharp_to_csharp", calls == 1 && typed);

        Array got = LastReceived;
        Check("everything.csharp_to_gdscript", got.Count == 24 && got[0].AsBool() && got[1].AsInt64() == -9000000000L && got[4].AsString() == "tëxt"
            && got[5].VariantType == Variant.Type.StringName && got[6].VariantType == Variant.Type.NodePath && got[9].AsTransform3D() == transform
            && got[12].AsInt64() == (long)Error.Busy && got[13].AsGodotObject() == _helper && got[14].AsGodotObject() == resource
            && got[17].AsGodotArray<long>()![0] == 5 && got[19].AsByteArray()[2] == 255 && got[21].AsVector3Array()[0] == new Vector3(7f, 8f, 9f)
            && got[22].AsCallable() == callable && got[23].AsSignal() == signal);

        // GDScript emits the same values back: the C# handler gets them typed again.
        typed = false;
        _helper.Call("unlisten", _emitter, "everything");
        _helper.Call("emit_on", _emitter, "everything", got);
        Check("everything.gdscript_to_csharp", calls == 2 && typed);

        _emitter.Everything -= handler;
        resource.Dispose();
    }

    // ---- What happens when one side goes away ----

    private sealed class Counter
    {
        public void Hit()
        {
            s_plainHits++;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ConnectCounter()
    {
        var counter = new Counter();
        _emitterChild.Plain += counter.Hit;
    }

    private void Lifetime()
    {
        int held = Callable.DelegatesHeldByGodot;

        // Godot holds the handler while it is connected, and not longer.
        Action onPlain = () => { };
        SignalsEmitter.PlainEventHandler handler = () => { };
        _emitter.Plain += handler;
        Check("lifetime.held_while_connected", Callable.DelegatesHeldByGodot == held + 1);
        _emitter.Plain -= handler;
        Check("lifetime.let_go_when_removed", Callable.DelegatesHeldByGodot == held);

        // A handler on a C# object nothing else refers to: the connection keeps the object alive.
        ConnectCounter();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        _emitterChild.RaisePlain();
        Check("lifetime.connection_keeps_the_handler", s_plainHits == 1);

        // A handler on a node that is freed: Godot drops the connection, and nothing is called.
        var waiter = new SignalsWaiter();
        AddChild(waiter);
        _helper.Connect("one", Callable.From<long>(waiter.OnOne));
        _helper.Call("emit_one", 5);
        waiter.Free();
        _helper.Call("emit_one", 5);
        Check("lifetime.freed_handler_is_not_called", waiter.Received == 5 && !_helper.HasConnections("one"));

        // The object that emits is freed: its connections go, and with them the handlers.
        int before = Callable.DelegatesHeldByGodot;
        var emitter = new SignalsEmitter();
        emitter.Plain += handler;
        emitter.HealthChanged += (oldValue, newValue) => { };
        Check("lifetime.held_by_the_emitter", Callable.DelegatesHeldByGodot == before + 2);
        emitter.Free();
        Check("lifetime.let_go_with_the_emitter", Callable.DelegatesHeldByGodot == before);
        onPlain();
    }

    // ---- The Signal type ----

    private void SignalValues()
    {
        var signal = new Signal(_helper, "one");
        long got = 0;
        Callable callable = Callable.From<long>(value => { got += value; });

        Check("signal.parts", signal.Owner == _helper && signal.Name == new StringName("one") && !signal.IsNull);
        Check("signal.default_is_null", default(Signal).IsNull && default(Signal).Owner == null && default(Signal).Name.IsEmpty);
        Check("signal.connect", signal.Connect(callable) == Error.Ok && signal.IsConnected(callable) && signal.HasConnections() && signal.GetConnections().Count == 1);
        signal.Emit(4);
        Check("signal.emit", got == 4);
        _helper.Call("emit_signal_value", signal, 6);
        Check("signal.to_gdscript", got == 10 && _helper.Call("describe_signal", signal).AsString() == "true|one|false");
        signal.Disconnect(callable);
        signal.Emit(100);
        Check("signal.disconnect", got == 10 && !signal.IsConnected(callable) && !signal.HasConnections());

        Variant fromScript = _helper.Call("own_signal");
        Check("signal.from_gdscript", fromScript.VariantType == Variant.Type.Signal && fromScript.AsSignal() == signal && fromScript.AsSignal().Owner == _helper);
        Check("signal.null_to_gdscript", _helper.Call("describe_signal", default(Signal)).AsString() == "false||true");
        Check("signal.variant", ((Variant)signal).VariantType == Variant.Type.Signal && Variant.From(signal).As<Signal>() == signal && signal != new Signal(_helper, "two")
            && signal.GetHashCode() == new Signal(_helper, "one").GetHashCode());
        Check("signal.to_string", signal.ToString() == _helper.Call("text", signal).AsString() && signal.ToString().Contains("one"));

        var list = new Godot.Collections.Array<Signal> { signal, new Signal(_emitter, SignalsEmitter.SignalName.Plain) };
        Check("signal.in_a_collection", list[1].Owner == _emitter && list[1].Name == SignalsEmitter.SignalName.Plain);
        list.Dispose();
    }

    // ---- Awaiting a signal ----

    private async void WaitForOne()
    {
        Variant[] arguments = await ToSignal(_helper, "one");
        _awaited = arguments[0].AsInt64();
        _awaitedThread = System.Environment.CurrentManagedThreadId;
    }

    private async Task<long> WaitForTwo()
    {
        Variant[] arguments = await new Signal(_helper, "two");
        return arguments[0].AsInt64() + arguments[1].AsInt64();
    }

    private async void WaitForTimeouts(Timer timer)
    {
        await ToSignal(timer, Timer.SignalName.Timeout);
        _awaitedTimeouts++;
        await ToSignal(timer, Timer.SignalName.Timeout);
        _awaitedTimeouts++;
    }

    private void Awaiting()
    {
        WaitForOne();
        Check("await.waits", _awaited == 0 && _helper.HasConnections("one"));
        _helper.Call("emit_one", 7);
        // The method went on inside the emit, on this thread.
        Check("await.continues_in_the_emit", _awaited == 7 && _awaitedThread == System.Environment.CurrentManagedThreadId);
        _helper.Call("emit_one", 8);
        Check("await.connected_once", _awaited == 7 && !_helper.HasConnections("one"));

        Task<long> sum = WaitForTwo();
        Check("await.task_waits", !sum.IsCompleted);
        _helper.Call("emit_two", 2, 3);
        Check("await.task_result", sum.IsCompleted && sum.Result == 5);

        // The node that waits is freed before the signal comes: its method does not go on.
        var waiter = new SignalsWaiter();
        AddChild(waiter);
        waiter.Begin(_helper, "plain");
        Check("await.waiter_is_connected", _helper.HasConnections("plain"));
        waiter.Free();
        _helper.Call("emit_plain");
        Check("await.freed_waiter_does_not_continue", SignalsWaiter.Continued == 0 && !_helper.HasConnections("plain"));

        // One that stays does go on.
        var stays = new SignalsWaiter();
        AddChild(stays);
        stays.Begin(_helper, "plain");
        _helper.Call("emit_plain");
        Check("await.waiter_continues", SignalsWaiter.Continued == 1);
        stays.Free();
    }

    // ---- Over several frames ----

    private void Timers()
    {
        var timer = new Timer();
        timer.Name = "Timer";
        timer.WaitTime = 0.05;
        AddChild(timer);
        timer.Timeout += OnTimeout;
        WaitForTimeouts(timer);
        timer.Start();
    }

    private void OnTimeout()
    {
        _timeouts++;
    }

    public override void _Process(double delta)
    {
        if (Finished)
        {
            return;
        }
        _frame++;
        if (_frame == 12)
        {
            Timer timer = GetNode<Timer>("Timer");
            timer.Stop();
            Check("timer.event_over_frames", _timeouts >= 2);
            Check("timer.await_twice", _awaitedTimeouts == 2);
            timer.Timeout -= OnTimeout;
            Check("timer.removed", !timer.HasConnections(Timer.SignalName.Timeout));
            Finish();
        }
    }
}
