// RDK Reloaded XEX bootstrap for xenosworks/xsdk.
// It validates the native title lifecycle: XEX entry, GPU/present ownership, supported controller polling,
// vblank-paced presentation and graceful Back exit. Dashboard rendering is deliberately incremental.

#include <stdint.h>
#include <stdio.h>
#include <sys/statvfs.h>

#include "xsdk/gpu.h"
#include "xsdk/kernel.h"
#include "xsdk/log.h"
#include "xsdk/present.h"
#include "xsdk/text.h"
#include "xsdk/system.h"

#include "xsdk_discovery.h"
#include "xsdk_launcher.h"
#include "xsdk_preferences.h"
#include "rdk_renderer.h"
#include "rdk_ui_data.h"

enum {
	RDK_BUFFERS = 2,
	RDK_SWAP_INTERVAL = 1,
	RDK_BEGIN_TIMEOUT_MS = 5000,
};

typedef enum {
	RDK_VIEW_DASHBOARD,
	RDK_VIEW_INSTALLER_SETUP,
	RDK_VIEW_INSTALLER_PREPARING,
	RDK_VIEW_INSTALLER_PROGRESS,
	RDK_VIEW_INSTALLER_COMPLETE,
} RdkView;

static RdkDiscoveryResult discovery;
static char discovery_status[128];
static RdkPreferences preferences;
static RdkRenderer renderer;

static const char *collect_system_status(void)
{
	static char system_status[128];
	struct statvfs volume;
	if (statvfs("game:/", &volume) != 0) {
		(void)snprintf(system_status, sizeof system_status, "Language %u, country %u. game: storage unavailable.", (unsigned)xsdk_system_language(), (unsigned)xsdk_system_country());
		return system_status;
	}
	const unsigned long long available_kib = (unsigned long long)volume.f_bavail * (unsigned long long)volume.f_frsize / 1024ULL;
	(void)snprintf(system_status, sizeof system_status, "Language %u, country %u. game: %llu KiB available.", (unsigned)xsdk_system_language(), (unsigned)xsdk_system_country(), available_kib);
	return system_status;
}

static void draw_library_rows(uint32_t selected)
{
	if (discovery.candidate_count == 0) {
		xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 178, 1, RDK_UI_TEXT_MUTED, "No XEX2 candidates loaded. Press A to scan configured locations.");
		return;
	}
	const uint32_t first = selected < 8 ? 0 : selected - 7;
	for (uint32_t row = 0; row < 8 && first + row < discovery.candidate_count; ++row) {
		const uint32_t index = first + row;
		xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 178 + (int32_t)(row * 24), 1, index == selected ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, discovery.candidates[index].path);
	}
	xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_FOOTER_Y - 18, 1, RDK_UI_TEXT_MUTED, "XEX2 signature verified only; title type and launch support remain unverified.");
}

