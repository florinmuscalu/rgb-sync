# Device protocols

Both devices take plain Windows HID feature reports (`HidD_SetFeature` / `HidD_GetFeature`). No vendor software or driver is involved.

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
