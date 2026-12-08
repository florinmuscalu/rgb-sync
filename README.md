# RGB Sync

RGB Sync is a Windows tray app that runs the same lighting effects on a HyperX Alloy Origins 65 keyboard and a Razer Abyssus Lite mouse. It talks to both devices over raw HID, so you don't need Razer Synapse, HyperX NGENUITY or OpenRGB installed.

## Supported devices

| Device | USB ID | Lighting |
|---|---|---|
| HyperX Alloy Origins 65 (HP edition) | `03F0:038F` | 77 keys, per-key RGB |
| Razer Abyssus Lite | `1532:0074` | Logo, single RGB zone |
| Lenovo Legion M600 Wireless (on its dongle) | `17EF:60E6` | Scroll wheel only; body LED not supported yet |

The USB IDs are hard-coded, so other models are not detected. The app drives whichever of these devices are plugged in.

The M600 saves every lighting command to its own memory, so the app can't stream colors to it. It changes only when you pick a new effect or color, and it uses its own built-in mode: breathing for Breathe, rainbow for Rainbow wave, and a static color for Solid and Ripple. Its animation runs on the mouse, so it doesn't stay in step with the keyboard, and Exit leaves the last setting in place.

## Features

- Four effects: Solid, Breathe, Rainbow wave and Ripple. Ripple sends a ring out from each key you press.
- While Caps Lock is on, the Caps Lock key lights up white.
- The app places the mouse just to the right of the keyboard and computes one color field for both, so a rainbow wave or a ripple ring reaches the mouse after it crosses the keyboard.
- The effect and color you pick are saved and come back on the next start.
- A "Start with Windows" menu item adds the app to your sign-in startup.
- If you unplug one device, the other keeps running. The app picks the unplugged one up again about a second after you plug it back in.
- The app never writes to device flash. On Exit the mouse returns to its saved default effect, and the keyboard returns to its own lighting as soon as frames stop.

## Build

`build.cmd` uses the C# compiler that ships with Windows (.NET Framework 4.x), so you don't have to install an SDK.

```
build.cmd
```

This produces `bin\RgbSync.exe`. Start it and right-click the tray icon to choose an effect.

## Protocols

[PROTOCOL.md](PROTOCOL.md) covers both devices. Neither openrazer nor OpenRGB supports the Abyssus Lite (`1532:0074`), so I worked out its protocol by probing the mouse. The keyboard packet format and LED layout come from OpenRGB's `HyperXAlloyOrigins60and65Controller`.

## Credits and license

The HyperX keyboard protocol and LED map are based on [OpenRGB](https://gitlab.com/CalcProgrammer1/OpenRGB) (GPL-2.0-or-later), and the Razer report format on [openrazer](https://github.com/openrazer/openrazer). RGB Sync is licensed under GPL-2.0-or-later; see [LICENSE](LICENSE).
