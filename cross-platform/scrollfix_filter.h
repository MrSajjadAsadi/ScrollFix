#ifndef SCROLLFIX_FILTER_H
#define SCROLLFIX_FILTER_H

#include <stdint.h>
#include <string.h>

#define SF_STANDARD_DELTA 120
#define SF_VERSION "2.0.0"

typedef enum {
    SF_DIR_BOTH = 0,
    SF_DIR_PROTECT_UP = 1,
    SF_DIR_PROTECT_DOWN = 2
} sf_direction_mode;

typedef struct {
    int enabled;           /* 1 = active, 0 = bypass */
    int debounce_ms;       /* 20..1000 */
    int confirm_ticks;     /* 0 = strict time-only, 2..6 = consecutive opposite notches */
    sf_direction_mode mode;
    int filter_horizontal; /* 1 = filter horizontal axis too */
} sf_config;

typedef struct {
    int last_dir;               /* +1 up/right, -1 down/left, 0 none */
    uint64_t last_ms;           /* monotonic ms timestamp of last accepted tick */
    int pending_opposite_delta; /* accumulated opposite delta (scaled to 120/notch) */
} sf_axis_state;

typedef struct {
    sf_config cfg;
    sf_axis_state vertical;
    sf_axis_state horizontal;
    uint64_t passed_count;
    uint64_t blocked_count;
    uint64_t total_count;
    int last_was_reversal;
    int64_t last_elapsed_ms;
} sf_filter;

static inline int sf_clamp(int val, int min_v, int max_v) {
    if (val < min_v) return min_v;
    if (val > max_v) return max_v;
    return val;
}

static inline void sf_init(sf_filter *f) {
    if (!f) return;
    memset(f, 0, sizeof(*f));
    f->cfg.enabled = 1;
    f->cfg.debounce_ms = 180;
    f->cfg.confirm_ticks = 2;
    f->cfg.mode = SF_DIR_BOTH;
    f->cfg.filter_horizontal = 0;
    f->last_elapsed_ms = -1;
}

static inline void sf_reset_state(sf_filter *f) {
    if (!f) return;
    memset(&f->vertical, 0, sizeof(f->vertical));
    memset(&f->horizontal, 0, sizeof(f->horizontal));
}

static inline void sf_reset_stats(sf_filter *f) {
    if (!f) return;
    f->passed_count = 0;
    f->blocked_count = 0;
    f->total_count = 0;
}

static inline void sf_set_debounce(sf_filter *f, int ms) {
    if (!f) return;
    f->cfg.debounce_ms = sf_clamp(ms, 20, 1000);
}

static inline void sf_set_confirm_ticks(sf_filter *f, int ticks) {
    if (!f) return;
    f->cfg.confirm_ticks = (ticks <= 0) ? 0 : sf_clamp(ticks, 2, 6);
}

/*
 * Returns 1 if the wheel event should be BLOCKED (swallowed), 0 if ALLOWED.
 * delta is scaled to SF_STANDARD_DELTA (120) per standard notch.
 * Positive delta = UP (vertical) or RIGHT (horizontal).
 */
static inline int sf_process_event(sf_filter *f, int delta, int is_horizontal, uint64_t now_ms) {
    if (!f || delta == 0) return 0;

    int axis_enabled = f->cfg.enabled && (!is_horizontal || f->cfg.filter_horizontal);
    int dir = (delta > 0) ? 1 : -1;
    int abs_delta = (delta > 0) ? delta : -delta;

    sf_axis_state *axis = is_horizontal ? &f->horizontal : &f->vertical;
    int64_t elapsed_ms = -1;
    if (axis->last_dir != 0) {
        elapsed_ms = (now_ms >= axis->last_ms) ? (int64_t)(now_ms - axis->last_ms) : 0;
    }

    int should_block = 0;
    int is_reversal = 0;

    if (!axis_enabled || axis->last_dir == 0) {
        axis->last_dir = dir;
        axis->last_ms = now_ms;
        axis->pending_opposite_delta = 0;
    } else if (dir == axis->last_dir) {
        axis->last_ms = now_ms;
        axis->pending_opposite_delta = 0;
    } else {
        int is_protected = is_horizontal ||
            (f->cfg.mode == SF_DIR_BOTH) ||
            (f->cfg.mode == SF_DIR_PROTECT_UP && axis->last_dir > 0) ||
            (f->cfg.mode == SF_DIR_PROTECT_DOWN && axis->last_dir < 0);

        if (!is_protected || elapsed_ms >= f->cfg.debounce_ms) {
            axis->last_dir = dir;
            axis->last_ms = now_ms;
            axis->pending_opposite_delta = 0;
            is_reversal = 1;
        } else if (f->cfg.confirm_ticks >= 2) {
            axis->pending_opposite_delta += abs_delta;
            int required = f->cfg.confirm_ticks * SF_STANDARD_DELTA;
            if (axis->pending_opposite_delta >= required) {
                axis->last_dir = dir;
                axis->last_ms = now_ms;
                axis->pending_opposite_delta = 0;
                is_reversal = 1;
            } else {
                should_block = 1;
            }
        } else {
            should_block = 1;
        }
    }

    f->last_was_reversal = is_reversal;
    f->last_elapsed_ms = elapsed_ms;
    f->total_count++;
    if (should_block) {
        f->blocked_count++;
    } else {
        f->passed_count++;
    }
    return should_block;
}

#endif /* SCROLLFIX_FILTER_H */
