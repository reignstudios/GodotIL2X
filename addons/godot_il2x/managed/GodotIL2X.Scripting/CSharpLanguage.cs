using System;
using Godot.Collections;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// C# as a script language of Godot: what puts "C#" into the Language list of the
/// "Attach Node Script" window and lets a .cs file be attached to a node.
///
/// Nothing is compiled while Godot runs. A script is a C# class of the game's assembly: the
/// class a file is named after (<c>Enemy.cs</c>, class <c>Enemy</c>). The same class stays a
/// class of Godot that "Create New Node" offers.
///
/// This file is part of the addon and is compiled into every game.
/// </summary>
[Tool]
public partial class CSharpLanguage : ScriptLanguageExtension
{
    /// <summary>The name of the script class inside Godot, and of its icon in the editor.</summary>
    public const string ScriptType = "CSharpScript";

    // On Godot's Engine object while the language is registered: the editor keeps the
    // language, the loader and the saver through a load of new C# code.
    private const string RegisteredMark = "godot_il2x_csharp_language";
    // On the language object through such a load: the ids of the objects that have a C# script.
    private const string ReloadOwners = "godot_il2x_script_owners";

    private static CSharpLanguage? s_instance;
    private static CSharpScriptLoader? s_loader;
    private static CSharpScriptSaver? s_saver;
    private static bool s_finished;

    /// <summary>The one language object, or null when Godot did not take it.</summary>
    public static CSharpLanguage? Instance => s_instance;

    internal static void Found(CSharpScriptLoader loader) => s_loader ??= loader;

    internal static void Found(CSharpScriptSaver saver) => s_saver ??= saver;

    public CSharpLanguage()
    {
        // There is one: the one Start makes, or after the editor loaded the C# code again,
        // the C# object that is made for the language object Godot kept.
        s_instance ??= this;
    }

    /// <summary>Called by the entry code of the game, after its classes were registered.</summary>
    public static void Start()
    {
        ScriptBridge.Stopping = Stop;
        if (ScriptBridge.CanReload && Engine.Singleton.HasMeta(RegisteredMark))
        {
            // The editor loaded the C# code again. Godot still has the language, the loader and
            // the saver, and makes their C# objects anew; then the language hears of it (see _Notification).
            return;
        }
        var language = new CSharpLanguage();
        Error error = Engine.RegisterScriptLanguage(language);
        if (error != Error.Ok)
        {
            s_instance = null;
            language.Free();
            GD.PushError("GodotIL2X: Godot did not take C# as a script language (" + error + "). Is this the .NET build of Godot? It has its own C#, and GodotIL2X is for the standard build. The C# classes work; .cs files cannot be attached as scripts.");
            return;
        }
        ResourceLoader.AddResourceFormatLoader(new CSharpScriptLoader());
        ResourceSaver.AddResourceFormatSaver(new CSharpScriptSaver());
        if (ScriptBridge.CanReload)
        {
            Engine.Singleton.SetMeta(RegisteredMark, true);
        }
    }

    private static void Stop()
    {
        if (s_instance == null)
        {
            return;
        }
        if (ScriptBridge.CanReload && !s_finished)
        {
            // Godot goes on (it has not told its languages that the program ends): the editor
            // loads the C# code again. Everything stays registered, and no object keeps an
            // instance made of the code that goes.
            long[] owners = ScriptBridge.DetachForReload();
            s_instance.SetMeta(ReloadOwners, owners);
            return;
        }
        if (Engine.Singleton.HasMeta(RegisteredMark))
        {
            Engine.Singleton.RemoveMeta(RegisteredMark);
        }
        if (s_loader != null)
        {
            ResourceLoader.RemoveResourceFormatLoader(s_loader);
        }
        if (s_saver != null)
        {
            ResourceSaver.RemoveResourceFormatSaver(s_saver);
        }
        s_loader = null;
        s_saver = null;
        Engine.UnregisterScriptLanguage(s_instance);
        s_instance.Free();
        s_instance = null;
    }

    public override void _Notification(int what)
    {
        if (what == (int)NotificationExtensionReloaded)
        {
            ScriptsAfterReload();
        }
    }

