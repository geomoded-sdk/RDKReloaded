#pragma once

#include <stdint.h>

namespace rdk {

// Target constants used by RDK layouts. A platform adapter may letterbox, but must report its actual safe area.
static const uint32_t kXbox360TargetWidth = 1280;
static const uint32_t kXbox360TargetHeight = 720;
static const uint32_t kXbox360TargetFrameMs = 16;

enum ControllerButton : uint32_t {
    ControllerNone = 0,
    ControllerUp = 1 << 0,
    ControllerDown = 1 << 1,
    ControllerLeft = 1 << 2,
    ControllerRight = 1 << 3,
    ControllerConfirm = 1 << 4,
    ControllerBack = 1 << 5,
    ControllerQuickMenu = 1 << 6
};

struct ControllerInput {
    uint32_t held;
    uint32_t pressed;
    bool connected;
    ControllerInput() : held(ControllerNone), pressed(ControllerNone), connected(false) {}
};

struct Color { uint8_t red; uint8_t green; uint8_t blue; uint8_t alpha; };
struct Rect { int32_t x; int32_t y; int32_t width; int32_t height; };
struct FrameMetrics { uint32_t elapsed_ms; uint32_t rendered_frames; bool controller_available; };

class IMonotonicClock {
public:
    virtual ~IMonotonicClock() {}
    virtual uint64_t milliseconds() const = 0;
};

class IControllerSource {
public:
    virtual ~IControllerSource() {}
    virtual bool poll_primary(ControllerInput* input) = 0;
};

class IConsoleRenderer {
public:
    virtual ~IConsoleRenderer() {}
    virtual bool begin_frame() = 0;
    virtual void clear(Color color) = 0;
    virtual void fill_rect(Rect destination, Color color) = 0;
    virtual void draw_text(const char* text, Rect bounds, Color color) = 0;
    virtual void end_frame() = 0;
};

// Native dashboard/Guide implementations consume semantic input only. They must not assume Guide-button capture.
class IConsolePresentation {
public:
    virtual ~IConsolePresentation() {}
    virtual void update(const ControllerInput& input, uint32_t elapsed_ms) = 0;
    virtual void render(IConsoleRenderer& renderer) const = 0;
};

class XboxRuntimeLoop {
public:
    XboxRuntimeLoop(IMonotonicClock& clock, IControllerSource& controller, IConsoleRenderer& renderer, IConsolePresentation& presentation)
        : clock_(clock), controller_(controller), renderer_(renderer), presentation_(presentation), initialized_(false), previous_ms_(0), metrics_{0, 0, false} {}
    bool tick();
    FrameMetrics metrics() const { return metrics_; }
private:
    IMonotonicClock& clock_;
    IControllerSource& controller_;
    IConsoleRenderer& renderer_;
    IConsolePresentation& presentation_;
    bool initialized_;
    uint64_t previous_ms_;
    FrameMetrics metrics_;
};

} // namespace rdk
