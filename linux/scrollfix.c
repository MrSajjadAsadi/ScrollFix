/*
 * ScrollFix for Linux — Native evdev + uinput mouse wheel bounce filter
 * Works on BOTH Wayland and X11 with zero external dependencies.
 */
#define _GNU_SOURCE
#include <dirent.h>
#include <errno.h>
#include <fcntl.h>
#include <linux/input.h>
#include <linux/uinput.h>
#include <signal.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/ioctl.h>
#include <time.h>
#include <unistd.h>

#include "../cross-platform/scrollfix_filter.h"

#ifndef REL_WHEEL_HI_RES
#define REL_WHEEL_HI_RES 0x0b
#endif
#ifndef REL_HWHEEL_HI_RES
#define REL_HWHEEL_HI_RES 0x0c
#endif

#define TEST_BIT(bit, arr) (((arr)[(bit) / 8] >> ((bit) % 8)) & 1)

static volatile sig_atomic_t g_running = 1;

static void on_signal(int sig) {
    (void)sig;
    g_running = 0;
}

static uint64_t monotonic_ms(void) {
    struct timespec ts;
    clock_gettime(CLOCK_MONOTONIC, &ts);
    return (uint64_t)ts.tv_sec * 1000ULL + (uint64_t)(ts.tv_nsec / 1000000ULL);
}

static int has_wheel(int fd, int *has_hi_res) {
    unsigned char rel_bits[(REL_MAX + 7) / 8];
    unsigned char key_bits[(KEY_MAX + 7) / 8];
    memset(rel_bits, 0, sizeof(rel_bits));
    memset(key_bits, 0, sizeof(key_bits));

    if (ioctl(fd, EVIOCGBIT(EV_REL, sizeof(rel_bits)), rel_bits) < 0) return 0;
    if (ioctl(fd, EVIOCGBIT(EV_KEY, sizeof(key_bits)), key_bits) < 0) return 0;

    int wheel = TEST_BIT(REL_WHEEL, rel_bits) || TEST_BIT(REL_WHEEL_HI_RES, rel_bits);
    int btn = TEST_BIT(BTN_LEFT, key_bits);
    if (has_hi_res) *has_hi_res = TEST_BIT(REL_WHEEL_HI_RES, rel_bits);
    return wheel && btn;
}

static int list_or_find_device(int list_only, char *out_path, size_t out_size) {
    DIR *dir = opendir("/dev/input");
    if (!dir) {
        perror("opendir(/dev/input)");
        return -1;
    }

    int found = 0;
    struct dirent *ent;
    while ((ent = readdir(dir)) != NULL) {
        if (strncmp(ent->d_name, "event", 5) != 0) continue;
        char path[280];
        snprintf(path, sizeof(path), "/dev/input/%s", ent->d_name);

        int fd = open(path, O_RDONLY | O_NONBLOCK);
        if (fd < 0) continue;

        char name[256] = "Unknown";
        ioctl(fd, EVIOCGNAME(sizeof(name)), name);
        if (strstr(name, "ScrollFix") != NULL) {
            close(fd);
            continue;
        }

        int hi_res = 0;
        if (has_wheel(fd, &hi_res)) {
            found++;
            if (list_only) {
                printf("  %s  —  %s%s\n", path, name, hi_res ? " [hi-res]" : "");
            } else if (out_path && out_path[0] == '\0') {
                snprintf(out_path, out_size, "%s", path);
            }
        }
        close(fd);
    }

    closedir(dir);
    return found;
}

