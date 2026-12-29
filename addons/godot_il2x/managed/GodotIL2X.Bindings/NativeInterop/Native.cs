using System;

namespace Godot.NativeInterop;

/// <summary>
/// Godot's GDExtension interface: the functions the bindings call, fetched by name
/// once at init. All of Godot is reached through these pointers.
/// </summary>
internal static unsafe class Native
{
    /// <summary>The token Godot gave this extension. Identifies it in every registration.</summary>
    public static void* Library;

    private static delegate* unmanaged[Cdecl]<byte*, void*> s_getProcAddress;

    /// <summary>
    /// The table of a runtime that can load the C# code again while the editor runs (.NET in
    /// the editor), or null: [0] the number of this load, [1] to [7] the functions Godot gets
    /// for a custom callable, [8] takes the seven functions of this code, [9] counts the earlier
    /// loads that are still in memory.
    /// </summary>
    public static void** ReloadServices;

    public static delegate* unmanaged[Cdecl]<GDExtensionGodotVersion2*, void> GetGodotVersion2;
    public static delegate* unmanaged[Cdecl]<byte*, byte*, byte*, int, byte, void> PrintError;
    public static delegate* unmanaged[Cdecl]<byte*, byte*, byte*, int, byte, void> PrintWarning;

    public static delegate* unmanaged[Cdecl]<void*, void> VariantDestroy;
    /// <summary>void (Variant *r_dest, const Variant *p_src): r_dest is not yet a Variant.</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void> VariantNewCopy;
    public static delegate* unmanaged[Cdecl]<void*, void> VariantNewNil;
    /// <summary>void (const Variant *p_self, String *r_ret): r_ret is not yet a String.</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void> VariantStringify;
    public static delegate* unmanaged[Cdecl]<void*, void*, byte> VariantHashCompare;
    public static delegate* unmanaged[Cdecl]<void*, long> VariantHash;
    public static delegate* unmanaged[Cdecl]<void*, int> VariantGetType;
    public static delegate* unmanaged[Cdecl]<int, int, byte> VariantCanConvertStrict;
    /// <summary>Returns void (*)(Variant *r_dest, T *p_value).</summary>
    public static delegate* unmanaged[Cdecl]<int, void*> GetVariantFromTypeConstructor;
    /// <summary>Returns void (*)(T *r_dest, Variant *p_value).</summary>
    public static delegate* unmanaged[Cdecl]<int, void*> GetVariantToTypeConstructor;
    /// <summary>Returns void (*)(T *r_dest, const void **p_args).</summary>
    public static delegate* unmanaged[Cdecl]<int, int, void*> VariantGetPtrConstructor;
    /// <summary>Returns void (*)(T *p_value), or null for a type that needs none.</summary>
    public static delegate* unmanaged[Cdecl]<int, void*> VariantGetPtrDestructor;
    /// <summary>Returns void (*)(void *r_return, const void **p_args, int p_count).</summary>
    public static delegate* unmanaged[Cdecl]<void*, long, void*> VariantGetPtrUtilityFunction;

    /// <summary>Returns void (*)(T *p_base, const void **p_args, void *r_return, int p_count): a method of a built-in type.</summary>
    public static delegate* unmanaged[Cdecl]<int, void*, long, void*> VariantGetPtrBuiltinMethod;
    /// <summary>void (Variant *p_self, const StringName *p_method, const Variant **p_args, count, Variant *r_ret, GDExtensionCallError *r_error): r_ret is not yet a Variant.</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void**, long, void*, GDExtensionCallError*, void> VariantCall;
    public static delegate* unmanaged[Cdecl]<void*, GDExtensionCallableCustomInfo2*, void> CallableCustomCreate2;
    public static delegate* unmanaged[Cdecl]<void*, void*, void*> CallableCustomGetUserdata;

