using System;
using Godot.Collections;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// A .cs file as a script of Godot. It stands for the C# class the file is named after,
/// which was compiled into the game's assembly: the script answers what the class has
/// (properties, methods, signals) and makes its instances. Before the class was built
/// the script is "not valid": in the editor a node keeps the values of its properties,
/// and nothing runs.
///
/// This file is part of the addon and is compiled into every game.
/// </summary>
[Tool]
public partial class CSharpScript : ScriptExtension
{
    private string? _source;
    private ClassInfo? _class;
    private bool _reported;
    // Godot's stand-ins for instances in the editor, each with the id of its object.
    private System.Collections.Generic.Dictionary<nint, ulong>? _placeholders;

    /// <summary>The class of the game's assembly this script is, or null: not built yet.</summary>
    public ClassInfo? Class
    {
        get
        {
            if (_class == null)
            {
                string path = ResourcePath;
                if (path.Length > 0)
                {
                    _class = ScriptBridge.FindClass(path);
                }
            }
            return _class;
        }
    }

    /// <summary>Called by the loader: the file it read, and the path of the script in the project.</summary>
    internal void Open(string file, string path)
    {
        _source = FileAccess.FileExists(file) ? FileAccess.GetFileAsString(file) : "";
        _class = ScriptBridge.FindClass(path);
        if (_class == null)
        {
            ReportNotBuilt(path);
        }
    }

    /// <summary>What to tell a person about a script whose class is not in the C# code that runs.</summary>
    public static string NotBuiltMessage(string path)
    {
        return "C# script " + path + ": the class " + CSharpSource.ClassNameOfPath(path) + " is not in the C# code that is loaded. " +
            "Build the C# project, and check that the class is named after the file, is partial and derives from a class of Godot.";
    }

    private void ReportNotBuilt(string path)
    {
        if (_reported)
        {
            return;
        }
        _reported = true;
        if (Engine.IsEditorHint())
        {
            // The editor goes on: a node with this script keeps the values of its properties.
            GD.PushWarning(NotBuiltMessage(path));
        }
        else
        {
            GD.PushError(NotBuiltMessage(path));
        }
    }

    // ---- What the script is ----

    public override ScriptLanguage _GetLanguage() => CSharpLanguage.Instance!;

    public override bool _IsValid() => Class != null;

    public override bool _IsTool() => Class is ClassInfo info && ScriptBridge.IsTool(info);

    public override bool _IsAbstract() => Class is ClassInfo info && ScriptBridge.IsAbstract(info);

    // In the editor only a class with [Tool] runs: another one gets Godot's stand-in.
    public override bool _CanInstantiate()
    {
        return Class is ClassInfo info && !ScriptBridge.IsAbstract(info) && (ScriptBridge.IsTool(info) || !Engine.IsEditorHint());
    }

    public override StringName _GetGlobalName() => new StringName("");

    public override StringName _GetDocClassName() => new StringName("");

    public override Array<Dictionary> _GetDocumentation() => new Array<Dictionary>();

    public override string _GetClassIconPath() => Class is ClassInfo info ? ScriptBridge.IconPath(info) : "";

    /// <summary>The class of the engine an object must be of to take the script.</summary>
    public override StringName _GetInstanceBaseType()
    {
        if (Class is ClassInfo info)
        {
            return new StringName(ScriptBridge.EngineClassName(info));
        }
        // Not built: what the text of the file says, when it names a class Godot knows.
        string? baseName = CSharpSource.BaseOfClass(_GetSourceCode(), CSharpSource.ClassNameOfPath(ResourcePath));
        if (baseName != null)
        {
            string godotName = ScriptBridge.GodotClassName(baseName);
            if (ClassDB.ClassExists(godotName))
            {
                return new StringName(godotName);
            }
        }
        return new StringName("");
    }

    public override Script _GetBaseScript()
    {
        if (Class is ClassInfo info && ScriptBridge.BaseScriptClass(info) is ClassInfo baseClass)
        {
            return (ResourceLoader.Load(ScriptBridge.ScriptPath(baseClass)!, "Script") as Script)!;
        }
        return null!;
    }

