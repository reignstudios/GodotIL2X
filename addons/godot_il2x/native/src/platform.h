/* Everything that differs between operating systems sits behind this header.
 * platform_windows.c and platform_posix.c (Linux, macOS) implement it. */
#ifndef GODOT_IL2X_PLATFORM_H
#define GODOT_IL2X_PLATFORM_H

#include <stdbool.h>
#include <stddef.h>

/* A path as the operating system and the .NET host want it:
 * UTF-16 on Windows, UTF-8 elsewhere. */
#ifdef _WIN32
#include <wchar.h>
typedef wchar_t pchar;
#define PSTR(text) L##text
#define GDIL2X_EXPORT __declspec(dllexport)
#else
typedef char pchar;
#define PSTR(text) text
#define GDIL2X_EXPORT __attribute__((visibility("default")))
#endif

#define GDIL2X_PATH_MAX 1024

/* Folder that holds this library, without a trailing separator. */
bool gdil2x_platform_library_dir(pchar *r_path, size_t p_capacity);

/* p_base joined with p_relative and made absolute; p_relative may already be absolute. */
bool gdil2x_platform_resolve_path(const pchar *p_base, const pchar *p_relative, pchar *r_path, size_t p_capacity);

bool gdil2x_platform_file_exists(const pchar *p_path);

/* Whole file as a NUL-terminated buffer the caller frees with free(), or NULL. */
char *gdil2x_platform_read_text_file(const pchar *p_path);

/* Whole file as it is, in a buffer the caller frees with free(), or NULL. */
void *gdil2x_platform_read_file(const pchar *p_path, size_t *r_size);

/* Makes a folder, and the folders above it that are missing. True when it is there. */
bool gdil2x_platform_make_dir(const pchar *p_path);

/* Puts a copy of a file at p_to. Nothing is written when a file of the same size is there
 * already. The copy appears whole or not at all, also when two programs make it at once. */
bool gdil2x_platform_copy_file(const pchar *p_from, const pchar *p_to);

/* Says that this process runs files of the folder, until it ends, so that no other program
 * removes it. Nothing to do on Windows, where a file that is open cannot be deleted. */
void gdil2x_platform_hold_folder(const pchar *p_folder);

/* Removes the folders in p_parent whose names start with p_prefix, with the files in them,
 * except the one named p_keep. A folder stays when a program runs files of it,
 * and when it was made in the last minute (another program may be about to use it). */
void gdil2x_platform_remove_folders(const pchar *p_parent, const pchar *p_prefix, const pchar *p_keep);

/* Value of an environment variable as UTF-8. False when it is not set or empty. */
bool gdil2x_platform_getenv(const char *p_name, char *r_value, size_t p_capacity);

/* Gives an environment variable of this process a value, unless it has one already. */
void gdil2x_platform_setenv_default(const char *p_name, const char *p_value);
/* Gives an environment variable of this process a value. */
void gdil2x_platform_setenv(const char *p_name, const char *p_value);

/* A number that no other running process has. */
unsigned long gdil2x_platform_process_id(void);

bool gdil2x_platform_path_from_utf8(const char *p_utf8, pchar *r_path, size_t p_capacity);
bool gdil2x_platform_path_to_utf8(const pchar *p_path, char *r_utf8, size_t p_capacity);

/* Shared libraries. */
void *gdil2x_platform_load_library(const pchar *p_path);
void *gdil2x_platform_get_symbol(void *p_library, const char *p_name);

/* The file name of a shared library: "name.dll", "libname.so", "libname.dylib". */
#ifdef _WIN32
#define GDIL2X_LIBRARY_NAME(name) PSTR(name) PSTR(".dll")
#elif defined(__APPLE__)
#define GDIL2X_LIBRARY_NAME(name) "lib" name ".dylib"
#else
#define GDIL2X_LIBRARY_NAME(name) "lib" name ".so"
#endif

/* The folder of a .NET that nethost does not know: the folder of the command dotnet on the
 * PATH, or ~/.dotnet, where Microsoft's install script puts it. False when there is none, and
 * always on Windows, where every installer registers its place. */
bool gdil2x_platform_find_dotnet(char *r_folder, size_t p_capacity);

/* The compiler IL2X uses on this system when none is named. The editor and the commands for
 * a terminal have the same choice (CSharpTargets.DefaultIl2xCompiler, godot_il2x.cs). On
 * macOS it is LLVM: what IL2X writes as C calls setjmp for every call from Godot, which is
 * slow there. */
#ifdef _WIN32
#define GDIL2X_DEFAULT_IL2X_COMPILER "msvc"
#elif defined(__APPLE__)
#define GDIL2X_DEFAULT_IL2X_COMPILER "llvm"
#else
#define GDIL2X_DEFAULT_IL2X_COMPILER "gcc"
#endif

/* A thread that runs one function, with a "ready" flag the function may raise.
 * Used for a runtime whose main function has to keep running on a thread of its own. */
typedef struct gdil2x_worker gdil2x_worker;
typedef void (*gdil2x_worker_function)(void *p_userdata);

typedef enum {
	GDIL2X_WAIT_READY, /* The flag was raised. */
	GDIL2X_WAIT_ENDED, /* The function returned. */
	GDIL2X_WAIT_TIMEOUT,
} gdil2x_wait_result;

/* NULL when the thread could not be started. A worker is never freed: there is one per process. */
gdil2x_worker *gdil2x_platform_worker_start(gdil2x_worker_function p_function, void *p_userdata);
/* May be called from the worker's own thread. */
void gdil2x_platform_worker_set_ready(gdil2x_worker *p_worker);
/* Waits until the flag is raised, the function returned or the time is up, whichever comes first. */
gdil2x_wait_result gdil2x_platform_worker_wait_ready(gdil2x_worker *p_worker, unsigned int p_timeout_ms);
/* True when the function returned within the time. */
bool gdil2x_platform_worker_wait_end(gdil2x_worker *p_worker, unsigned int p_timeout_ms);

#endif
