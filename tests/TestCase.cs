using System;
using System.Text;
using Godot;

/// <summary>
/// Base of the C# node class at the root of a test scene.
///
/// The runner (self_test.gd, in GDScript) loads the scene, waits until
/// <see cref="Finished"/> is true and prints <see cref="Results"/>: one line per
/// check, "PASS area.name" or "FAIL area.name: what". The lines must be the same
/// on every C# runtime, so a name never contains a value that could differ.
/// </summary>
public abstract partial class TestCase : Node
{
    private readonly StringBuilder _lines = new StringBuilder();

    /// <summary>Read by the runner: true when the scene has run all its checks.</summary>
    [Export]
    public bool Finished { get; set; }

    /// <summary>Read by the runner: the result lines.</summary>
    [Export]
    public string Results { get; set; } = "";

    /// <summary>The first part of every check's name.</summary>
    protected abstract string Area { get; }

    /// <summary>The checks that can run as soon as the scene is in the tree.</summary>
    protected abstract void Run();

    /// <summary>A test that needs more than one frame returns false here and calls <see cref="Finish"/> itself.</summary>
    protected virtual bool FinishesInReady => true;

    public override void _Ready()
    {
        Guard(Run);
        if (FinishesInReady)
        {
            Finish();
        }
    }

    /// <summary>Runs checks; an exception becomes a failed check instead of an error of Godot.</summary>
    protected void Guard(Action checks)
    {
        try
        {
            checks();
        }
        catch (Exception exception)
        {
            Fail("exception", exception.GetType().Name + ": " + exception.Message);
        }
    }

    protected void Check(string name, bool passed, string what = "")
    {
        if (passed)
        {
            Pass(name);
        }
        else
        {
            Fail(name, what);
        }
    }

    protected void Pass(string name)
    {
        _lines.Append("PASS ").Append(Area).Append('.').Append(name).Append('\n');
    }

    protected void Fail(string name, string what)
    {
        _lines.Append("FAIL ").Append(Area).Append('.').Append(name);
        if (what.Length > 0)
        {
            _lines.Append(": ").Append(what);
        }
        _lines.Append('\n');
    }

    protected void Finish()
    {
        Results = _lines.ToString();
        Finished = true;
    }
}
