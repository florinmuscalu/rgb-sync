# Device protocols

Both devices are driven with plain Windows HID feature reports (`HidD_SetFeature` / `HidD_GetFeature`). No vendor software or driver is needed.

## Razer Abyssus Lite (1532:0074)

This mouse is not listed in openrazer or OpenRGB. Everything below was found by probing it on 2026-12-02.

- **Interface:** USB interface 0, the mouse collection (usage page 0x01, usage 0x02). Its feature report length is 91 bytes: report ID 0 followed by the 90-byte Razer report.
  - Windows owns this collection, so opening it for read/write fails. Open it with **0 access**; feature reports still work on that handle.
- **Report layout** (offsets inside the 90-byte report; add 1 for the HID buffer):

  | Offset | Field |
  |---|---|
  | 0 | status |
  | 1 | transaction id |
  | 2–3 | remaining packets |
  | 4 | protocol type |
  | 5 | data size |
  | 6 | command class |
  | 7 | command id |
  | 8–87 | arguments |
  | 88 | CRC |
  | 89 | reserved |

- **CRC:** XOR of report bytes 2..87.
- **Transaction:** send the report with SetFeature, wait about 1 ms, then read the response with GetFeature.
  - Status 0x02 = OK, 0x01 = busy (read again), 0x03 = failure, 0x05 = not supported.
  - Transaction IDs 0x1F, 0x3F and 0xFF all work. The app uses 0x1F.
- **LED family:** the "extended" family, command class 0x0F. The logo LED is id **0x04**. LED 0x05 returns failure. The standard (0x03/0x01) and mouse-extended (0x03/0x0D) families return "not supported".
- **Storage byte:** use `0x00` (NOSTORE) so nothing is written to flash.

| Command | Class/ID | Size | Arguments |
|---|---|---|---|
| Get live effect | 0F/82 | 0C | `00 04` → response args = current effect (e.g. `00 04 08` = custom frame) |
| Get saved effect | 0F/82 | 0C | `01 04` → effect stored in flash (e.g. `00 04 03 00 28` = spectrum) |
| Static color | 0F/02 | 09 | `00 04 01 00 00 01 R G B` |
| No effect (off) | 0F/02 | 06 | `00 04 00` |
| Custom-frame mode | 0F/02 | 0C | `00 00 08` |
| Frame (custom mode) | 0F/03 | 08 | `00 00 00 00 00 R G B` (row 0, cols 0..0) |
| Brightness | 0F/04 | 03 | `00 04 LL` |

- **Per-frame colors:** switch to custom-frame mode once, then send only 0F/03 frames. You do not need to send 0F/02 again.
- **Restore on exit:** replay the Get-saved-effect response arguments as 0F/02 with storage 00.
  - Don't use the live effect for this. After a run that ended without restoring (sign-out, kill), the live effect is still custom mode.

## HyperX Alloy Origins 65, HP edition (03F0:038F)

The format comes from OpenRGB's `HyperXAlloyOrigins60and65Controller`. It was confirmed on this keyboard.

- **Interface:** USB interface 3, vendor usage page 0xFF90. Feature reports are 65 bytes (report ID 0 plus 64 bytes). This interface opens read/write.
- **Use feature reports only.** Output reports (`WriteFile`) block forever on this interface.
- **Each frame** is 6 feature reports:
  1. An init report: byte[1]=0x04, byte[2]=0xF2, byte[9]=0x05, all other bytes 0.
  2. Five color reports, 16 LED slots each. Slot s occupies bytes `s*4+1 .. s*4+4` = `0x81 R G B`. LED index i is in packet i/16, slot i%16. The LED count is 77.
- **Keep sending frames.** Resend at least every ~50 ms. When frames stop, the keyboard goes back to its own lighting by itself, so it needs no restore step. The app sends a frame every 25 ms.
- **Not saved:** none of these reports writes to flash.
- **LED map:** the LED index for each key is in `src/HyperXKeyboard.cs` (`Layout`, `VirtualKeyToLed`).
