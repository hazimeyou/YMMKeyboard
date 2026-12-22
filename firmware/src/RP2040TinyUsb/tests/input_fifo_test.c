#include <assert.h>
#include <stdio.h>
#include "../src/input_fifo.h"

static char sent[HID_CAPACITY][HID_BYTES];
static unsigned count;
static bool refuse;

static bool submit(const char *payload)
{
  if (refuse) return false;
  assert(count < HID_CAPACITY);
  memcpy(sent[count++], payload, HID_BYTES);
  return true;
}

static void reset_host(hid_fifo *q)
{
  count = 0;
  hid_pump(q, 0, true, submit);
  assert(count == 1 && !strcmp(sent[0], "YMMK_RESET"));
  count = 0;
}

int main(void)
{
  hid_fifo q = {0};
  for (unsigned mask = 0; mask < 4; ++mask)
  {
    hid_session(&q, true);
    reset_host(&q);
    assert(hid_push(&q, 0, "SW36:P", "SW36:R"));
    hid_pump(&q, 1, mask & 1, submit);
    hid_pump(&q, 2, mask & 2, submit);
    hid_pump(&q, 3, true, submit);
    hid_pump(&q, 4, true, submit);
    assert(count == 2 && !strcmp(sent[0], "SW36:P") && !strcmp(sent[1], "SW36:R"));
  }

  count = 0;
  const char *combo[] = {"K_0_0:P", "K_1_1:P", "K_1_1:R", "K_0_0:R"};
  for (int i = 0; i < 4; ++i) assert(hid_push(&q, 0, combo[i], NULL));
  refuse = true;
  hid_pump(&q, 1, true, submit);
  assert(q.count == 4);
  refuse = false;
  for (int i = 0; i < 4; ++i)
  {
    hid_pump(&q, 2, true, submit);
    assert(!strcmp(sent[i], combo[i]));
  }

  assert(hid_push(&q, 0, "SW36:P", "SW36:R"));
  hid_pump(&q, 1, true, submit);
  assert(q.count == 1);
  hid_session(&q, false);
  assert(!hid_push(&q, 0, "SW37:P", "SW37:R"));
  hid_session(&q, true);
  reset_host(&q);
  assert(!q.count && q.discarded == 1);

  for (unsigned i = 0; i < HID_CAPACITY - 1; ++i)
    assert(hid_push(&q, 0, "K_1_0:P", NULL));
  assert(!hid_push(&q, 0, "SW37:P", "SW37:R"));
  assert(!q.count && q.discarded == HID_CAPACITY + 2);
  reset_host(&q);
  assert(hid_push(&q, UINT32_MAX - 10, "SW36:P", "SW36:R"));
  hid_pump(&q, 240, false, submit);
  assert(!q.count);
  reset_host(&q);

  int8_t accum = 0;
  assert(!rotary_decode(&accum, 0, 2));
  assert(!rotary_decode(&accum, 2, 0) && accum == 0);
  assert(!rotary_decode(&accum, 0, 2));
  assert(!rotary_decode(&accum, 2, 1) && accum == 0);
  for (int run = 0; run < 200; ++run)
  {
    int step = run % 2 ? -1 : 1;
    uint8_t mid = step > 0 ? 2 : 1;
    count = 0;
    for (unsigned i = 0; i < 50; ++i)
    {
      uint8_t from = i % 2 ? 3 : 0;
      assert(!rotary_decode(&accum, from, mid ^ from));
      assert(rotary_decode(&accum, mid ^ from, from ^ 3) == step);
      assert(hid_push(&q, i, step > 0 ? "SW36:P" : "SW37:P", step > 0 ? "SW36:R" : "SW37:R"));
    }
    for (unsigned i = 0; i < 100; ++i)
    {
      hid_pump(&q, 50 + i, true, submit);
      assert(!strcmp(sent[i], step > 0 ? (i % 2 ? "SW36:R" : "SW36:P") : (i % 2 ? "SW37:R" : "SW37:P")));
    }
    assert(count == 100 && !q.count);
  }
  puts("PASS readiness 4/4, retry, combo, reconnect, saturation, expiry, bounce, 10000 detents");
}
