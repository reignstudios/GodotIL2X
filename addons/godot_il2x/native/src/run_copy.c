/* In a project, the files of the C# side that a build writes are not run where they are.
 *
 * A program that runs a file keeps it open: .NET the loader, the system the game library
 * of IL2X. On Windows nothing can write a file that is open so, and the editor builds
 * the game while it runs, and while a game it started earlier may still run. So the editor
 * and a game played from the project run copies, in <project>/.godot/godot_il2x/run, and
 * a build can always write the files in addons/godot_il2x/bin.
 *
 * A copy is in a folder named after what is in the files, so programs that run the same
 * build share one copy, and a copy is never written again. An exported game has no
 * project folder and runs its files where they are. */
#include "godot_il2x.h"

#include <stdio.h>
#include <stdlib.h>

#define RUN_FOLDER PSTR(".godot/godot_il2x/run")
/* How many folders above the library the project folder is looked for. */
#define MAX_LEVELS 16

static size_t path_length(const pchar *p_path) {
	size_t length = 0;
	while (p_path[length] != 0) {
		length++;
	}
	return length;
}

static bool path_equal(const pchar *p_a, const pchar *p_b) {
	size_t i = 0;
	while (p_a[i] != 0 && p_a[i] == p_b[i]) {
		i++;
	}
	return p_a[i] == p_b[i];
}

static void path_copy(pchar *r_to, const pchar *p_from) {
	size_t i = 0;
	while (p_from[i] != 0 && i < GDIL2X_PATH_MAX - 1) {
		r_to[i] = p_from[i];
		i++;
	}
	r_to[i] = 0;
}

/* The part of a path after its last separator. */
static const pchar *file_name(const pchar *p_path) {
	const pchar *name = p_path;
	for (size_t i = 0; p_path[i] != 0; i++) {
		if (p_path[i] == '/' || p_path[i] == '\\') {
			name = p_path + i + 1;
		}
	}
	return name;
}

/* The folder with project.godot above this library, when the library is the one of a
 * project: the .gdextension file is one folder up then. */
static bool project_dir(pchar *r_path) {
	pchar path[GDIL2X_PATH_MAX];
	pchar folder[GDIL2X_PATH_MAX];
	pchar above[GDIL2X_PATH_MAX];
	if (!gdil2x_platform_resolve_path(gdil2x_library_dir(), PSTR("../godot_il2x.gdextension"), path, GDIL2X_PATH_MAX) || !gdil2x_platform_file_exists(path)) {
		return false;
	}
	path_copy(folder, gdil2x_library_dir());
	for (int level = 0; level < MAX_LEVELS; level++) {
		if (!gdil2x_platform_resolve_path(folder, PSTR(".."), above, GDIL2X_PATH_MAX) || path_equal(above, folder)) {
			return false;
		}
		if (gdil2x_platform_resolve_path(above, PSTR("project.godot"), path, GDIL2X_PATH_MAX) && gdil2x_platform_file_exists(path)) {
			path_copy(r_path, above);
			return true;
		}
		path_copy(folder, above);
	}
	return false;
}

bool gdil2x_run_copy(const char *p_kind, const pchar *const *p_sources, int p_count, pchar (*r_copies)[GDIL2X_PATH_MAX]) {
	pchar project[GDIL2X_PATH_MAX];
	pchar run[GDIL2X_PATH_MAX];
	pchar folder[GDIL2X_PATH_MAX];
	pchar folder_name[96];
	pchar prefix[64];
	char text[96];
	if (!project_dir(project) || !gdil2x_platform_resolve_path(project, RUN_FOLDER, run, GDIL2X_PATH_MAX)) {
		return false;
	}

	/* What is in the files, as one number (FNV-1a). */
	uint64_t hash = 14695981039346656037ull;
	for (int i = 0; i < p_count; i++) {
		size_t size = 0;
		unsigned char *bytes = (unsigned char *)gdil2x_platform_read_file(p_sources[i], &size);
		if (bytes == NULL) {
			return false;
		}
		for (size_t b = 0; b < size; b++) {
			hash = (hash ^ bytes[b]) * 1099511628211ull;
		}
		/* So that two files do not count as one long file. */
		hash = (hash ^ 0xFF) * 1099511628211ull;
		free(bytes);
	}

	snprintf(text, sizeof(text), "%s-%016llx", p_kind, (unsigned long long)hash);
	if (!gdil2x_platform_path_from_utf8(text, folder_name, sizeof(folder_name) / sizeof(folder_name[0])) ||
			!gdil2x_platform_resolve_path(run, folder_name, folder, GDIL2X_PATH_MAX) ||
			!gdil2x_platform_make_dir(folder)) {
		return false;
	}
	for (int i = 0; i < p_count; i++) {
		if (path_length(folder) + path_length(file_name(p_sources[i])) + 2 > GDIL2X_PATH_MAX ||
				!gdil2x_platform_resolve_path(folder, file_name(p_sources[i]), r_copies[i], GDIL2X_PATH_MAX) ||
				!gdil2x_platform_copy_file(p_sources[i], r_copies[i])) {
			return false;
		}
	}

	/* The copies of earlier builds that no program runs any more. */
	snprintf(text, sizeof(text), "%s-", p_kind);
	if (gdil2x_platform_path_from_utf8(text, prefix, sizeof(prefix) / sizeof(prefix[0]))) {
		gdil2x_platform_remove_folders(run, prefix, folder_name);
	}
	return true;
}
