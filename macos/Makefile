CC      := clang
CFLAGS  := -O2 -Wall -Wextra -std=c11
FRAMEWORKS_CLI := -framework CoreGraphics -framework CoreFoundation -framework ApplicationServices
FRAMEWORKS_APP := -framework Cocoa -framework CoreGraphics -framework CoreFoundation -framework ApplicationServices

.PHONY: all cli app test clean

all: cli app

cli: scrollfix

scrollfix: scrollfix.c ../cross-platform/scrollfix_filter.h
	$(CC) $(CFLAGS) scrollfix.c $(FRAMEWORKS_CLI) -o scrollfix

app: ScrollFix.app

ScrollFix.app: ScrollFixApp.m Info.plist ../cross-platform/scrollfix_filter.h
	rm -rf ScrollFix.app
	mkdir -p ScrollFix.app/Contents/MacOS
	cp Info.plist ScrollFix.app/Contents/Info.plist
	$(CC) -O2 -Wall -Wextra -fobjc-arc ScrollFixApp.m $(FRAMEWORKS_APP) -o ScrollFix.app/Contents/MacOS/ScrollFix

test: ../cross-platform/test_filter.c ../cross-platform/scrollfix_filter.h
	$(CC) $(CFLAGS) ../cross-platform/test_filter.c -o test_filter
	./test_filter
	rm -f test_filter

clean:
	rm -rf scrollfix test_filter ScrollFix.app
