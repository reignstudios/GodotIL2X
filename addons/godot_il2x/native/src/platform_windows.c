#ifdef _WIN32

#include "platform.h"

#define WIN32_LEAN_AND_MEAN
#include <windows.h>

#include <stdio.h>
#include <stdlib.h>

/* Any address inside this library identifies its module. */
static const int s_anchor = 0;

bool gdil2x_platform_library_dir(pchar *r_path, size_t p_capacity) {
	HMODULE module = NULL;
	if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, (LPCWSTR)&s_anchor, &module)) {
		return false;
	}
	DWORD length = GetModuleFileNameW(module, r_path, (DWORD)p_capacity);
	if (length == 0 || length >= p_capacity) {
		return false;
	}
	while (length > 0 && r_path[length - 1] != L'\\' && r_path[length - 1] != L'/') {
		length--;
	}
	if (length == 0) {
		return false;
	}
	r_path[length - 1] = L'\0';
	return true;
}

static bool is_absolute(const pchar *p_path) {
	if (p_path[0] == L'\\' || p_path[0] == L'/') {
		return true;
	}
	return p_path[0] != L'\0' && p_path[1] == L':';
}

bool gdil2x_platform_resolve_path(const pchar *p_base, const pchar *p_relative, pchar *r_path, size_t p_capacity) {
	wchar_t joined[GDIL2X_PATH_MAX];
	if (is_absolute(p_relative)) {
		if (wcslen(p_relative) >= GDIL2X_PATH_MAX) {
			return false;
		}
		wcscpy_s(joined, GDIL2X_PATH_MAX, p_relative);
	} else if (swprintf_s(joined, GDIL2X_PATH_MAX, L"%ls\\%ls", p_base, p_relative) < 0) {
		return false;
	}
	DWORD length = GetFullPathNameW(joined, (DWORD)p_capacity, r_path, NULL);
	return length > 0 && length < p_capacity;
}

bool gdil2x_platform_file_exists(const pchar *p_path) {
	DWORD attributes = GetFileAttributesW(p_path);
	return attributes != INVALID_FILE_ATTRIBUTES && (attributes & FILE_ATTRIBUTE_DIRECTORY) == 0;
}

char *gdil2x_platform_read_text_file(const pchar *p_path) {
	FILE *file = NULL;
	if (_wfopen_s(&file, p_path, L"rb") != 0 || file == NULL) {
		return NULL;
	}
	char *text = NULL;
	if (fseek(file, 0, SEEK_END) == 0) {
		long size = ftell(file);
		if (size >= 0 && fseek(file, 0, SEEK_SET) == 0) {
			text = (char *)malloc((size_t)size + 1);
			if (text != NULL) {
				size_t read = fread(text, 1, (size_t)size, file);
				text[read] = '\0';
			}
		}
	}
	fclose(file);
	return text;
}

void *gdil2x_platform_read_file(const pchar *p_path, size_t *r_size) {
	FILE *file = NULL;
	if (_wfopen_s(&file, p_path, L"rb") != 0 || file == NULL) {
		return NULL;
	}
	void *bytes = NULL;
	if (fseek(file, 0, SEEK_END) == 0) {
		long size = ftell(file);
		if (size >= 0 && fseek(file, 0, SEEK_SET) == 0) {
			bytes = malloc((size_t)size + 1);
			if (bytes != NULL) {
				*r_size = fread(bytes, 1, (size_t)size, file);
			}
		}
	}
	fclose(file);
	return bytes;
}

static bool dir_exists(const pchar *p_path) {
	DWORD attributes = GetFileAttributesW(p_path);
	return attributes != INVALID_FILE_ATTRIBUTES && (attributes & FILE_ATTRIBUTE_DIRECTORY) != 0;
}

bool gdil2x_platform_make_dir(const pchar *p_path) {
	if (dir_exists(p_path)) {
		return true;
	}
	wchar_t above[GDIL2X_PATH_MAX];
	size_t length = wcslen(p_path);
	if (length >= GDIL2X_PATH_MAX) {
		return false;
	}
	wcscpy_s(above, GDIL2X_PATH_MAX, p_path);
	while (length > 0 && above[length - 1] != L'\\' && above[length - 1] != L'/') {
		length--;
	}
	/* "C:\" and "\" have nothing above them. */
	if (length > 1 && above[length - 2] != L':') {
		above[length - 1] = L'\0';
		if (!gdil2x_platform_make_dir(above)) {
			return false;
		}
	}
	return CreateDirectoryW(p_path, NULL) || GetLastError() == ERROR_ALREADY_EXISTS;
}

