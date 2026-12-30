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
/* Hash of Engine.is_editor_hint in extension_api.json. */
#define IS_EDITOR_HINT_HASH 36873697

static GDExtensionInterfacePrintError s_print_error = NULL;
static GDExtensionInterfaceStringNewWithUtf8Chars s_string_new_with_utf8_chars = NULL;
static GDExtensionVariantFromTypeConstructorFunc s_variant_from_string = NULL;
static GDExtensionInterfaceVariantDestroy s_variant_destroy = NULL;
static GDExtensionPtrDestructor s_string_destroy = NULL;
static GDExtensionPtrUtilityFunction s_print = NULL;
static bool s_in_editor = false;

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

	/* Engine.is_editor_hint(): Godot has set it before it loads the first extension. */
	GDExtensionInterfaceGlobalGetSingleton global_get_singleton = (GDExtensionInterfaceGlobalGetSingleton)(void *)p_get_proc_address("global_get_singleton");
	GDExtensionInterfaceClassdbGetMethodBind classdb_get_method_bind = (GDExtensionInterfaceClassdbGetMethodBind)(void *)p_get_proc_address("classdb_get_method_bind");
	GDExtensionInterfaceObjectMethodBindPtrcall object_method_bind_ptrcall = (GDExtensionInterfaceObjectMethodBindPtrcall)(void *)p_get_proc_address("object_method_bind_ptrcall");
	s_in_editor = false;
	if (global_get_singleton != NULL && classdb_get_method_bind != NULL && object_method_bind_ptrcall != NULL && string_name_new_with_latin1_chars != NULL) {
		godot_value class_name;
		godot_value method_name;
		string_name_new_with_latin1_chars(&class_name, "Engine", true);
		string_name_new_with_latin1_chars(&method_name, "is_editor_hint", true);
		GDExtensionObjectPtr engine = global_get_singleton(&class_name);
		GDExtensionMethodBindPtr method = classdb_get_method_bind(&class_name, &method_name, IS_EDITOR_HINT_HASH);
		if (engine != NULL && method != NULL) {
			godot_value result;
			result.bytes[0] = 0;
			object_method_bind_ptrcall(method, engine, NULL, &result);
			s_in_editor = result.bytes[0] != 0;
		}
	}
}

