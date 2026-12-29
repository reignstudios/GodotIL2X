using System;
using System.Collections.Generic;

namespace Godot.NativeInterop;

/// <summary>
/// Calls one virtual method or one registered method of a C# node class, picked
/// by a number the source generator gave it. Arguments and result are in
/// Godot's pointer-call form: one address per value.
/// </summary>
public unsafe delegate void PtrCallDispatch(GodotObject instance, int index, void** arguments, void* result);

/// <summary>
/// What the bindings know about one Godot class: a class of the engine, or a C#
/// class registered as a node type. Created once at init, in base-first order.
/// </summary>
public sealed class ClassInfo
{
    internal ClassInfo(string name, ClassInfo? baseClass)
    {
        Name = name;
        Base = baseClass;
        Depth = baseClass == null ? 0 : baseClass.Depth + 1;
        EngineClass = this;
    }

    /// <summary>The class name as Godot knows it.</summary>
    public string Name { get; }

    public ClassInfo? Base { get; }

    /// <summary>The name as a Godot StringName, kept until the extension shuts down.</summary>
    internal nint NativeName;

    /// <summary>Number of base classes. Object is 0.</summary>
    internal int Depth;

    /// <summary>True for RefCounted and every class below it.</summary>
    internal bool IsRefCounted;

    /// <summary>True for a C# class registered with Godot, false for a class of the engine.</summary>
    internal bool IsExtension;

    /// <summary>The nearest class of the engine: the one Godot constructs for an instance.</summary>
    internal ClassInfo EngineClass;

    /// <summary>Engine classes: what object_cast_to checks against.</summary>
    internal nint ClassTag;

    /// <summary>Engine classes: makes the C# wrapper of an object that already exists.</summary>
    internal Func<nint, GodotObject>? Adopt;

    /// <summary>C# node classes: runs the class's constructor. Null for an abstract class.</summary>
    internal Func<GodotObject>? Factory;

    /// <summary>C# node classes: position in the registrar's list, part of the userdata given to Godot.</summary>
    internal int ExtensionIndex;

    internal PtrCallDispatch? CallVirtual;
    internal PtrCallDispatch? CallMethod;

    /// <summary>Overridden virtual methods: the value of the method's StringName, to its number.</summary>
    internal Dictionary<nint, int>? Virtuals;

    /// <summary>Registered methods by number. A hole is null.</summary>
    internal List<MethodSignature?>? Methods;

    /// <summary>StringNames this class owns besides its own name.</summary>
    internal List<nint>? OwnedNames;

    /// <summary>C# node classes: the methods other peers may call, of this class and of its C# base classes. Null when there are none.</summary>
    internal List<RpcMethod>? Rpcs;

    // ---- What a C# class is as a script. Godot's ClassDB has the same, but a script answers by itself. ----

    /// <summary>C# classes: the <c>Class...</c> flags the source generator gave.</summary>
    internal int Flags;

    /// <summary>C# classes: the path of the icon, or "".</summary>
    internal string IconPath = "";

    /// <summary>C# classes: the file ("res://...") that is this class as a script, or null.</summary>
    internal string? ScriptPath;

    /// <summary>C# classes: the registered methods of this class by the value of their StringName.</summary>
    internal Dictionary<nint, int>? MethodsByName;

    /// <summary>C# classes: the types of each overridden virtual method by number, for a call with Variants. Null: cannot be called so.</summary>
    internal List<MethodSignature?>? VirtualSignatures;

    /// <summary>C# classes: the exported properties and their headings, in the order of the class.</summary>
    internal List<PropertyEntry>? Properties;

    /// <summary>C# classes: the signals of this class.</summary>
    internal List<SignalEntry>? Signals;

    /// <summary>C# classes: the constants of this class by name.</summary>
    internal List<KeyValuePair<string, long>>? Constants;

    /// <summary>C# classes: what a script instance looks up by name, of this class and its C# base classes. Made when first needed.</summary>
    internal ScriptMembers? Members;
}

/// <summary>An exported property of a C# class, or a heading above the next ones.</summary>
internal sealed class PropertyEntry
{
    public const int Property = 0;
    public const int Group = 1;
    public const int Subgroup = 2;
    public const int Category = 3;

