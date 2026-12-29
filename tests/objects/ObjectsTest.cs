using System;
using System.Collections.Generic;
using System.Threading;
using Godot;
using Godot.NativeInterop;

/// <summary>
/// Godot objects seen from C#: wrappers and their identity, the node tree,
/// strings, names and paths, the lifetime of a wrapper against the collector,
/// and an exception that must not reach Godot.
/// </summary>
public partial class ObjectsTest : TestCase
{
    private int _frame;
    private int _mainThreadId;
    private Node3D? _child;
    private Node3D _holder = null!;
    private Node3D _wrapped = null!;
    private const int WrappedCount = 8;
    private readonly List<WeakReference> _droppedWrappers = new List<WeakReference>();

    protected override string Area => "objects";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _holder = (Node3D)GetNode("Holder");
        Node parent = _holder.GetParent();
        Check("get_parent_is_this", ReferenceEquals(parent, this));
        Check("same_wrapper_twice", ReferenceEquals(GetNode("Holder"), _holder));
        Check("get_node_dot", ReferenceEquals(GetNode("."), this));
        Check("wrapper_type", _holder.GetType() == typeof(Node3D));
        Check("get_node_or_null_missing", GetNodeOrNull("Nope") == null);
        Check("is_inside_tree", IsInsideTree());
        Check("get_path", ((string)_holder.GetPath()).EndsWith("/ObjectsTest/Holder", StringComparison.Ordinal));
        Check("get_index", _holder.GetIndex() == 0);
        Check("enum_property_get", _holder.ProcessMode == Node.ProcessModeEnum.Inherit);
        _holder.ProcessMode = Node.ProcessModeEnum.Always;
        Check("enum_property_set", _holder.ProcessMode == Node.ProcessModeEnum.Always);
        Check("empty_string_result", SceneFilePath.Length > 0 && _holder.SceneFilePath == "");

        _child = new Node3D();
        _child.Name = "Kid ünï";
        _holder.AddChild(_child);
        Check("child_count", _holder.GetChildCount() == 2);
        Check("get_child_same_object", ReferenceEquals(_holder.GetChild(1), _child));
        Check("name_with_non_ascii", (string)_child.Name == "Kid ünï");
        Check("child_parent", ReferenceEquals(_child.GetParent(), _holder));
        _child.Position = new Vector3(1f, 2f, 3f);
        Vector3 position = _child.Position;
        Check("position", position == new Vector3(1f, 2f, 3f));
        _holder.Position = new Vector3(10f, 0f, 0f);
        Check("global_position", _child.GlobalPosition == new Vector3(11f, 2f, 3f));
        Check("to_global", _holder.ToGlobal(new Vector3(0f, 1f, 0f)) == new Vector3(10f, 1f, 0f));
        Transform3D transform = _child.Transform;
        Check("transform", transform.Origin == position && transform.Basis.Row0 == new Vector3(1f, 0f, 0f));
        _child.LookAt(new Vector3(11f, 2f, -10f));
        Check("look_at_default_arguments", MathF.Abs(_child.Rotation.Y) < 0.0001f);
        _child.LookAt(new Vector3(21f, 2f, 3f));
        Check("look_at_plus_x", MathF.Abs(_child.RotationDegrees.Y + 90f) < 0.001f);
        _child.LookAt(new Vector3(11f, 2f, -10f), new Vector3(0f, 1f, 0f), true);
        Check("look_at_all_arguments", MathF.Abs(MathF.Abs(_child.RotationDegrees.Y) - 180f) < 0.001f);
        _child.AddToGroup("kids");
        Check("is_in_group", _child.IsInGroup("kids") && !_child.IsInGroup("other"));
        Check("visible_default", _child.Visible);
        _child.Visible = false;
        Check("visible_set", !_child.Visible && !_child.IsVisibleInTree());
        Check("instance_id", _child.GetInstanceId() != 0);
        Check("is_class", _child.IsClass("Node3D") && !_child.IsClass("Camera3D"));
        Check("get_class_of_csharp_class", GetClass() == "ObjectsTest");
        Check("global_enum_result", _child.RotationOrder == EulerOrder.Yxz);
        Check("has_method", _child.HasMethod("rotate_y") && !_child.HasMethod("nope"));

        _wrapped = new Node3D();
        _wrapped.Name = "Wrapped";
        AddChild(_wrapped);
        for (int i = 0; i < WrappedCount; i++)
        {
            var node = new Node3D();
            node.Name = "W" + i;
            _wrapped.AddChild(node);
        }

        // A StringName and a NodePath: text, equality, and the same value twice.
        var first = new StringName("some name");
        var second = new StringName("some name");
        Check("string_name_equal", first == second && first.Equals(second) && first.GetHashCode() == second.GetHashCode() && first != new StringName("other"));
        Check("string_name_text", first.ToString() == "some name" && (string)first == "some name" && !first.IsEmpty && new StringName("").IsEmpty);
        var path = new NodePath("A/B:prop");
        Check("node_path_text", path.ToString() == "A/B:prop" && !path.IsEmpty && new NodePath("").IsEmpty);
        first.Dispose();
        second.Dispose();
        path.Dispose();

        // An exception in C# code that Godot called is reported and goes no further.
        // (It shows as one error in Godot's output, on purpose.)
        var thrower = new ThrowsInReady();
        _holder.AddChild(thrower);
        Check("exception_in_ready_is_caught", thrower.ReadyRan && thrower.IsInsideTree());
        thrower.Free();
        Check("free_makes_invalid", !IsInstanceValid(thrower));

