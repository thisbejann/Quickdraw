# One Slot per App, with a scroll-picked Strip

A tester said that picking one of an **App**'s several **Windows** is a blind extra step: they scroll through them while reading the **Hub**'s title line, with no picture of any Window. Quickdraw keeps one **Slot** per App and adds a **Strip** under the **Wheel**: a display-only row of live thumbnails of the selected App's Windows. The mouse wheel or ↑/↓ moves the **Selection** along it, as scrolling already did, and a click or releasing Alt makes the **Switch**.

## Considered Options

- **A Slot per Window**: breaks **Pins**, which belong to an App, and fills **Pages** fast. Rejected.
- **A fan of thumbnails past the rim, reached by continuing the Flick**: picking a Window would mean moving the pointer past the Slot instead of scrolling. Rejected.
- **A real cursor in the Strip**: pointing into the Strip is a change of mode, and it conflicts with the virtual pointer that stays clamped to the Wheel. Rejected.

## Consequences

- The Strip also shows for an App with one Window, as a single larger thumbnail (since #51). It has no Selection ring, because there is nothing to choose between.
- The user can't click a thumbnail. Clicking can come back later as its own decision.
