using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Godot.NativeInterop;

/// <summary>
/// Registers classes with Godot and answers Godot's calls to them.
///
/// Engine classes are listed by generated code of the bindings. C# node classes
/// are registered by code the source generator writes into the game's assembly;
/// that code calls the public methods here. Nothing is found by reflection.
///
/// Godot is given one set of callbacks for all C# node classes. The "userdata"
/// that comes back with each call says which class and which method is meant.
/// </summary>
public static unsafe class ClassRegistrar
{
    // GDExtensionCallErrorType
    private const int CallOk = 0;
    private const int CallErrorInvalidMethod = 1;
    private const int CallErrorInvalidArgument = 2;
    private const int CallErrorTooManyArguments = 3;
    private const int CallErrorTooFewArguments = 4;

    // GDExtensionClassMethodFlags
    private const uint MethodFlagNormal = 1;
    private const uint MethodFlagConst = 4;
    private const uint MethodFlagStatic = 32;

    // PropertyUsageFlags
    private const uint PropertyUsageDefault = ValueInfo.UsageDefault;
    private const uint UsageClassIsEnum = 65536;
    private const uint UsageClassIsBitfield = 512;

    // A method or virtual is identified to Godot by (class number, method number) packed into a pointer.
    private const int MemberBits = 20;
    private const long MemberMask = (1L << MemberBits) - 1;

    private static Dictionary<string, ClassInfo> s_byName = null!;
    private static Dictionary<nint, ClassInfo> s_engineByNativeName = null!;
    private static List<ClassInfo> s_engineClasses = null!;
    private static List<ClassInfo> s_extensionClasses = null!;
    private static Dictionary<Type, ClassInfo> s_byType = null!;

    internal static void Init()
    {
        s_byType = new Dictionary<Type, ClassInfo>();
        s_byName = new Dictionary<string, ClassInfo>();
        s_engineByNativeName = new Dictionary<nint, ClassInfo>();
        s_engineClasses = new List<ClassInfo>();
        s_extensionClasses = new List<ClassInfo>();
    }

    // ---- Engine classes ----

    internal static ClassInfo RegisterEngineClass(string name, ClassInfo? baseClass, Func<nint, GodotObject> adopt, Type type)
    {
        var info = new ClassInfo(name, baseClass);
        s_byType[type] = info;
        info.NativeName = Marshalling.NewStringName(name);
        info.Adopt = adopt;
        info.IsRefCounted = name == "RefCounted" || (baseClass != null && baseClass.IsRefCounted);
        nint nativeName = info.NativeName;
        info.ClassTag = (nint)Native.ClassdbGetClassTag(&nativeName);
        s_byName.Add(name, info);
        s_engineByNativeName.Add(info.NativeName, info);
        s_engineClasses.Add(info);
        return info;
    }

    /// <summary>The most specific engine class these bindings know for an object of Godot.</summary>
    internal static ClassInfo FindEngineClass(void* nativeObject)
    {
        nint className = 0;
        if (Native.ObjectGetClassName(nativeObject, Native.Library, &className) != 0)
        {
            // A StringName is interned: the same name is the same value.
            bool known = s_engineByNativeName.TryGetValue(className, out ClassInfo? exact);
            Marshalling.DestroyStringName(className);
            if (known)
            {
                return exact!;
            }
        }
        // A class the bindings do not have: wrap it as its nearest known base.
        ClassInfo best = GodotObject.s_classInfo;
        for (int i = 0; i < s_engineClasses.Count; i++)
        {
            ClassInfo candidate = s_engineClasses[i];
            if (candidate.Depth > best.Depth && candidate.ClassTag != 0 && Native.ObjectCastTo(nativeObject, (void*)candidate.ClassTag) != null)
            {
                best = candidate;
            }
        }
        return best;
    }

    /// <summary>The Godot class of a C# class: a class of the bindings, or a registered C# class. Null for any other type.</summary>
    internal static ClassInfo? FindByType(Type type)
    {
        return s_byType.TryGetValue(type, out ClassInfo? info) ? info : null;
    }

    /// <summary>
    /// Tells the bindings which C# class a registered class is, so that a typed collection of
    /// it (<c>Array&lt;MyNode&gt;</c>) can name the class to Godot. Called by generated code.
    /// </summary>
    public static void BindType(ClassInfo classInfo, Type type)
    {
        s_byType[type] = classInfo;
    }