bool gdil2x_in_editor(void) {
	return s_in_editor;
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

/* ---- Marks of this process. ---- */

void gdil2x_mark_set(const char *p_name, const char *p_value) {
	char text[GDIL2X_PATH_MAX * 3 + 32];
	snprintf(text, sizeof(text), "%lu|%s", gdil2x_platform_process_id(), p_value);
	gdil2x_platform_setenv(p_name, text);
}

bool gdil2x_mark_get(const char *p_name, char *r_value, size_t p_capacity) {
	char text[GDIL2X_PATH_MAX * 3 + 32];
	char mine[32];
	if (!gdil2x_platform_getenv(p_name, text, sizeof(text))) {
		return false;
	}
	int length = snprintf(mine, sizeof(mine), "%lu|", gdil2x_platform_process_id());
	if (strncmp(text, mine, (size_t)length) != 0) {
		/* The mark of the process that started this one. */
		return false;
	}
	snprintf(r_value, p_capacity, "%s", text + length);
	return true;
}

/* ---- Settings and the choice of runtime. ---- */

static const gdil2x_runtime *const s_runtimes[] = {
	&gdil2x_runtime_dotnet,
	&gdil2x_runtime_dotnet_self_contained,
	&gdil2x_runtime_il2x,
	&gdil2x_runtime_nativeaot,
};

static pchar s_library_dir[GDIL2X_PATH_MAX];
static pchar s_managed_dir[GDIL2X_PATH_MAX];
static const gdil2x_runtime *s_runtime = NULL;

const pchar *gdil2x_library_dir(void) {
	return s_library_dir;
}

const pchar *gdil2x_managed_dir(void) {
	return s_managed_dir;
}

static void load_settings(void) {
	pchar path[GDIL2X_PATH_MAX];
	memcpy(s_managed_dir, s_library_dir, sizeof(s_managed_dir));
#ifdef __APPLE__
	/* An exported app: this library is in Contents/Frameworks, where macOS allows signed
	 * code only. The files of .NET are no code to it, so they are among the resources. */
	pchar resources[GDIL2X_PATH_MAX];
	if (gdil2x_platform_resolve_path(s_library_dir, PSTR("../Resources/GodotIL2X"), resources, GDIL2X_PATH_MAX) &&
			gdil2x_platform_resolve_path(resources, PSTR("godot_il2x.cfg"), path, GDIL2X_PATH_MAX) && gdil2x_config_load(path)) {
		memcpy(s_managed_dir, resources, sizeof(s_managed_dir));
	}
#endif
	/* In a project the library sits in addons/godot_il2x/bin and the settings one
	 * folder up, next to the .gdextension file. In an exported game the library sits
	 * next to the executable, and the folder above is none of ours.
	 * A file next to the library comes last, so it wins. */
	if (gdil2x_platform_resolve_path(s_library_dir, PSTR("../godot_il2x.gdextension"), path, GDIL2X_PATH_MAX) && gdil2x_platform_file_exists(path) &&
			gdil2x_platform_resolve_path(s_library_dir, PSTR("../godot_il2x.cfg"), path, GDIL2X_PATH_MAX)) {
		gdil2x_config_load(path);
	}
	/* What the person at this computer chose in the editor's GodotIL2X menu: the runtime
	 * and the compiler of the game. It is in .godot, which is not shared through git, and
	 * wins over the settings of the project. */
	pchar project[GDIL2X_PATH_MAX];
	if (gdil2x_project_dir(project) && gdil2x_platform_resolve_path(project, PSTR(".godot/godot_il2x/local.cfg"), path, GDIL2X_PATH_MAX)) {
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

const char *gdil2x_setting(const char *p_key, const char *p_environment_variable) {
	static char from_environment[256];
	if (p_environment_variable != NULL && gdil2x_platform_getenv(p_environment_variable, from_environment, sizeof(from_environment))) {
		return from_environment;
	}
	return gdil2x_config_get(p_key);
}

const char *gdil2x_il2x_compiler(void) {
	const char *compiler = gdil2x_setting("il2x_compiler", "GODOT_IL2X_COMPILER");
	return compiler != NULL && compiler[0] != '\0' ? compiler : GDIL2X_DEFAULT_IL2X_COMPILER;
}

void gdil2x_target_name(const gdil2x_runtime *p_runtime, char *r_name, size_t p_capacity) {
	pchar project[GDIL2X_PATH_MAX];
	if (strcmp(p_runtime->name, "il2x") == 0 && gdil2x_project_dir(project)) {
		snprintf(r_name, p_capacity, "il2x-%s", gdil2x_il2x_compiler());
	} else {
		snprintf(r_name, p_capacity, "%s", p_runtime->name);
	}
}

bool gdil2x_game_library_path(const char *p_target, const pchar *p_file, pchar *r_path) {
	pchar project[GDIL2X_PATH_MAX];
	pchar folder[GDIL2X_PATH_MAX];
	pchar target[GDIL2X_PATH_MAX];
	char relative[160];
	if (!gdil2x_project_dir(project)) {
		return gdil2x_platform_resolve_path(s_library_dir, p_file, r_path, GDIL2X_PATH_MAX);
	}
	snprintf(relative, sizeof(relative), "game/%s", p_target);
	return gdil2x_platform_path_from_utf8(relative, target, GDIL2X_PATH_MAX) &&
			gdil2x_platform_resolve_path(s_library_dir, target, folder, GDIL2X_PATH_MAX) &&
			gdil2x_platform_resolve_path(folder, p_file, r_path, GDIL2X_PATH_MAX);
}

static const gdil2x_runtime *find_runtime(const char *p_name) {
	size_t count = sizeof(s_runtimes) / sizeof(s_runtimes[0]);
	for (size_t i = 0; i < count; i++) {
		if (strcmp(s_runtimes[i]->name, p_name) == 0) {
			return s_runtimes[i];
		}
	}
	gdil2x_error("GodotIL2X: the runtime \"%s\" is not known to this build of the library.", p_name);
	return NULL;
}

/* The runtime of the game: the setting "runtime", or what the files of an exported game say. */
static const gdil2x_runtime *choose_game_runtime(void) {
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
		if (gdil2x_platform_resolve_path(s_library_dir, GDIL2X_NATIVEAOT_GAME_LIBRARY, path, GDIL2X_PATH_MAX) && gdil2x_platform_file_exists(path)) {
			return &gdil2x_runtime_nativeaot;
		}
		gdil2x_error("GodotIL2X: no runtime is chosen. Set \"runtime = dotnet\", \"runtime = dotnet-selfcontained\", \"runtime = nativeaot\" or \"runtime = il2x\" in godot_il2x.cfg (in a project: addons/godot_il2x/godot_il2x.cfg; in an exported game: next to the executable).");
		return NULL;
	}
	return find_runtime(name);
}

/* The runtime of the editor. It is .NET whatever the game runs on, because the editor
 * loads the C# code again after a build and only .NET can let go of the code it loaded.
 * The setting "editor_runtime" names another one; the editor then needs a restart after
 * each build. */
static const gdil2x_runtime *choose_editor_runtime(void) {
	char from_environment[64];
	const char *name = gdil2x_config_get("editor_runtime");
	if (gdil2x_platform_getenv("GODOT_IL2X_EDITOR_RUNTIME", from_environment, sizeof(from_environment))) {
		name = from_environment;
	}
	if (name == NULL) {
		return &gdil2x_runtime_dotnet;
	}
	return find_runtime(name);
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
static void **s_reload_services = NULL;

/* The name of the runtime that runs the C# code: "dotnet", "il2x", ... */
static const char *runtime_name(void) {
	return s_runtime_name;
}

void gdil2x_set_reload_services(void **p_services) {
	s_reload_services = p_services;
}

static GDExtensionInterfaceFunctionPtr get_proc_address(const char *p_function_name) {
	if (strcmp(p_function_name, "godot_il2x_runtime_name") == 0) {
		return (GDExtensionInterfaceFunctionPtr)(void *)runtime_name;
	}
	if (strcmp(p_function_name, "godot_il2x_reload_services") == 0) {
		/* Not a function: the table of a runtime that can load the C# code again, or NULL. */
		return (GDExtensionInterfaceFunctionPtr)(void *)s_reload_services;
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
	const gdil2x_runtime *runtime = s_in_editor ? choose_editor_runtime() : choose_game_runtime();
	if (runtime == NULL) {
		return true;
	}
	const char *game_runtime = gdil2x_config_get("runtime");
	char game_runtime_from_environment[64];
	if (gdil2x_platform_getenv("GODOT_IL2X_RUNTIME", game_runtime_from_environment, sizeof(game_runtime_from_environment))) {
		game_runtime = game_runtime_from_environment;
	}
	char target[80];
	gdil2x_target_name(runtime, target, sizeof(target));
	if (s_in_editor && game_runtime != NULL && strcmp(game_runtime, runtime->name) != 0) {
		if (strcmp(game_runtime, "il2x") == 0) {
			gdil2x_print("GodotIL2X: %s, runtime: %s in the editor, il2x (%s) for the game", version.string, runtime->name, gdil2x_il2x_compiler());
		} else {
			gdil2x_print("GodotIL2X: %s, runtime: %s in the editor, %s for the game", version.string, runtime->name, game_runtime);
		}
	} else if (strncmp(target, "il2x-", 5) == 0) {
		gdil2x_print("GodotIL2X: %s, runtime: %s (%s)", version.string, runtime->name, target + 5);
	} else {
		gdil2x_print("GodotIL2X: %s, runtime: %s", version.string, runtime->name);
	}
	/* For the game's own code and the tests: what this process runs. */
	gdil2x_mark_set("GODOT_IL2X_TARGET", target);

	if (!runtime->start()) {
		return true;
	}
	GDExtensionInitializationFunction entry = runtime->get_entry();
	if (entry == NULL) {
		runtime->stop();
		return true;
	}
	s_godot_get_proc_address = p_get_proc_address;
	/* The .NET that comes with a game is .NET to the C# code (CSharpRuntime.Name). */
	s_runtime_name = runtime == &gdil2x_runtime_dotnet_self_contained ? gdil2x_runtime_dotnet.name : runtime->name;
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