static void draw_dashboard(uint32_t width, uint32_t height, uint32_t selected, uint32_t home_selected, uint32_t library_selected, int quick_menu, uint32_t quick_selected, int launch_armed, const char *status)
{
	xsdk_gpu_set_target(width, height);
	/* Preserve the exact, bounded primitive order used by the host composition: dark navigation,
	 * a hero, an offset rail, footer, then the optional guide overlay. */
	if (rdk_renderer_begin(&renderer) == 0) {
		const int32_t hero_height = 140;
		const int32_t hero_bottom = RDK_UI_CONTENT_Y + hero_height;
		rdk_renderer_fill(&renderer, RDK_UI_NAVIGATION.x, RDK_UI_NAVIGATION.y, RDK_UI_NAVIGATION.width, RDK_UI_NAVIGATION.height, RDK_UI_SURFACE);
		rdk_renderer_fill(&renderer, RDK_UI_CONTENT_X, RDK_UI_CONTENT_Y, RDK_UI_CONTENT_W, hero_height, RDK_UI_HERO_SURFACE);
		rdk_renderer_fill(&renderer, RDK_UI_CONTENT_X, RDK_UI_CONTENT_Y, 4, hero_height, RDK_UI_ACCENT_GREEN);
		rdk_renderer_fill(&renderer, RDK_UI_CONTENT_X + 4, hero_bottom - 1, RDK_UI_CONTENT_W - 4, 1, RDK_UI_HERO_LINE);
		for (uint32_t index = 0; index < RDK_UI_TILE_COUNT; ++index) {
			const RdkUiRect tile = RDK_UI_TILES[index];
			const int32_t rail_x = tile.x + 32;
			const int32_t rail_y = hero_bottom + 22;
			const uint32_t border = selected == 0 && index == home_selected ? RDK_UI_FOCUS_RING : RDK_UI_SURFACE;
			rdk_renderer_fill(&renderer, rail_x, rail_y, tile.width, tile.height, border);
			rdk_renderer_fill(&renderer, rail_x + 3, rail_y + 3, tile.width - 6, tile.height - 6, selected == 0 && index == home_selected ? RDK_UI_SURFACE_RAISED : RDK_UI_SURFACE);
		}
		if (selected != 0)
			rdk_renderer_fill(&renderer, RDK_UI_CONTENT_X, hero_bottom + 22, RDK_UI_CONTENT_W, 300, RDK_UI_SURFACE);
		rdk_renderer_fill(&renderer, RDK_UI_FOOTER.x, RDK_UI_FOOTER.y, RDK_UI_FOOTER.width, RDK_UI_FOOTER.height, RDK_UI_SURFACE);
		if (quick_menu || launch_armed) {
			rdk_renderer_fill(&renderer, 0, 0, RDK_UI_GUIDE_X, (int32_t)height, RDK_UI_BACKGROUND);
			rdk_renderer_fill(&renderer, RDK_UI_GUIDE_RECT.x, RDK_UI_GUIDE_RECT.y, RDK_UI_GUIDE_RECT.width, RDK_UI_GUIDE_RECT.height, RDK_UI_GUIDE_SURFACE);
		}
		if (launch_armed)
			rdk_renderer_fill(&renderer, RDK_UI_GUIDE_X + 16, RDK_UI_GUIDE_Y + 292, RDK_UI_GUIDE_W - 32, 112, RDK_UI_SURFACE_RAISED);
		rdk_renderer_flush(&renderer);
	}
	xsdk_text_draw(RDK_UI_SAFE_X, RDK_UI_NAV_Y + 8, 2, RDK_UI_TEXT_PRIMARY, "RDK RELOADED");
	xsdk_text_draw(RDK_UI_SAFE_X + 270, RDK_UI_NAV_Y + 18, 1, RDK_UI_TEXT_MUTED, "NATIVE XEX DEVELOPMENT DASHBOARD");
	for (uint32_t index = 0; index < RDK_UI_SECTION_COUNT; ++index)
		xsdk_text_draw(RDK_UI_SAFE_X + (int32_t)(index * 182), RDK_UI_NAV_Y + RDK_UI_NAV_H + 12, 1, index == selected ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_MUTED, RDK_UI_SECTIONS[index]);
	xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 18, 1, RDK_UI_ACCENT_GREEN, "RDK RELOADED · HOME SHELL");
	xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 48, 2, RDK_UI_TEXT_PRIMARY, RDK_UI_SECTIONS[selected]);
	xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 84, 1, RDK_UI_TEXT_MUTED, status);
	xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 116, 1, RDK_UI_TEXT_MUTED, "Independent Xbox 360 homebrew dashboard. No system component is modified.");
	if (selected == 0) {
		xsdk_text_draw(RDK_UI_TILES[0].x + 44, RDK_UI_CONTENT_Y + 174, 1, home_selected == 0 ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, "INSTALL EXPERIENCE");
		xsdk_text_draw(RDK_UI_TILES[1].x + 44, RDK_UI_CONTENT_Y + 174, 1, home_selected == 1 ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, "XEX LIBRARY");
		xsdk_text_draw(RDK_UI_TILES[2].x + 44, RDK_UI_CONTENT_Y + 174, 1, home_selected == 2 ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, "SAFE TOOLS");
		xsdk_text_draw(RDK_UI_TILES[3].x + 44, RDK_UI_CONTENT_Y + 174, 1, home_selected == 3 ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, "SYSTEM STATUS");
	}
	if (selected == 1) draw_library_rows(library_selected);
	if (selected == 2) xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 178, 1, RDK_UI_TEXT_MUTED, "Application discovery is pending a verified title metadata adapter.");
	if (selected == 3) xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 178, 1, RDK_UI_TEXT_MUTED, "Safe XEX inspection is available from Library; patch writes require a documented adapter.");
	if (selected == 4) xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 178, 1, RDK_UI_TEXT_MUTED, "A toggles reduced motion and persists only this title's preferences.");
	if (selected == 5) xsdk_text_draw(RDK_UI_CONTENT_X + 24, RDK_UI_CONTENT_Y + 178, 1, RDK_UI_TEXT_MUTED, "A reads supported system locale and game: storage capacity.");
	if (quick_menu) {
		xsdk_text_draw(RDK_UI_GUIDE_X + 24, RDK_UI_GUIDE_Y + 24, 1, RDK_UI_FOCUS_RING, "GUIDE · QUICK MENU");
		for (uint32_t index = 0; index < RDK_UI_GUIDE_TAB_COUNT; ++index)
			xsdk_text_draw(RDK_UI_GUIDE_X + 24, RDK_UI_GUIDE_Y + 66 + (int32_t)(index * 30), 1, index == quick_selected ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, RDK_UI_GUIDE_TABS[index]);
		xsdk_text_draw(RDK_UI_GUIDE_X + 24, RDK_UI_GUIDE_Y + 230, 1, RDK_UI_TEXT_MUTED, "START or B closes");
	}
	if (launch_armed) {
		xsdk_text_draw(RDK_UI_GUIDE_X + 24, RDK_UI_GUIDE_Y + 320, 1, RDK_UI_WARNING, "LAUNCH CONFIRMATION");
		xsdk_text_draw(RDK_UI_GUIDE_X + 24, RDK_UI_GUIDE_Y + 344, 1, RDK_UI_TEXT_PRIMARY, "A launches the selected XEX.");
		xsdk_text_draw(RDK_UI_GUIDE_X + 24, RDK_UI_GUIDE_Y + 368, 1, RDK_UI_TEXT_MUTED, "B or BACK cancels.");
	}
	xsdk_text_draw(RDK_UI_SAFE_X, RDK_UI_FOOTER_Y + 10, 1, RDK_UI_TEXT_MUTED, "D-PAD Navigate  A Select  X Inspect  Y Arm launch  START Guide  BACK Exit");
}

