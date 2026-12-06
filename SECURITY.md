# Security policy

## Supported versions

Only the [latest release](https://github.com/thisbejann/Quickdraw/releases/latest) gets security fixes. Update to it before you report a problem.

## What the input hooks do

Quickdraw installs a system-wide low-level keyboard hook and, while the Wheel is open, a low-level mouse hook. It acts only on Alt+Tab and the Alt release that ends it, the Wheel's own keys (Esc, the arrows, Q and E), the mouse wheel and mouse movement, and passes every other key to Windows unchanged. Nothing leaves the PC: Quickdraw makes no network connections, and it never stores keystrokes.

## Reporting a vulnerability

Do not open a public issue. Report it privately with the **Report a vulnerability** button on the repo's [Security tab](https://github.com/thisbejann/Quickdraw/security), and include the Quickdraw version, your Windows version and the steps to reproduce it.

You can expect:

- An answer within about a week.
- Updates while the fix is in progress, and a note when it ships.
- Credit in the release notes and the advisory, if you want it.
