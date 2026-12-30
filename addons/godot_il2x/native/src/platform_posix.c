/* Linux and macOS. See platform.h for what each function does. */
#ifndef _WIN32

#if !defined(_GNU_SOURCE) && !defined(__APPLE__)
#define _GNU_SOURCE /* dladdr */
#endif

#include "platform.h"

#include <dirent.h>
#include <dlfcn.h>
#include <errno.h>
#include <fcntl.h>
#include <limits.h>
#include <pthread.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/file.h>
#include <sys/stat.h>
#include <sys/time.h>
#include <time.h>
#include <unistd.h>

/* A program that runs the files of a folder in .godot/godot_il2x/run holds a shared lock on
 * this file in it. Unlike on Windows, a file that is in use can be deleted here. */
#define LOCK_FILE "in_use.lock"

/* Any address inside this library identifies it. */
static const int s_anchor = 0;

/* Takes "." and ".." out of an absolute path, without looking at the disk. */
static void normalize(char *p_path) {
	char *out = p_path;
	const char *in = p_path;
	while (*in != '\0') {
		while (*in == '/') {
			in++;
		}
		size_t length = strcspn(in, "/");
		if (length == 0) {
			break;
		}
		if (length == 1 && in[0] == '.') {
			/* Nothing. */
		} else if (length == 2 && in[0] == '.' && in[1] == '.') {
			while (out > p_path && *--out != '/') {
			}
		} else {
			*out++ = '/';
			memmove(out, in, length);
			out += length;
		}
		in += length;
	}
	if (out == p_path) {
		*out++ = '/';
	}
	*out = '\0';
}

/* "folder/name". False when it does not fit. */
static bool join(char *r_path, size_t p_capacity, const char *p_folder, const char *p_name) {
	int length = snprintf(r_path, p_capacity, "%s/%s", p_folder, p_name);
	return length >= 0 && (size_t)length < p_capacity;
}

bool gdil2x_platform_library_dir(pchar *r_path, size_t p_capacity) {
	Dl_info info;
	if (dladdr(&s_anchor, &info) == 0 || info.dli_fname == NULL) {
		return false;
	}
	char base[GDIL2X_PATH_MAX];
	if (info.dli_fname[0] == '/') {
		base[0] = '\0';
	} else if (getcwd(base, sizeof(base)) == NULL) {
		return false;
	}
	if (!join(r_path, p_capacity, base, info.dli_fname)) {
		return false;
	}
	normalize(r_path);
	char *last = strrchr(r_path, '/');
	if (last == NULL || last == r_path) {
		return false;
	}
	*last = '\0';
	return true;
}

bool gdil2x_platform_resolve_path(const pchar *p_base, const pchar *p_relative, pchar *r_path, size_t p_capacity) {
	char joined[GDIL2X_PATH_MAX * 2];
	if (!join(joined, sizeof(joined), p_relative[0] == '/' ? "" : p_base, p_relative)) {
		return false;
	}
	normalize(joined);
	size_t size = strlen(joined) + 1;
	if (size > p_capacity) {
		return false;
	}
	memcpy(r_path, joined, size);
	return true;
}

bool gdil2x_platform_file_exists(const pchar *p_path) {
	struct stat data;
	return stat(p_path, &data) == 0 && S_ISREG(data.st_mode);
}

void *gdil2x_platform_read_file(const pchar *p_path, size_t *r_size) {
	struct stat data;
	if (stat(p_path, &data) != 0 || !S_ISREG(data.st_mode)) {
		return NULL;
	}
	FILE *file = fopen(p_path, "rb");
	if (file == NULL) {
		return NULL;
	}
	char *bytes = (char *)malloc((size_t)data.st_size + 1);
	if (bytes != NULL) {
		*r_size = fread(bytes, 1, (size_t)data.st_size, file);
		bytes[*r_size] = '\0';
	}
	fclose(file);
	return bytes;
}

char *gdil2x_platform_read_text_file(const pchar *p_path) {
	size_t size = 0;
	return (char *)gdil2x_platform_read_file(p_path, &size);
}

bool gdil2x_platform_make_dir(const pchar *p_path) {
	struct stat data;
	if (stat(p_path, &data) == 0) {
		return S_ISDIR(data.st_mode);
	}
	char above[GDIL2X_PATH_MAX];
	if (strlen(p_path) >= sizeof(above)) {
		return false;
	}
	strcpy(above, p_path);
	char *last = strrchr(above, '/');
	if (last != NULL && last != above) {
		*last = '\0';
		if (!gdil2x_platform_make_dir(above)) {
			return false;
		}
	}
	return mkdir(p_path, 0777) == 0 || errno == EEXIST;
}