    public override bool _InheritsScript(Script script)
    {
        return script is CSharpScript other && Class is ClassInfo mine && other.Class is ClassInfo theirs && ScriptBridge.Inherits(mine, theirs);
    }

    // ---- The text ----

    public override bool _HasSourceCode() => true;

    public override string _GetSourceCode()
    {
        if (_source == null)
        {
            string path = ResourcePath;
            _source = path.Length > 0 && FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : "";
        }
        return _source;
    }

    public override void _SetSourceCode(string code)
    {
        _source = code;
    }

    // The file can be read again without asking: nothing of the script depends on its text.
    public override bool _EditorCanReloadFromFile() => true;

    /// <summary>A changed text changes nothing until it is built; the editor's stand-ins are brought up to date.</summary>
    public override Error _Reload(bool keepState)
    {
        _UpdateExports();
        return Error.Ok;
    }

    // ---- Instances ----

    public override unsafe void* _InstanceCreate(GodotObject forObject)
    {
        ClassInfo? info = Class;
        if (info == null || CSharpLanguage.Instance == null)
        {
            GD.PushError(NotBuiltMessage(ResourcePath));
            return null;
        }
        try
        {
            return ScriptBridge.CreateInstance(info, this, CSharpLanguage.Instance, forObject);
        }
        catch (Exception exception)
        {
            GD.PushError("C# script " + ResourcePath + ": " + exception.Message);
            return null;
        }
    }

    public override unsafe void* _PlaceholderInstanceCreate(GodotObject forObject)
    {
        if (CSharpLanguage.Instance == null)
        {
            return null;
        }
        ulong id = forObject.GetInstanceId();
        void* placeholder = ScriptBridge.CreatePlaceholder(CSharpLanguage.Instance, this, forObject);
        if (placeholder == null)
        {
            return null;
        }
        _placeholders ??= new System.Collections.Generic.Dictionary<nint, ulong>();
        _placeholders[(nint)placeholder] = id;
        UpdatePlaceholder(placeholder);
        return placeholder;
    }

    public override unsafe void _PlaceholderErased(void* placeholder)
    {
        _placeholders?.Remove((nint)placeholder);
        ScriptBridge.ForgetPlaceholder(placeholder);
    }

    /// <summary>
    /// The editor loaded the C# code again, and <paramref name="owner"/> has this script with a
    /// stand-in of before. It gets an instance of the code that is loaded now, and the values
    /// that still fit: those whose property is still there with the same type. A value that
    /// was the default value follows the new default value.
    /// </summary>
    internal void Reattach(GodotObject owner)
    {
        ulong id = owner.GetInstanceId();
        var names = new System.Collections.Generic.List<StringName>();
        var values = new System.Collections.Generic.List<Variant>();
        ClassInfo? info = Class;
        if (info != null)
        {
            string[] properties = ScriptBridge.PropertyNames(info);
            int[] types = ScriptBridge.PropertyTypes(info);
            for (int i = 0; i < properties.Length; i++)
            {
                var name = new StringName(properties[i]);
                // What the stand-in kept under this name, or the default value of the class.
                Variant value = owner.Get(name);
                if (types[i] == 0 || types[i] == (int)value.VariantType)
                {
                    names.Add(name);
                    values.Add(value);
                }
            }
        }
        else
        {
            // Not built (any more): everything the stand-in has is kept.
            foreach (Dictionary property in owner.GetPropertyList())
            {
                if ((property["usage"].AsInt64() & 4096) != 0)
                {
                    StringName name = property["name"].AsStringName()!;
                    names.Add(name);
                    values.Add(owner.Get(name));
                }
            }
        }
        // Godot deletes the stand-in and asks this script for an instance, as when a script is attached.
        owner.SetScript(default);
        GodotObject? now = InstanceFromId(id);
        if (now == null)
        {
            return;
        }
        now.SetScript(this);
        // A script that runs took the place of the C# object the node had.
        now = InstanceFromId(id);
        if (now == null)
        {
            return;
        }
        for (int i = 0; i < names.Count; i++)
        {
            now.Set(names[i], values[i]);
        }
    }

