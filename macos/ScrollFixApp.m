/*
 * ScrollFix for macOS — Native Menu Bar App (AppKit + CoreGraphics CGEventTap)
 * Zero external dependencies; compiles directly with Apple clang.
 */
#import <Cocoa/Cocoa.h>
#import <ApplicationServices/ApplicationServices.h>
#include <time.h>
#include "../cross-platform/scrollfix_filter.h"

static sf_filter g_filter;
static CFMachPortRef g_event_tap = NULL;

static uint64_t monotonic_ms(void) {
    struct timespec ts;
    clock_gettime(CLOCK_MONOTONIC, &ts);
    return (uint64_t)ts.tv_sec * 1000ULL + (uint64_t)(ts.tv_nsec / 1000000ULL);
}

static CGEventRef tap_callback(CGEventTapProxy proxy, CGEventType type, CGEventRef event, void *userInfo) {
    (void)proxy;
    (void)userInfo;

    if (type == kCGEventTapDisabledByTimeout || type == kCGEventTapDisabledByUserInput) {
        if (g_event_tap) CGEventTapEnable(g_event_tap, true);
        return event;
    }
    if (type != kCGEventScrollWheel) return event;

    /* Automatically skip Trackpad & Magic Mouse smooth continuous gestures */
    if (CGEventGetIntegerValueField(event, kCGScrollWheelEventIsContinuous) != 0) {
        return event;
    }

    int64_t dy = CGEventGetIntegerValueField(event, kCGScrollWheelEventDeltaAxis1);
    int64_t dx = CGEventGetIntegerValueField(event, kCGScrollWheelEventDeltaAxis2);
    uint64_t now = monotonic_ms();

    if (dy != 0 && sf_process_event(&g_filter, (int)(dy * SF_STANDARD_DELTA), 0, now)) {
        return NULL;
    }
    if (dx != 0 && g_filter.cfg.filter_horizontal && sf_process_event(&g_filter, (int)(dx * SF_STANDARD_DELTA), 1, now)) {
        return NULL;
    }
    return event;
}

@interface AppDelegate : NSObject <NSApplicationDelegate, NSMenuDelegate>
@property (strong, nonatomic) NSStatusItem *statusItem;
@property (strong, nonatomic) NSMenuItem *toggleItem;
@property (strong, nonatomic) NSMenuItem *statsItem;
@property (strong, nonatomic) NSMenuItem *horizItem;
@property (strong, nonatomic) NSMenuItem *permItem;
@property (strong, nonatomic) NSMutableArray<NSMenuItem *> *presetItems;
@property (strong, nonatomic) NSMutableArray<NSMenuItem *> *modeItems;
@property (strong, nonatomic) NSMutableArray<NSMenuItem *> *confirmItems;
@property (assign, nonatomic) CFRunLoopSourceRef runLoopSource;
@end

@implementation AppDelegate

- (void)loadDefaults {
    NSUserDefaults *ud = [NSUserDefaults standardUserDefaults];
    sf_init(&g_filter);
    if ([ud objectForKey:@"enabled"]) g_filter.cfg.enabled = [ud boolForKey:@"enabled"] ? 1 : 0;
    if ([ud objectForKey:@"debounceMs"]) sf_set_debounce(&g_filter, (int)[ud integerForKey:@"debounceMs"]);
    if ([ud objectForKey:@"confirmTicks"]) sf_set_confirm_ticks(&g_filter, (int)[ud integerForKey:@"confirmTicks"]);
    if ([ud objectForKey:@"mode"]) g_filter.cfg.mode = (sf_direction_mode)[ud integerForKey:@"mode"];
    if ([ud objectForKey:@"horizontal"]) g_filter.cfg.filter_horizontal = [ud boolForKey:@"horizontal"] ? 1 : 0;
}

- (void)saveDefaults {
    NSUserDefaults *ud = [NSUserDefaults standardUserDefaults];
    [ud setBool:(g_filter.cfg.enabled != 0) forKey:@"enabled"];
    [ud setInteger:g_filter.cfg.debounce_ms forKey:@"debounceMs"];
    [ud setInteger:g_filter.cfg.confirm_ticks forKey:@"confirmTicks"];
    [ud setInteger:(NSInteger)g_filter.cfg.mode forKey:@"mode"];
    [ud setBool:(g_filter.cfg.filter_horizontal != 0) forKey:@"horizontal"];
    [ud synchronize];
}

- (NSImage *)makeIcon:(BOOL)active {
    NSImage *img = [NSImage imageWithSize:NSMakeSize(18, 18) flipped:NO drawingHandler:^BOOL(NSRect dstRect) {
        (void)dstRect;
        [[NSColor blackColor] setStroke];
        [[NSColor blackColor] setFill];

        NSBezierPath *body = [NSBezierPath bezierPathWithRoundedRect:NSMakeRect(4.5, 2.0, 9.0, 14.0) xRadius:4.4 yRadius:4.4];
        [body setLineWidth:1.6];
        [body stroke];

        NSBezierPath *wheel = [NSBezierPath bezierPathWithRoundedRect:NSMakeRect(7.9, 9.5, 2.2, 4.0) xRadius:1.1 yRadius:1.1];
        [wheel fill];

        if (!active) {
            NSBezierPath *slash = [NSBezierPath bezierPath];
            [slash moveToPoint:NSMakePoint(3.0, 3.0)];
            [slash lineToPoint:NSMakePoint(15.0, 15.0)];
            [slash setLineWidth:1.8];
            [slash setLineCapStyle:NSLineCapStyleRound];
            [slash stroke];
        }
        return YES;
    }];
    [img setTemplate:YES];
    return img;
}

