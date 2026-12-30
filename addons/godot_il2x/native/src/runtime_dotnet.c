/* The runtime "dotnet": .NET 10, hosted inside Godot's process.
 *
 * nethost finds hostfxr, hostfxr starts the runtime with the settings of
 * GodotIL2X.Loader, and the loader (C#) loads the game's assembly and returns
 * the address of its godot_il2x_init. */
#include "godot_il2x.h"

#define NETHOST_USE_AS_STATIC
#include <coreclr_delegates.h>
#include <hostfxr.h>
#include <nethost.h>

#include <stdio.h>
#include <string.h>

/* GodotIL2X.Loader.Entry.LoadGame: paths and messages are UTF-8 on every platform.
 * Returns the address of godot_il2x_init, or NULL with the reason in r_error.
 * With p_reloadable the code can be let go and loaded again: the call lets go of what an
 * earlier call loaded, and r_services gets the table the C# code needs for that. */
typedef void *(CORECLR_DELEGATE_CALLTYPE *loader_load_game_fn)(const char *p_assembly_path, int32_t p_reloadable, void ***r_services, char *r_error, int32_t p_error_capacity);

#define LOADER_ASSEMBLY PSTR("GodotIL2X.Loader.dll")
#define LOADER_CONFIG PSTR("GodotIL2X.Loader.runtimeconfig.json")
#define LOADER_TYPE PSTR("GodotIL2X.Loader.Entry, GodotIL2X.Loader")
#define LOADER_METHOD PSTR("LoadGame")

/* The loader this process runs (a mark of the process, see gdil2x_mark_set). .NET keeps
 * the loader for the life of the process, so a later start takes the same file, also when
 * a build has written another loader since. The C# build of the editor reads the mark to
 * say that the editor has to be restarted for a new loader. */
#define LOADER_MARK "GODOT_IL2X_LOADER"

#define BUILD_HINT "Build the C# project first: run \"dotnet build\" in the project folder."

static GDExtensionInitializationFunction s_entry = NULL;

/* What hostfxr has to say when something fails, collected for Godot's error output. */
static char s_host_errors[2048];

static void HOSTFXR_CALLTYPE collect_host_error(const char_t *p_message) {
	char utf8[1024];
	if (!gdil2x_platform_path_to_utf8(p_message, utf8, sizeof(utf8))) {
		return;
	}
	size_t used = strlen(s_host_errors);
	snprintf(s_host_errors + used, sizeof(s_host_errors) - used, "%s\n", utf8);
}

static void to_utf8(const pchar *p_path, char *r_utf8, size_t p_capacity) {
	if (!gdil2x_platform_path_to_utf8(p_path, r_utf8, p_capacity)) {
		r_utf8[0] = '\0';
	}
}