bool gdil2x_platform_copy_file(const pchar *p_from, const pchar *p_to) {
	struct stat from;
	struct stat to;
	if (stat(p_from, &from) != 0 || !S_ISREG(from.st_mode)) {
		return false;
	}
	if (stat(p_to, &to) == 0 && to.st_size == from.st_size) {
		return true;
	}
	/* Under a name of this process first, then renamed: no program ever sees half a file. */
	char temporary[GDIL2X_PATH_MAX + 32];
	snprintf(temporary, sizeof(temporary), "%s.%lu.tmp", p_to, gdil2x_platform_process_id());
	size_t size = 0;
	void *bytes = gdil2x_platform_read_file(p_from, &size);
	if (bytes == NULL) {
		return false;
	}
	bool copied = false;
	int file = open(temporary, O_WRONLY | O_CREAT | O_TRUNC | O_CLOEXEC, from.st_mode & 0777);
	if (file >= 0) {
		size_t written = 0;
		while (written < size) {
			ssize_t count = write(file, (const char *)bytes + written, size - written);
			if (count < 0 && errno == EINTR) {
				continue;
			}
			if (count <= 0) {
				break;
			}
			written += (size_t)count;
		}
		copied = close(file) == 0 && written == size && rename(temporary, p_to) == 0;
		if (!copied) {
			unlink(temporary);
		}
	}
	free(bytes);
	return copied;
}

void gdil2x_platform_hold_folder(const pchar *p_folder) {
	char path[GDIL2X_PATH_MAX];
	if (!join(path, sizeof(path), p_folder, LOCK_FILE)) {
		return;
	}
	/* Kept open, and with it the lock, until the process ends. A program that this one
	 * starts does not get it. */
	int file = open(path, O_RDWR | O_CREAT | O_CLOEXEC, 0666);
	if (file >= 0 && flock(file, LOCK_SH | LOCK_NB) != 0) {
		close(file);
	}
}

/* Deletes a folder with the files in it, unless a program holds it. */
static void remove_folder(const char *p_folder) {
	char path[GDIL2X_PATH_MAX];
	if (!join(path, sizeof(path), p_folder, LOCK_FILE)) {
		return;
	}
	int lock = open(path, O_RDWR | O_CREAT | O_CLOEXEC, 0666);
	if (lock < 0) {
		return;
	}
	if (flock(lock, LOCK_EX | LOCK_NB) == 0) {
		DIR *folder = opendir(p_folder);
		if (folder != NULL) {
			struct dirent *entry;
			while ((entry = readdir(folder)) != NULL) {
				if (strcmp(entry->d_name, ".") != 0 && strcmp(entry->d_name, "..") != 0 && join(path, sizeof(path), p_folder, entry->d_name)) {
					unlink(path);
				}
			}
			closedir(folder);
		}
		rmdir(p_folder);
	}
	close(lock);
}

void gdil2x_platform_remove_folders(const pchar *p_parent, const pchar *p_prefix, const pchar *p_keep) {
	DIR *parent = opendir(p_parent);
	if (parent == NULL) {
		return;
	}
	time_t now = time(NULL);
	struct dirent *entry;
	while ((entry = readdir(parent)) != NULL) {
		char path[GDIL2X_PATH_MAX];
		struct stat data;
		if (strncmp(entry->d_name, p_prefix, strlen(p_prefix)) != 0 || strcmp(entry->d_name, p_keep) == 0 ||
				!join(path, sizeof(path), p_parent, entry->d_name)) {
			continue;
		}
		/* The time a file was last added is the time the folder was made. */
		if (stat(path, &data) != 0 || !S_ISDIR(data.st_mode) || now < data.st_mtime + 60) {
			continue;
		}
		remove_folder(path);
	}
	closedir(parent);
}

bool gdil2x_platform_getenv(const char *p_name, char *r_value, size_t p_capacity) {
	const char *value = getenv(p_name);
	if (value == NULL || value[0] == '\0' || strlen(value) >= p_capacity) {
		return false;
	}
	strcpy(r_value, value);
	return true;
}

static bool is_dotnet(const char *p_folder) {
	char path[GDIL2X_PATH_MAX];
	return p_folder[0] == '/' && join(path, sizeof(path), p_folder, "host/fxr") && access(path, F_OK) == 0;
}

bool gdil2x_platform_find_dotnet(char *r_folder, size_t p_capacity) {
	const char *path = getenv("PATH");
	while (path != NULL && path[0] != '\0') {
		const char *end = strchr(path, ':');
		size_t length = end != NULL ? (size_t)(end - path) : strlen(path);
		char folder[GDIL2X_PATH_MAX];
		char command[GDIL2X_PATH_MAX];
		char real[PATH_MAX];
		if (length > 0 && length < sizeof(folder)) {
			memcpy(folder, path, length);
			folder[length] = '\0';
			/* The command may be a link into the folder of .NET. */
			if (join(command, sizeof(command), folder, "dotnet") && realpath(command, real) != NULL) {
				*strrchr(real, '/') = '\0';
				if (is_dotnet(real) && strlen(real) < p_capacity) {
					strcpy(r_folder, real);
					return true;
				}
			}
		}
		path = end != NULL ? end + 1 : NULL;
	}
	const char *home = getenv("HOME");
	return home != NULL && join(r_folder, p_capacity, home, ".dotnet") && is_dotnet(r_folder);
}

