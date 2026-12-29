using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Godot.NativeInterop;

/// <summary>What ties the C# object of a script instance to its script.</summary>
internal sealed unsafe class ScriptTie
{
    /// <summary>The script, a Godot object. The instance holds one reference of it.</summary>
    public void* Script;
    /// <summary>The script language, which lives as long as the extension.</summary>
    public void* Language;
    public ClassInfo Info = null!;
    public ScriptMembers Members = null!;
}

/// <summary>
/// A C# class as a script: what the script language of GodotIL2X (C# code that is compiled
/// into the game, <c>addons/godot_il2x/managed/GodotIL2X.Scripting</c>) asks the bindings.
///
/// A registered C# class is a class of Godot. The same class is a script when one file of
/// the project is named after it. An instance of the script is a C# object of the class
/// that takes an object Godot has already, instead of making its own; Godot reaches it
/// by name, with Variants, through the functions here.
/// </summary>
public static unsafe class ScriptBridge
{
    private const uint UsageStorage = 2;
    private const uint UsageScriptVariable = 4096;

    private static GDExtensionScriptInstanceInfo3* s_info;

    // The objects that have a C# script: what Godot holds for each (the data of a script
    // instance, or the address of a stand-in) with the id of the object.
    private static readonly Dictionary<nint, ulong> s_attached = new Dictionary<nint, ulong>();

    /// <summary>Called when Godot takes the C# classes away: at the end of the program, and in the editor before it loads a new build.</summary>
    public static Action? Stopping;

    // ---- Classes ----

    /// <summary>The name a class of Godot has in C# ("CpuParticles3D" for "CPUParticles3D", "GodotObject" for "Object"), or the name itself.</summary>
    public static string ManagedClassName(string godotName) => ClassRegistrar.ManagedName(godotName);

    /// <summary>The name inside Godot of a class of the bindings by its C# name ("Object" for "GodotObject"), or the name itself.</summary>
    public static string GodotClassName(string managedName) => ClassRegistrar.GodotName(managedName);

    /// <summary>The registered class of that name inside Godot, or null.</summary>
    public static ClassInfo? FindClassByName(string godotName) => ClassRegistrar.FindByName(godotName);

    /// <summary>The C# class that the file is as a script, or null: the file has no such class, or it is not built yet.</summary>
    public static ClassInfo? FindClass(string path) => ClassRegistrar.FindScriptClass(path);

    /// <summary>The files of the project that are scripts, as the build found them.</summary>
    public static string[] ScriptPaths() => ClassRegistrar.ScriptPaths();

    /// <summary>The class of the engine an object must be of to take a script of this class.</summary>
    public static string EngineClassName(ClassInfo info) => info.EngineClass.Name;

    public static bool IsTool(ClassInfo info) => (info.Flags & ClassRegistrar.ClassIsTool) != 0;

    public static bool IsAbstract(ClassInfo info) => info.Factory == null;

    public static string IconPath(ClassInfo info) => info.IconPath;

