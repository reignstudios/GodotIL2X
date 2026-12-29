using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace Godot.NativeInterop;

/// <summary>
/// Start and end of the C# side. The generated entry method of the game
/// (<c>godot_il2x_init</c>) calls <see cref="Init"/>; Godot then calls back for
/// each initialization level.
/// </summary>
public static unsafe class ExtensionMain
{
    // GDExtensionInitializationLevel
    private const int LevelCore = 0;
    private const int LevelScene = 2;
    /// <summary>The level of the editor's own classes. Godot reaches it only in the editor.</summary>
    private const int LevelEditor = 3;

    private static int s_mainThreadId;
    private static bool s_initialized;
    private static Action? s_registerGameClasses;
    private static Action? s_registerEditorClasses;
    private static GDExtensionMainLoopCallbacks* s_mainLoopCallbacks;

    /// <summary>
    /// True on the thread Godot initialized the extension on, which is Godot's
    /// main thread. The runtime's own idea of a main thread is not used: under
    /// IL2X that is a different thread.
    /// </summary>
    public static bool IsMainThread => s_initialized && System.Environment.CurrentManagedThreadId == s_mainThreadId;

    /// <summary>
    /// The body of <c>godot_il2x_init</c>. The three pointers are the arguments of
    /// a GDExtension initialization function; <paramref name="registerGameClasses"/>
    /// is generated code that registers the game's node classes, base classes first.
    /// Returns 1 on success, 0 on failure.
    /// </summary>
    public static byte Init(void* getProcAddress, void* library, void* initialization, Action registerGameClasses, Action registerEditorClasses)
    {
        try
        {
            Native.Load(getProcAddress, library);
        }
        catch (Exception)
        {
            // Godot's error output is not reachable yet. The native library reports the failure.
            return 0;
        }
        try
        {
            s_mainThreadId = System.Environment.CurrentManagedThreadId;
            s_registerGameClasses = registerGameClasses;
            s_registerEditorClasses = registerEditorClasses;
            s_initialized = true;
            Marshalling.Init();
            PackedArrays.Init();
            CustomCallables.Init();

            var init = (GDExtensionInitialization*)initialization;
            init->MinimumInitializationLevel = LevelScene;
            init->Userdata = null;
            init->Initialize = &Initialize;
            init->Deinitialize = &Deinitialize;

            // Godot keeps the address, so the struct must outlive this call.
            s_mainLoopCallbacks = (GDExtensionMainLoopCallbacks*)NativeMemory.AllocZeroed((nuint)sizeof(GDExtensionMainLoopCallbacks));
            s_mainLoopCallbacks->FrameFunc = &Frame;
            Native.RegisterMainLoopCallbacks(library, s_mainLoopCallbacks);
            return 1;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "godot_il2x_init");
            return 0;
        }
    }

    /// <summary>
    /// The body of the game's <c>Main</c>. It runs no game code.
    ///
    /// Under IL2X the game is a program built as a library, and Godot may call into
    /// it only while its <c>Main</c> runs. The native library starts <c>Main</c> on a
    /// thread of its own and passes the address of a function as the first argument,
    /// as decimal text. <c>Main</c> calls that function to say that it runs, and then
    /// waits until the native library asks the program to end.
    ///
    /// With no argument it returns at once. .NET never calls it: the game's assembly
    /// is loaded as a library there.
    /// </summary>
    public static int ProgramMain(string[] arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            return 0;
        }
        var ready = (delegate* unmanaged[Cdecl]<void>)(nint)ulong.Parse(arguments[0], CultureInfo.InvariantCulture);
        ready();
        while (!System.Environment.HasShutdownStarted)
        {
            System.Threading.Thread.Sleep(10);
        }
        return 0;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Initialize(void* userdata, int level)
    {
        try
        {
            if (level == LevelScene)
            {
                ReleaseQueue.Open();
                GodotSynchronizationContext.Install();
                ClassRegistrar.Init();
                ValueTypes.Check();
                EngineClasses.Register();
                s_registerGameClasses!();
            }
            else if (level == LevelEditor)
            {
                // Only in the editor: its classes, and the C# classes that derive from them.
                EngineClasses.RegisterEditor();
                ClassRegistrar.BeginEditorClasses();
                s_registerEditorClasses!();
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the registration of the C# classes");
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Deinitialize(void* userdata, int level)
    {
        try
        {
            if (level == LevelEditor)
            {
                ClassRegistrar.ShutdownEditor();
            }
            else if (level == LevelScene)
            {
                try
                {
                    // The script language takes itself out of Godot while everything still works.
                    ScriptBridge.Stopping?.Invoke();
                }
                catch (Exception exception)
                {
                    ErrorReporting.Report(exception, "the shutdown of the C# script language");
                }
                ScriptBridge.Stopping = null;
                GodotSynchronizationContext.Uninstall();
                ReleaseQueue.Close();
                NativeVariantOwner.ReleaseAll();
                BuiltinHandles.ReleaseAll();
                StringName.ReleaseShared();
                NodePath.ReleaseShared();
                GodotObject.ReleaseAllTies();
                ClassRegistrar.Shutdown();
            }
            else if (level == LevelCore)
            {
                s_initialized = false;
                // Godot may keep this extension and load its library again (the editor after a
                // build): it must not call the frame function of code that is gone.
                if (s_mainLoopCallbacks != null)
                {
                    s_mainLoopCallbacks->FrameFunc = null;
                    Native.RegisterMainLoopCallbacks(Native.Library, s_mainLoopCallbacks);
                    NativeMemory.Free(s_mainLoopCallbacks);
                    s_mainLoopCallbacks = null;
                }
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the shutdown of the C# classes");
        }
    }

    /// <summary>Once per frame on Godot's main thread, after every node was processed.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Frame()
    {
        try
        {
            ReleaseQueue.Drain();
            GodotSynchronizationContext.ExecutePending();
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the frame callback");
        }
    }
}