    /// <summary>Looks up a method of an engine class. The hash comes from extension_api.json.</summary>
    internal static void* GetMethodBind(string className, string methodName, long hash)
    {
        nint nativeClass = Marshalling.NewStringName(className);
        nint nativeMethod = Marshalling.NewStringName(methodName);
        void* bind = Native.ClassdbGetMethodBind(&nativeClass, &nativeMethod, hash);
        Marshalling.DestroyStringName(nativeClass);
        Marshalling.DestroyStringName(nativeMethod);
        if (bind == null)
        {
            throw new InvalidOperationException("This Godot does not have the method " + className + "." + methodName + " that the bindings were generated for.");
        }
        return bind;
    }

    // ---- C# node classes: called by generated code in the game's assembly ----

    /// <summary>
    /// Registers a C# class as a Godot class.
    /// </summary>
    /// <param name="name">The class name in Godot.</param>
    /// <param name="baseName">The Godot name of the base class, registered before.</param>
    /// <param name="factory">Runs the parameterless constructor. Null for an abstract class.</param>
    /// <param name="callVirtual">Calls an overridden virtual method by number.</param>
    /// <param name="callMethod">Calls a registered method by number.</param>
    /// <param name="isTool">True when the class also runs inside the editor.</param>
    public static ClassInfo RegisterClass(string name, string baseName, Func<GodotObject>? factory, PtrCallDispatch? callVirtual, PtrCallDispatch? callMethod, bool isTool)
    {
        if (!s_byName.TryGetValue(baseName, out ClassInfo? baseClass))
        {
            throw new InvalidOperationException("The C# class " + name + " derives from " + baseName + ", which the bindings do not know.");
        }
        if (s_byName.ContainsKey(name))
        {
            throw new InvalidOperationException("Two C# classes are named " + name + ". A Godot class name must be unique, whatever the namespace.");
        }

        var info = new ClassInfo(name, baseClass);
        info.NativeName = Marshalling.NewStringName(name);
        info.IsExtension = true;
        info.IsRefCounted = baseClass.IsRefCounted;
        info.EngineClass = baseClass.EngineClass;
        info.Factory = factory;
        info.CallVirtual = callVirtual;
        info.CallMethod = callMethod;
        info.Virtuals = new Dictionary<nint, int>();
        info.Methods = new List<MethodSignature?>();
        info.OwnedNames = new List<nint>();
        info.ExtensionIndex = s_extensionClasses.Count;
        if (baseClass.Rpcs != null)
        {
            info.Rpcs = new List<RpcMethod>(baseClass.Rpcs);
        }

        GDExtensionClassCreationInfo6 creation = default;
        creation.IsAbstract = (byte)(factory == null ? 1 : 0);
        creation.IsExposed = 1;
        // A "runtime" class is a placeholder in the editor: it shows its properties but runs no code.
        creation.IsRuntime = (byte)(isTool ? 0 : 1);
        creation.CreateInstanceFunc = &CreateInstance;
        creation.FreeInstanceFunc = &FreeInstance;
        creation.GetVirtualCallDataFunc = &GetVirtualCallData;
        creation.CallVirtualWithDataFunc = &CallVirtualWithData;
        creation.ClassUserdata = (void*)(nint)(info.ExtensionIndex + 1);
        if (info.IsRefCounted)
        {
            creation.ReferenceFunc = (void*)(delegate* unmanaged[Cdecl]<void*, void>)&InstanceReferenceChanged;
            creation.UnreferenceFunc = (void*)(delegate* unmanaged[Cdecl]<void*, void>)&InstanceReferenceChanged;
        }

        nint nativeName = info.NativeName;
        nint nativeBaseName = baseClass.NativeName;
        Native.ClassdbRegisterExtensionClass6(Native.Library, &nativeName, &nativeBaseName, &creation);

        s_byName.Add(name, info);
        s_extensionClasses.Add(info);
        return info;
    }

    /// <summary>
    /// Tells Godot that the class overrides one of the engine's virtual methods.
    /// </summary>
    /// <param name="godotName">The method's Godot name, such as "_process".</param>
    /// <param name="index">The number <c>callVirtual</c> knows it by.</param>
    public static void AddVirtual(ClassInfo classInfo, string godotName, int index)
    {
        nint nativeName = Marshalling.NewStringName(godotName);
        classInfo.OwnedNames!.Add(nativeName);
        classInfo.Virtuals![nativeName] = index;
    }

