using System;

namespace Godot;

/// <summary>
/// Loads a .cs file as a script. Only a file that is a script is a resource to Godot (see
/// <see cref="CSharpSource.IsScriptFile"/>); every other .cs file stays a plain file, which
/// the editor's file list shows without a type.
/// </summary>
[Tool]
public partial class CSharpScriptLoader : ResourceFormatLoader
{
    public CSharpScriptLoader()
    {
        CSharpLanguage.Found(this);
    }

    public override string[] _GetRecognizedExtensions() => new[] { "cs" };

    public override bool _RecognizePath(string path, StringName type) => CSharpSource.IsScriptFile(path);

    public override bool _HandlesType(StringName type)
    {
        string name = type.ToString();
        return name == "Script" || name == CSharpLanguage.ScriptType;
    }

    public override string _GetResourceType(string path) => CSharpSource.IsScriptFile(path) ? CSharpLanguage.ScriptType : "";

    public override string[] _GetDependencies(string path, bool addTypes) => System.Array.Empty<string>();

    /// <summary><paramref name="path"/> is the file to read; <paramref name="originalPath"/> is the script's path in the project.</summary>
    public override Variant _Load(string path, string originalPath, bool useSubThreads, int cacheMode)
    {
        var script = new CSharpScript();
        script.Open(path, originalPath.Length > 0 ? originalPath : path);
        return script;
    }
}

/// <summary>Writes the text of a C# script into its file: a new script, or one changed in Godot's own editor.</summary>
[Tool]
public partial class CSharpScriptSaver : ResourceFormatSaver
{
    public CSharpScriptSaver()
    {
        CSharpLanguage.Found(this);
    }

    public override bool _Recognize(Resource resource) => resource is CSharpScript;

    public override string[] _GetRecognizedExtensions(Resource resource)
    {
        return resource is CSharpScript ? new[] { "cs" } : System.Array.Empty<string>();
    }

    public override Error _Save(Resource resource, string path, uint flags)
    {
        if (resource is not CSharpScript script)
        {
            return Error.InvalidParameter;
        }
        using FileAccess? file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            return FileAccess.GetOpenError();
        }
        file.StoreString(script._GetSourceCode());
        file.Close();
        return Error.Ok;
    }
}
