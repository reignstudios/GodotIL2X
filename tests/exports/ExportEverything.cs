using System;
using Godot;
using Godot.Collections;

/// <summary>A resource written in C#: it is saved to and loaded from a file like one of the engine.</summary>
public partial class ExportData : Resource
{
    public enum Quality
    {
        Low,
        Medium,
        High,
    }

    [Export] public string Title { get; set; } = "untitled";
    [Export] public int Amount { get; set; } = 1;
    [Export] public Quality Level { get; set; } = Quality.Medium;
    [Export] public Color Tint { get; set; } = new Color(1f, 1f, 1f, 1f);
    [Export] public ExportData? Next { get; set; }
    [Export] public Array<ExportData> Parts { get; set; } = new Array<ExportData>();
    [Export] public float[] Curve { get; set; } = System.Array.Empty<float>();
}

/// <summary>A node with an exported member of every kind the bindings have.</summary>
public partial class ExportEverything : Node
{
    public enum State
    {
        Idle,
        Running,
        WhenPaused = 5,
    }

    [Flags]
    public enum Elements
    {
        Fire = 1,
        Water = 2,
        Earth = 4,
    }

    // Numbers, with the exact number type.
    [Export] public byte Small { get; set; } = 1;
    [Export] public long Big { get; set; } = 2;
    [Export(PropertyHint.Range, "0,1,0.01")] public float Ratio { get; set; } = 0.25f;
    [Export] public double Precise { get; set; } = 0.5;
    [Export] public bool Flag { get; set; } = true;

    // Text.
    [Export] public string Text { get; set; } = "text";
    [Export(PropertyHint.MultilineText)] public string Notes { get; set; } = "";
    [Export(PropertyHint.File, "*.png")] public string Picture { get; set; } = "";
    [Export] public StringName Tag { get; set; } = "tag";
    [Export] public NodePath Path { get; set; } = "";

    // Value types.
    [Export] public Vector2 V2 { get; set; }
    [Export] public Vector2I V2I { get; set; }
    [Export] public Rect2 R2 { get; set; }
    [Export] public Rect2I R2I { get; set; }
    [Export] public Vector3 V3 { get; set; } = new Vector3(1f, 2f, 3f);
    [Export] public Vector3I V3I { get; set; }
    [Export] public Transform2D T2D { get; set; } = Transform2D.Identity;
    [Export] public Vector4 V4 { get; set; }
    [Export] public Vector4I V4I { get; set; }
    [Export] public Plane Plane { get; set; }
    [Export] public Quaternion Quat { get; set; } = Quaternion.Identity;
    [Export] public Aabb Box { get; set; }
    [Export] public Basis Basis { get; set; } = Basis.Identity;
    [Export] public Transform3D T3D { get; set; } = Transform3D.Identity;
    [Export] public Projection Projection { get; set; } = Projection.Identity;
    [Export] public Color Color { get; set; } = new Color(0f, 0f, 1f, 1f);
    [Export(PropertyHint.ColorNoAlpha)] public Color Opaque { get; set; } = new Color(0f, 1f, 0f, 1f);
    [Export] public Rid Rid { get; set; }

    // Enums.
    [Export] public State CurrentState { get; set; } = State.Idle;
    [Export] public Elements Affinity { get; set; } = Elements.Water;
    [Export] public Node.ProcessModeEnum Mode { get; set; } = Node.ProcessModeEnum.Always;
    [Export(PropertyHint.Enum, "Left,Right")] public int Side { get; set; }
    [Export(PropertyHint.Layers3DPhysics)] public uint Layers { get; set; } = 1;

    // Objects.
    [Export] public Node? AnyNode { get; set; }
    [Export] public Node3D? Spatial { get; set; }
    [Export] public ExportSample? Sample { get; set; }
    [Export] public Resource? AnyResource { get; set; }
    [Export] public Texture2D? Texture { get; set; }
    [Export] public ExportData? Data { get; set; }

    // Collections.
    [Export] public Godot.Collections.Array AnyArray { get; set; } = new Godot.Collections.Array();
    [Export] public Array<int> Numbers { get; set; } = new Array<int>();
    [Export] public Array<string> Words { get; set; } = new Array<string>();
    [Export(PropertyHint.Range, "0,10,0.5")] public Array<float> Levels { get; set; } = new Array<float>();
    [Export] public Array<Vector3> Places { get; set; } = new Array<Vector3>();
    [Export] public Array<State> States { get; set; } = new Array<State>();
    [Export] public Array<Node> Nodes { get; set; } = new Array<Node>();
    [Export] public Array<ExportData> Datas { get; set; } = new Array<ExportData>();
    [Export] public Array<Array<int>> Rows { get; set; } = new Array<Array<int>>();
    [Export] public Dictionary AnyDictionary { get; set; } = new Dictionary();
    [Export] public Dictionary<string, int> Prices { get; set; } = new Dictionary<string, int>();
    [Export] public Dictionary<StringName, ExportData> Named { get; set; } = new Dictionary<StringName, ExportData>();

    // Packed arrays.
    [Export] public byte[] Bytes { get; set; } = System.Array.Empty<byte>();
    [Export] public int[] Ints { get; set; } = System.Array.Empty<int>();
    [Export] public long[] Longs { get; set; } = System.Array.Empty<long>();
    [Export] public float[] Floats { get; set; } = System.Array.Empty<float>();
    [Export] public double[] Doubles { get; set; } = System.Array.Empty<double>();
    [Export] public string[] Names { get; set; } = System.Array.Empty<string>();
    [Export] public Vector2[] Points2 { get; set; } = System.Array.Empty<Vector2>();
    [Export] public Vector3[] Points { get; set; } = System.Array.Empty<Vector3>();
    [Export] public Color[] Colors { get; set; } = System.Array.Empty<Color>();
    [Export] public Vector4[] Points4 { get; set; } = System.Array.Empty<Vector4>();

    // The rest.
    [Export] public Callable Action { get; set; }
    [Export] public Variant Anything { get; set; }

    // Where a value is used.
    [Export(Usage = PropertyUsageFlags.Storage)] public int Stored { get; set; } = 3;
    [Export(Usage = PropertyUsageFlags.Editor)] public int Shown { get; set; } = 4;
    [Export(Usage = PropertyUsageFlags.None)] public int ForScripts { get; set; } = 5;

    // Headings of the inspector.
    [ExportGroup("Engine", "engine_")]
    [Export] public float EnginePower { get; set; } = 100f;
    [ExportSubgroup("Fine")]
    [Export] public float EngineIdle { get; set; } = 1f;
    [ExportGroup("Wheels")]
    [Export] public int WheelCount = 4;
    [ExportCategory("Extras")]
    [Export(Name = "car_horn")] public bool Horn { get; set; }
}

/// <summary>A class of the editor too, so the button it exports can run its code there.</summary>
[Tool]
public partial class ExportToolSample : Node
{
    public int Pressed;

    [ExportToolButton("Press me", Icon = "Reload")]
    public Callable PressButton => Callable.From(() => { Pressed++; });
}
