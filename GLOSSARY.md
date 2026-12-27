# Quickdraw

A Windows tray app that replaces Alt+Tab with a radial weapon wheel for switching between apps.

## Language

### Switching

**Wheel**:
The radial overlay that opens on Alt+Tab, showing one **Slot** per **App** over a grayed-out **Backdrop**.
_Avoid_: switcher, menu, overlay

**Slot**:
One of the eight places around the **Wheel**, drawn as a curved blade. It holds a single **App**, or nothing.
_Avoid_: wedge, segment, tile, item

**App**:
A program with at least one switchable **Window**, such as Edge or Terminal. All of an App's Windows share one **Slot**.
_Avoid_: process, program, application

**Window**:
A top-level window that Windows' own Alt+Tab would list. An **App** has one or more of them.
_Avoid_: view, instance

**Hub**:
The open middle of the **Wheel**. The pointer rests there when the Wheel opens, and a **Flick** starts from it.
_Avoid_: center, origin

**Selection**:
The **Slot** the **Wheel** is pointing at, and within it the **Window** that a **Switch** would bring forward. When the **Strip** shows several Windows, it marks that one.
_Avoid_: highlight, focus, hover

**Strip**:
The row of the selected **App**'s **Window** thumbnails under the **Wheel**, shown whenever that App has a Window. A single Window gets one larger thumbnail; with several, the mouse wheel or ↑/↓ moves the **Selection** along it.
_Avoid_: carousel, preview bar

**Switch**:
Bringing the **Selection**'s **Window** to the front, which closes the **Wheel**.
_Avoid_: equip, activate, focus

**Flick**:
A mouse movement from the **Hub** toward a **Slot**, which selects it. Only its direction counts, so a short Flick and a long one pick the same Slot.
_Avoid_: swipe, aim

**Sensitivity**:
How much a mouse movement moves the **Wheel**'s pointer. Higher Sensitivity leaves the **Hub**'s middle circle and reaches the rim with less hand movement.
_Avoid_: speed, DPI, acceleration

**Animation speed**:
How fast the **Wheel** opens like a camera shutter, as a multiple of its normal 200 ms opening. It has no effect when Windows' animation effects are off, because the Wheel then opens at once.
_Avoid_: duration, shutter speed

**Page**:
One set of eight **Slots** shown on the **Wheel** at a time: an **Apps Page** lists running **Apps**, most recently used first, and the **Pinned Page** lists **Pins**.
_Avoid_: tab, view, ring

**Pin**:
An **App** the user placed on the **Pinned Page**, where it keeps a fixed **Slot**. Choosing a Pin whose App isn't running launches it.
_Avoid_: favorite, bookmark, shortcut

**Version Folder**:
A folder named `app-` plus a version, or just a version, with at least two dotted number parts (`app-1.0.9034`, `1.2.3`). Apps such as Discord install each update in a new one, so a **Pin** matches its **App** in any Version Folder and launches the highest one that holds its `.exe`.
_Avoid_: install folder, build folder

**Quick tap**:
An Alt+Tab released before the **Wheel** appears. It makes a **Switch** to the previous **App** without showing the Wheel.
_Avoid_: fast switch, toggle

**Show delay**:
How long Alt+Tab must be held before the **Wheel** appears, about 150 ms. Releasing sooner is a **Quick tap**.
_Avoid_: hold time, threshold

**Shell overlay**:
A Windows panel that sits above every app window, so the **Wheel** can't draw over it: Start, Search, Notification Center or Quick Settings. Alt+Tab closes it before the Wheel opens.
_Avoid_: flyout, popup, Start menu (when any of them is meant)

**Backdrop**:
The grayed, blurred and dimmed picture of the screen behind the open **Wheel**.
_Avoid_: background, blur

**Settings window**:
Quickdraw's one ordinary window, opened from the tray icon's **Settings…** item or by double-clicking the icon. It holds the same settings as the tray menu, plus **Sensitivity** and **Animation speed**, and each change applies and saves at once. It uses the **Wheel**'s fonts and greys, and the Wheel never lists it.
_Avoid_: preferences, options, dialog
