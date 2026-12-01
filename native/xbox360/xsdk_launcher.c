#include "xsdk_launcher.h"

#include <errno.h>
#include <stdio.h>
#include <string.h>

#include "xsdk/log.h"
#include "xsdk/xam.h"

static int ascii_equal_ignore_case(const char *left, const char *right)
{
	while (*left && *right) {
		char a = *left++;
		char b = *right++;
		if (a >= 'A' && a <= 'Z') a = (char)(a + ('a' - 'A'));
		if (b >= 'A' && b <= 'Z') b = (char)(b + ('a' - 'A'));
		if (a != b) return 0;
	}
	return *left == *right;
}

static const char *file_name(const char *path)
{
	const char *name = path;
	for (const char *cursor = path; *cursor; ++cursor)
		if (*cursor == '/' || *cursor == '\\') name = cursor + 1;
	return name;
}

int rdk_candidate_is_launchable(const RdkXexCandidate *candidate, char *reason, size_t reason_bytes)
{
	if (!candidate || !candidate->path[0]) {
		if (reason && reason_bytes) (void)snprintf(reason, reason_bytes, "No candidate was selected.");
		errno = EINVAL;
		return 0;
	}
	const char *const name = file_name(candidate->path);
	if (ascii_equal_ignore_case(name, "dash.xex") || ascii_equal_ignore_case(name, "xam.xex") || ascii_equal_ignore_case(name, "xboxkrnl.exe")) {
		if (reason && reason_bytes) (void)snprintf(reason, reason_bytes, "Critical system executable blocked.");
		errno = EPERM;
		return 0;
	}
	if (reason && reason_bytes) (void)snprintf(reason, reason_bytes, "Candidate may be launched only after explicit confirmation.");
	return 1;
}

int rdk_launch_confirmed_candidate(const RdkXexCandidate *candidate)
{
	char reason[96];
	if (!rdk_candidate_is_launchable(candidate, reason, sizeof reason)) return -1;
	xsdk_log_write("rdk: confirmed launch of %s", candidate->path);
	return xsdk_launch(candidate->path, NULL, 0);
}
