// Written by hand for now; the source generator takes this over.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Godot.NativeInterop;

namespace GodotIL2X;

internal static unsafe class GameEntry
{
    // The game is built as a program only so that this assembly can hold the
    // entry method. .NET never calls Main.
    private static int Main(string[] arguments) => ExtensionMain.ProgramMain(arguments);

    [UnmanagedCallersOnly(EntryPoint = "godot_il2x_init", CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte Init(void* getProcAddress, void* library, void* initialization)
    {
        return ExtensionMain.Init(getProcAddress, library, initialization, RegisterClasses);
    }

    private static void RegisterClasses()
    {
        RotatingBox.GodotRegister();
    }
}
