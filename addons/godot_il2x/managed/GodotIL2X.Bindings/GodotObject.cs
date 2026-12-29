using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// Base of every Godot class in C#: Godot's <c>Object</c>.
///
/// A C# object of this type is tied to one object inside Godot. There are two kinds:
/// <list type="bullet">
/// <item>An instance of a C# node class (a class registered with Godot). It holds
/// the state of that node, so it lives exactly as long as the Godot object.</item>
/// <item>A wrapper of an object of an engine class. It has no state of its own.
/// When the garbage collector drops it, a new one is made on demand.</item>
/// </list>
/// Objects that are not reference counted, such as nodes, belong to Godot: free
/// them with <see cref="Free"/> or by removing them from the scene, as in GDScript.
/// </summary>
public unsafe partial class GodotObject : IDisposable
{
    /// <summary>Picks the constructor that wraps an object Godot already has.</summary>
    internal readonly struct AdoptTag
    {
    }

    // Hash of Object.notification in extension_api.json.
    private const long NotificationHash = 4023243586;

    internal static ClassInfo s_classInfo = null!;
    private static void* s_notificationBind;

    // Set while Godot asks for an instance of a C# node class: the constructor of
    // that class must not send the "postinitialize" notification, the caller does.
    [ThreadStatic]
    private static ClassInfo? t_engineCreating;

    // The tie of the wrapper being made, for BindingCreate.
    [ThreadStatic]
    private static nint t_pendingBinding;

    private void* _ptr;
    private ulong _instanceId;
    // Weak: lets Godot find this C# object from its own object.
    private GCHandle _bindingHandle;
    // Strong, C# node classes only: keeps this object alive as long as the Godot object.
    private GCHandle _instanceHandle;

    /// <summary>Creates the Godot object together with the C# object.</summary>
    public GodotObject()
    {
        ClassInfo? info = GetGodotClassInfo();
        if (info == null)
        {
            throw new InvalidOperationException("Godot objects can be created only after Godot has initialized the extension.");
        }

        nint engineName = info.EngineClass.NativeName;
        void* ptr = Native.ClassdbConstructObject3(&engineName);
        if (ptr == null)
        {
            throw new InvalidOperationException("Godot cannot create an object of the class " + info.EngineClass.Name + ".");
        }
        _ptr = ptr;
        _instanceId = Native.ObjectGetInstanceId(ptr);

        if (info.IsExtension)
        {
            _instanceHandle = GCHandle.Alloc(this, GCHandleType.Normal);
            nint className = info.NativeName;
            Native.ObjectSetInstance(ptr, &className, (void*)GCHandle.ToIntPtr(_instanceHandle));
        }
        _bindingHandle = GCHandle.Alloc(this, GCHandleType.Weak);
        SetBinding();

        if (ReferenceEquals(t_engineCreating, info))
        {
            t_engineCreating = null;
        }
        else
        {
            SendNotification((int)NotificationPostinitialize);
        }
    }

    /// <summary>Wraps an object that exists inside Godot.</summary>
    internal GodotObject(void* nativePtr, AdoptTag tag)
    {
        _ptr = nativePtr;
        _instanceId = Native.ObjectGetInstanceId(nativePtr);

        void* existing = Native.ObjectGetInstanceBinding(nativePtr, Native.Library, null);
        if (existing != null)
        {
            // The earlier wrapper was collected and its release is still queued:
            // take its place. The queued release sees a live target and does nothing.
            _bindingHandle = GCHandle.FromIntPtr((nint)existing);
            _bindingHandle.Target = this;
        }
        else
        {
            // object_set_instance_binding is only for an object that was just made.
            // An object that lived before gets its tie through the create callback.
            _bindingHandle = GCHandle.Alloc(this, GCHandleType.Weak);
            GDExtensionInstanceBindingCallbacks callbacks;
            callbacks.CreateCallback = &BindingCreate;
            callbacks.FreeCallback = &BindingFree;
            callbacks.ReferenceCallback = &BindingReference;
            t_pendingBinding = GCHandle.ToIntPtr(_bindingHandle);
            Native.ObjectGetInstanceBinding(nativePtr, Native.Library, &callbacks);
            t_pendingBinding = 0;
        }
    }

    /// <summary>
    /// The class Godot knows this object as. Overridden by generated code in
    /// every engine class and every C# node class; not meant to be called.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    protected internal virtual ClassInfo GetGodotClassInfo() => s_classInfo;

    /// <summary>Address of the Godot object. Throws when it was freed.</summary>
    internal void* NativePtr
    {
        get
        {
            if (_ptr == null)
            {
                throw new ObjectDisposedException(GetType().Name, "The Godot object was freed.");
            }
            return _ptr;
        }
    }

    /// <summary>The address to pass for an object argument: null stays null.</summary>
    internal static void* GetPtr(GodotObject? instance) => instance == null ? null : instance.NativePtr;

    /// <summary>The address, or null for no object and for an object that was freed.</summary>
    internal static void* GetPtrOrNull(GodotObject? instance) => instance == null ? null : instance._ptr;

    /// <summary>False for null and for an object whose Godot object was freed.</summary>
    public static bool IsInstanceValid(GodotObject? instance) => instance != null && instance._ptr != null;

