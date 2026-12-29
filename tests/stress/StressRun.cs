using System;
using System.Collections.Generic;
using Godot;

// The long run: thousands of nodes and resources are made and freed over a few thousand
// frames, with forced collections, to see that nothing is left behind and that memory
// stays where it was. It is not a scene of the self-test, because it takes its time:
//
//     tests/run.ps1 -Godot <godot> -Stress [-Runtime dotnet|il2x]
//     tests/run.ps1 -Exe export/il2x/GodotIL2X.exe -Stress

/// <summary>A resource written in C#, one for each node of the run.</summary>
public partial class StressData : Resource
{
    [Export] public int Value { get; set; }
    [Export] public Godot.Collections.Array<int> Numbers { get; set; } = new Godot.Collections.Array<int>();
}

/// <summary>A node written in C# that is processed every frame, with a signal and a resource.</summary>
public partial class StressMote : Node3D
{
    [Signal] public delegate void PingedEventHandler(int value, Vector3 where);

    [Export] public StressData? Data { get; set; }

    public int Born;

    public override void _Process(double delta)
    {
        RotateY(0.01f);
    }

    public void Ping(int value) => EmitSignalPinged(value, Position);
}

public partial class StressRun : Node
{
    private const int Frames = 3000;
    private const int MotesPerFrame = 10;
    private const int Life = 40;
    private const int SampleEvery = 250;

    private readonly Queue<StressMote> _motes = new Queue<StressMote>();
    private readonly List<double> _objects = new List<double>();
    private readonly List<double> _godotKb = new List<double>();
    private readonly List<double> _managedKb = new List<double>();
    private int _frame;
    private int _made;
    private long _pings;
    private double _objectsAtStart;
    private int _delegatesAtStart;
    private int _passed;
    private int _failed;
    private int _ending = -1;

    public override void _Ready()
    {
        _objectsAtStart = Performance.GetMonitor(Performance.Monitor.ObjectCount);
        _delegatesAtStart = Callable.DelegatesHeldByGodot;
        GD.Print("STRESS runtime=", CSharpRuntime.Name, " frames=", Frames, " nodes_per_frame=", MotesPerFrame);
    }

    public override void _Process(double delta)
    {
        try
        {
            if (_ending >= 0)
            {
                End();
                return;
            }
            _frame++;
            Churn();
            if (_frame % SampleEvery == 0)
            {
                Sample();
            }
            if (_frame == Frames)
            {
                while (_motes.Count > 0)
                {
                    _motes.Dequeue().Free();
                }
                _ending = 0;
            }
        }
        catch (Exception exception)
        {
            GD.Print("FAIL stress.exception: ", exception.GetType().Name, ": ", exception.Message);
            GetTree().Quit(1);
            SetProcess(false);
        }
    }

    /// <summary>One frame: new nodes with all that hangs on them, and the oldest ones freed.</summary>
    private void Churn()
    {
        for (int i = 0; i < MotesPerFrame; i++)
        {
            var mote = new StressMote();
            mote.Born = _frame;
            mote.Name = "Mote";
            mote.Position = new Vector3(i, _frame % 7, 0f);
            // A resource written in C#, with a typed array.
            var data = new StressData();
            data.Value = _made;
            data.Numbers.Add(_made);
            data.Numbers.Add(i);
            mote.Data = data;
            // A node of the engine with a resource of the engine.
            var shape = new MeshInstance3D();
            shape.Mesh = new BoxMesh();
            mote.AddChild(shape);
            // A connection: Godot holds the delegate until the node is freed.
            mote.Pinged += OnPinged;
            AddChild(mote);
            _made++;
            if (i % 3 == 0)
            {
                mote.Ping(i);
            }
        }
        // Things nothing frees by hand: the collector finds them, and the main thread gives them back.
        var image = Image.CreateEmpty(8, 8, false, Image.Format.Rgba8);
        image.Fill(Colors.Red);
        var list = new Godot.Collections.Array { _frame, "text", new Vector2(1f, 2f), image };
        var table = new Godot.Collections.Dictionary { { "frame", _frame }, { "list", list } };
        Callable callable = Callable.From(() => table.Count);
        _pings += callable.Call().AsInt32() - 2;
        Variant packed = new int[] { 1, 2, 3 };
        _pings += packed.AsInt32Array().Length - 3;

        while (_motes.Count > 0 && _frame - _motes.Peek().Born >= Life)
        {
            StressMote old = _motes.Dequeue();
            if (old.Born % 2 == 0)
            {
                old.QueueFree();
            }
            else
            {
                old.Free();
            }
        }
        foreach (Node child in GetChildren())
        {
            if (child is StressMote mote && mote.Born == _frame)
            {
                _motes.Enqueue(mote);
            }
        }
    }

