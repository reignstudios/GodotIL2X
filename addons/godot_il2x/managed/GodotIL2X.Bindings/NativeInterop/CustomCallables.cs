using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Godot.NativeInterop;

/// <summary>Room for one Callable or one Signal of Godot. All zero is one that names nothing. The generator writes a check of the size at init.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeCallable
{
    public nint A;
    public nint B;
}

/// <summary>A C# delegate that Godot holds as a callable.</summary>
internal sealed class CustomCallable
{
    public CustomCallable(Delegate target, CallableTrampoline trampoline, int argumentCount, GodotObject? owner)
    {
        Target = target;
        Trampoline = trampoline;
        ArgumentCount = argumentCount;
        Owner = owner;
    }

    public readonly Delegate Target;
    public readonly CallableTrampoline Trampoline;
    public readonly int ArgumentCount;
    /// <summary>The Godot object the callable belongs to when that is not the delegate's own target.</summary>
    public readonly GodotObject? Owner;

    /// <summary>The Godot object the callable belongs to, or null.</summary>
    public GodotObject? Belongs => Owner ?? Target.Target as GodotObject;
}

/// <summary>
/// The C# delegates Godot holds as callables.
///
/// Each time a delegate is handed to Godot it becomes a custom callable of its own, with
/// a number that leads back to an entry of the table here. Godot copies that callable as
/// it likes and says when the last copy is gone (<see cref="Free"/>); the entry, and with
/// it the delegate, is let go then. Godot asks <see cref="Equal"/> and <see cref="Hash"/>
/// to compare two of them, which is what makes disconnecting a signal find the callable
/// that was connected: equal delegates are equal callables.
/// </summary>
internal static unsafe class CustomCallables
{
    private const int CallOk = 0;
    private const int CallErrorInstanceIsNull = 5;
    private const int CallErrorTooManyArguments = 3;
    private const int CallErrorTooFewArguments = 4;

    private static readonly object s_lock = new object();
    // The number Godot keeps is the index plus one, so that it is never zero.
    private static readonly List<CustomCallable?> s_entries = new List<CustomCallable?>();
    private static readonly List<int> s_freeIndexes = new List<int>();
    private static int s_live;
    // In the editor on .NET, where the C# code is loaded again after a build: Godot gets
    // functions that stay in the process, and each callable carries the number of the load
    // it belongs to (see the loader). Null everywhere else.
    private static void** s_gate;
    private static long s_generation;

    /// <summary>What Godot keeps for a callable when there is a gate.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct GateBlock
    {
        public long Generation;
        public void* Userdata;
    }

    public static void Init()
    {
        void** services = Native.ReloadServices;
        if (services == null)
        {
            return;
        }
        void** own = stackalloc void*[7];
        own[0] = (delegate* unmanaged[Cdecl]<void*, void**, long, void*, GDExtensionCallError*, void>)&Call;
        own[1] = (delegate* unmanaged[Cdecl]<void*, byte>)&IsValid;
        own[2] = (delegate* unmanaged[Cdecl]<void*, void>)&Free;
        own[3] = (delegate* unmanaged[Cdecl]<void*, uint>)&Hash;
        own[4] = (delegate* unmanaged[Cdecl]<void*, void*, byte>)&Equal;
        own[5] = (delegate* unmanaged[Cdecl]<void*, byte*, void*, void>)&ToText;
        own[6] = (delegate* unmanaged[Cdecl]<void*, byte*, long>)&GetArgumentCount;
        ((delegate* unmanaged[Cdecl]<void**, void>)services[8])(own);
        s_generation = (long)(nint)services[0];
        s_gate = services + 1;
    }

    public static int LiveCount
    {
        get
        {
            lock (s_lock)
            {
                return s_live;
            }
        }
    }

    /// <summary>Writes a custom callable for the delegate to memory that holds none yet.</summary>
    public static void Create(NativeCallable* destination, Delegate target, CallableTrampoline trampoline, int argumentCount, GodotObject? owner)
    {
        var entry = new CustomCallable(target, trampoline, argumentCount, owner);
        int index;
        lock (s_lock)
        {
            if (s_freeIndexes.Count > 0)
            {
                index = s_freeIndexes[s_freeIndexes.Count - 1];
                s_freeIndexes.RemoveAt(s_freeIndexes.Count - 1);
                s_entries[index] = entry;
            }
            else
            {
                index = s_entries.Count;
                s_entries.Add(entry);
            }
            s_live++;
        }

        GDExtensionCallableCustomInfo2 info = default;
        info.Token = Native.Library;
        // A delegate on a Godot object belongs to that object: Godot drops the callable with it.
        GodotObject? belongs = entry.Belongs;
        info.ObjectId = GodotObject.IsInstanceValid(belongs) ? belongs!.GetInstanceId() : 0;
        void** gate = s_gate;
        if (gate != null)
        {
            // Freed by the gate, when Godot lets the callable go.
            var block = (GateBlock*)NativeMemory.Alloc((nuint)sizeof(GateBlock));
            block->Generation = s_generation;
            block->Userdata = (void*)(nint)(index + 1);
            info.CallableUserdata = block;
            info.CallFunc = (delegate* unmanaged[Cdecl]<void*, void**, long, void*, GDExtensionCallError*, void>)gate[0];
            info.IsValidFunc = (delegate* unmanaged[Cdecl]<void*, byte>)gate[1];
            info.FreeFunc = (delegate* unmanaged[Cdecl]<void*, void>)gate[2];
            info.HashFunc = (delegate* unmanaged[Cdecl]<void*, uint>)gate[3];
            info.EqualFunc = (delegate* unmanaged[Cdecl]<void*, void*, byte>)gate[4];
            info.ToStringFunc = (delegate* unmanaged[Cdecl]<void*, byte*, void*, void>)gate[5];
            info.GetArgumentCountFunc = (delegate* unmanaged[Cdecl]<void*, byte*, long>)gate[6];
        }
        else
        {
            info.CallableUserdata = (void*)(nint)(index + 1);
            info.CallFunc = &Call;
            info.IsValidFunc = &IsValid;
            info.FreeFunc = &Free;
            info.HashFunc = &Hash;
            info.EqualFunc = &Equal;
            info.ToStringFunc = &ToText;
            info.GetArgumentCountFunc = &GetArgumentCount;
        }
        Native.CallableCustomCreate2(destination, &info);
    }

