/* Everything that differs between operating systems sits behind this header.
 * One platform_<os>.c file implements it. Windows is the only one so far. */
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

/* Value of an environment variable as UTF-8. False when it is not set or empty. */
bool gdil2x_platform_getenv(const char *p_name, char *r_value, size_t p_capacity);

/* Gives an environment variable of this process a value, unless it has one already. */
void gdil2x_platform_setenv_default(const char *p_name, const char *p_value);
/* Gives an environment variable of this process a value. */
void gdil2x_platform_setenv(const char *p_name, const char *p_value);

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