static void draw_installer(uint32_t width, uint32_t height, RdkView view, uint32_t selected, uint32_t progress, int about)
{
	xsdk_gpu_set_target(width, height);
	if (rdk_renderer_begin(&renderer) == 0) {
		const uint32_t panel = view == RDK_VIEW_INSTALLER_SETUP ? RDK_UI_ACCENT_BLUE : RDK_UI_SURFACE;
		rdk_renderer_fill(&renderer, 144, 72, 992, 576, panel);
		if (view == RDK_VIEW_INSTALLER_SETUP) {
			for (uint32_t index = 0; index < 3; ++index) {
				const int32_t y = 320 + (int32_t)(index * 70);
				rdk_renderer_fill(&renderer, 208, y, 336, 58, index == selected ? RDK_UI_FOCUS_RING : RDK_UI_SURFACE_RAISED);
				rdk_renderer_fill(&renderer, 211, y + 3, 330, 52, RDK_UI_ACCENT_BLUE);
			}
		} else if (view == RDK_VIEW_INSTALLER_PROGRESS) {
			rdk_renderer_fill(&renderer, 208, 442, 720, 18, RDK_UI_SURFACE_RAISED);
			rdk_renderer_fill(&renderer, 208, 442, (int32_t)(720 * progress / 100), 18, RDK_UI_ACCENT_GREEN);
		}
		rdk_renderer_flush(&renderer);
	}
	xsdk_text_draw(208, 126, 2, RDK_UI_TEXT_PRIMARY, "RDK RELOADED");
	if (view == RDK_VIEW_INSTALLER_SETUP) {
		xsdk_text_draw(208, 202, 1, RDK_UI_TEXT_PRIMARY, "SETUP");
		xsdk_text_draw(208, 232, 1, RDK_UI_TEXT_MUTED, about ? "Independent homebrew demonstration. No system update or firmware change." : "Choose an option. This installation is a labelled local demonstration.");
		xsdk_text_draw(232, 338, 1, selected == 0 ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, "INSTALL");
		xsdk_text_draw(232, 408, 1, selected == 1 ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, "EXIT");
		xsdk_text_draw(232, 478, 1, selected == 2 ? RDK_UI_FOCUS_RING : RDK_UI_TEXT_PRIMARY, "ABOUT");
		xsdk_text_draw(208, 578, 1, RDK_UI_TEXT_MUTED, "D-PAD Choose  A Select  B Back");
	} else if (view == RDK_VIEW_INSTALLER_PREPARING) {
		xsdk_text_draw(208, 244, 1, RDK_UI_TEXT_PRIMARY, "PREPARING INSTALLATION DEMONSTRATION");
		xsdk_text_draw(208, 282, 1, RDK_UI_TEXT_MUTED, "Checking the local RDK workspace. No dashboard files are changed.");
		xsdk_text_draw(208, 578, 1, RDK_UI_TEXT_MUTED, "B cancels safely");
	} else if (view == RDK_VIEW_INSTALLER_PROGRESS) {
		char percent[48];
		(void)snprintf(percent, sizeof percent, "INSTALLATION DEMONSTRATION  %u%%", (unsigned)progress);
		xsdk_text_draw(208, 244, 1, RDK_UI_TEXT_PRIMARY, percent);
		xsdk_text_draw(208, 282, 1, RDK_UI_TEXT_MUTED, progress < 45 ? "Preparing presentation assets" : progress < 85 ? "Verifying local demonstration output" : "Finishing safely");
		xsdk_text_draw(208, 578, 1, RDK_UI_TEXT_MUTED, "B cancels safely");
	} else {
		xsdk_text_draw(208, 244, 1, RDK_UI_SUCCESS, "DEMONSTRATION COMPLETE");
		xsdk_text_draw(208, 282, 1, RDK_UI_TEXT_MUTED, "No console system component was installed or modified.");
		xsdk_text_draw(208, 578, 1, RDK_UI_TEXT_MUTED, "A or B returns to the dashboard");
	}
}

