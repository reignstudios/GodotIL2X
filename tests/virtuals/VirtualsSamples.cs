using System;
using System.Collections.Generic;
using Godot;
using Godot.Collections;

// The classes of the virtuals test: each overrides virtual methods of a class of the engine.

/// <summary>A node without any override: Godot must not call it every frame.</summary>
public partial class VirtualEmpty : Node
{
}

/// <summary>The virtual methods of a node: the tree, the frames, the input.</summary>
public partial class VirtualNode : Node
{
    public const Key TestKey = Key.F13;

    public string Log = "";
    public string Inputs = "";
    public int Processed;
    public int Physics;
    public double LastDelta;

    public override void _EnterTree() { Log += "enter "; }

    public override void _Ready() { Log += "ready "; }

    public override void _ExitTree() { Log += "exit "; }

    public override void _Process(double delta)
    {
        Processed++;
        LastDelta = delta;
    }

    public override void _PhysicsProcess(double delta) { Physics++; }

    public override void _Input(InputEvent @event) { Note(@event, "input "); }

    public override void _ShortcutInput(InputEvent @event) { Note(@event, "shortcut "); }

    public override void _UnhandledKeyInput(InputEvent @event) { Note(@event, "key "); }

    public override void _UnhandledInput(InputEvent @event) { Note(@event, "unhandled "); }

    public override string[] _GetConfigurationWarnings() => new[] { "a warning of the test" };

    private void Note(InputEvent @event, string what)
    {
        if (@event is InputEventKey key && key.Keycode == TestKey && key.Pressed)
        {
            Inputs += what;
        }
    }
}

/// <summary>The virtual methods of a control.</summary>
public partial class VirtualControl : Control
{
    public int Draws;
    public int Clicks;
    public string Dropped = "";

    public override Vector2 _GetMinimumSize() => new Vector2(120f, 34f);

    public override string _GetTooltip(Vector2 atPosition) => "tip at " + ((int)atPosition.X).ToString() + "," + ((int)atPosition.Y).ToString();

    public override bool _HasPoint(Vector2 point) => point.X >= 0f && point.X < 50f && point.Y >= 0f && point.Y < 20f;

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton button && button.Pressed)
        {
            Clicks++;
        }
    }

    public override void _Draw()
    {
        Draws++;
        DrawLine(Vector2.Zero, new Vector2(10f, 10f), Colors.White);
    }

    public override Variant _GetDragData(Vector2 atPosition) => "dragged";

    public override bool _CanDropData(Vector2 atPosition, Variant data) => data.VariantType == Variant.Type.String;

    public override void _DropData(Vector2 atPosition, Variant data) { Dropped = data.AsString(); }

    public override GodotObject _MakeCustomTooltip(string forText) => new Label { Text = forText.ToUpperInvariant() };
}

/// <summary>A virtual method of the physics: Godot passes an object of its own.</summary>
public partial class VirtualBody : RigidBody3D
{
    public int Integrations;
    public bool GotState;

    public override void _IntegrateForces(PhysicsDirectBodyState3D state)
    {
        Integrations++;
        GotState = state != null && state.Step > 0f;
    }
}

/// <summary>Virtual methods of resources, which return numbers, a rectangle and an array.</summary>
public partial class VirtualTexture : Texture2D
{
    public override int _GetWidth() => 64;

    public override int _GetHeight() => 32;

    public override bool _HasAlpha() => true;
}

public partial class VirtualStyleBox : StyleBox
{
    public override Vector2 _GetMinimumSize() => new Vector2(7f, 9f);

    public override bool _TestMask(Vector2 point, Rect2 rect) => point.X > rect.Position.X;
}

public partial class VirtualMesh : PrimitiveMesh
{
    public int Created;

    public override Godot.Collections.Array _CreateMeshArray()
    {
        Created++;
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = new[] { new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f) };
        return arrays;
    }
}

/// <summary>A resource with a file format of its own, loaded and saved by the two classes below.</summary>
public partial class NoteResource : Resource
{
    [Export] public string Text { get; set; } = "";
}

public partial class NoteLoader : ResourceFormatLoader
{
    public int Loads;

    public override string[] _GetRecognizedExtensions() => new[] { "il2xnote" };

    public override bool _HandlesType(StringName type) => type == "Resource" || type == "NoteResource";

    public override string _GetResourceType(string path) => path.EndsWith(".il2xnote") ? "NoteResource" : "";

