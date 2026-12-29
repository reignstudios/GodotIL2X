using System;
using System.Collections.Generic;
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
/// <item>An instance of a C# class registered with Godot. It holds the state of
/// that object, so it lives as long as Godot needs the Godot object.</item>
/// <item>A wrapper of an object of an engine class. It has no state of its own.
/// When the garbage collector drops it, a new one is made on demand.</item>
/// </list>
/// Who owns the Godot object depends on its class:
/// <list type="bullet">
/// <item>Objects that are not reference counted, such as nodes, belong to Godot:
/// free them with <see cref="Free"/> or by removing them from the scene, as in
/// GDScript.</item>
/// <item>Reference counted objects (<c>RefCounted</c>, which includes every
/// <c>Resource</c>) live while something refers to them. The C# object holds one
/// reference, and gives it back in <see cref="Dispose()"/> or after the collector
/// dropped the C# object.</item>
/// </list>
/// </summary>
public unsafe partial class GodotObject : IDisposable
{
    /// <summary>Picks the constructor that wraps an object Godot already has.</summary>
    internal readonly struct AdoptTag
    {
    }

    internal static ClassInfo s_classInfo = null!;
    private static void* s_notificationBind;
    private static void* s_toStringBind;
    private static void* s_referenceBind;
    private static void* s_unreferenceBind;
    private static void* s_referenceCountBind;

    // Every Godot object that has a tie to a C# object, with whether it is reference
    // counted. At shutdown the ties that are left are removed, so that Godot does not
    // call C# afterwards and no reference of a C# object keeps a Godot object alive.
    private static readonly object s_tiesLock = new object();
    private static readonly Dictionary<nint, bool> s_ties = new Dictionary<nint, bool>();

    // Set while Godot asks for an instance of a C# class: the constructor of that
    // class must not send the "postinitialize" notification, the caller does.
    [ThreadStatic]
    private static ClassInfo? t_engineCreating;

    // The tie of the wrapper being made, for BindingCreate.
    [ThreadStatic]
    private static nint t_pendingBinding;

    // Set while a C# object is made for a Godot object that exists already: a script is
    // attached to it, or the editor loaded the extension again. The constructor of that
    // class takes this object instead of asking Godot for a new one.
    [ThreadStatic]
    private static ClassInfo? t_adoptInfo;
    [ThreadStatic]
    private static void* t_adoptPtr;

    private const byte DetachedReplaced = 1;
    private const byte DetachedScriptRemoved = 2;

    private void* _ptr;
    private ulong _instanceId;
    // Weak: lets Godot find this C# object from its own object.
    private GCHandle _bindingHandle;
    // Weak, instances of C# classes only: what Godot passes when it calls the instance.
    private GCHandle _instanceHandle;
    // Strong, instances of C# classes only: keeps this object, which has the state,
    // alive while Godot needs it. A node: until Godot frees it. A reference counted
    // object: while something in Godot refers to it besides this C# object.
    private GCHandle _selfHandle;
    private bool _isRefCounted;
    // A wrapper that was made while the release of an earlier, collected wrapper of
    // the same object was still queued: it took over that wrapper's tie and reference.
    private bool _tookOverTie;
    // Why this C# object stands for nothing although the Godot object may live: see NativePtr.
    private byte _detached;
    // An object that is the instance of a C# script: the script and its language.
    private ScriptTie? _scriptTie;
    // An instance of a script: Godot has said that it destroys the object.
    private bool _predelete;
    // The C# object of a script that took the place of this one.
    private GodotObject? _replacement;

    /// <summary>
    /// The names inside Godot of the methods a C# class gives to Godot with [Export], for
    /// <c>Call</c>, <c>CallDeferred</c> and <c>new Callable(obj, MethodName.X)</c>. The source
    /// generator writes one into every registered C# class. (Classes of the engine have none:
    /// their methods are called directly.)
    /// </summary>
    public class MethodName
    {
    }