    /// <summary>
    /// Registers a property with its getter and setter methods.
    /// </summary>
    /// <param name="property">The property as Godot sees it: its name in snake_case, type, hint and usage.</param>
    /// <param name="getter">The name of the getter method inside Godot, usually <c>get_name</c>.</param>
    /// <param name="setter">The name of the setter method inside Godot, usually <c>set_name</c>.</param>
    /// <param name="getterIndex">The number <c>callMethod</c> knows the getter by.</param>
    /// <param name="setterIndex">The number <c>callMethod</c> knows the setter by, or -1 for a property that is only read.</param>
    public static void AddProperty(ClassInfo classInfo, ValueInfo property, string getter, string setter, int getterIndex, int setterIndex)
    {
        // The accessors carry the type only: a hint belongs to the property.
        var value = new ValueInfo("value", property.Type, property.Metadata, property.ClassName, 0, "", ValueInfo.UsageDefault | (property.Usage & (ValueInfo.UsageNilIsVariant | UsageClassIsEnum | UsageClassIsBitfield)));
        RegisterMethod(classInfo, getter, getterIndex, MethodFlagNormal | MethodFlagConst, true, value, System.Array.Empty<ValueInfo>(), System.Array.Empty<Variant>());
        if (setterIndex >= 0)
        {
            RegisterMethod(classInfo, setter, setterIndex, MethodFlagNormal, false, default, new[] { value }, System.Array.Empty<Variant>());
        }

        nint className = classInfo.NativeName;
        nint getterName = Marshalling.NewStringName(getter);
        nint setterName = setterIndex >= 0 ? Marshalling.NewStringName(setter) : Marshalling.NewStringName("");
        GDExtensionPropertyInfo native;
        nint* strings = stackalloc nint[3];
        FillInfo(&native, strings, property);
        Native.ClassdbRegisterExtensionClassProperty(Native.Library, &className, &native, &setterName, &getterName);
        FreeInfo(strings);
        Marshalling.DestroyStringName(getterName);
        Marshalling.DestroyStringName(setterName);
    }

    /// <summary>Starts a group in the inspector: the properties registered after it belong to it.</summary>
    public static void AddPropertyGroup(ClassInfo classInfo, string name, string prefix)
    {
        nint className = classInfo.NativeName;
        nint nativeName = Marshalling.NewString(name);
        nint nativePrefix = Marshalling.NewString(prefix);
        Native.ClassdbRegisterExtensionClassPropertyGroup(Native.Library, &className, &nativeName, &nativePrefix);
        Marshalling.DestroyString(nativeName);
        Marshalling.DestroyString(nativePrefix);
    }

    /// <summary>Starts a subgroup inside the current group of the inspector.</summary>
    public static void AddPropertySubgroup(ClassInfo classInfo, string name, string prefix)
    {
        nint className = classInfo.NativeName;
        nint nativeName = Marshalling.NewString(name);
        nint nativePrefix = Marshalling.NewString(prefix);
        Native.ClassdbRegisterExtensionClassPropertySubgroup(Native.Library, &className, &nativeName, &nativePrefix);
        Marshalling.DestroyString(nativeName);
        Marshalling.DestroyString(nativePrefix);
    }

    /// <summary>
    /// Starts a category in the inspector. Godot's interface has groups and subgroups only, so
    /// the category is an entry of the property list that has no value: reading it by name gives nothing.
    /// </summary>
    public static void AddPropertyCategory(ClassInfo classInfo, string name)
    {
        const uint PropertyUsageCategory = 128;
        nint className = classInfo.NativeName;
        nint none = Marshalling.NewStringName("");
        GDExtensionPropertyInfo native;
        nint* strings = stackalloc nint[3];
        FillInfo(&native, strings, new ValueInfo(name, 0, 0, "", 0, "", PropertyUsageCategory));
        Native.ClassdbRegisterExtensionClassProperty(Native.Library, &className, &native, &none, &none);
        FreeInfo(strings);
        Marshalling.DestroyStringName(none);
    }

