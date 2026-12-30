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
        "'{0}' is not exported: Godot has no value of the type '{1}'",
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

    private static readonly DiagnosticDescriptor s_methodShape = new DiagnosticDescriptor(
        "GIL2X008", "Exported method cannot be registered",
        "The method '{0}' cannot be given to Godot: {1}",
        "GodotIL2X", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor s_constantShape = new DiagnosticDescriptor(
        "GIL2X009", "Exported constant or enum cannot be registered",
        "'{0}' cannot be given to Godot: {1}",
        "GodotIL2X", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor s_genericClass = new DiagnosticDescriptor(
        "GIL2X010", "Generic class derives from a Godot class",
        "The generic class '{0}' derives from a Godot class and cannot be a class of Godot itself; declare it 'abstract' and derive a class without type parameters from it, which is registered with the members of this one",
        "GodotIL2X", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor s_duplicateName = new DiagnosticDescriptor(
        "GIL2X011", "Class name is not unique inside Godot",
        "The class '{0}' cannot be registered: {1}. Inside Godot a class has its name without the namespace, and the name must be unique.",
        "GodotIL2X", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor s_editorClassWithoutTool = new DiagnosticDescriptor(
        "GIL2X012", "Class of the editor without [Tool]",
        "The class '{0}' derives from a class of the editor and needs [Tool]: without it the editor runs none of its code",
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

        IncrementalValueProvider<(bool IsProgram, bool HasMain, bool HasBindings, bool HasScripting)> compilation = context.CompilationProvider.Select(
            static (compilation, cancellation) => (
                compilation.Options.OutputKind == OutputKind.ConsoleApplication || compilation.Options.OutputKind == OutputKind.WindowsApplication,
                compilation.GetEntryPoint(cancellation) != null,
                compilation.ReferencedAssemblyNames.Any(static name => name.Name == TypeMarshal.BindingsAssembly),
                compilation.GetTypeByMetadataName(ScriptingType) != null));

        // The folder of the project, which is "res://": a file there named after a class is that class as a script.
        // "library" for a game that is built as a library and still is the game (.NET AOT): it has
        // the entry method and no Main. The folder and this word travel as one text.
        IncrementalValueProvider<string> projectFolder = context.AnalyzerConfigOptionsProvider.Select(
            static (options, _) =>
                (options.GlobalOptions.TryGetValue("build_property.GodotIL2XGameIsLibrary", out string? library) && library == "true" ? "library|" : "|") +
                (options.GlobalOptions.TryGetValue("build_property.GodotIL2XProjectDir", out string? folder) ? folder : ""));

        context.RegisterSourceOutput(classes.Collect().Combine(compilation).Combine(projectFolder),
            static (output, input) => Emit(output, input.Left.Left, (input.Left.Right.IsProgram, input.Left.Right.HasMain, input.Left.Right.HasBindings, input.Left.Right.HasScripting, input.Right)));
    }

    /// <summary>The script language, C# code of the addon that a game compiles in. Where it is, the game starts it.</summary>
    private const string ScriptingType = "Godot.CSharpLanguage";

    /// <summary>The folder of the addon inside a project: its own C# files are never scripts.</summary>
    private const string AddonFolder = "addons/godot_il2x/";

    /// <summary>
    /// The "res://" path of the file that makes a class a script: a file of the project that is
    /// named after the class ("Enemy.cs" for the class Enemy). Null when there is none.
    /// </summary>
    private static string? ScriptPath(ClassResult result, string projectFolder)
    {
        if (result.Files.Count == 0 || projectFolder.Length == 0)
        {
            return null;
        }
        string root = projectFolder.Replace('\\', '/');
        if (!root.EndsWith("/", StringComparison.Ordinal))
        {
            root += "/";
        }
        foreach (string file in result.Files)
        {
            string path = file.Replace('\\', '/');
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            string relative = path.Substring(root.Length);
            if (relative.StartsWith(AddonFolder, StringComparison.OrdinalIgnoreCase) || relative.StartsWith(".godot/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            int slash = relative.LastIndexOf('/');
            string fileName = slash < 0 ? relative : relative.Substring(slash + 1);
            if (fileName == result.Name + ".cs")
            {
                return "res://" + relative;
            }
        }
        return null;
    }

    // ---- What is written out ----

    private static void Emit(SourceProductionContext output, ImmutableArray<ClassResult> results, (bool IsProgram, bool HasMain, bool HasBindings, bool HasScripting, string Folder) project)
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

        // Two classes with one name, in different namespaces.
        var names = new Dictionary<string, ClassResult>();
        foreach (ClassResult result in classes)
        {
            if (result.RegisterCall == null)
            {
                continue;
            }
            if (names.TryGetValue(result.Name, out ClassResult? first))
            {
                output.ReportDiagnostic(Diagnostic.Create(s_duplicateName, result.Location, result.FullName, "the class '" + first.FullName + "' has the same name"));
                result.RegisterCall = null;
            }
            else
            {
                names.Add(result.Name, result);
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

        bool gameIsLibrary = project.Folder.StartsWith("library|", System.StringComparison.Ordinal);
        project.Folder = project.Folder.Substring(project.Folder.IndexOf('|') + 1);
        if ((!project.IsProgram && !gameIsLibrary) || !project.HasBindings)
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
        if (!project.HasMain && !gameIsLibrary)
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
        text.AppendLine("            return global::Godot.NativeInterop.ExtensionMain.Init(getProcAddress, library, initialization, RegisterClasses, RegisterEditorClasses);");
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        private static void RegisterClasses()");
        text.AppendLine("        {");
        foreach (ClassResult result in registered)
        {
            if (!result.IsEditor)
            {
                text.Append("            ").AppendLine(result.RegisterCall);
            }
        }
        if (project.HasScripting)
        {
            // The classes that are scripts too: each has a file of the project that is named after it.
            foreach (ClassResult result in registered)
            {
                if (!result.IsEditor && ScriptPath(result, project.Folder) is string path)
                {
                    text.AppendLine("            global::Godot.NativeInterop.ClassRegistrar.AddScript(" + SymbolDisplay.FormatLiteral(result.Name, true) + ", " + SymbolDisplay.FormatLiteral(path, true) + ");");
                }
            }
            text.AppendLine("            global::" + ScriptingType + ".Start();");
        }
        text.AppendLine("        }");
        text.AppendLine();
        text.AppendLine("        // The classes that derive from classes of the editor. Godot calls this only in the editor.");
        text.AppendLine("        private static void RegisterEditorClasses()");
        text.AppendLine("        {");
        foreach (ClassResult result in registered)
        {
            if (result.IsEditor)
            {
                text.Append("            ").AppendLine(result.RegisterCall);
            }
        }
        if (project.HasScripting)
        {
            foreach (ClassResult result in registered)
            {
                if (result.IsEditor && ScriptPath(result, project.Folder) is string path)
                {
                    text.AppendLine("            global::Godot.NativeInterop.ClassRegistrar.AddScript(" + SymbolDisplay.FormatLiteral(result.Name, true) + ", " + SymbolDisplay.FormatLiteral(path, true) + ");");
                }
            }
        }
        foreach (ClassResult result in registered)
        {
            if (result.IsEditor && result.IsPlugin)
            {
                text.AppendLine("            global::Godot.NativeInterop.ClassRegistrar.AddEditorPlugin(\"" + result.Name + "\");");
            }
        }
        // What the doc comments of the classes say, for the editor's help.
        foreach (ClassResult result in registered)
        {
            if (result.Documentation != null)
            {
                text.AppendLine("            global::Godot.NativeInterop.ClassRegistrar.LoadDocumentation(" + SymbolDisplay.FormatLiteral(result.Documentation, true) + ");");
            }
        }
        text.AppendLine("        }");
        text.AppendLine("    }");
        text.AppendLine("}");
        output.AddSource("GodotIL2X.GameEntry.g.cs", text.ToString());
    }

    /// <summary>
    /// The class reference of a class in Godot's XML form, made from the doc comments of the
    /// class and of what it gives to Godot, or null when nothing of it has a doc comment.
    /// Godot takes the descriptions from it by name; the types and arguments it knows itself.
    /// </summary>
    private static string? WriteDocumentation(INamedTypeSymbol type, string baseGodotName, List<ExportedMember> exports, List<ExportedMethod> methods, List<ExportedConstant> constants, List<SignalInfo> signals)
    {
        System.Xml.Linq.XElement? classDoc = DocComments.Read(type);
        string brief = DocComments.Summary(classDoc);
        string description = DocComments.Remarks(classDoc);
        if (brief.Length == 0 && description.Length == 0 && !exports.Any(static e => e.Doc.Length > 0) && !methods.Any(static m => m.Doc.Length > 0) &&
            !constants.Any(static c => c.Doc.Length > 0) && !signals.Any(static s => s.Doc.Length > 0))
        {
            return null;
        }

        var xml = new StringBuilder();
        DocComments.Open(xml, type.Name, baseGodotName, brief, description);
        if (methods.Any(static m => m.Doc.Length > 0))
        {
            xml.Append("<methods>\n");
            foreach (ExportedMethod method in methods.Where(static m => m.Doc.Length > 0))
            {
                xml.Append("<method name=\"").Append(DocComments.Xml(method.GodotName)).Append("\">\n<description>\n")
                    .Append(DocComments.Xml(method.Doc)).Append("\n</description>\n</method>\n");
            }
            xml.Append("</methods>\n");
        }
        if (exports.Any(static e => e.Doc.Length > 0))
        {
            xml.Append("<members>\n");
            foreach (ExportedMember member in exports.Where(static e => e.Doc.Length > 0))
            {
                xml.Append("<member name=\"").Append(DocComments.Xml(member.GodotName)).Append("\" type=\"")
                    .Append(DocComments.Xml(DocComments.TypeName(member.Shape.Type, member.Shape.ClassName))).Append("\">\n")
                    .Append(DocComments.Xml(member.Doc)).Append("\n</member>\n");
            }
            xml.Append("</members>\n");
        }
        if (signals.Any(static s => s.Doc.Length > 0))
        {
            xml.Append("<signals>\n");
            foreach (SignalInfo signal in signals.Where(static s => s.Doc.Length > 0))
            {
                xml.Append("<signal name=\"").Append(DocComments.Xml(signal.GodotName)).Append("\">\n<description>\n")
                    .Append(DocComments.Xml(signal.Doc)).Append("\n</description>\n</signal>\n");
            }
            xml.Append("</signals>\n");
        }
        if (constants.Any(static c => c.Doc.Length > 0))
        {
            // Godot looks a constant up in this list by its name, so the list is in the order of the names.
            xml.Append("<constants>\n");
            foreach (ExportedConstant constant in constants.Where(static c => c.Doc.Length > 0).OrderBy(static c => c.Name, StringComparer.Ordinal))
            {
                xml.Append("<constant name=\"").Append(DocComments.Xml(constant.Name)).Append("\" value=\"").Append(constant.Value).Append('"');
                if (constant.EnumName.Length > 0)
                {
                    xml.Append(" enum=\"").Append(DocComments.Xml(constant.EnumName)).Append('"');
                    if (constant.IsBitfield)
                    {
                        xml.Append(" is_bitfield=\"true\"");
                    }
                }
                xml.Append(">\n").Append(DocComments.Xml(constant.Doc)).Append("\n</constant>\n");
            }
            xml.Append("</constants>\n");
        }
        DocComments.Close(xml);
        return xml.ToString();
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
            if (type.IsAbstract)
            {
                return null;
            }
            diagnostics.Add(new DiagnosticInfo(s_genericClass, location, type.Name));
            return new ClassResult(fullName, type.Name, location, null, null, 0, diagnostics);
        }
        if (type.ContainingType != null)
        {
            diagnostics.Add(new DiagnosticInfo(s_nested, location, type.Name));
            return new ClassResult(fullName, type.Name, location, null, null, 0, diagnostics);
        }
        if (!IsPartial(type))
        {
            diagnostics.Add(new DiagnosticInfo(s_notPartial, location, type.Name));
            return new ClassResult(fullName, type.Name, location, null, null, 0, diagnostics);
        }
        if (!type.IsAbstract && !type.InstanceConstructors.Any(static constructor => constructor.Parameters.Length == 0))
        {
            diagnostics.Add(new DiagnosticInfo(s_noConstructor, location, type.Name));
            return new ClassResult(fullName, type.Name, location, null, null, 0, diagnostics);
        }
        if (syntaxContext.SemanticModel.Compilation.GetTypeByMetadataName("Godot." + type.Name) is INamedTypeSymbol engineClass &&
            TypeMarshal.IsInBindings(engineClass) && TypeMarshal.DerivesFromGodotObject(engineClass))
        {
            diagnostics.Add(new DiagnosticInfo(s_duplicateName, location, fullName, "'" + type.Name + "' is the name of a class of the engine"));
            return new ClassResult(fullName, type.Name, location, null, null, 0, diagnostics);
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
        bool isTool = FindAttribute(type, "Godot.ToolAttribute") != null;
        HashSet<string> taken = TakenNames(type);
        List<ExportedMember> exports = FindExports(type, unregisteredBases, isTool, taken, diagnostics);
        List<ExportedMethod> methods = FindMethods(type, unregisteredBases, taken, diagnostics);
        List<ExportedConstant> constants = FindConstants(type, unregisteredBases, diagnostics);
        List<SignalInfo> signals = FindSignals(type, diagnostics);

        bool isEditor = DerivesFromEditorClass(type);
        if (isEditor && !isTool && !type.IsAbstract)
        {
            diagnostics.Add(new DiagnosticInfo(s_editorClassWithoutTool, location, type.Name));
            return new ClassResult(fullName, type.Name, location, null, null, 0, diagnostics);
        }

        string source = WriteClass(type, baseGodotName, isTool, hidesBaseRegister, virtuals, exports, methods, constants, signals);
        string registerCall = "global::" + fullName + ".GodotRegister();";
        var result = new ClassResult(fullName, type.Name, location, source, registerCall, depth, diagnostics);
        result.Documentation = WriteDocumentation(type, baseGodotName, exports, methods, constants, signals);
        foreach (SyntaxReference reference in type.DeclaringSyntaxReferences)
        {
            string file = reference.SyntaxTree.FilePath;
            if (!string.IsNullOrEmpty(file) && !result.Files.Contains(file))
            {
                result.Files.Add(file);
            }
        }
        result.IsEditor = isEditor;
        result.IsPlugin = isEditor && !type.IsAbstract && DerivesFromEngineClass(type, "EditorPlugin");
        return result;
    }

    /// <summary>True for a class below a class of the engine that exists only inside the editor.</summary>
    private static bool DerivesFromEditorClass(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? ancestor = type.BaseType; ancestor != null; ancestor = ancestor.BaseType)
        {
            if (TypeMarshal.IsInBindings(ancestor))
            {
                return FindAttribute(ancestor, "Godot.NativeInterop.EditorClassAttribute") != null;
            }
        }
        return false;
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

    /// <summary>The attribute of that full name on a symbol, or null.</summary>
    internal static AttributeData? FindAttribute(ISymbol symbol, string fullName)
    {
        foreach (AttributeData attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == fullName)
            {
                return attribute;
            }
        }
        return null;
    }

    /// <summary>True for a C# class (not of the bindings) that derives from a Godot class and is registered with Godot.</summary>
    internal static bool IsRegisteredClass(INamedTypeSymbol type)
    {
        return !TypeMarshal.IsInBindings(type) && TypeMarshal.DerivesFromGodotObject(type) && IsRegistered(type);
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
                    if (!marshal.IsSupportedInVirtual || parameter.RefKind != RefKind.None)
                    {
                        unsupported = parameter.Type.ToDisplayString();
                    }
                    parameters.Add(marshal);
                }
                TypeMarshal? returns = null;
                if (!root.ReturnsVoid)
                {
                    TypeMarshal marshal = TypeMarshal.For(root.ReturnType);
                    if (!marshal.IsSupportedInVirtual)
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

    /// <summary>For comparing names whatever their style: "get_path" and "GetPath" are both "getpath".</summary>
    internal static string Normalize(string name)
    {
        return name.Replace("_", "").ToLowerInvariant();
    }

    /// <summary>
    /// The names the base classes use inside Godot already, where a class must not repeat
    /// one: "m:" and a method, "p:" and a property, both normalized. For a class of the
    /// engine these are its C# members, whose names are Godot's in another style.
    /// </summary>
    private static HashSet<string> TakenNames(INamedTypeSymbol type)
    {
        var taken = new HashSet<string>();
        for (INamedTypeSymbol? ancestor = type.BaseType; ancestor != null; ancestor = ancestor.BaseType)
        {
            bool engine = TypeMarshal.IsInBindings(ancestor);
            if (!engine && !IsRegistered(ancestor))
            {
                // Its members are registered as members of the class itself.
                continue;
            }
            foreach (ISymbol member in ancestor.GetMembers())
            {
                if (engine)
                {
                    if (member is IMethodSymbol method && method.MethodKind == MethodKind.Ordinary && method.DeclaredAccessibility == Accessibility.Public)
                    {
                        taken.Add("m:" + Normalize(method.Name));
                    }
                    else if (member is IPropertySymbol && member.DeclaredAccessibility == Accessibility.Public)
                    {
                        taken.Add("p:" + Normalize(member.Name));
                    }
                    else if (member is IEventSymbol && member.DeclaredAccessibility == Accessibility.Public)
                    {
                        // A signal: Godot lets no method of a class below have its name.
                        taken.Add("m:" + Normalize(member.Name));
                    }
                }
                else if (member is IMethodSymbol && FindAttribute(member, "Godot.ExportAttribute") == null && FindAttribute(member, "Godot.RpcAttribute") != null)
                {
                    taken.Add("m:" + Normalize(GodotNaming.Member(member.Name)));
                }
                else if (member is INamedTypeSymbol { TypeKind: TypeKind.Delegate } signal && FindAttribute(signal, "Godot.SignalAttribute") is AttributeData signalAttribute &&
                    signal.Name.EndsWith(SignalSuffix, StringComparison.Ordinal))
                {
                    taken.Add("m:" + Normalize(GivenName(signalAttribute) ?? GodotNaming.Member(signal.Name.Substring(0, signal.Name.Length - SignalSuffix.Length))));
                }
                else if (FindAttribute(member, "Godot.ExportAttribute") is AttributeData export && member is IFieldSymbol or IPropertySymbol or IMethodSymbol &&
                    !(member is IFieldSymbol { IsConst: true }))
                {
                    string name = GivenName(export) ?? GodotNaming.Member(member.Name);
                    if (member is IMethodSymbol)
                    {
                        taken.Add("m:" + Normalize(name));
                    }
                    else
                    {
                        taken.Add("p:" + Normalize(name));
                        taken.Add("m:" + Normalize("get_" + name));
                        taken.Add("m:" + Normalize("set_" + name));
                    }
                }
            }
        }
        return taken;
    }

    /// <summary>
    /// The name of an accessor method of a property: the usual one, unless a base class has a
    /// method of that name (a property "path" of a node: Node has get_path).
    /// </summary>
    private static string FreeMethodName(string name, HashSet<string> taken)
    {
        string candidate = name;
        while (!taken.Add("m:" + Normalize(candidate)))
        {
            candidate += "_property";
        }
        return candidate;
    }

    private static List<ExportedMember> FindExports(INamedTypeSymbol type, List<INamedTypeSymbol> unregisteredBases, bool isTool, HashSet<string> taken, List<DiagnosticInfo> diagnostics)
    {
        var exports = new List<ExportedMember>();
        var names = new HashSet<string>();
        // Base classes first, so that their properties come first in the inspector.
        var owners = new List<INamedTypeSymbol>(unregisteredBases);
        owners.Reverse();
        owners.Add(type);

        // The headings ([ExportCategory], [ExportGroup], [ExportSubgroup]) that wait for the next exported member.
        var headings = new List<ExportHeading>();
        foreach (INamedTypeSymbol owner in owners)
        {
            bool inherited = !SymbolEqualityComparer.Default.Equals(owner, type);
            foreach (ISymbol member in owner.GetMembers())
            {
                AttributeData? export = FindAttribute(member, "Godot.ExportAttribute");
                AttributeData? button = FindAttribute(member, "Godot.ExportToolButtonAttribute");
                if (export == null && button == null)
                {
                    continue;
                }
                Location? location = member.Locations.FirstOrDefault();
                AddHeading(headings, member, "Godot.ExportCategoryAttribute", ExportHeading.Category);
                AddHeading(headings, member, "Godot.ExportGroupAttribute", ExportHeading.Group);
                AddHeading(headings, member, "Godot.ExportSubgroupAttribute", ExportHeading.Subgroup);

                ITypeSymbol memberType;
                bool hasSetter = true;
                if (member is IFieldSymbol field)
                {
                    if (button != null)
                    {
                        diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "[ExportToolButton] belongs on a property with a getter"));
                        continue;
                    }
                    if (field.IsConst)
                    {
                        // A constant of the class: see FindConstants.
                        continue;
                    }
                    if (field.IsReadOnly)
                    {
                        diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "a read-only field cannot be set by Godot"));
                        continue;
                    }
                    memberType = field.Type;
                }
                else if (member is IPropertySymbol property)
                {
                    hasSetter = property.SetMethod != null && !property.SetMethod.IsInitOnly;
                    if (property.IsIndexer || property.GetMethod == null || (button == null && !hasSetter))
                    {
                        diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, button != null ? "it needs a 'get'" : "it needs both 'get' and 'set'"));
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
                    diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "a static member belongs to no object"));
                    continue;
                }
                if (inherited && member.DeclaredAccessibility == Accessibility.Private)
                {
                    diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "it is private in a base class that is not itself a registered class"));
                    continue;
                }
                TypeMarshal marshal = TypeMarshal.For(memberType);
                if (!marshal.IsSupported)
                {
                    diagnostics.Add(new DiagnosticInfo(s_exportType, location, member.Name, memberType.ToDisplayString()));
                    continue;
                }
                string godotName = GivenName(export ?? button!) ?? GodotNaming.Member(member.Name);
                if (!names.Add(godotName))
                {
                    diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "another exported member has the name '" + godotName + "' inside Godot already"));
                    continue;
                }
                if (taken.Contains("p:" + Normalize(godotName)))
                {
                    diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "a base class has a property '" + godotName + "' inside Godot already"));
                    continue;
                }

                ValueShape shape = ValueShape.Of(memberType, true);
                if (button != null)
                {
                    if (marshal.Kind != MarshalKind.Callable)
                    {
                        diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "[ExportToolButton] belongs on a property of the type Callable"));
                        continue;
                    }
                    if (!isTool)
                    {
                        diagnostics.Add(new DiagnosticInfo(s_exportShape, location, member.Name, "a tool button runs code in the editor, so the class needs [Tool]"));
                        continue;
                    }
                    string text = button.ConstructorArguments.Length > 0 && button.ConstructorArguments[0].Value is string given ? given : member.Name;
                    string icon = "";
                    foreach (KeyValuePair<string, TypedConstant> named in button.NamedArguments)
                    {
                        if (named.Key == "Icon" && named.Value.Value is string iconName)
                        {
                            icon = iconName;
                        }
                    }
                    shape.Hint = ValueShape.HintToolButton;
                    shape.HintString = icon.Length > 0 ? text + "," + icon : text;
                    // Shown in the inspector, never stored.
                    shape.Usage = ValueShape.UsageEditor;
                    hasSetter = false;
                }
                else
                {
                    AttributeData attribute = export!;
                    int hint = attribute.ConstructorArguments.Length > 0 ? (int)ValueShape.ToInt64(attribute.ConstructorArguments[0].Value) : 0;
                    string hintString = attribute.ConstructorArguments.Length > 1 && attribute.ConstructorArguments[1].Value is string text ? text : "";
                    shape.ApplyHint(memberType, hint, hintString);
                    foreach (KeyValuePair<string, TypedConstant> named in attribute.NamedArguments)
                    {
                        if (named.Key == "Usage")
                        {
                            // What the type itself needs (any value, an enum of a class) stays.
                            uint kept = shape.Usage & ~ValueShape.UsageDefault;
                            shape.Usage = (uint)ValueShape.ToInt64(named.Value.Value) | kept;
                        }
                    }
                }

                var exported = new ExportedMember(member.Name, godotName, marshal, shape, hasSetter);
                exported.Getter = FreeMethodName("get_" + godotName, taken);
                exported.Setter = FreeMethodName("set_" + godotName, taken);
                exported.Headings.AddRange(headings);
                headings.Clear();
                exported.Doc = DocComments.Description(member);
                exports.Add(exported);
            }
        }
        return exports;
    }

    /// <summary>The methods marked [Export] or [Rpc]: those Godot can call.</summary>
    /// <summary>True for an override of a method that is given to Godot where it is declared.</summary>
    private static bool OverridesMarkedMethod(IMethodSymbol method)
    {
        for (IMethodSymbol? overridden = method.OverriddenMethod; overridden != null; overridden = overridden.OverriddenMethod)
        {
            if (FindAttribute(overridden, "Godot.ExportAttribute") != null || FindAttribute(overridden, "Godot.RpcAttribute") != null)
            {
                return true;
            }
        }
        return false;
    }

    private static List<ExportedMethod> FindMethods(INamedTypeSymbol type, List<INamedTypeSymbol> unregisteredBases, HashSet<string> taken, List<DiagnosticInfo> diagnostics)
    {
        var methods = new List<ExportedMethod>();
        var names = new HashSet<string>();
        var owners = new List<INamedTypeSymbol>(unregisteredBases);
        owners.Reverse();
        owners.Add(type);

        foreach (INamedTypeSymbol owner in owners)
        {
            bool inherited = !SymbolEqualityComparer.Default.Equals(owner, type);
            foreach (ISymbol member in owner.GetMembers())
            {
                if (member is not IMethodSymbol method)
                {
                    continue;
                }
                AttributeData? export = FindAttribute(method, "Godot.ExportAttribute");
                AttributeData? rpc = FindAttribute(method, "Godot.RpcAttribute");
                if (export == null && rpc == null)
                {
                    continue;
                }
                if (OverridesMarkedMethod(method))
                {
                    // Godot has the method already, from the class that declares it, and the
                    // call from there is a virtual call: the mark on an override changes nothing.
                    continue;
                }
                Location? location = method.Locations.FirstOrDefault();
                string? problem = null;
                if (method.MethodKind != MethodKind.Ordinary)
                {
                    problem = "only an ordinary method can be exported";
                }
                else if (method.IsGenericMethod)
                {
                    problem = "Godot cannot call a generic method";
                }
                else if (method.IsAbstract && inherited)
                {
                    problem = "it is abstract in a base class that is not itself a registered class; mark the override";
                }
                else if (inherited && method.DeclaredAccessibility == Accessibility.Private)
                {
                    problem = "it is private in a base class that is not itself a registered class";
                }
                else if (IsEngineVirtual(method))
                {
                    problem = "it overrides a virtual method of the engine, which Godot calls already";
                }
                else if (export != null && HasPropertyArguments(export))
                {
                    problem = "on a method [Export] takes only 'Name': a hint or a usage belongs to a property";
                }
                else if (rpc != null && method.IsStatic)
                {
                    problem = "[Rpc] needs a method of a node, not a static method";
                }
                else if (rpc != null && !DerivesFromEngineClass(type, "Node"))
                {
                    problem = "[Rpc] needs a class that derives from Node";
                }
                if (problem != null)
                {
                    diagnostics.Add(new DiagnosticInfo(s_methodShape, location, method.Name, problem));
                    continue;
                }

                var exported = new ExportedMethod(method.Name, (export != null ? GivenName(export) : null) ?? GodotNaming.Member(method.Name), method.IsStatic);
                exported.Owner = method.IsStatic ? owner.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : "self";
                foreach (IParameterSymbol parameter in method.Parameters)
                {
                    TypeMarshal marshal = TypeMarshal.For(parameter.Type);
                    if (parameter.IsParams)
                    {
                        problem = "Godot cannot call a C# method with 'params'; take a Godot.Collections.Array instead";
                    }
                    else if (parameter.RefKind != RefKind.None)
                    {
                        problem = "the parameter '" + parameter.Name + "' is passed by reference ('ref', 'out' or 'in')";
                    }
                    else if (!marshal.IsSupported)
                    {
                        problem = "Godot has no value of the type '" + parameter.Type.ToDisplayString() + "' of the parameter '" + parameter.Name + "'";
                    }
                    if (problem != null)
                    {
                        break;
                    }
                    var argument = new MethodArgument(GodotNaming.Member(parameter.Name), marshal, ValueShape.Of(parameter.Type, false));
                    if (parameter.HasExplicitDefaultValue)
                    {
                        argument.Default = DefaultExpression(parameter, marshal);
                    }
                    exported.Arguments.Add(argument);
                }
                if (problem == null && !method.ReturnsVoid)
                {
                    TypeMarshal marshal = TypeMarshal.For(method.ReturnType);
                    if (!marshal.IsSupported)
                    {
                        problem = "Godot has no value of the return type '" + method.ReturnType.ToDisplayString() + "'";
                    }
                    else
                    {
                        exported.Returns = marshal;
                        exported.ReturnShape = ValueShape.Of(method.ReturnType, false);
                    }
                }
                if (problem == null && !names.Add(exported.GodotName))
                {
                    problem = "another exported method has the name '" + exported.GodotName + "' inside Godot already (Godot has no overloads; give one of them another name with [Export(Name = \"...\")])";
                }
                if (problem == null && !taken.Add("m:" + Normalize(exported.GodotName)))
                {
                    problem = "inside Godot the name '" + exported.GodotName + "' is taken already: by a method or signal of a base class, or by the accessor of an exported property of this class";
                }
                if (problem != null)
                {
                    diagnostics.Add(new DiagnosticInfo(s_methodShape, location, method.Name, problem));
                    continue;
                }

                if (rpc != null)
                {
                    exported.IsRpc = true;
                    exported.RpcMode = rpc.ConstructorArguments.Length > 0 ? ValueShape.ToInt64(rpc.ConstructorArguments[0].Value) : 2;
                    exported.RpcTransferMode = 2;
                    foreach (KeyValuePair<string, TypedConstant> named in rpc.NamedArguments)
                    {
                        switch (named.Key)
                        {
                            case "CallLocal":
                                exported.RpcCallLocal = named.Value.Value is bool callLocal && callLocal;
                                break;
                            case "TransferMode":
                                exported.RpcTransferMode = ValueShape.ToInt64(named.Value.Value);
                                break;
                            case "TransferChannel":
                                exported.RpcChannel = ValueShape.ToInt64(named.Value.Value);
                                break;
                        }
                    }
                }
                exported.Doc = DocComments.Description(method);
                methods.Add(exported);
            }
        }
        return methods;
    }

    /// <summary>True for an override of one of the engine's virtual methods (_Ready and the like).</summary>
    private static bool IsEngineVirtual(IMethodSymbol method)
    {
        if (!method.IsOverride)
        {
            return false;
        }
        IMethodSymbol root = method;
        while (root.OverriddenMethod != null)
        {
            root = root.OverriddenMethod;
        }
        return TypeMarshal.IsInBindings(root);
    }

    private static bool DerivesFromEngineClass(INamedTypeSymbol type, string godotName)
    {
        for (INamedTypeSymbol? current = type; current != null; current = current.BaseType)
        {
            if (TypeMarshal.IsInBindings(current) && EngineClassName(current) == godotName)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>True when [Export] was given a hint, a hint string or a usage, which only a property has.</summary>
    private static bool HasPropertyArguments(AttributeData export)
    {
        if (export.ConstructorArguments.Length > 0 && ValueShape.ToInt64(export.ConstructorArguments[0].Value) != 0)
        {
            return true;
        }
        if (export.ConstructorArguments.Length > 1 && export.ConstructorArguments[1].Value is string hintString && hintString.Length > 0)
        {
            return true;
        }
        foreach (KeyValuePair<string, TypedConstant> named in export.NamedArguments)
        {
            if (named.Key == "Usage")
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The C# expression of the Variant that holds the default value of a parameter.</summary>
    private static string DefaultExpression(IParameterSymbol parameter, TypeMarshal marshal)
    {
        const string VariantType = "global::Godot.Variant";
        string typeName = parameter.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        object? value = parameter.ExplicitDefaultValue;
        if (marshal.Kind == MarshalKind.Variant)
        {
            // Only "default" can be written for a Variant.
            return "default(" + VariantType + ")";
        }
        if (value == null)
        {
            // null for a class (Godot gets its empty value for text or a collection), "default" for a struct.
            return parameter.Type.IsReferenceType ? "default(" + VariantType + ")" : VariantType + ".From<" + typeName + ">(default(" + typeName + "))";
        }
        string literal;
        switch (value)
        {
            case float single:
                literal = float.IsNaN(single) ? "float.NaN" : float.IsPositiveInfinity(single) ? "float.PositiveInfinity" : float.IsNegativeInfinity(single) ? "float.NegativeInfinity" :
                    single.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "f";
                break;
            case double number:
                literal = double.IsNaN(number) ? "double.NaN" : double.IsPositiveInfinity(number) ? "double.PositiveInfinity" : double.IsNegativeInfinity(number) ? "double.NegativeInfinity" :
                    number.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "d";
                break;
            default:
                literal = SymbolDisplay.FormatPrimitive(value, true, false);
                break;
        }
        return VariantType + ".From<" + typeName + ">(unchecked((" + typeName + ")(" + literal + ")))";
    }

    /// <summary>
    /// The name inside Godot of an enum that is declared in a registered C# class and marked
    /// [Export] ("MyNode.State"), or null for any other enum.
    /// </summary>
    internal static string? ExportedEnumName(ITypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Enum || type.ContainingType is not INamedTypeSymbol owner || !IsRegisteredClass(owner) ||
            FindAttribute(type, "Godot.ExportAttribute") is not AttributeData export)
        {
            return null;
        }
        return owner.Name + "." + (GivenName(export) ?? type.Name);
    }

    /// <summary>The constants and enums of the class that are marked [Export].</summary>
    private static List<ExportedConstant> FindConstants(INamedTypeSymbol type, List<INamedTypeSymbol> unregisteredBases, List<DiagnosticInfo> diagnostics)
    {
        var constants = new List<ExportedConstant>();
        var names = new HashSet<string>();
        var enumNames = new HashSet<string>();
        var owners = new List<INamedTypeSymbol>(unregisteredBases);
        owners.Reverse();
        owners.Add(type);

        foreach (INamedTypeSymbol owner in owners)
        {
            foreach (ISymbol member in owner.GetMembers())
            {
                AttributeData? export = FindAttribute(member, "Godot.ExportAttribute");
                if (export == null)
                {
                    continue;
                }
                Location? location = member.Locations.FirstOrDefault();
                if (member is IFieldSymbol { IsConst: true } field)
                {
                    if (HasPropertyArguments(export))
                    {
                        diagnostics.Add(new DiagnosticInfo(s_constantShape, location, member.Name, "on a constant [Export] takes only 'Name'"));
                        continue;
                    }
                    if (!IsIntegerConstant(field.Type) || field.ConstantValue == null)
                    {
                        diagnostics.Add(new DiagnosticInfo(s_constantShape, location, member.Name, "a constant of a class of Godot is an integer, and this one is of the type '" + field.Type.ToDisplayString() + "'"));
                        continue;
                    }
                    string name = GivenName(export) ?? GodotNaming.Constant(member.Name);
                    if (!names.Add(name))
                    {
                        diagnostics.Add(new DiagnosticInfo(s_constantShape, location, member.Name, "the class has a constant '" + name + "' inside Godot already"));
                        continue;
                    }
                    constants.Add(new ExportedConstant("", name, ValueShape.ToInt64(field.ConstantValue), false) { Doc = DocComments.Description(field) });
                }
                else if (member is INamedTypeSymbol { TypeKind: TypeKind.Enum } nested)
                {
                    if (!SymbolEqualityComparer.Default.Equals(owner, type))
                    {
                        diagnostics.Add(new DiagnosticInfo(s_constantShape, location, member.Name, "an exported enum has to be declared in the registered class itself, not in a base class that is not registered"));
                        continue;
                    }
                    if (HasPropertyArguments(export))
                    {
                        diagnostics.Add(new DiagnosticInfo(s_constantShape, location, member.Name, "on an enum [Export] takes only 'Name'"));
                        continue;
                    }
                    string enumName = GivenName(export) ?? nested.Name;
                    if (!enumNames.Add(enumName))
                    {
                        diagnostics.Add(new DiagnosticInfo(s_constantShape, location, member.Name, "the class has an enum '" + enumName + "' inside Godot already"));
                        continue;
                    }
                    bool isFlags = nested.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == "System.FlagsAttribute");
                    var values = new List<ExportedConstant>();
                    string? clash = null;
                    foreach (ISymbol valueMember in nested.GetMembers())
                    {
                        if (valueMember is not IFieldSymbol { IsConst: true, ConstantValue: not null } value)
                        {
                            continue;
                        }
                        AttributeData? valueExport = FindAttribute(value, "Godot.ExportAttribute");
                        string valueName = (valueExport != null ? GivenName(valueExport) : null) ?? GodotNaming.Constant(value.Name);
                        if (!names.Add(valueName))
                        {
                            clash = valueName;
                            break;
                        }
                        values.Add(new ExportedConstant(enumName, valueName, ValueShape.ToInt64(value.ConstantValue), isFlags) { Doc = DocComments.Description(value) });
                    }
                    if (clash != null)
                    {
                        // Inside Godot the values of an enum are constants of the class, so their names are the class's.
                        diagnostics.Add(new DiagnosticInfo(s_constantShape, location, member.Name, "the class has a constant '" + clash + "' inside Godot already (the values of an enum are constants of the class; give one another name with [Export(Name = \"...\")])"));
                        continue;
                    }
                    constants.AddRange(values);
                }
            }
        }
        return constants;
    }

    private static bool IsIntegerConstant(ITypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Enum)
        {
            return true;
        }
        switch (type.SpecialType)
        {
            case SpecialType.System_SByte:
            case SpecialType.System_Byte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
                return true;
            default:
                return false;
        }
    }

    /// <summary>The name an attribute gives its member inside Godot (<c>Name = "..."</c>), or null for the usual one.</summary>
    internal static string? GivenName(AttributeData attribute)
    {
        foreach (KeyValuePair<string, TypedConstant> named in attribute.NamedArguments)
        {
            if (named.Key == "Name" && named.Value.Value is string name && name.Length > 0)
            {
                return name;
            }
        }
        return null;
    }

    private static void AddHeading(List<ExportHeading> headings, ISymbol member, string attributeName, int kind)
    {
        AttributeData? attribute = FindAttribute(member, attributeName);
        if (attribute == null || attribute.ConstructorArguments.Length == 0 || attribute.ConstructorArguments[0].Value is not string name)
        {
            return;
        }
        string prefix = attribute.ConstructorArguments.Length > 1 && attribute.ConstructorArguments[1].Value is string given ? given : "";
        headings.Add(new ExportHeading(kind, name, prefix));
    }

    /// <summary>The delegates of the class that carry [Signal].</summary>
    private static List<SignalInfo> FindSignals(INamedTypeSymbol type, List<DiagnosticInfo> diagnostics)
    {
        var signals = new List<SignalInfo>();
        foreach (INamedTypeSymbol nested in type.GetTypeMembers())
        {
            if (nested.TypeKind != TypeKind.Delegate || FindAttribute(nested, "Godot.SignalAttribute") is not AttributeData signalAttribute)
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
                parameters.Add(new SignalParameter(parameter.Name, GodotNaming.Member(parameter.Name), typeName, isVariant ? 0 : marshal.VariantType, className, isVariant));
            }
            if (unsupported != null)
            {
                diagnostics.Add(new DiagnosticInfo(s_signalShape, location, nested.Name, "the type '" + unsupported + "' cannot be an argument of a signal"));
                continue;
            }
            signals.Add(new SignalInfo(name, GivenName(signalAttribute) ?? GodotNaming.Member(name), nested.Name, parameters) { Doc = DocComments.Description(nested) });
        }
        return signals;
    }

    /// <summary>The name inside Godot of the class of an object: the nearest class Godot knows.</summary>
    internal static string? GodotClassOf(ITypeSymbol type)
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

    private static string WriteClass(INamedTypeSymbol type, string baseGodotName, bool isTool, bool hidesBaseRegister, List<VirtualMethod> virtuals, List<ExportedMember> exports, List<ExportedMethod> methods, List<ExportedConstant> constants, List<SignalInfo> signals)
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
            .Append(exports.Count + methods.Count > 0 ? "GodotCallMethod" : "null").Append(", ")
            .Append(ClassFlags(type, isTool)).Append(", ")
            .Append(Literal(IconPath(type))).AppendLine(");");
        text.Append(body).Append(Registrar).Append(".BindType(s_godotClassInfo, typeof(").Append(type.Name).AppendLine("));");
        for (int i = 0; i < virtuals.Count; i++)
        {
            // The types, so that a script instance can be called with Variants; -1 is a pointer, which has none.
            VirtualMethod virtualMethod = virtuals[i];
            var types = new StringBuilder();
            foreach (TypeMarshal parameter in virtualMethod.Parameters)
            {
                types.Append(types.Length > 0 ? ", " : "").Append(parameter.Kind == MarshalKind.Pointer ? -1 : parameter.VariantType);
            }
            text.Append(body).Append(Registrar).Append(".AddVirtual(s_godotClassInfo, ").Append(Literal(virtualMethod.GodotName)).Append(", ").Append(i).Append(", ")
                .Append(virtualMethod.Returns is TypeMarshal ? "true" : "false").Append(", ")
                .Append(virtualMethod.Returns is TypeMarshal returned ? (returned.Kind == MarshalKind.Pointer ? -1 : returned.VariantType) : 0).Append(", ")
                .Append(types.Length > 0 ? "new int[] { " + types + " }" : "global::System.Array.Empty<int>()").AppendLine(");");
        }
        for (int i = 0; i < exports.Count; i++)
        {
            ExportedMember export = exports[i];
            foreach (ExportHeading heading in export.Headings)
            {
                switch (heading.Kind)
                {
                    case ExportHeading.Category:
                        text.Append(body).Append(Registrar).Append(".AddPropertyCategory(s_godotClassInfo, ").Append(Literal(heading.Name)).AppendLine(");");
                        break;
                    case ExportHeading.Group:
                        text.Append(body).Append(Registrar).Append(".AddPropertyGroup(s_godotClassInfo, ").Append(Literal(heading.Name)).Append(", ").Append(Literal(heading.Prefix)).AppendLine(");");
                        break;
                    default:
                        text.Append(body).Append(Registrar).Append(".AddPropertySubgroup(s_godotClassInfo, ").Append(Literal(heading.Name)).Append(", ").Append(Literal(heading.Prefix)).AppendLine(");");
                        break;
                }
            }
            text.Append(body).Append("// ").Append(export.Marshal.TypeName).Append(' ').AppendLine(export.Name);
            text.Append(body).Append(Registrar).Append(".AddProperty(s_godotClassInfo, ").Append(export.Shape.Expression(export.GodotName)).Append(", ")
                .Append(Literal(export.Getter)).Append(", ").Append(Literal(export.Setter)).Append(", ")
                .Append(i * 2).Append(", ").Append(export.HasSetter ? i * 2 + 1 : -1).AppendLine(");");
        }
        for (int i = 0; i < methods.Count; i++)
        {
            ExportedMethod method = methods[i];
            var arguments = new StringBuilder();
            var defaults = new StringBuilder();
            foreach (MethodArgument argument in method.Arguments)
            {
                arguments.Append(arguments.Length > 0 ? ", " : "").Append(argument.Shape.Expression(argument.GodotName));
                if (argument.Default != null)
                {
                    defaults.Append(defaults.Length > 0 ? ", " : "").Append(argument.Default);
                }
            }
            text.Append(body).Append(Registrar).Append(".AddMethod(s_godotClassInfo, ").Append(Literal(method.GodotName)).Append(", ")
                .Append(exports.Count * 2 + i).Append(", ").Append(method.IsStatic ? "true" : "false").Append(", ")
                .Append(method.Returns != null ? "true" : "false").Append(", ")
                .Append(method.ReturnShape != null ? method.ReturnShape.Expression("") : "default").Append(", ")
                .Append(arguments.Length > 0 ? "new global::Godot.NativeInterop.ValueInfo[] { " + arguments + " }" : "global::System.Array.Empty<global::Godot.NativeInterop.ValueInfo>()").Append(", ")
                .Append(defaults.Length > 0 ? "new global::Godot.Variant[] { " + defaults + " }" : "global::System.Array.Empty<global::Godot.Variant>()").AppendLine(");");
            if (method.IsRpc)
            {
                text.Append(body).Append(Registrar).Append(".AddRpc(s_godotClassInfo, ").Append(Literal(method.GodotName)).Append(", ")
                    .Append(method.RpcMode).Append(", ").Append(method.RpcCallLocal ? "true" : "false").Append(", ")
                    .Append(method.RpcTransferMode).Append(", ").Append(method.RpcChannel).AppendLine(");");
            }
        }
        foreach (ExportedConstant constant in constants)
        {
            text.Append(body).Append(Registrar).Append(".AddConstant(s_godotClassInfo, ").Append(Literal(constant.EnumName)).Append(", ")
                .Append(Literal(constant.Name)).Append(", ").Append(constant.Value).Append("L, ").Append(constant.IsBitfield ? "true" : "false").AppendLine(");");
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

        if (exports.Count + methods.Count > 0)
        {
            text.AppendLine();
            text.Append(member).AppendLine("// Godot gets or sets an exported member, or calls an exported method. The values are at the given addresses.");
            text.Append(member).Append("private static unsafe void GodotCallMethod(").Append(ObjectType).AppendLine(" instance, int index, void** arguments, void* result)");
            text.Append(member).AppendLine("{");
            text.Append(body).Append(type.Name).Append(" self = (").Append(type.Name).AppendLine(")instance;");
            text.Append(body).AppendLine("switch (index)");
            text.Append(body).AppendLine("{");
            for (int i = 0; i < exports.Count; i++)
            {
                ExportedMember export = exports[i];
                text.Append(caseIndent).Append("case ").Append(i * 2).Append(": // ").AppendLine(export.Getter);
                text.Append(statement).AppendLine(export.Marshal.Write("result", "self." + export.Name));
                text.Append(statement).AppendLine("break;");
                if (!export.HasSetter)
                {
                    continue;
                }
                text.Append(caseIndent).Append("case ").Append(i * 2 + 1).Append(": // ").AppendLine(export.Setter);
                text.Append(statement).Append("self.").Append(export.Name).Append(" = ").Append(export.Marshal.Read("arguments[0]")).AppendLine(";");
                text.Append(statement).AppendLine("break;");
            }
            for (int i = 0; i < methods.Count; i++)
            {
                ExportedMethod method = methods[i];
                var call = new StringBuilder();
                call.Append(method.Owner).Append(".@").Append(method.Name).Append('(');
                for (int p = 0; p < method.Arguments.Count; p++)
                {
                    call.Append(p > 0 ? ", " : "").Append(method.Arguments[p].Marshal.Read("arguments[" + p + "]"));
                }
                call.Append(')');
                text.Append(caseIndent).Append("case ").Append(exports.Count * 2 + i).Append(": // ").AppendLine(method.GodotName);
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

        WriteNames(text, type, member, body, "MethodName", "methods this class gives to Godot, for Call and Callable", methods.Select(static m => (m.Name, m.GodotName)));
        WriteNames(text, type, member, body, "PropertyName", "exported properties of this class, for Get and Set", exports.Select(static e => (e.Name, e.GodotName)));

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

    // The methods of GodotObject a class overrides to take part in Godot's own handling of an
    // object, and what RegisterClass is told for each (ClassRegistrar.ClassHas...).
    private static readonly (string Name, int Flag)[] s_protocol =
    {
        ("_Notification", 2), ("_Set", 4), ("_Get", 8), ("_GetPropertyList", 16), ("_PropertyCanRevert", 32),
        ("_PropertyGetRevert", 64), ("_ValidateProperty", 128), ("_ToString", 256),
    };

    private const int PropertyListFlag = 16;

    /// <summary>What RegisterClass is told about the class: [Tool], and which of the methods above it overrides.</summary>
    private static int ClassFlags(INamedTypeSymbol type, bool isTool)
    {
        int flags = (isTool ? 1 : 0) | ProtocolOverrides(type);
        // Godot asks only the class of the object itself for these, so a class below the one
        // that overrides has to answer too: every class says what it or a base class overrides.
        // For the property list Godot asks every registered class in turn, so there only the
        // first registered class that has an override answers (with the list of the object, by
        // a virtual call): otherwise the list would be there once for each class.
        if ((flags & PropertyListFlag) != 0)
        {
            for (INamedTypeSymbol? ancestor = type.BaseType; ancestor != null && !TypeMarshal.IsInBindings(ancestor); ancestor = ancestor.BaseType)
            {
                if (IsRegistered(ancestor))
                {
                    if ((ProtocolOverrides(ancestor) & PropertyListFlag) != 0)
                    {
                        flags &= ~PropertyListFlag;
                    }
                    break;
                }
            }
        }
        return flags;
    }

    /// <summary>The methods of <see cref="s_protocol"/> that the class or one of its C# base classes overrides, as flags.</summary>
    private static int ProtocolOverrides(INamedTypeSymbol type)
    {
        int flags = 0;
        for (INamedTypeSymbol? current = type; current != null && !TypeMarshal.IsInBindings(current); current = current.BaseType)
        {
            foreach (ISymbol member in current.GetMembers())
            {
                if (member is not IMethodSymbol { IsOverride: true } method)
                {
                    continue;
                }
                IMethodSymbol root = method;
                while (root.OverriddenMethod != null)
                {
                    root = root.OverriddenMethod;
                }
                if (root.ContainingType.Name != "GodotObject" || !TypeMarshal.IsInBindings(root.ContainingType))
                {
                    continue;
                }
                foreach ((string name, int flag) in s_protocol)
                {
                    if (root.Name == name)
                    {
                        flags |= flag;
                    }
                }
            }
        }
        return flags;
    }

    /// <summary>The path given with [Icon("res://...")], or "".</summary>
    private static string IconPath(INamedTypeSymbol type)
    {
        AttributeData? icon = FindAttribute(type, "Godot.IconAttribute");
        return icon != null && icon.ConstructorArguments.Length > 0 && icon.ConstructorArguments[0].Value is string path ? path : "";
    }

    /// <summary>A nested class with the names inside Godot of members of the class, on top of that of the base class.</summary>
    private static void WriteNames(StringBuilder text, INamedTypeSymbol type, string member, string body, string className, string what, IEnumerable<(string Name, string GodotName)> names)
    {
        if (type.GetTypeMembers(className).Length > 0 || type.GetMembers(className).Length > 0)
        {
            // The class has a member of that name of its own.
            return;
        }
        string baseType = type.BaseType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var seen = new HashSet<string>();
        text.AppendLine();
        text.Append(member).Append("/// <summary>The names inside Godot of the ").Append(what).AppendLine(".</summary>");
        text.Append(member).Append("public new class ").Append(className).Append(" : ").Append(baseType).Append('.').AppendLine(className);
        text.Append(member).AppendLine("{");
        foreach ((string name, string godotName) in names)
        {
            if (seen.Add(name))
            {
                text.Append(body).Append("public static readonly global::Godot.StringName @").Append(name).Append(" = ").Append(Literal(godotName)).AppendLine(";");
            }
        }
        text.Append(member).AppendLine("}");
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

    private sealed class ExportedMethod
    {
        public ExportedMethod(string name, string godotName, bool isStatic)
        {
            Name = name;
            GodotName = godotName;
            IsStatic = isStatic;
        }

        public string Name { get; }
        public string GodotName { get; }
        public bool IsStatic { get; }
        /// <summary>What the call goes through: "self", or the class of a static method.</summary>
        public string Owner { get; set; } = "self";
        public List<MethodArgument> Arguments { get; } = new List<MethodArgument>();
        public TypeMarshal? Returns { get; set; }
        public ValueShape? ReturnShape { get; set; }
        public bool IsRpc { get; set; }
        public long RpcMode { get; set; }
        public bool RpcCallLocal { get; set; }
        public long RpcTransferMode { get; set; }
        public long RpcChannel { get; set; }
        /// <summary>The text of the doc comment, for the editor's help.</summary>
        public string Doc { get; set; } = "";
    }

    private sealed class MethodArgument
    {
        public MethodArgument(string godotName, TypeMarshal marshal, ValueShape shape)
        {
            GodotName = godotName;
            Marshal = marshal;
            Shape = shape;
        }

        public string GodotName { get; }
        public TypeMarshal Marshal { get; }
        public ValueShape Shape { get; }
        /// <summary>The C# expression of the default value as a Variant, or null for an argument that must be given.</summary>
        public string? Default { get; set; }
    }

    private sealed class ExportedConstant
    {
        public ExportedConstant(string enumName, string name, long value, bool isBitfield)
        {
            EnumName = enumName;
            Name = name;
            Value = value;
            IsBitfield = isBitfield;
        }

        /// <summary>The enum of the class the constant is a value of, or "" for a constant on its own.</summary>
        public string EnumName { get; }
        public string Name { get; }
        public long Value { get; }
        public bool IsBitfield { get; }
        /// <summary>The text of the doc comment, for the editor's help.</summary>
        public string Doc { get; set; } = "";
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
        /// <summary>The text of the doc comment, for the editor's help.</summary>
        public string Doc { get; set; } = "";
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
        public ExportedMember(string name, string godotName, TypeMarshal marshal, ValueShape shape, bool hasSetter)
        {
            Name = name;
            GodotName = godotName;
            Marshal = marshal;
            Shape = shape;
            HasSetter = hasSetter;
        }

        public string Name { get; }
        public string GodotName { get; }
        /// <summary>The names of the accessor methods inside Godot.</summary>
        public string Getter { get; set; } = "";
        public string Setter { get; set; } = "";
        public TypeMarshal Marshal { get; }
        /// <summary>The type, hint and usage Godot is told.</summary>
        public ValueShape Shape { get; }
        public bool HasSetter { get; }
        /// <summary>The categories, groups and subgroups that start at this member.</summary>
        public List<ExportHeading> Headings { get; } = new List<ExportHeading>();
        /// <summary>The text of the doc comment, for the editor's help.</summary>
        public string Doc { get; set; } = "";
    }

    private sealed class ExportHeading
    {
        public const int Category = 0;
        public const int Group = 1;
        public const int Subgroup = 2;

        public ExportHeading(int kind, string name, string prefix)
        {
            Kind = kind;
            Name = name;
            Prefix = prefix;
        }

        public int Kind { get; }
        public string Name { get; }
        public string Prefix { get; }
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
        public ClassResult(string fullName, string name, Location? location, string? source, string? registerCall, int depth, List<DiagnosticInfo> diagnostics)
        {
            FullName = fullName;
            Name = name;
            Location = location;
            Source = source;
            RegisterCall = registerCall;
            Depth = depth;
            Diagnostics = diagnostics;
        }

        public string FullName { get; }
        /// <summary>The name without the namespace: the name inside Godot.</summary>
        public string Name { get; }
        public Location? Location { get; }
        public string? Source { get; }
        public string? RegisterCall { get; set; }
        /// <summary>True for a class that is registered only in the editor.</summary>
        public bool IsEditor { get; set; }
        /// <summary>True for a class the editor gets as a plugin.</summary>
        public bool IsPlugin { get; set; }
        /// <summary>The class reference made from the doc comments, as Godot's XML, or null.</summary>
        public string? Documentation { get; set; }
        public int Depth { get; }
        public List<DiagnosticInfo> Diagnostics { get; }
        /// <summary>The files the class is declared in.</summary>
        public List<string> Files { get; } = new List<string>();

        public bool Equals(ClassResult? other)
        {
            if (other is not null && !Files.SequenceEqual(other.Files))
            {
                return false;
            }
            if (other is null || FullName != other.FullName || Source != other.Source || RegisterCall != other.RegisterCall || Depth != other.Depth || IsEditor != other.IsEditor || IsPlugin != other.IsPlugin || Documentation != other.Documentation || Diagnostics.Count != other.Diagnostics.Count)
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