    public override Variant _Load(string path, string originalPath, bool useSubThreads, int cacheMode)
    {
        Loads++;
        var note = new NoteResource();
        note.Text = FileAccess.GetFileAsString(path);
        return note;
    }
}

public partial class NoteSaver : ResourceFormatSaver
{
    public GodotObject? Saved;

    public override bool _Recognize(Resource resource) => resource is NoteResource;

    public override string[] _GetRecognizedExtensions(Resource resource) => new[] { "il2xnote" };

    public override Error _Save(Resource resource, string path, uint flags)
    {
        Saved = resource;
        using FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            return Error.CantOpen;
        }
        file.StoreString(((NoteResource)resource).Text);
        file.Close();
        return Error.Ok;
    }
}

/// <summary>
/// A node that takes part in Godot's own handling of an object: notifications, properties
/// that are decided while the game runs, the inspector's revert, and its own text.
/// </summary>
public partial class ProtocolSample : Node
{
    /// <summary>The notifications of the object that was freed last.</summary>
    public static string LastWords = "";

    public readonly List<int> Notifications = new List<int>();
    private readonly System.Collections.Generic.Dictionary<string, Variant> _values = new System.Collections.Generic.Dictionary<string, Variant>();

    [Export] public int Locked { get; set; } = 3;
    [Export] public int Free_ { get; set; } = 4;

    public override void _Notification(int what)
    {
        // The notifications of every frame are of no interest here.
        if (what != NotificationProcess && what != NotificationPhysicsProcess && what != NotificationInternalProcess && what != NotificationInternalPhysicsProcess)
        {
            Notifications.Add(what);
        }
        if (what == NotificationPredelete)
        {
            LastWords = string.Join(",", Notifications);
        }
    }

    public override bool _Set(StringName property, Variant value)
    {
        string name = property.ToString();
        if (!name.StartsWith("dyn_"))
        {
            return false;
        }
        _values[name] = value;
        return true;
    }

    public override Variant _Get(StringName property)
    {
        string name = property.ToString();
        if (name == "dyn_speed" && !_values.ContainsKey(name))
        {
            return 5f;
        }
        return _values.TryGetValue(name, out Variant value) ? value : default;
    }

    public override Array<Dictionary>? _GetPropertyList()
    {
        return new Array<Dictionary>
        {
            new Dictionary { { "name", "dyn_speed" }, { "type", (long)Variant.Type.Float }, { "hint", (long)PropertyHint.Range }, { "hint_string", "0,10" } },
            new Dictionary { { "name", "dyn_label" }, { "type", (long)Variant.Type.String }, { "usage", (long)PropertyUsageFlags.Storage } },
        };
    }

    public override bool _PropertyCanRevert(StringName property) => property == "dyn_speed";

    public override Variant _PropertyGetRevert(StringName property) => property == "dyn_speed" ? 5f : default(Variant);

    public override void _ValidateProperty(Dictionary property)
    {
        if (property["name"].AsString() == "locked")
        {
            property["usage"] = property["usage"].AsInt64() | (long)PropertyUsageFlags.ReadOnly;
        }
    }

    public override string? _ToString() => "ProtocolSample(" + Name + ")";
}

/// <summary>A class below that overrides nothing: Godot asks this class, and gets the answers of the base class.</summary>
public partial class ProtocolChild : ProtocolSample
{
}

/// <summary>A class two below that adds to what its base classes answer.</summary>
public partial class ProtocolGrandChild : ProtocolChild
{
    public override Variant _Get(StringName property) => property == "dyn_extra" ? "extra" : base._Get(property);

    public override Array<Dictionary>? _GetPropertyList()
    {
        Array<Dictionary> list = base._GetPropertyList()!;
        list.Add(new Dictionary { { "name", "dyn_extra" }, { "type", (long)Variant.Type.String } });
        return list;
    }

    public override string? _ToString() => "GrandChild of " + base._ToString();
}

/// <summary>A base class Godot does not know (it is generic): what it overrides counts for the class below.</summary>
public abstract class ProtocolGeneric<T> : RefCounted
{
    public T? Value;

    public override string? _ToString() => "Generic(" + (Value == null ? "" : Value.ToString()) + ")";

    public override Variant _Get(StringName property) => property == "kind" ? typeof(T).Name : default(Variant);
}

public partial class ProtocolNumber : ProtocolGeneric<int>
{
}

/// <summary>A class that overrides none of this: Godot's own text and no extra properties.</summary>
public partial class ProtocolPlain : RefCounted
{
}