    private void OnPinged(int value, Vector3 where)
    {
        _pings += value;
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private void Sample()
    {
        Collect();
        double objects = Performance.GetMonitor(Performance.Monitor.ObjectCount);
        double godotKb = OS.GetStaticMemoryUsage() / 1024.0;
        double managedKb = GC.GetTotalMemory(false) / 1024.0;
        _objects.Add(objects);
        _godotKb.Add(godotKb);
        _managedKb.Add(managedKb);
        GD.Print("STRESS frame=", _frame, " made=", _made, " alive=", _motes.Count, " godot_objects=", (long)objects,
            " godot_kb=", (long)godotKb, " managed_kb=", (long)managedKb, " delegates_held=", Callable.DelegatesHeldByGodot);
    }

    /// <summary>
    /// After the last node is gone: a few frames for what was queued, with collections, then the count.
    /// </summary>
    private void End()
    {
        _ending++;
        Collect();
        if (_ending < 8)
        {
            return;
        }
        double objects = Performance.GetMonitor(Performance.Monitor.ObjectCount);
        GD.Print("STRESS end made=", _made, " pings=", _pings, " godot_objects_at_start=", (long)_objectsAtStart, " at_end=", (long)objects,
            " delegates_held=", Callable.DelegatesHeldByGodot, " (", _delegatesAtStart, " at start)");
        Check("ran_to_the_end", _made == Frames * MotesPerFrame && GetChildCount() == 0);
        // A collector that reads the stack conservatively may keep the objects that were used last.
        Check("godot_objects_are_gone", objects <= _objectsAtStart + 16.0, (objects - _objectsAtStart).ToString());
        Check("delegates_are_let_go", Callable.DelegatesHeldByGodot <= _delegatesAtStart + 2);
        // Steady: over the second half of the run nothing grows. The first samples are the warm-up.
        Check("godot_objects_are_steady", Steady(_objects, 1.02, 64.0), Describe(_objects));
        Check("godot_memory_is_steady", Steady(_godotKb, 1.10, 512.0), Describe(_godotKb));
        Check("managed_memory_is_steady", Steady(_managedKb, 1.25, 2048.0), Describe(_managedKb));
        GD.Print("STRESS passed=", _passed, " failed=", _failed);
        GetTree().Quit(_failed == 0 ? 0 : 1);
        SetProcess(false);
    }

    /// <summary>True when no sample of the second half is above the highest of the first half, by more than the factor and the room.</summary>
    private static bool Steady(List<double> samples, double factor, double room)
    {
        int half = samples.Count / 2;
        double before = 0.0;
        for (int i = 1; i < half; i++)
        {
            before = Math.Max(before, samples[i]);
        }
        for (int i = half; i < samples.Count; i++)
        {
            if (samples[i] > before * factor + room)
            {
                return false;
            }
        }
        return true;
    }

    private static string Describe(List<double> samples)
    {
        string text = "";
        for (int i = 0; i < samples.Count; i++)
        {
            text += (i == 0 ? "" : " ") + ((long)samples[i]).ToString();
        }
        return text;
    }

    private void Check(string name, bool passed, string what = "")
    {
        if (passed)
        {
            _passed++;
            GD.Print("PASS stress.", name);
        }
        else
        {
            _failed++;
            GD.Print("FAIL stress.", name, what == "" ? "" : ": " + what);
        }
    }
}