void gdil2x_platform_setenv_default(const char *p_name, const char *p_value) {
	setenv(p_name, p_value, 0);
}

void gdil2x_platform_setenv(const char *p_name, const char *p_value) {
	setenv(p_name, p_value, 1);
}

unsigned long gdil2x_platform_process_id(void) {
	return (unsigned long)getpid();
}

static bool copy_text(const char *p_from, char *r_to, size_t p_capacity) {
	size_t size = strlen(p_from) + 1;
	if (size > p_capacity) {
		return false;
	}
	memcpy(r_to, p_from, size);
	return true;
}

bool gdil2x_platform_path_from_utf8(const char *p_utf8, pchar *r_path, size_t p_capacity) {
	return copy_text(p_utf8, r_path, p_capacity);
}

bool gdil2x_platform_path_to_utf8(const pchar *p_path, char *r_utf8, size_t p_capacity) {
	return copy_text(p_path, r_utf8, p_capacity);
}

void *gdil2x_platform_load_library(const pchar *p_path) {
	void *library = dlopen(p_path, RTLD_NOW | RTLD_LOCAL);
	if (library == NULL) {
		/* The caller says what it means for the game; this is the system's own reason. */
		const char *reason = dlerror();
		fprintf(stderr, "GodotIL2X: %s\n", reason != NULL ? reason : p_path);
	}
	return library;
}

void *gdil2x_platform_get_symbol(void *p_library, const char *p_name) {
	return dlsym(p_library, p_name);
}

struct gdil2x_worker {
	pthread_mutex_t mutex;
	pthread_cond_t changed;
	bool ready;
	bool ended;
	gdil2x_worker_function function;
	void *userdata;
};

static void *worker_main(void *p_parameter) {
	gdil2x_worker *worker = (gdil2x_worker *)p_parameter;
	worker->function(worker->userdata);
	pthread_mutex_lock(&worker->mutex);
	worker->ended = true;
	pthread_cond_broadcast(&worker->changed);
	pthread_mutex_unlock(&worker->mutex);
	return NULL;
}

gdil2x_worker *gdil2x_platform_worker_start(gdil2x_worker_function p_function, void *p_userdata) {
	gdil2x_worker *worker = (gdil2x_worker *)calloc(1, sizeof(gdil2x_worker));
	if (worker == NULL) {
		return NULL;
	}
	worker->function = p_function;
	worker->userdata = p_userdata;
	pthread_mutex_init(&worker->mutex, NULL);
	pthread_cond_init(&worker->changed, NULL);
	pthread_attr_t attributes;
	pthread_attr_init(&attributes);
	/* macOS gives a thread 512 KB unless it is asked for more. */
	pthread_attr_setstacksize(&attributes, 8 * 1024 * 1024);
	pthread_attr_setdetachstate(&attributes, PTHREAD_CREATE_DETACHED);
	pthread_t thread;
	int result = pthread_create(&thread, &attributes, worker_main, worker);
	pthread_attr_destroy(&attributes);
	if (result != 0) {
		free(worker);
		return NULL;
	}
	return worker;
}

void gdil2x_platform_worker_set_ready(gdil2x_worker *p_worker) {
	pthread_mutex_lock(&p_worker->mutex);
	p_worker->ready = true;
	pthread_cond_broadcast(&p_worker->changed);
	pthread_mutex_unlock(&p_worker->mutex);
}

/* Waits until the worker ended, or, when p_or_ready is set, is ready. */
static gdil2x_wait_result wait_for(gdil2x_worker *p_worker, bool p_or_ready, unsigned int p_timeout_ms) {
	struct timeval now;
	struct timespec limit;
	gettimeofday(&now, NULL);
	long nanoseconds = now.tv_usec * 1000L + (long)(p_timeout_ms % 1000) * 1000000L;
	limit.tv_sec = now.tv_sec + (time_t)(p_timeout_ms / 1000) + nanoseconds / 1000000000L;
	limit.tv_nsec = nanoseconds % 1000000000L;
	gdil2x_wait_result result = GDIL2X_WAIT_TIMEOUT;
	pthread_mutex_lock(&p_worker->mutex);
	for (;;) {
		if (p_or_ready && p_worker->ready) {
			result = GDIL2X_WAIT_READY;
			break;
		}
		if (p_worker->ended) {
			result = GDIL2X_WAIT_ENDED;
			break;
		}
		if (pthread_cond_timedwait(&p_worker->changed, &p_worker->mutex, &limit) == ETIMEDOUT) {
			break;
		}
	}
	pthread_mutex_unlock(&p_worker->mutex);
	return result;
}

gdil2x_wait_result gdil2x_platform_worker_wait_ready(gdil2x_worker *p_worker, unsigned int p_timeout_ms) {
	return wait_for(p_worker, true, p_timeout_ms);
}

bool gdil2x_platform_worker_wait_end(gdil2x_worker *p_worker, unsigned int p_timeout_ms) {
	return wait_for(p_worker, false, p_timeout_ms) == GDIL2X_WAIT_ENDED;
}

#endif
