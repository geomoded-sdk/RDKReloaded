#ifndef RDK_XSDK_DISCOVERY_H
#define RDK_XSDK_DISCOVERY_H

#include <stdint.h>

enum {
	RDK_DISCOVERY_PATH_BYTES = 260,
	RDK_DISCOVERY_MAX_ENTRIES = 64,
	RDK_DISCOVERY_MAX_DEPTH = 8,
	RDK_DISCOVERY_MAX_ROOTS = 8,
	RDK_DISCOVERY_MAX_DIRECTORY_ENTRIES = 4096,
};

typedef struct {
	char path[RDK_DISCOVERY_PATH_BYTES];
	uint64_t size_bytes;
} RdkXexCandidate;

typedef struct {
	uint32_t directory_entries_seen;
	uint32_t files_examined;
	uint32_t invalid_xex;
	uint32_t directories_skipped;
	uint32_t candidate_count;
	RdkXexCandidate candidates[RDK_DISCOVERY_MAX_ENTRIES];
} RdkDiscoveryResult;

// Read-only, bounded discovery. It recognizes XEX2 headers only and never launches or changes an executable.
int rdk_discover_xex2(const char *root, RdkDiscoveryResult *result);
// Scans game:/ plus optional `scan=<path>` lines from a dashboard-owned configuration file.
int rdk_discover_configured_xex2(const char *config_path, RdkDiscoveryResult *result);

#endif
