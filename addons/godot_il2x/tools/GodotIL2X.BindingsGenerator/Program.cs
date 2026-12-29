using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace GodotIL2X.BindingsGenerator;

/// <summary>
/// Usage: GodotIL2X.BindingsGenerator &lt;extension_api.json&gt; &lt;output folder&gt; (--classes A;B;C | --all)
///
/// Writes one .g.cs file per engine class into the output folder, plus the
/// built-in value types and the global enums they use. With --classes only the
/// named classes and their base classes are written; a method that needs a type
/// outside that set, or a type the bindings cannot pass yet, is left out and
/// listed in skipped.txt. --all lifts the class filter.
/// </summary>
internal static class Program
{
    private static int Main(string[] arguments)
    {
        try
        {
            if (arguments.Length < 3)
            {
                Console.Error.WriteLine("Usage: GodotIL2X.BindingsGenerator <extension_api.json> <output folder> (--classes A;B;C | --all)");
                return 2;
            }
            string apiPath = arguments[0];
            string outputDir = arguments[1];
            HashSet<string>? wanted = null;
            if (arguments[2] == "--classes" && arguments.Length >= 4)
            {
                wanted = new HashSet<string>(arguments[3].Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
            else if (arguments[2] != "--all")
            {
                Console.Error.WriteLine("Expected --classes <names> or --all.");
                return 2;
            }

            using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(apiPath));
            var generator = new Generator(document.RootElement, wanted);
            Dictionary<string, string> files = generator.Run();

            Directory.CreateDirectory(outputDir);
            // Files of classes that are no longer written go first: on a file system that ignores case a
            // file to write may differ from one of them only in the case of its name.
            foreach (string existing in Directory.GetFiles(outputDir, "*.g.cs"))
            {
                if (!files.ContainsKey(Path.GetFileName(existing)))
                {
                    File.Delete(existing);
                }
            }
            int written = 0;
            foreach (KeyValuePair<string, string> file in files)
            {
                string path = Path.Combine(outputDir, file.Key);
                // An unchanged file keeps its time stamp, so the compiler has nothing to redo.
                if (!File.Exists(path) || File.ReadAllText(path) != file.Value)
                {
                    File.WriteAllText(path, file.Value, new UTF8Encoding(false));
                    written++;
                }
            }
            Console.WriteLine($"GodotIL2X bindings: {generator.ClassCount} classes, {generator.MethodCount} methods, {generator.SignalCount} signals, {generator.SkippedCount} members left out (see skipped.txt); {written} files changed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("GodotIL2X.BindingsGenerator failed: " + exception);
            return 1;
        }
    }
}

internal enum Kind
{
    Unsupported,
    Bool,
    Int,
    Float,
    String,
    StringName,
    NodePath,
    Struct,
    Enum,
    Object,
    Variant,
    /// <summary>An Array or a Dictionary, also a typed one: a C# object that holds Godot's value, which is one pointer.</summary>
    Collection,
    /// <summary>A packed array: a C# array as a result, a span as an argument, copied on the way.</summary>
    Packed,
    /// <summary>A Callable: a struct written by hand, which makes Godot's value for the time of a call.</summary>
    Callable,
    /// <summary>A pointer to memory of the engine, such as "AudioFrame*": passed as it is.</summary>
    Pointer,
}

/// <summary>A type of the API as the bindings pass it.</summary>
internal sealed class TypeInfo
{
    public Kind Kind;
    /// <summary>The C# type in a signature.</summary>
    public string CSharp = "";
    /// <summary>Why a method with this type is left out.</summary>
    public string Reason = "";
    /// <summary>Structs: true when every member is a number, so "Type(a, b, c)" maps to its constructor.</summary>
    public bool IsFlatStruct;
    public int FlatMemberCount;
    public bool StructOfFloats;
    /// <summary>Objects: the class is reference counted.</summary>
    public bool IsRefCounted;
    /// <summary>Collections: the class that holds Godot's value ("Godot.Collections.Array").</summary>
    public string Handle = "";
    /// <summary>Collections: the C# type is a generic class around <see cref="Handle"/>.</summary>
    public bool IsGeneric;
    /// <summary>Collections and packed arrays: the number of the type in Godot's Variant.</summary>
    public int VariantType;
    /// <summary>Packed arrays: the C# type of one element.</summary>
    public string Element = "";
    /// <summary>The C# type of a parameter, where that is not <see cref="CSharp"/>: a span for a packed array.</summary>
    public string? CSharpParameter;
}

internal sealed class Parameter
{
    public string Name = "";
    public TypeInfo Type = null!;
    /// <summary>C# default value, or null for a required parameter.</summary>
    public string? Default;
    /// <summary>For a struct default that C# cannot write as a constant: the expression used when null is passed.</summary>
    public string? NullableFallback;
}

internal sealed class EmittedMethod
{
    public string CSharpName = "";
    public TypeInfo? Returns;
    public List<Parameter> Parameters = new List<Parameter>();
    public bool IsStatic;
    public bool IsVararg;
}

internal sealed class Generator
{
    // Members of GodotObject written by hand, and of System.Object.
    private static readonly HashSet<string> s_reservedNames = new HashSet<string>
    {
        "Free", "Dispose", "NativePtr", "GetPtr", "FromNativePtr", "IsInstanceValid", "GetGodotClassInfo", "GodotAdopt",
        "GetPtrOrNull", "FromNativePtrOwned", "NativeInstance", "GodotSingleton", "Singleton", "ReleaseAllTies", "TieCount",
        "IsInstanceIdValid", "InstanceFromId",
        "Equals", "GetHashCode", "GetType", "ToString", "MemberwiseClone", "Finalize", "ReferenceEquals",
    };

    private readonly JsonElement _api;
    private readonly Dictionary<string, JsonElement> _classes = new Dictionary<string, JsonElement>();
    private readonly HashSet<string> _emitted = new HashSet<string>();
    private readonly List<string> _order = new List<string>();
    private readonly Dictionary<string, JsonElement> _structs = new Dictionary<string, JsonElement>();
    /// <summary>The structs of the engine that only pointers refer to ("AudioFrame"), with their fields as C writes them.</summary>
    private readonly Dictionary<string, string> _nativeStructs = new Dictionary<string, string>();
    private readonly Dictionary<string, int> _structSizes = new Dictionary<string, int>();
    private readonly HashSet<string> _globalEnums = new HashSet<string>();
    private readonly Dictionary<string, string> _classEnumNames = new Dictionary<string, string>();
    // The C# name of each signal, by "Class.signal".
    private readonly Dictionary<string, string> _signalNames = new Dictionary<string, string>();
    private readonly Dictionary<string, EmittedMethod> _methods = new Dictionary<string, EmittedMethod>();
    private readonly List<string> _skipped = new List<string>();
    private readonly bool _doublePrecision;
    private readonly HashSet<string> _singletons = new HashSet<string>();
    // The static members of the singleton class being written, which pass each call on to the instance.
    private StringBuilder? _forward;

    // Classes that hand-written parts of the bindings use (GetNode, GD.Load, PackedScene.Instantiate, ...).
    private static readonly string[] s_alwaysWritten = { "Node", "RefCounted", "Resource", "ResourceLoader", "PackedScene", "MultiplayerAPI", "MultiplayerPeer" };

    public int ClassCount => _order.Count;
    public int MethodCount { get; private set; }
    public int SignalCount { get; private set; }
    public int SkippedCount => _skipped.Count;

    /// <summary>The C# name of a class. A singleton's class is "EngineInstance": "Engine" is the static class that stands for the one instance.</summary>
    private string Cs(string className)
    {
        return _singletons.Contains(className) ? Naming.Class(className) + "Instance" : Naming.Class(className);
    }

    private long HashOf(string className, string methodName)
    {
        foreach (JsonElement method in _classes[className].GetProperty("methods").EnumerateArray())
        {
            if (method.GetProperty("name").GetString() == methodName)
            {
                return method.GetProperty("hash").GetInt64();
            }
        }
        throw new InvalidOperationException("extension_api.json has no method " + className + "." + methodName + ".");
    }

    public Generator(JsonElement api, HashSet<string>? wanted)
    {
        _api = api;
        _doublePrecision = api.GetProperty("header").GetProperty("precision").GetString() == "double";

        foreach (JsonElement c in api.GetProperty("classes").EnumerateArray())
        {
            _classes.Add(c.GetProperty("name").GetString()!, c);
        }
        foreach (JsonElement e in api.GetProperty("global_enums").EnumerateArray())
        {
            _globalEnums.Add(e.GetProperty("name").GetString()!);
        }

        if (api.TryGetProperty("native_structures", out JsonElement nativeStructures))
        {
            foreach (JsonElement s in nativeStructures.EnumerateArray())
            {
                _nativeStructs.Add(s.GetProperty("name").GetString()!, s.GetProperty("format").GetString()!);
            }
        }
        // The layout of the built-in value types, for a 64 bit build of the engine's precision.
        string configuration = _doublePrecision ? "double_64" : "float_64";
        foreach (JsonElement offsets in api.GetProperty("builtin_class_member_offsets").EnumerateArray())
        {
            if (offsets.GetProperty("build_configuration").GetString() == configuration)
            {
                foreach (JsonElement c in offsets.GetProperty("classes").EnumerateArray())
                {
                    _structs.Add(c.GetProperty("name").GetString()!, c);
                }
            }
        }
        foreach (JsonElement sizes in api.GetProperty("builtin_class_sizes").EnumerateArray())
        {
            if (sizes.GetProperty("build_configuration").GetString() == configuration)
            {
                foreach (JsonElement s in sizes.GetProperty("sizes").EnumerateArray())
                {
                    _structSizes[s.GetProperty("name").GetString()!] = s.GetProperty("size").GetInt32();
                }
            }
        }

        foreach (JsonElement s in api.GetProperty("singletons").EnumerateArray())
        {
            // A singleton is found by its name. Every one of Godot 4 is named as its class.
            if (s.GetProperty("name").GetString() == s.GetProperty("type").GetString())
            {
                _singletons.Add(s.GetProperty("name").GetString()!);
            }
        }

        // The classes to write: the wanted ones and their base classes, or all.
        IEnumerable<string> roots = wanted == null ? (IEnumerable<string>)_classes.Keys : wanted.Concat(s_alwaysWritten);
        foreach (string root in roots)
        {
            if (!_classes.ContainsKey(root))
            {
                throw new InvalidOperationException("extension_api.json has no class named " + root + ".");
            }
            for (string? name = root; name != null; name = BaseOf(name))
            {
                _emitted.Add(name);
            }
        }
        _order.AddRange(_emitted.OrderBy(Depth).ThenBy(static name => name, StringComparer.Ordinal));

        // Nested enums get their final names first, because methods of other classes refer to them.
        foreach (string className in _order)
        {
            HashSet<string> memberNames = MemberNamesWithBases(className);
            if (_classes[className].TryGetProperty("enums", out JsonElement enums))
            {
                foreach (JsonElement e in enums.EnumerateArray())
                {
                    string enumName = e.GetProperty("name").GetString()!;
                    string csharp = Naming.PascalToPascal(enumName);
                    // Godot's C# API does the same when a property has the enum's name, and always for these three.
                    if (memberNames.Contains(csharp) || csharp == Naming.Class(className)
                        || (className == "LineBase3D" && (enumName == "MaterialMode" || enumName == "MeshAlignment" || enumName == "TilingMode")))
                    {
                        csharp += "Enum";
                    }
                    _classEnumNames[className + "." + enumName] = csharp;
                }
            }
        }
        NameSignals();
    }

    /// <summary>
    /// Gives every signal its C# name: the name in PascalCase, with "Signal" behind it when a
    /// method, property, enum or constant of the class, of a base class or of a derived class
    /// has that name already (Godot's own C# API does the same).
    /// </summary>
    private void NameSignals()
    {
        var own = new Dictionary<string, HashSet<string>>();
        var children = new Dictionary<string, List<string>>();
        foreach (string className in _order)
        {
            JsonElement c = _classes[className];
            var names = new HashSet<string>();
            if (c.TryGetProperty("methods", out JsonElement methods))
            {
                foreach (JsonElement m in methods.EnumerateArray())
                {
                    names.Add(Naming.Pascal(m.GetProperty("name").GetString()!));
                }
            }
            if (c.TryGetProperty("properties", out JsonElement properties))
            {
                foreach (JsonElement p in properties.EnumerateArray())
                {
                    names.Add(Naming.Pascal(p.GetProperty("name").GetString()!));
                }
            }
            if (c.TryGetProperty("enums", out JsonElement enums))
            {
                foreach (JsonElement e in enums.EnumerateArray())
                {
                    names.Add(_classEnumNames[className + "." + e.GetProperty("name").GetString()]);
                }
            }
            if (c.TryGetProperty("constants", out JsonElement constants))
            {
                foreach (JsonElement constant in constants.EnumerateArray())
                {
                    names.Add(Naming.Pascal(constant.GetProperty("name").GetString()!));
                }
            }
            names.Add(Cs(className));
            names.Add(Naming.Class(className));
            own[className] = names;
            string? baseName = BaseOf(className);
            if (baseName != null)
            {
                if (!children.TryGetValue(baseName, out List<string>? list))
                {
                    children[baseName] = list = new List<string>();
                }
                list.Add(className);
            }
        }

        bool BelowHas(string className, string name)
        {
            if (!children.TryGetValue(className, out List<string>? list))
            {
                return false;
            }
            foreach (string child in list)
            {
                if (own[child].Contains(name) || BelowHas(child, name))
                {
                    return true;
                }
            }
            return false;
        }

        foreach (string className in _order)
        {
            if (!_classes[className].TryGetProperty("signals", out JsonElement signals))
            {
                continue;
            }
            foreach (JsonElement signal in signals.EnumerateArray())
            {
                string godotName = signal.GetProperty("name").GetString()!;
                string csharp = Naming.Pascal(godotName);
                bool taken = s_reservedNames.Contains(csharp) || csharp == "SignalName" || csharp == "ToSignal" || BelowHas(className, csharp);
                for (string? name = className; name != null && !taken; name = BaseOf(name))
                {
                    taken = own[name].Contains(csharp);
                }
                _signalNames[className + "." + godotName] = taken ? csharp + "Signal" : csharp;
            }
        }
    }

    /// <summary>True when a base class has a signal with this C# name: the one of the derived class hides it.</summary>
    private bool BaseHasSignal(string className, string csharpName)
    {
        for (string? name = BaseOf(className); name != null; name = BaseOf(name))
        {
            if (_classes[name].TryGetProperty("signals", out JsonElement signals))
            {
                foreach (JsonElement signal in signals.EnumerateArray())
                {
                    if (_signalNames[name + "." + signal.GetProperty("name").GetString()] == csharpName)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    /// <summary>
    /// The signals of a class: for each one an event (and, when the signal has arguments, the
    /// delegate type of its handlers), and the class SignalName with the names of them all.
    /// The types go to <paramref name="nested"/>, which for a singleton is its static class.
    /// </summary>
    private void WriteSignals(StringBuilder text, StringBuilder nested, string className, bool isSingleton)
    {
        JsonElement c = _classes[className];
        string? baseName = BaseOf(className);
        // From inside the class of a singleton's instance its nested types are those of the static class.
        string holder = isSingleton ? "global::Godot." + Naming.Class(className) + "." : "";
        var names = new StringBuilder();

        if (c.TryGetProperty("signals", out JsonElement signals))
        {
            foreach (JsonElement signal in signals.EnumerateArray())
            {
                string godotName = signal.GetProperty("name").GetString()!;
                string label = className + "." + godotName + " (signal)";
                string csharpName = _signalNames[className + "." + godotName];

                var parameters = new List<Parameter>();
                string? unsupported = null;
                if (signal.TryGetProperty("arguments", out JsonElement argumentList))
                {
                    foreach (JsonElement argument in argumentList.EnumerateArray())
                    {
                        TypeInfo type = Resolve(argument.GetProperty("type").GetString()!, Meta(argument));
                        if (type.Kind == Kind.Unsupported)
                        {
                            unsupported = type.Reason;
                            break;
                        }
                        parameters.Add(new Parameter { Name = Naming.Parameter(argument.GetProperty("name").GetString()!), Type = type });
                    }
                }
                if (unsupported != null)
                {
                    _skipped.Add(label + ": " + unsupported);
                    continue;
                }

                string hide = !isSingleton && BaseHasSignal(className, csharpName) ? "new " : "";
                names.AppendLine("            public static readonly StringName " + csharpName + " = \"" + godotName + "\";");
                string signalName = holder + "SignalName." + csharpName;
                string delegateType;
                string connect;
                if (parameters.Count == 0)
                {
                    delegateType = "Action";
                    connect = "Callable.From(value)";
                }
                else
                {
                    string delegateName = csharpName + "EventHandler";
                    delegateType = holder + delegateName;
                    string trampoline = "GodotTrampoline" + csharpName;
                    connect = "Callable.CreateWithTrampoline(value, " + trampoline + ", " + parameters.Count.ToString(CultureInfo.InvariantCulture) + ")";

                    var signature = new StringBuilder();
                    var read = new StringBuilder();
                    for (int i = 0; i < parameters.Count; i++)
                    {
                        string index = i.ToString(CultureInfo.InvariantCulture);
                        signature.Append(i > 0 ? ", " : "").Append(parameters[i].Type.CSharp).Append(' ').Append(parameters[i].Name);
                        read.Append(i > 0 ? ", " : "").Append(parameters[i].Type.Kind == Kind.Variant ? "args[" + index + "]" : "args[" + index + "].As<" + parameters[i].Type.CSharp + ">()");
                    }
                    nested.AppendLine();
                    nested.AppendLine("        /// <summary>A handler of the signal <c>" + godotName + "</c>.</summary>");
                    nested.AppendLine("        public " + hide + "delegate void " + delegateName + "(" + signature + ");");

                    text.AppendLine();
                    text.AppendLine("        private static Variant " + trampoline + "(Delegate target, CallableArgs args)");
                    text.AppendLine("        {");
                    text.AppendLine("            ((" + delegateType + ")target)(" + read + ");");
                    text.AppendLine("            return default;");
                    text.AppendLine("        }");
                }

                text.AppendLine();
                text.AppendLine("        /// <summary>The signal <c>" + godotName + "</c>: += connects a handler, -= disconnects it.</summary>");
                text.AppendLine("        public " + hide + "event " + delegateType + " " + csharpName);
                text.AppendLine("        {");
                text.AppendLine("            add { GodotConnectEvent(" + signalName + ", " + connect + "); }");
                text.AppendLine("            remove { GodotDisconnectEvent(" + signalName + ", " + connect + "); }");
                text.AppendLine("        }");
                if (_forward != null)
                {
                    _forward.AppendLine();
                    _forward.AppendLine("        public static event " + delegateType + " " + csharpName);
                    _forward.AppendLine("        {");
                    _forward.AppendLine("            add { Singleton." + csharpName + " += value; }");
                    _forward.AppendLine("            remove { Singleton." + csharpName + " -= value; }");
                    _forward.AppendLine("        }");
                }
                SignalCount++;
            }
        }

        // Every class has it, so that a derived class finds the names of its base classes in its own.
        string baseNames = baseName == null ? "" : " : " + (_singletons.Contains(baseName) ? "global::Godot." + Naming.Class(baseName) : Cs(baseName)) + ".SignalName";
        nested.AppendLine();
        nested.AppendLine("        /// <summary>The names of the signals of " + className + ", for Connect, EmitSignal and ToSignal.</summary>");
        nested.AppendLine("        public " + (baseName != null && !isSingleton ? "new " : "") + "class SignalName" + baseNames);
        nested.AppendLine("        {");
        nested.Append(names);
        nested.AppendLine("        }");
    }

    public Dictionary<string, string> Run()
    {
        var files = new Dictionary<string, string>();
        foreach (string className in _order)
        {
            files[Cs(className) + ".g.cs"] = WriteClass(className);
        }
        files["EngineClasses.g.cs"] = WriteRegistration();
        files["GlobalEnums.g.cs"] = WriteGlobalEnums();
        files["GD.g.cs"] = WriteUtilityFunctions();
        files["Structs.g.cs"] = WriteStructs();
        files["NativeStructures.g.cs"] = WriteNativeStructs();

        var report = new StringBuilder();
        report.AppendLine("What the bindings generator left out of Godot's API, and why.");
        report.AppendLine();
        report.AppendLine(_order.Count.ToString(CultureInfo.InvariantCulture) + " classes, " + MethodCount.ToString(CultureInfo.InvariantCulture) + " methods and functions and "
            + SignalCount.ToString(CultureInfo.InvariantCulture) + " signals were written. "
            + _skipped.Count.ToString(CultureInfo.InvariantCulture) + " members were left out.");
        int editorClasses = _order.Count(IsEditorClass);
        if (editorClasses > 0)
        {
            report.AppendLine(editorClasses.ToString(CultureInfo.InvariantCulture) + " of the classes are classes of the editor: they exist only there, and are registered only there.");
        }
        report.AppendLine();
        report.AppendLine("By reason:");
        var reasons = new Dictionary<string, int>();
        foreach (string line in _skipped)
        {
            string reason = ReasonGroup(line.Substring(line.IndexOf(": ", StringComparison.Ordinal) + 2));
            reasons[reason] = reasons.TryGetValue(reason, out int count) ? count + 1 : 1;
        }
        foreach (KeyValuePair<string, int> reason in reasons.OrderByDescending(static r => r.Value).ThenBy(static r => r.Key, StringComparer.Ordinal))
        {
            report.AppendLine(reason.Value.ToString(CultureInfo.InvariantCulture).PadLeft(6) + "  " + reason.Key);
        }
        report.AppendLine();
        report.AppendLine("Each one:");
        report.AppendLine();
        foreach (string line in _skipped)
        {
            report.AppendLine(line);
        }
        files["skipped.txt"] = report.ToString();
        return files;
    }

    /// <summary>The reason of one left-out member, without what is particular to that member.</summary>
    private static string ReasonGroup(string reason)
    {
        const string typePrefix = "the type ";
        if (reason.StartsWith(typePrefix, StringComparison.Ordinal))
        {
            string type = reason.Substring(typePrefix.Length, reason.IndexOf(" is not supported", StringComparison.Ordinal) - typePrefix.Length);
            if (type.EndsWith("*", StringComparison.Ordinal))
            {
                return "a pointer to memory of the engine (" + "void*, const uint8_t*, ...): later";
            }


            return "needs " + type;
        }
        if (reason.StartsWith("its getter", StringComparison.Ordinal))
        {
            return "a property whose getter was left out for one of the other reasons";
        }
        if (reason.StartsWith("the C# name", StringComparison.Ordinal))
        {
            return "the C# name is taken by a member of every C# object";
        }
        if (reason.StartsWith("the class ", StringComparison.Ordinal) || reason.StartsWith("the enum ", StringComparison.Ordinal))
        {
            return "uses a class that is not written (a class of the editor, or not in the list of classes)";
        }
        return reason;
    }

    // ---- The class tree ----

    private string? BaseOf(string className)
    {
        return _classes[className].TryGetProperty("inherits", out JsonElement inherits) ? inherits.GetString() : null;
    }

    private int Depth(string className)
    {
        int depth = 0;
        for (string? name = BaseOf(className); name != null; name = BaseOf(name))
        {
            depth++;
        }
        return depth;
    }

    /// <summary>The C# names all methods and properties of a class and its base classes would get.</summary>
    private HashSet<string> MemberNamesWithBases(string className)
    {
        var names = new HashSet<string>();
        for (string? name = className; name != null; name = BaseOf(name))
        {
            JsonElement c = _classes[name];
            if (c.TryGetProperty("methods", out JsonElement methods))
            {
                foreach (JsonElement m in methods.EnumerateArray())
                {
                    names.Add(Naming.Pascal(m.GetProperty("name").GetString()!));
                }
            }
            if (c.TryGetProperty("properties", out JsonElement properties))
            {
                foreach (JsonElement p in properties.EnumerateArray())
                {
                    names.Add(Naming.Pascal(p.GetProperty("name").GetString()!));
                }
            }
        }
        return names;
    }

    // ---- Types ----

    private TypeInfo Resolve(string type, string? meta)
    {
        switch (type)
        {
            case "bool":
                return new TypeInfo { Kind = Kind.Bool, CSharp = "bool" };
            case "int":
                return new TypeInfo { Kind = Kind.Int, CSharp = IntType(meta) };
            case "float":
                return new TypeInfo { Kind = Kind.Float, CSharp = meta == "float" ? "float" : "double" };
            case "String":
                return new TypeInfo { Kind = Kind.String, CSharp = "string" };
            case "StringName":
                return new TypeInfo { Kind = Kind.StringName, CSharp = "StringName" };
            case "NodePath":
                return new TypeInfo { Kind = Kind.NodePath, CSharp = "NodePath" };
            case "Variant":
                return new TypeInfo { Kind = Kind.Variant, CSharp = "Variant" };
            case "RID":
                // Written by hand in the bindings: one 64 bit number.
                return new TypeInfo { Kind = Kind.Struct, CSharp = "Rid" };
            case "Callable":
                return new TypeInfo { Kind = Kind.Callable, CSharp = "Callable", VariantType = 25 };
            case "Signal":
                // Passed like a Callable: a struct written by hand that makes Godot's value for the time of a call.
                return new TypeInfo { Kind = Kind.Callable, CSharp = "Signal", VariantType = 26 };
            case "Array":
                return new TypeInfo { Kind = Kind.Collection, CSharp = ArrayClass, Handle = ArrayClass, VariantType = 28 };
            case "Dictionary":
                return new TypeInfo { Kind = Kind.Collection, CSharp = DictionaryClass, Handle = DictionaryClass, VariantType = 27 };
        }

        if (s_packedArrays.TryGetValue(type, out (int VariantType, string Element) packed))
        {
            return new TypeInfo { Kind = Kind.Packed, CSharp = packed.Element + "[]", CSharpParameter = "ReadOnlySpan<" + packed.Element + ">", Element = packed.Element, VariantType = packed.VariantType };
        }

        const string typedArray = "typedarray::";
        if (type.StartsWith(typedArray, StringComparison.Ordinal))
        {
            TypeInfo element = Resolve(type.Substring(typedArray.Length), null);
            if (element.Kind == Kind.Unsupported)
            {
                return element;
            }
            return new TypeInfo { Kind = Kind.Collection, CSharp = ArrayClass + "<" + element.CSharp + ">", Handle = ArrayClass, IsGeneric = true, VariantType = 28 };
        }
        const string typedDictionary = "typeddictionary::";
        if (type.StartsWith(typedDictionary, StringComparison.Ordinal))
        {
            string[] parts = type.Substring(typedDictionary.Length).Split(';');
            TypeInfo key = Resolve(parts[0], null);
            TypeInfo value = Resolve(parts[1], null);
            if (key.Kind == Kind.Unsupported)
            {
                return key;
            }
            if (value.Kind == Kind.Unsupported)
            {
                return value;
            }
            return new TypeInfo { Kind = Kind.Collection, CSharp = DictionaryClass + "<" + key.CSharp + ", " + value.CSharp + ">", Handle = DictionaryClass, IsGeneric = true, VariantType = 27 };
        }

        if (_structs.TryGetValue(type, out JsonElement layout))
        {
            var info = new TypeInfo { Kind = Kind.Struct, CSharp = Naming.Struct(type), IsFlatStruct = true, StructOfFloats = true };
            foreach (JsonElement member in layout.GetProperty("members").EnumerateArray())
            {
                string memberMeta = member.GetProperty("meta").GetString()!;
                if (_structs.ContainsKey(memberMeta))
                {
                    info.IsFlatStruct = false;
                }
                else if (memberMeta != "float" && memberMeta != "double")
                {
                    info.StructOfFloats = false;
                }
                info.FlatMemberCount++;
            }
            return info;
        }

        bool isBitfield = type.StartsWith("bitfield::", StringComparison.Ordinal);
        if (isBitfield || type.StartsWith("enum::", StringComparison.Ordinal))
        {
            string name = type.Substring(type.IndexOf("::", StringComparison.Ordinal) + 2);
            if (_globalEnums.Contains(name))
            {
                return new TypeInfo { Kind = Kind.Enum, CSharp = Naming.GlobalEnum(name) };
            }
            int dot = name.IndexOf('.');
            if (dot > 0)
            {
                string owner = name.Substring(0, dot);
                if (_structs.ContainsKey(owner))
                {
                    // An enum of a value type ("Vector3.Axis"): written by hand with the type.
                    return new TypeInfo { Kind = Kind.Enum, CSharp = Naming.Struct(owner) + "." + name.Substring(dot + 1) };
                }
                if (_classEnumNames.TryGetValue(name, out string? enumName))
                {
                    return new TypeInfo { Kind = Kind.Enum, CSharp = Naming.Class(owner) + "." + enumName };
                }
                return Unsupported("the enum " + name + " belongs to a class that is not generated");
            }
            return Unsupported("the enum " + name + " is not known");
        }

        if (_emitted.Contains(type))
        {
            return new TypeInfo { Kind = Kind.Object, CSharp = Cs(type), IsRefCounted = _classes[type].GetProperty("is_refcounted").GetBoolean() };
        }
        if (_classes.ContainsKey(type))
        {
            return Unsupported("the class " + type + " is not generated");
        }
        int star = type.IndexOf('*');
        if (star > 0)
        {
            // A pointer to memory of the engine is passed as it is. C# has no "const" for it.
            string pointee = type.Substring(0, star).Trim();
            if (pointee.StartsWith("const ", StringComparison.Ordinal))
            {
                pointee = pointee.Substring(6).Trim();
            }
            string? csharp = PointeeType(pointee);
            if (csharp != null)
            {
                return new TypeInfo { Kind = Kind.Pointer, CSharp = csharp + type.Substring(star).Replace(" ", "") };
            }
        }
        return Unsupported("the type " + type + " is not supported yet");
    }

    /// <summary>The C# type a pointer of the API points to, or null.</summary>
    private string? PointeeType(string pointee)
    {
        switch (pointee)
        {
            case "void": return "void";
            case "uint8_t": return "byte";
            case "int32_t": return "int";
            // The API writes "float" for the engine's real_t.
            case "float": return _doublePrecision ? "double" : "float";
            // A function of the GDExtension interface: C# code that has one knows its type.
            case "GDExtensionInitializationFunction": return "void";
        }
        return _nativeStructs.ContainsKey(pointee) ? pointee : null;
    }

    // ---- The structs only pointers refer to ----

    private string WriteNativeStructs()
    {
        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/> Written by GodotIL2X.BindingsGenerator from extension_api.json. Do not edit.");
        text.AppendLine("#nullable enable");
        text.AppendLine("using System;");
        text.AppendLine("using System.Runtime.InteropServices;");
        text.AppendLine();
        text.AppendLine("namespace Godot");
        text.AppendLine("{");
        bool firstStruct = true;
        foreach (KeyValuePair<string, string> entry in _nativeStructs.OrderBy(static e => e.Key, StringComparer.Ordinal))
        {
            if (!firstStruct)
            {
                text.AppendLine();
            }
            firstStruct = false;
            text.AppendLine("    /// <summary>");
            text.AppendLine("    /// A struct of the engine, with the fields in the engine's order. C# code gets a pointer to one in");
            text.AppendLine("    /// memory of the engine and reads or fills it there. In C: " + entry.Value.Replace("<", "&lt;").Replace(">", "&gt;").Replace("&", "&amp;"));
            text.AppendLine("    /// </summary>");
            text.AppendLine("    [StructLayout(LayoutKind.Sequential)]");
            text.AppendLine("    public unsafe struct " + entry.Key);
            text.AppendLine("    {");
            var properties = new StringBuilder();
            var nested = new StringBuilder();
            foreach (string part in entry.Value.Split(';'))
            {
                string field = part.Trim();
                int equals = field.IndexOf('=');
                if (equals >= 0)
                {
                    field = field.Substring(0, equals).Trim();
                }
                int space = field.LastIndexOf(' ');
                string cType = field.Substring(0, space).Trim();
                string cName = field.Substring(space + 1).Trim();
                if (cName.StartsWith("*", StringComparison.Ordinal))
                {
                    cType += "*";
                    cName = cName.Substring(1);
                }
                int count = 0;
                int bracket = cName.IndexOf('[');
                if (bracket > 0)
                {
                    count = int.Parse(cName.Substring(bracket + 1, cName.Length - bracket - 2), CultureInfo.InvariantCulture);
                    cName = cName.Substring(0, bracket);
                }
                string name = Naming.Pascal(cName);
                if (name == entry.Key)
                {
                    name += "_";
                }
                string? csharp;
                switch (cType)
                {
                    case "float": csharp = "float"; break;
                    case "real_t": csharp = _doublePrecision ? "double" : "float"; break;
                    case "int": case "int32_t": csharp = "int"; break;
                    case "uint8_t": csharp = "byte"; break;
                    case "uint16_t": csharp = "ushort"; break;
                    case "uint32_t": csharp = "uint"; break;
                    case "int64_t": csharp = "long"; break;
                    case "uint64_t": csharp = "ulong"; break;
                    case "RID": csharp = "Rid"; break;
                    // The address of the engine's object: GodotObject.NativeInstance of a C# object.
                    case "Object*": csharp = "nint"; break;
                    // The engine's StringName, which is one pointer.
                    case "StringName": csharp = "nint"; break;
                    default:
                        csharp = _nativeStructs.ContainsKey(cType) ? cType : _structs.ContainsKey(cType) ? Naming.Struct(cType) : null;
                        break;
                }
                if (csharp == null && cType.IndexOf("::", StringComparison.Ordinal) > 0)
                {
                    // An enum of a class: an int in C. The field holds the number, a property gives the enum.
                    TypeInfo e = Resolve("enum::" + cType.Replace("::", "."), null);
                    text.AppendLine("        private int _" + cName + ";");
                    if (e.Kind == Kind.Enum)
                    {
                        properties.AppendLine();
                        properties.AppendLine("        public " + e.CSharp + " " + name);
                        properties.AppendLine("        {");
                        properties.AppendLine("            get { return (" + e.CSharp + ")_" + cName + "; }");
                        properties.AppendLine("            set { _" + cName + " = (int)value; }");
                        properties.AppendLine("        }");
                    }
                    else
                    {
                        properties.AppendLine();
                        properties.AppendLine("        public int " + name + " { get { return _" + cName + "; } set { _" + cName + " = value; } }");
                    }
                    continue;
                }
                if (csharp == null)
                {
                    throw new InvalidOperationException("The generator does not know the type " + cType + " of a field of the struct " + entry.Key + ".");
                }
                if (count == 0)
                {
                    text.AppendLine("        public " + csharp + " " + name + ";");
                    continue;
                }
                // An array inside the struct: a struct of that many fields, read and written by index.
                string arrayName = name + "Array";
                text.AppendLine("        public " + arrayName + " " + name + ";");
                nested.AppendLine();
                nested.AppendLine("        /// <summary>" + count.ToString(CultureInfo.InvariantCulture) + " values in a row, inside the struct.</summary>");
                nested.AppendLine("        [StructLayout(LayoutKind.Sequential)]");
                nested.AppendLine("        public struct " + arrayName);
                nested.AppendLine("        {");
                nested.AppendLine("            public const int Length = " + count.ToString(CultureInfo.InvariantCulture) + ";");
                nested.AppendLine();
                for (int i = 0; i < count; i++)
                {
                    nested.AppendLine("            private " + csharp + " _e" + i.ToString(CultureInfo.InvariantCulture) + ";");
                }
                nested.AppendLine();
                nested.AppendLine("            public " + csharp + " this[int index]");
                nested.AppendLine("            {");
                nested.AppendLine("                get");
                nested.AppendLine("                {");
                nested.AppendLine("                    if ((uint)index >= Length)");
                nested.AppendLine("                    {");
                nested.AppendLine("                        throw new IndexOutOfRangeException();");
                nested.AppendLine("                    }");
                nested.AppendLine("                    fixed (" + csharp + "* first = &_e0)");
                nested.AppendLine("                    {");
                nested.AppendLine("                        return first[index];");
                nested.AppendLine("                    }");
                nested.AppendLine("                }");
                nested.AppendLine("                set");
                nested.AppendLine("                {");
                nested.AppendLine("                    if ((uint)index >= Length)");
                nested.AppendLine("                    {");
                nested.AppendLine("                        throw new IndexOutOfRangeException();");
                nested.AppendLine("                    }");
                nested.AppendLine("                    fixed (" + csharp + "* first = &_e0)");
                nested.AppendLine("                    {");
                nested.AppendLine("                        first[index] = value;");
                nested.AppendLine("                    }");
                nested.AppendLine("                }");
                nested.AppendLine("            }");
                nested.AppendLine("        }");
            }
            text.Append(properties);
            text.Append(nested);
            text.AppendLine("    }");
        }
        text.AppendLine("}");
        return text.ToString();
    }

    /// <summary>The packed array types: the number of the type in Godot's Variant, and the C# type of an element.</summary>
    private static readonly Dictionary<string, (int VariantType, string Element)> s_packedArrays = new Dictionary<string, (int, string)>
    {
        { "PackedByteArray", (29, "byte") }, { "PackedInt32Array", (30, "int") }, { "PackedInt64Array", (31, "long") },
        { "PackedFloat32Array", (32, "float") }, { "PackedFloat64Array", (33, "double") }, { "PackedStringArray", (34, "string") },
        { "PackedVector2Array", (35, "Vector2") }, { "PackedVector3Array", (36, "Vector3") }, { "PackedColorArray", (37, "Color") },
        { "PackedVector4Array", (38, "Vector4") },
    };

    private const string ArrayClass = "Godot.Collections.Array";
    private const string DictionaryClass = "Godot.Collections.Dictionary";

    private static TypeInfo Unsupported(string reason)
    {
        return new TypeInfo { Kind = Kind.Unsupported, Reason = reason };
    }

    private static string IntType(string? meta)
    {
        switch (meta)
        {
            case "int8": return "sbyte";
            case "int16": return "short";
            case "int32": return "int";
            case "uint8": return "byte";
            case "uint16": return "ushort";
            case "uint32": return "uint";
            case "uint64": return "ulong";
            default: return "long";
        }
    }

    // ---- Default values ----

    /// <summary>Turns a default value of the API into C#. False when C# cannot express it.</summary>
    private static bool TryDefault(Parameter parameter, string value)
    {
        TypeInfo type = parameter.Type;
        switch (type.Kind)
        {
            case Kind.Bool:
                if (value == "true" || value == "false")
                {
                    parameter.Default = value;
                    return true;
                }
                return false;
            case Kind.Int:
                if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
                {
                    parameter.Default = integer.ToString(CultureInfo.InvariantCulture);
                    return true;
                }
                return false;
            case Kind.Enum:
                if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long enumValue))
                {
                    parameter.Default = "(" + type.CSharp + ")(" + enumValue.ToString(CultureInfo.InvariantCulture) + ")";
                    return true;
                }
                return false;
            case Kind.Float:
                string? number = Number(value, type.CSharp == "float");
                if (number != null)
                {
                    parameter.Default = number;
                    return true;
                }
                return false;
            case Kind.String:
                if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"' && value.IndexOf('\\') < 0)
                {
                    parameter.Default = value;
                    return true;
                }
                return false;
            case Kind.StringName:
                if (value == "\"\"" || value == "&\"\"")
                {
                    parameter.Default = "null";
                    return true;
                }
                return false;
            case Kind.NodePath:
                if (value == "NodePath(\"\")" || value == "^\"\"")
                {
                    parameter.Default = "null";
                    return true;
                }
                return false;
            case Kind.Object:
                if (value == "null")
                {
                    parameter.Default = "null";
                    return true;
                }
                return false;
            case Kind.Struct:
                return TryStructDefault(parameter, value);
            case Kind.Collection:
                // Every default of the API is an empty one: "[]", "{}", "Array[RID]([])". Null is passed as empty.
                if (value == "[]" || value == "{}" || (value.StartsWith("Array[", StringComparison.Ordinal) && value.EndsWith("]([])", StringComparison.Ordinal)))
                {
                    parameter.Default = "null";
                    return true;
                }
                return false;
            case Kind.Callable:
                if (value == "Callable()" || value == "Signal()")
                {
                    parameter.Default = "default";
                    return true;
                }
                return false;
            case Kind.Packed:
                // Every default of the API is an empty one: "PackedByteArray()".
                if (value.StartsWith("Packed", StringComparison.Ordinal) && value.EndsWith("Array()", StringComparison.Ordinal))
                {
                    parameter.Default = "default";
                    return true;
                }
                return false;
            case Kind.Variant:
                if (value == "null")
                {
                    parameter.Default = "default";
                    return true;
                }
                if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long variantInteger))
                {
                    parameter.Default = "null";
                    parameter.NullableFallback = "(Variant)" + variantInteger.ToString(CultureInfo.InvariantCulture) + "L";
                    return true;
                }
                if (value == "true" || value == "false")
                {
                    parameter.Default = "null";
                    parameter.NullableFallback = "(Variant)" + value;
                    return true;
                }
                return false;
            default:
                return false;
        }
    }

    /// <summary>"Vector3(0, 0, 0)" is "default"; "Vector3(0, 1, 0)" needs a nullable parameter.</summary>
    private static bool TryStructDefault(Parameter parameter, string value)
    {
        int open = value.IndexOf('(');
        if (open < 0 || !value.EndsWith(")", StringComparison.Ordinal))
        {
            return false;
        }
        string[] parts = value.Substring(open + 1, value.Length - open - 2).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var numbers = new List<double>();
        foreach (string part in parts)
        {
            if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
            {
                return false;
            }
            numbers.Add(number);
        }
        if (numbers.All(static number => number == 0))
        {
            parameter.Default = "default";
            return true;
        }
        TypeInfo type = parameter.Type;
        if (value == "Transform2D(1, 0, 0, 1, 0, 0)" || value == "Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0)" || value == "Basis(1, 0, 0, 0, 1, 0, 0, 0, 1)")
        {
            parameter.Default = "null";
            parameter.NullableFallback = type.CSharp + ".Identity";
            return true;
        }
        if (!type.IsFlatStruct || numbers.Count != type.FlatMemberCount)
        {
            return false;
        }
        var arguments = new List<string>();
        foreach (string part in parts)
        {
            arguments.Add(type.StructOfFloats ? Number(part, true)! : part);
        }
        parameter.Default = "null";
        parameter.NullableFallback = "new " + type.CSharp + "(" + string.Join(", ", arguments) + ")";
        return true;
    }

    private static string? Number(string value, bool single)
    {
        switch (value)
        {
            case "inf": return single ? "float.PositiveInfinity" : "double.PositiveInfinity";
            case "-inf": return single ? "float.NegativeInfinity" : "double.NegativeInfinity";
            case "nan": return single ? "float.NaN" : "double.NaN";
        }
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
        {
            return null;
        }
        string text = number.ToString("R", CultureInfo.InvariantCulture);
        if (text.IndexOf('.') < 0 && text.IndexOf('E') < 0)
        {
            text += ".0";
        }
        return single ? text + "f" : text;
    }

    // ---- One class ----

    private string WriteClass(string className)
    {
        JsonElement c = _classes[className];
        string csharp = Cs(className);
        string? baseName = BaseOf(className);
        bool isObject = baseName == null;
        bool isSingleton = _singletons.Contains(className);
        _forward = isSingleton ? new StringBuilder() : null;
        // Enums and constants of a singleton go to the static class, where Godot's own C# API has them.
        var nested = new StringBuilder();
        bool instantiable = c.GetProperty("is_instantiable").GetBoolean();

        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/>");
        text.AppendLine("// Written by GodotIL2X.BindingsGenerator from extension_api.json. Do not edit.");
        text.AppendLine("#nullable disable");
        text.AppendLine();
        text.AppendLine("using System;");
        text.AppendLine("using System.ComponentModel;");
        text.AppendLine("using Godot.NativeInterop;");
        text.AppendLine();
        text.AppendLine("namespace Godot");
        text.AppendLine("{");
        text.AppendLine("    [GodotClassName(\"" + className + "\")]");
        if (IsEditorClass(className))
        {
            // The class exists only inside the editor. The source generator registers a C# class below it only there.
            text.AppendLine("    [EditorClass]");
        }
        text.AppendLine("    public unsafe partial class " + csharp + (isObject ? "" : " : " + Cs(baseName!)));
        text.AppendLine("    {");

        if (isObject)
        {
            // The rest of GodotObject's plumbing is written by hand in GodotObject.cs.
            text.AppendLine("        internal static GodotObject GodotAdopt(nint nativePtr)");
            text.AppendLine("        {");
            text.AppendLine("            return new GodotObject((void*)nativePtr, default);");
            text.AppendLine("        }");
        }
        else
        {
            text.AppendLine("        internal static new ClassInfo s_classInfo;");
            text.AppendLine();
            text.AppendLine("        /// <summary>Creates the Godot object together with the C# object.</summary>");
            text.AppendLine("        " + (instantiable ? "public " : "protected ") + csharp + "()");
            text.AppendLine("        {");
            text.AppendLine("        }");
            text.AppendLine();
            text.AppendLine("        internal " + csharp + "(void* nativePtr, AdoptTag tag)");
            text.AppendLine("            : base(nativePtr, tag)");
            text.AppendLine("        {");
            text.AppendLine("        }");
            text.AppendLine();
            text.AppendLine("        internal static new GodotObject GodotAdopt(nint nativePtr)");
            text.AppendLine("        {");
            text.AppendLine("            return new " + csharp + "((void*)nativePtr, default);");
            text.AppendLine("        }");
            text.AppendLine();
            text.AppendLine("        [EditorBrowsable(EditorBrowsableState.Never)]");
            text.AppendLine("        protected internal override ClassInfo GetGodotClassInfo()");
            text.AppendLine("        {");
            text.AppendLine("            return s_classInfo;");
            text.AppendLine("        }");
        }

        if (c.TryGetProperty("enums", out JsonElement enums))
        {
            foreach (JsonElement e in enums.EnumerateArray())
            {
                nested.AppendLine();
                WriteEnum(nested, "        ", _classEnumNames[className + "." + e.GetProperty("name").GetString()!], e);
            }
        }

        if (c.TryGetProperty("constants", out JsonElement constants))
        {
            nested.AppendLine();
            foreach (JsonElement constant in constants.EnumerateArray())
            {
                nested.AppendLine("        public const long " + Naming.Pascal(constant.GetProperty("name").GetString()!) + " = " + constant.GetProperty("value").GetInt64().ToString(CultureInfo.InvariantCulture) + ";");
            }
        }
        var members = new StringBuilder();
        WriteSignals(members, nested, className, isSingleton);
        if (!isSingleton)
        {
            text.Append(nested);
        }

        if (c.TryGetProperty("methods", out JsonElement methods))
        {
            foreach (JsonElement method in methods.EnumerateArray())
            {
                WriteMethod(text, className, csharp, method);
            }
        }

        if (c.TryGetProperty("properties", out JsonElement properties))
        {
            foreach (JsonElement property in properties.EnumerateArray())
            {
                WriteProperty(text, className, csharp, property);
            }
        }

        text.Append(members);

        text.AppendLine("    }");
        if (isSingleton)
        {
            text.AppendLine();
            text.AppendLine("    /// <summary>The one " + className + " of the engine. Its members are those of <see cref=\"" + csharp + "\"/>.</summary>");
            text.AppendLine("    public static unsafe partial class " + Naming.Class(className));
            text.AppendLine("    {");
            text.AppendLine("        private static " + csharp + " s_singleton;");
            text.AppendLine();
            text.AppendLine("        public static " + csharp + " Singleton");
            text.AppendLine("        {");
            text.AppendLine("            get");
            text.AppendLine("            {");
            text.AppendLine("                if (!GodotObject.IsInstanceValid(s_singleton))");
            text.AppendLine("                {");
            text.AppendLine("                    s_singleton = (" + csharp + ")GodotObject.GodotSingleton(\"" + className + "\");");
            text.AppendLine("                }");
            text.AppendLine("                return s_singleton;");
            text.AppendLine("            }");
            text.AppendLine("        }");
            text.Append(nested);
            text.Append(_forward);
            text.AppendLine("    }");
        }
        _forward = null;
        text.AppendLine("}");
        return text.ToString();
    }

    private EmittedMethod? FindMethod(string className, string godotName)
    {
        for (string? name = className; name != null; name = BaseOf(name))
        {
            if (_methods.TryGetValue(name + "." + godotName, out EmittedMethod? method))
            {
                return method;
            }
        }
        return null;
    }

    private void WriteMethod(StringBuilder text, string className, string csharpClass, JsonElement method)
    {
        string godotName = method.GetProperty("name").GetString()!;
        string label = className + "." + godotName;
        string csharpName = Naming.Pascal(godotName);
        bool isVirtual = method.GetProperty("is_virtual").GetBoolean();
        bool isStatic = method.GetProperty("is_static").GetBoolean();

        bool isVararg = method.GetProperty("is_vararg").GetBoolean();
        if (isVararg && isVirtual)
        {
            _skipped.Add(label + ": a virtual method with a variable number of arguments is not supported");
            return;
        }
        if (label == "Object.to_string")
        {
            // Written by hand in GodotObject.cs, as the ToString of every C# object.
            return;
        }
        if (csharpName == "GetType")
        {
            // Every C# object has GetType() already ("GLTFAccessor.get_type"). Godot's own C# hides
            // it there with "new"; here the method gets the underscore that Godot's C# gives a
            // method with the name of its class.
            csharpName = "GetType_";
        }
        if (s_reservedNames.Contains(csharpName) || csharpName == csharpClass || csharpName == Naming.Class(className))
        {
            _skipped.Add(label + ": the C# name " + csharpName + " is taken");
            return;
        }

        TypeInfo? returns = null;
        if (method.TryGetProperty("return_value", out JsonElement returnValue))
        {
            returns = Resolve(returnValue.GetProperty("type").GetString()!, Meta(returnValue));
            if (returns.Kind == Kind.Unsupported)
            {
                _skipped.Add(label + ": " + returns.Reason);
                return;
            }
        }

        var parameters = new List<Parameter>();
        var defaults = new List<string?>();
        if (method.TryGetProperty("arguments", out JsonElement argumentList))
        {
            foreach (JsonElement argument in argumentList.EnumerateArray())
            {
                TypeInfo type = Resolve(argument.GetProperty("type").GetString()!, Meta(argument));
                if (type.Kind == Kind.Unsupported)
                {
                    _skipped.Add(label + ": " + type.Reason);
                    return;
                }
                parameters.Add(new Parameter { Name = Naming.Parameter(argument.GetProperty("name").GetString()!), Type = type });
                defaults.Add(argument.TryGetProperty("default_value", out JsonElement defaultValue) ? defaultValue.GetString() : null);
            }
        }

        if (isVararg && parameters.Count > 3)
        {
            _skipped.Add(label + ": more than three arguments before the variable ones");
            return;
        }

        // C# wants optional parameters last: one default that cannot be written makes
        // that parameter, and all before it, required.
        if (!isVirtual && !isVararg)
        {
            int firstOptional = parameters.Count;
            for (int i = parameters.Count - 1; i >= 0; i--)
            {
                if (defaults[i] == null || !TryDefault(parameters[i], defaults[i]!))
                {
                    break;
                }
                firstOptional = i;
            }
            for (int i = 0; i < firstOptional; i++)
            {
                parameters[i].Default = null;
                parameters[i].NullableFallback = null;
            }
        }

        var signature = new StringBuilder();
        for (int i = 0; i < parameters.Count; i++)
        {
            Parameter parameter = parameters[i];
            if (i > 0)
            {
                signature.Append(", ");
            }
            // A virtual method gets its arguments from Godot, as the C# arrays they are read into.
            signature.Append(isVirtual ? parameter.Type.CSharp : parameter.Type.CSharpParameter ?? parameter.Type.CSharp);
            if (parameter.NullableFallback != null)
            {
                signature.Append('?');
            }
            signature.Append(' ').Append(parameter.Name);
            if (parameter.Default != null)
            {
                signature.Append(" = ").Append(parameter.Default);
            }
        }
        string returnType = returns == null ? "void" : returns.CSharp;
        // A method with any number of arguments is written twice: with "params ReadOnlySpan<Variant>",
        // which the compiler fills on the stack when the arguments are given one by one, and with
        // "params Variant[]" for an array, which passes it on.
        string arraySignature = signature.ToString();
        var fixedNames = new StringBuilder();
        if (isVararg)
        {
            foreach (Parameter parameter in parameters)
            {
                fixedNames.Append(parameter.Name).Append(", ");
            }
            if (signature.Length > 0)
            {
                signature.Append(", ");
            }
            arraySignature = signature + "params Variant[] args";
            signature.Append("params ReadOnlySpan<Variant> args");
        }

        text.AppendLine();
        if (isVirtual)
        {
            // Godot calls it when a C# node class overrides it. The source generator
            // finds the override through this attribute.
            text.AppendLine("        [GodotVirtual(\"" + godotName + "\")]");
            text.AppendLine("        public virtual " + returnType + " " + csharpName + "(" + signature + ")");
            text.AppendLine("        {");
            if (returns != null)
            {
                text.AppendLine("            return default;");
            }
            text.AppendLine("        }");
            MethodCount++;
            return;
        }

        if (_forward != null)
        {
            var names = new StringBuilder();
            foreach (Parameter parameter in parameters)
            {
                names.Append(names.Length > 0 ? ", " : "").Append(parameter.Name);
            }
            if (isVararg)
            {
                names.Append(names.Length > 0 ? ", " : "").Append("args");
            }
            _forward.AppendLine();
            _forward.AppendLine("        public static " + returnType + " " + csharpName + "(" + signature + ")");
            _forward.AppendLine("        {");
            _forward.AppendLine("            " + (returns == null ? "" : "return ") + (isStatic ? csharpClass : "Singleton") + "." + csharpName + "(" + names + ");");
            _forward.AppendLine("        }");
            if (isVararg)
            {
                _forward.AppendLine();
                _forward.AppendLine("        public static " + returnType + " " + csharpName + "(" + arraySignature + ")");
                _forward.AppendLine("        {");
                _forward.AppendLine("            " + (returns == null ? "" : "return ") + (isStatic ? csharpClass : "Singleton") + "." + csharpName + "(" + fixedNames + "new ReadOnlySpan<Variant>(args));");
                _forward.AppendLine("        }");
            }
        }

        string bind = "s_bind_" + godotName;
        long hash = method.GetProperty("hash").GetInt64();
        if (isVararg)
        {
            text.AppendLine("        public " + (isStatic ? "static " : "") + returnType + " " + csharpName + "(" + arraySignature + ")");
            text.AppendLine("        {");
            text.AppendLine("            " + (returns == null ? "" : "return ") + csharpName + "(" + fixedNames + "new ReadOnlySpan<Variant>(args));");
            text.AppendLine("        }");
            text.AppendLine();
        }
        text.AppendLine("        private static void* " + bind + ";");
        text.AppendLine();
        text.AppendLine("        public " + (isStatic ? "static " : "") + returnType + " " + csharpName + "(" + signature + ")");
        text.AppendLine("        {");
        text.AppendLine("            if (" + bind + " == null)");
        text.AppendLine("            {");
        text.AppendLine("                " + bind + " = ClassRegistrar.GetMethodBind(\"" + className + "\", \"" + godotName + "\", " + hash.ToString(CultureInfo.InvariantCulture) + ");");
        text.AppendLine("            }");
        text.AppendLine("            void* __self = " + (isStatic ? "null" : "NativePtr") + ";");

        if (isVararg)
        {
            // Every argument travels as a Variant, the fixed ones first.
            var call = new StringBuilder("Marshalling.CallVararg(" + bind + ", __self, \"" + label + "\", args, " + parameters.Count);
            foreach (Parameter parameter in parameters)
            {
                call.Append(", ").Append(parameter.Type.Kind == Kind.Enum ? "(Variant)(long)" + parameter.Name
                    : parameter.Type.Kind == Kind.Packed ? "Variant.CreateFrom(" + parameter.Name + ")" : "(Variant)" + parameter.Name);
            }
            call.Append(")");
            text.AppendLine("            Variant __result = " + call + ";");
            if (!isStatic)
            {
                text.AppendLine("            GC.KeepAlive(this);");
            }
            if (returns != null)
            {
                switch (returns.Kind)
                {
                    case Kind.Variant:
                        text.AppendLine("            return __result;");
                        break;
                    case Kind.Bool:
                        text.AppendLine("            return __result.AsBool();");
                        break;
                    case Kind.Int:
                    case Kind.Enum:
                        text.AppendLine("            return (" + returns.CSharp + ")__result.AsInt64();");
                        break;
                    case Kind.Float:
                        text.AppendLine("            return (" + returns.CSharp + ")__result.AsDouble();");
                        break;
                    case Kind.String:
                        text.AppendLine("            return __result.AsString();");
                        break;
                    case Kind.StringName:
                        text.AppendLine("            return __result.AsStringName();");
                        break;
                    case Kind.NodePath:
                        text.AppendLine("            return __result.AsNodePath();");
                        break;
                    case Kind.Object:
                        text.AppendLine("            return (" + returns.CSharp + ")__result.AsGodotObject();");
                        break;
                    default:
                        text.AppendLine("            return __result.As<" + returns.CSharp + ">();");
                        break;
                }
            }
            text.AppendLine("        }");
            _methods[label] = new EmittedMethod { CSharpName = csharpName, Returns = returns, Parameters = parameters, IsStatic = isStatic, IsVararg = true };
            MethodCount++;
            return;
        }

        var after = new List<string>();
        string argumentsPointer = WriteArguments(text, parameters, after, "");
        if (returns != null)
        {
            WriteResultLocal(text, returns);
        }
        text.AppendLine("            Native.ObjectMethodBindPtrcall(" + bind + ", __self, " + argumentsPointer + ", " + (returns == null ? "null" : "&__result") + ");");
        foreach (string line in after)
        {
            text.AppendLine("            " + line);
        }
        if (!isStatic)
        {
            text.AppendLine("            GC.KeepAlive(this);");
        }
        if (returns != null)
        {
            WriteResultReturn(text, returns, "");
        }
        text.AppendLine("        }");

        _methods[label] = new EmittedMethod { CSharpName = csharpName, Returns = returns, Parameters = parameters, IsStatic = isStatic };
        MethodCount++;
    }

    // ---- Passing values ----

    /// <summary>
    /// Writes one local per argument, in the form Godot reads, and the array of their
    /// addresses. Gives back the expression for that array. What has to happen after the
    /// call is added to <paramref name="after"/>.
    /// </summary>
    private static string WriteArguments(StringBuilder text, List<Parameter> parameters, List<string> after, string objectClass)
    {
        // What allocates inside Godot is made last (the second pass), so that nothing can
        // throw between making and destroying it.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < parameters.Count; i++)
            {
                Parameter parameter = parameters[i];
                string number = i.ToString(CultureInfo.InvariantCulture);
                string local = "__arg" + number;
                bool first = pass == 0;
                switch (parameter.Type.Kind)
                {
                    case Kind.Bool:
                        if (first)
                        {
                            text.AppendLine("            byte " + local + " = (byte)(" + parameter.Name + " ? 1 : 0);");
                        }
                        break;
                    case Kind.Int:
                    case Kind.Enum:
                        if (first)
                        {
                            text.AppendLine("            long " + local + " = (long)" + parameter.Name + ";");
                        }
                        break;
                    case Kind.Float:
                        if (first)
                        {
                            text.AppendLine("            double " + local + " = " + parameter.Name + ";");
                        }
                        break;
                    case Kind.String:
                        if (!first)
                        {
                            text.AppendLine("            nint " + local + " = Marshalling.NewString(" + parameter.Name + ");");
                            after.Add("Marshalling.DestroyString(" + local + ");");
                        }
                        break;
                    case Kind.StringName:
                    case Kind.NodePath:
                        if (first)
                        {
                            text.AppendLine("            nint " + local + " = " + parameter.Name + " is null ? 0 : " + parameter.Name + ".NativeValue;");
                            after.Add("GC.KeepAlive(" + parameter.Name + ");");
                        }
                        break;
                    case Kind.Struct:
                        if (first)
                        {
                            text.AppendLine("            " + parameter.Type.CSharp + " " + local + " = " + parameter.Name + (parameter.NullableFallback != null ? " ?? " + parameter.NullableFallback : "") + ";");
                        }
                        break;
                    case Kind.Pointer:
                        if (first)
                        {
                            text.AppendLine("            void* " + local + " = (void*)" + parameter.Name + ";");
                        }
                        break;
                    case Kind.Object:
                        if (first)
                        {
                            text.AppendLine("            void* " + local + " = " + objectClass + "GetPtr(" + parameter.Name + ");");
                            after.Add("GC.KeepAlive(" + parameter.Name + ");");
                        }
                        break;
                    case Kind.Variant:
                        if (!first)
                        {
                            text.AppendLine("            NativeVariant " + local + ";");
                            text.AppendLine("            " + (parameter.NullableFallback != null ? "(" + parameter.Name + " ?? " + parameter.NullableFallback + ")" : parameter.Name) + ".ToNative(&" + local + ");");
                            after.Add("Native.VariantDestroy(&" + local + ");");
                        }
                        break;
                    case Kind.Collection:
                    {
                        // Godot gets the address of the value the C# object holds. Null is passed as an empty one.
                        string holder = "__holder" + number;
                        string type = parameter.Type.VariantType.ToString(CultureInfo.InvariantCulture);
                        if (first)
                        {
                            text.AppendLine("            " + parameter.Type.Handle + " " + holder + " = " + (parameter.Type.IsGeneric ? "(" + parameter.Type.Handle + ")" : "") + parameter.Name + ";");
                            text.AppendLine("            nint " + local + " = " + holder + " is null ? 0 : " + holder + ".NativeValue;");
                            after.Add("if (" + holder + " is null)");
                            after.Add("{");
                            after.Add("    Marshalling.Destroy(" + type + ", &" + local + ");");
                            after.Add("}");
                            after.Add("GC.KeepAlive(" + holder + ");");
                        }
                        else
                        {
                            text.AppendLine("            if (" + holder + " is null)");
                            text.AppendLine("            {");
                            text.AppendLine("                " + local + " = Marshalling.NewBuiltin(" + type + ");");
                            text.AppendLine("            }");
                        }
                        break;
                    }
                    case Kind.Callable:
                        if (!first)
                        {
                            text.AppendLine("            NativeCallable " + local + ";");
                            text.AppendLine("            " + parameter.Name + ".ToNative(&" + local + ");");
                            after.Add("Marshalling.Destroy(" + parameter.Type.VariantType.ToString(CultureInfo.InvariantCulture) + ", &" + local + ");");
                        }
                        break;
                    case Kind.Packed:
                        // Godot gets a packed array of its own with a copy of the elements.
                        if (!first)
                        {
                            string type = parameter.Type.VariantType.ToString(CultureInfo.InvariantCulture);
                            text.AppendLine("            NativePacked " + local + " = " + (parameter.Type.Element == "string"
                                ? "PackedArrays.New(" + parameter.Name + ")"
                                : "PackedArrays.New<" + parameter.Type.Element + ">(" + type + ", " + parameter.Name + ")") + ";");
                            after.Add("Marshalling.Destroy(" + type + ", &" + local + ");");
                        }
                        break;
                    default:
                        throw new InvalidOperationException("The generator does not write an argument of the kind " + parameter.Type.Kind + ".");
                }
            }
        }
        if (parameters.Count == 0)
        {
            return "null";
        }
        text.AppendLine("            void** __arguments = stackalloc void*[" + parameters.Count.ToString(CultureInfo.InvariantCulture) + "];");
        for (int i = 0; i < parameters.Count; i++)
        {
            string number = i.ToString(CultureInfo.InvariantCulture);
            text.AppendLine("            __arguments[" + number + "] = &__arg" + number + ";");
        }
        return "__arguments";
    }

    /// <summary>Writes the local "__result" that Godot writes the result of a call into.</summary>
    private static void WriteResultLocal(StringBuilder text, TypeInfo returns)
    {
        switch (returns.Kind)
        {
            case Kind.Bool:
                text.AppendLine("            byte __result = 0;");
                break;
            case Kind.Int:
            case Kind.Enum:
                text.AppendLine("            long __result = 0;");
                break;
            case Kind.Float:
                text.AppendLine("            double __result = 0;");
                break;
            case Kind.String:
            case Kind.StringName:
            case Kind.NodePath:
            case Kind.Collection:
                // All zero is an empty value of these types, which Godot replaces.
                text.AppendLine("            nint __result = 0;");
                break;
            case Kind.Struct:
                text.AppendLine("            " + returns.CSharp + " __result = default;");
                break;
            case Kind.Object:
                text.AppendLine("            void* __result = null;");
                break;
            case Kind.Variant:
                text.AppendLine("            NativeVariant __result = default;");
                break;
            case Kind.Packed:
                text.AppendLine("            NativePacked __result = default;");
                break;
            case Kind.Callable:
                text.AppendLine("            NativeCallable __result = default;");
                break;
            default:
                throw new InvalidOperationException("The generator does not write a result of the kind " + returns.Kind + ".");
        }
    }

    /// <summary>Writes the return statement that turns "__result" into the C# value.</summary>
    private static void WriteResultReturn(StringBuilder text, TypeInfo returns, string objectClass)
    {
        switch (returns.Kind)
        {
            case Kind.Bool:
                text.AppendLine("            return __result != 0;");
                break;
            case Kind.Int:
            case Kind.Enum:
                text.AppendLine("            return (" + returns.CSharp + ")__result;");
                break;
            case Kind.Float:
                text.AppendLine("            return " + (returns.CSharp == "float" ? "(float)" : "") + "__result;");
                break;
            case Kind.String:
                text.AppendLine("            string __text = Marshalling.ToManagedString(&__result);");
                text.AppendLine("            Marshalling.DestroyString(__result);");
                text.AppendLine("            return __text;");
                break;
            case Kind.StringName:
                // The C# object takes over the reference Godot returned.
                text.AppendLine("            return new StringName(__result);");
                break;
            case Kind.NodePath:
                text.AppendLine("            return new NodePath(__result);");
                break;
            case Kind.Struct:
                text.AppendLine("            return __result;");
                break;
            case Kind.Object:
                // A reference counted object comes with a reference, which the C# object takes over.
                text.AppendLine("            return (" + returns.CSharp + ")" + objectClass + (returns.IsRefCounted ? "FromNativePtrOwned" : "FromNativePtr") + "(__result);");
                break;
            case Kind.Variant:
                text.AppendLine("            return Variant.TakeNative(&__result);");
                break;
            case Kind.Collection:
                // The C# object takes over the reference Godot returned: the same array or dictionary, not a copy.
                text.AppendLine("            return " + (returns.IsGeneric ? "new " + returns.CSharp + "(new " + returns.Handle + "(__result))" : "new " + returns.Handle + "(__result)") + ";");
                break;
            case Kind.Callable:
                text.AppendLine("            return " + returns.CSharp + ".TakeNative(&__result);");
                break;
            case Kind.Packed:
                // A new C# array with a copy of the elements; Godot's packed array is given back.
                text.AppendLine("            return " + (returns.Element == "string"
                    ? "PackedArrays.TakeStringArray(&__result)"
                    : "PackedArrays.TakeArray<" + returns.Element + ">(" + returns.VariantType.ToString(CultureInfo.InvariantCulture) + ", &__result)") + ";");
                break;
        }
    }

    private static string? Meta(JsonElement element)
    {
        return element.TryGetProperty("meta", out JsonElement meta) ? meta.GetString() : null;
    }

    private void WriteProperty(StringBuilder text, string className, string csharpClass, JsonElement property)
    {
        string godotName = property.GetProperty("name").GetString()!;
        string label = className + "." + godotName + " (property)";
        string csharpName = Naming.Pascal(godotName);

        // Some properties share one getter and setter, which take a number that says which one is meant.
        long? index = property.TryGetProperty("index", out JsonElement indexElement) ? indexElement.GetInt64() : (long?)null;
        int getterParameters = index == null ? 0 : 1;
        // A grouped name such as "shadow_mesh/enabled" is not a C# name.
        if (godotName.IndexOf('/') >= 0)
        {
            _skipped.Add(label + ": the name is not a C# name; use the methods");
            return;
        }
        string? getterName = property.TryGetProperty("getter", out JsonElement getterElement) ? getterElement.GetString() : null;
        string? setterName = property.TryGetProperty("setter", out JsonElement setterElement) ? setterElement.GetString() : null;
        EmittedMethod? getter = string.IsNullOrEmpty(getterName) ? null : FindMethod(className, getterName!);
        if (getter == null && index == null && !string.IsNullOrEmpty(getterName) && !MethodInApi(className, getterName!)
            && WritePropertyByName(text, className, csharpClass, property, csharpName, !string.IsNullOrEmpty(setterName)))
        {
            return;
        }
        if (getter == null || getter.Returns == null || getter.Parameters.Count != getterParameters || getter.IsStatic || getter.IsVararg
            || (index != null && getter.Parameters[0].Type.Kind != Kind.Int && getter.Parameters[0].Type.Kind != Kind.Enum))
        {
            _skipped.Add(label + ": its getter is not generated");
            return;
        }
        if (s_reservedNames.Contains(csharpName) || csharpName == csharpClass || csharpName == Naming.Class(className) || MethodNameTaken(className, csharpName))
        {
            _skipped.Add(label + ": the C# name " + csharpName + " is taken; use the methods");
            return;
        }
        EmittedMethod? setter = string.IsNullOrEmpty(setterName) ? null : FindMethod(className, setterName!);
        if (setter != null && (setter.Parameters.Count != getterParameters + 1 || setter.Parameters[getterParameters].Type.CSharp != getter.Returns.CSharp || setter.IsStatic || setter.IsVararg
            || (index != null && setter.Parameters[0].Type.CSharp != getter.Parameters[0].Type.CSharp)))
        {
            setter = null;
        }
        string indexArgument = index == null ? "" : "(" + getter.Parameters[0].Type.CSharp + ")(" + index.Value.ToString(CultureInfo.InvariantCulture) + ")";
        // Some setters are methods the engine keeps to itself ("Control._set_position"): they are not in
        // the API, so there is nothing to bind. Such a property is set by its name, as a script does.
        bool setByName = setter == null && !string.IsNullOrEmpty(setterName) && !MethodInApi(className, setterName!) && getter.Returns.Kind != Kind.Unsupported;
        string nameField = "s_propertyName" + csharpName;
        if (setByName)
        {
            text.AppendLine();
            text.AppendLine("        private static StringName " + nameField + ";");
        }

        text.AppendLine();
        // A base class may have an enum of this name ("Control.TextDirection"): the property hides it on purpose.
        text.AppendLine("        public " + (BaseHasEnum(className, csharpName) ? "new " : "") + getter.Returns.CSharp + " " + csharpName);
        text.AppendLine("        {");
        text.AppendLine("            get { return " + getter.CSharpName + "(" + indexArgument + "); }");
        if (setter != null)
        {
            text.AppendLine("            set { " + setter.CSharpName + "(" + (index == null ? "" : indexArgument + ", ") + "value); }");
        }
        else if (setByName)
        {
            text.AppendLine("            set { Set(" + nameField + " ??= new StringName(\"" + godotName + "\"), " + (getter.Returns.Kind == Kind.Enum ? "(long)value" : "value") + "); }");
        }
        text.AppendLine("        }");

        if (_forward != null)
        {
            _forward.AppendLine();
            _forward.AppendLine("        public static " + getter.Returns.CSharp + " " + csharpName);
            _forward.AppendLine("        {");
            _forward.AppendLine("            get { return Singleton." + csharpName + "; }");
            if (setter != null || setByName)
            {
                _forward.AppendLine("            set { Singleton." + csharpName + " = value; }");
            }
            _forward.AppendLine("        }");
        }
    }

    /// <summary>
    /// A property whose getter is a method the engine keeps to itself ("Image._get_data"): the
    /// method is not in the API, so the property is read and written by its name, as a script does.
    /// </summary>
    private bool WritePropertyByName(StringBuilder text, string className, string csharpClass, JsonElement property, string csharpName, bool hasSetter)
    {
        string godotName = property.GetProperty("name").GetString()!;
        TypeInfo type = Resolve(property.GetProperty("type").GetString()!, null);
        if (type.Kind == Kind.Unsupported || type.Kind == Kind.Pointer || _forward != null
            || s_reservedNames.Contains(csharpName) || csharpName == csharpClass || csharpName == Naming.Class(className) || MethodNameTaken(className, csharpName))
        {
            return false;
        }
        string nameField = "s_propertyName" + csharpName;
        string name = nameField + " ??= new StringName(\"" + godotName + "\")";
        string read = type.Kind == Kind.Enum ? "(" + type.CSharp + ")Get(" + name + ").AsInt64()" : "Get(" + name + ").As<" + type.CSharp + ">()";
        string write = type.Kind == Kind.Enum ? "(long)value" : "Variant.From<" + type.CSharp + ">(value)";
        text.AppendLine();
        text.AppendLine("        private static StringName " + nameField + ";");
        text.AppendLine();
        text.AppendLine("        public " + (BaseHasEnum(className, csharpName) ? "new " : "") + type.CSharp + " " + csharpName);
        text.AppendLine("        {");
        text.AppendLine("            get { return " + read + "; }");
        if (hasSetter)
        {
            text.AppendLine("            set { Set(" + name + ", " + write + "); }");
        }
        text.AppendLine("        }");
        return true;
    }

    private bool MethodInApi(string className, string godotName)
    {
        for (string? name = className; name != null; name = BaseOf(name))
        {
            if (_classes[name].TryGetProperty("methods", out JsonElement methods))
            {
                foreach (JsonElement method in methods.EnumerateArray())
                {
                    if (method.GetProperty("name").GetString() == godotName)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private bool BaseHasEnum(string className, string csharpName)
    {
        for (string? name = BaseOf(className); name != null; name = BaseOf(name))
        {
            if (_classes[name].TryGetProperty("enums", out JsonElement enums))
            {
                foreach (JsonElement e in enums.EnumerateArray())
                {
                    if (_classEnumNames.TryGetValue(name + "." + e.GetProperty("name").GetString(), out string? enumName) && enumName == csharpName)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private bool MethodNameTaken(string className, string csharpName)
    {
        for (string? name = className; name != null; name = BaseOf(name))
        {
            if (_classes[name].TryGetProperty("methods", out JsonElement methods))
            {
                foreach (JsonElement method in methods.EnumerateArray())
                {
                    if (Naming.Pascal(method.GetProperty("name").GetString()!) == csharpName)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    // ---- Enums ----

    private static void WriteEnum(StringBuilder text, string indent, string csharpName, JsonElement e)
    {
        var constants = new List<string>();
        var values = new List<long>();
        foreach (JsonElement value in e.GetProperty("values").EnumerateArray())
        {
            constants.Add(value.GetProperty("name").GetString()!);
            values.Add(value.GetProperty("value").GetInt64());
        }
        List<string> names = Naming.EnumConstants(e.GetProperty("name").GetString()!, constants);

        if (e.TryGetProperty("is_bitfield", out JsonElement bitfield) && bitfield.GetBoolean())
        {
            text.AppendLine(indent + "[Flags]");
        }
        text.AppendLine(indent + "public enum " + csharpName + " : long");
        text.AppendLine(indent + "{");
        for (int i = 0; i < names.Count; i++)
        {
            text.AppendLine(indent + "    " + names[i] + " = " + values[i].ToString(CultureInfo.InvariantCulture) + ",");
        }
        text.AppendLine(indent + "}");
    }

    private string WriteGlobalEnums()
    {
        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/>");
        text.AppendLine("// Written by GodotIL2X.BindingsGenerator from extension_api.json. Do not edit.");
        text.AppendLine();
        text.AppendLine("using System;");
        text.AppendLine();
        text.AppendLine("namespace Godot");
        text.AppendLine("{");
        bool first = true;
        foreach (JsonElement e in _api.GetProperty("global_enums").EnumerateArray())
        {
            string name = e.GetProperty("name").GetString()!;
            if (!first)
            {
                text.AppendLine();
            }
            first = false;
            int dot = name.IndexOf('.');
            if (dot > 0)
            {
                // "Variant.Type" belongs to the struct Variant, as in Godot's own C# API.
                text.AppendLine("    public partial struct " + name.Substring(0, dot));
                text.AppendLine("    {");
                WriteEnum(text, "        ", name.Substring(dot + 1), e);
                text.AppendLine("    }");
            }
            else
            {
                WriteEnum(text, "    ", Naming.GlobalEnum(name), e);
            }
        }
        text.AppendLine("}");
        return text.ToString();
    }

    // ---- Utility functions ----

    // Written by hand in GD.cs, with the signatures of Godot's own C# API.
    private static readonly HashSet<string> s_handWrittenUtilities = new HashSet<string> { "print", "printerr", "push_error", "push_warning" };

    private static readonly Dictionary<string, string> s_utilityNames = new Dictionary<string, string>
    {
        { "printt", "PrintT" }, { "prints", "PrintS" }, { "printraw", "PrintRaw" }, { "weakref", "WeakRef" },
        { "randi_range", "RandRange" }, { "randf_range", "RandRange" },
    };

    /// <summary>
    /// Godot's global functions, into the class GD. Those of the category "math" are not
    /// written: Mathf has them in C#, so that arithmetic does not go through the engine.
    /// </summary>
    private string WriteUtilityFunctions()
    {
        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/>");
        text.AppendLine("// Written by GodotIL2X.BindingsGenerator from extension_api.json. Do not edit.");
        text.AppendLine("#nullable disable");
        text.AppendLine();
        text.AppendLine("using System;");
        text.AppendLine("using Godot.NativeInterop;");
        text.AppendLine();
        text.AppendLine("namespace Godot");
        text.AppendLine("{");
        text.AppendLine("    public static unsafe partial class GD");
        text.AppendLine("    {");
        text.AppendLine("        private static delegate* unmanaged[Cdecl]<void*, void**, int, void> UtilityFunction(string name, long hash)");
        text.AppendLine("        {");
        text.AppendLine("            nint nativeName = Marshalling.NewStringName(name);");
        text.AppendLine("            void* function = Native.VariantGetPtrUtilityFunction(&nativeName, hash);");
        text.AppendLine("            Marshalling.DestroyStringName(nativeName);");
        text.AppendLine("            if (function == null)");
        text.AppendLine("            {");
        text.AppendLine("                throw new InvalidOperationException(\"This Godot does not have the function \" + name + \" that the bindings were generated for.\");");
        text.AppendLine("            }");
        text.AppendLine("            return (delegate* unmanaged[Cdecl]<void*, void**, int, void>)function;");
        text.AppendLine("        }");

        foreach (JsonElement function in _api.GetProperty("utility_functions").EnumerateArray())
        {
            string name = function.GetProperty("name").GetString()!;
            string label = "@GlobalScope." + name;
            if (function.GetProperty("category").GetString() == "math" || s_handWrittenUtilities.Contains(name))
            {
                continue;
            }
            bool isVararg = function.GetProperty("is_vararg").GetBoolean();
            TypeInfo? returns = null;
            if (function.TryGetProperty("return_type", out JsonElement returnType))
            {
                returns = Resolve(returnType.GetString()!, null);
                if (returns.Kind == Kind.Unsupported)
                {
                    _skipped.Add(label + ": " + returns.Reason);
                    continue;
                }
            }
            var parameters = new List<Parameter>();
            bool supported = true;
            if (!isVararg && function.TryGetProperty("arguments", out JsonElement argumentList))
            {
                foreach (JsonElement argument in argumentList.EnumerateArray())
                {
                    TypeInfo type = Resolve(argument.GetProperty("type").GetString()!, null);
                    if (type.Kind == Kind.Unsupported)
                    {
                        _skipped.Add(label + ": " + type.Reason);
                        supported = false;
                        break;
                    }
                    parameters.Add(new Parameter { Name = Naming.Parameter(argument.GetProperty("name").GetString()!), Type = type });
                }
            }
            if (!supported)
            {
                continue;
            }

            string csharpName = s_utilityNames.TryGetValue(name, out string? renamed) ? renamed : Naming.Pascal(name);
            string pointer = "s_utility_" + name;
            string hash = function.GetProperty("hash").GetInt64().ToString(CultureInfo.InvariantCulture);
            var signature = new StringBuilder();
            foreach (Parameter parameter in parameters)
            {
                signature.Append(signature.Length > 0 ? ", " : "").Append(parameter.Type.CSharpParameter ?? parameter.Type.CSharp).Append(' ').Append(parameter.Name);
            }
            if (isVararg)
            {
                // As for a method: the arguments one by one stay on the stack, an array is passed on.
                text.AppendLine();
                text.AppendLine("        public static " + (returns == null ? "void" : returns.CSharp) + " " + csharpName + "(" + signature + "params Variant[] what)");
                text.AppendLine("        {");
                text.AppendLine("            " + (returns == null ? "" : "return ") + csharpName + "(new ReadOnlySpan<Variant>(what));");
                text.AppendLine("        }");
                signature.Append("params ReadOnlySpan<Variant> what");
            }

            text.AppendLine();
            text.AppendLine("        private static delegate* unmanaged[Cdecl]<void*, void**, int, void> " + pointer + ";");
            text.AppendLine();
            text.AppendLine("        public static " + (returns == null ? "void" : returns.CSharp) + " " + csharpName + "(" + signature + ")");
            text.AppendLine("        {");
            text.AppendLine("            if (" + pointer + " == null)");
            text.AppendLine("            {");
            text.AppendLine("                " + pointer + " = UtilityFunction(\"" + name + "\", " + hash + ");");
            text.AppendLine("            }");

            var after = new List<string>();
            string argumentsPointer;
            string count = parameters.Count.ToString(CultureInfo.InvariantCulture);
            if (isVararg)
            {
                // Every argument is a Variant.
                text.AppendLine("            int __count = what.Length;");
                text.AppendLine("            NativeVariant* __variants = stackalloc NativeVariant[__count + 1];");
                text.AppendLine("            void** __arguments = stackalloc void*[__count + 1];");
                text.AppendLine("            for (int i = 0; i < __count; i++)");
                text.AppendLine("            {");
                text.AppendLine("                what[i].ToNative(&__variants[i]);");
                text.AppendLine("                __arguments[i] = &__variants[i];");
                text.AppendLine("            }");
                argumentsPointer = "__arguments";
                count = "__count";
                after.Add("for (int i = 0; i < __count; i++)");
                after.Add("{");
                after.Add("    Native.VariantDestroy(&__variants[i]);");
                after.Add("}");
            }
            else
            {
                argumentsPointer = WriteArguments(text, parameters, after, "GodotObject.");
            }

            if (returns != null)
            {
                WriteResultLocal(text, returns);
            }
            text.AppendLine("            " + pointer + "(" + (returns == null ? "null" : "&__result") + ", " + argumentsPointer + ", " + count + ");");
            foreach (string line in after)
            {
                text.AppendLine("            " + line);
            }
            if (returns != null)
            {
                WriteResultReturn(text, returns, "GodotObject.");
            }
            text.AppendLine("        }");
            MethodCount++;
        }
        text.AppendLine("    }");
        text.AppendLine("}");
        return text.ToString();
    }

    // ---- Built-in value types ----

    /// <summary>
    /// The built-in value types (Vector3, Basis, Color, ...) are written by hand, in the folder
    /// Math of the bindings. What depends on the build of Godot is written here: the number
    /// type of their fields, and a check that their sizes are those of this Godot.
    /// </summary>
    private string WriteStructs()
    {
        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/>");
        text.AppendLine("// Written by GodotIL2X.BindingsGenerator from extension_api.json. Do not edit.");
        text.AppendLine("//");
        text.AppendLine("// This build of Godot has " + (_doublePrecision ? "double" : "single") + " precision: that is the number type of Vector3 and its relatives.");
        text.AppendLine("global using real_t = System." + (_doublePrecision ? "Double" : "Single") + ";");
        text.AppendLine();
        text.AppendLine("namespace Godot.NativeInterop");
        text.AppendLine("{");
        text.AppendLine("    internal static unsafe class ValueTypes");
        text.AppendLine("    {");
        text.AppendLine("        /// <summary>The address of a value type is handed to Godot, so its size must be Godot's. Called once at init.</summary>");
        text.AppendLine("        public static void Check()");
        text.AppendLine("        {");
        foreach (KeyValuePair<string, JsonElement> entry in _structs.OrderBy(static e => e.Key, StringComparer.Ordinal))
        {
            string csharp = Naming.Struct(entry.Key);
            text.AppendLine("            Check(\"" + csharp + "\", sizeof(global::Godot." + csharp + "), " + _structSizes[entry.Key].ToString(CultureInfo.InvariantCulture) + ");");
        }
        text.AppendLine("            Check(\"NativePacked\", sizeof(NativePacked), " + _structSizes["PackedByteArray"].ToString(CultureInfo.InvariantCulture) + ");");
        text.AppendLine("            Check(\"NativeCallable\", sizeof(NativeCallable), " + _structSizes["Callable"].ToString(CultureInfo.InvariantCulture) + ");");
        text.AppendLine("            Check(\"NativeCallable\", sizeof(NativeCallable), " + _structSizes["Signal"].ToString(CultureInfo.InvariantCulture) + ");");
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        private static void Check(string name, int size, int godotSize)");
        text.AppendLine("        {");
        text.AppendLine("            if (size != godotSize)");
        text.AppendLine("            {");
        text.AppendLine("                throw new System.InvalidOperationException(\"The C# type \" + name + \" has \" + size.ToString() + \" bytes and Godot's has \" + godotSize.ToString() + \". The bindings were built for another Godot.\");");
        text.AppendLine("            }");
        text.AppendLine("        }");
        text.AppendLine("    }");
        text.AppendLine("}");
        return text.ToString();
    }

    // ---- Registration ----

    private bool IsEditorClass(string className)
    {
        return _classes[className].GetProperty("api_type").GetString() == "editor";
    }

    private void WriteRegistrationLine(StringBuilder text, string className)
    {
        string csharp = Cs(className);
        string? baseName = BaseOf(className);
        text.AppendLine("            global::Godot." + csharp + ".s_classInfo = ClassRegistrar.RegisterEngineClass(\"" + className + "\", " +
            (baseName == null ? "null" : "global::Godot." + Cs(baseName) + ".s_classInfo") + ", global::Godot." + csharp + ".GodotAdopt, typeof(global::Godot." + csharp + "));");
    }

    private string WriteRegistration()
    {
        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/>");
        text.AppendLine("// Written by GodotIL2X.BindingsGenerator from extension_api.json. Do not edit.");
        text.AppendLine();
        text.AppendLine("namespace Godot.NativeInterop");
        text.AppendLine("{");
        text.AppendLine("    internal static class EngineClasses");
        text.AppendLine("    {");
        text.AppendLine("        /// <summary>Lists the engine classes of the bindings, base classes first. Called once at init.</summary>");
        text.AppendLine("        public static void Register()");
        text.AppendLine("        {");
        foreach (string className in _order)
        {
            if (!IsEditorClass(className))
            {
                WriteRegistrationLine(text, className);
            }
        }
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        /// <summary>Lists the classes of the editor, which exist only there. Called once when the editor starts.</summary>");
        text.AppendLine("        public static void RegisterEditor()");
        text.AppendLine("        {");
        foreach (string className in _order)
        {
            if (IsEditorClass(className))
            {
                WriteRegistrationLine(text, className);
            }
        }
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        // Methods the hand-written part of the bindings calls: their hashes in this API.");
        text.AppendLine("        public const long ObjectToStringHash = " + HashOf("Object", "to_string").ToString(CultureInfo.InvariantCulture) + ";");
        text.AppendLine("        public const long ObjectNotificationHash = " + HashOf("Object", "notification").ToString(CultureInfo.InvariantCulture) + ";");
        text.AppendLine("        public const long RefCountedReferenceHash = " + HashOf("RefCounted", "reference").ToString(CultureInfo.InvariantCulture) + ";");
        text.AppendLine("        public const long RefCountedUnreferenceHash = " + HashOf("RefCounted", "unreference").ToString(CultureInfo.InvariantCulture) + ";");
        text.AppendLine("        public const long RefCountedGetReferenceCountHash = " + HashOf("RefCounted", "get_reference_count").ToString(CultureInfo.InvariantCulture) + ";");
        text.AppendLine("    }");
        text.AppendLine();
        text.AppendLine("    /// <summary>The hashes, in this API, of the methods of the built-in types that the hand-written part of the bindings calls.</summary>");
        text.AppendLine("    internal static class BuiltinHash");
        text.AppendLine("    {");
        foreach (JsonElement builtin in _api.GetProperty("builtin_classes").EnumerateArray())
        {
            string name = builtin.GetProperty("name").GetString()!;
            if ((name != "Array" && name != "Dictionary" && name != "Callable" && name != "Signal" && !name.StartsWith("Packed", StringComparison.Ordinal))
                || !builtin.TryGetProperty("methods", out JsonElement builtinMethods))
            {
                continue;
            }
            foreach (JsonElement method in builtinMethods.EnumerateArray())
            {
                text.AppendLine("        public const long " + name + "_" + method.GetProperty("name").GetString() + " = " + method.GetProperty("hash").GetInt64().ToString(CultureInfo.InvariantCulture) + ";");
            }
        }
        text.AppendLine("    }");
        text.AppendLine("}");
        return text.ToString();
    }
}
