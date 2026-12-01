#ifndef RDK_XSDK_LAUNCHER_H
#define RDK_XSDK_LAUNCHER_H

#include <stddef.h>

#include "xsdk_discovery.h"

// Validates a discovered candidate without launching it. The caller must display its own confirmation UI.
int rdk_candidate_is_launchable(const RdkXexCandidate *candidate, char *reason, size_t reason_bytes);
// Ends this development title only after rdk_candidate_is_launchable and an explicit UI confirmation.
int rdk_launch_confirmed_candidate(const RdkXexCandidate *candidate);

#endif