    /// <summary>
    /// Destroys the Godot object now. For a node, <c>QueueFree</c> is the safe
    /// choice while it is in the scene tree.
    /// </summary>
    public void Free()
    {
        Native.ObjectDestroy(NativePtr);
    }

    /// <summary>
    /// Lets go of the Godot object without destroying it. For a wrapper of an
    /// engine object this drops the tie now instead of at the next collection.
    /// An instance of a C# node class stays tied until Godot frees the node.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_ptr == null || _instanceHandle.IsAllocated)
        {
            return;
        }
        if (ExtensionMain.IsMainThread)
        {
            // Godot answers with BindingFree, which clears _ptr and frees the handle.
            Native.ObjectFreeInstanceBinding(_ptr, Native.Library);
        }
        else
        {
            _bindingHandle.Target = null;
            ReleaseQueue.AddObjectBinding(_instanceId);
            _ptr = null;
        }
    }

    ~GodotObject()
    {
        // Runs on the runtime's finalizer thread: only queue, never call Godot.
        if (_ptr != null && !_instanceHandle.IsAllocated)
        {
            ReleaseQueue.AddObjectBinding(_instanceId);
        }
    }

    // ---- Called by the registrar and the release queue ----

    /// <summary>Godot asks for a new instance of a C# node class.</summary>
    internal static void* CreateForEngine(ClassInfo info, bool notifyPostinitialize)
    {
        GodotObject instance;
        t_engineCreating = info;
        try
        {
            instance = info.Factory!();
        }
        finally
        {
            t_engineCreating = null;
        }
        if (notifyPostinitialize)
        {
            instance.SendNotification((int)NotificationPostinitialize);
        }
        return instance._ptr;
    }

    /// <summary>Godot destroyed the object of a C# node class instance.</summary>
    internal static void InstanceFreed(void* instance)
    {
        GCHandle handle = GCHandle.FromIntPtr((nint)instance);
        if (handle.Target is GodotObject target)
        {
            target._ptr = null;
            target._instanceHandle = default;
        }
        handle.Free();
    }

    /// <summary>The C# instance behind the pointer given to object_set_instance.</summary>
    internal static GodotObject? FromInstanceHandle(void* instance)
    {
        return GCHandle.FromIntPtr((nint)instance).Target as GodotObject;
    }

    /// <summary>
    /// The C# object of a Godot object: the existing one, or a new wrapper of the
    /// most specific class these bindings know.
    /// </summary>
    internal static GodotObject? FromNative(void* nativePtr)
    {
        if (nativePtr == null)
        {
            return null;
        }
        void* binding = Native.ObjectGetInstanceBinding(nativePtr, Native.Library, null);
        if (binding != null && GCHandle.FromIntPtr((nint)binding).Target is GodotObject existing)
        {
            return existing;
        }
        ClassInfo info = ClassRegistrar.FindEngineClass(nativePtr);
        return info.Adopt!((nint)nativePtr);
    }

    /// <summary>
    /// A wrapper was collected. Unless Godot freed the object meanwhile, or a new
    /// wrapper took over, remove the tie that pointed to it.
    /// </summary>
    internal static void ReleaseDeadBinding(ulong instanceId)
    {
        void* nativePtr = Native.ObjectGetInstanceFromId(instanceId);
        if (nativePtr == null)
        {
            return;
        }
        void* binding = Native.ObjectGetInstanceBinding(nativePtr, Native.Library, null);
        if (binding != null && GCHandle.FromIntPtr((nint)binding).Target == null)
        {
            Native.ObjectFreeInstanceBinding(nativePtr, Native.Library);
        }
    }

    // ---- The tie from the Godot object to this C# object ----

    private void SetBinding()
    {
        GDExtensionInstanceBindingCallbacks callbacks;
        callbacks.CreateCallback = null;
        callbacks.FreeCallback = &BindingFree;
        callbacks.ReferenceCallback = &BindingReference;
        Native.ObjectSetInstanceBinding(_ptr, Native.Library, (void*)GCHandle.ToIntPtr(_bindingHandle), &callbacks);
    }

    /// <summary>Godot asks for the tie of an object that has none: the one the wrapper just made.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void* BindingCreate(void* token, void* instance)
    {
        return (void*)t_pendingBinding;
    }

    /// <summary>Godot destroys the object, or the tie was removed on request.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void BindingFree(void* token, void* instance, void* binding)
    {
        try
        {
            GCHandle handle = GCHandle.FromIntPtr((nint)binding);
            if (handle.Target is GodotObject target)
            {
                target._ptr = null;
                target._bindingHandle = default;
            }
            handle.Free();
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the release of an object");
        }
    }

    /// <summary>Only asked for reference counted objects, which these bindings do not wrap yet.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte BindingReference(void* token, void* binding, byte reference)
    {
        return 1;
    }

    private void SendNotification(int what)
    {
        if (s_notificationBind == null)
        {
            s_notificationBind = ClassRegistrar.GetMethodBind("Object", "notification", NotificationHash);
        }
        long whatValue = what;
        byte reversed = 0;
        void** arguments = stackalloc void*[2];
        arguments[0] = &whatValue;
        arguments[1] = &reversed;
        Native.ObjectMethodBindPtrcall(s_notificationBind, _ptr, arguments, null);
    }
}
