#include "godot_il2x.h"

#include <ctype.h>
#include <stdlib.h>
#include <string.h>

#define MAX_ENTRIES 32

typedef struct {
	char *key;
	char *value;
} config_entry;

static config_entry s_entries[MAX_ENTRIES];
static int s_entry_count = 0;

static char *copy_trimmed(const char *p_begin, const char *p_end) {
	while (p_begin < p_end && isspace((unsigned char)*p_begin)) {
		p_begin++;
	}
	while (p_end > p_begin && isspace((unsigned char)p_end[-1])) {
		p_end--;
	}
	size_t length = (size_t)(p_end - p_begin);
	char *copy = (char *)malloc(length + 1);
	if (copy != NULL) {
		memcpy(copy, p_begin, length);
		copy[length] = '\0';
	}
	return copy;
}

static void set_entry(char *p_key, char *p_value) {
	for (int i = 0; i < s_entry_count; i++) {
		if (strcmp(s_entries[i].key, p_key) == 0) {
			free(s_entries[i].value);
			free(p_key);
			s_entries[i].value = p_value;
			return;
		}
	}
	if (s_entry_count == MAX_ENTRIES) {
		free(p_key);
		free(p_value);
		return;
	}
	s_entries[s_entry_count].key = p_key;
	s_entries[s_entry_count].value = p_value;
	s_entry_count++;
}

bool gdil2x_config_load(const pchar *p_path) {
	char *text = gdil2x_platform_read_text_file(p_path);
	if (text == NULL) {
		return false;
	}
	const char *line = text;
	/* Skip a UTF-8 byte order mark. */
	if ((unsigned char)line[0] == 0xEF && (unsigned char)line[1] == 0xBB && (unsigned char)line[2] == 0xBF) {
		line += 3;
	}
	while (*line != '\0') {
		const char *end = line;
		while (*end != '\0' && *end != '\n' && *end != '\r') {
			end++;
		}
		const char *start = line;
		while (start < end && isspace((unsigned char)*start)) {
			start++;
		}
		if (start < end && *start != ';' && *start != '#') {
			const char *equals = start;
			while (equals < end && *equals != '=') {
				equals++;
			}
			if (equals < end) {
				char *key = copy_trimmed(start, equals);
				char *value = copy_trimmed(equals + 1, end);
				if (key != NULL && value != NULL && key[0] != '\0') {
					set_entry(key, value);
				} else {
					free(key);
					free(value);
				}
			}
		}
		line = end;
		while (*line == '\n' || *line == '\r') {
			line++;
		}
	}
	free(text);
	return true;
}

const char *gdil2x_config_get(const char *p_key) {
	for (int i = 0; i < s_entry_count; i++) {
		if (strcmp(s_entries[i].key, p_key) == 0) {
			return s_entries[i].value;
		}
	}
	return NULL;
}

void gdil2x_config_free(void) {
	for (int i = 0; i < s_entry_count; i++) {
		free(s_entries[i].key);
		free(s_entries[i].value);
	}
	s_entry_count = 0;
}