    /// <summary>The address of the Variant at an index of an Array. The index must be valid.</summary>
    public static delegate* unmanaged[Cdecl]<void*, long, void*> ArrayOperatorIndexConst;
    /// <summary>void (Array *p_self, type, const StringName *p_class_name, const Variant *p_script)</summary>
    public static delegate* unmanaged[Cdecl]<void*, int, void*, void*, void> ArraySetTyped;
    /// <summary>void (Dictionary *p_self, key type, key class name, key script, value type, value class name, value script)</summary>
    public static delegate* unmanaged[Cdecl]<void*, int, void*, void*, int, void*, void*, void> DictionarySetTyped;

    public static delegate* unmanaged[Cdecl]<void*, char*, long, void> StringNewWithUtf16CharsAndLen;
    public static delegate* unmanaged[Cdecl]<void*, char*, long, long> StringToUtf16Chars;
    public static delegate* unmanaged[Cdecl]<void*, byte*, long, void> StringNameNewWithUtf8CharsAndLen;

    public static delegate* unmanaged[Cdecl]<void*, void*, void**, void*, void> ObjectMethodBindPtrcall;
    /// <summary>void (bind, instance, const Variant **p_args, count, Variant *r_ret, GDExtensionCallError *r_error): r_ret is not yet a Variant.</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void**, long, void*, GDExtensionCallError*, void> ObjectMethodBindCall;
    public static delegate* unmanaged[Cdecl]<void*, void*> GlobalGetSingleton;
    /// <summary>The object a Ref&lt;T&gt; holds.</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*> RefGetObject;
    /// <summary>Makes a Ref&lt;T&gt; hold an object, with a reference of its own.</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void> RefSetObject;
    public static delegate* unmanaged[Cdecl]<void*, void> ObjectDestroy;
    public static delegate* unmanaged[Cdecl]<void*, void*, GDExtensionInstanceBindingCallbacks*, void*> ObjectGetInstanceBinding;
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, GDExtensionInstanceBindingCallbacks*, void> ObjectSetInstanceBinding;
    public static delegate* unmanaged[Cdecl]<void*, void*, void> ObjectFreeInstanceBinding;
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, void> ObjectSetInstance;
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, byte> ObjectGetClassName;
    public static delegate* unmanaged[Cdecl]<void*, void*, void*> ObjectCastTo;

    /// <summary>ScriptInstance *(const GDExtensionScriptInstanceInfo3 *p_info, void *p_instance_data): Godot keeps the address of the info.</summary>
    public static delegate* unmanaged[Cdecl]<GDExtensionScriptInstanceInfo3*, void*, void*> ScriptInstanceCreate3;
    /// <summary>ScriptInstance *(Object *p_language, Object *p_script, Object *p_owner): Godot's own stand-in for an instance, which keeps values and runs no code.</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, void*> PlaceholderScriptInstanceCreate;
    /// <summary>void (ScriptInstance *p_placeholder, const Array *p_properties, const Dictionary *p_values)</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, void> PlaceholderScriptInstanceUpdate;
    /// <summary>void (Object *p_object, ScriptInstance *p_script_instance): deletes the instance the object had.</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void> ObjectSetScriptInstance;
    public static delegate* unmanaged[Cdecl]<ulong, void*> ObjectGetInstanceFromId;
    public static delegate* unmanaged[Cdecl]<void*, ulong> ObjectGetInstanceId;

    public static delegate* unmanaged[Cdecl]<void*, void*> ClassdbConstructObject3;
    public static delegate* unmanaged[Cdecl]<void*, void*, long, void*> ClassdbGetMethodBind;
    public static delegate* unmanaged[Cdecl]<void*, void*> ClassdbGetClassTag;
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, GDExtensionClassCreationInfo6*, void> ClassdbRegisterExtensionClass6;
    public static delegate* unmanaged[Cdecl]<void*, void*, GDExtensionClassMethodInfo*, void> ClassdbRegisterExtensionClassMethod;
    public static delegate* unmanaged[Cdecl]<void*, void*, GDExtensionPropertyInfo*, void*, void*, void> ClassdbRegisterExtensionClassProperty;
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, GDExtensionPropertyInfo*, long, void> ClassdbRegisterExtensionClassSignal;
    /// <summary>void (library, const StringName *p_class_name, const String *p_group_name, const String *p_prefix)</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, void*, void> ClassdbRegisterExtensionClassPropertyGroup;
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, void*, void> ClassdbRegisterExtensionClassPropertySubgroup;
    /// <summary>void (library, class name, enum name, constant name, value, is bitfield)</summary>
    public static delegate* unmanaged[Cdecl]<void*, void*, void*, void*, long, byte, void> ClassdbRegisterExtensionClassIntegerConstant;
    public static delegate* unmanaged[Cdecl]<nuint, byte, void*> MemAlloc2;
    public static delegate* unmanaged[Cdecl]<void*, byte, void> MemFree2;
    public static delegate* unmanaged[Cdecl]<void*, void*, void> ClassdbUnregisterExtensionClass;