    /// <summary>
    /// Registers a method that scripts and the editor can call.
    /// </summary>
    /// <param name="name">The method's Godot name, in snake_case.</param>
    /// <param name="index">The number <c>callMethod</c> knows the method by.</param>
    /// <param name="isStatic">True for a method that needs no object.</param>
    /// <param name="hasReturn">False for a method that returns nothing.</param>
    /// <param name="returns">The result, when there is one.</param>
    /// <param name="arguments">The arguments, in order.</param>
    /// <param name="defaults">The values of the last arguments that a caller may leave out.</param>
    public static void AddMethod(ClassInfo classInfo, string name, int index, bool isStatic, bool hasReturn, ValueInfo returns, ValueInfo[] arguments, Variant[] defaults)
    {
        RegisterMethod(classInfo, name, index, isStatic ? MethodFlagNormal | MethodFlagStatic : MethodFlagNormal, hasReturn, returns, arguments, defaults);
    }

    /// <summary>
    /// Gives a C# class a constant that scripts see (<c>MyNode.MAX_SPEED</c>). With
    /// <paramref name="enumName"/> it is a value of that enum of the class (<c>MyNode.State.IDLE</c>).
    /// Godot's class constants are integers.
    /// </summary>
    public static void AddConstant(ClassInfo classInfo, string enumName, string name, long value, bool isBitfield)
    {
        nint className = classInfo.NativeName;
        nint nativeEnum = Marshalling.NewStringName(enumName);
        nint nativeName = Marshalling.NewStringName(name);
        Native.ClassdbRegisterExtensionClassIntegerConstant(Native.Library, &className, &nativeEnum, &nativeName, value, (byte)(isBitfield ? 1 : 0));
        Marshalling.DestroyStringName(nativeEnum);
        Marshalling.DestroyStringName(nativeName);
    }

    /// <summary>
    /// Says that other peers of a multiplayer game may call a registered method of the class.
    /// Every new instance tells its node so (<c>Node.rpc_config</c>).
    /// </summary>
    public static void AddRpc(ClassInfo classInfo, string name, long mode, bool callLocal, long transferMode, long channel)
    {
        classInfo.Rpcs ??= new List<RpcMethod>();
        classInfo.Rpcs.Add(new RpcMethod { Name = name, Mode = mode, CallLocal = callLocal, TransferMode = transferMode, Channel = channel });
    }

    /// <summary>A new instance of a C# class with [Rpc] methods: tells the node about them.</summary>
    internal static void ConfigureRpcs(GodotObject instance, List<RpcMethod> rpcs)
    {
        if (instance is not Node node)
        {
            return;
        }
        for (int i = 0; i < rpcs.Count; i++)
        {
            RpcMethod rpc = rpcs[i];
            using var config = new Collections.Dictionary();
            config["rpc_mode"] = rpc.Mode;
            config["transfer_mode"] = rpc.TransferMode;
            config["call_local"] = rpc.CallLocal;
            config["channel"] = rpc.Channel;
            node.RpcConfig(rpc.Name, config);
        }
    }

