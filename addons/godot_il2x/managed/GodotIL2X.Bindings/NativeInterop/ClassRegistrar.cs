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

    // PropertyUsageFlags: stored in the scene and shown in the inspector.
    private const uint PropertyUsageDefault = 6;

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
    /// Registers a property with its getter and setter methods (<c>get_name</c>, <c>set_name</c>).
    /// </summary>
    /// <param name="name">The property's Godot name, in snake_case.</param>
    /// <param name="variantType">The Variant type number of the value.</param>
    /// <param name="metadata">GDExtensionClassMethodArgumentMetadata: the exact number type, or 0.</param>
    /// <param name="getterIndex">The number <c>callMethod</c> knows the getter by.</param>
    /// <param name="setterIndex">The number <c>callMethod</c> knows the setter by.</param>
    public static void AddProperty(ClassInfo classInfo, string name, int variantType, int metadata, int getterIndex, int setterIndex)
    {
        nint className = classInfo.NativeName;
        nint propertyName = Marshalling.NewStringName(name);
        nint getterName = Marshalling.NewStringName("get_" + name);
        nint setterName = Marshalling.NewStringName("set_" + name);
        nint valueName = Marshalling.NewStringName("value");
        nint noName = 0;
        nint noHint = 0;

        GDExtensionPropertyInfo value;
        value.Type = variantType;
        value.Name = &valueName;
        value.ClassName = &noName;
        value.Hint = 0;
        value.HintString = &noHint;
        value.Usage = PropertyUsageDefault;

        // The getter.
        SetSignature(classInfo, getterIndex, new MethodSignature { ArgumentTypes = new int[0], HasReturn = true, ReturnType = variantType });
        GDExtensionClassMethodInfo getter = default;
        getter.Name = &getterName;
        getter.MethodUserdata = Pack(classInfo, getterIndex);
        getter.CallFunc = &MethodCall;
        getter.PtrcallFunc = &MethodPtrCall;
        getter.MethodFlags = MethodFlagNormal | MethodFlagConst;
        getter.HasReturnValue = 1;
        getter.ReturnValueInfo = &value;
        getter.ReturnValueMetadata = metadata;
        Native.ClassdbRegisterExtensionClassMethod(Native.Library, &className, &getter);

        // The setter.
        SetSignature(classInfo, setterIndex, new MethodSignature { ArgumentTypes = new[] { variantType }, HasReturn = false });
        GDExtensionClassMethodInfo setter = default;
        setter.Name = &setterName;
        setter.MethodUserdata = Pack(classInfo, setterIndex);
        setter.CallFunc = &MethodCall;
        setter.PtrcallFunc = &MethodPtrCall;
        setter.MethodFlags = MethodFlagNormal;
        setter.ArgumentCount = 1;
        setter.ArgumentsInfo = &value;
        setter.ArgumentsMetadata = &metadata;
        Native.ClassdbRegisterExtensionClassMethod(Native.Library, &className, &setter);

        // The property itself.
        value.Name = &propertyName;
        Native.ClassdbRegisterExtensionClassProperty(Native.Library, &className, &value, &setterName, &getterName);

        Marshalling.DestroyStringName(propertyName);
        Marshalling.DestroyStringName(getterName);
        Marshalling.DestroyStringName(setterName);
        Marshalling.DestroyStringName(valueName);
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
            info.CallMethod!(InstanceOf(instance), index, arguments, result);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a method of a C# node");
        }
    }

    /// <summary>
    /// A registered method, called with Variants (from GDScript, the inspector,
    /// a scene file). The Variants are turned into typed values and the same
    /// typed dispatch as for a ptrcall does the work.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void MethodCall(void* methodUserdata, void* instance, void** arguments, long argumentCount, void* result, GDExtensionCallError* error)
    {
        try
        {
            ClassInfo info = Unpack(methodUserdata, out int index);
            MethodSignature signature = info.Methods![index]!;
            int[] types = signature.ArgumentTypes;

            if (argumentCount != types.Length)
            {
                error->Error = argumentCount < types.Length ? CallErrorTooFewArguments : CallErrorTooManyArguments;
                error->Expected = types.Length;
                return;
            }

            ValueSlot* values = stackalloc ValueSlot[types.Length + 1];
            void** pointers = stackalloc void*[types.Length + 1];
            int converted = 0;
            bool valid = true;
            for (int i = 0; i < types.Length; i++)
            {
                int actual = Native.VariantGetType(arguments[i]);
                if (actual != types[i] && Native.VariantCanConvertStrict(actual, types[i]) == 0)
                {
                    error->Error = CallErrorInvalidArgument;
                    error->Argument = i;
                    error->Expected = types[i];
                    valid = false;
                    break;
                }
                values[i] = default;
                Marshalling.VariantToType(types[i])(&values[i], arguments[i]);
                pointers[i] = &values[i];
                converted++;
            }

            try
            {
                if (valid)
                {
                    ValueSlot returned = default;
                    try
                    {
                        info.CallMethod!(InstanceOf(instance), index, pointers, &returned);
                        if (signature.HasReturn)
                        {
                            Marshalling.VariantFromType(signature.ReturnType)(result, &returned);
                        }
                        error->Error = CallOk;
                    }
                    finally
                    {
                        if (signature.HasReturn)
                        {
                            Marshalling.Destroy(signature.ReturnType, &returned);
                        }
                    }
                }
            }
            finally
            {
                for (int i = 0; i < converted; i++)
                {
                    Marshalling.Destroy(types[i], &values[i]);
                }
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a method of a C# node");
            error->Error = CallErrorInvalidMethod;
        }
    }
}
