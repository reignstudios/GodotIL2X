using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text;

namespace GodotIL2X.Loader;

/// <summary>
/// What the native library calls, through hostfxr, once .NET runs.
/// </summary>
public static unsafe class Entry
{
    /// <summary>The type and method the game's entry point is generated as.</summary>
    private const string GameEntryType = "GodotIL2X.GameEntry";
    private const string GameEntryMethod = "Init";

    // Keeps the game's load context alive for the life of the process.
    private static GameLoadContext? s_context;

    /// <summary>
    /// Loads the game's assembly and returns the address of its <c>godot_il2x_init</c>.
    /// On failure returns 0 and writes the reason to <paramref name="errorBuffer"/>.
    /// Both strings are UTF-8 and NUL-terminated.
    /// </summary>
    [UnmanagedCallersOnly]
    public static nint LoadGame(byte* assemblyPath, byte* errorBuffer, int errorCapacity)
    {
        try
        {
            string path = Marshal.PtrToStringUTF8((nint)assemblyPath) ?? "";
            var context = new GameLoadContext(path);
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
            return method.MethodHandle.GetFunctionPointer();
        }
        catch (Exception e)
        {
            WriteError(e.ToString(), errorBuffer, errorCapacity);
            return 0;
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
/// Holds the game's assembly and what it references. Everything is read into
/// memory, so no file stays locked and the game can be rebuilt while the editor runs.
/// </summary>
internal sealed class GameLoadContext : AssemblyLoadContext
{
    private readonly string _directory;
    private readonly AssemblyDependencyResolver _resolver;

    public GameLoadContext(string gameAssemblyPath)
        : base("GodotIL2X.Game")
    {
        _directory = Path.GetDirectoryName(gameAssemblyPath) ?? "";
        _resolver = new AssemblyDependencyResolver(gameAssemblyPath);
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
        string? path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path != null ? LoadUnmanagedDllFromPath(path) : 0;
    }
}