        // Godot's main thread as the bindings see it, and releases asked for on another thread.
        _mainThreadId = System.Environment.CurrentManagedThreadId;
        bool otherIsMain = true;
        int otherId = 0;
        var name = new StringName("disposed on another thread");
        var otherPath = new NodePath("A/B/C");
        var thread = new System.Threading.Thread(() =>
        {
            otherIsMain = ExtensionMain.IsMainThread;
            otherId = System.Environment.CurrentManagedThreadId;
            // Not Godot's thread: these only queue the release.
            name.Dispose();
            otherPath.Dispose();
        });
        thread.Start();
        thread.Join();
        Check("main_thread_is_known", ExtensionMain.IsMainThread && !otherIsMain && _mainThreadId != otherId);
    }

    public override void _Process(double delta)
    {
        if (Finished)
        {
            return;
        }
        _frame++;
        Guard(Step);
    }

    private void Step()
    {
        if (_frame == 2)
        {
            _child!.QueueFree();
        }
        else if (_frame == 4)
        {
            Check("main_thread_same_in_later_frame", System.Environment.CurrentManagedThreadId == _mainThreadId && ExtensionMain.IsMainThread);
            Check("queue_free_makes_invalid", !IsInstanceValid(_child));
            bool threw = false;
            try
            {
                _ = _child!.Name;
            }
            catch (ObjectDisposedException)
            {
                threw = true;
            }
            Check("use_after_free_throws", threw);
            _child = null;
            Check("child_count_after_free", _holder.GetChildCount() == 1);
        }
        else if (_frame >= 5 && _frame < 40)
        {
            // Wrappers of the same few nodes are made, dropped and collected; the frame callback
            // releases their ties to the Godot objects. A new wrapper must work at any moment.
            // (Several nodes, because a collector that reads the stack without knowing what is
            // a reference, such as IL2X's on a desktop, can keep the last wrapper alive.)
            MakeAndDropWrappers();
            if (_frame % 3 == 0)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }
        else if (_frame == 40)
        {
            int collected = 0;
            foreach (WeakReference weak in _droppedWrappers)
            {
                if (!weak.IsAlive)
                {
                    collected++;
                }
            }
            Check("dropped_wrappers_are_collected", collected > 0);
            Node camera = _holder.GetNode("Cam");
            Check("object_reachable_after_collections", (string)camera.Name == "Cam");
            camera.Dispose();
            Check("disposed_wrapper_is_invalid", !IsInstanceValid(camera));
            Node again = _holder.GetNode("Cam");
            Check("new_wrapper_after_dispose", !ReferenceEquals(again, camera) && (string)again.Name == "Cam");
        }
        else if (_frame > 40 && _frame <= 100)
        {
            ChurnNodes();
        }
        else if (_frame == 104)
        {
            Check("churn_no_wrong_node", _wrong == 0);
            Check("churn_child_count", _churn!.GetChildCount() == _created - _freed);
            _churn.QueueFree();
        }
        else if (_frame == 106)
        {
            Finish();
        }
    }

    private void MakeAndDropWrappers()
    {
        for (int i = 0; i < WrappedCount; i++)
        {
            Node node = _wrapped.GetChild(i);
            _droppedWrappers.Add(new WeakReference(node));
            if ((string)node.Name != "W" + i)
            {
                Fail("wrapper_in_frame_" + _frame, "the node has another name");
            }
        }
    }

    // ---- Many nodes, names and paths are made and dropped while collections are forced ----

    private Node3D? _churn;
    private int _created;
    private int _freed;
    private int _wrong;

    private void ChurnNodes()
    {
        if (_churn == null)
        {
            _churn = new Node3D();
            _churn.Name = "Churn";
            AddChild(_churn);
        }
        // New Godot nodes whose C# wrappers are dropped at once: Godot keeps the nodes.
        for (int i = 0; i < 40; i++)
        {
            var node = new Node3D();
            node.Name = "N" + _created;
            node.Position = new Vector3(_created, 0f, 0f);
            _churn.AddChild(node);
            _created++;
        }
        // Wrap the oldest children again, check them, and free most.
        int count = _churn.GetChildCount();
        for (int i = 0; i < 30 && i < count; i++)
        {
            var child = (Node3D)_churn.GetChild(i);
            string name = child.Name;
            if (name.Length < 2 || name[0] != 'N' || (int)child.Position.X != int.Parse(name.Substring(1)))
            {
                _wrong++;
            }
            if (i < 25 && !child.IsQueuedForDeletion())
            {
                child.QueueFree();
                _freed++;
            }
        }
        // Names and paths that are never disposed: their finalizers release them.
        for (int i = 0; i < 100; i++)
        {
            var name = new StringName("garbage" + (i + _frame));
            var path = new NodePath("a/b" + i);
            if (name.IsEmpty || path.IsEmpty)
            {
                _wrong++;
            }
        }
        if (_frame % 5 == 0)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        else if (_frame % 5 == 2)
        {
            GC.Collect();
        }
    }
}

/// <summary>Throws in <c>_Ready</c>, which Godot calls.</summary>
public partial class ThrowsInReady : Node
{
    public bool ReadyRan;

    public override void _Ready()
    {
        ReadyRan = true;
        throw new InvalidOperationException("deliberate, thrown by the test objects.exception_in_ready_is_caught");
    }
}
