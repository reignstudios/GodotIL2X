using System;

namespace Godot.NativeInterop
{
    /// <summary>
    /// On an engine class: its name inside Godot. The source generator reads it at
    /// compile time to know which Godot class a game class derives from.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class GodotClassNameAttribute : Attribute
    {
        public GodotClassNameAttribute(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    /// <summary>
    /// Marks a C# method of an engine class as one of Godot's virtual methods and
    /// gives its Godot name. The source generator reads it at compile time to
    /// know which overrides of a game class Godot has to be told about.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class GodotVirtualAttribute : Attribute
    {
        public GodotVirtualAttribute(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }
}

namespace Godot
{
    /// <summary>
    /// Shows a field or property of a node class in Godot's inspector and saves it
    /// with the scene. The Godot name is the C# name in snake_case.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ExportAttribute : Attribute
    {
    }

    /// <summary>
    /// On a delegate declared in a node class, whose name ends in "EventHandler":
    /// <c>[Signal] public delegate void HealthChangedEventHandler(int health);</c> gives the
    /// class the signal <c>health_changed</c> (the name in snake_case, as for an exported
    /// member), which GDScript and the editor see and connect to. The source generator
    /// writes the event <c>HealthChanged</c>, the method <c>EmitSignalHealthChanged</c> and
    /// the name <c>SignalName.HealthChanged</c>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Delegate)]
    public sealed class SignalAttribute : Attribute
    {
    }

    /// <summary>
    /// Makes a node class run inside the editor too. Without it the editor shows
    /// the node and its properties but does not run its C# code.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ToolAttribute : Attribute
    {
    }
}