static int run_dashboard(uint32_t width, uint32_t height)
{
	uint32_t selected = preferences.selected_section;
	uint32_t home_selected = 0;
	uint32_t library_selected = 0;
	uint32_t quick_selected = 0;
	int launch_armed = 0;
	uint16_t previous_buttons = 0;
	int quick_menu = 0;
	RdkView view = RDK_VIEW_DASHBOARD;
	uint32_t installer_selected = 0;
	uint32_t installer_progress = 0;
	uint32_t installer_frames = 0;
	int installer_about = 0;
	const char *status = "Native runtime is active. Select a section to inspect its adapter state.";
	for (;;) {
		INPUT_STATE input = { 0 };
		const uint32_t input_status = XamInputGetState(0, 0, &input);
		const uint16_t buttons = input_status == ERROR_SUCCESS ? input.gamepad.buttons : 0;
		const uint16_t pressed = buttons & (uint16_t)~previous_buttons;
		const int launch_confirmed = launch_armed && !quick_menu && (pressed & INPUT_GAMEPAD_A);
		previous_buttons = buttons;
		if (view != RDK_VIEW_DASHBOARD) {
			if (view == RDK_VIEW_INSTALLER_PREPARING && ++installer_frames >= 120) { view = RDK_VIEW_INSTALLER_PROGRESS; installer_frames = 0; }
			if (view == RDK_VIEW_INSTALLER_PROGRESS && ++installer_frames % 4 == 0 && installer_progress < 100) ++installer_progress;
			if (view == RDK_VIEW_INSTALLER_PROGRESS && installer_progress == 100) view = RDK_VIEW_INSTALLER_COMPLETE;
			if (pressed & (INPUT_GAMEPAD_BACK | INPUT_GAMEPAD_B)) {
				view = RDK_VIEW_DASHBOARD;
				status = "Installer demonstration closed; no system component changed.";
			} else if (view == RDK_VIEW_INSTALLER_SETUP) {
				if (pressed & INPUT_GAMEPAD_DPAD_UP) installer_selected = installer_selected == 0 ? 2 : installer_selected - 1;
				if (pressed & INPUT_GAMEPAD_DPAD_DOWN) installer_selected = (installer_selected + 1) % 3;
				if (pressed & INPUT_GAMEPAD_A) {
					if (installer_selected == 0) { view = RDK_VIEW_INSTALLER_PREPARING; installer_frames = 0; installer_progress = 0; installer_about = 0; }
					else if (installer_selected == 1) { view = RDK_VIEW_DASHBOARD; status = "Installer demonstration exited."; }
					else installer_about = !installer_about;
				}
			} else if (view == RDK_VIEW_INSTALLER_COMPLETE && pressed & INPUT_GAMEPAD_A) {
				view = RDK_VIEW_DASHBOARD;
				status = "Installer demonstration completed without a system change.";
			}
			uint32_t installer_address = 0;
			if (!NT_SUCCESS(xsdk_present_begin(&installer_address, RDK_BEGIN_TIMEOUT_MS))) return 1;
			draw_installer(width, height, view, installer_selected, installer_progress, installer_about);
			xsdk_gpu_resolve(installer_address, width, height, RDK_UI_BACKGROUND);
			xsdk_present_end();
			continue;
		}
		if (pressed & INPUT_GAMEPAD_BACK) {
			if (quick_menu) quick_menu = 0;
			else if (launch_armed) { launch_armed = 0; status = "Launch cancelled."; }
			else return 0;
		}
		if (launch_armed && pressed & INPUT_GAMEPAD_B) { launch_armed = 0; status = "Launch cancelled."; }
		if (launch_confirmed) {
			const int launch_result = rdk_launch_confirmed_candidate(&discovery.candidates[library_selected]);
			launch_armed = 0;
			if (launch_result != 0) status = "Launch failed before title exit; candidate remains selected.";
		}
		if (!launch_armed && pressed & INPUT_GAMEPAD_START) quick_menu = !quick_menu;
		if (!launch_armed && quick_menu && pressed & INPUT_GAMEPAD_DPAD_UP)
			quick_selected = quick_selected == 0 ? RDK_UI_GUIDE_TAB_COUNT - 1 : quick_selected - 1;
		if (!launch_armed && quick_menu && pressed & INPUT_GAMEPAD_DPAD_DOWN)
			quick_selected = (quick_selected + 1) % RDK_UI_GUIDE_TAB_COUNT;
		if (!launch_armed && quick_menu && pressed & INPUT_GAMEPAD_A) {
			quick_menu = 0;
			if (quick_selected == 0) { selected = 0; status = "Quick Menu returned to Home."; }
			else if (quick_selected == 1) { selected = 0; status = "Recent activity is unavailable until verified history is connected."; }
			else if (quick_selected == 2) { selected = 1; status = "Quick Menu opened Library."; }
			else if (quick_selected == 3) status = "No RDK Reloaded notifications are available.";
			else { selected = 4; status = "Quick Menu opened Settings."; }
		}
		if (!quick_menu && !launch_armed && pressed & INPUT_GAMEPAD_DPAD_LEFT)
			selected = selected == 0 ? RDK_UI_SECTION_COUNT - 1 : selected - 1;
		if (!quick_menu && !launch_armed && pressed & INPUT_GAMEPAD_DPAD_RIGHT)
			selected = (selected + 1) % RDK_UI_SECTION_COUNT;
		if (!quick_menu && !launch_armed && selected == 0 && pressed & INPUT_GAMEPAD_DPAD_UP)
			home_selected = home_selected == 0 ? RDK_UI_TILE_COUNT - 1 : home_selected - 1;
		if (!quick_menu && !launch_armed && selected == 0 && pressed & INPUT_GAMEPAD_DPAD_DOWN)
			home_selected = (home_selected + 1) % RDK_UI_TILE_COUNT;
		if (!quick_menu && !launch_armed && selected == 1 && pressed & INPUT_GAMEPAD_DPAD_UP && library_selected > 0)
			library_selected--;
		if (!quick_menu && !launch_armed && selected == 1 && pressed & INPUT_GAMEPAD_DPAD_DOWN && library_selected + 1 < discovery.candidate_count)
			library_selected++;
		if (!quick_menu && !launch_armed && selected == 1 && pressed & INPUT_GAMEPAD_X && discovery.candidate_count > 0) {
			const RdkXexCandidate *const candidate = &discovery.candidates[library_selected];
			(void)snprintf(discovery_status, sizeof discovery_status, "XEX2 candidate: %llu KiB. No launchability claim.", (unsigned long long)(candidate->size_bytes / 1024ULL));
			status = discovery_status;
		}
		if (!quick_menu && !launch_armed && selected == 1 && pressed & INPUT_GAMEPAD_Y && discovery.candidate_count > 0) {
			if (rdk_candidate_is_launchable(&discovery.candidates[library_selected], discovery_status, sizeof discovery_status)) {
				launch_armed = 1;
				status = "Launch is armed. A confirms; B or BACK cancels. Compatibility is not guaranteed.";
			} else status = discovery_status;
		}
		if (!quick_menu && !launch_confirmed && pressed & INPUT_GAMEPAD_A) {
			if (selected == 0) {
				if (home_selected == 0) { view = RDK_VIEW_INSTALLER_SETUP; installer_selected = 0; installer_about = 0; }
				else if (home_selected == 1) { selected = 1; status = "Home opened Library."; }
				else if (home_selected == 2) { selected = 3; status = "Home opened Tools."; }
				else { selected = 5; status = "Home opened System Information."; }
			}
			else if (selected == 1) {
				(void)rdk_discover_configured_xex2("game:/rdk-reloaded-scan.cfg", &discovery);
				library_selected = 0;
				(void)snprintf(discovery_status, sizeof discovery_status, "Library scan: %u candidate(s), %u invalid .xex, %u entries examined.", (unsigned)discovery.candidate_count, (unsigned)discovery.invalid_xex, (unsigned)discovery.directory_entries_seen);
				status = discovery_status;
			}
			else if (selected == 2) status = "Applications need a verified metadata adapter before launch is offered.";
			else if (selected == 3) status = "Tools use safe inspection only until documented patch adapters are connected.";
			else if (selected == 4) {
			preferences.reduced_motion = preferences.reduced_motion ? 0 : 1;
			preferences.selected_section = selected;
			if (rdk_preferences_save("game:/rdk-reloaded.cfg", &preferences) == 0)
				status = preferences.reduced_motion ? "Reduced motion enabled and saved." : "Reduced motion disabled and saved.";
			else status = "Could not save dashboard preferences; no system setting changed.";
		}
			else status = collect_system_status();
		}
		uint32_t address = 0;
		const NTSTATUS begin = xsdk_present_begin(&address, RDK_BEGIN_TIMEOUT_MS);
		if (!NT_SUCCESS(begin)) {
			xsdk_log_write("rdk: xsdk_present_begin failed: 0x%08X", (unsigned)begin);
			return 1;
		}

		draw_dashboard(width, height, selected, home_selected, library_selected, quick_menu, quick_selected, launch_armed, status);
		xsdk_gpu_resolve(address, width, height, RDK_UI_BACKGROUND);
		xsdk_present_end();
	}
}

