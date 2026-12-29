#include "godot_il2x.h"

#include <stdarg.h>
#include <stdio.h>
#include <string.h>

/* ---- Godot's interface: only what the bootloader itself needs. ---- */

/* Room for one String, StringName or Variant of any Godot build. */
typedef union {
	uint8_t bytes[64];
	void *pointer;
	double number;
} godot_value;

/* Hash of the utility function print in extension_api.json. */
#define PRINT_HASH 2648703342

static GDExtensionInterfacePrintError s_print_error = NULL;
static GDExtensionInterfaceStringNewWithUtf8Chars s_string_new_with_utf8_chars = NULL;
static GDExtensionVariantFromTypeConstructorFunc s_variant_from_string = NULL;
static GDExtensionInterfaceVariantDestroy s_variant_destroy = NULL;
static GDExtensionPtrDestructor s_string_destroy = NULL;
static GDExtensionPtrUtilityFunction s_print = NULL;

static void godot_setup(GDExtensionInterfaceGetProcAddress p_get_proc_address) {
	s_print_error = (GDExtensionInterfacePrintError)(void *)p_get_proc_address("print_error");
	s_string_new_with_utf8_chars = (GDExtensionInterfaceStringNewWithUtf8Chars)(void *)p_get_proc_address("string_new_with_utf8_chars");
	s_variant_destroy = (GDExtensionInterfaceVariantDestroy)(void *)p_get_proc_address("variant_destroy");

	GDExtensionInterfaceGetVariantFromTypeConstructor get_variant_from_type_constructor = (GDExtensionInterfaceGetVariantFromTypeConstructor)(void *)p_get_proc_address("get_variant_from_type_constructor");
	GDExtensionInterfaceVariantGetPtrDestructor variant_get_ptr_destructor = (GDExtensionInterfaceVariantGetPtrDestructor)(void *)p_get_proc_address("variant_get_ptr_destructor");
	GDExtensionInterfaceVariantGetPtrUtilityFunction variant_get_ptr_utility_function = (GDExtensionInterfaceVariantGetPtrUtilityFunction)(void *)p_get_proc_address("variant_get_ptr_utility_function");
	GDExtensionInterfaceStringNameNewWithLatin1Chars string_name_new_with_latin1_chars = (GDExtensionInterfaceStringNameNewWithLatin1Chars)(void *)p_get_proc_address("string_name_new_with_latin1_chars");

	if (get_variant_from_type_constructor != NULL) {
		s_variant_from_string = get_variant_from_type_constructor(GDEXTENSION_VARIANT_TYPE_STRING);
	}
	if (variant_get_ptr_destructor != NULL) {
		s_string_destroy = variant_get_ptr_destructor(GDEXTENSION_VARIANT_TYPE_STRING);
	}
	if (variant_get_ptr_utility_function != NULL && string_name_new_with_latin1_chars != NULL) {
		godot_value name;
		/* A static StringName needs no destructor. */
		string_name_new_with_latin1_chars(&name, "print", true);
		s_print = variant_get_ptr_utility_function(&name, PRINT_HASH);
	}
}

void gdil2x_print(const char *p_format, ...) {
	char text[2048];
	va_list arguments;
	va_start(arguments, p_format);
	vsnprintf(text, sizeof(text), p_format, arguments);
	va_end(arguments);

	if (s_print == NULL || s_string_new_with_utf8_chars == NULL || s_variant_from_string == NULL || s_variant_destroy == NULL || s_string_destroy == NULL) {
		printf("%s\n", text);
		return;
	}
	godot_value string;
	godot_value variant;
	godot_value result;
	s_string_new_with_utf8_chars(&string, text);
	s_variant_from_string(&variant, &string);
	GDExtensionConstTypePtr print_arguments[1] = { &variant };
	s_print(&result, print_arguments, 1);
	s_variant_destroy(&variant);
	s_string_destroy(&string);
}

void gdil2x_error(const char *p_format, ...) {
	char text[4096];
	va_list arguments;
	va_start(arguments, p_format);
	vsnprintf(text, sizeof(text), p_format, arguments);
	va_end(arguments);

	if (s_print_error == NULL) {
		fprintf(stderr, "GodotIL2X: %s\n", text);
		return;
	}
	s_print_error(text, "godot_il2x", "addons/godot_il2x", 0, true);
}

/* ---- Settings and the choice of runtime. ---- */

static const gdil2x_runtime *const s_runtimes[] = {
	&gdil2x_runtime_dotnet,
	&gdil2x_runtime_il2x,
};

static pchar s_library_dir[GDIL2X_PATH_MAX];
static const gdil2x_runtime *s_runtime = NULL;

const pchar *gdil2x_library_dir(void) {
	return s_library_dir;
}

static void load_settings(void) {
	pchar path[GDIL2X_PATH_MAX];
	/* In a project the library sits in addons/godot_il2x/bin and the settings one
	 * folder up, next to the .gdextension file. In an exported game the library sits
	 * next to the executable, and the folder above is none of ours.
	 * A file next to the library comes last, so it wins. */
	if (gdil2x_platform_resolve_path(s_library_dir, PSTR("../godot_il2x.gdextension"), path, GDIL2X_PATH_MAX) && gdil2x_platform_file_exists(path) &&
			gdil2x_platform_resolve_path(s_library_dir, PSTR("../godot_il2x.cfg"), path, GDIL2X_PATH_MAX)) {
		gdil2x_config_load(path);
	}
	if (gdil2x_platform_resolve_path(s_library_dir, PSTR("godot_il2x.cfg"), path, GDIL2X_PATH_MAX)) {
		gdil2x_config_load(path);
	}
	/* Written by the build of the game: what was built and where it is. */
	if (gdil2x_platform_resolve_path(s_library_dir, PSTR("godot_il2x_game.cfg"), path, GDIL2X_PATH_MAX)) {
		gdil2x_config_load(path);
	}
}

