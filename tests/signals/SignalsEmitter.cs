using Godot;
using Array = Godot.Collections.Array;
using Dictionary = Godot.Collections.Dictionary;

/// <summary>A C# class with signals of its own, declared with [Signal].</summary>
public partial class SignalsEmitter : Node
{
    [Signal]
    public delegate void PlainEventHandler();

    [Signal]
    public delegate void HealthChangedEventHandler(int oldValue, int newValue);

    /// <summary>One argument of every kind the bindings have.</summary>
    [Signal]
    public delegate void EverythingEventHandler(
        bool flag, long whole, float small, double real, string text, StringName name, NodePath path,
        Vector2 point, Vector3I cell, Transform3D transform, Color color, Rid rid, Error error,
        Node node, Resource resource, Variant any, Array list, Godot.Collections.Array<long> numbers, Dictionary map,
        byte[] bytes, string[] words, Vector3[] points, Callable callable, Signal signal);

    public void RaisePlain() => EmitSignalPlain();

    public void RaiseHealthChanged(int oldValue, int newValue) => EmitSignalHealthChanged(oldValue, newValue);

    public void RaiseEverything(
        bool flag, long whole, float small, double real, string text, StringName name, NodePath path,
        Vector2 point, Vector3I cell, Transform3D transform, Color color, Rid rid, Error error,
        Node node, Resource resource, Variant any, Array list, Godot.Collections.Array<long> numbers, Dictionary map,
        byte[] bytes, string[] words, Vector3[] points, Callable callable, Signal signal)
    {
        EmitSignalEverything(flag, whole, small, real, text, name, path, point, cell, transform, color, rid, error,
            node, resource, any, list, numbers, map, bytes, words, points, callable, signal);
    }
}

/// <summary>A class that derives from a C# class with signals and adds one.</summary>
public partial class SignalsEmitterChild : SignalsEmitter
{
    [Signal]
    public delegate void ExtraEventHandler(string text);

    public void RaiseExtra(string text) => EmitSignalExtra(text);
}

/// <summary>A node that waits for a signal and is freed before the signal comes.</summary>
public partial class SignalsWaiter : Node
{
    public static int Continued;

    public long Received;

    public void OnOne(long value)
    {
        Received += value;
    }

    public async void Begin(GodotObject source, StringName signal)
    {
        await ToSignal(source, signal);
        Continued++;
    }
}
