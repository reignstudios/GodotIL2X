using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GodotIL2X.SourceGenerators;

/// <summary>
/// Writes, for every class of the game that derives from a Godot class, the code
/// that registers it with Godot as a node type: its base class, the virtual
/// methods it overrides, its [Export] members and its [Signal] delegates (with the
/// event, the typed emit method and the name of each signal). Also writes the game's entry
/// method <c>godot_il2x_init</c> and <c>Main</c>.
///
/// Everything is decided here, at compile time. At run time the generated code
/// only calls <c>ClassRegistrar</c>; nothing is looked up by reflection.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class NodeClassGenerator : IIncrementalGenerator
{
    private const string Registrar = "global::Godot.NativeInterop.ClassRegistrar";
    private const string ClassInfoType = "global::Godot.NativeInterop.ClassInfo";
    private const string ObjectType = "global::Godot.GodotObject";

    private static readonly DiagnosticDescriptor s_notPartial = new DiagnosticDescriptor(
        "GIL2X001", "Node class is not partial",
        "The class '{0}' derives from a Godot class and must be declared 'partial', so that it can be registered as a node type",
        "GodotIL2X", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor s_nested = new DiagnosticDescriptor(
        "GIL2X002", "Node class is nested",
        "The class '{0}' derives from a Godot class and is nested in another type; a node class must be declared directly in a namespace",
        "GodotIL2X", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor s_noConstructor = new DiagnosticDescriptor(
        "GIL2X003", "Node class has no parameterless constructor",
        "The class '{0}' needs a constructor without parameters, because Godot creates its instances; or declare the class 'abstract'",
        "GodotIL2X", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor s_exportType = new DiagnosticDescriptor(
        "GIL2X004", "Type of an exported member is not supported",
        "'{0}' is not exported: the type '{1}' is not supported by [Export] yet",
        "GodotIL2X", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor s_exportShape = new DiagnosticDescriptor(
        "GIL2X005", "Exported member cannot be registered",
        "'{0}' is not exported: {1}",
        "GodotIL2X", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor s_virtualType = new DiagnosticDescriptor(
        "GIL2X006", "Virtual method uses an unsupported type",
        "The override '{0}' is not called by Godot: the type '{1}' is not supported yet",
        "GodotIL2X", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor s_signalShape = new DiagnosticDescriptor(
        "GIL2X007", "Signal delegate cannot be registered",
        "'{0}' is not a signal: {1}",
        "GodotIL2X", DiagnosticSeverity.Error, true);

    private const string SignalSuffix = "EventHandler";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<ClassResult> classes = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax declaration && declaration.BaseList != null,
                static (syntaxContext, cancellation) => Analyze(syntaxContext, cancellation))
            .Where(static result => result != null)
            .Select(static (result, _) => result!);

        IncrementalValueProvider<(bool IsProgram, bool HasMain, bool HasBindings)> project = context.CompilationProvider.Select(
            static (compilation, cancellation) => (
                compilation.Options.OutputKind == OutputKind.ConsoleApplication || compilation.Options.OutputKind == OutputKind.WindowsApplication,
                compilation.GetEntryPoint(cancellation) != null,
                compilation.ReferencedAssemblyNames.Any(static name => name.Name == TypeMarshal.BindingsAssembly)));

        context.RegisterSourceOutput(classes.Collect().Combine(project), static (output, input) => Emit(output, input.Left, input.Right));
    }

    // ---- What is written out ----

    private static void Emit(SourceProductionContext output, ImmutableArray<ClassResult> results, (bool IsProgram, bool HasMain, bool HasBindings) project)
    {
        // A partial class with a base list on several parts arrives several times.
        var classes = new List<ClassResult>();
        var seen = new HashSet<string>();
        foreach (ClassResult result in results)
        {
            if (seen.Add(result.FullName))
            {
                classes.Add(result);
            }
        }

        foreach (ClassResult result in classes)
        {
            foreach (DiagnosticInfo diagnostic in result.Diagnostics)
            {
                output.ReportDiagnostic(Diagnostic.Create(diagnostic.Descriptor, diagnostic.Location, diagnostic.Arguments));
            }
            if (result.Source != null)
            {
                output.AddSource(result.FullName + ".GodotIL2X.g.cs", result.Source);
            }
        }

        if (!project.IsProgram || !project.HasBindings)
        {
            return;
        }

        // Base classes first: Godot must know a class before one that derives from it.
        List<ClassResult> registered = classes.Where(static c => c.RegisterCall != null).ToList();
        registered.Sort(static (a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : string.CompareOrdinal(a.FullName, b.FullName));

        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/>");
        text.AppendLine("// Written by GodotIL2X.SourceGenerators.");
        text.AppendLine();
        text.AppendLine("namespace GodotIL2X");
        text.AppendLine("{");
        text.AppendLine("    /// <summary>");
        text.AppendLine("    /// Where the native library of GodotIL2X enters the game's C# code, on every runtime.");
        text.AppendLine("    /// </summary>");
        text.AppendLine("    internal static unsafe class GameEntry");
        text.AppendLine("    {");
        if (!project.HasMain)
        {
            text.AppendLine("        // The game is built as a program only because the entry method below has to be in");
            text.AppendLine("        // the assembly that has Main. Under .NET nothing calls Main.");
            text.AppendLine("        private static int Main(string[] arguments)");
            text.AppendLine("        {");
            text.AppendLine("            return global::Godot.NativeInterop.ExtensionMain.ProgramMain(arguments);");
            text.AppendLine("        }");
            text.AppendLine();
        }
        text.AppendLine("        // Has the signature of a GDExtension initialization function.");
        text.AppendLine("        [global::System.Runtime.InteropServices.UnmanagedCallersOnly(EntryPoint = \"godot_il2x_init\", CallConvs = new[] { typeof(global::System.Runtime.CompilerServices.CallConvCdecl) })]");
        text.AppendLine("        private static byte Init(void* getProcAddress, void* library, void* initialization)");
        text.AppendLine("        {");
        text.AppendLine("            return global::Godot.NativeInterop.ExtensionMain.Init(getProcAddress, library, initialization, RegisterClasses);");
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        private static void RegisterClasses()");
        text.AppendLine("        {");
        foreach (ClassResult result in registered)
        {
            text.Append("            ").AppendLine(result.RegisterCall);
        }
        text.AppendLine("        }");
        text.AppendLine("    }");
        text.AppendLine("}");
        output.AddSource("GodotIL2X.GameEntry.g.cs", text.ToString());
    }

    // ---- One class ----

    private static ClassResult? Analyze(GeneratorSyntaxContext syntaxContext, CancellationToken cancellation)
    {
        if (syntaxContext.SemanticModel.GetDeclaredSymbol((ClassDeclarationSyntax)syntaxContext.Node, cancellation) is not INamedTypeSymbol type)
        {
            return null;
        }
        if (TypeMarshal.IsInBindings(type) || !TypeMarshal.DerivesFromGodotObject(type))
        {
            return null;
        }

        string fullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted));
        var diagnostics = new List<DiagnosticInfo>();
        Location? location = type.Locations.FirstOrDefault();

        if (type.IsGenericType)
        {
            // A generic class cannot be a Godot class. Classes deriving from it are registered,
            // and take its overrides and exported members along.
            return null;
        }
        if (type.ContainingType != null)
        {
            diagnostics.Add(new DiagnosticInfo(s_nested, location, type.Name));
            return new ClassResult(fullName, null, null, 0, diagnostics);
        }
        if (!IsPartial(type))
        {
            diagnostics.Add(new DiagnosticInfo(s_notPartial, location, type.Name));
            return new ClassResult(fullName, null, null, 0, diagnostics);
        }
        if (!type.IsAbstract && !type.InstanceConstructors.Any(static constructor => constructor.Parameters.Length == 0))
        {
            diagnostics.Add(new DiagnosticInfo(s_noConstructor, location, type.Name));
            return new ClassResult(fullName, null, null, 0, diagnostics);
        }

        // The base class as Godot sees it: the nearest registered C# class, or the engine class.
        string? baseGodotName = null;
        int depth = 0;
        bool hidesBaseRegister = false;
        var unregisteredBases = new List<INamedTypeSymbol>();
        bool nearestFound = false;
        for (INamedTypeSymbol? ancestor = type.BaseType; ancestor != null; ancestor = ancestor.BaseType)
        {
            if (TypeMarshal.IsInBindings(ancestor))
            {
                if (!nearestFound)
                {
                    baseGodotName = EngineClassName(ancestor);
                }
                break;
            }
            if (IsRegistered(ancestor))
            {
                depth++;
                if (!nearestFound)
                {
                    baseGodotName = ancestor.Name;
                    nearestFound = true;
                }
                if (SymbolEqualityComparer.Default.Equals(ancestor.ContainingAssembly, type.ContainingAssembly))
                {
                    hidesBaseRegister = true;
                }
            }
            else if (!nearestFound)
            {
                unregisteredBases.Add(ancestor);
            }
        }
        if (baseGodotName == null)
        {
            return null;
        }

        List<VirtualMethod> virtuals = FindVirtuals(type, diagnostics);
        List<ExportedMember> exports = FindExports(type, unregisteredBases, diagnostics);
        List<SignalInfo> signals = FindSignals(type, diagnostics);
        bool isTool = type.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == "Godot.ToolAttribute");

        string source = WriteClass(type, baseGodotName, isTool, hidesBaseRegister, virtuals, exports, signals);
        string registerCall = "global::" + fullName + ".GodotRegister();";
        return new ClassResult(fullName, source, registerCall, depth, diagnostics);
    }

    private static bool IsPartial(INamedTypeSymbol type)
    {
        foreach (SyntaxReference reference in type.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is ClassDeclarationSyntax declaration && !declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>True for a C# class (not of the bindings) that this generator registers, here or in another assembly.</summary>
    private static bool IsRegistered(INamedTypeSymbol type)
    {
        if (type.IsGenericType || type.ContainingType != null)
        {
            return false;
        }
        if (type.DeclaringSyntaxReferences.Length > 0)
        {
            return IsPartial(type);
        }
        return type.GetMembers("GodotRegister").Length > 0;
    }

    private static string? EngineClassName(INamedTypeSymbol engineClass)
    {
        foreach (AttributeData attribute in engineClass.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == "Godot.NativeInterop.GodotClassNameAttribute" &&
                attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is string name)
            {
                return name;
            }
        }
        return null;
    }

    private static List<VirtualMethod> FindVirtuals(INamedTypeSymbol type, List<DiagnosticInfo> diagnostics)
    {
        var virtuals = new List<VirtualMethod>();
        var seen = new HashSet<string>();
        for (INamedTypeSymbol? current = type; current != null && !TypeMarshal.IsInBindings(current); current = current.BaseType)
        {
            foreach (ISymbol member in current.GetMembers())
            {
                if (member is not IMethodSymbol method || !method.IsOverride)
                {
                    continue;
                }
                IMethodSymbol root = method;
                while (root.OverriddenMethod != null)
                {
                    root = root.OverriddenMethod;
                }
                string? godotName = null;
                foreach (AttributeData attribute in root.GetAttributes())
                {
                    if (attribute.AttributeClass?.ToDisplayString() == "Godot.NativeInterop.GodotVirtualAttribute" &&
                        attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is string name)
                    {
                        godotName = name;
                    }
                }
                if (godotName == null || !seen.Add(godotName))
                {
                    continue;
                }

                var parameters = new List<TypeMarshal>();
                string? unsupported = null;
                foreach (IParameterSymbol parameter in root.Parameters)
                {
                    TypeMarshal marshal = TypeMarshal.For(parameter.Type);
                    if (!marshal.IsSupported || parameter.RefKind != RefKind.None)
                    {
                        unsupported = parameter.Type.ToDisplayString();
                    }
                    parameters.Add(marshal);
                }
                TypeMarshal? returns = null;
                if (!root.ReturnsVoid)
                {
                    TypeMarshal marshal = TypeMarshal.For(root.ReturnType);
                    if (!marshal.IsSupported)
                    {
                        unsupported = root.ReturnType.ToDisplayString();
                    }
                    returns = marshal;
                }
                if (unsupported != null)
                {
                    diagnostics.Add(new DiagnosticInfo(s_virtualType, method.Locations.FirstOrDefault(), method.Name, unsupported));
                    continue;
                }
                virtuals.Add(new VirtualMethod(
                    godotName,
                    root.Name,
                    root.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    parameters,
                    returns));
            }
        }
        return virtuals;
    }

    private static List<ExportedMember> FindExports(INamedTypeSymbol type, List<INamedTypeSymbol> unregisteredBases, List<DiagnosticInfo> diagnostics)
    {
        var exports = new List<ExportedMember>();
        // Base classes first, so that their properties come first in the inspector.
        var owners = new List<INamedTypeSymbol>(unregisteredBases);
        owners.Reverse();
        owners.Add(type);

        foreach (INamedTypeSymbol owner in owners)
        {
            bool inherited = !SymbolEqualityComparer.Default.Equals(owner, type);
            foreach (ISymbol member in owner.GetMembers())
            {
                if (!member.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == "Godot.ExportAttribute"))
                {
                    continue;
                }
                Location? location = member.Locations.FirstOrDefault();
                ITypeSymbol memberType;
                if (member is IFieldSymbol field)
                {
                    if (field.IsReadOnly || field.IsConst)
                    {
                        diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "a read-only field cannot be set by Godot"));
                        continue;
                    }
                    memberType = field.Type;
                }
                else if (member is IPropertySymbol property)
                {
                    if (property.IsIndexer || property.GetMethod == null || property.SetMethod == null || property.SetMethod.IsInitOnly)
                    {
                        diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "it needs both 'get' and 'set'"));
                        continue;
                    }
                    memberType = property.Type;
                }
                else
                {
                    continue;
                }
                if (member.IsStatic)
                {
                    diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "a static member belongs to no node"));
                    continue;
                }
                if (inherited && member.DeclaredAccessibility == Accessibility.Private)
                {
                    diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "it is private in a base class that is not itself a node class"));
                    continue;
                }
                TypeMarshal marshal = TypeMarshal.For(memberType);
                // Objects and typed collections need a class name and a hint in the registration, which is not written yet.
                if (!marshal.IsSupported || marshal.Kind == MarshalKind.Object || marshal.IsGenericCollection)
                {
                    diagnostics.Add(new DiagnosticInfo(s_exportType, location, member.Name, memberType.ToDisplayString()));
                    continue;
                }
                exports.Add(new ExportedMember(member.Name, ToSnakeCase(member.Name), marshal));
            }
        }
        return exports;
    }

    /// <summary>The delegates of the class that carry [Signal].</summary>
    private static List<SignalInfo> FindSignals(INamedTypeSymbol type, List<DiagnosticInfo> diagnostics)
    {
        var signals = new List<SignalInfo>();
        foreach (INamedTypeSymbol nested in type.GetTypeMembers())
        {
            if (nested.TypeKind != TypeKind.Delegate ||
                !nested.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == "Godot.SignalAttribute"))
            {
                continue;
            }
            Location? location = nested.Locations.FirstOrDefault();
            IMethodSymbol? invoke = nested.DelegateInvokeMethod;
            if (!nested.Name.EndsWith(SignalSuffix, StringComparison.Ordinal) || nested.Name.Length == SignalSuffix.Length)
            {
                diagnostics.Add(new DiagnosticInfo(s_signalShape, location, nested.Name, "the name of the delegate has to end in 'EventHandler'"));
                continue;
            }
            if (invoke == null || !invoke.ReturnsVoid || nested.IsGenericType)
            {
                diagnostics.Add(new DiagnosticInfo(s_signalShape, location, nested.Name, "the delegate has to return void and must not be generic"));
                continue;
            }
            string name = nested.Name.Substring(0, nested.Name.Length - SignalSuffix.Length);
            if (type.GetMembers(name).Length > 0 || type.GetMembers("EmitSignal" + name).Length > 0)
            {
                diagnostics.Add(new DiagnosticInfo(s_signalShape, location, nested.Name, "the class has a member named '" + name + "' or 'EmitSignal" + name + "' already"));
                continue;
            }

            var parameters = new List<SignalParameter>();
            string? unsupported = null;
            foreach (IParameterSymbol parameter in invoke.Parameters)
            {
                string typeName = parameter.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                bool isVariant = parameter.Type is INamedTypeSymbol named && named.TypeKind == TypeKind.Struct && named.Name == "Variant" &&
                    TypeMarshal.IsInBindings(named) && named.ContainingType == null;
                TypeMarshal marshal = TypeMarshal.For(parameter.Type);
                if ((!isVariant && !marshal.IsSupported) || parameter.RefKind != RefKind.None)
                {
                    unsupported = parameter.Type.ToDisplayString();
                    break;
                }
                string? className = null;
                if (!isVariant && marshal.Kind == MarshalKind.Object)
                {
                    className = GodotClassOf(parameter.Type);
                }
                parameters.Add(new SignalParameter(parameter.Name, ToSnakeCase(parameter.Name), typeName, isVariant ? 0 : marshal.VariantType, className, isVariant));
            }
            if (unsupported != null)
            {
                diagnostics.Add(new DiagnosticInfo(s_signalShape, location, nested.Name, "the type '" + unsupported + "' cannot be an argument of a signal"));
                continue;
            }
            signals.Add(new SignalInfo(name, ToSnakeCase(name), nested.Name, parameters));
        }
        return signals;
    }

    /// <summary>The name inside Godot of the class of an object: the nearest class Godot knows.</summary>
    private static string? GodotClassOf(ITypeSymbol type)
    {
        for (INamedTypeSymbol? current = type as INamedTypeSymbol; current != null; current = current.BaseType)
        {
            if (TypeMarshal.IsInBindings(current))
            {
                return EngineClassName(current);
            }
            if (IsRegistered(current))
            {
                return current.Name;
            }
        }
        return null;
    }

    /// <summary>"MaxSpeed" to "max_speed", "HTTPPort" to "http_port", "_speed" to "speed".</summary>
    internal static string ToSnakeCase(string name)
    {
        name = name.TrimStart('_');
        var text = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsUpper(c))
            {
                bool afterLowerOrDigit = i > 0 && (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1]));
                bool endOfAcronym = i > 0 && char.IsUpper(name[i - 1]) && i + 1 < name.Length && char.IsLower(name[i + 1]);
                if (afterLowerOrDigit || endOfAcronym)
                {
                    text.Append('_');
                }
                text.Append(char.ToLowerInvariant(c));
            }
            else
            {
                text.Append(c);
            }
        }
        return text.ToString();
    }

    private static string WriteClass(INamedTypeSymbol type, string baseGodotName, bool isTool, bool hidesBaseRegister, List<VirtualMethod> virtuals, List<ExportedMember> exports, List<SignalInfo> signals)
    {
        var text = new StringBuilder();
        text.AppendLine("// <auto-generated/>");
        text.AppendLine("// Written by GodotIL2X.SourceGenerators: registers this class with Godot as a node type.");
        text.AppendLine();

        string indent = "";
        if (!type.ContainingNamespace.IsGlobalNamespace)
        {
            text.Append("namespace ").AppendLine(type.ContainingNamespace.ToDisplayString());
            text.AppendLine("{");
            indent = "    ";
        }
        string member = indent + "    ";
        string body = member + "    ";

        text.Append(indent).Append("partial class ").AppendLine(type.Name);
        text.Append(indent).AppendLine("{");

        text.Append(member).Append("private static ").Append(ClassInfoType).AppendLine(" s_godotClassInfo;");
        text.AppendLine();
        text.Append(member).AppendLine("[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]");
        text.Append(member).Append("protected override ").Append(ClassInfoType).AppendLine(" GetGodotClassInfo()");
        text.Append(member).AppendLine("{");
        text.Append(body).AppendLine("return s_godotClassInfo;");
        text.Append(member).AppendLine("}");
        text.AppendLine();

        // Registration.
        text.Append(member).Append("internal static ").Append(hidesBaseRegister ? "new " : "").AppendLine("unsafe void GodotRegister()");
        text.Append(member).AppendLine("{");
        text.Append(body).Append("s_godotClassInfo = ").Append(Registrar).Append(".RegisterClass(")
            .Append(Literal(type.Name)).Append(", ")
            .Append(Literal(baseGodotName)).Append(", ")
            .Append(type.IsAbstract ? "null" : "GodotCreate").Append(", ")
            .Append(virtuals.Count > 0 ? "GodotCallVirtual" : "null").Append(", ")
            .Append(exports.Count > 0 ? "GodotCallMethod" : "null").Append(", ")
            .Append(isTool ? "true" : "false").AppendLine(");");
        text.Append(body).Append(Registrar).Append(".BindType(s_godotClassInfo, typeof(").Append(type.Name).AppendLine("));");
        for (int i = 0; i < virtuals.Count; i++)
        {
            text.Append(body).Append(Registrar).Append(".AddVirtual(s_godotClassInfo, ").Append(Literal(virtuals[i].GodotName)).Append(", ").Append(i).AppendLine(");");
        }
        for (int i = 0; i < exports.Count; i++)
        {
            ExportedMember export = exports[i];
            text.Append(body).Append("// ").Append(export.Marshal.TypeName).Append(' ').AppendLine(export.Name);
            text.Append(body).Append(Registrar).Append(".AddProperty(s_godotClassInfo, ").Append(Literal(export.GodotName)).Append(", ")
                .Append(export.Marshal.VariantType).Append(", ").Append(export.Marshal.Metadata).Append(", ")
                .Append(i * 2).Append(", ").Append(i * 2 + 1).AppendLine(");");
        }
        foreach (SignalInfo signal in signals)
        {
            var names = new StringBuilder();
            var types = new StringBuilder();
            var classes = new StringBuilder();
            foreach (SignalParameter parameter in signal.Parameters)
            {
                names.Append(names.Length > 0 ? ", " : "").Append(Literal(parameter.GodotName));
                types.Append(types.Length > 0 ? ", " : "").Append(parameter.VariantType);
                classes.Append(classes.Length > 0 ? ", " : "").Append(parameter.ClassName == null ? "null" : Literal(parameter.ClassName));
            }
            text.Append(body).Append(Registrar).Append(".AddSignal(s_godotClassInfo, ").Append(Literal(signal.GodotName))
                .Append(", new string[] { ").Append(names).Append(" }, new int[] { ").Append(types).Append(" }, new string[] { ").Append(classes).AppendLine(" });");
        }
        text.Append(member).AppendLine("}");

        if (!type.IsAbstract)
        {
            text.AppendLine();
            text.Append(member).Append("private static ").Append(ObjectType).AppendLine(" GodotCreate()");
            text.Append(member).AppendLine("{");
            text.Append(body).Append("return new ").Append(type.Name).AppendLine("();");
            text.Append(member).AppendLine("}");
        }

        string caseIndent = body + "    ";
        string statement = caseIndent + "    ";

        if (virtuals.Count > 0)
        {
            text.AppendLine();
            text.Append(member).AppendLine("// Godot calls an overridden virtual method. The values are at the given addresses.");
            text.Append(member).Append("private static unsafe void GodotCallVirtual(").Append(ObjectType).AppendLine(" instance, int index, void** arguments, void* result)");
            text.Append(member).AppendLine("{");
            text.Append(body).AppendLine("switch (index)");
            text.Append(body).AppendLine("{");
            for (int i = 0; i < virtuals.Count; i++)
            {
                VirtualMethod method = virtuals[i];
                var call = new StringBuilder();
                call.Append("((").Append(method.DeclaringType).Append(")instance).").Append(method.MethodName).Append('(');
                for (int p = 0; p < method.Parameters.Count; p++)
                {
                    if (p > 0)
                    {
                        call.Append(", ");
                    }
                    call.Append(method.Parameters[p].Read("arguments[" + p + "]"));
                }
                call.Append(')');

                text.Append(caseIndent).Append("case ").Append(i).Append(": // ").AppendLine(method.GodotName);
                if (method.Returns is TypeMarshal returns)
                {
                    text.Append(statement).AppendLine(returns.Write("result", call.ToString()));
                }
                else
                {
                    text.Append(statement).Append(call).AppendLine(";");
                }
                text.Append(statement).AppendLine("break;");
            }
            text.Append(body).AppendLine("}");
            text.Append(member).AppendLine("}");
        }

        if (exports.Count > 0)
        {
            text.AppendLine();
            text.Append(member).AppendLine("// Godot gets or sets an exported member. The values are at the given addresses.");
            text.Append(member).Append("private static unsafe void GodotCallMethod(").Append(ObjectType).AppendLine(" instance, int index, void** arguments, void* result)");
            text.Append(member).AppendLine("{");
            text.Append(body).Append(type.Name).Append(" self = (").Append(type.Name).AppendLine(")instance;");
            text.Append(body).AppendLine("switch (index)");
            text.Append(body).AppendLine("{");
            for (int i = 0; i < exports.Count; i++)
            {
                ExportedMember export = exports[i];
                text.Append(caseIndent).Append("case ").Append(i * 2).Append(": // get_").AppendLine(export.GodotName);
                text.Append(statement).AppendLine(export.Marshal.Write("result", "self." + export.Name));
                text.Append(statement).AppendLine("break;");
                text.Append(caseIndent).Append("case ").Append(i * 2 + 1).Append(": // set_").AppendLine(export.GodotName);
                text.Append(statement).Append("self.").Append(export.Name).Append(" = ").Append(export.Marshal.Read("arguments[0]")).AppendLine(";");
                text.Append(statement).AppendLine("break;");
            }
            text.Append(body).AppendLine("}");
            text.Append(member).AppendLine("}");
        }

        if (signals.Count > 0)
        {
            WriteSignals(text, type, member, body, signals);
        }

        text.Append(indent).AppendLine("}");
        if (indent.Length > 0)
        {
            text.AppendLine("}");
        }
        return text.ToString();
    }

    /// <summary>For each [Signal] delegate: the name of the signal, the event and the typed emit method.</summary>
    private static void WriteSignals(StringBuilder text, INamedTypeSymbol type, string member, string body, List<SignalInfo> signals)
    {
        const string VariantType = "global::Godot.Variant";
        const string CallableType = "global::Godot.Callable";
        string baseType = type.BaseType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        text.AppendLine();
        text.Append(member).Append("/// <summary>The names of the signals of ").Append(type.Name).AppendLine(", for Connect, EmitSignal and ToSignal.</summary>");
        text.Append(member).Append("public new class SignalName : ").Append(baseType).AppendLine(".SignalName");
        text.Append(member).AppendLine("{");
        foreach (SignalInfo signal in signals)
        {
            text.Append(body).Append("public static readonly global::Godot.StringName ").Append(signal.Name).Append(" = ").Append(Literal(signal.GodotName)).AppendLine(";");
        }
        text.Append(member).AppendLine("}");

        foreach (SignalInfo signal in signals)
        {
            var read = new StringBuilder();
            var signature = new StringBuilder();
            var values = new StringBuilder();
            for (int i = 0; i < signal.Parameters.Count; i++)
            {
                SignalParameter parameter = signal.Parameters[i];
                read.Append(i > 0 ? ", " : "").Append("args[").Append(i).Append(']');
                if (!parameter.IsVariant)
                {
                    read.Append(".As<").Append(parameter.TypeName).Append(">()");
                }
                signature.Append(i > 0 ? ", " : "").Append(parameter.TypeName).Append(" @").Append(parameter.Name);
                values.Append(", ");
                if (parameter.IsVariant)
                {
                    values.Append('@').Append(parameter.Name);
                }
                else
                {
                    values.Append(VariantType).Append(".From(@").Append(parameter.Name).Append(')');
                }
            }
            string trampoline = "GodotTrampoline" + signal.Name;
            string callable = CallableType + ".CreateWithTrampoline(value, " + trampoline + ", " + signal.Parameters.Count + ")";

            text.AppendLine();
            text.Append(member).Append("private static ").Append(VariantType).Append(' ').Append(trampoline).AppendLine("(global::System.Delegate target, global::Godot.CallableArgs args)");
            text.Append(member).AppendLine("{");
            text.Append(body).Append("((").Append(signal.DelegateName).Append(")target)(").Append(read).AppendLine(");");
            text.Append(body).AppendLine("return default;");
            text.Append(member).AppendLine("}");
            text.AppendLine();
            text.Append(member).Append("/// <summary>The signal <c>").Append(signal.GodotName).AppendLine("</c>: += connects a handler, -= disconnects it.</summary>");
            text.Append(member).Append("public event ").Append(signal.DelegateName).Append(' ').AppendLine(signal.Name);
            text.Append(member).AppendLine("{");
            text.Append(body).Append("add { GodotConnectEvent(SignalName.").Append(signal.Name).Append(", ").Append(callable).AppendLine("); }");
            text.Append(body).Append("remove { GodotDisconnectEvent(SignalName.").Append(signal.Name).Append(", ").Append(callable).AppendLine("); }");
            text.Append(member).AppendLine("}");
            text.AppendLine();
            text.Append(member).Append("/// <summary>Emits the signal <c>").Append(signal.GodotName).AppendLine("</c>.</summary>");
            text.Append(member).Append("protected void EmitSignal").Append(signal.Name).Append('(').Append(signature).AppendLine(")");
            text.Append(member).AppendLine("{");
            text.Append(body).Append("EmitSignal(SignalName.").Append(signal.Name).Append(values).AppendLine(");");
            text.Append(member).AppendLine("}");
        }
    }

    private static string Literal(string value)
    {
        return SymbolDisplay.FormatLiteral(value, true);
    }

    // ---- What the analysis hands on ----

    private sealed class VirtualMethod
    {
        public VirtualMethod(string godotName, string methodName, string declaringType, List<TypeMarshal> parameters, TypeMarshal? returns)
        {
            GodotName = godotName;
            MethodName = methodName;
            DeclaringType = declaringType;
            Parameters = parameters;
            Returns = returns;
        }

        public string GodotName { get; }
        public string MethodName { get; }
        /// <summary>The engine class that declares the method: the call goes through it, as a virtual call.</summary>
        public string DeclaringType { get; }
        public List<TypeMarshal> Parameters { get; }
        public TypeMarshal? Returns { get; }
    }

    private sealed class SignalInfo
    {
        public SignalInfo(string name, string godotName, string delegateName, List<SignalParameter> parameters)
        {
            Name = name;
            GodotName = godotName;
            DelegateName = delegateName;
            Parameters = parameters;
        }

        /// <summary>The C# name of the event: the name of the delegate without "EventHandler".</summary>
        public string Name { get; }
        public string GodotName { get; }
        public string DelegateName { get; }
        public List<SignalParameter> Parameters { get; }
    }

    private sealed class SignalParameter
    {
        public SignalParameter(string name, string godotName, string typeName, int variantType, string? className, bool isVariant)
        {
            Name = name;
            GodotName = godotName;
            TypeName = typeName;
            VariantType = variantType;
            ClassName = className;
            IsVariant = isVariant;
        }

        public string Name { get; }
        public string GodotName { get; }
        public string TypeName { get; }
        public int VariantType { get; }
        /// <summary>For an object: the name of its class inside Godot.</summary>
        public string? ClassName { get; }
        public bool IsVariant { get; }
    }

    private sealed class ExportedMember
    {
        public ExportedMember(string name, string godotName, TypeMarshal marshal)
        {
            Name = name;
            GodotName = godotName;
            Marshal = marshal;
        }

        public string Name { get; }
        public string GodotName { get; }
        public TypeMarshal Marshal { get; }
    }

    private readonly struct DiagnosticInfo
    {
        public DiagnosticInfo(DiagnosticDescriptor descriptor, Location? location, params string[] arguments)
        {
            Descriptor = descriptor;
            Location = location;
            Arguments = arguments;
        }

        public DiagnosticDescriptor Descriptor { get; }
        public Location? Location { get; }
        public string[] Arguments { get; }
    }

    /// <summary>
    /// The result for one class. Compared by value, so that the compiler runs the
    /// output step again only when something really changed.
    /// </summary>
    private sealed class ClassResult : IEquatable<ClassResult>
    {
        public ClassResult(string fullName, string? source, string? registerCall, int depth, List<DiagnosticInfo> diagnostics)
        {
            FullName = fullName;
            Source = source;
            RegisterCall = registerCall;
            Depth = depth;
            Diagnostics = diagnostics;
        }

        public string FullName { get; }
        public string? Source { get; }
        public string? RegisterCall { get; }
        public int Depth { get; }
        public List<DiagnosticInfo> Diagnostics { get; }

        public bool Equals(ClassResult? other)
        {
            if (other is null || FullName != other.FullName || Source != other.Source || RegisterCall != other.RegisterCall || Depth != other.Depth || Diagnostics.Count != other.Diagnostics.Count)
            {
                return false;
            }
            for (int i = 0; i < Diagnostics.Count; i++)
            {
                DiagnosticInfo mine = Diagnostics[i];
                DiagnosticInfo theirs = other.Diagnostics[i];
                if (mine.Descriptor.Id != theirs.Descriptor.Id || !Equals(mine.Location, theirs.Location) || !mine.Arguments.SequenceEqual(theirs.Arguments))
                {
                    return false;
                }
            }
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as ClassResult);

        public override int GetHashCode() => FullName.GetHashCode();
    }
}
