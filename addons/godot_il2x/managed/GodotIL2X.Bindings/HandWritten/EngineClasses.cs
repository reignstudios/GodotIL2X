// The engine classes the test scene needs, written by hand in the shape the
// bindings generator will write them. The generator replaces this file.
using System.ComponentModel;
using Godot.NativeInterop;

namespace Godot.NativeInterop
{
    internal static class EngineClasses
    {
        /// <summary>Lists the engine classes, base classes first.</summary>
        public static void Register()
        {
            GodotObject.s_classInfo = ClassRegistrar.RegisterEngineClass("Object", null, GodotObject.GodotAdopt);
            Node.s_classInfo = ClassRegistrar.RegisterEngineClass("Node", GodotObject.s_classInfo, Node.GodotAdopt);
            Node3D.s_classInfo = ClassRegistrar.RegisterEngineClass("Node3D", Node.s_classInfo, Node3D.GodotAdopt);
            VisualInstance3D.s_classInfo = ClassRegistrar.RegisterEngineClass("VisualInstance3D", Node3D.s_classInfo, VisualInstance3D.GodotAdopt);
            GeometryInstance3D.s_classInfo = ClassRegistrar.RegisterEngineClass("GeometryInstance3D", VisualInstance3D.s_classInfo, GeometryInstance3D.GodotAdopt);
            MeshInstance3D.s_classInfo = ClassRegistrar.RegisterEngineClass("MeshInstance3D", GeometryInstance3D.s_classInfo, MeshInstance3D.GodotAdopt);
        }
    }
}

namespace Godot
{
    [GodotClassName("Object")]
    public unsafe partial class GodotObject
    {
        internal static GodotObject GodotAdopt(nint nativePtr) => new GodotObject((void*)nativePtr, default);
    }

    [GodotClassName("Node")]
    public unsafe partial class Node : GodotObject
    {
        internal static new ClassInfo s_classInfo = null!;

        public Node()
        {
        }

        internal Node(void* nativePtr, AdoptTag tag)
            : base(nativePtr, tag)
        {
        }

        internal static new GodotObject GodotAdopt(nint nativePtr) => new Node((void*)nativePtr, default);

        [EditorBrowsable(EditorBrowsableState.Never)]
        protected internal override ClassInfo GetGodotClassInfo() => s_classInfo;

        [GodotVirtual("_process")]
        public virtual void _Process(double delta)
        {
        }

        [GodotVirtual("_ready")]
        public virtual void _Ready()
        {
        }
    }

    [GodotClassName("Node3D")]
    public unsafe partial class Node3D : Node
    {
        internal static new ClassInfo s_classInfo = null!;

        private static void* s_bind_rotate_y;

        public Node3D()
        {
        }

        internal Node3D(void* nativePtr, AdoptTag tag)
            : base(nativePtr, tag)
        {
        }

        internal static new GodotObject GodotAdopt(nint nativePtr) => new Node3D((void*)nativePtr, default);

        [EditorBrowsable(EditorBrowsableState.Never)]
        protected internal override ClassInfo GetGodotClassInfo() => s_classInfo;

        public void RotateY(float angle)
        {
            if (s_bind_rotate_y == null)
            {
                s_bind_rotate_y = ClassRegistrar.GetMethodBind("Node3D", "rotate_y", 373806689);
            }
            double arg0 = angle;
            void** arguments = stackalloc void*[1];
            arguments[0] = &arg0;
            Native.ObjectMethodBindPtrcall(s_bind_rotate_y, NativePtr, arguments, null);
        }
    }

    [GodotClassName("VisualInstance3D")]
    public unsafe partial class VisualInstance3D : Node3D
    {
        internal static new ClassInfo s_classInfo = null!;

        public VisualInstance3D()
        {
        }

        internal VisualInstance3D(void* nativePtr, AdoptTag tag)
            : base(nativePtr, tag)
        {
        }

        internal static new GodotObject GodotAdopt(nint nativePtr) => new VisualInstance3D((void*)nativePtr, default);

        [EditorBrowsable(EditorBrowsableState.Never)]
        protected internal override ClassInfo GetGodotClassInfo() => s_classInfo;
    }

    [GodotClassName("GeometryInstance3D")]
    public unsafe partial class GeometryInstance3D : VisualInstance3D
    {
        internal static new ClassInfo s_classInfo = null!;

        public GeometryInstance3D()
        {
        }

        internal GeometryInstance3D(void* nativePtr, AdoptTag tag)
            : base(nativePtr, tag)
        {
        }

        internal static new GodotObject GodotAdopt(nint nativePtr) => new GeometryInstance3D((void*)nativePtr, default);

        [EditorBrowsable(EditorBrowsableState.Never)]
        protected internal override ClassInfo GetGodotClassInfo() => s_classInfo;
    }

    [GodotClassName("MeshInstance3D")]
    public unsafe partial class MeshInstance3D : GeometryInstance3D
    {
        internal static new ClassInfo s_classInfo = null!;

        public MeshInstance3D()
        {
        }

        internal MeshInstance3D(void* nativePtr, AdoptTag tag)
            : base(nativePtr, tag)
        {
        }

        internal static new GodotObject GodotAdopt(nint nativePtr) => new MeshInstance3D((void*)nativePtr, default);

        [EditorBrowsable(EditorBrowsableState.Never)]
        protected internal override ClassInfo GetGodotClassInfo() => s_classInfo;
    }
}
