# Replace Alt+Tab with a non-elevated low-level keyboard hook that falls back to Windows

Quickdraw takes over Alt+Tab itself instead of using a hotkey of its own, because the point is that the **Wheel** is how you switch, with no new habit to learn. It catches the keys with a low-level keyboard hook in an ordinary, non-elevated tray app, and the hook does as little as possible: whenever the Wheel can't open, Alt+Tab goes through to Windows unchanged. A broken or hung Quickdraw must never leave anyone without Alt+Tab.

## Considered Options

- **A separate hotkey (for example Alt+Q)**: safer, but then the Wheel sits next to Alt+Tab instead of replacing it. Rejected.
- **Running elevated (a scheduled task or a helper)**: would also catch Alt+Tab while an admin window has focus, but it runs with admin rights all the time and needs an elevated install. Rejected for v1 and kept as a possible later ticket.
- **UIAccess, so the Wheel can draw above a Shell overlay**: Start and the other Shell overlays live in a window band above every app window, and only a UIAccess app can draw there. UIAccess needs a signed `.exe` installed under Program Files, which breaks the portable single `.exe` of ADR 0002. Rejected.

## Consequences

- While an elevated window has focus, Windows doesn't send the hook those keys, so the native Alt+Tab appears. This is expected, not a bug.
- While a Shell overlay (Start, Search, Notification Center, Quick Settings) has focus, Quickdraw sends it Esc, with Alt lifted around the Esc because Alt+Esc leaves it open, and then carries on as usual. If the overlay still has focus when the Show delay ends, the Wheel stays hidden and Windows' own Alt+Tab opens instead.
- Windows removes a hook that takes too long to respond. The hook therefore only decides what to do with each key and hands every other job to the UI thread.
