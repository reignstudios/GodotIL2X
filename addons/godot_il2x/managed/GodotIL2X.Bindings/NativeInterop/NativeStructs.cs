using System.Runtime.InteropServices;

namespace Godot.NativeInterop;

// The structs of gdextension_interface.h that the bindings fill in or read.
// GDExtensionBool is a byte, GDExtensionInt a long, every enum an int.

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionInitialization
{
    public int MinimumInitializationLevel;
    public void* Userdata;
    public delegate* unmanaged[Cdecl]<void*, int, void> Initialize;
    public delegate* unmanaged[Cdecl]<void*, int, void> Deinitialize;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionGodotVersion2
{
    public uint Major;
    public uint Minor;
    public uint Patch;
    public uint Hex;
    public byte* Status;
    public byte* Build;
    public byte* Hash;
    public ulong Timestamp;
    public byte* String;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionMainLoopCallbacks
{
    public delegate* unmanaged[Cdecl]<void> StartupFunc;
    public delegate* unmanaged[Cdecl]<void> ShutdownFunc;
    public delegate* unmanaged[Cdecl]<void> FrameFunc;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionInstanceBindingCallbacks
{
    public delegate* unmanaged[Cdecl]<void*, void*, void*> CreateCallback;
    public delegate* unmanaged[Cdecl]<void*, void*, void*, void> FreeCallback;
    public delegate* unmanaged[Cdecl]<void*, void*, byte, byte> ReferenceCallback;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionPropertyInfo
{
    public int Type;
    public void* Name;
    public void* ClassName;
    public uint Hint;
    public void* HintString;
    public uint Usage;
}

[StructLayout(LayoutKind.Sequential)]
internal struct GDExtensionCallError
{
    public int Error;
    public int Argument;
    public int Expected;
}

/// <summary>What Godot needs to know of a callable that C# provides.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionCallableCustomInfo2
{
    public void* CallableUserdata;
    public void* Token;
    public ulong ObjectId;
    public delegate* unmanaged[Cdecl]<void*, void**, long, void*, GDExtensionCallError*, void> CallFunc;
    public delegate* unmanaged[Cdecl]<void*, byte> IsValidFunc;
    public delegate* unmanaged[Cdecl]<void*, void> FreeFunc;
    public delegate* unmanaged[Cdecl]<void*, uint> HashFunc;
    public delegate* unmanaged[Cdecl]<void*, void*, byte> EqualFunc;
    public delegate* unmanaged[Cdecl]<void*, void*, byte> LessThanFunc;
    public delegate* unmanaged[Cdecl]<void*, byte*, void*, void> ToStringFunc;
    public delegate* unmanaged[Cdecl]<void*, byte*, long> GetArgumentCountFunc;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionClassMethodInfo
{
    public void* Name;
    public void* MethodUserdata;
    public delegate* unmanaged[Cdecl]<void*, void*, void**, long, void*, GDExtensionCallError*, void> CallFunc;
    public delegate* unmanaged[Cdecl]<void*, void*, void**, void*, void> PtrcallFunc;
    public uint MethodFlags;
    public byte HasReturnValue;
    public GDExtensionPropertyInfo* ReturnValueInfo;
    public int ReturnValueMetadata;
    public uint ArgumentCount;
    public GDExtensionPropertyInfo* ArgumentsInfo;
    public int* ArgumentsMetadata;
    public uint DefaultArgumentCount;
    public void** DefaultArguments;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionClassCreationInfo6
{
    public byte IsVirtual;
    public byte IsAbstract;
    public byte IsExposed;
    public byte IsRuntime;
    public void* IconPath;
    public void* SetFunc;
    public void* GetFunc;
    public void* GetPropertyListFunc;
    public void* FreePropertyListFunc;
    public void* PropertyCanRevertFunc;
    public void* PropertyGetRevertFunc;
    public void* ValidatePropertyFunc;
    public void* NotificationFunc;
    public void* ToStringFunc;
    public void* ReferenceFunc;
    public void* UnreferenceFunc;
    public delegate* unmanaged[Cdecl]<void*, byte, void*> CreateInstanceFunc;
    public delegate* unmanaged[Cdecl]<void*, void*, void> FreeInstanceFunc;
    public void* RecreateInstanceFunc;
    public void* GetVirtualFunc;
    public delegate* unmanaged[Cdecl]<void*, void*, uint, void*> GetVirtualCallDataFunc;
    public delegate* unmanaged[Cdecl]<void*, void*, void*, void**, void*, void> CallVirtualWithDataFunc;
    public void* ClassUserdata;
}

/// <summary>What Godot calls for an instance of a script of an extension's language. A null entry is "not there".</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct GDExtensionScriptInstanceInfo3
{
    public void* SetFunc;
    public void* GetFunc;
    public void* GetPropertyListFunc;
    public void* FreePropertyListFunc;
    public void* GetClassCategoryFunc;
    public void* PropertyCanRevertFunc;
    public void* PropertyGetRevertFunc;
    public void* GetOwnerFunc;
    public void* GetPropertyStateFunc;
    public void* GetMethodListFunc;
    public void* FreeMethodListFunc;
    public void* GetPropertyTypeFunc;
    public void* ValidatePropertyFunc;
    public void* HasMethodFunc;
    public void* GetMethodArgumentCountFunc;
    public void* CallFunc;
    public void* NotificationFunc;
    public void* ToStringFunc;
    public void* RefcountIncrementedFunc;
    public void* RefcountDecrementedFunc;
    public void* GetScriptFunc;
    public void* IsPlaceholderFunc;
    public void* SetFallbackFunc;
    public void* GetFallbackFunc;
    public void* GetLanguageFunc;
    public void* FreeFunc;
}

/// <summary>
/// Room for one value of any built-in Godot type (the largest, Projection in a
/// double precision build, is 128 bytes; a Variant is 24 or 40).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct ValueSlot
{
    public fixed long Data[16];
}

/// <summary>
/// Room for one Variant of Godot: 24 bytes in a single precision build, 40 in a
/// double precision one. All zero is a valid Variant that holds nothing (nil).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NativeVariant
{
    public fixed long Data[5];
}
