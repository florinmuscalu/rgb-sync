# Device protocols

All devices are driven with plain Windows HID calls, with no vendor software or driver. The keyboard and the Razer take feature reports (`HidD_SetFeature` / `HidD_GetFeature`); the Legion M600 takes output reports through `WriteFile`.

## Razer Abyssus Lite (1532:0074)

openrazer and OpenRGB don't list this mouse. Everything in this section comes from probing it on 2026-12-02.

### Interface

Commands go to USB interface 0, the mouse collection (usage page 0x01, usage 0x02). Its feature report is 91 bytes: report ID 0 followed by the 90-byte Razer report.

Windows owns the mouse collection and refuses to open it for read/write, so open it with 0 access. Feature reports still work on that handle.

### Report layout

Offsets are inside the 90-byte report. Add 1 for the HID buffer.

| Offset | Field |
|---|---|
| 0 | status |
| 1 | transaction id |
| 2-3 | remaining packets |
| 4 | protocol type |
| 5 | data size |
| 6 | command class |
| 7 | command id |
| 8-87 | arguments |
| 88 | CRC |
| 89 | reserved |

The CRC is the XOR of report bytes 2 to 87.

### Transactions

Send the report with SetFeature, wait about 1 ms, then read the response with GetFeature. The status byte is 0x02 for OK, 0x01 for busy (read again), 0x03 for failure and 0x05 for not supported.

Transaction IDs 0x1F, 0x3F and 0xFF all work. The app uses 0x1F.

### Commands

The mouse uses the "extended" LED family, command class 0x0F, and its logo LED is id 0x04. LED 0x05 returns failure. The standard (0x03/0x01) and mouse-extended (0x03/0x0D) families return "not supported".

Set the storage byte to `0x00` (NOSTORE) so nothing is written to flash.

| Command | Class/ID | Size | Arguments |
|---|---|---|---|
| Get live effect | 0F/82 | 0C | `00 04` → response args = current effect (e.g. `00 04 08` = custom frame) |
| Get saved effect | 0F/82 | 0C | `01 04` → effect stored in flash (e.g. `00 04 03 00 28` = spectrum) |
| Static color | 0F/02 | 09 | `00 04 01 00 00 01 R G B` |
| No effect (off) | 0F/02 | 06 | `00 04 00` |
| Custom-frame mode | 0F/02 | 0C | `00 00 08` |
| Frame (custom mode) | 0F/03 | 08 | `00 00 00 00 00 R G B` (row 0, cols 0..0) |
| Brightness | 0F/04 | 03 | `00 04 LL` |

For per-frame colors, switch to custom-frame mode once, then send only 0F/03 frames. You don't need to send 0F/02 again.

To restore the mouse on exit, replay the arguments from "Get saved effect" as 0F/02 with storage 00. The live effect is the wrong source: after a run that ended without restoring (sign-out, kill), it is still custom mode.

## HyperX Alloy Origins 65, HP edition (03F0:038F)

The format comes from OpenRGB's `HyperXAlloyOrigins60and65Controller` and was confirmed on this keyboard.

### Interface

USB interface 3, vendor usage page 0xFF90, with 65-byte feature reports (report ID 0 plus 64 bytes). This interface opens read/write.

Use feature reports only. Output reports (`WriteFile`) block forever on this interface.

### Frames

Each frame is six feature reports. The first is an init report with byte[1]=0x04, byte[2]=0xF2, byte[9]=0x05 and every other byte 0. Five color reports follow, each with 16 LED slots. Slot s holds bytes `s*4+1 .. s*4+4` as `0x81 R G B`. LED index i goes in packet i/16, slot i%16, for 77 LEDs in total.

Resend frames at least every 50 ms or so. When they stop, the keyboard goes back to its own lighting, so it needs no restore step. The app sends a frame every 25 ms. None of these reports writes to flash.

The LED index for each key is in `src/HyperXKeyboard.cs` (`Layout` and `VirtualKeyToLed`).

## Lenovo Legion M600 Wireless, on its dongle (17EF:60E6)

Not in OpenRGB. It accepts the lighting command of the Legion M300 (OpenRGB's `LenovoM300Controller`, PID 60E4). Probed on 2026-12-04, with the mouse on its 2.4 GHz dongle.

### Interface

USB interface 2. Windows reports it as usage page 0x0001, usage 0x0000, with 65-byte input and output reports (report ID 0 plus 64 bytes). It has no value or button caps, and it opens read/write.

Send with `WriteFile` (interrupt OUT). `HidD_SetOutputReport` fails with error 31.

The mouse also sends status reports on this interface without being asked. Byte 1 is the report type:

| Report | Seen | Probably |
|---|---|---|
| `0A 01 00 0x` | on wake and clicks | link or wake state |
| `04 00 00 00 35 00 35` | repeatedly | DPI |
| `0D 01 1B` | once | battery (27%) |
| `0E 01 01` | after a rejected lighting command | error |

### Lighting command (0x25)

Header: byte[1]=0x25, byte[3]=0x01, byte[4]=0x01, byte[5]=0x0C. Bytes 3 and 4 = `01 01` address the scroll-wheel LED. byte[0x40] is a checksum: the sum of bytes 0 up to the end of the mode data, mod 256.

| Mode | Bytes | Checksum over |
|---|---|---|
| Static | [6]=0x03, [7]=brightness (0x01..0x64), [9..11]=R G B | 0..0x0B |
| Breathing | [6]=0x02, [7]=0x64, [9]=0x02, [10]=0x03, [0x0C..0x0E]=color 1, [0x0F..0x11]=color 2 | 0..0x11 |
| Rainbow | [6]=0x01, [7]=0x64, [9]=0x0A | 0..0x09 |

The reply is `25 01 ..` (the echoed command, then status 0x01).

- The setting is saved to flash: a static color survived switching the mouse off and on, so never stream colors to it. Send only when the setting changes.
- The body LED is unknown. byte[4]=0x02, byte[3]=0x02 and byte[4]=0x00 were all followed by the `0E 01 01` error report, and nothing changed. A USB capture of Lenovo's own software is the way to find it.
- Breathing and Rainbow use the M300 layout and have not been confirmed on the M600 yet.