    public int Kind;
    /// <summary>The property. For a heading: its name, and its prefix as the hint string.</summary>
    public ValueInfo Info;
    public int Getter = -1;
    public int Setter = -1;
}

/// <summary>A signal of a C# class.</summary>
internal sealed class SignalEntry
{
    public string Name = "";
    public string[] ArgumentNames = System.Array.Empty<string>();
    public int[] ArgumentTypes = System.Array.Empty<int>();
    public string?[] ArgumentClasses = System.Array.Empty<string?>();
}

/// <summary>One name a script instance answers to.</summary>
internal struct ScriptMember
{
    /// <summary>The class that registered it: its dispatch is called.</summary>
    public ClassInfo Owner;
    public int Index;
    public bool IsVirtual;
}

/// <summary>A property of a script instance: who reads and writes it.</summary>
internal struct ScriptProperty
{
    public ClassInfo Owner;
    public PropertyEntry Entry;
    /// <summary>The name as a StringName of Godot, kept by the class.</summary>
    public nint NativeName;
}

/// <summary>Everything a script instance of one class looks up by name: its own members and those of its C# base classes.</summary>
internal sealed class ScriptMembers
{
    /// <summary>Methods and overridden virtual methods, by the value of the StringName.</summary>
    public readonly Dictionary<nint, ScriptMember> Methods = new Dictionary<nint, ScriptMember>();
    public readonly Dictionary<nint, ScriptProperty> Properties = new Dictionary<nint, ScriptProperty>();
    /// <summary>The properties with their headings, base classes first.</summary>
    public readonly List<ScriptProperty> PropertyList = new List<ScriptProperty>();
    public readonly Dictionary<nint, SignalEntry> Signals = new Dictionary<nint, SignalEntry>();
    public readonly Dictionary<nint, long> Constants = new Dictionary<nint, long>();
    public int Flags;
}

/// <summary>A method marked [Rpc]: what <c>Node.rpc_config</c> is told about it for every new instance.</summary>
internal sealed class RpcMethod
{
    public string Name = "";
    public long Mode;
    public bool CallLocal;
    public long TransferMode;
    public long Channel;
}

/// <summary>
/// Argument and return types of a registered method, as Variant type numbers.
/// The number 0 stands for "any value": the Variant itself is passed.
/// </summary>
internal sealed class MethodSignature
{
    /// <summary>The name inside Godot.</summary>
    public string Name = "";
    /// <summary>The arguments and the result as Godot is told about them. Empty for a virtual method.</summary>
    public ValueInfo[] Arguments = System.Array.Empty<ValueInfo>();
    public ValueInfo Returns;
    /// <summary>False when a type has no Variant (a pointer of a virtual method): not callable by name.</summary>
    public bool Callable = true;
    public int[] ArgumentTypes = null!;
    public bool HasReturn;
    public int ReturnType;
    public bool IsStatic;
    /// <summary>The values of the last arguments when a caller leaves them out.</summary>
    public Variant[] Defaults = System.Array.Empty<Variant>();
    /// <summary>For each argument Godot's function that makes the typed value from a Variant, or 0 for "any value".</summary>
    public nint[] FromVariant = System.Array.Empty<nint>();
    /// <summary>For each argument Godot's destructor of the typed value, or 0 when it needs none.</summary>
    public nint[] Destructors = System.Array.Empty<nint>();
    /// <summary>Godot's function that makes a Variant from the typed result, or 0.</summary>
    public nint ToVariant;
    /// <summary>Godot's destructor of the typed result, or 0 when it needs none.</summary>
    public nint ReturnDestructor;
    /// <summary>
    /// For each argument: its value is plain memory (a number, a vector, a color), so Godot's
    /// function that reads it from a Variant copies a few bytes and does nothing else.
    /// Such a function is called without telling the collector, as .NET allows for
    /// a short function that neither waits nor calls back ([SuppressGCTransition]).
    /// </summary>
    public bool[] Plain = System.Array.Empty<bool>();
    /// <summary>The same for the result.</summary>
    public bool ReturnPlain;
}