- (void)installTap {
    if (g_event_tap) return;
    CGEventMask mask = CGEventMaskBit(kCGEventScrollWheel);
    g_event_tap = CGEventTapCreate(
        kCGSessionEventTap,
        kCGHeadInsertEventTap,
        kCGEventTapOptionDefault,
        mask,
        tap_callback,
        NULL
    );
    if (g_event_tap) {
        self.runLoopSource = CFMachPortCreateRunLoopSource(kCFAllocatorDefault, g_event_tap, 0);
        CFRunLoopAddSource(CFRunLoopGetMain(), self.runLoopSource, kCFRunLoopCommonModes);
        CGEventTapEnable(g_event_tap, true);
    }
}

- (void)applicationDidFinishLaunching:(NSNotification *)notification {
    (void)notification;
    [self loadDefaults];

    NSDictionary *opts = @{ (__bridge NSString *)kAXTrustedCheckOptionPrompt: @YES };
    AXIsProcessTrustedWithOptions((__bridge CFDictionaryRef)opts);
    [self installTap];

    self.statusItem = [[NSStatusBar systemStatusBar] statusItemWithLength:NSVariableStatusItemLength];
    NSMenu *menu = [[NSMenu alloc] init];
    menu.delegate = self;

    NSMenuItem *title = [[NSMenuItem alloc] initWithTitle:[NSString stringWithFormat:@"ScrollFix v%s", SF_VERSION] action:nil keyEquivalent:@""];
    [title setEnabled:NO];
    [menu addItem:title];

    self.statsItem = [[NSMenuItem alloc] initWithTitle:@"Passed: 0  •  Blocked: 0" action:nil keyEquivalent:@""];
    [self.statsItem setEnabled:NO];
    [menu addItem:self.statsItem];

    self.permItem = [[NSMenuItem alloc] initWithTitle:@"Grant Accessibility Permission..." action:@selector(openAccessibility:) keyEquivalent:@""];
    [menu addItem:self.permItem];

    [menu addItem:[NSMenuItem separatorItem]];

    self.toggleItem = [[NSMenuItem alloc] initWithTitle:@"Pause Filter" action:@selector(toggleEnabled:) keyEquivalent:@"p"];
    [menu addItem:self.toggleItem];

    /* Presets submenu */
    NSMenuItem *presetsRoot = [[NSMenuItem alloc] initWithTitle:@"Debounce Window" action:nil keyEquivalent:@""];
    NSMenu *presetsMenu = [[NSMenu alloc] init];
    self.presetItems = [NSMutableArray array];
    NSArray *presets = @[ @120, @180, @250, @300, @450 ];
    for (NSNumber *n in presets) {
        NSMenuItem *it = [[NSMenuItem alloc] initWithTitle:[NSString stringWithFormat:@"%d ms", n.intValue]
                                                    action:@selector(selectPreset:)
                                             keyEquivalent:@""];
        it.tag = n.integerValue;
        [presetsMenu addItem:it];
        [self.presetItems addObject:it];
    }
    presetsRoot.submenu = presetsMenu;
    [menu addItem:presetsRoot];

    /* Direction submenu */
    NSMenuItem *modeRoot = [[NSMenuItem alloc] initWithTitle:@"Protected Direction" action:nil keyEquivalent:@""];
    NSMenu *modeMenu = [[NSMenu alloc] init];
    self.modeItems = [NSMutableArray array];
    NSArray *modeTitles = @[ @"Both (Up & Down)", @"Protect UP only", @"Protect DOWN only" ];
    for (NSUInteger i = 0; i < modeTitles.count; i++) {
        NSMenuItem *it = [[NSMenuItem alloc] initWithTitle:modeTitles[i] action:@selector(selectMode:) keyEquivalent:@""];
        it.tag = (NSInteger)i;
        [modeMenu addItem:it];
        [self.modeItems addObject:it];
    }
    modeRoot.submenu = modeMenu;
    [menu addItem:modeRoot];

    /* Confirm ticks submenu */
    NSMenuItem *confRoot = [[NSMenuItem alloc] initWithTitle:@"Reversal Threshold" action:nil keyEquivalent:@""];
    NSMenu *confMenu = [[NSMenu alloc] init];
    self.confirmItems = [NSMutableArray array];
    NSArray *confPairs = @[ @[@0, @"Strict (time only)"], @[@2, @"2 consecutive ticks"], @[@3, @"3 consecutive ticks"] ];
    for (NSArray *pair in confPairs) {
        NSMenuItem *it = [[NSMenuItem alloc] initWithTitle:pair[1] action:@selector(selectConfirm:) keyEquivalent:@""];
        it.tag = [pair[0] integerValue];
        [confMenu addItem:it];
        [self.confirmItems addObject:it];
    }
    confRoot.submenu = confMenu;
    [menu addItem:confRoot];

    self.horizItem = [[NSMenuItem alloc] initWithTitle:@"Filter Horizontal Wheel" action:@selector(toggleHorizontal:) keyEquivalent:@""];
    [menu addItem:self.horizItem];

    [menu addItem:[[NSMenuItem alloc] initWithTitle:@"Reset Stats" action:@selector(resetStats:) keyEquivalent:@""]];
    [menu addItem:[NSMenuItem separatorItem]];
    [menu addItem:[[NSMenuItem alloc] initWithTitle:@"Quit ScrollFix" action:@selector(quitApp:) keyEquivalent:@"q"]];

    self.statusItem.menu = menu;
    [self refreshMenu];
}