    /// <summary>
    /// The editor loaded the C# code again, and every class is back. The objects that had a C# script
    /// get an instance of the new code: one that runs for a class with [Tool], Godot's stand-in
    /// otherwise, with the values that still fit.
    /// </summary>
    private void ScriptsAfterReload()
    {
        if (!HasMeta(ReloadOwners))
        {
            return;
        }
        long[] owners = GetMeta(ReloadOwners).AsInt64Array();
        RemoveMeta(ReloadOwners);
        for (int i = 0; i < owners.Length; i++)
        {
            try
            {
                GodotObject? owner = InstanceFromId((ulong)owners[i]);
                if (owner != null && owner.GetScript().AsGodotObject() is CSharpScript script)
                {
                    script.Reattach(owner);
                }
            }
            catch (Exception exception)
            {
                GD.PushError("C# script: an object did not get its script back after the C# code was loaded again: " + exception.Message);
            }
        }
    }

    /// <summary>True once Godot has told its script languages that the program ends.</summary>
    public static bool Finished => s_finished;

    // ---- What the language is ----

    public override string _GetName() => "C#";

    public override string _GetType() => ScriptType;

    public override string _GetExtension() => "cs";

    public override string[] _GetRecognizedExtensions() => new[] { "cs" };

    public override void _Init()
    {
    }

    public override void _Finish()
    {
        s_finished = true;
    }

    public override void _Frame()
    {
    }

    public override void _ThreadEnter()
    {
    }

    public override void _ThreadExit()
    {
    }

    // A C# class is a class of Godot under its own name already, so a script is never
    // a global class as well: the name would be taken twice.
    public override bool _HandlesGlobalClassType(string type) => false;

    public override Dictionary _GetGlobalClassName(string path) => new Dictionary();

    public override bool _HasNamedClasses() => false;

    public override bool _SupportsBuiltinMode() => false;

    public override bool _SupportsDocumentation() => false;

    public override bool _CanInheritFromFile() => false;

    public override GodotObject _CreateScript() => new CSharpScript();

    // ---- New scripts ----

    public override bool _IsUsingTemplates() => true;

    public override ScriptLanguage.ScriptNameCasing _PreferredFileNameCasing() => ScriptLanguage.ScriptNameCasing.PascalCase;

    private const string EmptyTemplate =
        "using Godot;\n" +
        "\n" +
        "public partial class _CLASS_ : _BASE_\n" +
        "{\n" +
        "}\n";

    private const string NodeTemplate =
        "using Godot;\n" +
        "\n" +
        "public partial class _CLASS_ : _BASE_\n" +
        "{\n" +
        "_TS_// Called when the node enters the scene tree for the first time.\n" +
        "_TS_public override void _Ready()\n" +
        "_TS_{\n" +
        "_TS_}\n" +
        "\n" +
        "_TS_// Called every frame. 'delta' is the elapsed time since the previous frame.\n" +
        "_TS_public override void _Process(double delta)\n" +
        "_TS_{\n" +
        "_TS_}\n" +
        "}\n";

    /// <summary>The templates the window offers for a base class: asked once for each class of its chain.</summary>
    public override Array<Dictionary> _GetBuiltInTemplates(StringName @object)
    {
        var templates = new Array<Dictionary>();
        string baseClass = @object.ToString();
        if (baseClass == "Object")
        {
            templates.Add(Template("Object", "Empty", "An empty class.", EmptyTemplate, 0));
        }
        else if (baseClass == "Node")
        {
            templates.Add(Template("Node", "Default", "A class with _Ready and _Process.", NodeTemplate, 0));
        }
        return templates;
    }

    private static Dictionary Template(string inherit, string name, string description, string content, int id)
    {
        var template = new Dictionary();
        template["inherit"] = inherit;
        template["name"] = name;
        template["description"] = description;
        template["content"] = content;
        template["id"] = id;
        template["origin"] = 0L; // built in
        return template;
    }

    /// <summary>The text of a new script: the class is named after the file.</summary>
    public override Script _MakeTemplate(string template, string className, string baseClassName)
    {
        var script = new CSharpScript();
        script._SetSourceCode(MakeSource(template, className, baseClassName));
        return script;
    }

    /// <summary>Fills a template in. <paramref name="baseClassName"/> is a class of Godot, or the path of a script in quotes.</summary>
    public static string MakeSource(string template, string className, string baseClassName)
    {
        string baseName = baseClassName;
        if (baseName.Length > 1 && baseName[0] == '"')
        {
            // A script as the base: the class is named after its file.
            baseName = CSharpSource.ClassNameOfPath(baseName.Substring(1, baseName.Length - 2));
        }
        else
        {
            baseName = ScriptBridge.ManagedClassName(baseName);
        }
        return template.Replace("_BASE_", baseName).Replace("_CLASS_", className).Replace("_TS_", "    ");
    }