    /// <summary>True when <paramref name="info"/> is <paramref name="other"/> or derives from it.</summary>
    public static bool Inherits(ClassInfo info, ClassInfo other)
    {
        for (ClassInfo? current = info; current != null; current = current.Base)
        {
            if (ReferenceEquals(current, other))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The nearest C# base class that is a script too, or null.</summary>
    public static ClassInfo? BaseScriptClass(ClassInfo info)
    {
        for (ClassInfo? current = info.Base; current != null && current.IsExtension; current = current.Base)
        {
            if (current.ScriptPath != null)
            {
                return current;
            }
        }
        return null;
    }

    public static string? ScriptPath(ClassInfo info) => info.ScriptPath;

    /// <summary>True for a method the class gives to Godot and for a virtual method of the engine it overrides.</summary>
    public static bool HasMethod(ClassInfo info, StringName method)
    {
        return ClassRegistrar.MembersOf(info).Methods.ContainsKey(method.NativeValue);
    }

    /// <summary>The number of arguments of such a method, or -1.</summary>
    public static int MethodArgumentCount(ClassInfo info, StringName method)
    {
        MethodSignature? signature = FindSignature(ClassRegistrar.MembersOf(info), method.NativeValue, out _, out _);
        return signature == null ? -1 : signature.ArgumentTypes.Length;
    }

    /// <summary>True when the method needs no object.</summary>
    public static bool IsStaticMethod(ClassInfo info, StringName method)
    {
        MethodSignature? signature = FindSignature(ClassRegistrar.MembersOf(info), method.NativeValue, out _, out _);
        return signature != null && signature.IsStatic;
    }

    public static bool HasSignal(ClassInfo info, StringName signal)
    {
        return ClassRegistrar.MembersOf(info).Signals.ContainsKey(signal.NativeValue);
    }

    public static bool HasProperty(ClassInfo info, StringName property)
    {
        return ClassRegistrar.MembersOf(info).Properties.ContainsKey(property.NativeValue);
    }

    /// <summary>
    /// The exported properties with their headings, base classes first, each as the dictionary
    /// Godot uses for a property ("name", "class_name", "type", "hint", "hint_string", "usage").
    /// </summary>
    public static Collections.Array PropertyList(ClassInfo info)
    {
        var list = new Collections.Array();
        List<ScriptProperty> properties = ClassRegistrar.MembersOf(info).PropertyList;
        for (int i = 0; i < properties.Count; i++)
        {
            PropertyEntry entry = properties[i].Entry;
            using Collections.Dictionary item = PropertyDictionary(entry.Info, entry.Kind == PropertyEntry.Property ? UsageScriptVariable : 0);
            list.Add(item);
        }
        return list;
    }

    /// <summary>The methods the class gives to Godot, each as the dictionary Godot uses for a method.</summary>
    public static Collections.Array MethodList(ClassInfo info)
    {
        var list = new Collections.Array();
        foreach (KeyValuePair<nint, ScriptMember> pair in ClassRegistrar.MembersOf(info).Methods)
        {
            if (pair.Value.IsVirtual)
            {
                continue;
            }
            using Collections.Dictionary item = MethodDictionary(pair.Value.Owner.Methods![pair.Value.Index]!);
            list.Add(item);
        }
        return list;
    }

    /// <summary>One method as the dictionary Godot uses, or an empty dictionary.</summary>
    public static Collections.Dictionary MethodInfo(ClassInfo info, StringName method)
    {
        MethodSignature? signature = FindSignature(ClassRegistrar.MembersOf(info), method.NativeValue, out _, out _);
        return signature == null ? new Collections.Dictionary() : MethodDictionary(signature);
    }

    /// <summary>The signals of the class and of its C# base classes, each as the dictionary Godot uses for a method.</summary>
    public static Collections.Array SignalList(ClassInfo info)
    {
        var list = new Collections.Array();
        foreach (KeyValuePair<nint, SignalEntry> pair in ClassRegistrar.MembersOf(info).Signals)
        {
            SignalEntry signal = pair.Value;
            using var item = new Collections.Dictionary();
            using var arguments = new Collections.Array();
            for (int i = 0; i < signal.ArgumentNames.Length; i++)
            {
                int type = signal.ArgumentTypes[i];
                using Collections.Dictionary argument = PropertyDictionary(new ValueInfo(signal.ArgumentNames[i], type, 0, signal.ArgumentClasses[i] ?? "", 0, "", type == 0 ? ValueInfo.UsageDefault | ValueInfo.UsageNilIsVariant : ValueInfo.UsageDefault), 0);
                arguments.Add(argument);
            }
            item["name"] = signal.Name;
            item["args"] = arguments;
            item["default_args"] = new Collections.Array();
            item["flags"] = 1L;
            item["id"] = 0L;
            using Collections.Dictionary nothing = PropertyDictionary(new ValueInfo("", 0), 0);
            item["return"] = nothing;
            list.Add(item);
        }
        return list;
    }

    /// <summary>The constants of the class and of its C# base classes, by name.</summary>
    public static Collections.Dictionary Constants(ClassInfo info)
    {
        var result = new Collections.Dictionary();
        for (ClassInfo? current = info; current != null && current.IsExtension; current = current.Base)
        {
            if (current.Constants == null)
            {
                continue;
            }
            for (int i = 0; i < current.Constants.Count; i++)
            {
                result[current.Constants[i].Key] = current.Constants[i].Value;
            }
        }
        return result;
    }

    /// <summary>The Variant types of the exported properties, in the order of <see cref="PropertyNames"/>. 0 is any value.</summary>
    public static int[] PropertyTypes(ClassInfo info)
    {
        var types = new List<int>();
        List<ScriptProperty> properties = ClassRegistrar.MembersOf(info).PropertyList;
        for (int i = 0; i < properties.Count; i++)
        {
            if (properties[i].Entry.Kind == PropertyEntry.Property)
            {
                types.Add(properties[i].Entry.Info.Type);
            }
        }
        return types.ToArray();
    }

    /// <summary>The names of the exported properties.</summary>
    public static string[] PropertyNames(ClassInfo info)
    {
        var names = new List<string>();
        List<ScriptProperty> properties = ClassRegistrar.MembersOf(info).PropertyList;
        for (int i = 0; i < properties.Count; i++)
        {
            if (properties[i].Entry.Kind == PropertyEntry.Property)
            {
                names.Add(properties[i].Entry.Info.Name);
            }
        }
        return names.ToArray();
    }

    /// <summary>What other peers may call, as <c>Script.get_rpc_config</c> gives it: a dictionary by method name.</summary>
    public static Collections.Dictionary RpcConfig(ClassInfo info)
    {
        var result = new Collections.Dictionary();
        var chain = new List<ClassInfo>();
        for (ClassInfo? current = info; current != null && current.IsExtension; current = current.Base)
        {
            chain.Insert(0, current);
        }
        for (int c = 0; c < chain.Count; c++)
        {
            List<RpcMethod>? rpcs = chain[c].Rpcs;
            for (int i = 0; rpcs != null && i < rpcs.Count; i++)
            {
                RpcMethod rpc = rpcs[i];
                using var config = new Collections.Dictionary();
                config["rpc_mode"] = rpc.Mode;
                config["transfer_mode"] = rpc.TransferMode;
                config["call_local"] = rpc.CallLocal;
                config["channel"] = rpc.Channel;
                result[new StringName(rpc.Name)] = config;
            }
        }
        return result;
    }

    private static Collections.Dictionary PropertyDictionary(ValueInfo info, uint moreUsage)
    {
        var item = new Collections.Dictionary();
        item["name"] = info.Name;
        item["class_name"] = new StringName(info.ClassName ?? "");
        item["type"] = (long)info.Type;
        item["hint"] = (long)info.Hint;
        item["hint_string"] = info.HintString ?? "";
        item["usage"] = (long)(info.Usage | moreUsage);
        return item;
    }

    private static Collections.Dictionary MethodDictionary(MethodSignature signature)
    {
        var item = new Collections.Dictionary();
        using var arguments = new Collections.Array();
        for (int i = 0; i < signature.Arguments.Length; i++)
        {
            using Collections.Dictionary argument = PropertyDictionary(signature.Arguments[i], 0);
            arguments.Add(argument);
        }
        using var defaults = new Collections.Array();
        for (int i = 0; i < signature.Defaults.Length; i++)
        {
            defaults.Add(signature.Defaults[i]);
        }
        item["name"] = signature.Name;
        item["args"] = arguments;
        item["default_args"] = defaults;
        item["flags"] = signature.IsStatic ? 33L : 1L;
        item["id"] = 0L;
        using Collections.Dictionary returns = PropertyDictionary(signature.HasReturn ? signature.Returns : new ValueInfo("", 0), 0);
        item["return"] = returns;
        return item;
    }

    private static MethodSignature? FindSignature(ScriptMembers members, nint name, out ScriptMember member, out PtrCallDispatch? dispatch)
    {
        dispatch = null;
        if (!members.Methods.TryGetValue(name, out member))
        {
            return null;
        }
        if (member.IsVirtual)
        {
            dispatch = member.Owner.CallVirtual;
            List<MethodSignature?> signatures = member.Owner.VirtualSignatures!;
            return member.Index < signatures.Count ? signatures[member.Index] : null;
        }
        dispatch = member.Owner.CallMethod;
        return member.Owner.Methods![member.Index];
    }

    // ---- Instances ----

    /// <summary>
    /// Makes the instance of a script for an object Godot has: a C# object of the class, which
    /// becomes the C# object of that Godot object. Returns Godot's ScriptInstance, the result of
    /// <c>ScriptExtension._InstanceCreate</c>. Throws when the object cannot take the script.
    /// </summary>
    public static void* CreateInstance(ClassInfo info, GodotObject script, GodotObject language, GodotObject owner)
    {
        void* ownerPtr = owner.NativePtr;
        if (GodotObject.HoldsState(owner))
        {
            throw new InvalidOperationException("The object is of the C# class " + owner.GetType().Name + " already (as a class of Godot or through another C# script): it cannot take the C# script " + info.Name + " as well. Derive the class of the script from that class and create the object as that class, or attach the script to an object of a class of the engine.");
        }
        if (Native.ObjectCastTo(ownerPtr, (void*)info.EngineClass.ClassTag) == null)
        {
            throw new InvalidOperationException("The C# script " + info.Name + " is for objects of the class " + info.EngineClass.Name + ", and this object is of another class.");
        }

        var tie = new ScriptTie();
        tie.Script = script.NativePtr;
        tie.Language = language.NativePtr;
        tie.Info = info;
        tie.Members = ClassRegistrar.MembersOf(info);
        // "owner" is a wrapper: it stands for nothing once the C# object of the script took its place.
        void* handle = GodotObject.CreateScriptObject(info, ownerPtr, tie);
        GodotObject.Reference(tie.Script);
        // What Godot passes back with every call: the handle of the C# object, then the script and
        // the language, which are asked for also when the C# object is gone.
        void** data = (void**)NativeMemory.Alloc((nuint)(3 * sizeof(void*)));
        data[0] = handle;
        data[1] = tie.Script;
        data[2] = tie.Language;
        lock (s_attached)
        {
            s_attached[(nint)data] = Native.ObjectGetInstanceId(ownerPtr);
        }
        return Native.ScriptInstanceCreate3(Info(), data);
    }

    /// <summary>
    /// Makes Godot's own stand-in for a script instance, for the editor: it keeps the values of
    /// the properties and runs no code. Returns Godot's ScriptInstance, the result of
    /// <c>ScriptExtension._PlaceholderInstanceCreate</c>.
    /// </summary>
    public static void* CreatePlaceholder(GodotObject language, GodotObject script, GodotObject owner)
    {
        void* ownerPtr = owner.NativePtr;
        void* placeholder = Native.PlaceholderScriptInstanceCreate(language.NativePtr, script.NativePtr, ownerPtr);
        if (placeholder != null)
        {
            lock (s_attached)
            {
                s_attached[(nint)placeholder] = Native.ObjectGetInstanceId(ownerPtr);
            }
        }
        return placeholder;
    }

    /// <summary>Godot deleted a stand-in.</summary>
    public static void ForgetPlaceholder(void* placeholder)
    {
        lock (s_attached)
        {
            s_attached.Remove((nint)placeholder);
        }
    }

    /// <summary>
    /// True where the C# code can be loaded again while Godot runs: in the editor on .NET.
    /// There Godot takes the C# classes away and gives them back with the code of the last build.
    /// </summary>
    public static bool CanReload => Native.ReloadServices != null;

    /// <summary>
    /// Before the editor loads the C# code again. Every object that runs a C# script gets
    /// Godot's stand-in in its place, with the values of its exported properties: nothing of
    /// the code that goes may be called any more. Returns the ids of all objects that have a
    /// C# script, as a stand-in or not; the code that comes gives them their instances back.
    /// </summary>
    public static long[] DetachForReload()
    {
        ulong[] owners;
        lock (s_attached)
        {
            owners = new ulong[s_attached.Count];
            s_attached.Values.CopyTo(owners, 0);
        }
        var ids = new long[owners.Length];
        for (int i = 0; i < owners.Length; i++)
        {
            ids[i] = (long)owners[i];
            try
            {
                GodotObject? owner = GodotObject.InstanceFromId(owners[i]);
                if (owner != null && owner.ScriptTie is ScriptTie tie)
                {
                    ReplaceWithPlaceholder(owner, tie);
                }
            }
            catch (Exception exception)
            {
                ErrorReporting.Report(exception, "the stand-in of a C# script instance");
            }
        }
        return ids;
    }

    private static void ReplaceWithPlaceholder(GodotObject owner, ScriptTie tie)
    {
        void* ownerPtr = owner.NativePtr;
        using Collections.Array properties = PropertyList(tie.Info);
        using var values = new Collections.Dictionary();
        string[] names = PropertyNames(tie.Info);
        for (int i = 0; i < names.Length; i++)
        {
            var name = new StringName(names[i]);
            values[name] = owner.Get(name);
        }
        void* placeholder = Native.PlaceholderScriptInstanceCreate(tie.Language, tie.Script, ownerPtr);
        if (placeholder == null)
        {
            return;
        }
        // The stand-in keeps the values that differ from the default values.
        UpdatePlaceholder(placeholder, properties, values);
        // Godot deletes the instance it had: "owner" stands for nothing from here on.
        Native.ObjectSetScriptInstance(ownerPtr, placeholder);
    }

    /// <summary>Gives a stand-in the list of properties (dictionaries, see <see cref="PropertyList"/>) and the default values by name.</summary>
    public static void UpdatePlaceholder(void* placeholder, Collections.Array properties, Collections.Dictionary values)
    {
        nint nativeProperties = properties.NativeValue;
        nint nativeValues = values.NativeValue;
        Native.PlaceholderScriptInstanceUpdate(placeholder, &nativeProperties, &nativeValues);
        GC.KeepAlive(properties);
        GC.KeepAlive(values);
    }

    /// <summary>Gives an object another script instance; Godot deletes the one it had.</summary>
    public static void SetInstance(GodotObject owner, void* scriptInstance)
    {
        Native.ObjectSetScriptInstance(owner.NativePtr, scriptInstance);
    }

    /// <summary>The address of a Godot object, for a table kept by address.</summary>
    public static nint AddressOf(GodotObject instance) => (nint)instance.NativePtr;

    private static GDExtensionScriptInstanceInfo3* Info()
    {
        if (s_info != null)
        {
            return s_info;
        }
        // Godot keeps the address for every instance, so the struct is never freed.
        var info = (GDExtensionScriptInstanceInfo3*)NativeMemory.AllocZeroed((nuint)sizeof(GDExtensionScriptInstanceInfo3));
        info->SetFunc = (delegate* unmanaged[Cdecl]<void*, void*, void*, byte>)&Set;
        info->GetFunc = (delegate* unmanaged[Cdecl]<void*, void*, void*, byte>)&Get;
        info->GetPropertyListFunc = (delegate* unmanaged[Cdecl]<void*, uint*, GDExtensionPropertyInfo*>)&GetPropertyList;
        info->FreePropertyListFunc = (delegate* unmanaged[Cdecl]<void*, GDExtensionPropertyInfo*, uint, void>)&FreePropertyList;
        info->PropertyCanRevertFunc = (delegate* unmanaged[Cdecl]<void*, void*, byte>)&PropertyCanRevert;
        info->PropertyGetRevertFunc = (delegate* unmanaged[Cdecl]<void*, void*, void*, byte>)&PropertyGetRevert;
        info->GetOwnerFunc = (delegate* unmanaged[Cdecl]<void*, void*>)&GetOwner;
        info->GetPropertyStateFunc = (delegate* unmanaged[Cdecl]<void*, delegate* unmanaged[Cdecl]<void*, void*, void*, void>, void*, void>)&GetPropertyState;
        info->GetPropertyTypeFunc = (delegate* unmanaged[Cdecl]<void*, void*, byte*, int>)&GetPropertyType;
        info->ValidatePropertyFunc = (delegate* unmanaged[Cdecl]<void*, GDExtensionPropertyInfo*, byte>)&ValidateProperty;
        info->HasMethodFunc = (delegate* unmanaged[Cdecl]<void*, void*, byte>)&HasMethodOfInstance;
        info->GetMethodArgumentCountFunc = (delegate* unmanaged[Cdecl]<void*, void*, byte*, long>)&GetMethodArgumentCount;
        info->CallFunc = (delegate* unmanaged[Cdecl]<void*, void*, void**, long, void*, GDExtensionCallError*, void>)&Call;
        info->NotificationFunc = (delegate* unmanaged[Cdecl]<void*, int, byte, void>)&Notification;
        info->ToStringFunc = (delegate* unmanaged[Cdecl]<void*, byte*, void*, void>)&ToStringOfInstance;
        info->RefcountIncrementedFunc = (delegate* unmanaged[Cdecl]<void*, void>)&RefcountIncremented;
        info->RefcountDecrementedFunc = (delegate* unmanaged[Cdecl]<void*, byte>)&RefcountDecremented;
        info->GetScriptFunc = (delegate* unmanaged[Cdecl]<void*, void*>)&GetScript;
        info->GetLanguageFunc = (delegate* unmanaged[Cdecl]<void*, void*>)&GetLanguage;
        info->FreeFunc = (delegate* unmanaged[Cdecl]<void*, void>)&Free;
        s_info = info;
        return info;
    }

    // ---- What Godot calls for a script instance. Each catches everything. ----
    // "instance" is the block CreateInstance made: its first entry is the handle of the C# object.

    private static GodotObject? Target(void* instance) => GodotObject.FromInstanceHandle(*(void**)instance);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte Set(void* instance, void* name, void* value)
    {
        try
        {
            GodotObject? target = Target(instance);
            ScriptTie? tie = target?.ScriptTie;
            if (tie == null)
            {
                return 0;
            }
            if (tie.Members.Properties.TryGetValue(*(nint*)name, out ScriptProperty property))
            {
                int setter = property.Entry.Setter;
                if (setter < 0)
                {
                    return 0;
                }
                GDExtensionCallError error = default;
                void* argument = value;
                ClassRegistrar.CallWithVariants(property.Owner, property.Owner.Methods![setter]!, property.Owner.CallMethod!, setter, *(void**)instance, &argument, 1, null, &error);
                return (byte)(error.Error == 0 ? 1 : 0);
            }
            if ((tie.Members.Flags & ClassRegistrar.ClassHasSet) != 0)
            {
                return (byte)(target!._Set(GodotMarshal.ReadStringName(name), Variant.FromNative(value)) ? 1 : 0);
            }
            return 0;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a property of a C# script");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte Get(void* instance, void* name, void* result)
    {
        try
        {
            GodotObject? target = Target(instance);
            ScriptTie? tie = target?.ScriptTie;
            if (tie == null)
            {
                return 0;
            }
            if (tie.Members.Properties.TryGetValue(*(nint*)name, out ScriptProperty property))
            {
                return ReadProperty(property, instance, result);
            }
            // What a script reads by name besides properties, as of a class of Godot:
            // "enemy.hit" is the signal, "enemy.take_hit" the method, "enemy.MAX_SPEED" the constant.
            nint key = *(nint*)name;
            if (tie.Members.Signals.ContainsKey(key))
            {
                GodotMarshal.WriteVariant(result, new Signal(target!, GodotMarshal.ReadStringName(name)));
                return 1;
            }
            if (tie.Members.Constants.TryGetValue(key, out long constant))
            {
                GodotMarshal.WriteVariant(result, constant);
                return 1;
            }
            if (tie.Members.Methods.TryGetValue(key, out ScriptMember member) && !member.IsVirtual)
            {
                GodotMarshal.WriteVariant(result, new Callable(target!, GodotMarshal.ReadStringName(name)));
                return 1;
            }
            if ((tie.Members.Flags & ClassRegistrar.ClassHasGet) != 0)
            {
                Variant value = target!._Get(GodotMarshal.ReadStringName(name));
                if (value.VariantType == Variant.Type.Nil)
                {
                    return 0;
                }
                GodotMarshal.WriteVariant(result, value);
                return 1;
            }
            return 0;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a property of a C# script");
            return 0;
        }
    }

    /// <summary>Reads an exported property through its getter and replaces the Variant at <paramref name="result"/>.</summary>
    private static byte ReadProperty(ScriptProperty property, void* instance, void* result)
    {
        int getter = property.Entry.Getter;
        NativeVariant value;
        Native.VariantNewNil(&value);
        GDExtensionCallError error = default;
        ClassRegistrar.CallWithVariants(property.Owner, property.Owner.Methods![getter]!, property.Owner.CallMethod!, getter, *(void**)instance, null, 0, &value, &error);
        if (error.Error != 0)
        {
            Native.VariantDestroy(&value);
            return 0;
        }
        Native.VariantDestroy(result);
        Native.VariantNewCopy(result, &value);
        Native.VariantDestroy(&value);
        return 1;
    }

    /// <summary>
    /// The exported properties with their headings, then what <c>_GetPropertyList</c> adds,
    /// in one block of memory: the structs first, then for each of them the three names it points to.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static GDExtensionPropertyInfo* GetPropertyList(void* instance, uint* count)
    {
        *count = 0;
        try
        {
            GodotObject? target = Target(instance);
            ScriptTie? tie = target?.ScriptTie;
            if (tie == null)
            {
                return null;
            }
            List<ScriptProperty> exported = tie.Members.PropertyList;
            Collections.Array<Collections.Dictionary>? more = (tie.Members.Flags & ClassRegistrar.ClassHasPropertyList) != 0 ? target!._GetPropertyList() : null;
            int moreCount = more == null ? 0 : more.Count;
            int length = exported.Count + moreCount;
            if (length == 0)
            {
                return null;
            }
            bool validates = (tie.Members.Flags & ClassRegistrar.ClassHasValidateProperty) != 0;
            byte* block = (byte*)NativeMemory.AllocZeroed((nuint)(length * (sizeof(GDExtensionPropertyInfo) + 3 * sizeof(nint))));
            GDExtensionPropertyInfo* infos = (GDExtensionPropertyInfo*)block;
            nint* strings = (nint*)(block + length * sizeof(GDExtensionPropertyInfo));
            for (int i = 0; i < exported.Count; i++)
            {
                ClassRegistrar.FillInfo(&infos[i], &strings[i * 3], exported[i].Entry.Info);
                if (exported[i].Entry.Kind == PropertyEntry.Property)
                {
                    infos[i].Usage |= UsageScriptVariable;
                    if (validates)
                    {
                        // Godot asks the class of the object for its own properties; for those
                        // of a script the script is the one to ask.
                        ClassRegistrar.ValidateProperty(target!, &infos[i]);
                    }
                }
            }
            for (int i = 0; i < moreCount; i++)
            {
                using Collections.Dictionary entry = more![i];
                int at = exported.Count + i;
                ClassRegistrar.FillInfo(&infos[at], &strings[at * 3], ClassRegistrar.InfoFromDictionary(entry));
            }
            *count = (uint)length;
            return infos;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the property list of a C# script");
            return null;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void FreePropertyList(void* instance, GDExtensionPropertyInfo* list, uint count)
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
                ClassRegistrar.FreeInfo(&strings[i * 3]);
            }
            NativeMemory.Free(list);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the release of a property list");
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte PropertyCanRevert(void* instance, void* name)
    {
        try
        {
            GodotObject? target = Target(instance);
            ScriptTie? tie = target?.ScriptTie;
            if (tie == null || (tie.Members.Flags & ClassRegistrar.ClassHasCanRevert) == 0)
            {
                return 0;
            }
            return (byte)(target!._PropertyCanRevert(GodotMarshal.ReadStringName(name)) ? 1 : 0);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_PropertyCanRevert of a C# script");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte PropertyGetRevert(void* instance, void* name, void* result)
    {
        try
        {
            GodotObject? target = Target(instance);
            ScriptTie? tie = target?.ScriptTie;
            if (tie == null || (tie.Members.Flags & ClassRegistrar.ClassHasGetRevert) == 0)
            {
                return 0;
            }
            GodotMarshal.WriteVariant(result, target!._PropertyGetRevert(GodotMarshal.ReadStringName(name)));
            return 1;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_PropertyGetRevert of a C# script");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void* GetOwner(void* instance)
    {
        try
        {
            return GodotObject.GetPtrOrNull(Target(instance));
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a C# script");
            return null;
        }
    }

    /// <summary>The values of the properties that are saved, for Godot's own reload of scripts and for the debugger.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void GetPropertyState(void* instance, delegate* unmanaged[Cdecl]<void*, void*, void*, void> add, void* userdata)
    {
        try
        {
            ScriptTie? tie = Target(instance)?.ScriptTie;
            if (tie == null)
            {
                return;
            }
            List<ScriptProperty> properties = tie.Members.PropertyList;
            for (int i = 0; i < properties.Count; i++)
            {
                ScriptProperty property = properties[i];
                if (property.Entry.Kind != PropertyEntry.Property || (property.Entry.Info.Usage & UsageStorage) == 0)
                {
                    continue;
                }
                NativeVariant value;
                Native.VariantNewNil(&value);
                if (ReadProperty(property, instance, &value) != 0)
                {
                    nint name = property.NativeName;
                    add(&name, &value, userdata);
                }
                Native.VariantDestroy(&value);
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the state of a C# script");
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static int GetPropertyType(void* instance, void* name, byte* isValid)
    {
        *isValid = 0;
        try
        {
            ScriptTie? tie = Target(instance)?.ScriptTie;
            if (tie != null && tie.Members.Properties.TryGetValue(*(nint*)name, out ScriptProperty property))
            {
                *isValid = 1;
                return property.Entry.Info.Type;
            }
            return 0;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a property of a C# script");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte ValidateProperty(void* instance, GDExtensionPropertyInfo* property)
    {
        try
        {
            GodotObject? target = Target(instance);
            ScriptTie? tie = target?.ScriptTie;
            if (tie == null || (tie.Members.Flags & ClassRegistrar.ClassHasValidateProperty) == 0)
            {
                return 0;
            }
            return ClassRegistrar.ValidateProperty(target!, property);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_ValidateProperty of a C# script");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte HasMethodOfInstance(void* instance, void* name)
    {
        try
        {
            ScriptTie? tie = Target(instance)?.ScriptTie;
            return (byte)(tie != null && tie.Members.Methods.ContainsKey(*(nint*)name) ? 1 : 0);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a C# script");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static long GetMethodArgumentCount(void* instance, void* name, byte* isValid)
    {
        *isValid = 0;
        try
        {
            ScriptTie? tie = Target(instance)?.ScriptTie;
            if (tie == null)
            {
                return 0;
            }
            MethodSignature? signature = FindSignature(tie.Members, *(nint*)name, out _, out _);
            if (signature == null)
            {
                return 0;
            }
            *isValid = 1;
            return signature.ArgumentTypes.Length;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a C# script");
            return 0;
        }
    }

    /// <summary>
    /// Godot calls a method of the object by name. It asks the script first for every call, also
    /// for each virtual method of the engine: a name the class does not have is answered with
    /// "no such method", and Godot goes on to the class of the object.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Call(void* instance, void* method, void** arguments, long argumentCount, void* result, GDExtensionCallError* error)
    {
        const int CallErrorInvalidMethod = 1;
        const int CallErrorInstanceIsNull = 5;
        ScriptTie? tie;
        MethodSignature? signature;
        ScriptMember member;
        PtrCallDispatch? dispatch;
        try
        {
            tie = Target(instance)?.ScriptTie;
            if (tie == null)
            {
                error->Error = CallErrorInstanceIsNull;
                return;
            }
            signature = FindSignature(tie.Members, *(nint*)method, out member, out dispatch);
            if (signature == null || !signature.Callable || dispatch == null)
            {
                error->Error = CallErrorInvalidMethod;
                return;
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "a call of a C# script");
            error->Error = CallErrorInvalidMethod;
            return;
        }
        ClassRegistrar.CallWithVariants(member.Owner, signature, dispatch, member.Index, *(void**)instance, arguments, argumentCount, result, error);
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Notification(void* instance, int what, byte reversed)
    {
        try
        {
            const int NotificationPredelete = 1;
            GodotObject? target = Target(instance);
            ScriptTie? tie = target?.ScriptTie;
            if (tie != null && (tie.Members.Flags & ClassRegistrar.ClassHasNotification) != 0)
            {
                target!._Notification(what);
            }
            if (what == NotificationPredelete)
            {
                // The object is destroyed: when the instance goes next, the object went with it.
                target?.MarkPredelete();
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_Notification of a C# script");
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void ToStringOfInstance(void* instance, byte* isValid, void* result)
    {
        *isValid = 0;
        try
        {
            GodotObject? target = Target(instance);
            ScriptTie? tie = target?.ScriptTie;
            if (tie == null || (tie.Members.Flags & ClassRegistrar.ClassHasToString) == 0)
            {
                return;
            }
            string? text = target!._ToString();
            if (text != null)
            {
                GodotMarshal.WriteString(result, text);
                *isValid = 1;
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "_ToString of a C# script");
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void RefcountIncremented(void* instance)
    {
        try
        {
            GodotObject.InstanceReferenceChanged(*(void**)instance);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the reference count of a C# script instance");
        }
    }

    /// <summary>Returns whether the object may die when the count is zero: it may, as for every C# object.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte RefcountDecremented(void* instance)
    {
        try
        {
            GodotObject.InstanceReferenceChanged(*(void**)instance);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the reference count of a C# script instance");
        }
        return 1;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void* GetScript(void* instance)
    {
        return ((void**)instance)[1];
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void* GetLanguage(void* instance)
    {
        return ((void**)instance)[2];
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Free(void* instance)
    {
        try
        {
            void** data = (void**)instance;
            void* script = data[1];
            lock (s_attached)
            {
                s_attached.Remove((nint)instance);
            }
            GodotObject.ScriptInstanceFreed(data[0]);
            NativeMemory.Free(data);
            if (script != null && GodotObject.Unreference(script))
            {
                // The instance held the last reference of its script.
                Native.ObjectDestroy(script);
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the release of a C# script instance");
        }
    }
}