static bool file_size(const pchar *p_path, ULONGLONG *r_size) {
	WIN32_FILE_ATTRIBUTE_DATA data;
	if (!GetFileAttributesExW(p_path, GetFileExInfoStandard, &data) || (data.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) != 0) {
		return false;
	}
	*r_size = ((ULONGLONG)data.nFileSizeHigh << 32) | data.nFileSizeLow;
	return true;
}

bool gdil2x_platform_copy_file(const pchar *p_from, const pchar *p_to) {
	ULONGLONG from_size = 0;
	ULONGLONG to_size = 0;
	if (!file_size(p_from, &from_size)) {
		return false;
	}
	if (file_size(p_to, &to_size) && to_size == from_size) {
		return true;
	}
	/* Under a name of this process first, then renamed: no program ever sees half a file. */
	wchar_t temporary[GDIL2X_PATH_MAX];
	if (swprintf_s(temporary, GDIL2X_PATH_MAX, L"%ls.%lu.tmp", p_to, (unsigned long)GetCurrentProcessId()) < 0) {
		return false;
	}
	if (CopyFileW(p_from, temporary, FALSE) && MoveFileExW(temporary, p_to, MOVEFILE_REPLACE_EXISTING)) {
		return true;
	}
	DeleteFileW(temporary);
	/* Another program made the same copy in the same moment. */
	return file_size(p_to, &to_size) && to_size == from_size;
}

void gdil2x_platform_hold_folder(const pchar *p_folder) {
	(void)p_folder;
}

/* Deletes the files of a folder whose names end (p_libraries) or do not end in ".dll".
 * False when one of them could not be deleted. */
static bool delete_files(const wchar_t *p_folder, bool p_libraries) {
	wchar_t path[GDIL2X_PATH_MAX];
	WIN32_FIND_DATAW found;
	if (swprintf_s(path, GDIL2X_PATH_MAX, L"%ls\\*", p_folder) < 0) {
		return false;
	}
	HANDLE search = FindFirstFileW(path, &found);
	if (search == INVALID_HANDLE_VALUE) {
		return true;
	}
	bool deleted = true;
	do {
		if ((found.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) != 0) {
			continue;
		}
		size_t length = wcslen(found.cFileName);
		bool library = length > 4 && _wcsicmp(found.cFileName + length - 4, L".dll") == 0;
		if (library != p_libraries) {
			continue;
		}
		if (swprintf_s(path, GDIL2X_PATH_MAX, L"%ls\\%ls", p_folder, found.cFileName) < 0 || !DeleteFileW(path)) {
			deleted = false;
		}
	} while (deleted && FindNextFileW(search, &found));
	FindClose(search);
	return deleted;
}

void gdil2x_platform_remove_folders(const pchar *p_parent, const pchar *p_prefix, const pchar *p_keep) {
	wchar_t path[GDIL2X_PATH_MAX];
	WIN32_FIND_DATAW found;
	if (swprintf_s(path, GDIL2X_PATH_MAX, L"%ls\\%ls*", p_parent, p_prefix) < 0) {
		return;
	}
	HANDLE search = FindFirstFileW(path, &found);
	if (search == INVALID_HANDLE_VALUE) {
		return;
	}
	FILETIME now_time;
	GetSystemTimeAsFileTime(&now_time);
	ULONGLONG now = ((ULONGLONG)now_time.dwHighDateTime << 32) | now_time.dwLowDateTime;
	do {
		if ((found.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) == 0 || _wcsicmp(found.cFileName, p_keep) == 0) {
			continue;
		}
		ULONGLONG made = ((ULONGLONG)found.ftCreationTime.dwHighDateTime << 32) | found.ftCreationTime.dwLowDateTime;
		/* In units of 100 nanoseconds. */
		if (now < made + 60ull * 10000000ull) {
			continue;
		}
		if (swprintf_s(path, GDIL2X_PATH_MAX, L"%ls\\%ls", p_parent, found.cFileName) < 0) {
			continue;
		}
		/* The libraries first: a program that runs one has it open, and it cannot be
		 * deleted. The folder then stays whole, with the other files that program may read. */
		if (delete_files(path, true) && delete_files(path, false)) {
			RemoveDirectoryW(path);
		}
	} while (FindNextFileW(search, &found));
	FindClose(search);
}