    /// <summary>The entry of a callable of Godot, or null when the callable is not one of ours.</summary>
    public static CustomCallable? Find(NativeCallable* callable)
    {
        void* userdata = Native.CallableCustomGetUserdata(callable, Native.Library);
        if (userdata != null && s_gate != null)
        {
            // A callable of C# code that was loaded before this code is not one of ours.
            var block = (GateBlock*)userdata;
            userdata = block->Generation == s_generation ? block->Userdata : null;
        }
        return userdata == null ? null : Get(userdata);
    }

    private static CustomCallable? Get(void* userdata)
    {
        int index = (int)(nint)userdata - 1;
        lock (s_lock)
        {
            return index >= 0 && index < s_entries.Count ? s_entries[index] : null;
        }
    }

    // ---- What Godot calls ----

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Call(void* userdata, void** arguments, long argumentCount, void* result, GDExtensionCallError* error)
    {
        try
        {
            CustomCallable? entry = Get(userdata);
            if (entry == null)
            {
                error->Error = CallErrorInstanceIsNull;
                return;
            }
            if (entry.ArgumentCount >= 0 && argumentCount != entry.ArgumentCount)
            {
                error->Error = argumentCount < entry.ArgumentCount ? CallErrorTooFewArguments : CallErrorTooManyArguments;
                error->Expected = entry.ArgumentCount;
                return;
            }
            error->Error = CallOk;
            Variant returned = entry.Trampoline(entry.Target, new CallableArgs(arguments, (int)argumentCount));
            // The place of the result holds a Variant already.
            Native.VariantDestroy(result);
            returned.ToNative(result);
        }
        catch (Exception exception)
        {
            // Reported once, here. To Godot the call has happened and gave nothing.
            ErrorReporting.Report(exception, "a C# callable");
            error->Error = CallOk;
        }
    }

    /// <summary>
    /// A delegate on a Godot object that was freed is not called any more: Godot asks
    /// this before every call, so an emit after the free calls nothing.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte IsValid(void* userdata)
    {
        try
        {
            CustomCallable? entry = Get(userdata);
            if (entry == null)
            {
                return 0;
            }
            GodotObject? belongs = entry.Belongs;
            return (byte)(belongs != null && !GodotObject.IsInstanceValid(belongs) ? 0 : 1);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the validity of a C# callable");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void Free(void* userdata)
    {
        try
        {
            int index = (int)(nint)userdata - 1;
            lock (s_lock)
            {
                if (index >= 0 && index < s_entries.Count && s_entries[index] != null)
                {
                    s_entries[index] = null;
                    s_freeIndexes.Add(index);
                    s_live--;
                }
            }
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the release of a C# callable");
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static uint Hash(void* userdata)
    {
        try
        {
            CustomCallable? entry = Get(userdata);
            return entry == null ? 0 : (uint)entry.Target.GetHashCode();
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the hash of a C# callable");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte Equal(void* userdataA, void* userdataB)
    {
        try
        {
            if (userdataA == userdataB)
            {
                return 1;
            }
            CustomCallable? a = Get(userdataA);
            CustomCallable? b = Get(userdataB);
            return (byte)(a != null && b != null && a.Target.Equals(b.Target) ? 1 : 0);
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the comparison of C# callables");
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void ToText(void* userdata, byte* isValid, void* text)
    {
        try
        {
            CustomCallable? entry = Get(userdata);
            if (entry == null)
            {
                *isValid = 0;
                return;
            }
            // The place of the text holds a String already.
            Marshalling.WriteString(text, "C# " + entry.Target.GetType().Name);
            *isValid = 1;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the text of a C# callable");
            *isValid = 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static long GetArgumentCount(void* userdata, byte* isValid)
    {
        try
        {
            CustomCallable? entry = Get(userdata);
            if (entry == null || entry.ArgumentCount < 0)
            {
                *isValid = 0;
                return 0;
            }
            *isValid = 1;
            return entry.ArgumentCount;
        }
        catch (Exception exception)
        {
            ErrorReporting.Report(exception, "the argument count of a C# callable");
            *isValid = 0;
            return 0;
        }
    }
}