    /// <summary>An empty text when a script can have this path, or what is wrong with it.</summary>
    public override string _ValidatePath(string path)
    {
        string name = CSharpSource.ClassNameOfPath(path);
        if (!CSharpSource.IsIdentifier(name))
        {
            return "The file is named after its class: \"" + name + "\" is not a name a C# class can have.";
        }
        if (CSharpSource.IsReservedWord(name))
        {
            return "\"" + name + "\" is a word of C# and cannot be the name of a class.";
        }
        ClassInfo? taken = ScriptBridge.FindClassByName(name);
        if (taken != null && ScriptBridge.ScriptPath(taken) != path)
        {
            string? where = ScriptBridge.ScriptPath(taken);
            return where == null
                ? "\"" + name + "\" is the name of a class already."
                : "\"" + name + "\" is the name of a class already (" + where + ").";
        }
        return "";
    }

    // The window that connects a signal can only choose a method that exists: a new method
    // would have to be written inside the braces of the class.
    public override bool _CanMakeFunction() => false;

    public override string _MakeFunction(string className, string functionName, string[] functionArgs) => "";

    public override int _FindFunction(string function, string code) => -1;

    // ---- The text of a script in Godot's own editor ----

    // Godot's setting "Text Editor > External > Use External Editor" decides where a script opens.
    public override bool _OverridesExternalEditor() => false;

    public override Error _OpenInExternalEditor(Script script, int line, int column) => Error.Unavailable;

    public override string[] _GetReservedWords() => CSharpSource.ReservedWords;

    public override bool _IsControlFlowKeyword(string keyword) => CSharpSource.IsControlFlowWord(keyword);

    public override string[] _GetCommentDelimiters() => new[] { "//", "/* */" };

    public override string[] _GetDocCommentDelimiters() => new[] { "///" };

    public override string[] _GetStringDelimiters() => new[] { "\" \"", "' '", "@\" \"" };

    /// <summary>Godot's editor checks nothing in C#: the build does.</summary>
    public override Dictionary _Validate(string script, string path, bool validateFunctions, bool validateErrors, bool validateWarnings, bool validateSafeLines)
    {
        var result = new Dictionary();
        result["valid"] = true;
        return result;
    }

    public override Dictionary _CompleteCode(string code, string path, GodotObject owner) => new Dictionary();

    public override Dictionary _LookupCode(string code, string symbol, string path, GodotObject owner) => new Dictionary();

    public override string _AutoIndentCode(string code, int fromLine, int toLine) => code;

    public override Array<Dictionary> _GetPublicFunctions() => new Array<Dictionary>();

    public override Dictionary _GetPublicConstants() => new Dictionary();

    public override Array<Dictionary> _GetPublicAnnotations() => new Array<Dictionary>();

    public override void _AddGlobalConstant(StringName name, Variant value)
    {
    }

    public override void _AddNamedGlobalConstant(StringName name, Variant value)
    {
    }

    public override void _RemoveNamedGlobalConstant(StringName name)
    {
    }

    // ---- Changed scripts: a build brings new code, not a changed file ----

    public override void _ReloadAllScripts()
    {
    }

    public override void _ReloadScripts(Godot.Collections.Array scripts, bool softReload)
    {
    }

    public override void _ReloadToolScript(Script script, bool softReload)
    {
    }

    // ---- Godot's debugger and profiler: C# has its own ----

    public override string _DebugGetError() => "";

    public override int _DebugGetStackLevelCount() => 0;

    public override int _DebugGetStackLevelLine(int level) => 0;

    public override string _DebugGetStackLevelFunction(int level) => "";

    public override string _DebugGetStackLevelSource(int level) => "";

    public override Dictionary _DebugGetStackLevelLocals(int level, int maxSubitems, int maxDepth) => new Dictionary();

    public override Dictionary _DebugGetStackLevelMembers(int level, int maxSubitems, int maxDepth) => new Dictionary();

    public override unsafe void* _DebugGetStackLevelInstance(int level) => null;

    public override Dictionary _DebugGetGlobals(int maxSubitems, int maxDepth) => new Dictionary();

    public override string _DebugParseStackLevelExpression(int level, string expression, int maxSubitems, int maxDepth) => "";

    public override Array<Dictionary> _DebugGetCurrentStackInfo() => new Array<Dictionary>();

    public override void _ProfilingStart()
    {
    }

    public override void _ProfilingStop()
    {
    }

    public override void _ProfilingSetSaveNativeCalls(bool enable)
    {
    }

    public override unsafe int _ProfilingGetAccumulatedData(ScriptLanguageExtensionProfilingInfo* infoArray, int infoMax) => 0;

    public override unsafe int _ProfilingGetFrameData(ScriptLanguageExtensionProfilingInfo* infoArray, int infoMax) => 0;
}