static int create_uinput_clone(int src_fd) {
    int ufd = open("/dev/uinput", O_WRONLY | O_NONBLOCK);
    if (ufd < 0) {
        perror("open(/dev/uinput)");
        fprintf(stderr, "Hint: install linux/99-scrollfix.rules or run with sudo.\n");
        return -1;
    }

    unsigned char ev_bits[(EV_MAX + 7) / 8] = {0};
    unsigned char key_bits[(KEY_MAX + 7) / 8] = {0};
    unsigned char rel_bits[(REL_MAX + 7) / 8] = {0};
    unsigned char msc_bits[(MSC_MAX + 7) / 8] = {0};

    ioctl(src_fd, EVIOCGBIT(0, sizeof(ev_bits)), ev_bits);
    ioctl(src_fd, EVIOCGBIT(EV_KEY, sizeof(key_bits)), key_bits);
    ioctl(src_fd, EVIOCGBIT(EV_REL, sizeof(rel_bits)), rel_bits);
    ioctl(src_fd, EVIOCGBIT(EV_MSC, sizeof(msc_bits)), msc_bits);

    if (TEST_BIT(EV_KEY, ev_bits)) {
        ioctl(ufd, UI_SET_EVBIT, EV_KEY);
        for (int i = 0; i < KEY_MAX; i++) {
            if (TEST_BIT(i, key_bits)) ioctl(ufd, UI_SET_KEYBIT, i);
        }
    }
    if (TEST_BIT(EV_REL, ev_bits)) {
        ioctl(ufd, UI_SET_EVBIT, EV_REL);
        for (int i = 0; i < REL_MAX; i++) {
            if (TEST_BIT(i, rel_bits)) ioctl(ufd, UI_SET_RELBIT, i);
        }
    }
    if (TEST_BIT(EV_MSC, ev_bits)) {
        ioctl(ufd, UI_SET_EVBIT, EV_MSC);
        for (int i = 0; i < MSC_MAX; i++) {
            if (TEST_BIT(i, msc_bits)) ioctl(ufd, UI_SET_MSCBIT, i);
        }
    }
    ioctl(ufd, UI_SET_EVBIT, EV_SYN);

    struct uinput_setup usetup;
    memset(&usetup, 0, sizeof(usetup));
    struct input_id id;
    memset(&id, 0, sizeof(id));
    if (ioctl(src_fd, EVIOCGID, &id) == 0) {
        usetup.id = id;
    } else {
        usetup.id.bustype = BUS_USB;
        usetup.id.vendor = 0x1234;
        usetup.id.product = 0x5678;
    }
    snprintf(usetup.name, UINPUT_MAX_NAME_SIZE, "ScrollFix Virtual Mouse");

    if (ioctl(ufd, UI_DEV_SETUP, &usetup) < 0 || ioctl(ufd, UI_DEV_CREATE) < 0) {
        perror("uinput setup/create");
        close(ufd);
        return -1;
    }
    return ufd;
}

static void print_usage(const char *prog) {
    printf("ScrollFix v%s (Linux — evdev/uinput, Wayland & X11)\n", SF_VERSION);
    printf("Usage: %s [options]\n", prog);
    printf("  --list              List detected mouse wheel devices\n");
    printf("  --device <path>     Input device (e.g. /dev/input/event4)\n");
    printf("  --debounce <ms>     Reverse block window, 20-1000 (default: 180)\n");
    printf("  --confirm <n>       0 = strict time-only, 2-6 ticks (default: 2)\n");
    printf("  --mode <both|up|down>  Protected direction (default: both)\n");
    printf("  --horizontal        Also filter horizontal scroll wheel\n");
    printf("  --verbose           Print live OK / BLK wheel events\n");
    printf("  --version           Show version\n");
    printf("  --help              Show this help\n");
}

