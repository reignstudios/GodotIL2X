using Godot;

// The classes of the editor test (tests/editor/editor_test.gd, run with tests/run.ps1 -Editor).

/// <summary>
/// A class without [Tool]: in the editor Godot shows a stand-in for it that has its
/// exported properties and runs none of its code. In the game it is a class like any other.
/// </summary>
public partial class EditorProbe : Node
{
    [Export] public int Speed { get; set; } = 3;

    [Export] public int ReadyRuns { get; set; }

    public override void _Ready() { ReadyRuns++; }

    [Export] public int Twice() => Speed * 2;
}

/// <summary>The same class with [Tool]: its code runs in the editor too.</summary>
[Tool]
[Icon("res://tests/editor/probe_icon.svg")]
public partial class EditorProbeTool : Node
{
    [Export] public int Speed { get; set; } = 3;

    [Export] public int ReadyRuns { get; set; }

    public override void _Ready() { ReadyRuns++; }

    [Export] public int Twice() => Speed * 2;

    [ExportToolButton("Count", Icon = "Add")]
    public Callable CountButton => Callable.From(() => { ReadyRuns += 10; });
}

/// <summary>A class whose doc comments the editor's help shows.</summary>
/// <remarks>
/// The long description, with <c>some code</c>, a word about <see cref="Speed"/>,
/// a bracket [like this] and <b>bold</b> text.
/// <para>And a second paragraph.</para>
/// </remarks>
public partial class EditorDocProbe : Node
{
    /// <summary>How fast it is, in meters per second.</summary>
    [Export] public float Speed { get; set; } = 2f;

    // Has no doc comment: the help lists it without a description.
    [Export] public int Plain { get; set; }

    /// <summary>Takes health away.</summary>
    /// <param name="amountTaken">How much is taken.</param>
    /// <returns>What is left, see <paramref name="amountTaken"/>.</returns>
    [Export] public int TakeDamage(int amountTaken) => MaxHealth - amountTaken;

    /// <summary>Emitted when the health has changed.</summary>
    [Signal] public delegate void HealthChangedEventHandler(int newValue);

    /// <summary>The most health there is.</summary>
    [Export] public const int MaxHealth = 10;

    [Export]
    public enum Mode
    {
        /// <summary>It waits.</summary>
        Idle,
        /// <summary>It runs about.</summary>
        Running,
    }
}
