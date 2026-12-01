#include "xsdk_discovery.h"

#include <dirent.h>
#include <stdio.h>
#include <string.h>
#include <sys/stat.h>

static int has_xex_suffix(const char *name)
{
	const size_t length = strlen(name);
	if (length < 4) return 0;
	const char *suffix = name + length - 4;
	return (suffix[0] == '.' && (suffix[1] == 'x' || suffix[1] == 'X') && (suffix[2] == 'e' || suffix[2] == 'E') && (suffix[3] == 'x' || suffix[3] == 'X'));
}

static int has_xex2_header(const char *path)
{
	unsigned char header[4] = { 0 };
	FILE *const file = fopen(path, "rb");
	if (!file) return 0;
	const size_t count = fread(header, 1, sizeof header, file);
	(void)fclose(file);
	return count == sizeof header && header[0] == 'X' && header[1] == 'E' && header[2] == 'X' && header[3] == '2';
}

static void append_candidate(const char *path, uint64_t size_bytes, RdkDiscoveryResult *result)
{
	for (uint32_t index = 0; index < result->candidate_count; ++index)
		if (strcmp(result->candidates[index].path, path) == 0) return;
	RdkXexCandidate *const candidate = &result->candidates[result->candidate_count++];
	(void)snprintf(candidate->path, sizeof candidate->path, "%s", path);
	candidate->size_bytes = size_bytes;
}

static void scan_folder(const char *folder, uint32_t depth, RdkDiscoveryResult *result)
{
	if (depth > RDK_DISCOVERY_MAX_DEPTH || result->candidate_count >= RDK_DISCOVERY_MAX_ENTRIES) {
		result->directories_skipped++;
		return;
	}
	DIR *const directory = opendir(folder);
	if (!directory) {
		result->directories_skipped++;
		return;
	}
	for (struct dirent *entry; result->candidate_count < RDK_DISCOVERY_MAX_ENTRIES && result->directory_entries_seen < RDK_DISCOVERY_MAX_DIRECTORY_ENTRIES && (entry = readdir(directory)) != NULL;) {
		result->directory_entries_seen++;
		if (strcmp(entry->d_name, ".") == 0 || strcmp(entry->d_name, "..") == 0) continue;
		char path[RDK_DISCOVERY_PATH_BYTES];
		const int written = snprintf(path, sizeof path, "%s%s%s", folder, folder[strlen(folder) - 1] == '/' ? "" : "/", entry->d_name);
		if (written < 0 || (size_t)written >= sizeof path) { result->directories_skipped++; continue; }
		struct stat metadata;
		if (stat(path, &metadata) != 0) continue;
		if (S_ISDIR(metadata.st_mode)) { scan_folder(path, depth + 1, result); continue; }
		if (!S_ISREG(metadata.st_mode) || !has_xex_suffix(entry->d_name)) continue;
		result->files_examined++;
		if (!has_xex2_header(path)) { result->invalid_xex++; continue; }
		append_candidate(path, (uint64_t)metadata.st_size, result);
	}
	if (result->directory_entries_seen >= RDK_DISCOVERY_MAX_DIRECTORY_ENTRIES) result->directories_skipped++;
	(void)closedir(directory);
}

int rdk_discover_xex2(const char *root, RdkDiscoveryResult *result)
{
	if (!root || !root[0] || !result) return -1;
	memset(result, 0, sizeof *result);
	scan_folder(root, 0, result);
	return 0;
}

int rdk_discover_configured_xex2(const char *config_path, RdkDiscoveryResult *result)
{
	if (!config_path || !result) return -1;
	memset(result, 0, sizeof *result);
	scan_folder("game:/", 0, result);
	FILE *const config = fopen(config_path, "rb");
	if (!config) return 0;
	char line[RDK_DISCOVERY_PATH_BYTES];
	uint32_t roots = 0;
	while (roots < RDK_DISCOVERY_MAX_ROOTS && fgets(line, sizeof line, config)) {
		char *value = line;
		while (*value == ' ' || *value == '\t') value++;
		if (strncmp(value, "scan=", 5) != 0) continue;
		value += 5;
		char *end = value + strlen(value);
		while (end > value && (end[-1] == '\r' || end[-1] == '\n' || end[-1] == ' ' || end[-1] == '\t')) *--end = '\0';
		if (!value[0]) continue;
		scan_folder(value, 0, result);
		roots++;
	}
	(void)fclose(config);
	return 0;
}