    private static void RegisterMethod(ClassInfo classInfo, string name, int index, uint flags, bool hasReturn, ValueInfo returns, ValueInfo[] arguments, Variant[] defaults)
    {
        int count = arguments.Length;
        var signature = new MethodSignature();
        signature.ArgumentTypes = new int[count];
        signature.HasReturn = hasReturn;
        signature.ReturnType = hasReturn ? returns.Type : 0;
        signature.IsStatic = (flags & MethodFlagStatic) != 0;
        signature.Defaults = defaults;
        SetSignature(classInfo, index, signature);

        nint className = classInfo.NativeName;
        nint methodName = Marshalling.NewStringName(name);
        nint* strings = stackalloc nint[(count + 1) * 3];
        GDExtensionPropertyInfo* infos = stackalloc GDExtensionPropertyInfo[count + 1];
        int* metadata = stackalloc int[count + 1];
        for (int i = 0; i < count; i++)
        {
            signature.ArgumentTypes[i] = arguments[i].Type;
            FillInfo(&infos[i], &strings[i * 3], arguments[i]);
            metadata[i] = arguments[i].Metadata;
        }
        GDExtensionPropertyInfo returnInfo = default;
        if (hasReturn)
        {
            FillInfo(&returnInfo, &strings[count * 3], returns);
        }
        NativeVariant* nativeDefaults = stackalloc NativeVariant[defaults.Length + 1];
        void** defaultPointers = stackalloc void*[defaults.Length + 1];
        for (int i = 0; i < defaults.Length; i++)
        {
            int type = arguments[count - defaults.Length + i].Type;
            if (defaults[i].VariantType == Variant.Type.Nil && type != 0 && type != Marshalling.TypeObject)
            {
                // A C# default of null for text or a collection: Godot has no null there, it gets the empty value.
                // (Godot turns nil into the text "<null>", so the empty text is made from empty text.)
                NativeVariant source;
                if (type == 4 || type == 21 || type == 22)
                {
                    Variant.From<string>("").ToNative(&source);
                }
                else
                {
                    Native.VariantNewNil(&source);
                }
                ValueSlot empty = default;
                Marshalling.VariantToType(type)(&empty, &source);
                Marshalling.VariantFromType(type)(&nativeDefaults[i], &empty);
                Marshalling.Destroy(type, &empty);
                Native.VariantDestroy(&source);
                defaults[i] = Variant.FromNative(&nativeDefaults[i]);
            }
            else
            {
                defaults[i].ToNative(&nativeDefaults[i]);
            }
            defaultPointers[i] = &nativeDefaults[i];
        }

        GDExtensionClassMethodInfo method = default;
        method.Name = &methodName;
        method.MethodUserdata = Pack(classInfo, index);
        method.CallFunc = &MethodCall;
        method.PtrcallFunc = &MethodPtrCall;
        method.MethodFlags = flags;
        method.HasReturnValue = (byte)(hasReturn ? 1 : 0);
        method.ReturnValueInfo = hasReturn ? &returnInfo : null;
        method.ReturnValueMetadata = hasReturn ? returns.Metadata : 0;
        method.ArgumentCount = (uint)count;
        method.ArgumentsInfo = infos;
        method.ArgumentsMetadata = metadata;
        method.DefaultArgumentCount = (uint)defaults.Length;
        method.DefaultArguments = defaultPointers;
        Native.ClassdbRegisterExtensionClassMethod(Native.Library, &className, &method);

        for (int i = 0; i < defaults.Length; i++)
        {
            Native.VariantDestroy(&nativeDefaults[i]);
        }
        for (int i = 0; i < count; i++)
        {
            FreeInfo(&strings[i * 3]);
        }
        if (hasReturn)
        {
            FreeInfo(&strings[count * 3]);
        }
        Marshalling.DestroyStringName(methodName);
    }

    /// <summary>Writes a <see cref="ValueInfo"/> as Godot's struct. <paramref name="strings"/> has room for the three names it points to.</summary>
    private static void FillInfo(GDExtensionPropertyInfo* destination, nint* strings, ValueInfo value)
    {
        strings[0] = Marshalling.NewStringName(value.Name);
        strings[1] = Marshalling.NewStringName(value.ClassName);
        strings[2] = Marshalling.NewString(value.HintString);
        destination->Type = value.Type;
        destination->Name = &strings[0];
        destination->ClassName = &strings[1];
        destination->Hint = (uint)value.Hint;
        destination->HintString = &strings[2];
        destination->Usage = value.Usage;
    }

    private static void FreeInfo(nint* strings)
    {
        Marshalling.DestroyStringName(strings[0]);
        Marshalling.DestroyStringName(strings[1]);
        Marshalling.DestroyString(strings[2]);
    }

    /// <summary>
    /// Gives a C# class a signal that scripts and the editor see. Each argument has a name,
    /// the number of its Variant type (0 for any value) and, for an object, the name of its class.
    /// </summary>
    public static void AddSignal(ClassInfo classInfo, string name, string[] argumentNames, int[] argumentTypes, string?[] argumentClasses)
    {
        const uint PropertyUsageNilIsVariant = 131072;
        int count = argumentNames.Length;
        nint className = classInfo.NativeName;
        nint signalName = Marshalling.NewStringName(name);
        nint noHint = 0;

        // The names of the arguments and of their classes, side by side, and what describes each argument.
        nint* names = stackalloc nint[count * 2 + 1];
        GDExtensionPropertyInfo* arguments = stackalloc GDExtensionPropertyInfo[count + 1];
        for (int i = 0; i < count; i++)
        {
            names[i * 2] = Marshalling.NewStringName(argumentNames[i]);
            names[i * 2 + 1] = Marshalling.NewStringName(argumentClasses[i] ?? "");
            arguments[i].Type = argumentTypes[i];
            arguments[i].Name = &names[i * 2];
            arguments[i].ClassName = &names[i * 2 + 1];
            arguments[i].Hint = 0;
            arguments[i].HintString = &noHint;
            arguments[i].Usage = argumentTypes[i] == 0 ? PropertyUsageDefault | PropertyUsageNilIsVariant : PropertyUsageDefault;
        }
        Native.ClassdbRegisterExtensionClassSignal(Native.Library, &className, &signalName, arguments, count);

        for (int i = 0; i < count * 2; i++)
        {
            Marshalling.DestroyStringName(names[i]);
        }
        Marshalling.DestroyStringName(signalName);
    }

