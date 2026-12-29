using System;
using System.Runtime.CompilerServices;
using Godot;

/// <summary>
/// Reference counted objects: who holds a reference when, in both directions, and
/// that nothing leaks and nothing is freed twice. The counts are Godot's own:
/// <c>get_reference_count</c>, the instance ids, and the number of objects alive.
/// </summary>
public partial class ResourcesTest : TestCase
{
    // A collector that reads the stack conservatively may keep the objects used last alive.
    private const int Slack = 8;
    private const int DroppedPerFrame = 25;
    private const int DroppingFrames = 20;
    private const int HolderCount = 50;
    private const int DataCount = 20;

    private Node _helper = null!;
    private MeshInstance3D _mesh = null!;
    private Node _holders = null!;
    private int _frame;
    private double _objectsAtStart;
    private readonly ulong[] _droppedIds = new ulong[DroppedPerFrame * DroppingFrames * 2];
    private int _droppedCount;
    private readonly ulong[] _dataIds = new ulong[DataCount];
    private Material[]? _rewrapped;
    private BoxMesh? _shared;

    protected override string Area => "resources";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _helper = GetNode("Helper");
        _mesh = GetNode<MeshInstance3D>("Mesh");
        _holders = GetNode("Holders");

        // Made in C#: the C# object holds the one reference.
        var box = new BoxMesh();
        Check("new.count_is_one", box.GetReferenceCount() == 1);
        box.Size = new Vector3(1f, 2f, 3f);
        Check("new.class", box.GetClass() == "BoxMesh" && box.IsClass("Resource") && box is PrimitiveMesh && box is Resource && box is RefCounted && box.Size == new Vector3(1f, 2f, 3f));

        // Given to Godot, which takes a reference of its own.
        _mesh.Mesh = box;
        Check("given_to_godot.count_is_two", box.GetReferenceCount() == 2);
        Mesh read = _mesh.Mesh;
        Check("read_back.same_object", ReferenceEquals(read, box) && box.GetReferenceCount() == 2);
        Check("read_back.by_variant_same_object", ReferenceEquals(_mesh.Get("mesh").AsGodotObject(), box) && box.GetReferenceCount() == 2);
        _mesh.Mesh = null;
        Check("taken_from_godot.count_is_one", box.GetReferenceCount() == 1 && _mesh.Mesh == null);

        // Materials, on the mesh and on the node.
        var material = new StandardMaterial3D();
        material.AlbedoColor = new Color(1f, 0.5f, 0.25f, 1f);
        material.Metallic = 0.5f;
        box.Material = material;
        Check("material.on_mesh", ReferenceEquals(box.Material, material) && material.GetReferenceCount() == 2);
        _mesh.Mesh = box;
        _mesh.SetSurfaceOverrideMaterial(0, material);
        Check("material.surface_override", ReferenceEquals(_mesh.GetSurfaceOverrideMaterial(0), material) && material.GetReferenceCount() == 3);
        _mesh.MaterialOverride = material;
        Check("material.override", ReferenceEquals(_mesh.MaterialOverride, material) && ((StandardMaterial3D)_mesh.MaterialOverride).AlbedoColor == new Color(1f, 0.5f, 0.25f, 1f) && material.GetReferenceCount() == 4);
        _mesh.MaterialOverride = null;
        _mesh.SetSurfaceOverrideMaterial(0, null);
        box.Material = null;
        Check("material.released_by_godot", material.GetReferenceCount() == 1 && box.Material == null);

        // A property that shares its getter and setter with others (the textures of a material).
        var texture = new GradientTexture1D();
        texture.Width = 16;
        texture.Gradient = new Gradient();
        material.AlbedoTexture = texture;
        Check("indexed_property", ReferenceEquals(material.AlbedoTexture, texture) && ReferenceEquals(material.GetTexture(BaseMaterial3D.TextureParam.Albedo), texture) && material.NormalTexture == null && texture.GetReferenceCount() == 2 && texture.Gradient.GetReferenceCount() == 2);
        material.AlbedoTexture = null;
        Check("indexed_property.cleared", material.AlbedoTexture == null && texture.GetReferenceCount() == 1);

