using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32.SafeHandles;

namespace RgbSync
{
    // HyperX Alloy Origins 65 (HP), 03F0:038F. Direct per-key mode, see PROTOCOL.md.
    // The firmware drops back to its own lighting when frames stop, so there is no restore step.
    public sealed class HyperXKeyboard : IDisposable
    {
        public const ushort Vid = 0x03F0, Pid = 0x038F;
        public const int LedCount = 77;
        public const int CapsLockLed = 30;
        const int ReportLength = 65, SlotsPerPacket = 16, Packets = 5;

        readonly SafeFileHandle handle;
        readonly byte[] initReport = new byte[ReportLength];
        readonly byte[] colorReport = new byte[ReportLength];

        public HyperXKeyboard()
        {
            Hid.DeviceInfo info = Hid.Enumerate(Vid, Pid).FirstOrDefault(d => d.UsagePage == 0xFF90);
            if (info == null) throw new InvalidOperationException("HyperX Alloy Origins 65 not found (03F0:038F, usage page FF90).");
            handle = Hid.Open(info.Path, Hid.AccessReadWrite);
            if (handle.IsInvalid) throw new InvalidOperationException("Cannot open HyperX keyboard RGB interface.");
            initReport[1] = 0x04; initReport[2] = 0xF2; initReport[9] = 0x05;
        }

        // colors[i] is LED index i (see Layout). Must be resent at least every ~50 ms to stay in direct mode.
        public void Send(Rgb[] colors)
        {
            if (colors.Length != LedCount) throw new ArgumentException("Expected " + LedCount + " colors.");
            Hid.SetFeature(handle, initReport);
            for (int p = 0; p < Packets; p++)
            {
                Array.Clear(colorReport, 0, ReportLength);
                for (int s = 0; s < SlotsPerPacket; s++)
                {
                    int led = p * SlotsPerPacket + s;
                    if (led >= LedCount) break;
                    colorReport[s * 4 + 1] = 0x81;
                    colorReport[s * 4 + 2] = colors[led].R;
                    colorReport[s * 4 + 3] = colors[led].G;
                    colorReport[s * 4 + 4] = colors[led].B;
                }
                Hid.SetFeature(handle, colorReport);
            }
        }

        public void Dispose() { handle.Dispose(); }

        // LED index -> (column, row) on the 5x15 grid. Indices not listed have no physical key.
        public static readonly Dictionary<int, Pos> Layout = BuildLayout();

        // Windows virtual-key code -> LED index, for key-press effects.
        public static readonly Dictionary<int, int> VirtualKeyToLed = new Dictionary<int, int>
        {
            { 0x1B, 1 }, { 0x31, 2 }, { 0x32, 3 }, { 0x33, 4 }, { 0x34, 5 }, { 0x35, 6 }, { 0x36, 7 }, { 0x37, 8 },
            { 0x38, 9 }, { 0x39, 10 }, { 0x30, 11 }, { 0xBD, 12 }, { 0xBB, 13 }, { 0x08, 15 }, { 0x24, 69 },
            { 0x09, 16 }, { 'Q', 17 }, { 'W', 18 }, { 'E', 19 }, { 'R', 20 }, { 'T', 21 }, { 'Y', 22 }, { 'U', 23 },
            { 'I', 24 }, { 'O', 25 }, { 'P', 26 }, { 0xDB, 27 }, { 0xDD, 28 }, { 0xDC, 29 }, { 0x2E, 70 },
            { 0x14, 30 }, { 'A', 31 }, { 'S', 32 }, { 'D', 33 }, { 'F', 34 }, { 'G', 35 }, { 'H', 36 }, { 'J', 37 },
            { 'K', 38 }, { 'L', 39 }, { 0xBA, 40 }, { 0xDE, 41 }, { 0x0D, 43 }, { 0x21, 71 },
            { 0xA0, 44 }, { 'Z', 46 }, { 'X', 47 }, { 'C', 48 }, { 'V', 49 }, { 'B', 50 }, { 'N', 51 }, { 'M', 52 },
            { 0xBC, 53 }, { 0xBE, 54 }, { 0xBF, 55 }, { 0xA1, 57 }, { 0x26, 73 }, { 0x22, 72 },
            { 0xA2, 58 }, { 0x5B, 59 }, { 0xA4, 60 }, { 0x20, 62 }, { 0xA5, 64 }, { 0x25, 74 }, { 0x28, 75 }, { 0x27, 76 },
        };

        static Dictionary<int, Pos> BuildLayout()
        {
            const int NA = -1;
            int[][] rows =
            {
                new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 15, 69 },
                new[] { 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 70 },
                new[] { 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, NA, 43, 71 },
                new[] { 44, NA, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 57, 73, 72 },
                new[] { 58, 59, 60, 61, NA, NA, 62, NA, NA, 63, 64, 68, 74, 75, 76 },
            };
            var layout = new Dictionary<int, Pos>();
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] != NA) layout.Add(rows[y][x], new Pos(x, y));
            return layout;
        }
    }

    public struct Pos
    {
        public double X, Y;
        public Pos(double x, double y) { X = x; Y = y; }
    }
}