    /// <summary>Takes the C# node classes out of Godot again, derived classes first.</summary>
    internal static void Shutdown()
    {
        for (int i = s_extensionClasses.Count - 1; i >= 0; i--)
        {
            ClassInfo info = s_extensionClasses[i];
            nint nativeName = info.NativeName;
            Native.ClassdbUnregisterExtensionClass(Native.Library, &nativeName);
            for (int n = 0; n < info.OwnedNames!.Count; n++)
            {
                Marshalling.DestroyStringName(info.OwnedNames[n]);
            }
            Marshalling.DestroyStringName(info.NativeName);
        }
        for (int i = 0; i < s_engineClasses.Count; i++)
        {
            Marshalling.DestroyStringName(s_engineClasses[i].NativeName);
        }
        s_extensionClasses.Clear();
        s_engineClasses.Clear();
        s_engineByNativeName.Clear();
        s_byName.Clear();
        s_byType.Clear();
    }

    private static void SetSignature(ClassInfo classInfo, int index, MethodSignature signature)
    {
        List<MethodSignature?> methods = classInfo.Methods!;
        while (methods.Count <= index)
        {
            methods.Add(null);
        }
        methods[index] = signature;
    }

    private static void* Pack(ClassInfo classInfo, int memberIndex)
    {
        // Plus one, so that the first member of the first class is not a null pointer.
        return (void*)(nint)((((long)classInfo.ExtensionIndex << MemberBits) | (long)memberIndex) + 1);
    }

    private static ClassInfo Unpack(void* userdata, out int memberIndex)
    {
        long packed = (long)(nint)userdata - 1;
        memberIndex = (int)(packed & MemberMask);
        return s_extensionClasses[(int)(packed >> MemberBits)];
    }

    private static GodotObject InstanceOf(void* instance)
    {
        GodotObject? target = GodotObject.FromInstanceHandle(instance);
        if (target == null)
        {
            throw new InvalidOperationException("Godot called a C# object that no longer exists.");
        }
        return target;
    }

