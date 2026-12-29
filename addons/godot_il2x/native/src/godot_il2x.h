/* Shared declarations of the GodotIL2X native library (the bootloader).
 *
 * The library does three things when Godot loads it: it reads its settings,
 * starts the chosen C# runtime, and passes Godot's three arguments on to the
 * C# method godot_il2x_init. From then on Godot and C# call each other directly. */
#ifndef GODOT_IL2X_H
#define GODOT_IL2X_H

#include <stdbool.h>
#include <stddef.h>
#include <stdint.h>

#include "gdextension_interface.h"
#include "platform.h"

/* ---- Output through Godot. UTF-8, printf style. ---- */

void gdil2x_print(const char *p_format, ...);
/* Goes to Godot's error output, and to the editor's error list. */
void gdil2x_error(const char *p_format, ...);

/* ---- Settings: "key = value" files, later files override earlier ones. ---- */

bool gdil2x_config_load(const pchar *p_path);
/* NULL when the key is not set. */
const char *gdil2x_config_get(const char *p_key);
void gdil2x_config_free(void);

/* Folder that holds this library, set before a runtime is started. */
const pchar *gdil2x_library_dir(void);

/* Copies of files of the C# side to run, in a project: a build can then write the files
 * themselves while a program runs them (see run_copy.c). p_kind names what the files are
 * ("loader"); r_copies gets the path of the copy of each file. False when this is not a
 * project, or a copy could not be made: the files are then run where they are. */
bool gdil2x_run_copy(const char *p_kind, const pchar *const *p_sources, int p_count, pchar (*r_copies)[GDIL2X_PATH_MAX]);

/* A note of this process to itself that outlives this library: the editor unloads the
 * library and loads it again after each build, and what a runtime did to the process
 * stays. It is an environment variable, with the number of the process in it, because a
 * game the editor starts gets the editor's variables and is another process. */
void gdil2x_mark_set(const char *p_name, const char *p_value);
/* False when this process has not set the mark. */
bool gdil2x_mark_get(const char *p_name, char *r_value, size_t p_capacity);

/* True inside Godot's editor (also when it only imports or exports), false in a game. */
bool gdil2x_in_editor(void);

/* A runtime that can load the game's C# code again while the editor runs gives a table
 * here, which the C# code asks for by the name "godot_il2x_reload_services". The table
 * belongs to the runtime and outlives this library. */
void gdil2x_set_reload_services(void **p_services);

/* ---- A C# runtime. One per runtime_<name>.c file. ---- */

typedef struct {
	/* The name used for "runtime = <name>" in godot_il2x.cfg. */
	const char *name;
	/* Starts the runtime and loads the game's C# code.
	 * Reports the reason itself through gdil2x_error and returns false on failure. */
	bool (*start)(void);
	/* The C# method godot_il2x_init of the game. Valid after start succeeded. */
	GDExtensionInitializationFunction (*get_entry)(void);
	/* Called once, after Godot deinitialized the extension. */
	void (*stop)(void);
} gdil2x_runtime;

extern const gdil2x_runtime gdil2x_runtime_dotnet;
extern const gdil2x_runtime gdil2x_runtime_il2x;

/* The game library of the runtime "il2x", next to this library unless the setting
 * "il2x_library" names another place. */
#define GDIL2X_IL2X_GAME_LIBRARY GDIL2X_LIBRARY_NAME("godot_il2x_game")

#endif
