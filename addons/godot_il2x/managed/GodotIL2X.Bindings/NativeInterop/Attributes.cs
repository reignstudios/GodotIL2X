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
    /// Shows a field or property of a C# class in Godot's inspector and saves it
    /// with the scene or resource. The Godot name is the C# name in snake_case.
    ///
    /// The type says how the inspector edits the value: an enum is a list to pick from, a
    /// [Flags] enum a set of check boxes, a node or resource class a slot for that class,
    /// <c>Array&lt;T&gt;</c> a list of such values. A hint says more:
    /// <c>[Export(PropertyHint.Range, "0,10,0.1")]</c>. On a typed array the hint is that
    /// of its elements.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ExportAttribute : Attribute
    {
        public ExportAttribute(PropertyHint hint = PropertyHint.None, string hintString = "")
        {
            Hint = hint;
            HintString = hintString;
        }

        public PropertyHint Hint { get; }

        public string HintString { get; }

        /// <summary>
        /// Where the value is used. The default is stored and shown in the inspector;
        /// <c>PropertyUsageFlags.Storage</c> alone is stored but not shown, <c>Editor</c> alone shown but not stored,
        /// <c>None</c> neither (a property for scripts only).
        /// </summary>
        public PropertyUsageFlags Usage { get; set; } = PropertyUsageFlags.Default;

        /// <summary>The name inside Godot, in place of the C# name in snake_case.</summary>
        public string Name { get; set; } = "";
    }

    /// <summary>
    /// Starts a group in the inspector: the exported member it is on and those after it
    /// belong to the group, until the next group or category. With a prefix, only members
    /// whose Godot name starts with it belong, and the inspector leaves the prefix out.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ExportGroupAttribute : Attribute
    {
        public ExportGroupAttribute(string name, string prefix = "")
        {
            Name = name;
            Prefix = prefix;
        }

        public string Name { get; }

        public string Prefix { get; }
    }

    /// <summary>Starts a subgroup inside the current group of the inspector.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ExportSubgroupAttribute : Attribute
    {
        public ExportSubgroupAttribute(string name, string prefix = "")
        {
            Name = name;
            Prefix = prefix;
        }

        public string Name { get; }

        public string Prefix { get; }
    }

    /// <summary>Starts a category in the inspector: a heading like the one each class has.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ExportCategoryAttribute : Attribute
    {
        public ExportCategoryAttribute(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    /// <summary>
    /// On a property of the type <see cref="Callable"/> that has a getter: the inspector shows
    /// a button with this text, and a click calls the callable.
    /// <c>[ExportToolButton("Rebuild")] public Callable RebuildButton => Callable.From(Rebuild);</c>
    /// The class has to be a <see cref="ToolAttribute">[Tool]</see> class, because the click runs its code in the editor.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class ExportToolButtonAttribute : Attribute
    {
        public ExportToolButtonAttribute(string text)
        {
            Text = text;
        }

        public string Text { get; }

        /// <summary>The name of an icon of the editor's theme, such as "Reload".</summary>
        public string Icon { get; set; } = "";

        /// <summary>The name inside Godot, in place of the C# name in snake_case.</summary>
        public string Name { get; set; } = "";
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
