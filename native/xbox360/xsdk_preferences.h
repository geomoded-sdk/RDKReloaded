#ifndef RDK_XSDK_PREFERENCES_H
#define RDK_XSDK_PREFERENCES_H

#include <stdint.h>

typedef struct {
	uint32_t schema_version;
	uint32_t reduced_motion;
	uint32_t selected_section;
} RdkPreferences;

void rdk_preferences_defaults(RdkPreferences *preferences);
// Returns 0 when loaded, 1 when no preferences exist, or -1 for malformed/unreadable data.
int rdk_preferences_load(const char *path, RdkPreferences *preferences);
// Writes a temporary file then renames it into place. No system configuration is touched.
int rdk_preferences_save(const char *path, const RdkPreferences *preferences);

#endif
