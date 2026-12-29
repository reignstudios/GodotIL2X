using System;
using Godot;

// The classes of the classes test: every kind of C# class that Godot can know.

/// <summary>An abstract class: Godot knows it, and cannot make one.</summary>
public abstract partial class KindBase : Node3D
{
    public string Log = "";

    [Export] public int Level { get; set; } = 1;

    public override void _Ready() { Log += "base "; }

    [Export] public virtual string Describe() => "base";

    /// <summary>Exported here; a class below gives the body and needs no mark of its own.</summary>
    [Export] public abstract int Rank();

    public virtual string OnlyCSharp() => "base";
}

public partial class KindMiddle : KindBase
{
    [Export] public int Extra { get; set; } = 2;

    public override void _Ready()
    {
        base._Ready();
        Log += "middle ";
    }

    public override string Describe() => "middle of " + base.Describe();

    public override int Rank() => 2;

    public override string OnlyCSharp() => "middle of " + base.OnlyCSharp();
}

public partial class KindLeaf : KindMiddle
{
    /// <summary>State that only the C# object has: it must be the same object every time.</summary>
    public int Mark;

    public override void _Ready()
    {
        base._Ready();
        Log += "leaf ";
    }

    /// <summary>The mark may be repeated on an override. Godot has the method once, from the class that declares it.</summary>
    [Export] public override string Describe() => "leaf of " + base.Describe();

    public override int Rank() => 3;

    [Export] public int ReadMark() => Mark;

    [Export] public void WriteMark(int mark) { Mark = mark; }
}

/// <summary>A class that derives from Object itself: it lives until it is freed.</summary>
public partial class KindObject : GodotObject
{
    public int Mark;

    [Export] public int Value { get; set; } = 4;

    [Export] public int Twice() => Value * 2;
}

/// <summary>A reference counted class.</summary>
public partial class KindCounted : RefCounted
{
    public int Mark;

    [Export] public int Value { get; set; } = 6;

    [Export] public void WriteMark(int mark) { Mark = mark; }
}

/// <summary>A resource, saved to and loaded from a file.</summary>
public partial class KindResource : Resource
{
    [Export] public string Title { get; set; } = "";

    [Export] public KindResource? Inner { get; set; }
}

/// <summary>
/// A generic class is not a class of Godot. A class that derives from it is, and has the
/// exported members and the overrides of the generic class as its own.
/// </summary>
public abstract class KindGeneric<T> : Node
{
    public T? Item;
    public int ReadyRuns;

    [Export] public int Shared { get; set; } = 7;

    [Export] public string ItemText() => Item == null ? "nothing" : Item.ToString()!;

    public override void _Ready() { ReadyRuns++; }
}

public partial class KindOfInt : KindGeneric<int>
{
}

public partial class KindOfText : KindGeneric<string>
{
    [Export] public int Length() => Item == null ? 0 : Item.Length;
}

namespace Game.Things
{
    /// <summary>A class in a namespace: inside Godot it is "KindSpaced".</summary>
    public partial class KindSpaced : Node
    {
        [Export] public int Value { get; set; } = 5;
    }
}
