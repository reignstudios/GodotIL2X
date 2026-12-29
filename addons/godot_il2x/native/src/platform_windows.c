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
	wchar_t value[128];
	if (MultiByteToWideChar(CP_UTF8, 0, p_name, -1, name, 128) == 0 || MultiByteToWideChar(CP_UTF8, 0, p_value, -1, value, 128) == 0) {
		return;
	}
	SetEnvironmentVariableW(name, value);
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