    /// <summary>The names inside Godot of the exported properties of a C# class, for <c>Get</c> and <c>Set</c>.</summary>
    public class PropertyName
    {
    }

    /// <summary>Creates the Godot object together with the C# object.</summary>
    public GodotObject()
    {
        ClassInfo? info = GetGodotClassInfo();
        if (info == null)
        {
            throw new InvalidOperationException("Godot does not know the class " + GetType().Name + " now: objects can be created only after Godot has initialized the extension, and a class of the editor only in the editor.");
        }
        if (t_adoptPtr != null && ReferenceEquals(t_adoptInfo, info))
        {
            void* existing = t_adoptPtr;
            t_adoptPtr = null;
            t_adoptInfo = null;
            Adopt(info, existing);
            return;
        }

        nint engineName = info.EngineClass.NativeName;
        void* ptr = Native.ClassdbConstructObject3(&engineName);
        if (ptr == null)
        {
            throw new InvalidOperationException("Godot cannot create an object of the class " + info.EngineClass.Name + ".");
        }
        _ptr = ptr;
        _instanceId = Native.ObjectGetInstanceId(ptr);
        _isRefCounted = info.EngineClass.IsRefCounted;

        if (info.IsExtension)
        {
            _instanceHandle = GCHandle.Alloc(this, GCHandleType.Weak);
            _selfHandle = GCHandle.Alloc(this, GCHandleType.Normal);
            nint className = info.NativeName;
            Native.ObjectSetInstance(ptr, &className, (void*)GCHandle.ToIntPtr(_instanceHandle));
        }
        _bindingHandle = GCHandle.Alloc(this, GCHandleType.Weak);
        GDExtensionInstanceBindingCallbacks callbacks;
        callbacks.CreateCallback = null;
        callbacks.FreeCallback = &BindingFree;
        callbacks.ReferenceCallback = &BindingReference;
        Native.ObjectSetInstanceBinding(ptr, Native.Library, (void*)GCHandle.ToIntPtr(_bindingHandle), &callbacks);
        AddTie(ptr, _isRefCounted);
        if (info.Rpcs != null)
        {
            ClassRegistrar.ConfigureRpcs(this, info.Rpcs);
        }

        bool notify = true;
        if (ReferenceEquals(t_engineCreating, info))
        {
            t_engineCreating = null;
            notify = false;
        }
        if (notify)
        {
            SendNotification((int)NotificationPostinitialize);
        }
        if (_isRefCounted && info.IsExtension)
        {
            // A new reference counted object comes with one reference, which is this C#
            // object's. While it is the only one, Godot must not hold this object alive.
            UpdateSelfHandle();
        }
    }

    /// <summary>Wraps an object that exists inside Godot. The caller (<see cref="Wrap"/>) settles the reference.</summary>
    internal GodotObject(void* nativePtr, AdoptTag tag)
    {
        _ptr = nativePtr;
        _instanceId = Native.ObjectGetInstanceId(nativePtr);
        _isRefCounted = GetGodotClassInfo().IsRefCounted;

        void* existing = Native.ObjectGetInstanceBinding(nativePtr, Native.Library, null);
        if (existing != null)
        {
            // The earlier wrapper was collected and its release is still queued:
            // take its place. The queued release sees a live target and does nothing.
            _bindingHandle = GCHandle.FromIntPtr((nint)existing);
            _bindingHandle.Target = this;
            _tookOverTie = true;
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
            AddTie(nativePtr, _isRefCounted);
        }
    }

    /// <summary>
    /// The class Godot knows this object as. Overridden by generated code in
    /// every engine class and every C# class registered with Godot; not meant to be called.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    protected internal virtual ClassInfo GetGodotClassInfo() => s_classInfo;