static bool dotnet_start(void) {
	const pchar *managed_dir = gdil2x_managed_dir();
	pchar loader_path[GDIL2X_PATH_MAX];
	pchar config_path[GDIL2X_PATH_MAX];
	pchar game_path[GDIL2X_PATH_MAX];
	char utf8[GDIL2X_PATH_MAX * 3];

	/* 1. The files that must be there before .NET is started at all. */
	bool loader_runs = false;
	if (gdil2x_mark_get(LOADER_MARK, utf8, sizeof(utf8))) {
		/* .NET runs in this process already, with this loader. */
		loader_runs = gdil2x_platform_path_from_utf8(utf8, loader_path, GDIL2X_PATH_MAX) &&
				gdil2x_platform_resolve_path(loader_path, PSTR("../") LOADER_CONFIG, config_path, GDIL2X_PATH_MAX) &&
				gdil2x_platform_file_exists(loader_path) && gdil2x_platform_file_exists(config_path);
	}
	if (!loader_runs) {
		if (!gdil2x_platform_resolve_path(managed_dir, LOADER_ASSEMBLY, loader_path, GDIL2X_PATH_MAX) ||
				!gdil2x_platform_resolve_path(managed_dir, LOADER_CONFIG, config_path, GDIL2X_PATH_MAX)) {
			gdil2x_error("GodotIL2X: the path of the library is too long.");
			return false;
		}
		if (!gdil2x_platform_file_exists(loader_path) || !gdil2x_platform_file_exists(config_path)) {
			to_utf8(loader_path, utf8, sizeof(utf8));
			gdil2x_error("GodotIL2X: the C# loader is not built (%s). No C# class is available. " BUILD_HINT, utf8);
			return false;
		}
		/* .NET keeps the loader's file open for as long as the process runs. In a project
		 * it gets a copy, so that a build can write the loader while the editor or a game
		 * runs (see run_copy.c). */
		const pchar *sources[2] = { loader_path, config_path };
		pchar copies[2][GDIL2X_PATH_MAX];
		if (gdil2x_run_copy("loader", sources, 2, copies)) {
			memcpy(loader_path, copies[0], sizeof(loader_path));
			memcpy(config_path, copies[1], sizeof(config_path));
		}
	}

	const char *game_assembly = gdil2x_config_get("dotnet_assembly");
	if (game_assembly == NULL) {
		gdil2x_error("GodotIL2X: the game's C# assembly is not built. No C# class is available. " BUILD_HINT);
		return false;
	}
	pchar game_relative[GDIL2X_PATH_MAX];
	if (!gdil2x_platform_path_from_utf8(game_assembly, game_relative, GDIL2X_PATH_MAX) ||
			!gdil2x_platform_resolve_path(managed_dir, game_relative, game_path, GDIL2X_PATH_MAX)) {
		gdil2x_error("GodotIL2X: the path of the game's C# assembly is not usable: %s", game_assembly);
		return false;
	}
	to_utf8(game_path, utf8, sizeof(utf8));
	if (!gdil2x_platform_file_exists(game_path)) {
		gdil2x_error("GodotIL2X: the game's C# assembly is not built (%s). No C# class is available. " BUILD_HINT, utf8);
		return false;
	}

	/* The JIT compiler of .NET copies and clears values of 32 bytes and more (a Basis, a
	 * Transform3D, a Variant) with 256 bit registers, and does not clear their upper halves
	 * before it calls native code. Godot is built with SSE, and a processor runs SSE code
	 * several times slower while those halves are in use: a call such as Node3D.GetBasis
	 * took 120 ns instead of 37. With 128 bit registers there is nothing to clear. The
	 * runtime reads the variable when it starts; a value that is set already is kept.
	 * An ARM64 processor has 128 bit registers only, and nothing of this. */
#if defined(_M_X64) || defined(__x86_64__)
	gdil2x_platform_setenv_default("DOTNET_PreferredVectorBitWidth", "128");
#endif

	/* 2. Find and load hostfxr. */
	char_t hostfxr_path[GDIL2X_PATH_MAX];
	size_t hostfxr_path_size = GDIL2X_PATH_MAX;
	int found = get_hostfxr_path(hostfxr_path, &hostfxr_path_size, NULL);
	char dotnet_root[GDIL2X_PATH_MAX];
	if (found != 0 && gdil2x_platform_find_dotnet(dotnet_root, sizeof(dotnet_root))) {
		/* A .NET in a home folder is known to a terminal only, through a line in a shell's
		 * settings, and not to a Godot that was started from the desktop. The variable is
		 * for what this process starts as well: il2x and the game look for .NET the same way. */
		gdil2x_platform_setenv("DOTNET_ROOT", dotnet_root);
		hostfxr_path_size = GDIL2X_PATH_MAX;
		found = get_hostfxr_path(hostfxr_path, &hostfxr_path_size, NULL);
	}
	if (found != 0) {
		gdil2x_error("GodotIL2X: .NET was not found on this computer. No C# class is available. Install the .NET 10 runtime from https://dotnet.microsoft.com/download/dotnet/10.0");
		return false;
	}
	void *hostfxr = gdil2x_platform_load_library(hostfxr_path);
	if (hostfxr == NULL) {
		gdil2x_error("GodotIL2X: the .NET host library could not be loaded. No C# class is available.");
		return false;
	}
	hostfxr_initialize_for_runtime_config_fn initialize = (hostfxr_initialize_for_runtime_config_fn)gdil2x_platform_get_symbol(hostfxr, "hostfxr_initialize_for_runtime_config");
	hostfxr_get_runtime_delegate_fn get_delegate = (hostfxr_get_runtime_delegate_fn)gdil2x_platform_get_symbol(hostfxr, "hostfxr_get_runtime_delegate");
	hostfxr_close_fn close = (hostfxr_close_fn)gdil2x_platform_get_symbol(hostfxr, "hostfxr_close");
	hostfxr_set_error_writer_fn set_error_writer = (hostfxr_set_error_writer_fn)gdil2x_platform_get_symbol(hostfxr, "hostfxr_set_error_writer");
	if (initialize == NULL || get_delegate == NULL || close == NULL) {
		gdil2x_error("GodotIL2X: the .NET host library is too old. No C# class is available. Install the .NET 10 runtime.");
		return false;
	}

	/* 3. Start the runtime with the settings of the loader, and get the loader's method. */
	s_host_errors[0] = '\0';
	if (set_error_writer != NULL) {
		set_error_writer(collect_host_error);
	}
	hostfxr_handle context = NULL;
	loader_load_game_fn load_game = NULL;
	int32_t result = initialize(config_path, NULL, &context);
	if (result >= 0 && context != NULL) {
		load_assembly_and_get_function_pointer_fn load_assembly = NULL;
		result = get_delegate(context, hdt_load_assembly_and_get_function_pointer, (void **)&load_assembly);
		if (result >= 0 && load_assembly != NULL) {
			result = load_assembly(loader_path, LOADER_TYPE, LOADER_METHOD, UNMANAGEDCALLERSONLY_METHOD, NULL, (void **)&load_game);
		}
	}
	if (context != NULL) {
		close(context);
	}
	if (set_error_writer != NULL) {
		set_error_writer(NULL);
	}
	if (result < 0 || load_game == NULL) {
		gdil2x_error("GodotIL2X: .NET 10 could not be started (error 0x%08X). No C# class is available. Is the .NET 10 runtime installed?\n%s", (unsigned int)result, s_host_errors);
		return false;
	}
	char loader_utf8[GDIL2X_PATH_MAX * 3];
	to_utf8(loader_path, loader_utf8, sizeof(loader_utf8));
	gdil2x_mark_set(LOADER_MARK, loader_utf8);

	/* 4. The loader loads the game and hands back its entry method. */
	char error[2048];
	error[0] = '\0';
	/* In the editor the C# code is loaded so that it can be loaded again after a build.
	 * When Godot loads this library again, .NET is running already: hostfxr then gives
	 * the running runtime, and the loader, which stayed, lets go of the old code. */
	void **services = NULL;
	void *entry = load_game(utf8, gdil2x_in_editor() ? 1 : 0, &services, error, (int32_t)sizeof(error));
	gdil2x_set_reload_services(entry != NULL ? services : NULL);
	if (entry == NULL) {
		gdil2x_error("GodotIL2X: the game's C# assembly could not be loaded. No C# class is available.\n%s", error);
		return false;
	}
	s_entry = (GDExtensionInitializationFunction)entry;
	return true;
}

static GDExtensionInitializationFunction dotnet_get_entry(void) {
	return s_entry;
}

static void dotnet_stop(void) {
	/* .NET cannot be shut down or unloaded once it runs in a process. */
	s_entry = NULL;
}

const gdil2x_runtime gdil2x_runtime_dotnet = {
	"dotnet",
	dotnet_start,
	dotnet_get_entry,
	dotnet_stop,
};