int main(void)
{
	xsdk_log_write("rdk: XEX bootstrap starting; Back exits the development title");
	rdk_preferences_defaults(&preferences);
	const int preference_result = rdk_preferences_load("game:/rdk-reloaded.cfg", &preferences);
	if (preference_result < 0) xsdk_log_write("rdk: preferences invalid or unreadable; using defaults");
	NTSTATUS status = xsdk_gpu_open();
	if (!NT_SUCCESS(status)) {
		xsdk_log_write("rdk: xsdk_gpu_open failed: 0x%08X", (unsigned)status);
		return 1;
	}
	status = xsdk_text_open();
	if (!NT_SUCCESS(status)) {
		xsdk_log_write("rdk: xsdk_text_open failed: 0x%08X", (unsigned)status);
		xsdk_gpu_close();
		return 1;
	}

	uint32_t width = 0;
	uint32_t height = 0;
	status = xsdk_present_open(XSDK_DISPLAY_720P, RDK_BUFFERS, RDK_SWAP_INTERVAL, &width, &height);
	if (!NT_SUCCESS(status)) {
		xsdk_log_write("rdk: xsdk_present_open failed: 0x%08X", (unsigned)status);
		xsdk_text_close();
		xsdk_gpu_close();
		return 1;
	}
	if (rdk_renderer_open(&renderer, width, height) != 0) {
		xsdk_log_write("rdk: native rectangle renderer setup failed");
		xsdk_present_close();
		xsdk_text_close();
		xsdk_gpu_close();
		return 1;
	}

	xsdk_log_write("rdk: presentation opened at %ux%u", (unsigned)width, (unsigned)height);
	const int result = run_dashboard(width, height);
	xsdk_present_close();
	rdk_renderer_close(&renderer);
	xsdk_text_close();
	status = xsdk_gpu_close();
	if (!NT_SUCCESS(status))
		xsdk_log_write("rdk: xsdk_gpu_close failed: 0x%08X", (unsigned)status);
	xsdk_log_write("rdk: XEX bootstrap exited with %d", result);
	return result;
}