    /// <summary>
    /// The body of the constructor for a Godot object that exists already. This C# object becomes
    /// the C# object of it: an earlier wrapper of the object stands for nothing from now on.
    /// </summary>
    private void Adopt(ClassInfo info, void* nativePtr)
    {
        _ptr = nativePtr;
        _instanceId = Native.ObjectGetInstanceId(nativePtr);
        _isRefCounted = info.EngineClass.IsRefCounted;
        _instanceHandle = GCHandle.Alloc(this, GCHandleType.Weak);
        _selfHandle = GCHandle.Alloc(this, GCHandleType.Normal);

        void* existing = Native.ObjectGetInstanceBinding(nativePtr, Native.Library, null);
        if (existing != null)
        {
            // Take the place of the wrapper, with its tie and, for a reference counted object, its reference.
            GCHandle handle = GCHandle.FromIntPtr((nint)existing);
            if (handle.Target is GodotObject earlier)
            {
                earlier._ptr = null;
                earlier._bindingHandle = default;
                earlier._detached = DetachedReplaced;
                // Code that still has the earlier object keeps the new one alive with it: a reference
                // counted object would otherwise go with the next collection, before anyone asked for it.
                earlier._replacement = this;
            }
            handle.Target = this;
            _bindingHandle = handle;
        }
        else
        {
            _bindingHandle = GCHandle.Alloc(this, GCHandleType.Weak);
            GDExtensionInstanceBindingCallbacks callbacks;
            callbacks.CreateCallback = &BindingCreate;
            callbacks.FreeCallback = &BindingFree;
            callbacks.ReferenceCallback = &BindingReference;
            t_pendingBinding = GCHandle.ToIntPtr(_bindingHandle);
            Native.ObjectGetInstanceBinding(nativePtr, Native.Library, &callbacks);
            t_pendingBinding = 0;
            AddTie(nativePtr, _isRefCounted);
            if (_isRefCounted)
            {
                Reference(nativePtr);
            }
        }
        if (_isRefCounted)
        {
            UpdateSelfHandle();
        }
    }

    /// <summary>Runs the constructor of a C# class for a Godot object that exists already.</summary>
    private static GodotObject ConstructAdopting(ClassInfo info, void* nativePtr)
    {
        if (info.Factory == null)
        {
            throw new InvalidOperationException("The C# class " + info.Name + " is abstract: no object of it can be made.");
        }
        t_adoptInfo = info;
        t_adoptPtr = nativePtr;
        try
        {
            return info.Factory();
        }
        finally
        {
            t_adoptInfo = null;
            t_adoptPtr = null;
        }
    }

    /// <summary>The editor loaded the extension again: the new C# object of an instance of a C# class that stayed.</summary>
    internal static void* RecreateForEngine(ClassInfo info, void* nativePtr)
    {
        GodotObject instance = ConstructAdopting(info, nativePtr);
        return (void*)GCHandle.ToIntPtr(instance._instanceHandle);
    }

    /// <summary>
    /// A C# script is attached to a Godot object: makes the C# object of the script's class for it.
    /// Returns what Godot passes when it calls the script instance.
    /// </summary>
    internal static void* CreateScriptObject(ClassInfo info, void* nativePtr, ScriptTie tie)
    {
        GodotObject instance = ConstructAdopting(info, nativePtr);
        instance._scriptTie = tie;
        return (void*)GCHandle.ToIntPtr(instance._instanceHandle);
    }

    /// <summary>The script this object is the instance of, or null.</summary>
    internal ScriptTie? ScriptTie => _scriptTie;

    /// <summary>True for an object that holds the state of a C# class: an instance of a C# class or of a C# script.</summary>
    internal static bool HoldsState(GodotObject instance) => instance._instanceHandle.IsAllocated;

    /// <summary>
    /// Godot dropped the script instance: the script was taken off the object, another one was
    /// set, or the object is destroyed. The C# object stands for nothing from now on. Where the
    /// Godot object lives on, the tie is given back at the end of the frame: not here, inside
    /// Godot's own handling of the object.
    /// </summary>
    internal void MarkPredelete()
    {
        _predelete = true;
    }