    /// <summary>A script that is not built keeps every value a scene gives it, so that saving the scene loses nothing.</summary>
    public override bool _IsPlaceholderFallbackEnabled() => Class == null;

    public override unsafe void _UpdateExports()
    {
        if (_placeholders == null)
        {
            return;
        }
        foreach (System.Collections.Generic.KeyValuePair<nint, ulong> pair in _placeholders)
        {
            UpdatePlaceholder((void*)pair.Key);
        }
    }

    private unsafe void UpdatePlaceholder(void* placeholder)
    {
        using var values = new Dictionary();
        ClassInfo? info = Class;
        if (info == null)
        {
            using var none = new Godot.Collections.Array();
            ScriptBridge.UpdatePlaceholder(placeholder, none, values);
            return;
        }
        using Godot.Collections.Array properties = ScriptBridge.PropertyList(info);
        var className = new StringName(info.Name);
        string[] names = ScriptBridge.PropertyNames(info);
        for (int i = 0; i < names.Length; i++)
        {
            var name = new StringName(names[i]);
            values[name] = ClassDB.ClassGetPropertyDefaultValue(className, name);
        }
        ScriptBridge.UpdatePlaceholder(placeholder, properties, values);
    }

    // ---- What the class gives to Godot ----

    public override bool _HasMethod(StringName method) => Class is ClassInfo info && ScriptBridge.HasMethod(info, method);

    public override bool _HasStaticMethod(StringName method) => Class is ClassInfo info && ScriptBridge.IsStaticMethod(info, method);

    public override Variant _GetScriptMethodArgumentCount(StringName method)
    {
        int count = Class is ClassInfo info ? ScriptBridge.MethodArgumentCount(info, method) : -1;
        return count < 0 ? default(Variant) : (Variant)count;
    }

    public override Dictionary _GetMethodInfo(StringName method)
    {
        return Class is ClassInfo info ? ScriptBridge.MethodInfo(info, method) : new Dictionary();
    }

    public override Array<Dictionary> _GetScriptMethodList()
    {
        return Class is ClassInfo info ? new Array<Dictionary>(ScriptBridge.MethodList(info)) : new Array<Dictionary>();
    }

    public override Array<Dictionary> _GetScriptPropertyList()
    {
        return Class is ClassInfo info ? new Array<Dictionary>(ScriptBridge.PropertyList(info)) : new Array<Dictionary>();
    }

    public override bool _HasScriptSignal(StringName signal) => Class is ClassInfo info && ScriptBridge.HasSignal(info, signal);

    public override Array<Dictionary> _GetScriptSignalList()
    {
        return Class is ClassInfo info ? new Array<Dictionary>(ScriptBridge.SignalList(info)) : new Array<Dictionary>();
    }

    public override bool _HasPropertyDefaultValue(StringName property) => Class is ClassInfo info && ScriptBridge.HasProperty(info, property);

    public override Variant _GetPropertyDefaultValue(StringName property)
    {
        return Class is ClassInfo info ? ClassDB.ClassGetPropertyDefaultValue(new StringName(info.Name), property) : default;
    }

    public override Dictionary _GetConstants() => Class is ClassInfo info ? ScriptBridge.Constants(info) : new Dictionary();

    public override Array<StringName> _GetMembers()
    {
        var members = new Array<StringName>();
        if (Class is ClassInfo info)
        {
            string[] names = ScriptBridge.PropertyNames(info);
            for (int i = 0; i < names.Length; i++)
            {
                members.Add(new StringName(names[i]));
            }
        }
        return members;
    }

    public override int _GetMemberLine(StringName member) => -1;

    /// <summary>The methods with [Rpc], as Godot wants them of a script: a dictionary by name.</summary>
    public override Variant _GetRpcConfig()
    {
        return Class is ClassInfo info ? ScriptBridge.RpcConfig(info) : new Dictionary();
    }
}
