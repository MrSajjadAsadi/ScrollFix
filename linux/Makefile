CC      := gcc
CFLAGS  := -O2 -Wall -Wextra -std=c11
PREFIX  := /usr/local

.PHONY: all test install uninstall clean

all: scrollfix

scrollfix: scrollfix.c ../cross-platform/scrollfix_filter.h
	$(CC) $(CFLAGS) scrollfix.c -o scrollfix

test: ../cross-platform/test_filter.c ../cross-platform/scrollfix_filter.h
	$(CC) $(CFLAGS) ../cross-platform/test_filter.c -o test_filter
	./test_filter
	rm -f test_filter

install: scrollfix
	install -Dm755 scrollfix $(PREFIX)/bin/scrollfix
	install -Dm644 99-scrollfix.rules /etc/udev/rules.d/99-scrollfix.rules
	@echo "Installed. Reload udev with: sudo udevadm control --reload-rules && sudo udevadm trigger"

uninstall:
	rm -f $(PREFIX)/bin/scrollfix
	rm -f /etc/udev/rules.d/99-scrollfix.rules

clean:
	rm -f scrollfix test_filter