static const gdil2x_runtime *choose_runtime(void) {
	char from_environment[64];
	const char *name = gdil2x_config_get("runtime");
	if (gdil2x_platform_getenv("GODOT_IL2X_RUNTIME", from_environment, sizeof(from_environment))) {
		name = from_environment;
	}
	if (name == NULL) {
		/* No setting: an exported game says which runtime it is for by the files it has.
		 * The game library of IL2X next to this library means IL2X. */
		pchar path[GDIL2X_PATH_MAX];
		if (gdil2x_platform_resolve_path(s_library_dir, GDIL2X_IL2X_GAME_LIBRARY, path, GDIL2X_PATH_MAX) && gdil2x_platform_file_exists(path)) {
			return &gdil2x_runtime_il2x;
		}
		gdil2x_error("GodotIL2X: no runtime is chosen. Set \"runtime = dotnet\" or \"runtime = il2x\" in godot_il2x.cfg (in a project: addons/godot_il2x/godot_il2x.cfg; in an exported game: next to the executable).");
		return NULL;
	}
	size_t count = sizeof(s_runtimes) / sizeof(s_runtimes[0]);
	for (size_t i = 0; i < count; i++) {
		if (strcmp(s_runtimes[i]->name, name) == 0) {
			return s_runtimes[i];
		}
	}
	gdil2x_error("GodotIL2X: the runtime \"%s\" is not known to this build of the library.", name);
	return NULL;
}

/* ---- What Godot gets when there is no C# to run: an extension that does nothing. ---- */

static void initialize_nothing(void *p_userdata, GDExtensionInitializationLevel p_level) {
	(void)p_userdata;
	(void)p_level;
}

static void set_empty_initialization(GDExtensionInitialization *r_initialization) {
	r_initialization->minimum_initialization_level = GDEXTENSION_INITIALIZATION_SCENE;
	r_initialization->userdata = NULL;
	r_initialization->initialize = initialize_nothing;
	r_initialization->deinitialize = initialize_nothing;
}

/* ---- The C# side's deinitialize is wrapped, so the runtime is stopped after the last level.
 * Godot deinitializes every level down to core, whatever the minimum level is. ---- */

static GDExtensionDeinitializeCallback s_managed_deinitialize = NULL;

static void deinitialize_and_stop(void *p_userdata, GDExtensionInitializationLevel p_level) {
	if (s_managed_deinitialize != NULL) {
		s_managed_deinitialize(p_userdata, p_level);
	}
	if (p_level == GDEXTENSION_INITIALIZATION_CORE && s_runtime != NULL) {
		s_runtime->stop();
		s_runtime = NULL;
		gdil2x_config_free();
	}
}

/* ---- What the bootloader tells the C# side. ----
 *
 * The C# side gets Godot's interface through one function that finds interface
 * functions by name. The bootloader answers one name of its own in front of it,
 * so the entry method keeps the signature of a GDExtension initialization function. */

static GDExtensionInterfaceGetProcAddress s_godot_get_proc_address = NULL;
static const char *s_runtime_name = "";

/* The name of the runtime that runs the C# code: "dotnet", "il2x", ... */
static const char *runtime_name(void) {
	return s_runtime_name;
}

static GDExtensionInterfaceFunctionPtr get_proc_address(const char *p_function_name) {
	if (strcmp(p_function_name, "godot_il2x_runtime_name") == 0) {
		return (GDExtensionInterfaceFunctionPtr)runtime_name;
	}
	return s_godot_get_proc_address(p_function_name);
}

/* ---- The entry point named in godot_il2x.gdextension. ---- */

GDIL2X_EXPORT GDExtensionBool godot_il2x_entry(GDExtensionInterfaceGetProcAddress p_get_proc_address, GDExtensionClassLibraryPtr p_library, GDExtensionInitialization *r_initialization) {
	godot_setup(p_get_proc_address);
	/* Whatever goes wrong below, Godot keeps running: it gets an extension that does nothing. */
	set_empty_initialization(r_initialization);

	GDExtensionInterfaceGetGodotVersion2 get_godot_version2 = (GDExtensionInterfaceGetGodotVersion2)(void *)p_get_proc_address("get_godot_version2");
	if (get_godot_version2 == NULL) {
		gdil2x_error("GodotIL2X needs Godot 4.8 or newer.");
		return true;
	}
	GDExtensionGodotVersion2 version;
	get_godot_version2(&version);

	if (!gdil2x_platform_library_dir(s_library_dir, GDIL2X_PATH_MAX)) {
		gdil2x_error("GodotIL2X: could not find the folder of its own library.");
		return true;
	}
	load_settings();
	const gdil2x_runtime *runtime = choose_runtime();
	if (runtime == NULL) {
		return true;
	}
	gdil2x_print("GodotIL2X: %s, runtime: %s", version.string, runtime->name);

	if (!runtime->start()) {
		return true;
	}
	GDExtensionInitializationFunction entry = runtime->get_entry();
	if (entry == NULL) {
		runtime->stop();
		return true;
	}
	s_godot_get_proc_address = p_get_proc_address;
	s_runtime_name = runtime->name;
	if (!entry(get_proc_address, p_library, r_initialization)) {
		gdil2x_error("GodotIL2X: the C# method godot_il2x_init reported a failure.");
		set_empty_initialization(r_initialization);
		runtime->stop();
		return true;
	}

	s_runtime = runtime;
	s_managed_deinitialize = r_initialization->deinitialize;
	r_initialization->deinitialize = deinitialize_and_stop;
	return true;
}
