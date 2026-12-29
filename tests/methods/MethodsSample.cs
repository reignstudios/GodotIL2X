using System;
using Godot;
using Godot.Collections;

/// <summary>
/// A node whose methods, constants and enums are given to Godot with [Export].
/// What has no mark (NotGiven, NotExported, Hidden) stays C# only.
/// </summary>
public partial class MethodsSample : Node
{
    [Export] public const int MaxSpeed = 120;
    [Export] public const long Big = 1L << 40;
    [Export(Name = "ANSWER")] public const byte TheAnswer = 42;
    public const int NotExported = 7;

    [Export]
    public enum State
    {
        Idle,
        Running,
        WhenPaused = 5,
    }

    [Export]
    [Flags]
    public enum Elements
    {
        Fire = 1,
        Water = 2,
        Earth = 4,
    }

    public enum Hidden
    {
        A,
        B,
    }

    [Export] public State CurrentState { get; set; }
    [Export] public Elements Affinity { get; set; }
    [Export] public Hidden Unlisted { get; set; }

    public int Calls;
    public int Hits;
    public string Said = "";

    // ---- Numbers, text and default values ----

    [Export] public int Add(int a, int b) => a + b;

    [Export] public static int Twice(int value) => value * 2;

    [Export] private string Secret() => "private";

    public int NotGiven() => 1;

    [Export(Name = "other_name")] public int WithAnotherName() => 5;

    [Export]
    public string Greet(string name = "world", int times = 1, bool loud = false)
    {
        string text = "";
        for (int i = 0; i < times; i++)
        {
            text += "hello " + name;
        }
        return loud ? text.ToUpperInvariant() : text;
    }

    [Export] public float Stretch(float value, float factor = 1.5f) => value * factor;

    [Export] public long BigSum(long a, byte b, short c, uint d) => a + b + c + d;

    [Export] public double Half(double value) => value / 2;

    [Export] public bool Not(bool value) => !value;

    // ---- Enums ----

    [Export] public State Next(State state) => state == State.Idle ? State.Running : State.WhenPaused;

    [Export] public Elements Mix(Elements a, Elements b = Elements.Water) => a | b;

    [Export] public Node.ProcessModeEnum Mode(Node.ProcessModeEnum mode = Node.ProcessModeEnum.Always) => mode;

    // ---- Objects ----

    [Export] public Node? Echo(Node? node) => node;

    [Export] public RefCounted MakeCounted() => new RefCounted();

    [Export] public MethodsData MakeData(int amount) => new MethodsData { Amount = amount };

    [Export] public int ReadData(MethodsData? data = null) => data == null ? -1 : data.Amount;

    [Export] public static string Describe(Node? node = null) => node == null ? "nothing" : node.Name.ToString();

    // ---- Any value, collections, callables ----

    [Export] public Variant Any(Variant value) => value;

    [Export] public long TypeOf(Variant value = default) => (long)value.VariantType;

    [Export]
    public Array<int> Doubled(Array<int> values)
    {
        var result = new Array<int>();
        foreach (int value in values)
        {
            result.Add(value * 2);
        }
        return result;
    }

    [Export]
    public Dictionary<string, int> Count(string[] words)
    {
        var result = new Dictionary<string, int>();
        foreach (string word in words)
        {
            result[word] = result.ContainsKey(word) ? result[word] + 1 : 1;
        }
        return result;
    }

    [Export] public Godot.Collections.Array Reversed(Godot.Collections.Array values)
    {
        var result = new Godot.Collections.Array();
        for (int i = values.Count - 1; i >= 0; i--)
        {
            result.Add(values[i]);
        }
        return result;
    }

    [Export] public Array<Node> Children() => new Array<Node> { this };

    [Export] public Vector3[] Corners(Aabb box) => new[] { box.Position, box.End };

    [Export] public int Total(int[] numbers)
    {
        int total = 0;
        foreach (int number in numbers)
        {
            total += number;
        }
        return total;
    }

    /// <summary>A C# default of null: Godot has no null for text or a collection, and gives the empty value.</summary>
    [Export]
    public string Empties(Godot.Collections.Array? list = null, string? text = null, int[]? numbers = null, Dictionary? map = null)
    {
        return (list == null ? "null" : list.Count.ToString()) + " " + (text == null ? "null" : "'" + text + "'") + " " +
            (numbers == null ? "null" : numbers.Length.ToString()) + " " + (map == null ? "null" : map.Count.ToString());
    }

    [Export] public Variant CallIt(Callable callable, int argument) => callable.Call(argument);

    [Export] public Callable Adder() => Callable.From<int, int, int>((a, b) => a + b);

    // ---- Names and value types ----

    [Export] public StringName Tag(StringName tag) => tag;

    [Export] public NodePath Parent(NodePath path) => path + "/..";

    [Export] public Vector2 Flip(Vector2 value) => new Vector2(value.Y, value.X);

    [Export] public Transform3D Moved(Transform3D transform, Vector3 by) => transform.Translated(by);

    [Export] public Color Darker(Color color, float amount = 0.5f) => color.Darkened(amount);

    // ---- Called through signals, deferred, and with an exception ----

    [Export] public void Touch() { Calls++; }

    [Export] public void OnPressed() { Calls += 10; }

    [Export] public void OnToggled(bool on) { Calls += on ? 100 : 1000; }

    [Export] public void Fail() => throw new InvalidOperationException("deliberate, thrown by the test methods.exception_is_caught");

    // ---- Methods other peers may call ----

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable, TransferChannel = 2)]
    public void TakeHit(int amount) { Hits += amount; }

    [Rpc] private void Sync() { }

    [Export]
    [Rpc(CallLocal = true)]
    public void Say(string text) { Said += text; }
}

/// <summary>A reference counted C# class that a method returns and takes.</summary>
public partial class MethodsData : RefCounted
{
    public int Amount;

    [Export] public int Triple() => Amount * 3;
}

/// <summary>A class below: it has the methods, constants and enums of its base class, and its own.</summary>
public partial class MethodsChild : MethodsSample
{
    [Export] public const int ChildLimit = 9;

    [Export] public int ChildOnly() => 3;

    [Rpc] public void ChildSync() { }
}
