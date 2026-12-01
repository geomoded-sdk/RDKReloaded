#ifndef RDK_RENDERER_H
#define RDK_RENDERER_H

#include <stdint.h>

#include "xsdk/shader.h"

/* Bounded, allocation-free-per-frame 2D rectangle renderer for the native dashboard. */
enum { RDK_RENDERER_MAX_RECTS = 96 };

typedef struct {
    XsdkShader vertex;
    XsdkShader pixel;
    volatile uint32_t *vertices;
    uint32_t width;
    uint32_t height;
    uint32_t rectangles;
    uint32_t previous_fence;
} RdkRenderer;

int rdk_renderer_open(RdkRenderer *renderer, uint32_t width, uint32_t height);
void rdk_renderer_close(RdkRenderer *renderer);
int rdk_renderer_begin(RdkRenderer *renderer);
void rdk_renderer_fill(RdkRenderer *renderer, int32_t x, int32_t y, int32_t width, int32_t height, uint32_t argb);
void rdk_renderer_flush(RdkRenderer *renderer);

#endif
