#include "rdk_renderer.h"

#include <string.h>

#include "rdk_flat_shaders.h"
#include "xsdk/gpu.h"
#include "xsdk/kernel.h"

enum {
    RDK_VERTEX_FLOATS = 8,
    RDK_RECT_VERTICES = 6,
    RDK_RECT_WORDS = RDK_VERTEX_FLOATS * RDK_RECT_VERTICES,
    RDK_VERTEX_BYTES = RDK_RENDERER_MAX_RECTS * RDK_RECT_WORDS * sizeof(uint32_t),
    RDK_FENCE_TIMEOUT_MS = 1000,
};

static const XsdkVertexElement rdk_layout[] = {
    { .usage = XSDK_USAGE_POSITION, .usage_index = 0, .format = XSDK_VERTEX_FLOAT4, .offset_bytes = 0 },
    { .usage = XSDK_USAGE_COLOR, .usage_index = 0, .format = XSDK_VERTEX_FLOAT4, .offset_bytes = 16 },
};

static float rdk_channel(uint32_t value, uint32_t shift) { return (float)((value >> shift) & 0xFFu) / 255.0f; }

static void rdk_vertex(volatile uint32_t *destination, float x, float y, float r, float g, float b, float a)
{
    const float values[RDK_VERTEX_FLOATS] = { x, y, 0.0f, 1.0f, r, g, b, a };
    uint32_t words[RDK_VERTEX_FLOATS];
    memcpy(words, values, sizeof values);
    for (uint32_t index = 0; index < RDK_VERTEX_FLOATS; ++index) destination[index] = words[index];
}

int rdk_renderer_open(RdkRenderer *renderer, uint32_t width, uint32_t height)
{
    if (!renderer || width == 0 || height == 0) return -1;
    memset(renderer, 0, sizeof *renderer);
    renderer->width = width;
    renderer->height = height;
    NTSTATUS status = xsdk_shader_load(&renderer->vertex, rdk_flat_vertex_shader, sizeof rdk_flat_vertex_shader);
    if (NT_SUCCESS(status)) status = xsdk_shader_load(&renderer->pixel, rdk_flat_pixel_shader, sizeof rdk_flat_pixel_shader);
    if (NT_SUCCESS(status)) status = xsdk_shader_set_vertex_layout(&renderer->vertex, rdk_layout, 2, (const uint32_t[]){ RDK_VERTEX_FLOATS * sizeof(float) });
    if (!NT_SUCCESS(status)) { rdk_renderer_close(renderer); return -1; }
    renderer->vertices = xsdk_gpu_alloc(RDK_VERTEX_BYTES);
    if (!renderer->vertices) { rdk_renderer_close(renderer); return -1; }
    return 0;
}

void rdk_renderer_close(RdkRenderer *renderer)
{
    if (!renderer) return;
    if (renderer->vertices) xsdk_gpu_free(renderer->vertices);
    if (renderer->pixel.microcode) xsdk_shader_free(&renderer->pixel);
    if (renderer->vertex.microcode) xsdk_shader_free(&renderer->vertex);
    memset(renderer, 0, sizeof *renderer);
}

int rdk_renderer_begin(RdkRenderer *renderer)
{
    if (!renderer || !renderer->vertices) return -1;
    if (renderer->previous_fence && !NT_SUCCESS(xsdk_gpu_wait(renderer->previous_fence, RDK_FENCE_TIMEOUT_MS))) return -1;
    renderer->rectangles = 0;
    return 0;
}

void rdk_renderer_fill(RdkRenderer *renderer, int32_t x, int32_t y, int32_t width, int32_t height, uint32_t argb)
{
    if (!renderer || renderer->rectangles >= RDK_RENDERER_MAX_RECTS || width <= 0 || height <= 0) return;
    const float left = (float)x / ((float)renderer->width * 0.5f) - 1.0f;
    const float right = (float)(x + width) / ((float)renderer->width * 0.5f) - 1.0f;
    const float top = 1.0f - (float)y / ((float)renderer->height * 0.5f);
    const float bottom = 1.0f - (float)(y + height) / ((float)renderer->height * 0.5f);
    const float r = rdk_channel(argb, 16);
    const float g = rdk_channel(argb, 8);
    const float b = rdk_channel(argb, 0);
    const float a = rdk_channel(argb, 24);
    volatile uint32_t *const at = renderer->vertices + renderer->rectangles * RDK_RECT_WORDS;
    rdk_vertex(at, left, top, r, g, b, a);
    rdk_vertex(at + RDK_VERTEX_FLOATS, right, top, r, g, b, a);
    rdk_vertex(at + RDK_VERTEX_FLOATS * 2, left, bottom, r, g, b, a);
    rdk_vertex(at + RDK_VERTEX_FLOATS * 3, left, bottom, r, g, b, a);
    rdk_vertex(at + RDK_VERTEX_FLOATS * 4, right, top, r, g, b, a);
    rdk_vertex(at + RDK_VERTEX_FLOATS * 5, right, bottom, r, g, b, a);
    ++renderer->rectangles;
}

void rdk_renderer_flush(RdkRenderer *renderer)
{
    if (!renderer || renderer->rectangles == 0) return;
    const uint32_t bytes = renderer->rectangles * RDK_RECT_WORDS * sizeof(uint32_t);
    xsdk_gpu_invalidate(xsdk_gpu_address(renderer->vertices), bytes);
    xsdk_gpu_set_shaders(&renderer->vertex, &renderer->pixel);
    xsdk_gpu_set_vertices(0, xsdk_gpu_address(renderer->vertices), bytes);
    xsdk_gpu_draw(XSDK_PRIMITIVE_TRIANGLE_LIST, renderer->rectangles * RDK_RECT_VERTICES);
    renderer->previous_fence = xsdk_gpu_fence();
}