        // Made by Godot: the reference that came with the object becomes the C# object's.
        var gradient = (Gradient)_helper.Call("make_gradient").AsGodotObject()!;
        Check("from_godot.by_variant", gradient.GetClass() == "Gradient" && gradient.GetReferenceCount() == 1 && gradient.GetPointCount() == 3);
        Resource copy = material.Duplicate();
        Check("from_godot.by_typed_return", copy is StandardMaterial3D && !ReferenceEquals(copy, material) && copy.GetReferenceCount() == 1 && ((StandardMaterial3D)copy).Metallic == 0.5f);
        _helper.Call("give_sphere", _mesh);
        Mesh sphere = _mesh.Mesh;
        Check("from_godot.most_specific_class", sphere is SphereMesh typed && typed.Radius == 2.5f && sphere.GetReferenceCount() == 2 && ReferenceEquals(_mesh.Mesh, sphere));
        _mesh.Mesh = null;
        Check("from_godot.last_reference_is_ours", sphere.GetReferenceCount() == 1);

        // Dispose gives the reference back at once.
        var disposed = new BoxMesh();
        ulong id = disposed.GetInstanceId();
        disposed.Dispose();
        Check("dispose.frees_the_last_reference", !IsInstanceValid(disposed) && !IsInstanceIdValid(id));
        disposed.Dispose();
        bool threw = false;
        try
        {
            disposed.GetReferenceCount();
        }
        catch (ObjectDisposedException)
        {
            threw = true;
        }
        Check("dispose.use_afterwards_throws", threw);
        var shared = new BoxMesh();
        id = shared.GetInstanceId();
        _helper.Call("hold", shared);
        shared.Dispose();
        Check("dispose.keeps_what_godot_holds", !IsInstanceValid(shared) && IsInstanceIdValid(id));
        var again = (BoxMesh)_helper.Call("get_held").AsGodotObject()!;
        Check("dispose.new_object_afterwards", !ReferenceEquals(again, shared) && again.GetInstanceId() == id && again.GetReferenceCount() == 2);
        _helper.Call("drop");
        Check("dispose.godot_dropped_its_reference", again.GetReferenceCount() == 1);
        threw = false;
        try
        {
            again.Free();
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }
        Check("free_is_refused", threw && IsInstanceValid(again) && again.GetReferenceCount() == 1);

        // A C# class that derives from Resource.
        var data = new TestData();
        data.Number = 5;
        Check("csharp_resource.new", data.GetReferenceCount() == 1 && data.GetClass() == "TestData" && data.IsClass("Resource"));
        Check("csharp_resource.read_by_script", _helper.Call("number_of", data).AsInt32() == 5 && data.GetReferenceCount() == 1);
        Check("csharp_resource.made_by_godot", _helper.Call("make_data", 9).AsGodotObject() is TestData made && made.Number == 9 && made.GetReferenceCount() == 1);
        data.Dispose();
        Check("csharp_resource.dispose", !IsInstanceValid(data));

        // Loading.
        const string path = "res://tests/resources/loaded.tscn";
        PackedScene scene = GD.Load<PackedScene>(path);
        Check("load.scene", scene != null && scene!.CanInstantiate() && ReferenceEquals(GD.Load(path), scene) && scene.ResourcePath == path);
        Check("load.exists", ResourceLoader.Exists(path) && !ResourceLoader.Exists("res://tests/resources/missing.tscn"));
        Node3D root = scene!.Instantiate<Node3D>();
        AddChild(root);
        MeshInstance3D loaded = root.GetNode<MeshInstance3D>("Box");
        Check("load.instantiate", (string)root.Name == "Loaded" && loaded.Mesh is BoxMesh loadedBox && loadedBox.Size == new Vector3(2f, 1f, 4f) && loaded.MaterialOverride is StandardMaterial3D loadedMaterial && loadedMaterial.AlbedoColor == new Color(1f, 0f, 0f, 1f));
        Check("load.instantiate_or_null", scene.InstantiateOrNull<Camera3D>() == null && scene.InstantiateOrNull<Node3D>() is Node3D second && FreeNow(second));
        root.Free();

