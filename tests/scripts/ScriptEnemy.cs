using Godot;

/// <summary>
/// A class that the test attaches to nodes as a script: tests/scripts/ScriptEnemy.cs is
/// named after it. (It is a class of Godot as well, like every C# class.)
/// </summary>
public partial class ScriptEnemy : CharacterBody3D
{
    [Export]
    public int Health { get; set; } = 10;

    [Export]
    public string Title { get; set; } = "enemy";

    [Export(PropertyHint.Range, "0,10,0.5")]
    public float Speed = 2.5f;

    [ExportGroup("Loot")]
    [Export]
    public Resource? Drop { get; set; }

    [Export]
    public Godot.Collections.Array<int> Coins { get; set; } = new Godot.Collections.Array<int>();

    [Signal]
    public delegate void HitEventHandler(int left, string title);

    public int ReadyCalls;
    public int ProcessCalls;
    public int PhysicsCalls;
    public int LastNotification;
    public string Shouted = "";

    public override void _Ready()
    {
        ReadyCalls++;
    }

    public override void _Process(double delta)
    {
        ProcessCalls++;
    }

    public override void _PhysicsProcess(double delta)
    {
        PhysicsCalls++;
    }

    public override void _Notification(int what)
    {
        if (what >= 20000)
        {
            LastNotification = what;
        }
    }

    public override string _ToString() => "ScriptEnemy(" + Title + ")";

    /// <summary>Takes health away, tells who listens, and gives what is left.</summary>
    [Export]
    public int TakeHit(int amount = 1)
    {
        Health -= amount;
        EmitSignalHit(Health, Title);
        return Health;
    }

    [Export]
    public virtual string Describe() => "enemy " + Title + " " + Health;

    /// <summary>What the C# object counted, for a script that cannot see C# fields.</summary>
    [Export]
    public string Counts() => ReadyCalls + " " + (ProcessCalls > 0 ? "processed" : "idle") + " " + LastNotification;

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferChannel = 2)]
    public void Shout(string text)
    {
        Shouted = text;
    }
}
