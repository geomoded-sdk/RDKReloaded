#include "rdk/xbox360_runtime.h"

namespace rdk {

bool XboxRuntimeLoop::tick() {
    const uint64_t now = clock_.milliseconds();
    uint32_t elapsed = kXbox360TargetFrameMs;
    if (initialized_) {
        const uint64_t delta = now >= previous_ms_ ? now - previous_ms_ : 0;
        // Large debugger/loading gaps should not advance UI animations by seconds in one frame.
        elapsed = static_cast<uint32_t>(delta > 100 ? 100 : delta);
    }
    initialized_ = true;
    previous_ms_ = now;

    ControllerInput input;
    metrics_.controller_available = controller_.poll_primary(&input) && input.connected;
    presentation_.update(input, elapsed);
    metrics_.elapsed_ms = elapsed;
    if (!renderer_.begin_frame()) return false;
    presentation_.render(renderer_);
    renderer_.end_frame();
    ++metrics_.rendered_frames;
    return true;
}

} // namespace rdk