    internal static void ScriptInstanceFreed(void* instance)
    {
        GCHandle handle = GCHandle.FromIntPtr((nint)instance);
        if (handle.Target is GodotObject target)
        {
            lock (s_tiesLock)
            {
                if (target._selfHandle.IsAllocated)
                {
                    target._selfHandle.Free();
                    target._selfHandle = default;
                }
                target._instanceHandle = default;
            }
            target._scriptTie = null;
            if (target._ptr != null)
            {
                target._ptr = null;
                // Godot told the instance that the object is destroyed, or only the script goes.
                target._detached = target._predelete ? (byte)0 : DetachedScriptRemoved;
                if (target._bindingHandle.IsAllocated)
                {
                    target._bindingHandle.Target = null;
                    target._bindingHandle = default;
                }
                ReleaseQueue.AddObjectBinding(target._instanceId);
            }
        }
        handle.Free();
    }

    /// <summary>Address of the Godot object. Throws when it was freed.</summary>
    internal void* NativePtr
    {
        get
        {
            if (_ptr == null)
            {
                ThrowNoObject();
            }
            return _ptr;
        }
    }

    private void ThrowNoObject()
    {
        if (_detached == DetachedReplaced)
        {
            throw new ObjectDisposedException(GetType().Name, "A C# script was attached to the Godot object, and the C# object of the script took the place of this one. Get it from Godot again, for example with GodotObject.InstanceFromId.");
        }
        if (_detached == DetachedScriptRemoved)
        {
            throw new ObjectDisposedException(GetType().Name, "The C# script was taken off the Godot object, so this C# object stands for nothing any more. Get the object from Godot again, for example with GodotObject.InstanceFromId.");
        }
        throw new ObjectDisposedException(GetType().Name, "The Godot object was freed.");
    }

    /// <summary>
    /// The address of the Godot object, for a struct of the engine that holds one (the field
    /// "Collider" of a ray result). Throws when the object was freed.
    /// </summary>
    public nint NativeInstance => (nint)NativePtr;

    /// <summary>The address to pass for an object argument: null stays null.</summary>
    internal static void* GetPtr(GodotObject? instance) => instance == null ? null : instance.NativePtr;

    /// <summary>The address, or null for no object and for an object that was freed.</summary>
    internal static void* GetPtrOrNull(GodotObject? instance) => instance == null ? null : instance._ptr;

    internal static bool IsRefCountedObject(GodotObject instance) => instance._isRefCounted;

    /// <summary>False for null and for an object whose Godot object was freed.</summary>
    public static bool IsInstanceValid(GodotObject? instance) => instance != null && instance._ptr != null;

    /// <summary>True while Godot has an object with this instance id.</summary>
    public static bool IsInstanceIdValid(ulong id) => Native.ObjectGetInstanceFromId(id) != null;

    /// <summary>The object with this instance id, or null when it was freed.</summary>
    public static GodotObject? InstanceFromId(ulong id) => FromNativePtr(Native.ObjectGetInstanceFromId(id));

    /// <summary>
    /// Destroys the Godot object now. For a node, <c>QueueFree</c> is the safe
    /// choice while it is in the scene tree. A reference counted object cannot be
    /// freed this way: it goes when nothing refers to it any more.
    /// </summary>
    public void Free()
    {
        void* ptr = NativePtr;
        if (_isRefCounted)
        {
            throw new InvalidOperationException("A reference counted object cannot be freed: it is freed when nothing refers to it any more. Use Dispose to give up the reference of this C# object.");
        }
        Native.ObjectDestroy(ptr);
    }

