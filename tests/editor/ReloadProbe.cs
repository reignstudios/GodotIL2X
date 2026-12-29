using Godot;

/// <summary>
/// For the reload test: what the editor's loads of the C# code look like from inside.
/// </summary>
[Tool]
public partial class ReloadProbe : RefCounted
{
    /// <summary>How many times the editor has loaded the C# code.</summary>
    [Export]
    public static long LoadCount() => CSharpRuntime.LoadCount;

    /// <summary>How many earlier loads are still in memory.</summary>
    [Export]
    public static int EarlierLoadsInMemory() => CSharpRuntime.EarlierLoadsInMemory;

    /// <summary>The managed memory in use after a collection, in bytes.</summary>
    [Export]
    public static long ManagedBytes() => System.GC.GetTotalMemory(true);

    /// <summary>A C# lambda as a callable, which Godot keeps while the code it is made of goes.</summary>
    [Export]
    public static Callable MakeCallable() => Callable.From(() => 42);
}
