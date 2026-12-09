# One Slot per App, with a scroll-picked Strip

When an App has several Windows, the Wheel still shows it as one Slot. Testers said that picking one of those Windows is a blind extra step: they scroll through them while reading the Hub's title line, with no picture of any Window. We keep one Slot per App and show a **Strip** under the Wheel instead. The Strip is a row of live thumbnails of the selected App's Windows. It shows only for display: the mouse wheel or ↑/↓ moves the Selection along it, as scrolling already did, and Click or releasing Alt makes the Switch.

We rejected three other options:

- **A Slot per Window.** This breaks Pins, which belong to an App, and two or three busy Apps would fill a Page.
- **A fan of thumbnails past the rim, reached by continuing the Flick.** A Flick counts only its direction, so its length can't also pick a Window. The fan would also need room around the Wheel that the screen doesn't always have.
- **A real cursor in the Strip.** Moving the pointer into the Strip is a change of mode, and it conflicts with the virtual pointer that stays clamped to the Wheel.

Clicking a thumbnail is left out for now. If testers still ask for it, it can come back as a separate decision.
