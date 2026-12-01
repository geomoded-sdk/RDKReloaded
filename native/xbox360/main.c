// RDK Reloaded XEX bootstrap for xenosworks/xsdk.
// It validates the native title lifecycle: XEX entry, GPU/present ownership, supported controller polling,
// vblank-paced presentation and graceful Back exit. Dashboard rendering is deliberately incremental.

#include <stdint.h>

#include "xsdk/gpu.h"
#include "xsdk/kernel.h"
#include "xsdk/log.h"
#include "xsdk/present.h"

enum {
	RDK_BUFFERS = 2,
	RDK_SWAP_INTERVAL = 1,
	RDK_BEGIN_TIMEOUT_MS = 5000,
	RDK_BACKGROUND_ARGB = 0xFF101112,
};

static int run_dashboard(uint32_t width, uint32_t height)
{
	for (;;) {
		INPUT_STATE input = { 0 };
		const uint32_t input_status = XamInputGetState(0, 0, &input);
		if (input_status == ERROR_SUCCESS && input.gamepad.buttons & INPUT_GAMEPAD_BACK)
			return 0;

		uint32_t address = 0;
		const NTSTATUS begin = xsdk_present_begin(&address, RDK_BEGIN_TIMEOUT_MS);
		if (!NT_SUCCESS(begin)) {
			xsdk_log_write("rdk: xsdk_present_begin failed: 0x%08X", (unsigned)begin);
			return 1;
		}

		// The first native surface is intentionally minimal and safe: resolve a stable charcoal frame.
		// Native tiles, fonts, textures and controller focus are introduced only after this lifecycle is verified.
		xsdk_gpu_resolve(address, width, height, RDK_BACKGROUND_ARGB);
		xsdk_present_end();
	}
}

int main(void)
{
	xsdk_log_write("rdk: XEX bootstrap starting; Back exits the development title");
	NTSTATUS status = xsdk_gpu_open();
	if (!NT_SUCCESS(status)) {
		xsdk_log_write("rdk: xsdk_gpu_open failed: 0x%08X", (unsigned)status);
		return 1;
	}

	uint32_t width = 0;
	uint32_t height = 0;
	status = xsdk_present_open(XSDK_DISPLAY_720P, RDK_BUFFERS, RDK_SWAP_INTERVAL, &width, &height);
	if (!NT_SUCCESS(status)) {
		xsdk_log_write("rdk: xsdk_present_open failed: 0x%08X", (unsigned)status);
		xsdk_gpu_close();
		return 1;
	}

	xsdk_log_write("rdk: presentation opened at %ux%u", (unsigned)width, (unsigned)height);
	const int result = run_dashboard(width, height);
	xsdk_present_close();
	status = xsdk_gpu_close();
	if (!NT_SUCCESS(status))
		xsdk_log_write("rdk: xsdk_gpu_close failed: 0x%08X", (unsigned)status);
	xsdk_log_write("rdk: XEX bootstrap exited with %d", result);
	return result;
}
