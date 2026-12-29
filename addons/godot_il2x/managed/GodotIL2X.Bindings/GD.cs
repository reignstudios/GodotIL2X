using System.Text;
using Godot.NativeInterop;

namespace Godot;

/// <summary>Godot's global functions.</summary>
public static unsafe partial class GD
{
    // Hash of the utility functions print and printerr in extension_api.json.
    private const long PrintHash = 2648703342;

    private static delegate* unmanaged[Cdecl]<void*, void**, int, void> s_print;
    private static delegate* unmanaged[Cdecl]<void*, void**, int, void> s_printErr;

    /// <summary>Prints to Godot's output.</summary>
    public static void Print(string? text)
    {
        if (s_print == null)
        {
            s_print = GetUtilityFunction("print");
        }
        CallWithString(s_print, text);
    }

    /// <summary>Prints the values one after another, as Godot's print does.</summary>
    public static void Print(params object?[] what) => Print(Join(what));

    /// <summary>Prints to Godot's error stream.</summary>
    public static void PrintErr(string? text)
    {
        if (s_printErr == null)
        {
            s_printErr = GetUtilityFunction("printerr");
        }
        CallWithString(s_printErr, text);
    }

    public static void PrintErr(params object?[] what) => PrintErr(Join(what));

    /// <summary>Reports an error: it shows in the output and in the editor's debugger.</summary>
    public static void PushError(string text) => ErrorReporting.PrintError(text);

    public static void PushError(params object?[] what) => PushError(Join(what));

    /// <summary>Reports a warning: it shows in the output and in the editor's debugger.</summary>
    public static void PushWarning(string text) => ErrorReporting.PrintWarning(text);

    public static void PushWarning(params object?[] what) => PushWarning(Join(what));

    private static string Join(object?[] what)
    {
        var text = new StringBuilder();
        for (int i = 0; i < what.Length; i++)
        {
            object? value = what[i];
            text.Append(value == null ? "<null>" : value.ToString());
        }
        return text.ToString();
    }

    private static delegate* unmanaged[Cdecl]<void*, void**, int, void> GetUtilityFunction(string name)
    {
        nint nativeName = Marshalling.NewStringName(name);
        void* function = Native.VariantGetPtrUtilityFunction(&nativeName, PrintHash);
        Marshalling.DestroyStringName(nativeName);
        return (delegate* unmanaged[Cdecl]<void*, void**, int, void>)function;
    }

    private static void CallWithString(delegate* unmanaged[Cdecl]<void*, void**, int, void> function, string? text)
    {
        nint nativeText = Marshalling.NewString(text);
        ValueSlot variant = default;
        ValueSlot result = default;
        Marshalling.VariantFromType(Marshalling.TypeString)(&variant, &nativeText);
        void** arguments = stackalloc void*[1];
        arguments[0] = &variant;
        function(&result, arguments, 1);
        Native.VariantDestroy(&variant);
        Marshalling.DestroyString(nativeText);
    }
}
