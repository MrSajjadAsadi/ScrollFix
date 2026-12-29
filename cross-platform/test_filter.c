#include <stdio.h>
#include <stdint.h>
#include "scrollfix_filter.h"

static int g_passed = 0;
static int g_failed = 0;

static void check(const char *name, int expected, int actual) {
    if (expected == actual) {
        g_passed++;
    } else {
        g_failed++;
        printf("FAIL [%s]: expected=%d actual=%d\n", name, expected, actual);
    }
}

int main(void) {
    sf_filter f;

    /* 1. Normal same-direction scroll */
    sf_init(&f);
    check("normal_1", 0, sf_process_event(&f, 120, 0, 0));
    check("normal_2", 0, sf_process_event(&f, 120, 0, 30));
    check("normal_3", 0, sf_process_event(&f, -120, 0, 500));

    /* 2. Alternating bounce stream */
    sf_init(&f);
    f.cfg.debounce_ms = 180;
    f.cfg.confirm_ticks = 2;
    {
        int deltas[]   = { 120, -120, 120, -120, 120, -120, 120 };
        uint64_t ts[]  = { 0,   18,   40,  62,   85,  100,  130 };
        int expected[] = { 0,   1,    0,   1,    0,   1,    0   };
        for (int i = 0; i < 7; i++) {
            check("alt", expected[i], sf_process_event(&f, deltas[i], 0, ts[i]));
        }
        check("alt_blocked", 3, (int)f.blocked_count);
        check("alt_passed", 4, (int)f.passed_count);
    }

    /* 3. Confirm ticks reversal */
    sf_init(&f);
    f.cfg.debounce_ms = 300;
    f.cfg.confirm_ticks = 2;
    check("conf_up", 0, sf_process_event(&f, 120, 0, 0));
    check("conf_d1", 1, sf_process_event(&f, -120, 0, 40));
    check("conf_d2", 0, sf_process_event(&f, -120, 0, 80));
    check("conf_up_bounce", 1, sf_process_event(&f, 120, 0, 110));

    /* 4. Strict time-only blocks double bounce */
    sf_init(&f);
    f.cfg.debounce_ms = 250;
    f.cfg.confirm_ticks = 0;
    check("strict_up", 0, sf_process_event(&f, 120, 0, 0));
    check("strict_d1", 1, sf_process_event(&f, -120, 0, 30));
    check("strict_d2", 1, sf_process_event(&f, -120, 0, 60));
    check("strict_after", 0, sf_process_event(&f, -120, 0, 260));

    /* 5. High-resolution fractional deltas */
    sf_init(&f);
    f.cfg.debounce_ms = 250;
    f.cfg.confirm_ticks = 2;
    check("hr_up", 0, sf_process_event(&f, 30, 0, 0));
    for (int i = 1; i <= 7; i++) {
        check("hr_block", 1, sf_process_event(&f, -30, 0, (uint64_t)(i * 20)));
    }
    check("hr_flip", 0, sf_process_event(&f, -30, 0, 160));

    /* 6. Protect UP only */
    sf_init(&f);
    f.cfg.debounce_ms = 200;
    f.cfg.confirm_ticks = 0;
    f.cfg.mode = SF_DIR_PROTECT_UP;
    check("pup_up", 0, sf_process_event(&f, 120, 0, 0));
    check("pup_down_blk", 1, sf_process_event(&f, -120, 0, 50));
    check("pup_down_ok", 0, sf_process_event(&f, -120, 0, 250));
    check("pup_up_free", 0, sf_process_event(&f, 120, 0, 270));

    /* 7. Protect DOWN only */
    sf_init(&f);
    f.cfg.debounce_ms = 200;
    f.cfg.confirm_ticks = 0;
    f.cfg.mode = SF_DIR_PROTECT_DOWN;
    check("pdown_down", 0, sf_process_event(&f, -120, 0, 0));
    check("pdown_up_blk", 1, sf_process_event(&f, 120, 0, 50));
    check("pdown_up_ok", 0, sf_process_event(&f, 120, 0, 250));
    check("pdown_down_free", 0, sf_process_event(&f, -120, 0, 270));

    /* 8. Horizontal independence */
    sf_init(&f);
    f.cfg.debounce_ms = 200;
    f.cfg.confirm_ticks = 0;
    f.cfg.filter_horizontal = 0;
    check("h_v_up", 0, sf_process_event(&f, 120, 0, 0));
    check("h_pass", 0, sf_process_event(&f, -120, 1, 20));
    f.cfg.filter_horizontal = 1;
    check("h_left", 0, sf_process_event(&f, -120, 1, 400));
    check("h_right_blk", 1, sf_process_event(&f, 120, 1, 420));

    /* 9. Blocked events do not extend window */
    sf_init(&f);
    f.cfg.debounce_ms = 150;
    f.cfg.confirm_ticks = 0;
    check("ext_up", 0, sf_process_event(&f, 120, 0, 0));
    check("ext_d1", 1, sf_process_event(&f, -120, 0, 100));
    check("ext_d2", 1, sf_process_event(&f, -120, 0, 140));
    check("ext_d3", 0, sf_process_event(&f, -120, 0, 155));

    printf("C Filter Tests: %d passed, %d failed\n", g_passed, g_failed);
    return g_failed == 0 ? 0 : 1;
}