    /// <summary>
    /// Lets go of the Godot object. A wrapper of an engine object drops its tie now
    /// instead of at the next collection; when the object is reference counted, that
    /// gives up the wrapper's reference, and the object is freed if it was the last.
    /// An object that is not reference counted is not destroyed.
    ///
    /// An instance of a C# class stays tied while Godot needs the object: a node until
    /// Godot frees it, a reference counted object while anything in Godot refers to it.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        if (_ptr == null)
        {
            GC.SuppressFinalize(this);
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        void* ptr = _ptr;
        if (ptr == null)
        {
            return;
        }
        if (_instanceHandle.IsAllocated)
        {
            // An instance of a C# class holds state. It may only go when Godot has no use for the object.
            if (_isRefCounted && ExtensionMain.IsMainThread && ReferenceCount(ptr) == 1)
            {
                ReleaseTie(ptr, true);
            }
            return;
        }
        if (ExtensionMain.IsMainThread)
        {
            // Godot answers with BindingFree, which clears _ptr and frees the handle.
            ReleaseTie(ptr, _isRefCounted);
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
        if (_ptr != null)
        {
            ReleaseQueue.AddObjectBinding(_instanceId);
        }
    }

    // ---- Called by the registrar and the release queue ----

    /// <summary>Godot asks for a new instance of a C# class.</summary>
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
        void* ptr = instance._ptr;
        if (instance._isRefCounted)
        {
            // Godot takes over one reference of the object it asked for. The C# object keeps its own.
            Reference(ptr);
        }
        GC.KeepAlive(instance);
        return ptr;
    }

    /// <summary>Godot destroyed the object of an instance of a C# class.</summary>
    internal static void InstanceFreed(void* instance)
    {
        GCHandle handle = GCHandle.FromIntPtr((nint)instance);
        if (handle.Target is GodotObject target)
        {
            target._ptr = null;
            target._instanceHandle = default;
            lock (s_tiesLock)
            {
                if (target._selfHandle.IsAllocated)
                {
                    target._selfHandle.Free();
                    target._selfHandle = default;
                }
            }
        }
        handle.Free();
    }

    /// <summary>
    /// Gives back the reference that the typed result of a method held (see
    /// <see cref="GodotMarshal.WriteObject"/>) once the result was copied into a Variant.
    /// </summary>
    internal static void ReleaseResultReference(void* nativePtr)
    {
        if (nativePtr == null)
        {
            return;
        }
        bool isRefCounted;
        lock (s_tiesLock)
        {
            s_ties.TryGetValue((nint)nativePtr, out isRefCounted);
        }
        if (isRefCounted)
        {
            Unreference(nativePtr);
        }
    }

    /// <summary>The C# instance behind the pointer given to object_set_instance.</summary>
    internal static GodotObject? FromInstanceHandle(void* instance)
    {
        return GCHandle.FromIntPtr((nint)instance).Target as GodotObject;
    }

    /// <summary>The engine's singleton of that name.</summary>
    internal static GodotObject GodotSingleton(string name)
    {
        nint nativeName = Marshalling.NewStringName(name);
        void* ptr = Native.GlobalGetSingleton(&nativeName);
        Marshalling.DestroyStringName(nativeName);
        GodotObject? singleton = FromNativePtr(ptr);
        if (singleton == null)
        {
            throw new InvalidOperationException("Godot has no singleton named " + name + " now.");
        }
        return singleton;
    }

    /// <summary>
    /// The C# object of a Godot object: the existing one, or a new wrapper of the
    /// most specific class these bindings know. The address is borrowed: when the
    /// object is reference counted, a new wrapper takes a reference of its own.
    /// </summary>
    internal static GodotObject? FromNativePtr(void* nativePtr) => Wrap(nativePtr, false);

    /// <summary>
    /// As <see cref="FromNativePtr"/>, for an address that came with a reference the
    /// caller owns (what a method of Godot returns for a reference counted class):
    /// the wrapper takes that reference over, or gives it back when it has one already.
    /// </summary>
    internal static GodotObject? FromNativePtrOwned(void* nativePtr) => Wrap(nativePtr, true);

