#pragma once
#include <stdbool.h>
#include <stdint.h>
#include <string.h>

// Single owner: scanning and TinyUSB callbacks both run in the tud_task loop.
#define HID_CAPACITY 128u
#define HID_MAX_AGE_MS 250u
#define HID_BYTES 63u

typedef struct {
  char payload[HID_BYTES];
  uint32_t created_ms;
} hid_event;

typedef struct {
  hid_event events[HID_CAPACITY];
  unsigned head, count;
  bool online, reset_pending;
  uint32_t discarded;
} hid_fifo;

static inline void hid_session(hid_fifo *q, bool online)
{
  q->discarded += q->count;
  q->head = q->count = 0;
  q->online = online;
  q->reset_pending = online;
}

// A rotary press and release enter the FIFO together. On overrun abandon
// the entire pending gesture, then clear host state before any new input.
static inline bool hid_push(hid_fifo *q, uint32_t now, const char *first, const char *second)
{
  unsigned needed = second ? 2u : 1u;
  if (!q->online)
    return false;
  if (needed > HID_CAPACITY - q->count)
  {
    hid_session(q, true);
    q->discarded += needed;
    return false;
  }
  for (unsigned i = 0; i < needed; ++i)
  {
    hid_event *e = &q->events[(q->head + q->count++) % HID_CAPACITY];
    e->created_ms = now;
    strncpy(e->payload, i ? second : first, HID_BYTES - 1);
    e->payload[HID_BYTES - 1] = 0;
  }
  return true;
}

static inline void hid_pump(hid_fifo *q, uint32_t now, bool ready, bool (*submit)(const char *))
{
  static const char reset[HID_BYTES] = "YMMK_RESET";
  if (!q->online)
    return;
  if (q->count && now - q->events[q->head].created_ms >= HID_MAX_AGE_MS)
    hid_session(q, true);
  if (!ready)
    return;
  if (q->reset_pending)
  {
    if (submit(reset))
      q->reset_pending = false;
    return;
  }
  if (q->count && submit(q->events[q->head].payload))
  {
    q->head = (q->head + 1) % HID_CAPACITY;
    --q->count;
  }
}

// Two quadrature edges per detent on the target board. Contact bounce
// cancels a preceding partial step; a skipped state breaks the sequence.
static inline int8_t rotary_decode(int8_t *accum, uint8_t prev, uint8_t next)
{
  static const int8_t delta[16] = {
    0,-1,1,0, 1,0,0,-1, -1,0,0,1, 0,1,-1,0
  };
  if (prev == next) return 0;
  int8_t d = delta[(prev << 2) | next];
  *accum = d ? *accum + d : 0;
  if (*accum != 2 && *accum != -2) return 0;
  *accum = 0;
  return d;
}
