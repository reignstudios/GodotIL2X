using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GodotIL2X;

// Written by hand for now; the source generator takes this over.
internal static unsafe class GameEntry
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Initialization
    {
        public int MinimumInitializationLevel;
        public void* Userdata;
        public delegate* unmanaged[Cdecl]<void*, int, void> Initialize;
        public delegate* unmanaged[Cdecl]<void*, int, void> Deinitialize;
    }

    private const int LevelScene = 2;

    // Never called under .NET.
    private static int Main() => 0;

    [UnmanagedCallersOnly(EntryPoint = "godot_il2x_init", CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte Init(void* getProcAddress, void* library, void* initialization)
    {
        try
        {
            var init = (Initialization*)initialization;
            init->MinimumInitializationLevel = LevelScene;
            init->Userdata = null;
            init->Initialize = &Initialize;
            init->Deinitialize = &Deinitialize;
            Console.WriteLine($"GodotIL2X: godot_il2x_init runs in C# on .NET {Environment.Version}");
            return 1;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Initialize(void* userdata, int level)
    {
        try
        {
            Console.WriteLine($"GodotIL2X: C# initialize, level {level}");
        }
        catch (Exception)
        {
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Deinitialize(void* userdata, int level)
    {
        try
        {
            Console.WriteLine($"GodotIL2X: C# deinitialize, level {level}");
        }
        catch (Exception)
        {
        }
    }
}