    private static GodotObject? Wrap(void* nativePtr, bool ownsReference)
    {
        if (nativePtr == null)
        {
            return null;
        }
        void* binding = Native.ObjectGetInstanceBinding(nativePtr, Native.Library, null);
        if (binding != null && GCHandle.FromIntPtr((nint)binding).Target is GodotObject existing)
        {
            if (ownsReference)
            {
                // The C# object holds a reference already, so this cannot be the last one.
                Unreference(nativePtr);
            }
            return existing;
        }
        ClassInfo info = ClassRegistrar.FindEngineClass(nativePtr);
        GodotObject created = info.Adopt!((nint)nativePtr);
        if (created._isRefCounted)
        {
            if (created._tookOverTie)
            {
                if (ownsReference)
                {
                    Unreference(nativePtr);
                }
            }
            else if (!ownsReference)
            {
                Reference(nativePtr);
            }
        }
        else if (ownsReference)
        {
            // The bindings do not know the class as reference counted, but Godot gave a reference: give it back.
            Unreference(nativePtr);
        }
        return created;
    }

    /// <summary>
    /// A C# object was collected. Unless Godot freed the object meanwhile, or a new
    /// wrapper took over, remove the tie that pointed to it and give up its reference.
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
            bool isRefCounted;
            lock (s_tiesLock)
            {
                s_ties.TryGetValue((nint)nativePtr, out isRefCounted);
            }
            ReleaseTie(nativePtr, isRefCounted);
        }
    }

    /// <summary>
    /// At shutdown: removes every tie that is left and gives up the references of the
    /// C# objects, so that Godot does not call C# afterwards and frees what only C# held.
    /// </summary>
    internal static void ReleaseAllTies()
    {
        KeyValuePair<nint, bool>[] ties;
        lock (s_tiesLock)
        {
            ties = new KeyValuePair<nint, bool>[s_ties.Count];
            int index = 0;
            foreach (KeyValuePair<nint, bool> tie in s_ties)
            {
                ties[index++] = tie;
            }
        }
        for (int i = 0; i < ties.Length; i++)
        {
            bool stillThere;
            lock (s_tiesLock)
            {
                stillThere = s_ties.ContainsKey(ties[i].Key);
            }
            if (stillThere)
            {
                ReleaseTie((void*)ties[i].Key, ties[i].Value);
            }
        }
    }

    /// <summary>
    /// As <see cref="ReleaseAllTies"/>, for the instances of the C# classes that were registered
    /// from the given one on (the classes of the editor, which go before the others).
    /// </summary>
    internal static void ReleaseInstanceTies(int firstExtensionIndex)
    {
        KeyValuePair<nint, bool>[] ties;
        lock (s_tiesLock)
        {
            ties = new KeyValuePair<nint, bool>[s_ties.Count];
            int index = 0;
            foreach (KeyValuePair<nint, bool> tie in s_ties)
            {
                ties[index++] = tie;
            }
        }
        for (int i = 0; i < ties.Length; i++)
        {
            bool stillThere;
            lock (s_tiesLock)
            {
                stillThere = s_ties.ContainsKey(ties[i].Key);
            }
            if (!stillThere)
            {
                continue;
            }
            void* binding = Native.ObjectGetInstanceBinding((void*)ties[i].Key, Native.Library, null);
            if (binding != null && GCHandle.FromIntPtr((nint)binding).Target is GodotObject target && target._instanceHandle.IsAllocated)
            {
                ClassInfo info = target.GetGodotClassInfo();
                if (info.IsExtension && info.ExtensionIndex >= firstExtensionIndex)
                {
                    ReleaseTie((void*)ties[i].Key, ties[i].Value);
                }
            }
        }
    }

    /// <summary>The number of Godot objects that are tied to a C# object now.</summary>
    internal static int TieCount
    {
        get
        {
            lock (s_tiesLock)
            {
                return s_ties.Count;
            }
        }
    }

    // ---- The tie from the Godot object to this C# object ----

    private static void AddTie(void* nativePtr, bool isRefCounted)
    {
        lock (s_tiesLock)
        {
            s_ties[(nint)nativePtr] = isRefCounted;
        }
    }

    /// <summary>
    /// Removes the tie (Godot answers with BindingFree) and, for a reference counted
    /// object, gives up the reference that went with it. Godot's main thread only.
    /// </summary>
    private static void ReleaseTie(void* nativePtr, bool isRefCounted)
    {
        Native.ObjectFreeInstanceBinding(nativePtr, Native.Library);
        if (isRefCounted && Unreference(nativePtr))
        {
            // That was the last reference: the object goes, as it does when Godot's own last reference ends.
            Native.ObjectDestroy(nativePtr);
        }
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
            lock (s_tiesLock)
            {
                s_ties.Remove((nint)instance);
            }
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

    /// <summary>
    /// Godot tells that the reference count of an object with a tie changed, and asks
    /// whether the object may die when the count is zero. It may: a C# object never
    /// stands in the way, it holds a reference of its own while it wants the object.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte BindingReference(void* token, void* binding, byte reference)
    {
        return 1;
    }

    // ---- Reference counting ----

    /// <summary>
    /// Godot tells that the reference count of an instance of a C# class went up to
    /// two or down to one or zero. Called by the registrar, on any thread.
    /// </summary>
    internal static void InstanceReferenceChanged(void* instance)
    {
        if (GCHandle.FromIntPtr((nint)instance).Target is GodotObject target)
        {
            target.UpdateSelfHandle();
        }
    }

    /// <summary>
    /// Holds this object strongly while Godot refers to the Godot object too, and only
    /// weakly while this C# object's own reference is the last: then the collector may
    /// take it, and the Godot object goes with it.
    /// </summary>
    private void UpdateSelfHandle()
    {
        lock (s_tiesLock)
        {
            void* ptr = _ptr;
            if (ptr == null || !_instanceHandle.IsAllocated)
            {
                return;
            }
            bool godotRefersToo = ReferenceCount(ptr) > 1;
            if (godotRefersToo)
            {
                if (!_selfHandle.IsAllocated)
                {
                    _selfHandle = GCHandle.Alloc(this, GCHandleType.Normal);
                }
            }
            else if (_selfHandle.IsAllocated)
            {
                _selfHandle.Free();
                _selfHandle = default;
            }
        }
    }

    /// <summary>Takes one more reference.</summary>
    internal static void Reference(void* nativePtr)
    {
        if (s_referenceBind == null)
        {
            s_referenceBind = ClassRegistrar.GetMethodBind("RefCounted", "reference", EngineClasses.RefCountedReferenceHash);
        }
        byte result = 0;
        Native.ObjectMethodBindPtrcall(s_referenceBind, nativePtr, null, &result);
    }

    /// <summary>Gives up a reference. True when it was the last one: the caller then destroys the object.</summary>
    internal static bool Unreference(void* nativePtr)
    {
        if (s_unreferenceBind == null)
        {
            s_unreferenceBind = ClassRegistrar.GetMethodBind("RefCounted", "unreference", EngineClasses.RefCountedUnreferenceHash);
        }
        byte result = 0;
        Native.ObjectMethodBindPtrcall(s_unreferenceBind, nativePtr, null, &result);
        return result != 0;
    }

    private static long ReferenceCount(void* nativePtr)
    {
        if (s_referenceCountBind == null)
        {
            s_referenceCountBind = ClassRegistrar.GetMethodBind("RefCounted", "get_reference_count", EngineClasses.RefCountedGetReferenceCountHash);
        }
        long result = 0;
        Native.ObjectMethodBindPtrcall(s_referenceCountBind, nativePtr, null, &result);
        return result;
    }

    /// <summary>What Godot's <c>str()</c> gives for the object, such as "Box:&lt;MeshInstance3D#123&gt;".</summary>
    // ---- Signals ----

    /// <summary>
    /// Waits for one emit of a signal of <paramref name="source"/>:
    /// <c>await ToSignal(timer, Timer.SignalName.Timeout);</c>. The method continues inside the
    /// emit, on the thread that emits, and gets the arguments of the signal. It never continues
    /// when <paramref name="source"/> or this object is freed first.
    /// </summary>
    public SignalAwaiter ToSignal(GodotObject source, StringName signal)
    {
        return new SignalAwaiter(source, signal, this);
    }

    /// <summary>What <c>+=</c> on the event of a signal does. For generated code.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    protected internal void GodotConnectEvent(StringName signal, Callable callable)
    {
        Connect(signal, callable);
    }

    /// <summary>What <c>-=</c> on the event of a signal does: nothing when the handler is not connected. For generated code.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    protected internal void GodotDisconnectEvent(StringName signal, Callable callable)
    {
        if (IsConnected(signal, callable))
        {
            Disconnect(signal, callable);
        }
    }

    // ---- What a C# class overrides to take part in Godot's own handling of an object ----

    /// <summary>
    /// Godot tells the object something: it entered the tree, it is about to be deleted, a
    /// script sent a number of its own (<c>Notification(what)</c>). The numbers are the constants
    /// <c>Notification...</c> of the classes of the engine, such as <c>Node.NotificationReady</c>.
    /// The classes of the engine have handled the notification before this is called.
    /// </summary>
    public virtual void _Notification(int what)
    {
    }

    /// <summary>
    /// Godot sets a property the class has not registered. Return true when the object took
    /// the value. Together with <see cref="_Get"/> and <see cref="_GetPropertyList"/> this gives
    /// an object properties that are decided while the game runs.
    /// </summary>
    public virtual bool _Set(StringName property, Variant value)
    {
        return false;
    }

    /// <summary>Godot reads a property the class has not registered. Nil means: the object has no such property.</summary>
    public virtual Variant _Get(StringName property)
    {
        return default;
    }

    /// <summary>
    /// More properties for the inspector and for saving, besides the exported ones. Each is a
    /// dictionary as in GDScript's <c>_get_property_list</c>: "name" and "type" (a
    /// <see cref="Variant.Type"/>), and where needed "hint", "hint_string", "usage" and "class_name".
    /// </summary>
    public virtual Godot.Collections.Array<Godot.Collections.Dictionary>? _GetPropertyList()
    {
        return null;
    }

    /// <summary>True when the inspector should offer to put the property back to the value <see cref="_PropertyGetRevert"/> gives.</summary>
    public virtual bool _PropertyCanRevert(StringName property)
    {
        return false;
    }

    /// <summary>The value the inspector puts a property back to.</summary>
    public virtual Variant _PropertyGetRevert(StringName property)
    {
        return default;
    }

    /// <summary>
    /// Godot lists a property of the object, an exported one or one of a class of the engine.
    /// The dictionary has "name", "type", "hint", "hint_string", "usage" and "class_name";
    /// what the method changes in it is what Godot shows, for example a "usage" with
    /// <c>PropertyUsageFlags.ReadOnly</c>.
    /// </summary>
    public virtual void _ValidateProperty(Godot.Collections.Dictionary property)
    {
    }

    /// <summary>
    /// The text of the object for <c>str()</c>, <c>print()</c> and <see cref="ToString"/>.
    /// Null leaves Godot's own text, such as <c>&lt;MyNode#123&gt;</c>.
    /// </summary>
    public virtual string? _ToString()
    {
        return null;
    }

    public override string ToString()
    {
        void* ptr = _ptr;
        if (ptr == null)
        {
            return "<" + GetType().Name + ", freed>";
        }
        if (s_toStringBind == null)
        {
            s_toStringBind = ClassRegistrar.GetMethodBind("Object", "to_string", EngineClasses.ObjectToStringHash);
        }
        nint result = 0;
        Native.ObjectMethodBindPtrcall(s_toStringBind, ptr, null, &result);
        string text = Marshalling.ToManagedString(&result);
        Marshalling.DestroyString(result);
        GC.KeepAlive(this);
        return text;
    }

    private void SendNotification(int what)
    {
        if (s_notificationBind == null)
        {
            s_notificationBind = ClassRegistrar.GetMethodBind("Object", "notification", EngineClasses.ObjectNotificationHash);
        }
        long whatValue = what;
        byte reversed = 0;
        void** arguments = stackalloc void*[2];
        arguments[0] = &whatValue;
        arguments[1] = &reversed;
        Native.ObjectMethodBindPtrcall(s_notificationBind, _ptr, arguments, null);
    }
}
