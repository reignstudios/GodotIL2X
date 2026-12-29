using System;
using System.Text;

namespace Godot.NativeInterop;

/// <summary>
/// Sends errors to Godot's error output (and the editor's error list).
/// Every method Godot calls ends up here when its C# code throws: an exception
/// must never travel back into native code.
/// </summary>
internal static unsafe class ErrorReporting
{
    public static void Report(Exception exception, string where)
    {
        try
        {
            PrintError("C# exception in " + where + ": " + exception.ToString());
        }
        catch (Exception)
        {
            // Nothing more can be done from here.
        }
    }

    public static void PrintError(string text)
    {
        byte[] description = ToUtf8(text);
        byte[] function = ToUtf8("C#");
        byte[] file = ToUtf8("GodotIL2X");
        fixed (byte* descriptionBytes = description, functionBytes = function, fileBytes = file)
        {
            Native.PrintError(descriptionBytes, functionBytes, fileBytes, 0, 1);
        }
    }

    public static void PrintWarning(string text)
    {
        byte[] description = ToUtf8(text);
        byte[] function = ToUtf8("C#");
        byte[] file = ToUtf8("GodotIL2X");
        fixed (byte* descriptionBytes = description, functionBytes = function, fileBytes = file)
        {
            Native.PrintWarning(descriptionBytes, functionBytes, fileBytes, 0, 1);
        }
    }

    /// <summary>UTF-8 with a terminating zero.</summary>
    private static byte[] ToUtf8(string text)
    {
        byte[] bytes = new byte[Encoding.UTF8.GetByteCount(text) + 1];
        Encoding.UTF8.GetBytes(text, 0, text.Length, bytes, 0);
        return bytes;
    }
}
