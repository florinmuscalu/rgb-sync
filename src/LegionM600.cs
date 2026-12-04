using System;
using System.IO;
using System.Linq;
using Microsoft.Win32.SafeHandles;

namespace RgbSync
{
    public enum LegionMode { Static, Breathing, Rainbow }

    // What the M600 wheel should show. Immutable: a new instance means "send again".
    public sealed class LegionSetting
    {
        public readonly LegionMode Mode;
        public readonly Rgb Color;
        public LegionSetting(LegionMode mode, Rgb color) { Mode = mode; Color = color; }
    }

    // Lenovo Legion M600 Wireless on its dongle, 17EF:60E6. Legion M300 command set, see PROTOCOL.md.
    // Only the wheel LED is known. Every command is saved to the mouse's flash, so the app
    // sends one only when the effect or color changes, never per frame.
    public sealed class LegionM600 : IDisposable
    {
        public const ushort Vid = 0x17EF, Pid = 0x60E6;
        const int ReportLength = 65;
        const byte CmdLighting = 0x25, StatusOk = 0x01, Brightness = 0x64;
        static readonly TimeSpan IoTimeout = TimeSpan.FromSeconds(1);

        readonly SafeFileHandle handle;
        readonly FileStream stream;

        // The setting last confirmed by the mouse; null on a fresh connection.
        public LegionSetting Applied { get; private set; }

        public LegionM600()
        {
            // Interface 2 is the only collection that reports usage page 0x0001, usage 0x0000.
            Hid.DeviceInfo info = Hid.Enumerate(Vid, Pid).FirstOrDefault(d => d.UsagePage == 0x0001 && d.Usage == 0x0000);
            if (info == null) throw new InvalidOperationException("Lenovo Legion M600 not found (17EF:60E6, interface 2).");
            handle = Hid.Open(info.Path, Hid.AccessReadWrite);
            if (handle.IsInvalid) throw new InvalidOperationException("Cannot open Lenovo Legion M600.");
            stream = new FileStream(handle, FileAccess.ReadWrite, ReportLength, false);
        }

        public void Apply(LegionSetting s)
        {
            var p = new byte[ReportLength];
            p[1] = CmdLighting; p[3] = 0x01; p[4] = 0x01; p[5] = 0x0C; // zone 01 01 = wheel
            p[7] = Brightness;
            int checksumEnd;
            switch (s.Mode)
            {
                case LegionMode.Static:
                    p[6] = 0x03; p[9] = s.Color.R; p[10] = s.Color.G; p[11] = s.Color.B;
                    checksumEnd = 0x0C;
                    break;
                case LegionMode.Breathing:
                    p[6] = 0x02; p[9] = 0x02; p[10] = 0x03;
                    p[0x0C] = s.Color.R; p[0x0D] = s.Color.G; p[0x0E] = s.Color.B;
                    p[0x0F] = s.Color.R; p[0x10] = s.Color.G; p[0x11] = s.Color.B;
                    checksumEnd = 0x12;
                    break;
                case LegionMode.Rainbow:
                    p[6] = 0x01; p[9] = 0x0A;
                    checksumEnd = 0x0A;
                    break;
                default:
                    throw new ArgumentException("Unknown mode " + s.Mode);
            }
            int sum = 0;
            for (int i = 0; i < checksumEnd; i++) sum += p[i];
            p[0x40] = (byte)sum;

            Write(p);
            byte[] reply = ReadReply();
            if (reply[2] != StatusOk)
                throw new InvalidOperationException(string.Format("Legion M600 rejected lighting command, status {0:X2}", reply[2]));
            Applied = s;
        }

        public void Dispose()
        {
            stream.Dispose();
            handle.Dispose();
        }

        // Writes block forever on some HID devices; never let one stall the render loop.
        void Write(byte[] report)
        {
            IAsyncResult ar = stream.BeginWrite(report, 0, report.Length, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(IoTimeout)) throw new InvalidOperationException("Legion M600 write timed out.");
            stream.EndWrite(ar);
        }

        // The mouse also sends unsolicited status reports (0x04, 0x0A, 0x0D); skip them.
        byte[] ReadReply()
        {
            DateTime end = DateTime.UtcNow + IoTimeout;
            while (true)
            {
                var buf = new byte[ReportLength];
                IAsyncResult ar = stream.BeginRead(buf, 0, ReportLength, null, null);
                TimeSpan left = end - DateTime.UtcNow;
                if (left <= TimeSpan.Zero || !ar.AsyncWaitHandle.WaitOne(left))
                    throw new InvalidOperationException("Legion M600 did not answer.");
                stream.EndRead(ar);
                if (buf[1] == CmdLighting) return buf;
            }
        }
    }
}
