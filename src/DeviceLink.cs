using System;

namespace RgbSync
{
    // Holds one device and reopens it after it is unplugged. Used only from the render thread.
    public sealed class DeviceLink<T> : IDisposable where T : class, IDisposable
    {
        static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(1);

        readonly string name;
        readonly Func<T> open;
        readonly Action<string> log;
        T device;
        DateTime nextAttempt = DateTime.MinValue;
        string lastOpenError;

        public DeviceLink(string name, Func<T> open, Action<string> log)
        {
            this.name = name;
            this.open = open;
            this.log = log;
        }

        // The device, or null while it is missing. Tries to reopen at most once per second.
        public T Device
        {
            get
            {
                if (device != null || DateTime.UtcNow < nextAttempt) return device;
                try
                {
                    device = open();
                    lastOpenError = null;
                    log(name + " connected");
                }
                catch (InvalidOperationException ex)
                {
                    nextAttempt = DateTime.UtcNow + RetryInterval;
                    if (ex.Message != lastOpenError) log(name + " unavailable: " + ex.Message);
                    lastOpenError = ex.Message;
                }
                return device;
            }
        }

        // Call when an I/O call on the device threw: drop it and start reconnecting.
        public void Lost(Exception ex)
        {
            log(name + " lost: " + ex.Message);
            device.Dispose();
            device = null;
            nextAttempt = DateTime.UtcNow + RetryInterval;
        }

        public void Dispose()
        {
            if (device != null) device.Dispose();
            device = null;
        }
    }
}
