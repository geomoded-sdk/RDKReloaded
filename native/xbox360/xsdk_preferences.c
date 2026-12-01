#include "xsdk_preferences.h"
#include "rdk_ui_data.h"

#include <errno.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum { RDK_PREFERENCES_SCHEMA = 1, RDK_PATH_BYTES = 260 };

void rdk_preferences_defaults(RdkPreferences *preferences)
{
	if (!preferences) return;
	preferences->schema_version = RDK_PREFERENCES_SCHEMA;
	preferences->reduced_motion = 0;
	preferences->selected_section = 0;
}

static void trim_line(char *line)
{
	char *end = line + strlen(line);
	while (end > line && (end[-1] == '\r' || end[-1] == '\n' || end[-1] == ' ' || end[-1] == '\t')) *--end = '\0';
}

int rdk_preferences_load(const char *path, RdkPreferences *preferences)
{
	if (!path || !preferences) { errno = EINVAL; return -1; }
	FILE *const file = fopen(path, "rb");
	if (!file) return errno == ENOENT ? 1 : -1;
	RdkPreferences parsed;
	rdk_preferences_defaults(&parsed);
	char line[80];
	while (fgets(line, sizeof line, file)) {
		trim_line(line);
		char *const equals = strchr(line, '=');
		if (!equals) continue;
		*equals = '\0';
		const unsigned long value = strtoul(equals + 1, NULL, 10);
		if (strcmp(line, "schema") == 0) parsed.schema_version = (uint32_t)value;
		else if (strcmp(line, "reduced_motion") == 0) parsed.reduced_motion = value ? 1 : 0;
		else if (strcmp(line, "selected_section") == 0 && value < RDK_UI_SECTION_COUNT) parsed.selected_section = (uint32_t)value;
	}
	if (fclose(file) != 0 || parsed.schema_version != RDK_PREFERENCES_SCHEMA) { errno = EINVAL; return -1; }
	*preferences = parsed;
	return 0;
}

int rdk_preferences_save(const char *path, const RdkPreferences *preferences)
{
	if (!path || !preferences || preferences->schema_version != RDK_PREFERENCES_SCHEMA || preferences->selected_section >= RDK_UI_SECTION_COUNT) { errno = EINVAL; return -1; }
	char temporary[RDK_PATH_BYTES];
	const int length = snprintf(temporary, sizeof temporary, "%s.tmp", path);
	if (length < 0 || (size_t)length >= sizeof temporary) { errno = ENAMETOOLONG; return -1; }
	FILE *const file = fopen(temporary, "wb");
	if (!file) return -1;
	const int written = fprintf(file, "schema=%u\nreduced_motion=%u\nselected_section=%u\n", (unsigned)preferences->schema_version, (unsigned)preferences->reduced_motion, (unsigned)preferences->selected_section);
	const int close_result = fclose(file);
	if (written < 0 || close_result != 0) return -1;
	return rename(temporary, path);
}
