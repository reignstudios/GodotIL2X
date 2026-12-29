using System;

namespace Godot;

/// <summary>
/// Keeps the text of the C# files out of an exported game. Godot's export takes every file
/// of a kind it knows, and it knows .cs files since C# is a script language. A game needs
/// none of the text: the classes are in the game's assembly or library. For a script the
/// path has to stay, because scenes and resources name it, so an empty file goes into the
/// pack in its place; a .cs file that is no script is left out altogether.
///
/// <see cref="CSharpBuildPlugin"/> gives it to the editor.
/// </summary>
[Tool]
public partial class CSharpExportPlugin : EditorExportPlugin
{
    public override string _GetName() => "GodotIL2X";

    public override void _ExportFile(string path, string type, string[] features)
    {
        if (!path.EndsWith(".cs", StringComparison.Ordinal))
        {
            return;
        }
        if (CSharpSource.IsScriptFile(path))
        {
            ReadOnlySpan<byte> empty = stackalloc byte[] { (byte)'\n' };
            AddFile(path, empty, false);
        }
        Skip();
    }
}
