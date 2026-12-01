#include "rdk/xbox360_runtime.h"

#include <assert.h>

namespace {
class FakeClock : public rdk::IMonotonicClock {
public:
    uint64_t now;
    FakeClock() : now(0) {}
    uint64_t milliseconds() const override { return now; }
};
class FakeController : public rdk::IControllerSource {
public:
    bool poll_primary(rdk::ControllerInput* input) override { input->connected = true; input->pressed = rdk::ControllerQuickMenu; return true; }
};
class FakeRenderer : public rdk::IConsoleRenderer {
public:
    int begin_count; int end_count;
    FakeRenderer() : begin_count(0), end_count(0) {}
    bool begin_frame() override { ++begin_count; return true; }
    void clear(rdk::Color) override {}
    void fill_rect(rdk::Rect, rdk::Color) override {}
    void draw_text(const char*, rdk::Rect, rdk::Color) override {}
    void end_frame() override { ++end_count; }
};
class FakePresentation : public rdk::IConsolePresentation {
public:
    uint32_t elapsed; uint32_t pressed; int updates; int renders;
    FakePresentation() : elapsed(0), pressed(0), updates(0), renders(0) {}
    void update(const rdk::ControllerInput& input, uint32_t value) override { pressed = input.pressed; elapsed = value; ++updates; }
    void render(rdk::IConsoleRenderer&) const override { const_cast<FakePresentation*>(this)->renders++; }
};
}

int main() {
    FakeClock clock;
    FakeController controller;
    FakeRenderer renderer;
    FakePresentation presentation;
    rdk::XboxRuntimeLoop loop(clock, controller, renderer, presentation);
    assert(loop.tick());
    assert(presentation.elapsed == rdk::kXbox360TargetFrameMs);
    assert(presentation.pressed == rdk::ControllerQuickMenu);
    clock.now = 500;
    assert(loop.tick());
    assert(presentation.elapsed == 100);
    assert(loop.metrics().rendered_frames == 2);
    assert(renderer.begin_count == renderer.end_count);
    return 0;
}