        // For the frames that follow.
        _shared = new BoxMesh();
        _mesh.Mesh = _shared;
        Performance.GetMonitor(Performance.Monitor.ObjectCount);
    }

    public override void _Process(double delta)
    {
        if (Finished)
        {
            return;
        }
        _frame++;
        Guard(Step);
        if (_frame >= 40 && _frame < 200)
        {
            Collect();
        }
        if (_frame == 200)
        {
            Finish();
        }
    }

    private void Step()
    {
        if (_frame == 1)
        {
            _objectsAtStart = Performance.GetMonitor(Performance.Monitor.ObjectCount);
        }
        else if (_frame >= 2 && _frame < 2 + DroppingFrames)
        {
            // Objects nobody keeps: all have to go.
            MakeAndDrop();
            // The same object wrapped anew while the release of its last wrapper may
            // still be queued: the count must not creep, and the object must stay.
            WrapAndDrop();
            Collect();
            Check("rewrapped.count_stays_two_" + (_frame - 2).ToString(), _mesh.Mesh.GetReferenceCount() == 2);
        }
        else if (_frame == 30)
        {
            // Objects only Godot keeps: the C# objects go, the Godot objects stay.
            MakeHolders();
            MakeHeldData();
            _shared = (BoxMesh)_mesh.Mesh;
        }
        else if (_frame == 100)
        {
            int freed = 0;
            for (int i = 0; i < _droppedCount; i++)
            {
                if (!IsInstanceIdValid(_droppedIds[i]))
                {
                    freed++;
                }
            }
            Check("dropped.all_freed", freed >= _droppedCount - Slack, freed.ToString() + " of " + _droppedCount.ToString());
            Check("held_by_godot.all_alive", _helper.Call("count_materials", _holders, false).AsInt32() == HolderCount);
            Check("held_by_godot.csharp_objects_released", _helper.Call("count_materials", _holders, true).AsInt32() >= HolderCount - Slack);

            // Wrapped again: the values are still there, and each has two references now.
            _rewrapped = new Material[HolderCount];
            bool intact = true;
            for (int i = 0; i < HolderCount; i++)
            {
                Material material = _holders.GetChild<MeshInstance3D>(i).MaterialOverride;
                _rewrapped[i] = material;
                intact &= material is StandardMaterial3D standard && Math.Abs(standard.AlbedoColor.R - i / 100f) < 0.0001f && material.GetReferenceCount() >= 2 && material.GetReferenceCount() <= 3;
            }
            Check("held_by_godot.wrapped_again", intact);

            // A C# resource that only Godot kept has its C# state.
            Check("csharp_resource.kept_by_godot", _helper.Call("get_held").AsGodotObject() is TestData kept && kept.Number == 77 && kept.GetReferenceCount() == 2);
            _helper.Call("drop");

            // Godot lets go of the materials: the C# objects hold the last references.
            for (int i = HolderCount - 1; i >= 0; i--)
            {
                _holders.GetChild(i).Free();
            }
            bool last = true;
            for (int i = 0; i < HolderCount; i++)
            {
                last &= IsInstanceValid(_rewrapped[i]) && _rewrapped[i].GetReferenceCount() == 1;
            }
            Check("held_by_csharp.all_alive", last);
            _rewrapped = null;
            MakeAndDropData();
        }
        else if (_frame == 199)
        {
            int freed = 0;
            for (int i = 0; i < DataCount; i++)
            {
                if (!IsInstanceIdValid(_dataIds[i]))
                {
                    freed++;
                }
            }
            Check("csharp_resource.all_freed", freed >= DataCount - Slack, freed.ToString() + " of " + DataCount.ToString());
            Check("shared.still_there", IsInstanceValid(_shared) && _shared!.GetReferenceCount() == 2 && ReferenceEquals(_mesh.Mesh, _shared));
            double objects = Performance.GetMonitor(Performance.Monitor.ObjectCount);
            Check("no_leak.object_count_is_back", objects <= _objectsAtStart + Slack * 2, (objects - _objectsAtStart).ToString() + " more");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void MakeAndDrop()
    {
        for (int i = 0; i < DroppedPerFrame; i++)
        {
            var mesh = new BoxMesh();
            var material = new StandardMaterial3D();
            // Each holds the other's reference for a while.
            mesh.Material = material;
            _droppedIds[_droppedCount++] = mesh.GetInstanceId();
            _droppedIds[_droppedCount++] = material.GetInstanceId();
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void WrapAndDrop()
    {
        // _shared is not used here on purpose: this makes a wrapper when the last one was collected.
        _shared = null;
        _mesh.Mesh.GetReferenceCount();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void MakeHolders()
    {
        for (int i = 0; i < HolderCount; i++)
        {
            var node = new MeshInstance3D();
            var material = new StandardMaterial3D();
            material.AlbedoColor = new Color(i / 100f, 0f, 0f, 1f);
            node.MaterialOverride = material;
            _holders.AddChild(node);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void MakeHeldData()
    {
        var data = new TestData();
        data.Number = 77;
        _helper.Call("hold", data);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void MakeAndDropData()
    {
        for (int i = 0; i < DataCount; i++)
        {
            var data = new TestData();
            data.Number = i;
            _dataIds[i] = data.GetInstanceId();
            // Godot refers to it for a moment, so the C# object is held strongly and then weakly again.
            _helper.Call("hold", data);
            _helper.Call("drop");
        }
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    private static bool FreeNow(Node node)
    {
        node.Free();
        return true;
    }
}

/// <summary>A resource class written in C#.</summary>
public partial class TestData : Resource
{
    [Export]
    public int Number { get; set; }
}
