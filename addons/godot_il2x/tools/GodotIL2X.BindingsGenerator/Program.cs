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
            foreach (string existing in Directory.GetFiles(outputDir, "*.g.cs"))
            {
                if (!files.ContainsKey(Path.GetFileName(existing)))
                {
                    File.Delete(existing);
                }
            }
            Console.WriteLine($"GodotIL2X bindings: {generator.ClassCount} classes, {generator.MethodCount} methods, {generator.SkippedCount} members left out (see skipped.txt); {written} files changed.");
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
        "Free", "Dispose", "NativePtr", "GetPtr", "FromNative", "IsInstanceValid", "GetGodotClassInfo", "GodotAdopt",
        "Equals", "GetHashCode", "GetType", "ToString", "MemberwiseClone", "Finalize", "ReferenceEquals",
    };

    private readonly JsonElement _api;
    private readonly Dictionary<string, JsonElement> _classes = new Dictionary<string, JsonElement>();
    private readonly HashSet<string> _emitted = new HashSet<string>();
    private readonly List<string> _order = new List<string>();
    private readonly Dictionary<string, JsonElement> _structs = new Dictionary<string, JsonElement>();
    private readonly Dictionary<string, int> _structSizes = new Dictionary<string, int>();
    private readonly HashSet<string> _usedStructs = new HashSet<string>();
    private readonly HashSet<string> _globalEnums = new HashSet<string>();
    private readonly Dictionary<string, string> _classEnumNames = new Dictionary<string, string>();
    private readonly Dictionary<string, EmittedMethod> _methods = new Dictionary<string, EmittedMethod>();
    private readonly List<string> _skipped = new List<string>();
    private readonly bool _doublePrecision;

    public int ClassCount => _order.Count;
    public int MethodCount { get; private set; }
    public int SkippedCount => _skipped.Count;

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

        // The classes to write: the wanted ones and their base classes, or all.
        IEnumerable<string> roots = wanted ?? (IEnumerable<string>)_classes.Keys;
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
        // Reference counted classes need their own lifetime rules, which are not written yet.
        foreach (string name in _emitted.ToList())
        {
            if (_classes[name].GetProperty("is_refcounted").GetBoolean())
            {
                if (wanted != null && wanted.Contains(name))
                {
                    throw new InvalidOperationException("The class " + name + " is reference counted. The bindings do not support such classes yet.");
                }
                _emitted.Remove(name);
                _skipped.Add(name + ": the class is reference counted, which the bindings do not support yet");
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
                    // Godot's C# API does the same when a property has the enum's name.
                    string csharp = memberNames.Contains(enumName) || enumName == Naming.Class(className) ? enumName + "Enum" : enumName;
                    _classEnumNames[className + "." + enumName] = csharp;
                }
            }
        }
    }

    public Dictionary<string, string> Run()
    {
        var files = new Dictionary<string, string>();
        foreach (string className in _order)
        {
            files[Naming.Class(className) + ".g.cs"] = WriteClass(className);
        }
        files["EngineClasses.g.cs"] = WriteRegistration();
        files["GlobalEnums.g.cs"] = WriteGlobalEnums();
        files["Structs.g.cs"] = WriteStructs();

        var report = new StringBuilder();
        report.AppendLine("Members of the generated classes that were left out, and why.");
        report.AppendLine();
        foreach (string line in _skipped)
        {
            report.AppendLine(line);
        }
        files["skipped.txt"] = report.ToString();
        return files;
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
        }

        if (_structs.TryGetValue(type, out JsonElement layout))
        {
            UseStruct(type);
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
            return new TypeInfo { Kind = Kind.Object, CSharp = Naming.Class(type) };
        }
        if (_classes.ContainsKey(type))
        {
            return Unsupported("the class " + type + " is not generated");
        }
        return Unsupported("the type " + type + " is not supported yet");
    }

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

    private void UseStruct(string name)
    {
        if (_usedStructs.Add(name))
        {
            foreach (JsonElement member in _structs[name].GetProperty("members").EnumerateArray())
            {
                string meta = member.GetProperty("meta").GetString()!;
                if (_structs.ContainsKey(meta))
                {
                    UseStruct(meta);
                }
            }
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
        string csharp = Naming.Class(className);
        string? baseName = BaseOf(className);
        bool isObject = baseName == null;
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
        text.AppendLine("    public unsafe partial class " + csharp + (isObject ? "" : " : " + Naming.Class(baseName!)));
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
                text.AppendLine();
                WriteEnum(text, "        ", _classEnumNames[className + "." + e.GetProperty("name").GetString()!], e);
            }
        }

        if (c.TryGetProperty("constants", out JsonElement constants))
        {
            text.AppendLine();
            foreach (JsonElement constant in constants.EnumerateArray())
            {
                text.AppendLine("        public const long " + Naming.Pascal(constant.GetProperty("name").GetString()!) + " = " + constant.GetProperty("value").GetInt64().ToString(CultureInfo.InvariantCulture) + ";");
            }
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

        if (c.TryGetProperty("signals", out JsonElement signals))
        {
            foreach (JsonElement signal in signals.EnumerateArray())
            {
                _skipped.Add(className + "." + signal.GetProperty("name").GetString() + " (signal): signals are not supported yet");
            }
        }

        text.AppendLine("    }");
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
        if (s_reservedNames.Contains(csharpName) || csharpName == csharpClass)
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
            signature.Append(parameter.Type.CSharp);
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
        if (isVararg)
        {
            if (signature.Length > 0)
            {
                signature.Append(", ");
            }
            signature.Append("params Variant[] args");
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

        string bind = "s_bind_" + godotName;
        long hash = method.GetProperty("hash").GetInt64();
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
                call.Append(", ").Append(parameter.Type.Kind == Kind.Enum ? "(Variant)(long)" + parameter.Name : "(Variant)" + parameter.Name);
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

        // Each argument becomes a local in the form Godot reads, and Godot gets its address.
        // Strings are made last, so that nothing can throw between making and destroying them.
        var after = new List<string>();
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < parameters.Count; i++)
            {
                Parameter parameter = parameters[i];
                string local = "__arg" + i;
                if ((parameter.Type.Kind == Kind.String || parameter.Type.Kind == Kind.Variant) != (pass == 1))
                {
                    continue;
                }
                switch (parameter.Type.Kind)
                {
                    case Kind.Bool:
                        text.AppendLine("            byte " + local + " = (byte)(" + parameter.Name + " ? 1 : 0);");
                        break;
                    case Kind.Int:
                    case Kind.Enum:
                        text.AppendLine("            long " + local + " = (long)" + parameter.Name + ";");
                        break;
                    case Kind.Float:
                        text.AppendLine("            double " + local + " = " + parameter.Name + ";");
                        break;
                    case Kind.String:
                        text.AppendLine("            nint " + local + " = Marshalling.NewString(" + parameter.Name + ");");
                        after.Add("Marshalling.DestroyString(" + local + ");");
                        break;
                    case Kind.StringName:
                    case Kind.NodePath:
                        text.AppendLine("            nint " + local + " = " + parameter.Name + " is null ? 0 : " + parameter.Name + ".NativeValue;");
                        after.Add("GC.KeepAlive(" + parameter.Name + ");");
                        break;
                    case Kind.Struct:
                        text.AppendLine("            " + parameter.Type.CSharp + " " + local + " = " + parameter.Name + (parameter.NullableFallback != null ? " ?? " + parameter.NullableFallback : "") + ";");
                        break;
                    case Kind.Object:
                        text.AppendLine("            void* " + local + " = GetPtr(" + parameter.Name + ");");
                        after.Add("GC.KeepAlive(" + parameter.Name + ");");
                        break;
                    case Kind.Variant:
                        text.AppendLine("            NativeVariant " + local + ";");
                        text.AppendLine("            " + (parameter.NullableFallback != null ? "(" + parameter.Name + " ?? " + parameter.NullableFallback + ")" : parameter.Name) + ".ToNative(&" + local + ");");
                        after.Add("Native.VariantDestroy(&" + local + ");");
                        break;
                }
            }
        }
        if (parameters.Count > 0)
        {
            text.AppendLine("            void** __arguments = stackalloc void*[" + parameters.Count + "];");
            for (int i = 0; i < parameters.Count; i++)
            {
                text.AppendLine("            __arguments[" + i + "] = &__arg" + i + ";");
            }
        }
        string argumentsPointer = parameters.Count > 0 ? "__arguments" : "null";

        if (returns == null)
        {
            text.AppendLine("            Native.ObjectMethodBindPtrcall(" + bind + ", __self, " + argumentsPointer + ", null);");
        }
        else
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
            }
            text.AppendLine("            Native.ObjectMethodBindPtrcall(" + bind + ", __self, " + argumentsPointer + ", &__result);");
        }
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
                    text.AppendLine("            return (" + returns.CSharp + ")FromNative(__result);");
                    break;
                case Kind.Variant:
                    text.AppendLine("            return Variant.TakeNative(&__result);");
                    break;
            }
        }
        text.AppendLine("        }");

        _methods[label] = new EmittedMethod { CSharpName = csharpName, Returns = returns, Parameters = parameters, IsStatic = isStatic };
        MethodCount++;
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

        if (property.TryGetProperty("index", out _))
        {
            _skipped.Add(label + ": indexed properties are not supported yet; use the methods");
            return;
        }
        // A grouped name such as "shadow_mesh/enabled" is not a C# name.
        if (godotName.IndexOf('/') >= 0)
        {
            _skipped.Add(label + ": the name is not a C# name; use the methods");
            return;
        }
        string? getterName = property.TryGetProperty("getter", out JsonElement getterElement) ? getterElement.GetString() : null;
        string? setterName = property.TryGetProperty("setter", out JsonElement setterElement) ? setterElement.GetString() : null;
        EmittedMethod? getter = string.IsNullOrEmpty(getterName) ? null : FindMethod(className, getterName!);
        if (getter == null || getter.Returns == null || getter.Parameters.Count != 0 || getter.IsStatic || getter.IsVararg)
        {
            _skipped.Add(label + ": its getter is not generated");
            return;
        }
        if (s_reservedNames.Contains(csharpName) || csharpName == csharpClass || MethodNameTaken(className, csharpName))
        {
            _skipped.Add(label + ": the C# name " + csharpName + " is taken; use the methods");
            return;
        }
        EmittedMethod? setter = string.IsNullOrEmpty(setterName) ? null : FindMethod(className, setterName!);
        if (setter != null && (setter.Parameters.Count != 1 || setter.Parameters[0].Type.CSharp != getter.Returns.CSharp || setter.IsStatic || setter.IsVararg))
        {
            setter = null;
        }

        text.AppendLine();
        // A base class may have an enum of this name ("Control.TextDirection"): the property hides it on purpose.
        text.AppendLine("        public " + (BaseHasEnum(className, csharpName) ? "new " : "") + getter.Returns.CSharp + " " + csharpName);
        text.AppendLine("        {");
        text.AppendLine("            get { return " + getter.CSharpName + "(); }");
        if (setter != null)
        {
            text.AppendLine("            set { " + setter.CSharpName + "(value); }");
        }
        text.AppendLine("        }");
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
                WriteEnum(text, "    ", name, e);
            }
        }
        text.AppendLine("}");
        return text.ToString();
    }

    // ---- Built-in value types ----

    private string WriteStructs()
    {
        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/>");
        text.AppendLine("// Written by GodotIL2X.BindingsGenerator from extension_api.json. Do not edit.");
        text.AppendLine("//");
        text.AppendLine("// The built-in value types the generated classes use, laid out exactly as in");
        text.AppendLine("// this build of Godot (" + (_doublePrecision ? "double" : "single") + " precision), so that their address can be handed to Godot.");
        text.AppendLine("#nullable disable");
        text.AppendLine();
        text.AppendLine("using System;");
        text.AppendLine("using System.Runtime.InteropServices;");
        text.AppendLine();
        text.AppendLine("namespace Godot");
        text.AppendLine("{");
        bool first = true;
        // In the order of the API, which lists a type before the types that contain it.
        foreach (KeyValuePair<string, JsonElement> entry in _structs)
        {
            if (!first)
            {
                text.AppendLine();
            }
            first = false;
            WriteStruct(text, entry.Key, entry.Value);
        }
        text.AppendLine("}");
        return text.ToString();
    }

    private void WriteStruct(StringBuilder text, string godotName, JsonElement layout)
    {
        string csharp = Naming.Struct(godotName);
        var fields = new List<(string Type, string Name, string Parameter)>();
        int offset = 0;
        foreach (JsonElement member in layout.GetProperty("members").EnumerateArray())
        {
            string memberName = member.GetProperty("member").GetString()!;
            string meta = member.GetProperty("meta").GetString()!;
            string type;
            int size;
            if (_structs.ContainsKey(meta))
            {
                type = Naming.Struct(meta);
                size = _structSizes[meta];
            }
            else
            {
                switch (meta)
                {
                    case "float": type = "float"; size = 4; break;
                    case "double": type = "double"; size = 8; break;
                    case "int32": type = "int"; size = 4; break;
                    case "int64": type = "long"; size = 8; break;
                    default: throw new InvalidOperationException("The member " + godotName + "." + memberName + " has the type " + meta + ", which the generator does not know.");
                }
            }
            // The C# struct is sequential: check that this is what Godot has.
            if (member.GetProperty("offset").GetInt32() != offset)
            {
                throw new InvalidOperationException("The member " + godotName + "." + memberName + " is not where a sequential layout puts it.");
            }
            offset += size;

            string fieldName = Naming.Pascal(memberName);
            // Godot stores a Basis as three rows, although the API calls them x, y and z
            // (which everywhere else are its columns). Name them as what they are.
            if (godotName == "Basis")
            {
                fieldName = memberName == "x" ? "Row0" : memberName == "y" ? "Row1" : "Row2";
            }
            fields.Add((type, fieldName, Naming.Parameter(fieldName.ToLowerInvariant() == fieldName ? fieldName : char.ToLowerInvariant(fieldName[0]) + fieldName.Substring(1))));
        }
        if (_structSizes[godotName] != offset)
        {
            throw new InvalidOperationException("The size of " + godotName + " is not the sum of its members.");
        }

        text.AppendLine("    [StructLayout(LayoutKind.Sequential)]");
        text.AppendLine("    public partial struct " + csharp + " : IEquatable<" + csharp + ">");
        text.AppendLine("    {");
        foreach ((string type, string name, string _) in fields)
        {
            text.AppendLine("        public " + type + " " + name + ";");
        }
        text.AppendLine();
        text.AppendLine("        public " + csharp + "(" + string.Join(", ", fields.Select(static f => f.Type + " " + f.Parameter)) + ")");
        text.AppendLine("        {");
        foreach ((string _, string name, string parameter) in fields)
        {
            text.AppendLine("            " + name + " = " + parameter + ";");
        }
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        public bool Equals(" + csharp + " other)");
        text.AppendLine("        {");
        text.AppendLine("            return " + string.Join(" && ", fields.Select(static f => f.Name + ".Equals(other." + f.Name + ")")) + ";");
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        public override bool Equals(object obj)");
        text.AppendLine("        {");
        text.AppendLine("            return obj is " + csharp + " other && Equals(other);");
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        public override int GetHashCode()");
        text.AppendLine("        {");
        text.AppendLine("            int hash = 17;");
        foreach ((string _, string name, string _) in fields)
        {
            text.AppendLine("            hash = hash * 31 + " + name + ".GetHashCode();");
        }
        text.AppendLine("            return hash;");
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        public static bool operator ==(" + csharp + " left, " + csharp + " right)");
        text.AppendLine("        {");
        text.AppendLine("            return left.Equals(right);");
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        public static bool operator !=(" + csharp + " left, " + csharp + " right)");
        text.AppendLine("        {");
        text.AppendLine("            return !left.Equals(right);");
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        public override string ToString()");
        text.AppendLine("        {");
        text.AppendLine("            return \"(\" + " + string.Join(" + \", \" + ", fields.Select(static f => f.Name + ".ToString()")) + " + \")\";");
        text.AppendLine("        }");
        text.AppendLine("    }");
    }

    // ---- The list of classes ----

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
            string csharp = Naming.Class(className);
            string? baseName = BaseOf(className);
            text.AppendLine("            global::Godot." + csharp + ".s_classInfo = ClassRegistrar.RegisterEngineClass(\"" + className + "\", " +
                (baseName == null ? "null" : "global::Godot." + Naming.Class(baseName) + ".s_classInfo") + ", global::Godot." + csharp + ".GodotAdopt);");
        }
        text.AppendLine("        }");
        text.AppendLine("    }");
        text.AppendLine("}");
        return text.ToString();
    }
}
