using Godot;

/// <summary>A script whose class derives from the class of another script.</summary>
public partial class ScriptBoss : ScriptEnemy
{
    [Export]
    public int Phase { get; set; } = 1;

    public bool BossReady;

    public override void _Ready()
    {
        base._Ready();
        BossReady = true;
    }

    public override string Describe() => "boss " + Title + " phase " + Phase;

    [Rpc]
    public void Roar()
    {
    }
}
