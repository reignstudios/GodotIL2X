/* The runtime "nativeaot": the game's C# compiled to a native library by .NET itself
 * (Native AOT, "dotnet publish" with PublishAot).
 *
 * The library carries its own small .NET runtime, which starts by itself when the first
 * exported method is called. So there is nothing to host: this file loads the library and
 * takes its godot_il2x_init. No .NET has to be installed, and nothing of the loader or of
 * hostfxr is touched on this path. */
#include "godot_il2x.h"

#include <string.h>

#define STARTED_MARK "GODOT_IL2X_STARTED_NATIVEAOT"
#define PUBLISH_HINT "Build it first: in the editor with the runtime \".NET AOT\" chosen, or with addons/godot_il2x/tools/publish.ps1 -Runtime nativeaot in the project folder."

static GDExtensionInitializationFunction s_entry = NULL;

static bool nativeaot_start(void) {
	/* The editor loaded this library again. The game library is still in the process,
	 * with its classes registered once: it cannot be started a second time. */
	char started[8];
	if (gdil2x_mark_get(STARTED_MARK, started, sizeof(started))) {
		gdil2x_error("GodotIL2X: the C# code runs as a .NET AOT library in this editor, which cannot be loaded a second time. No C# class is available until the editor is restarted.");
		return false;
	}
	pchar game_path[GDIL2X_PATH_MAX];
	char utf8[GDIL2X_PATH_MAX * 3];
	if (!gdil2x_game_library_path("nativeaot", GDIL2X_NATIVEAOT_GAME_LIBRARY, game_path)) {
		gdil2x_error("GodotIL2X: the path of the game's .NET AOT library is not usable.");
		return false;
	}
	if (!gdil2x_platform_path_to_utf8(game_path, utf8, sizeof(utf8))) {
		utf8[0] = '\0';
	}
	if (!gdil2x_platform_file_exists(game_path)) {
		gdil2x_error("GodotIL2X: the game's .NET AOT library is not built (%s). No C# class is available. " PUBLISH_HINT, utf8);
		return false;
	}

	/* In a project the game runs a copy, so that the next publish can write the game
	 * library while a game still runs (see run_copy.c). */
	const pchar *sources[1] = { game_path };
	pchar copies[1][GDIL2X_PATH_MAX];
	if (gdil2x_run_copy("nativeaot", sources, 1, copies)) {
		memcpy(game_path, copies[0], sizeof(game_path));
	}

	/* The library is never unloaded: .NET has no code for that. */
	void *library = gdil2x_platform_load_library(game_path);
	if (library == NULL) {
		gdil2x_error("GodotIL2X: the game's .NET AOT library could not be loaded (%s). No C# class is available.", utf8);
		return false;
	}
	s_entry = (GDExtensionInitializationFunction)gdil2x_platform_get_symbol(library, "godot_il2x_init");
	if (s_entry == NULL) {
		gdil2x_error("GodotIL2X: %s is not a game library: it lacks godot_il2x_init. No C# class is available. " PUBLISH_HINT, utf8);
		return false;
	}
	gdil2x_mark_set(STARTED_MARK, "1");
	return true;
}

static GDExtensionInitializationFunction nativeaot_get_entry(void) {
	return s_entry;
}

static void nativeaot_stop(void) {
	/* The runtime inside the library ends with the process. */
	s_entry = NULL;
}

const gdil2x_runtime gdil2x_runtime_nativeaot = {
	"nativeaot",
	nativeaot_start,
	nativeaot_get_entry,
	nativeaot_stop,
};
