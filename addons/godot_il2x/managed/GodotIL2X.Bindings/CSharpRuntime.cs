using Godot.NativeInterop;

namespace Godot;

/// <summary>The runtime that runs the C# code of the game.</summary>
public static class CSharpRuntime
{
    private static string? s_name;

    /// <summary>
    /// The name of the runtime, as in the setting <c>runtime</c> of GodotIL2X:
    /// "dotnet" for .NET hosted inside Godot, "il2x" for the game compiled to
    /// native code by IL2X.
    /// </summary>
    public static string Name
    {
        get
        {
            if (s_name == null)
            {
                s_name = Native.RuntimeName() ?? "unknown";
            }
            return s_name;
        }
    }
}