bool gdil2x_platform_getenv(const char *p_name, char *r_value, size_t p_capacity) {
	wchar_t name[128];
	wchar_t value[GDIL2X_PATH_MAX];
	if (MultiByteToWideChar(CP_UTF8, 0, p_name, -1, name, 128) == 0) {
		return false;
	}
	DWORD length = GetEnvironmentVariableW(name, value, GDIL2X_PATH_MAX);
	if (length == 0 || length >= GDIL2X_PATH_MAX) {
		return false;
	}
	return gdil2x_platform_path_to_utf8(value, r_value, p_capacity);
}

bool gdil2x_platform_find_dotnet(char *r_folder, size_t p_capacity) {
	(void)r_folder;
	(void)p_capacity;
	return false;
}

void gdil2x_platform_setenv_default(const char *p_name, const char *p_value) {
	wchar_t name[128];
	wchar_t value[128];
	if (MultiByteToWideChar(CP_UTF8, 0, p_name, -1, name, 128) == 0 || MultiByteToWideChar(CP_UTF8, 0, p_value, -1, value, 128) == 0) {
		return;
	}
	if (GetEnvironmentVariableW(name, NULL, 0) == 0 && GetLastError() == ERROR_ENVVAR_NOT_FOUND) {
		SetEnvironmentVariableW(name, value);
	}
}

void gdil2x_platform_setenv(const char *p_name, const char *p_value) {
	wchar_t name[128];
	wchar_t value[GDIL2X_PATH_MAX];
	if (MultiByteToWideChar(CP_UTF8, 0, p_name, -1, name, 128) == 0 || MultiByteToWideChar(CP_UTF8, 0, p_value, -1, value, GDIL2X_PATH_MAX) == 0) {
		return;
	}
	SetEnvironmentVariableW(name, value);
}

unsigned long gdil2x_platform_process_id(void) {
	return (unsigned long)GetCurrentProcessId();
}

bool gdil2x_platform_path_from_utf8(const char *p_utf8, pchar *r_path, size_t p_capacity) {
	return MultiByteToWideChar(CP_UTF8, 0, p_utf8, -1, r_path, (int)p_capacity) != 0;
}

bool gdil2x_platform_path_to_utf8(const pchar *p_path, char *r_utf8, size_t p_capacity) {
	return WideCharToMultiByte(CP_UTF8, 0, p_path, -1, r_utf8, (int)p_capacity, NULL, NULL) != 0;
}

void *gdil2x_platform_load_library(const pchar *p_path) {
	return (void *)LoadLibraryW(p_path);
}

void *gdil2x_platform_get_symbol(void *p_library, const char *p_name) {
	return (void *)GetProcAddress((HMODULE)p_library, p_name);
}

struct gdil2x_worker {
	HANDLE thread;
	HANDLE ready;
	gdil2x_worker_function function;
	void *userdata;
};

static DWORD WINAPI worker_main(LPVOID p_parameter) {
	gdil2x_worker *worker = (gdil2x_worker *)p_parameter;
	worker->function(worker->userdata);
	return 0;
}

gdil2x_worker *gdil2x_platform_worker_start(gdil2x_worker_function p_function, void *p_userdata) {
	gdil2x_worker *worker = (gdil2x_worker *)calloc(1, sizeof(gdil2x_worker));
	if (worker == NULL) {
		return NULL;
	}
	worker->function = p_function;
	worker->userdata = p_userdata;
	worker->ready = CreateEventW(NULL, TRUE, FALSE, NULL);
	if (worker->ready != NULL) {
		worker->thread = CreateThread(NULL, 0, worker_main, worker, 0, NULL);
	}
	if (worker->ready == NULL || worker->thread == NULL) {
		if (worker->ready != NULL) {
			CloseHandle(worker->ready);
		}
		free(worker);
		return NULL;
	}
	return worker;
}

void gdil2x_platform_worker_set_ready(gdil2x_worker *p_worker) {
	SetEvent(p_worker->ready);
}

gdil2x_wait_result gdil2x_platform_worker_wait_ready(gdil2x_worker *p_worker, unsigned int p_timeout_ms) {
	HANDLE handles[2] = { p_worker->ready, p_worker->thread };
	DWORD result = WaitForMultipleObjects(2, handles, FALSE, p_timeout_ms);
	if (result == WAIT_OBJECT_0) {
		return GDIL2X_WAIT_READY;
	}
	if (result == WAIT_OBJECT_0 + 1) {
		return GDIL2X_WAIT_ENDED;
	}
	return GDIL2X_WAIT_TIMEOUT;
}

bool gdil2x_platform_worker_wait_end(gdil2x_worker *p_worker, unsigned int p_timeout_ms) {
	return WaitForSingleObject(p_worker->thread, p_timeout_ms) == WAIT_OBJECT_0;
}

#endif