    public static delegate* unmanaged[Cdecl]<void*, GDExtensionMainLoopCallbacks*, void> RegisterMainLoopCallbacks;
    public static delegate* unmanaged[Cdecl]<void*, void> EditorAddPlugin;
    public static delegate* unmanaged[Cdecl]<void*, void> EditorRemovePlugin;
    public static delegate* unmanaged[Cdecl]<byte*, long, void> EditorHelpLoadXml;

    public static void Load(void* getProcAddress, void* library)
    {
        Library = library;
        s_getProcAddress = (delegate* unmanaged[Cdecl]<byte*, void*>)getProcAddress;

        GetGodotVersion2 = (delegate* unmanaged[Cdecl]<GDExtensionGodotVersion2*, void>)Proc("get_godot_version2");
        PrintError = (delegate* unmanaged[Cdecl]<byte*, byte*, byte*, int, byte, void>)Proc("print_error");
        PrintWarning = (delegate* unmanaged[Cdecl]<byte*, byte*, byte*, int, byte, void>)Proc("print_warning");

        VariantDestroy = (delegate* unmanaged[Cdecl]<void*, void>)Proc("variant_destroy");
        VariantNewCopy = (delegate* unmanaged[Cdecl]<void*, void*, void>)Proc("variant_new_copy");
        VariantNewNil = (delegate* unmanaged[Cdecl]<void*, void>)Proc("variant_new_nil");
        VariantStringify = (delegate* unmanaged[Cdecl]<void*, void*, void>)Proc("variant_stringify");
        VariantHashCompare = (delegate* unmanaged[Cdecl]<void*, void*, byte>)Proc("variant_hash_compare");
        VariantHash = (delegate* unmanaged[Cdecl]<void*, long>)Proc("variant_hash");
        VariantGetType = (delegate* unmanaged[Cdecl]<void*, int>)Proc("variant_get_type");
        VariantCanConvertStrict = (delegate* unmanaged[Cdecl]<int, int, byte>)Proc("variant_can_convert_strict");
        GetVariantFromTypeConstructor = (delegate* unmanaged[Cdecl]<int, void*>)Proc("get_variant_from_type_constructor");
        GetVariantToTypeConstructor = (delegate* unmanaged[Cdecl]<int, void*>)Proc("get_variant_to_type_constructor");
        VariantGetPtrConstructor = (delegate* unmanaged[Cdecl]<int, int, void*>)Proc("variant_get_ptr_constructor");
        VariantGetPtrDestructor = (delegate* unmanaged[Cdecl]<int, void*>)Proc("variant_get_ptr_destructor");
        VariantGetPtrUtilityFunction = (delegate* unmanaged[Cdecl]<void*, long, void*>)Proc("variant_get_ptr_utility_function");

        VariantGetPtrBuiltinMethod = (delegate* unmanaged[Cdecl]<int, void*, long, void*>)Proc("variant_get_ptr_builtin_method");
        VariantCall = (delegate* unmanaged[Cdecl]<void*, void*, void**, long, void*, GDExtensionCallError*, void>)Proc("variant_call");
        CallableCustomCreate2 = (delegate* unmanaged[Cdecl]<void*, GDExtensionCallableCustomInfo2*, void>)Proc("callable_custom_create2");
        CallableCustomGetUserdata = (delegate* unmanaged[Cdecl]<void*, void*, void*>)Proc("callable_custom_get_userdata");
        ArrayOperatorIndexConst = (delegate* unmanaged[Cdecl]<void*, long, void*>)Proc("array_operator_index_const");
        ArraySetTyped = (delegate* unmanaged[Cdecl]<void*, int, void*, void*, void>)Proc("array_set_typed");
        DictionarySetTyped = (delegate* unmanaged[Cdecl]<void*, int, void*, void*, int, void*, void*, void>)Proc("dictionary_set_typed");

        StringNewWithUtf16CharsAndLen = (delegate* unmanaged[Cdecl]<void*, char*, long, void>)Proc("string_new_with_utf16_chars_and_len");
        StringToUtf16Chars = (delegate* unmanaged[Cdecl]<void*, char*, long, long>)Proc("string_to_utf16_chars");
        StringNameNewWithUtf8CharsAndLen = (delegate* unmanaged[Cdecl]<void*, byte*, long, void>)Proc("string_name_new_with_utf8_chars_and_len");

        ObjectMethodBindPtrcall = (delegate* unmanaged[Cdecl]<void*, void*, void**, void*, void>)Proc("object_method_bind_ptrcall");
        ObjectMethodBindCall = (delegate* unmanaged[Cdecl]<void*, void*, void**, long, void*, GDExtensionCallError*, void>)Proc("object_method_bind_call");
        GlobalGetSingleton = (delegate* unmanaged[Cdecl]<void*, void*>)Proc("global_get_singleton");
        RefGetObject = (delegate* unmanaged[Cdecl]<void*, void*>)Proc("ref_get_object");
        RefSetObject = (delegate* unmanaged[Cdecl]<void*, void*, void>)Proc("ref_set_object");
        ObjectDestroy = (delegate* unmanaged[Cdecl]<void*, void>)Proc("object_destroy");
        ObjectGetInstanceBinding = (delegate* unmanaged[Cdecl]<void*, void*, GDExtensionInstanceBindingCallbacks*, void*>)Proc("object_get_instance_binding");
        ObjectSetInstanceBinding = (delegate* unmanaged[Cdecl]<void*, void*, void*, GDExtensionInstanceBindingCallbacks*, void>)Proc("object_set_instance_binding");
        ObjectFreeInstanceBinding = (delegate* unmanaged[Cdecl]<void*, void*, void>)Proc("object_free_instance_binding");
        ObjectSetInstance = (delegate* unmanaged[Cdecl]<void*, void*, void*, void>)Proc("object_set_instance");
        ObjectGetClassName = (delegate* unmanaged[Cdecl]<void*, void*, void*, byte>)Proc("object_get_class_name");
        ObjectCastTo = (delegate* unmanaged[Cdecl]<void*, void*, void*>)Proc("object_cast_to");
        ScriptInstanceCreate3 = (delegate* unmanaged[Cdecl]<GDExtensionScriptInstanceInfo3*, void*, void*>)Proc("script_instance_create3");
        PlaceholderScriptInstanceCreate = (delegate* unmanaged[Cdecl]<void*, void*, void*, void*>)Proc("placeholder_script_instance_create");
        PlaceholderScriptInstanceUpdate = (delegate* unmanaged[Cdecl]<void*, void*, void*, void>)Proc("placeholder_script_instance_update");
        ObjectSetScriptInstance = (delegate* unmanaged[Cdecl]<void*, void*, void>)Proc("object_set_script_instance");
        ObjectGetInstanceFromId = (delegate* unmanaged[Cdecl]<ulong, void*>)Proc("object_get_instance_from_id");
        ObjectGetInstanceId = (delegate* unmanaged[Cdecl]<void*, ulong>)Proc("object_get_instance_id");

        ClassdbConstructObject3 = (delegate* unmanaged[Cdecl]<void*, void*>)Proc("classdb_construct_object3");
        ClassdbGetMethodBind = (delegate* unmanaged[Cdecl]<void*, void*, long, void*>)Proc("classdb_get_method_bind");
        ClassdbGetClassTag = (delegate* unmanaged[Cdecl]<void*, void*>)Proc("classdb_get_class_tag");
        ClassdbRegisterExtensionClass6 = (delegate* unmanaged[Cdecl]<void*, void*, void*, GDExtensionClassCreationInfo6*, void>)Proc("classdb_register_extension_class6");
        ClassdbRegisterExtensionClassMethod = (delegate* unmanaged[Cdecl]<void*, void*, GDExtensionClassMethodInfo*, void>)Proc("classdb_register_extension_class_method");
        ClassdbRegisterExtensionClassProperty = (delegate* unmanaged[Cdecl]<void*, void*, GDExtensionPropertyInfo*, void*, void*, void>)Proc("classdb_register_extension_class_property");
        ClassdbRegisterExtensionClassSignal = (delegate* unmanaged[Cdecl]<void*, void*, void*, GDExtensionPropertyInfo*, long, void>)Proc("classdb_register_extension_class_signal");
        ClassdbUnregisterExtensionClass = (delegate* unmanaged[Cdecl]<void*, void*, void>)Proc("classdb_unregister_extension_class");
        ClassdbRegisterExtensionClassPropertyGroup = (delegate* unmanaged[Cdecl]<void*, void*, void*, void*, void>)Proc("classdb_register_extension_class_property_group");
        ClassdbRegisterExtensionClassPropertySubgroup = (delegate* unmanaged[Cdecl]<void*, void*, void*, void*, void>)Proc("classdb_register_extension_class_property_subgroup");
        ClassdbRegisterExtensionClassIntegerConstant = (delegate* unmanaged[Cdecl]<void*, void*, void*, void*, long, byte, void>)Proc("classdb_register_extension_class_integer_constant");
        MemAlloc2 = (delegate* unmanaged[Cdecl]<nuint, byte, void*>)Proc("mem_alloc2");
        MemFree2 = (delegate* unmanaged[Cdecl]<void*, byte, void>)Proc("mem_free2");

        RegisterMainLoopCallbacks = (delegate* unmanaged[Cdecl]<void*, GDExtensionMainLoopCallbacks*, void>)Proc("register_main_loop_callbacks");
        EditorAddPlugin = (delegate* unmanaged[Cdecl]<void*, void>)Proc("editor_add_plugin");
        EditorRemovePlugin = (delegate* unmanaged[Cdecl]<void*, void>)Proc("editor_remove_plugin");
        EditorHelpLoadXml = (delegate* unmanaged[Cdecl]<byte*, long, void>)Proc("editor_help_load_xml_from_utf8_chars_and_len");

        // Answered by the native library, not by Godot.
        byte* name = stackalloc byte[32];
        const string text = "godot_il2x_reload_services";
        for (int i = 0; i < text.Length; i++)
        {
            name[i] = (byte)text[i];
        }
        name[text.Length] = 0;
        ReloadServices = (void**)s_getProcAddress(name);
    }

