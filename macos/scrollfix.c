/*
 * ScrollFix for macOS (CLI) — Native CoreGraphics CGEventTap bounce filter.
 * Automatically ignores continuous Trackpad / Magic Mouse gesture scrolling.
 */
#include <ApplicationServices/ApplicationServices.h>
#include <CoreFoundation/CoreFoundation.h>
#include <signal.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>

#include "../cross-platform/scrollfix_filter.h"

static sf_filter g_filter;
static CFMachPortRef g_event_tap = NULL;
static int g_verbose = 0;
static int g_include_continuous = 0;

static uint64_t monotonic_ms(void) {
    struct timespec ts;
    clock_gettime(CLOCK_MONOTONIC, &ts);
    return (uint64_t)ts.tv_sec * 1000ULL + (uint64_t)(ts.tv_nsec / 1000000ULL);
}

static void on_signal(int sig) {
    (void)sig;
    CFRunLoopStop(CFRunLoopGetMain());
}

static CGEventRef event_callback(CGEventTapProxy proxy, CGEventType type, CGEventRef event, void *user_info) {
    (void)proxy;
    (void)user_info;

    if (type == kCGEventTapDisabledByTimeout || type == kCGEventTapDisabledByUserInput) {
        if (g_event_tap) CGEventTapEnable(g_event_tap, true);
        return event;
    }
    if (type != kCGEventScrollWheel) return event;

    int64_t is_continuous = CGEventGetIntegerValueField(event, kCGScrollWheelEventIsContinuous);
    if (is_continuous && !g_include_continuous) return event;

    int64_t dy = CGEventGetIntegerValueField(event, kCGScrollWheelEventDeltaAxis1);
    int64_t dx = CGEventGetIntegerValueField(event, kCGScrollWheelEventDeltaAxis2);
    uint64_t now = monotonic_ms();

    if (dy != 0) {
        int scaled = (int)(dy * SF_STANDARD_DELTA);
        int blk = sf_process_event(&g_filter, scaled, 0, now);
        if (g_verbose) {
            printf("[%s] V %+5d  dt=%4lldms  #%llu\n",
                   blk ? "BLK" : (g_filter.last_was_reversal ? "REV" : "OK "),
                   scaled, (long long)g_filter.last_elapsed_ms, (unsigned long long)g_filter.total_count);
            fflush(stdout);
        }
        if (blk) return NULL;
    }

    if (dx != 0 && g_filter.cfg.filter_horizontal) {
        int scaled_x = (int)(dx * SF_STANDARD_DELTA);
        int blk_x = sf_process_event(&g_filter, scaled_x, 1, now);
        if (blk_x) return NULL;
    }

    return event;
}

static void print_usage(const char *prog) {
    printf("ScrollFix v%s (macOS — CoreGraphics CGEventTap)\n", SF_VERSION);
    printf("Usage: %s [options]\n", prog);
    printf("  --debounce <ms>       Reverse block window, 20-1000 (default: 180)\n");
    printf("  --confirm <n>         0 = strict time-only, 2-6 ticks (default: 2)\n");
    printf("  --mode <both|up|down> Protected direction (default: both)\n");
    printf("  --horizontal          Also filter horizontal scroll wheel\n");
    printf("  --include-continuous  Also filter trackpad/Magic Mouse continuous events\n");
    printf("  --verbose             Print live OK / BLK wheel events\n");
    printf("  --version             Show version\n");
    printf("  --help                Show this help\n");
}

int main(int argc, char **argv) {
    sf_init(&g_filter);

    for (int i = 1; i < argc; i++) {
        if (strcmp(argv[i], "--help") == 0 || strcmp(argv[i], "-h") == 0) {
            print_usage(argv[0]);
            return 0;
        } else if (strcmp(argv[i], "--version") == 0) {
            printf("scrollfix %s\n", SF_VERSION);
            return 0;
        } else if (strcmp(argv[i], "--verbose") == 0 || strcmp(argv[i], "-v") == 0) {
            g_verbose = 1;
        } else if (strcmp(argv[i], "--horizontal") == 0) {
            g_filter.cfg.filter_horizontal = 1;
        } else if (strcmp(argv[i], "--include-continuous") == 0) {
            g_include_continuous = 1;
        } else if (strcmp(argv[i], "--debounce") == 0 && i + 1 < argc) {
            sf_set_debounce(&g_filter, atoi(argv[++i]));
        } else if (strcmp(argv[i], "--confirm") == 0 && i + 1 < argc) {
            sf_set_confirm_ticks(&g_filter, atoi(argv[++i]));
        } else if (strcmp(argv[i], "--mode") == 0 && i + 1 < argc) {
            const char *m = argv[++i];
            if (strcmp(m, "up") == 0) g_filter.cfg.mode = SF_DIR_PROTECT_UP;
            else if (strcmp(m, "down") == 0) g_filter.cfg.mode = SF_DIR_PROTECT_DOWN;
            else g_filter.cfg.mode = SF_DIR_BOTH;
        } else {
            fprintf(stderr, "Unknown option: %s\n", argv[i]);
            print_usage(argv[0]);
            return 1;
        }
    }

    if (!AXIsProcessTrusted()) {
        fprintf(stderr, "Accessibility permission is required.\n");
        fprintf(stderr, "Enable this binary in System Settings -> Privacy & Security -> Accessibility.\n");
    }

    CGEventMask mask = CGEventMaskBit(kCGEventScrollWheel);
    g_event_tap = CGEventTapCreate(
        kCGSessionEventTap,
        kCGHeadInsertEventTap,
        kCGEventTapOptionDefault,
        mask,
        event_callback,
        NULL
    );

    if (!g_event_tap) {
        fprintf(stderr, "Failed to create CGEventTap. Grant Accessibility permission and retry.\n");
        return 1;
    }

    CFRunLoopSourceRef source = CFMachPortCreateRunLoopSource(kCFAllocatorDefault, g_event_tap, 0);
    CFRunLoopAddSource(CFRunLoopGetMain(), source, kCFRunLoopCommonModes);
    CGEventTapEnable(g_event_tap, true);

    signal(SIGINT, on_signal);
    signal(SIGTERM, on_signal);

    printf("ScrollFix v%s active on macOS (debounce=%dms, confirm=%d, mode=%d)\n",
           SF_VERSION, g_filter.cfg.debounce_ms, g_filter.cfg.confirm_ticks, (int)g_filter.cfg.mode);
    printf("Press Ctrl+C to stop.\n");

    CFRunLoopRun();

    printf("\nStopping ScrollFix. Passed=%llu Blocked=%llu\n",
           (unsigned long long)g_filter.passed_count, (unsigned long long)g_filter.blocked_count);
    CFRunLoopRemoveSource(CFRunLoopGetMain(), source, kCFRunLoopCommonModes);
    CFRelease(source);
    CFRelease(g_event_tap);
    return 0;
}
