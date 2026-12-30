using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text;
using System.Threading;

namespace GodotIL2X.Loader;

/// <summary>
/// What the native library calls, through hostfxr, once .NET runs.
///
/// In a game the C# code is loaded once and stays. In the editor it is loaded so that
/// .NET can let go of it: after a build the editor loads the extension again, the
/// native library calls <see cref="LoadGame"/> again, and the code of the last build
/// takes the place of the old one. This assembly is the one part of the C# side that
/// stays in the process through all of that.
/// </summary>
public static unsafe class Entry
{
    /// <summary>The type and method the game's entry point is generated as.</summary>
    private const string GameEntryType = "GodotIL2X.GameEntry";
    private const string GameEntryMethod = "Init";

    // What the C# code finds in the table of services (see LoadGame), by index.
    private const int ServiceGeneration = 0;
    private const int ServiceGateFirst = 1;
    private const int ServiceSetCallables = 8;
    private const int ServiceCountEarlier = 9;
    private const int ServiceCount = 10;

    // The load context of the code that runs now.
    private static GameLoadContext? s_context;
    // The contexts that were let go: gone when their target is.
    private static readonly List<WeakReference> s_earlier = new List<WeakReference>();
    private static void** s_services;

    /// <summary>
    /// Loads the game's assembly and returns the address of its <c>godot_il2x_init</c>.
    /// On failure returns 0 and writes the reason to <paramref name="errorBuffer"/>.
    /// Both strings are UTF-8 and NUL-terminated.
    ///
    /// With <paramref name="reloadable"/> the code is loaded so that it can be let go:
    /// the call first lets go of what an earlier call loaded, and <paramref name="services"/>
    /// gets the table of what the loaded code needs to live with that.
    /// </summary>
    [UnmanagedCallersOnly]
    public static nint LoadGame(byte* assemblyPath, int reloadable, void*** services, byte* errorBuffer, int errorCapacity)
    {
        try
        {
            if (services != null)
            {
                *services = null;
            }
            LetGo();

            string path = Marshal.PtrToStringUTF8((nint)assemblyPath) ?? "";
            var context = new GameLoadContext(path, reloadable != 0);
            Assembly game = context.LoadFromMemory(path);

            Type? type = game.GetType(GameEntryType);
            MethodInfo? method = type?.GetMethod(GameEntryMethod, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (method == null)
            {
                WriteError($"{Path.GetFileName(path)} has no {GameEntryType}.{GameEntryMethod}. It is generated when the project references GodotIL2X.SourceGenerators.", errorBuffer, errorCapacity);
                return 0;
            }
            if (method.GetCustomAttribute<UnmanagedCallersOnlyAttribute>() == null)
            {
                WriteError($"{GameEntryType}.{GameEntryMethod} is not marked [UnmanagedCallersOnly].", errorBuffer, errorCapacity);
                return 0;
            }
            s_context = context;
            CallableGate.NextGeneration();
            if (reloadable != 0 && services != null)
            {
                *services = Services();
            }
            return method.MethodHandle.GetFunctionPointer();
        }
        catch (Exception e)
        {
            WriteError(e.ToString(), errorBuffer, errorCapacity);
            return 0;
        }
    }

    /// <summary>
    /// Lets go of the code an earlier call loaded. .NET frees it when nothing uses it
    /// any more: no thread runs it and nothing outside refers to one of its objects.
    /// </summary>
    private static void LetGo()
    {
        if (s_context == null)
        {
            return;
        }
        CallableGate.Close();
        Unload();
        // The objects of the old code go now and not at some later collection, so that
        // what they hold of Godot is not held longer than the code lived.
        for (int i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    // On its own, so that no local variable of LetGo keeps the context alive.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Unload()
    {
        GameLoadContext context = s_context!;
        s_context = null;
        if (context.IsCollectible)
        {
            s_earlier.Add(new WeakReference(context));
            context.Unload();
        }
    }

    private static void** Services()
    {
        if (s_services == null)
        {
            // Never freed: Godot and the C# code keep addresses of it.
            s_services = (void**)NativeMemory.AllocZeroed(ServiceCount, (nuint)sizeof(void*));
            CallableGate.Write(s_services + ServiceGateFirst);
            s_services[ServiceSetCallables] = (delegate* unmanaged[Cdecl]<void**, void>)&CallableGate.SetCallables;
            s_services[ServiceCountEarlier] = (delegate* unmanaged[Cdecl]<int>)&CountEarlier;
        }
        s_services[ServiceGeneration] = (void*)(nint)CallableGate.Generation;
        return s_services;
    }

    /// <summary>
    /// How many loads of the C# code that were let go are still in memory. It collects
    /// first. A number that grows with every build says that something holds old code:
    /// a thread that still runs it, or an object of it that something outside refers to.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static int CountEarlier()
    {
        try
        {
            for (int i = 0; i < 3; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
            int alive = 0;
            lock (s_earlier)
            {
                for (int i = s_earlier.Count - 1; i >= 0; i--)
                {
                    if (s_earlier[i].IsAlive)
                    {
                        alive++;
                    }
                    else
                    {
                        s_earlier.RemoveAt(i);
                    }
                }
            }
            return alive;
        }
        catch (Exception)
        {
            return -1;
        }
    }

    private static void WriteError(string message, byte* buffer, int capacity)
    {
        if (buffer == null || capacity <= 0)
        {
            return;
        }
        byte[] bytes = Encoding.UTF8.GetBytes(message);
        int length = Math.Min(bytes.Length, capacity - 1);
        // Do not cut a character in half.
        while (length > 0 && length < bytes.Length && (bytes[length] & 0xC0) == 0x80)
        {
            length--;
        }
        Marshal.Copy(bytes, 0, (nint)buffer, length);
        buffer[length] = 0;
    }
}

/// <summary>
/// Stands between Godot and the C# delegates it holds as callables, in the editor.
///
/// Godot keeps the addresses of the functions of a custom callable for as long as it
/// keeps the callable: in a signal connection, in a variable of a script, in a queue.
/// Code that was let go must not be called through them. So in the editor Godot gets
/// the functions here, which stay, and each callable carries the number of the load
/// it belongs to. A callable of code that is gone is invalid and does nothing.
/// </summary>
internal static unsafe class CallableGate
{
    /// <summary>What Godot keeps for a callable: allocated by the C# code, freed here.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Block
    {
        public long Generation;
        public void* Userdata;
    }

    // GDExtensionCallError
    [StructLayout(LayoutKind.Sequential)]
    private struct CallError
    {
        public int Error;
        public int Argument;
        public int Expected;
    }

    private const int CallErrorInstanceIsNull = 5;

    private static long s_generation;
    // The functions of the code that runs now, in the order of SetCallables.
    private static volatile bool s_open;
    private static delegate* unmanaged[Cdecl]<void*, void**, long, void*, CallError*, void> s_call;
    private static delegate* unmanaged[Cdecl]<void*, byte> s_isValid;
    private static delegate* unmanaged[Cdecl]<void*, void> s_free;
    private static delegate* unmanaged[Cdecl]<void*, uint> s_hash;
    private static delegate* unmanaged[Cdecl]<void*, void*, byte> s_equal;
    private static delegate* unmanaged[Cdecl]<void*, byte*, void*, void> s_toText;
    private static delegate* unmanaged[Cdecl]<void*, byte*, long> s_getArgumentCount;

    public static long Generation => s_generation;

    public static void NextGeneration()
    {
        s_generation++;
    }

    /// <summary>The code that runs now is let go: nothing of it is called from here on.</summary>
    public static void Close()
    {
        s_open = false;
        s_call = null;
        s_isValid = null;
        s_free = null;
        s_hash = null;
        s_equal = null;
        s_toText = null;
        s_getArgumentCount = null;
    }

    /// <summary>Writes the seven functions Godot gets for a callable.</summary>
    public static void Write(void** table)
    {
        table[0] = (delegate* unmanaged[Cdecl]<Block*, void**, long, void*, CallError*, void>)&Call;
        table[1] = (delegate* unmanaged[Cdecl]<Block*, byte>)&IsValid;
        table[2] = (delegate* unmanaged[Cdecl]<Block*, void>)&Free;
        table[3] = (delegate* unmanaged[Cdecl]<Block*, uint>)&Hash;
        table[4] = (delegate* unmanaged[Cdecl]<Block*, Block*, byte>)&Equal;
        table[5] = (delegate* unmanaged[Cdecl]<Block*, byte*, void*, void>)&ToText;
        table[6] = (delegate* unmanaged[Cdecl]<Block*, byte*, long>)&GetArgumentCount;
    }

    /// <summary>The C# code that was just loaded gives its own seven functions.</summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    public static void SetCallables(void** functions)
    {
        s_call = (delegate* unmanaged[Cdecl]<void*, void**, long, void*, CallError*, void>)functions[0];
        s_isValid = (delegate* unmanaged[Cdecl]<void*, byte>)functions[1];
        s_free = (delegate* unmanaged[Cdecl]<void*, void>)functions[2];
        s_hash = (delegate* unmanaged[Cdecl]<void*, uint>)functions[3];
        s_equal = (delegate* unmanaged[Cdecl]<void*, void*, byte>)functions[4];
        s_toText = (delegate* unmanaged[Cdecl]<void*, byte*, void*, void>)functions[5];
        s_getArgumentCount = (delegate* unmanaged[Cdecl]<void*, byte*, long>)functions[6];
        s_open = true;
    }

    private static bool Lives(Block* block) => s_open && block->Generation == s_generation;

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Call(Block* block, void** arguments, long argumentCount, void* result, CallError* error)
    {
        if (!Lives(block))
        {
            error->Error = CallErrorInstanceIsNull;
            return;
        }
        s_call(block->Userdata, arguments, argumentCount, result, error);
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte IsValid(Block* block)
    {
        return Lives(block) ? s_isValid(block->Userdata) : (byte)0;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Free(Block* block)
    {
        if (Lives(block))
        {
            s_free(block->Userdata);
        }
        NativeMemory.Free(block);
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static uint Hash(Block* block)
    {
        return Lives(block) ? s_hash(block->Userdata) : 0;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte Equal(Block* a, Block* b)
    {
        if (a == b)
        {
            return 1;
        }
        return Lives(a) && Lives(b) ? s_equal(a->Userdata, b->Userdata) : (byte)0;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void ToText(Block* block, byte* isValid, void* text)
    {
        if (!Lives(block))
        {
            *isValid = 0;
            return;
        }
        s_toText(block->Userdata, isValid, text);
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static long GetArgumentCount(Block* block, byte* isValid)
    {
        if (!Lives(block))
        {
            *isValid = 0;
            return 0;
        }
        return s_getArgumentCount(block->Userdata, isValid);
    }
}

/// <summary>
/// Holds the game's assembly and what it references. Everything is read into
/// memory, so no file stays locked and the game can be rebuilt while the editor runs.
/// </summary>
internal sealed class GameLoadContext : AssemblyLoadContext
{
    private readonly string _directory;
    // Null in a self-contained game.
    private readonly AssemblyDependencyResolver? _resolver;

    public GameLoadContext(string gameAssemblyPath, bool collectible)
        : base("GodotIL2X.Game", collectible)
    {
        _directory = Path.GetDirectoryName(gameAssemblyPath) ?? "";
        // In a self-contained game .NET itself is in the folder of the game, and was started
        // with the game as its program: it knows the game's packages and the bindings. They
        // all come from the default context then, with .NET's own.
        string? runtime = Path.GetDirectoryName(typeof(object).Assembly.Location);
        bool selfContained = !string.IsNullOrEmpty(runtime) && Path.GetFullPath(runtime) == Path.GetFullPath(_directory);
        _resolver = selfContained ? null : new AssemblyDependencyResolver(gameAssemblyPath);
    }

    public Assembly LoadFromMemory(string path)
    {
        using var assembly = new MemoryStream(File.ReadAllBytes(path));
        string symbolsPath = Path.ChangeExtension(path, ".pdb");
        if (File.Exists(symbolsPath))
        {
            using var symbols = new MemoryStream(File.ReadAllBytes(symbolsPath));
            return LoadFromStream(assembly, symbols);
        }
        return LoadFromStream(assembly);
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (_resolver == null)
        {
            return null;
        }
        // The game's .deps.json knows where its packages are; a plain file next to
        // the game is the fallback. Anything else is .NET's own and comes from
        // the default context.
        string? path = _resolver.ResolveAssemblyToPath(assemblyName);
        if (path == null && assemblyName.Name != null)
        {
            string candidate = Path.Combine(_directory, assemblyName.Name + ".dll");
            if (File.Exists(candidate))
            {
                path = candidate;
            }
        }
        return path != null ? LoadFromMemory(path) : null;
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        string? path = _resolver?.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path != null ? LoadUnmanagedDllFromPath(path) : 0;
    }
}