int main(int argc, char **argv) {
    sf_filter filter;
    sf_init(&filter);

    char device_path[280] = {0};
    int list_only = 0;
    int verbose = 0;

    for (int i = 1; i < argc; i++) {
        if (strcmp(argv[i], "--help") == 0 || strcmp(argv[i], "-h") == 0) {
            print_usage(argv[0]);
            return 0;
        } else if (strcmp(argv[i], "--version") == 0) {
            printf("scrollfix %s\n", SF_VERSION);
            return 0;
        } else if (strcmp(argv[i], "--list") == 0) {
            list_only = 1;
        } else if (strcmp(argv[i], "--verbose") == 0 || strcmp(argv[i], "-v") == 0) {
            verbose = 1;
        } else if (strcmp(argv[i], "--horizontal") == 0) {
            filter.cfg.filter_horizontal = 1;
        } else if (strcmp(argv[i], "--device") == 0 && i + 1 < argc) {
            snprintf(device_path, sizeof(device_path), "%s", argv[++i]);
        } else if (strcmp(argv[i], "--debounce") == 0 && i + 1 < argc) {
            sf_set_debounce(&filter, atoi(argv[++i]));
        } else if (strcmp(argv[i], "--confirm") == 0 && i + 1 < argc) {
            sf_set_confirm_ticks(&filter, atoi(argv[++i]));
        } else if (strcmp(argv[i], "--mode") == 0 && i + 1 < argc) {
            const char *m = argv[++i];
            if (strcmp(m, "up") == 0) filter.cfg.mode = SF_DIR_PROTECT_UP;
            else if (strcmp(m, "down") == 0) filter.cfg.mode = SF_DIR_PROTECT_DOWN;
            else filter.cfg.mode = SF_DIR_BOTH;
        } else {
            fprintf(stderr, "Unknown option: %s\n", argv[i]);
            print_usage(argv[0]);
            return 1;
        }
    }

    if (list_only) {
        printf("Detected mouse wheel devices:\n");
        int n = list_or_find_device(1, NULL, 0);
        if (n == 0) printf("  (none found — check read permissions on /dev/input/event*)\n");
        return 0;
    }

    if (device_path[0] == '\0') {
        if (list_or_find_device(0, device_path, sizeof(device_path)) <= 0 || device_path[0] == '\0') {
            fprintf(stderr, "No mouse wheel device found. Use --list or --device /dev/input/eventX.\n");
            return 1;
        }
    }

    int src_fd = open(device_path, O_RDONLY);
    if (src_fd < 0) {
        perror(device_path);
        fprintf(stderr, "Hint: add user to 'input' group and install linux/99-scrollfix.rules, or run with sudo.\n");
        return 1;
    }

    int has_hi_res = 0;
    has_wheel(src_fd, &has_hi_res);

    int ufd = create_uinput_clone(src_fd);
    if (ufd < 0) {
        close(src_fd);
        return 1;
    }

    /* Brief pause so udev registers the virtual device before grabbing the physical one */
    usleep(120000);

    if (ioctl(src_fd, EVIOCGRAB, 1) < 0) {
        perror("EVIOCGRAB");
        ioctl(ufd, UI_DEV_DESTROY);
        close(ufd);
        close(src_fd);
        return 1;
    }

    signal(SIGINT, on_signal);
    signal(SIGTERM, on_signal);

    printf("ScrollFix v%s active on %s (debounce=%dms, confirm=%d, mode=%d, hi-res=%s)\n",
           SF_VERSION, device_path, filter.cfg.debounce_ms, filter.cfg.confirm_ticks,
           (int)filter.cfg.mode, has_hi_res ? "yes" : "no");
    printf("Press Ctrl+C to stop.\n");

    struct input_event ev;
    int v_blocked_in_frame = 0;
    int h_blocked_in_frame = 0;
    int v_decided_in_frame = 0;
    int h_decided_in_frame = 0;

    while (g_running) {
        ssize_t n = read(src_fd, &ev, sizeof(ev));
        if (n < 0) {
            if (errno == EINTR) continue;
            perror("read");
            break;
        }
        if (n != (ssize_t)sizeof(ev)) continue;

        int forward = 1;

        if (ev.type == EV_SYN && ev.code == SYN_REPORT) {
            v_blocked_in_frame = 0;
            h_blocked_in_frame = 0;
            v_decided_in_frame = 0;
            h_decided_in_frame = 0;
        } else if (ev.type == EV_REL && ev.code == REL_WHEEL_HI_RES && ev.value != 0) {
            v_decided_in_frame = 1;
            v_blocked_in_frame = sf_process_event(&filter, ev.value, 0, monotonic_ms());
            if (v_blocked_in_frame) forward = 0;
            if (verbose) {
                printf("[%s] V-HR %+4d  dt=%4lldms  #%llu\n",
                       v_blocked_in_frame ? "BLK" : (filter.last_was_reversal ? "REV" : "OK "),
                       ev.value, (long long)filter.last_elapsed_ms, (unsigned long long)filter.total_count);
                fflush(stdout);
            }
        } else if (ev.type == EV_REL && ev.code == REL_WHEEL && ev.value != 0) {
            if (has_hi_res && v_decided_in_frame) {
                if (v_blocked_in_frame) forward = 0;
            } else {
                int blk = sf_process_event(&filter, ev.value * SF_STANDARD_DELTA, 0, monotonic_ms());
                v_blocked_in_frame = blk;
                v_decided_in_frame = 1;
                if (blk) forward = 0;
                if (verbose) {
                    printf("[%s] V    %+4d  dt=%4lldms  #%llu\n",
                           blk ? "BLK" : (filter.last_was_reversal ? "REV" : "OK "),
                           ev.value * SF_STANDARD_DELTA, (long long)filter.last_elapsed_ms,
                           (unsigned long long)filter.total_count);
                    fflush(stdout);
                }
            }
        } else if (ev.type == EV_REL && ev.code == REL_HWHEEL_HI_RES && ev.value != 0) {
            h_decided_in_frame = 1;
            h_blocked_in_frame = sf_process_event(&filter, ev.value, 1, monotonic_ms());
            if (h_blocked_in_frame) forward = 0;
        } else if (ev.type == EV_REL && ev.code == REL_HWHEEL && ev.value != 0) {
            if (has_hi_res && h_decided_in_frame) {
                if (h_blocked_in_frame) forward = 0;
            } else {
                int blk = sf_process_event(&filter, ev.value * SF_STANDARD_DELTA, 1, monotonic_ms());
                h_blocked_in_frame = blk;
                h_decided_in_frame = 1;
                if (blk) forward = 0;
            }
        }

        if (forward) {
            if (write(ufd, &ev, sizeof(ev)) < 0 && errno != EAGAIN) {
                perror("write(uinput)");
            }
        }
    }

    printf("\nStopping ScrollFix. Passed=%llu Blocked=%llu\n",
           (unsigned long long)filter.passed_count, (unsigned long long)filter.blocked_count);
    ioctl(src_fd, EVIOCGRAB, 0);
    ioctl(ufd, UI_DEV_DESTROY);
    close(ufd);
    close(src_fd);
    return 0;
}
