# RGB Sync

RGB Sync is a small Windows tray app. It plays the same lighting effects on a **HyperX Alloy Origins 65** keyboard and a **Razer Abyssus Lite** mouse at the same time. It talks to both devices over raw HID, so you don't need Razer Synapse, HyperX NGENUITY or OpenRGB.

## Supported devices

| Device | USB ID | Lighting |
|---|---|---|
| HyperX Alloy Origins 65 (HP edition) | `03F0:038F` | 77 keys, per-key RGB |
| Razer Abyssus Lite | `1532:0074` | Logo, single RGB zone |

These two devices are hard-coded. Other models are not detected.

## Features

- **Effects:** Solid, Breathe, Rainbow wave and Ripple. In Ripple, rings spread out from each key you press and reach the mouse last.
- **One colour field for both devices.** The app treats the mouse as a point just to the right of the keyboard, so effects move across both devices together.
- **Colour picker.** The app remembers the effect and colour you chose.
- **Start with Windows** toggle.
- **Hot-plug.** Each device reconnects on its own after you unplug it and plug it back in.
- **Nothing is written to device flash.** When you click Exit, the mouse goes back to its saved default effect. The keyboard goes back to its own lighting as soon as frames stop.

## Build

The app uses the C# compiler that ships with Windows (.NET Framework 4.x), so you don't need an SDK.

```
build.cmd
```

The output is `bin\RgbSync.exe`. Run it, then right-click the tray icon.

## Protocols

[PROTOCOL.md](PROTOCOL.md) describes both protocols.

- **Razer Abyssus Lite (`1532:0074`):** neither openrazer nor OpenRGB supports this mouse, so I worked out its protocol by probing it.
- **Keyboard:** the packet format and LED layout come from OpenRGB's `HyperXAlloyOrigins60and65Controller`.

## Credits and license

- The HyperX keyboard protocol and LED map are based on [OpenRGB](https://gitlab.com/CalcProgrammer1/OpenRGB) (GPL-2.0-or-later).
- The Razer report format is based on [openrazer](https://github.com/openrazer/openrazer).

This project is licensed under GPL-2.0-or-later. See [LICENSE](LICENSE).
