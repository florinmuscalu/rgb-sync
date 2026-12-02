using System;
using System.Linq;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace RgbSync
{
    // Razer Abyssus Lite, 1532:0074. Razer "extended" protocol, logo LED 0x04, see PROTOCOL.md.
    // All writes use storage 0x00 (NOSTORE), so nothing goes to flash.
    public sealed class RazerMouse : IDisposable
    {
        public const ushort Vid = 0x1532, Pid = 0x0074;
        const int ReportLength = 91; // report id 0 + 90-byte Razer report
        const byte TransactionId = 0x1F, LogoLed = 0x04, NoStore = 0x00, VarStore = 0x01;
        const byte StatusBusy = 0x01, StatusOk = 0x02;

        readonly SafeFileHandle handle;
        readonly byte[] defaultEffectArgs;

        public RazerMouse()
        {
            Hid.DeviceInfo info = Hid.Enumerate(Vid, Pid).FirstOrDefault(d => d.FeatureLength == ReportLength);
            if (info == null) throw new InvalidOperationException("Razer Abyssus Lite not found (1532:0074).");
            // The mouse collection is owned by Windows; feature reports work on a zero-access handle.
            handle = Hid.Open(info.Path, Hid.AccessNone);
            if (handle.IsInvalid) throw new InvalidOperationException("Cannot open Razer mouse.");

            // Read the effect saved in flash, not the live one: the live one may still be
            // our custom mode if a previous run ended without Restore (sign-out, kill).
            byte[] state = Transact(0x0F, 0x82, 0x0C, new byte[] { VarStore, LogoLed });
            defaultEffectArgs = new byte[0x0C];
            Array.Copy(state, 9, defaultEffectArgs, 0, defaultEffectArgs.Length);
            defaultEffectArgs[0] = NoStore;

            Transact(0x0F, 0x02, 0x0C, new byte[] { NoStore, 0x00, 0x08 }); // effect: custom frame
        }

        // Sent every frame even when unchanged: a failing send is how an unplug is detected.
        public void SetColor(Rgb c)
        {
            Transact(0x0F, 0x03, 0x08, new byte[] { 0, 0, 0, 0, 0, c.R, c.G, c.B }); // row 0, cols 0..0
        }

        // Put back the mouse's own default effect (the one saved in its flash), live only.
        public void Restore()
        {
            Transact(0x0F, 0x02, 0x0C, defaultEffectArgs);
        }

        public void Dispose() { handle.Dispose(); }

        byte[] Transact(byte commandClass, byte commandId, byte dataSize, byte[] args)
        {
            var request = new byte[ReportLength];
            request[2] = TransactionId;
            request[6] = dataSize;
            request[7] = commandClass;
            request[8] = commandId;
            Array.Copy(args, 0, request, 9, args.Length);
            byte crc = 0;
            for (int i = 3; i < 89; i++) crc ^= request[i]; // report bytes 2..87
            request[89] = crc;

            Hid.SetFeature(handle, request);
            var response = new byte[ReportLength];
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Thread.Sleep(1);
                Hid.GetFeature(handle, response);
                if (response[1] == StatusOk) return response;
                if (response[1] != StatusBusy) break;
            }
            throw new InvalidOperationException(string.Format(
                "Razer command {0:X2}/{1:X2} failed, status {2:X2}", commandClass, commandId, response[1]));
        }
    }
}
