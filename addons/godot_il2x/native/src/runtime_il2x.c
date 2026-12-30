/* The runtime "il2x": the game's C# compiled to a native library by IL2X.
 *
 * To IL2X the game is a program built as a library. The library has the
 * function IL2X_Main, which starts the IL2X runtime and runs the program's
 * Main, and the game's methods may be called only while Main runs. So this
 * file starts one thread that calls IL2X_Main and stays in it. Main (C#,
 * ExtensionMain.ProgramMain) calls back to say that it runs, and then waits
 * until IL2X_Shutdown asks it to return.
 *
 * Nothing of .NET is touched on this path. */
#include "godot_il2x.h"

#include <stdio.h>
#include <string.h>

#ifdef _WIN32
#define IL2X_CALL __cdecl
#else
#define IL2X_CALL
#endif

typedef int(IL2X_CALL *il2x_main_fn)(int p_argc, char **p_argv);
typedef void(IL2X_CALL *il2x_shutdown_fn)(void);

/* How long Main may take to report that it runs, and to return when asked. */
#define START_TIMEOUT_MS 30000
#define STOP_TIMEOUT_MS 5000

#define STARTED_MARK "GODOT_IL2X_STARTED_IL2X"
#define PUBLISH_HINT "Build it first: in the editor with the runtime IL2X chosen, or with addons/godot_il2x/tools/publish.ps1 in the project folder."

static il2x_main_fn s_main = NULL;
static il2x_shutdown_fn s_shutdown = NULL;
static GDExtensionInitializationFunction s_entry = NULL;
static gdil2x_worker *s_worker = NULL;
static bool s_running = false;
static int s_main_result = 0;

/* Called by the program's Main, on the worker thread, when the game's methods may be called. */
static void IL2X_CALL program_ready(void) {
	gdil2x_platform_worker_set_ready(s_worker);
}

static void run_program(void *p_userdata) {
	(void)p_userdata;
	/* The arguments of the program: its name, then the address of program_ready as decimal text. */
	static char name[] = "godot_il2x_game";
	static char address[32];
	char *arguments[3] = { name, address, NULL };
	snprintf(address, sizeof(address), "%llu", (unsigned long long)(size_t)program_ready);
	s_main_result = s_main(2, arguments);
}

static bool il2x_start(void) {
	/* The editor loaded this library again (it does that when the file changed). The game
	 * library of IL2X is still in the process, and its program has ended: it cannot be
	 * started a second time. */
	char started[8];
	if (gdil2x_mark_get(STARTED_MARK, started, sizeof(started))) {
		gdil2x_error("GodotIL2X: the C# code runs on IL2X in this editor, and IL2X cannot load it a second time. No C# class is available until the editor is restarted.");
		return false;
	}
	const pchar *library_dir = gdil2x_library_dir();
	pchar game_path[GDIL2X_PATH_MAX];
	pchar game_relative[GDIL2X_PATH_MAX];
	char utf8[GDIL2X_PATH_MAX * 3];

	const char *setting = gdil2x_config_get("il2x_library");
	bool resolved;
	if (setting != NULL) {
		resolved = gdil2x_platform_path_from_utf8(setting, game_relative, GDIL2X_PATH_MAX) &&
				gdil2x_platform_resolve_path(library_dir, game_relative, game_path, GDIL2X_PATH_MAX);
	} else {
		/* In a project: the game library of the chosen compiler. */
		char target[80];
		gdil2x_target_name(&gdil2x_runtime_il2x, target, sizeof(target));
		resolved = gdil2x_game_library_path(target, GDIL2X_IL2X_GAME_LIBRARY, game_path);
	}
	if (!resolved) {
		gdil2x_error("GodotIL2X: the path of the game's IL2X library is not usable.");
		return false;
	}
	if (!gdil2x_platform_path_to_utf8(game_path, utf8, sizeof(utf8))) {
		utf8[0] = '\0';
	}
	if (!gdil2x_platform_file_exists(game_path)) {
		gdil2x_error("GodotIL2X: the game's IL2X library is not built (%s). No C# class is available. " PUBLISH_HINT, utf8);
		return false;
	}

	/* The system keeps the file of a library open while a program runs it. In a project
	 * the game runs a copy, so that the next publish can write the game library while a
	 * game still runs (see run_copy.c). */
	const pchar *sources[1] = { game_path };
	pchar copies[1][GDIL2X_PATH_MAX];
	if (gdil2x_run_copy("game", sources, 1, copies)) {
		memcpy(game_path, copies[0], sizeof(game_path));
	}

	/* The library is never unloaded: IL2X has no code for that. */
	void *library = gdil2x_platform_load_library(game_path);
	if (library == NULL) {
		gdil2x_error("GodotIL2X: the game's IL2X library could not be loaded (%s). No C# class is available.", utf8);
		return false;
	}
	s_main = (il2x_main_fn)gdil2x_platform_get_symbol(library, "IL2X_Main");
	s_shutdown = (il2x_shutdown_fn)gdil2x_platform_get_symbol(library, "IL2X_Shutdown");
	s_entry = (GDExtensionInitializationFunction)gdil2x_platform_get_symbol(library, "godot_il2x_init");
	if (s_main == NULL || s_shutdown == NULL || s_entry == NULL) {
		gdil2x_error("GodotIL2X: %s is not a game library of IL2X: it lacks IL2X_Main, IL2X_Shutdown or godot_il2x_init. No C# class is available. " PUBLISH_HINT, utf8);
		s_entry = NULL;
		return false;
	}

	s_worker = gdil2x_platform_worker_start(run_program, NULL);
	if (s_worker == NULL) {
		gdil2x_error("GodotIL2X: the thread for the IL2X runtime could not be started. No C# class is available.");
		s_entry = NULL;
		return false;
	}
	switch (gdil2x_platform_worker_wait_ready(s_worker, START_TIMEOUT_MS)) {
		case GDIL2X_WAIT_READY:
			s_running = true;
			gdil2x_mark_set(STARTED_MARK, "1");
			return true;
		case GDIL2X_WAIT_ENDED:
			gdil2x_error("GodotIL2X: the Main of the game's IL2X library returned %d without reporting that it runs. No C# class is available. The game's Main must call Godot.NativeInterop.ExtensionMain.ProgramMain; remove a Main of your own, or call it from there.", s_main_result);
			break;
		default:
			gdil2x_error("GodotIL2X: the game's IL2X library did not start within %d seconds. No C# class is available.", START_TIMEOUT_MS / 1000);
			break;
	}
	/* The program may not be called. The worker is left alone: nothing can be done about it. */
	s_entry = NULL;
	return false;
}

static GDExtensionInitializationFunction il2x_get_entry(void) {
	return s_entry;
}

static void il2x_stop(void) {
	s_entry = NULL;
	if (!s_running) {
		return;
	}
	s_running = false;
	/* From here on the program's Main sees Environment.HasShutdownStarted and returns. */
	s_shutdown();
	if (!gdil2x_platform_worker_wait_end(s_worker, STOP_TIMEOUT_MS)) {
		gdil2x_error("GodotIL2X: the game's IL2X library did not end within %d seconds. The process ends without waiting for it.", STOP_TIMEOUT_MS / 1000);
	}
}

const gdil2x_runtime gdil2x_runtime_il2x = {
	"il2x",
	il2x_start,
	il2x_get_entry,
	il2x_stop,
};
