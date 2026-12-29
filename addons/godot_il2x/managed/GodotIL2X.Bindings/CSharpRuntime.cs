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

    /// <summary>
    /// How many times the C# code was loaded into this process: 1 in a game. Godot's editor
    /// loads the C# code again after each build it takes, and counts up.
    /// </summary>
    public static unsafe long LoadCount
    {
        get
        {
            void** services = Native.ReloadServices;
            return services == null ? 1 : (long)(nint)services[0];
        }
    }

    /// <summary>
    /// How many earlier loads of the C# code are still in memory, after a collection: 0 in a
    /// game, and in the editor 0 when everything of the code before the last build was let go.
    /// A number that grows with every build means that something holds old code: a thread
    /// that still runs it, or one of its objects that something of .NET itself refers to.
    /// </summary>
    public static unsafe int EarlierLoadsInMemory
    {
        get
        {
            void** services = Native.ReloadServices;
            return services == null ? 0 : ((delegate* unmanaged[Cdecl]<int>)services[9])();
        }
    }
}
