# Changelog

All notable changes to this project are documented here.
The format is based on Keep a Changelog, and this project uses Semantic Versioning (major.minor.patch).

## [0.3.0] - 2026-12-08

### Added
- The app has its own icon in the tray and in Explorer, in place of the standard Windows one.

### Fixed
- The Caps Lock key now lights white while Caps Lock is on. Before, the effects covered the keyboard's own indicator.

## [0.2.0] - 2026-12-04

### Added
- Lenovo Legion M600 Wireless (on its dongle) support for the scroll-wheel LED. It follows the chosen effect with the mouse's own static, breathing and rainbow modes, and updates only when you change the effect or color, because the mouse saves each change to its memory.
- PROTOCOL.md documents the Legion M600 lighting command. The body LED is not supported yet.

## [0.1.1] - 2026-12-02

### Fixed
- Signing out or shutting down now puts the mouse back to its own lighting, the same as Exit.

## [0.1.0] - 2026-12-02

### Added
- Tray app that drives a HyperX Alloy Origins 65 keyboard and a Razer Abyssus Lite mouse over raw HID, with no vendor software.
- Four effects shared by both devices: Solid, Breathe, Rainbow wave and Ripple (rings from each key press that reach the mouse last).
- Color picker; the chosen effect and color are remembered between runs.
- "Start with Windows" option.
- Each device reconnects on its own after being unplugged, while the other keeps running.
- On exit the mouse goes back to its own default lighting; nothing is written to device flash.
- PROTOCOL.md documenting the Abyssus Lite (1532:0074) protocol, which no other project supports yet.