    // ---- What Godot calls. Each catches everything: no exception may reach native code. ----

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void* CreateInstance(void* classUserdata, byte notifyPostinitialize)
    {
        try
        {
            ClassInfo info = s_extensionClasses[(int)(nint)classUserdata - 1];
            return GodotObject.CreateForEngine(info, notifyPostinitialize != 0);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the constructor of a C# node class");
            return null;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void FreeInstance(void* classUserdata, void* instance)
    {
        try
        {
            GodotObject.InstanceFreed(instance);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the release of a C# node");
        }
    }

    /// <summary>The reference count of an instance of a reference counted C# class went up or down.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void InstanceReferenceChanged(void* instance)
    {
        try
        {
            GodotObject.InstanceReferenceChanged(instance);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the reference count of a C# object");
        }
    }

    /// <summary>Godot asks whether the class overrides a virtual method. Null means no.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void* GetVirtualCallData(void* classUserdata, void* name, uint hash)
    {
        try
        {
            ClassInfo info = s_extensionClasses[(int)(nint)classUserdata - 1];
            if (info.Virtuals!.TryGetValue(*(nint*)name, out int index))
            {
                return Pack(info, index);
            }
            return null;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the lookup of a virtual method");
            return null;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void CallVirtualWithData(void* instance, void* name, void* virtualUserdata, void** arguments, void* result)
    {
        try
        {
            ClassInfo info = Unpack(virtualUserdata, out int index);
            info.CallVirtual!(InstanceOf(instance), index, arguments, result);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a virtual method of a C# node");
        }
    }

    /// <summary>A registered method, called with typed values (a "ptrcall").</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void MethodPtrCall(void* methodUserdata, void* instance, void** arguments, void* result)
    {
        try
        {
            ClassInfo info = Unpack(methodUserdata, out int index);
            // A static method is called without an object.
            info.CallMethod!(instance == null ? null! : InstanceOf(instance), index, arguments, result);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a method of a C# class");
        }
    }

    /// <summary>
    /// A registered method, called with Variants (from GDScript, the inspector,
    /// a scene file). The Variants are turned into typed values and the same
    /// typed dispatch as for a ptrcall does the work. Arguments the caller left
    /// out get their default values here: Godot passes on what it was given.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void MethodCall(void* methodUserdata, void* instance, void** arguments, long argumentCount, void* result, GDExtensionCallError* error)
    {
        try
        {
            ClassInfo info = Unpack(methodUserdata, out int index);
            MethodSignature signature = info.Methods![index]!;
            int[] types = signature.ArgumentTypes;
            Variant[] defaults = signature.Defaults;
            int required = types.Length - defaults.Length;

            if (argumentCount > types.Length)
            {
                error->Error = CallErrorTooManyArguments;
                error->Expected = types.Length;
                return;
            }
            if (argumentCount < required)
            {
                error->Error = CallErrorTooFewArguments;
                error->Expected = required;
                return;
            }

            GodotObject target = signature.IsStatic ? null! : InstanceOf(instance);
            ValueSlot* values = stackalloc ValueSlot[types.Length + 1];
            void** pointers = stackalloc void*[types.Length + 1];
            NativeVariant* missing = stackalloc NativeVariant[defaults.Length + 1];
            int madeDefaults = 0;
            int processed = 0;
            bool valid = true;
            try
            {
                for (int i = 0; i < types.Length; i++)
                {
                    void* source;
                    if (i < argumentCount)
                    {
                        source = arguments[i];
                    }
                    else
                    {
                        defaults[i - required].ToNative(&missing[madeDefaults]);
                        source = &missing[madeDefaults];
                        madeDefaults++;
                    }
                    if (types[i] == 0)
                    {
                        // Any value: the Variant itself.
                        pointers[i] = source;
                        processed++;
                        continue;
                    }
                    int actual = Native.VariantGetType(source);
                    if (actual != types[i] && Native.VariantCanConvertStrict(actual, types[i]) == 0)
                    {
                        error->Error = CallErrorInvalidArgument;
                        error->Argument = i;
                        error->Expected = types[i];
                        valid = false;
                        break;
                    }
                    values[i] = default;
                    Marshalling.VariantToType(types[i])(&values[i], source);
                    pointers[i] = &values[i];
                    processed++;
                }

                if (valid)
                {
                    if (!signature.HasReturn)
                    {
                        info.CallMethod!(target, index, pointers, null);
                    }
                    else if (signature.ReturnType == 0)
                    {
                        // Any value: written straight into the Variant Godot gave for the result.
                        info.CallMethod!(target, index, pointers, result);
                    }
                    else
                    {
                        ValueSlot returned = default;
                        try
                        {
                            info.CallMethod!(target, index, pointers, &returned);
                            Marshalling.VariantFromType(signature.ReturnType)(result, &returned);
                        }
                        finally
                        {
                            if (signature.ReturnType == Marshalling.TypeObject)
                            {
                                // The typed result holds a reference of a reference counted object; the Variant took its own.
                                GodotObject.ReleaseResultReference(*(void**)&returned);
                            }
                            else
                            {
                                Marshalling.Destroy(signature.ReturnType, &returned);
                            }
                        }
                    }
                    error->Error = CallOk;
                }
            }
            finally
            {
                for (int i = 0; i < processed; i++)
                {
                    if (types[i] != 0 && types[i] != Marshalling.TypeObject)
                    {
                        Marshalling.Destroy(types[i], &values[i]);
                    }
                }
                for (int i = 0; i < madeDefaults; i++)
                {
                    Native.VariantDestroy(&missing[i]);
                }
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a method of a C# class");
            // The exception is reported; to the caller the method returned nothing.
            error->Error = CallOk;
        }
    }
}