- (void)menuWillOpen:(NSMenu *)menu {
    (void)menu;
    if (!g_event_tap && AXIsProcessTrusted()) {
        [self installTap];
    }
    [self refreshMenu];
}

- (void)refreshMenu {
    BOOL active = (g_filter.cfg.enabled != 0) && (g_event_tap != NULL);
    self.statusItem.button.image = [self makeIcon:active];
    self.toggleItem.title = active ? @"Pause Filter" : @"Enable Filter";

    uint64_t total = g_filter.passed_count + g_filter.blocked_count;
    double pct = total > 0 ? ((double)g_filter.blocked_count * 100.0) / (double)total : 0.0;
    self.statsItem.title = [NSString stringWithFormat:@"Passed: %llu  •  Blocked: %llu (%.1f%%)",
                            (unsigned long long)g_filter.passed_count,
                            (unsigned long long)g_filter.blocked_count,
                            pct];
    self.permItem.hidden = AXIsProcessTrusted();
    self.horizItem.state = g_filter.cfg.filter_horizontal ? NSControlStateValueOn : NSControlStateValueOff;

    for (NSMenuItem *it in self.presetItems) {
        it.state = (it.tag == g_filter.cfg.debounce_ms) ? NSControlStateValueOn : NSControlStateValueOff;
    }
    for (NSMenuItem *it in self.modeItems) {
        it.state = (it.tag == (NSInteger)g_filter.cfg.mode) ? NSControlStateValueOn : NSControlStateValueOff;
    }
    for (NSMenuItem *it in self.confirmItems) {
        it.state = (it.tag == g_filter.cfg.confirm_ticks) ? NSControlStateValueOn : NSControlStateValueOff;
    }
}

- (void)toggleEnabled:(id)sender {
    (void)sender;
    if (!g_event_tap) [self installTap];
    g_filter.cfg.enabled = g_filter.cfg.enabled ? 0 : 1;
    sf_reset_state(&g_filter);
    [self saveDefaults];
    [self refreshMenu];
}

- (void)selectPreset:(NSMenuItem *)sender {
    sf_set_debounce(&g_filter, (int)sender.tag);
    [self saveDefaults];
    [self refreshMenu];
}

- (void)selectMode:(NSMenuItem *)sender {
    g_filter.cfg.mode = (sf_direction_mode)sender.tag;
    sf_reset_state(&g_filter);
    [self saveDefaults];
    [self refreshMenu];
}

- (void)selectConfirm:(NSMenuItem *)sender {
    sf_set_confirm_ticks(&g_filter, (int)sender.tag);
    [self saveDefaults];
    [self refreshMenu];
}

- (void)toggleHorizontal:(id)sender {
    (void)sender;
    g_filter.cfg.filter_horizontal = g_filter.cfg.filter_horizontal ? 0 : 1;
    [self saveDefaults];
    [self refreshMenu];
}

- (void)resetStats:(id)sender {
    (void)sender;
    sf_reset_stats(&g_filter);
    [self refreshMenu];
}

- (void)openAccessibility:(id)sender {
    (void)sender;
    NSURL *url = [NSURL URLWithString:@"x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility"];
    [[NSWorkspace sharedWorkspace] openURL:url];
}

- (void)quitApp:(id)sender {
    (void)sender;
    [NSApp terminate:nil];
}

- (void)applicationWillTerminate:(NSNotification *)notification {
    (void)notification;
    if (self.runLoopSource) {
        CFRunLoopRemoveSource(CFRunLoopGetMain(), self.runLoopSource, kCFRunLoopCommonModes);
        CFRelease(self.runLoopSource);
        self.runLoopSource = NULL;
    }
    if (g_event_tap) {
        CFRelease(g_event_tap);
        g_event_tap = NULL;
    }
}

@end

int main(int argc, const char * argv[]) {
    (void)argc;
    (void)argv;
    @autoreleasepool {
        NSApplication *app = [NSApplication sharedApplication];
        [app setActivationPolicy:NSApplicationActivationPolicyAccessory];
        AppDelegate *delegate = [[AppDelegate alloc] init];
        [app setDelegate:delegate];
        [app run];
    }
    return 0;
}
