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
public static unsafe partial class ClassRegistrar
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

    // What RegisterClass is told about a class. Written by the source generator.
    public const int ClassIsTool = 1;
    public const int ClassHasNotification = 2;
    public const int ClassHasSet = 4;
    public const int ClassHasGet = 8;
    public const int ClassHasPropertyList = 16;
    public const int ClassHasCanRevert = 32;
    public const int ClassHasGetRevert = 64;
    public const int ClassHasValidateProperty = 128;
    public const int ClassHasToString = 256;

    // A method or virtual is identified to Godot by (class number, method number) packed into a pointer.
    private const int MemberBits = 20;
    private const long MemberMask = (1L << MemberBits) - 1;

    private static Dictionary<string, ClassInfo> s_byName = null!;
    private static Dictionary<nint, ClassInfo> s_engineByNativeName = null!;
    private static List<ClassInfo> s_engineClasses = null!;
    private static List<ClassInfo> s_extensionClasses = null!;
    private static Dictionary<Type, ClassInfo> s_byType = null!;
    private static readonly Dictionary<string, ClassInfo> s_byScriptPath = new Dictionary<string, ClassInfo>();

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
    /// <param name="flags">What the class is and overrides: the <c>Class...</c> constants of this class added up.</param>
    /// <param name="iconPath">The path of the icon the editor shows for the class ("res://..."), or "" for that of the base class.</param>
    public static ClassInfo RegisterClass(string name, string baseName, Func<GodotObject>? factory, PtrCallDispatch? callVirtual, PtrCallDispatch? callMethod, int flags, string iconPath)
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
        info.Flags = flags;
        info.IconPath = iconPath ?? "";
        info.MethodsByName = new Dictionary<nint, int>();
        info.VirtualSignatures = new List<MethodSignature?>();
        info.Properties = new List<PropertyEntry>();
        if (baseClass.Rpcs != null)
        {
            info.Rpcs = new List<RpcMethod>(baseClass.Rpcs);
        }

        GDExtensionClassCreationInfo6 creation = default;
        creation.IsAbstract = (byte)(factory == null ? 1 : 0);
        creation.IsExposed = 1;
        // A "runtime" class is a placeholder in the editor: it shows its properties but runs no code.
        creation.IsRuntime = (byte)((flags & ClassIsTool) != 0 ? 0 : 1);
        // Godot asks only the class of the object itself, never a base class, so each of these
        // is set on every class below the one that overrides the C# method. The property list
        // is the exception: there Godot asks every class in turn (see the source generator).
        if ((flags & ClassHasNotification) != 0)
        {
            creation.NotificationFunc = (delegate* unmanaged[Cdecl]<void*, int, byte, void>)&InstanceNotification;
        }
        if ((flags & ClassHasSet) != 0)
        {
            creation.SetFunc = (delegate* unmanaged[Cdecl]<void*, void*, void*, byte>)&InstanceSet;
        }
        if ((flags & ClassHasGet) != 0)
        {
            creation.GetFunc = (delegate* unmanaged[Cdecl]<void*, void*, void*, byte>)&InstanceGet;
        }
        if ((flags & ClassHasPropertyList) != 0)
        {
            creation.GetPropertyListFunc = (delegate* unmanaged[Cdecl]<void*, uint*, GDExtensionPropertyInfo*>)&InstanceGetPropertyList;
            creation.FreePropertyListFunc = (delegate* unmanaged[Cdecl]<void*, GDExtensionPropertyInfo*, uint, void>)&InstanceFreePropertyList;
        }
        if ((flags & ClassHasCanRevert) != 0)
        {
            creation.PropertyCanRevertFunc = (delegate* unmanaged[Cdecl]<void*, void*, byte>)&InstancePropertyCanRevert;
        }
        if ((flags & ClassHasGetRevert) != 0)
        {
            creation.PropertyGetRevertFunc = (delegate* unmanaged[Cdecl]<void*, void*, void*, byte>)&InstancePropertyGetRevert;
        }
        if ((flags & ClassHasValidateProperty) != 0)
        {
            creation.ValidatePropertyFunc = (delegate* unmanaged[Cdecl]<void*, GDExtensionPropertyInfo*, byte>)&InstanceValidateProperty;
        }
        if ((flags & ClassHasToString) != 0)
        {
            creation.ToStringFunc = (delegate* unmanaged[Cdecl]<void*, byte*, void*, void>)&InstanceToString;
        }
        nint nativeIconPath = 0;
        if (!string.IsNullOrEmpty(iconPath))
        {
            nativeIconPath = Marshalling.NewString(iconPath);
            creation.IconPath = &nativeIconPath;
        }
        creation.CreateInstanceFunc = &CreateInstance;
        creation.FreeInstanceFunc = &FreeInstance;
        // For the editor's reload of the extension: a new C# object for a Godot object that stays.
        creation.RecreateInstanceFunc = (void*)(delegate* unmanaged[Cdecl]<void*, void*, void*>)&RecreateInstance;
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
        if (nativeIconPath != 0)
        {
            Marshalling.DestroyString(nativeIconPath);
        }

        s_byName.Add(name, info);
        s_extensionClasses.Add(info);
        return info;
    }

    /// <summary>
    /// Tells Godot that the class overrides one of the engine's virtual methods.
    /// </summary>
    /// <param name="godotName">The method's Godot name, such as "_process".</param>
    /// <param name="index">The number <c>callVirtual</c> knows it by.</param>
    /// <param name="hasReturn">False for a method that returns nothing.</param>
    /// <param name="returnType">The number of the Variant type of the result; 0 is any value, -1 a pointer.</param>
    /// <param name="argumentTypes">The same for each argument.</param>
    public static void AddVirtual(ClassInfo classInfo, string godotName, int index, bool hasReturn, int returnType, int[] argumentTypes)
    {
        nint nativeName = Marshalling.NewStringName(godotName);
        classInfo.OwnedNames!.Add(nativeName);
        classInfo.Virtuals![nativeName] = index;

        // A script instance is called with Variants, also for a virtual method of the engine.
        MethodSignature signature = MakeSignature(godotName, hasReturn, returnType, argumentTypes);
        List<MethodSignature?> signatures = classInfo.VirtualSignatures!;
        while (signatures.Count <= index)
        {
            signatures.Add(null);
        }
        signatures[index] = signature;
    }

    /// <summary>Says which file of the project is a registered class as a script ("res://enemies/Enemy.cs").</summary>
    public static void AddScript(string className, string path)
    {
        if (!s_byName.TryGetValue(className, out ClassInfo? classInfo) || !classInfo.IsExtension)
        {
            return;
        }
        classInfo.ScriptPath = path;
        lock (s_byScriptPath)
        {
            s_byScriptPath[path] = classInfo;
        }
    }

    internal static string ManagedName(string godotName)
    {
        foreach (KeyValuePair<Type, ClassInfo> pair in s_byType)
        {
            if (pair.Value.Name == godotName)
            {
                return pair.Key.Name;
            }
        }
        return godotName;
    }

    internal static string GodotName(string managedName)
    {
        foreach (KeyValuePair<Type, ClassInfo> pair in s_byType)
        {
            if (pair.Key.Name == managedName)
            {
                return pair.Value.Name;
            }
        }
        return managedName;
    }

    internal static ClassInfo? FindByName(string godotName)
    {
        return s_byName.TryGetValue(godotName, out ClassInfo? info) ? info : null;
    }

    internal static ClassInfo? FindScriptClass(string path)
    {
        lock (s_byScriptPath)
        {
            return s_byScriptPath.TryGetValue(path, out ClassInfo? info) ? info : null;
        }
    }

    internal static string[] ScriptPaths()
    {
        lock (s_byScriptPath)
        {
            var paths = new string[s_byScriptPath.Count];
            s_byScriptPath.Keys.CopyTo(paths, 0);
            return paths;
        }
    }

    /// <summary>What a script instance of the class looks up by name: its members and those of its C# base classes.</summary>
    internal static ScriptMembers MembersOf(ClassInfo info)
    {
        ScriptMembers? members = info.Members;
        if (members != null)
        {
            return members;
        }
        lock (s_byScriptPath)
        {
            if (info.Members != null)
            {
                return info.Members;
            }
            members = new ScriptMembers();
            members.Flags = info.Flags;
            var chain = new List<ClassInfo>();
            for (ClassInfo? current = info; current != null && current.IsExtension; current = current.Base)
            {
                chain.Insert(0, current);
            }
            // Base classes first: a class that registers a name again takes it over.
            for (int c = 0; c < chain.Count; c++)
            {
                ClassInfo current = chain[c];
                foreach (KeyValuePair<nint, int> pair in current.Virtuals!)
                {
                    members.Methods[pair.Key] = new ScriptMember { Owner = current, Index = pair.Value, IsVirtual = true };
                }
                foreach (KeyValuePair<nint, int> pair in current.MethodsByName!)
                {
                    members.Methods[pair.Key] = new ScriptMember { Owner = current, Index = pair.Value, IsVirtual = false };
                }
                for (int i = 0; i < current.Properties!.Count; i++)
                {
                    PropertyEntry entry = current.Properties[i];
                    var property = new ScriptProperty { Owner = current, Entry = entry };
                    if (entry.Kind == PropertyEntry.Property)
                    {
                        property.NativeName = Marshalling.NewStringName(entry.Info.Name);
                        info.OwnedNames!.Add(property.NativeName);
                        members.Properties[property.NativeName] = property;
                    }
                    members.PropertyList.Add(property);
                }
                if (current.Signals != null)
                {
                    for (int i = 0; i < current.Signals.Count; i++)
                    {
                        nint name = Marshalling.NewStringName(current.Signals[i].Name);
                        info.OwnedNames!.Add(name);
                        members.Signals[name] = current.Signals[i];
                    }
                }
                if (current.Constants != null)
                {
                    for (int i = 0; i < current.Constants.Count; i++)
                    {
                        nint name = Marshalling.NewStringName(current.Constants[i].Key);
                        info.OwnedNames!.Add(name);
                        members.Constants[name] = current.Constants[i].Value;
                    }
                }
            }
            info.Members = members;
            return members;
        }
    }

    /// <summary>The types of a method, and Godot's functions that convert each of them from and to a Variant.</summary>
    private static MethodSignature MakeSignature(string name, bool hasReturn, int returnType, int[] argumentTypes)
    {
        int count = argumentTypes.Length;
        var signature = new MethodSignature();
        signature.Name = name;
        signature.ArgumentTypes = argumentTypes;
        signature.HasReturn = hasReturn;
        signature.ReturnType = hasReturn ? returnType : 0;
        signature.FromVariant = new nint[count];
        signature.Destructors = new nint[count];
        signature.Plain = new bool[count];
        if (hasReturn && returnType < 0)
        {
            signature.Callable = false;
        }
        for (int i = 0; i < count; i++)
        {
            if (argumentTypes[i] < 0)
            {
                signature.Callable = false;
            }
        }
        if (!signature.Callable)
        {
            return signature;
        }
        if (hasReturn && returnType != 0)
        {
            signature.ToVariant = (nint)Marshalling.VariantFromType(returnType);
            signature.ReturnDestructor = returnType == Marshalling.TypeObject ? 0 : Marshalling.Destructor(returnType);
            signature.ReturnPlain = returnType != Marshalling.TypeObject && signature.ReturnDestructor == 0;
        }
        for (int i = 0; i < count; i++)
        {
            int argumentType = argumentTypes[i];
            if (argumentType != 0)
            {
                signature.FromVariant[i] = (nint)Marshalling.VariantToType(argumentType);
                signature.Destructors[i] = argumentType == Marshalling.TypeObject ? 0 : Marshalling.Destructor(argumentType);
                signature.Plain[i] = argumentType != Marshalling.TypeObject && signature.Destructors[i] == 0;
            }
        }
        return signature;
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

        classInfo.Properties!.Add(new PropertyEntry { Kind = PropertyEntry.Property, Info = property, Getter = getterIndex, Setter = setterIndex });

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
        classInfo.Properties!.Add(new PropertyEntry { Kind = PropertyEntry.Group, Info = new ValueInfo(name, 0, 0, "", 0, prefix, 64) });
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
        classInfo.Properties!.Add(new PropertyEntry { Kind = PropertyEntry.Subgroup, Info = new ValueInfo(name, 0, 0, "", 0, prefix, 256) });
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
        classInfo.Properties!.Add(new PropertyEntry { Kind = PropertyEntry.Category, Info = new ValueInfo(name, 0, 0, "", 0, "", PropertyUsageCategory) });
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
        classInfo.Constants ??= new List<KeyValuePair<string, long>>();
        classInfo.Constants.Add(new KeyValuePair<string, long>(name, value));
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
        int[] argumentTypes = new int[count];
        for (int i = 0; i < count; i++)
        {
            argumentTypes[i] = arguments[i].Type;
        }
        MethodSignature signature = MakeSignature(name, hasReturn, returns.Type, argumentTypes);
        signature.Arguments = arguments;
        signature.Returns = returns;
        signature.IsStatic = (flags & MethodFlagStatic) != 0;
        signature.Defaults = defaults;
        SetSignature(classInfo, index, signature);

        nint className = classInfo.NativeName;
        // Kept: a script instance finds the method by this name.
        nint methodName = Marshalling.NewStringName(name);
        classInfo.OwnedNames!.Add(methodName);
        classInfo.MethodsByName![methodName] = index;
        nint* strings = stackalloc nint[(count + 1) * 3];
        GDExtensionPropertyInfo* infos = stackalloc GDExtensionPropertyInfo[count + 1];
        int* metadata = stackalloc int[count + 1];
        for (int i = 0; i < count; i++)
        {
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
    }

    /// <summary>Writes a <see cref="ValueInfo"/> as Godot's struct. <paramref name="strings"/> has room for the three names it points to.</summary>
    internal static void FillInfo(GDExtensionPropertyInfo* destination, nint* strings, ValueInfo value)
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

    internal static void FreeInfo(nint* strings)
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
        classInfo.Signals ??= new List<SignalEntry>();
        classInfo.Signals.Add(new SignalEntry { Name = name, ArgumentNames = argumentNames, ArgumentTypes = argumentTypes, ArgumentClasses = argumentClasses });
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

    /// <summary>The number of C# classes that were registered before the classes of the editor.</summary>
    private static int s_firstEditorClass = -1;
    private static readonly List<nint> s_editorPlugins = new List<nint>();

    /// <summary>The C# classes that are registered from now on derive from classes of the editor.</summary>
    internal static void BeginEditorClasses()
    {
        s_firstEditorClass = s_extensionClasses.Count;
    }

    /// <summary>
    /// Gives the editor a C# class that derives from EditorPlugin as a plugin: the editor makes
    /// one instance of it when it starts, as it does for a plugin that is switched on.
    /// Called by generated code.
    /// </summary>
    public static void AddEditorPlugin(string className)
    {
        nint nativeName = Marshalling.NewStringName(className);
        Native.EditorAddPlugin(&nativeName);
        s_editorPlugins.Add(nativeName);
    }

    /// <summary>
    /// Gives the editor the class reference of a C# class, in the XML form of Godot's own
    /// class reference: the editor's help then shows what the doc comments of the class say.
    /// Called by generated code, in the editor only.
    /// </summary>
    public static void LoadDocumentation(string xml)
    {
        int byteCount = System.Text.Encoding.UTF8.GetByteCount(xml);
        byte* bytes = (byte*)NativeMemory.Alloc((nuint)byteCount + 1);
        try
        {
            fixed (char* chars = xml)
            {
                System.Text.Encoding.UTF8.GetBytes(chars, xml.Length, bytes, byteCount);
            }
            bytes[byteCount] = 0;
            // Godot copies what it reads.
            Native.EditorHelpLoadXml(bytes, byteCount);
        }
        finally
        {
            NativeMemory.Free(bytes);
        }
    }

    /// <summary>
    /// Takes the plugins out of the editor and the C# classes that derive from classes of the
    /// editor out of Godot, before the editor takes its own classes away.
    /// </summary>
    internal static void ShutdownEditor()
    {
        for (int i = s_editorPlugins.Count - 1; i >= 0; i--)
        {
            nint nativeName = s_editorPlugins[i];
            Native.EditorRemovePlugin(&nativeName);
            Marshalling.DestroyStringName(nativeName);
        }
        s_editorPlugins.Clear();
        if (s_firstEditorClass < 0)
        {
            return;
        }
        // An instance that is still there loses its class here. When the editor loads the C#
        // code again, Godot takes the C# object from it at once: the reference that object
        // holds has to be given back before.
        GodotObject.ReleaseInstanceTies(s_firstEditorClass);
        for (int i = s_extensionClasses.Count - 1; i >= s_firstEditorClass; i--)
        {
            ClassInfo info = s_extensionClasses[i];
            nint nativeName = info.NativeName;
            Native.ClassdbUnregisterExtensionClass(Native.Library, &nativeName);
            for (int n = 0; n < info.OwnedNames!.Count; n++)
            {
                Marshalling.DestroyStringName(info.OwnedNames[n]);
            }
            Marshalling.DestroyStringName(info.NativeName);
            s_byName.Remove(info.Name);
            s_extensionClasses.RemoveAt(i);
        }
        s_firstEditorClass = -1;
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
        s_byScriptPath.Clear();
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

    /// <summary>The editor loaded the extension again: a new C# object for a Godot object that stayed.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void* RecreateInstance(void* classUserdata, void* nativeObject)
    {
        try
        {
            ClassInfo info = s_extensionClasses[(int)(nint)classUserdata - 1];
            return GodotObject.RecreateForEngine(info, nativeObject);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the constructor of a C# class, for an object that stayed over a reload");
            return null;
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

    // ---- Godot's own handling of an object, for the C# classes that override the method ----

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void InstanceNotification(void* instance, int what, byte reversed)
    {
        try
        {
            // An object that is being collected while Godot shuts down is told nothing any more.
            GodotObject.FromInstanceHandle(instance)?._Notification(what);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_Notification of a C# class");
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte InstanceSet(void* instance, void* name, void* value)
    {
        try
        {
            return (byte)(InstanceOf(instance)._Set(GodotMarshal.ReadStringName(name), Variant.FromNative(value)) ? 1 : 0);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_Set of a C# class");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte InstanceGet(void* instance, void* name, void* result)
    {
        try
        {
            Variant value = InstanceOf(instance)._Get(GodotMarshal.ReadStringName(name));
            if (value.VariantType == Variant.Type.Nil)
            {
                return 0;
            }
            GodotMarshal.WriteVariant(result, value);
            return 1;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_Get of a C# class");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte InstancePropertyCanRevert(void* instance, void* name)
    {
        try
        {
            return (byte)(InstanceOf(instance)._PropertyCanRevert(GodotMarshal.ReadStringName(name)) ? 1 : 0);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_PropertyCanRevert of a C# class");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte InstancePropertyGetRevert(void* instance, void* name, void* result)
    {
        try
        {
            Variant value = InstanceOf(instance)._PropertyGetRevert(GodotMarshal.ReadStringName(name));
            GodotMarshal.WriteVariant(result, value);
            return 1;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_PropertyGetRevert of a C# class");
            return 0;
        }
    }

    /// <summary>
    /// The list of <c>_GetPropertyList</c> as Godot's structs, in one block of memory: the
    /// structs first, then for each of them the three names it points to.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static GDExtensionPropertyInfo* InstanceGetPropertyList(void* instance, uint* count)
    {
        *count = 0;
        try
        {
            Collections.Array<Collections.Dictionary>? list = InstanceOf(instance)._GetPropertyList();
            if (list == null || list.Count == 0)
            {
                return null;
            }
            int length = list.Count;
            byte* block = (byte*)NativeMemory.AllocZeroed((nuint)(length * (sizeof(GDExtensionPropertyInfo) + 3 * sizeof(nint))));
            GDExtensionPropertyInfo* infos = (GDExtensionPropertyInfo*)block;
            nint* strings = (nint*)(block + length * sizeof(GDExtensionPropertyInfo));
            for (int i = 0; i < length; i++)
            {
                using Collections.Dictionary entry = list[i];
                FillInfo(&infos[i], &strings[i * 3], InfoFromDictionary(entry));
            }
            *count = (uint)length;
            return infos;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_GetPropertyList of a C# class");
            return null;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void InstanceFreePropertyList(void* instance, GDExtensionPropertyInfo* list, uint count)
    {
        try
        {
            if (list == null)
            {
                return;
            }
            nint* strings = (nint*)((byte*)list + count * sizeof(GDExtensionPropertyInfo));
            for (uint i = 0; i < count; i++)
            {
                FreeInfo(&strings[i * 3]);
            }
            NativeMemory.Free(list);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the release of a property list");
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte InstanceValidateProperty(void* instance, GDExtensionPropertyInfo* property)
    {
        try
        {
            return ValidateProperty(InstanceOf(instance), property);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_ValidateProperty of a C# class");
            return 0;
        }
    }

    /// <summary>Lets <c>_ValidateProperty</c> of the object change how one property is listed.</summary>
    internal static byte ValidateProperty(GodotObject target, GDExtensionPropertyInfo* property)
    {
        {
            using var entry = new Collections.Dictionary();
            entry["name"] = GodotMarshal.ReadStringName(property->Name);
            entry["class_name"] = GodotMarshal.ReadStringName(property->ClassName);
            entry["type"] = (long)property->Type;
            entry["hint"] = (long)property->Hint;
            entry["hint_string"] = GodotMarshal.ReadString(property->HintString);
            entry["usage"] = (long)property->Usage;
            target._ValidateProperty(entry);

            ValueInfo changed = InfoFromDictionary(entry);
            using (var name = new StringName(changed.Name))
            using (var className = new StringName(changed.ClassName))
            {
                GodotMarshal.WriteStringName(property->Name, name);
                GodotMarshal.WriteStringName(property->ClassName, className);
            }
            GodotMarshal.WriteString(property->HintString, changed.HintString);
            property->Type = changed.Type;
            property->Hint = (uint)changed.Hint;
            property->Usage = changed.Usage;
            return 1;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void InstanceToString(void* instance, byte* isValid, void* result)
    {
        *isValid = 0;
        try
        {
            string? text = InstanceOf(instance)._ToString();
            if (text != null)
            {
                GodotMarshal.WriteString(result, text);
                *isValid = 1;
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_ToString of a C# class");
        }
    }

    /// <summary>A property as a script describes it in a dictionary: "name", "type" and the rest.</summary>
    internal static ValueInfo InfoFromDictionary(Collections.Dictionary entry)
    {
        string name = entry.TryGetValue("name", out Variant value) ? value.AsString() : "";
        int type = entry.TryGetValue("type", out value) ? value.AsInt32() : 0;
        string className = entry.TryGetValue("class_name", out value) ? value.AsString() : "";
        int hint = entry.TryGetValue("hint", out value) ? value.AsInt32() : 0;
        string hintString = entry.TryGetValue("hint_string", out value) ? value.AsString() : "";
        uint usage = entry.TryGetValue("usage", out value) ? (uint)value.AsInt64() : ValueInfo.UsageDefault;
        return new ValueInfo(name, type, 0, className, hint, hintString, usage);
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
    /// a scene file, and every read or write of an exported property). The
    /// Variants are turned into typed values and the same typed dispatch as for
    /// a ptrcall does the work. Arguments the caller left out get their default
    /// values here: Godot passes on what it was given.
    ///
    /// Every exported property is read and written this way, so the method looks
    /// nothing up that the registration could look up, clears no memory it does not
    /// have to, and has one try block: under IL2X each try block costs as much as
    /// the rest of a short call.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void MethodCall(void* methodUserdata, void* instance, void** arguments, long argumentCount, void* result, GDExtensionCallError* error)
    {
        ClassInfo info = Unpack(methodUserdata, out int index);
        CallWithVariants(info, info.Methods![index]!, info.CallMethod!, index, instance, arguments, argumentCount, result, error);
    }

    /// <summary>
    /// Calls a method of a C# class with Variants: a registered method by its number, or (for a
    /// script instance) an overridden virtual method. <paramref name="instance"/> is the handle of
    /// the C# object. The result is written into <paramref name="result"/>, which is a Variant already.
    /// </summary>
    internal static void CallWithVariants(ClassInfo info, MethodSignature signature, PtrCallDispatch dispatch, int index, void* instance, void** arguments, long argumentCount, void* result, GDExtensionCallError* error)
    {
        // What has to be given back, also after an exception.
        ValueSlot* values = null;
        NativeVariant* missing = null;
        nint[]? destructors = null;
        int processed = 0;
        int madeDefaults = 0;
        try
        {
            int[] types = signature.ArgumentTypes;
            int count = types.Length;

            if (argumentCount > count)
            {
                error->Error = CallErrorTooManyArguments;
                error->Expected = count;
                return;
            }
            Variant[] defaults = signature.Defaults;
            int required = count - defaults.Length;
            if (argumentCount < required)
            {
                error->Error = CallErrorTooFewArguments;
                error->Expected = required;
                return;
            }

            GodotObject target = signature.IsStatic ? null! : InstanceOf(instance);
            void** pointers = null;
            if (count > 0)
            {
                ValueSlot* stackValues = stackalloc ValueSlot[count];
                void** stackPointers = stackalloc void*[count];
                NativeVariant* stackMissing = stackalloc NativeVariant[defaults.Length + 1];
                values = stackValues;
                pointers = stackPointers;
                missing = stackMissing;
                destructors = signature.Destructors;
                nint[] fromVariant = signature.FromVariant;
                bool[] plain = signature.Plain;
                for (int i = 0; i < count; i++)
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
                    int type = types[i];
                    if (type == 0)
                    {
                        // Any value: the Variant itself.
                        pointers[i] = source;
                        processed++;
                        continue;
                    }
                    // Reading the type of a Variant is one read of memory: no word to the collector for it.
                    int actual = ((delegate* unmanaged[Cdecl, SuppressGCTransition]<void*, int>)Native.VariantGetType)(source);
                    if (actual != type && Native.VariantCanConvertStrict(actual, type) == 0)
                    {
                        error->Error = CallErrorInvalidArgument;
                        error->Argument = i;
                        error->Expected = type;
                        MethodCallCleanUp(values, destructors, processed, missing, madeDefaults);
                        return;
                    }
                    if (plain[i])
                    {
                        ((delegate* unmanaged[Cdecl, SuppressGCTransition]<void*, void*, void>)fromVariant[i])(&values[i], source);
                    }
                    else
                    {
                        ((delegate* unmanaged[Cdecl]<void*, void*, void>)fromVariant[i])(&values[i], source);
                    }
                    pointers[i] = &values[i];
                    processed++;
                }
            }

            if (!signature.HasReturn)
            {
                dispatch(target, index, pointers, null);
            }
            else if (signature.ReturnType == 0)
            {
                // Any value: written straight into the Variant Godot gave for the result.
                dispatch(target, index, pointers, result);
            }
            else
            {
                // The method writes the whole value, as its last step: nothing of it has to be cleared first.
                ValueSlot returned;
                Unsafe.SkipInit(out returned);
                dispatch(target, index, pointers, &returned);
                if (signature.ReturnPlain)
                {
                    ((delegate* unmanaged[Cdecl, SuppressGCTransition]<void*, void*, void>)signature.ToVariant)(result, &returned);
                }
                else
                {
                    ((delegate* unmanaged[Cdecl]<void*, void*, void>)signature.ToVariant)(result, &returned);
                }
                if (signature.ReturnType == Marshalling.TypeObject)
                {
                    // The typed result holds a reference of a reference counted object; the Variant took its own.
                    GodotObject.ReleaseResultReference(*(void**)&returned);
                }
                else if (signature.ReturnDestructor != 0)
                {
                    ((delegate* unmanaged[Cdecl]<void*, void>)signature.ReturnDestructor)(&returned);
                }
            }
            error->Error = CallOk;
            if (count > 0)
            {
                MethodCallCleanUp(values, destructors, processed, missing, madeDefaults);
            }
        }
        catch (Exception exception)
        {
            MethodCallCleanUp(values, destructors, processed, missing, madeDefaults);
            ErrorReporting.Report(exception, "a method of a C# class");
            // The exception is reported; to the caller the method returned nothing.
            error->Error = CallOk;
        }
    }

    /// <summary>Destroys the typed arguments and the default values that one call of <see cref="MethodCall"/> made.</summary>
    private static void MethodCallCleanUp(ValueSlot* values, nint[]? destructors, int processed, NativeVariant* missing, int madeDefaults)
    {
        for (int i = 0; i < processed; i++)
        {
            nint destructor = destructors![i];
            if (destructor != 0)
            {
                ((delegate* unmanaged[Cdecl]<void*, void>)destructor)(&values[i]);
            }
        }
        for (int i = 0; i < madeDefaults; i++)
        {
            Native.VariantDestroy(&missing[i]);
        }
    }
}