    /// <summary>
    /// The name of the runtime as the native library chose it ("dotnet", "il2x"), or
    /// null when the native library is older than this function.
    /// </summary>
    internal static string? RuntimeName()
    {
        byte* name = stackalloc byte[24];
        const string text = "godot_il2x_runtime_name";
        for (int i = 0; i < text.Length; i++)
        {
            name[i] = (byte)text[i];
        }
        name[text.Length] = 0;
        var function = (delegate* unmanaged[Cdecl]<byte*>)s_getProcAddress(name);
        if (function == null)
        {
            return null;
        }
        byte* ascii = function();
        int length = 0;
        while (ascii[length] != 0)
        {
            length++;
        }
        return new string((sbyte*)ascii, 0, length);
    }

    internal static void* Proc(string name)
    {
        // Interface names are plain ASCII.
        byte* ascii = stackalloc byte[name.Length + 1];
        for (int i = 0; i < name.Length; i++)
        {
            ascii[i] = (byte)name[i];
        }
        ascii[name.Length] = 0;
        void* function = s_getProcAddress(ascii);
        if (function == null)
        {
            throw new InvalidOperationException("This Godot does not have the GDExtension function '" + name + "'. GodotIL2X needs Godot 4.8 or newer.");
        }
        return function;
    }
}
