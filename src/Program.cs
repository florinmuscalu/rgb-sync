using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RgbSync
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            using (var app = new TrayApp())
            {
                Application.Run(app);
            }
        }
    }

    sealed class TrayApp : ApplicationContext
    {
        const int FrameMs = 25;
        static readonly Pos MousePos = new Pos(17, 3);
        static readonly string[] EffectNames = { "Solid", "Breathe", "Rainbow wave", "Ripple" };

        readonly DeviceLink<HyperXKeyboard> keyboard;
        readonly DeviceLink<RazerMouse> mouse;
        readonly DeviceLink<LegionM600> legion;
        readonly NotifyIcon tray;
        readonly Thread renderThread;
        readonly ConcurrentQueue<int> keyPresses = new ConcurrentQueue<int>();
        readonly LowLevelKeyboardProc hookProc; // kept in a field so the GC cannot collect it
        readonly IntPtr hook;
        readonly string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rgb-sync.log");

        volatile Effect effect;
        volatile LegionSetting legionWanted;
        volatile bool running = true;
        Rgb color;
        string effectName;

        public TrayApp()
        {
            keyboard = new DeviceLink<HyperXKeyboard>("Keyboard", () => new HyperXKeyboard(), Log);
            mouse = new DeviceLink<RazerMouse>("Mouse", () => new RazerMouse(), Log);
            legion = new DeviceLink<LegionM600>("Legion M600", () => new LegionM600(), Log);

            var menu = new ContextMenuStrip();
            foreach (string name in EffectNames)
            {
                string n = name;
                menu.Items.Add(new ToolStripMenuItem(n, null, (s, e) => SelectEffect(n)) { Name = n });
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Color...", null, (s, e) => PickColor());
            var autostart = new ToolStripMenuItem("Start with Windows") { CheckOnClick = true, Checked = Settings.StartWithWindows };
            autostart.CheckedChanged += (s, e) => Settings.StartWithWindows = autostart.Checked;
            menu.Items.Add(autostart);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, (s, e) => ExitThread());

            tray = new NotifyIcon { Icon = LoadAppIcon(), Text = "RGB Sync", ContextMenuStrip = menu, Visible = true };

            color = Settings.LoadColor(new Rgb(0, 160, 255));
            SelectEffect(Settings.LoadEffect("Solid"));

            hookProc = OnKeyboardHook;
            hook = SetWindowsHookEx(WH_KEYBOARD_LL, hookProc, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero) throw new InvalidOperationException("SetWindowsHookEx failed, error " + Marshal.GetLastWin32Error());

            timeBeginPeriod(1);
            renderThread = new Thread(RenderLoop) { IsBackground = true, Name = "render" };
            renderThread.Start();

            // Sign-out and shutdown close the app without Exit; restore the mouse then too.
            SystemEvents.SessionEnding += OnSessionEnding;
        }

        void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            Log("Session ending (" + e.Reason + ")");
            ExitThread();
        }

        void SelectEffect(string name)
        {
            switch (name)
            {
                case "Solid": effect = new SolidEffect(color); break;
                case "Breathe": effect = new BreatheEffect(color); break;
                case "Rainbow wave": effect = new RainbowWaveEffect(); break;
                case "Ripple": effect = new RippleEffect(color); break;
                default: throw new ArgumentException("Unknown effect " + name);
            }
            // The M600 cannot take per-frame colors, so it gets the closest built-in mode.
            switch (name)
            {
                case "Breathe": legionWanted = new LegionSetting(LegionMode.Breathing, color); break;
                case "Rainbow wave": legionWanted = new LegionSetting(LegionMode.Rainbow, color); break;
                default: legionWanted = new LegionSetting(LegionMode.Static, color); break;
            }
            effectName = name;
            Settings.Save(effectName, color);
            foreach (string n in EffectNames)
                ((ToolStripMenuItem)tray.ContextMenuStrip.Items[n]).Checked = n == name;
        }

        void PickColor()
        {
            using (var dlg = new ColorDialog { Color = Color.FromArgb(color.R, color.G, color.B), FullOpen = true })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                color = new Rgb(dlg.Color.R, dlg.Color.G, dlg.Color.B);
                SelectEffect(effectName);
            }
        }

        void RenderLoop()
        {
            try
            {
                var clock = Stopwatch.StartNew();
                var leds = new Rgb[HyperXKeyboard.LedCount];
                double lastFrame = 0, maxGap = 0, statsStart = 0;
                int frames = 0;
                while (running)
                {
                    double t = clock.Elapsed.TotalSeconds;
                    Effect fx = effect;
                    int vk;
                    while (keyPresses.TryDequeue(out vk))
                    {
                        int led;
                        if (HyperXKeyboard.VirtualKeyToLed.TryGetValue(vk, out led))
                            fx.KeyPressed(HyperXKeyboard.Layout[led], t);
                    }
                    foreach (var kv in HyperXKeyboard.Layout) leds[kv.Key] = fx.ColorAt(kv.Value, t);
                    // Direct mode hides the keyboard's own Caps Lock indicator, so the app draws it.
                    if (Control.IsKeyLocked(Keys.CapsLock)) leds[HyperXKeyboard.CapsLockLed] = new Rgb(255, 255, 255);
                    Rgb mouseColor = fx.ColorAt(MousePos, t);

                    HyperXKeyboard kb = keyboard.Device;
                    if (kb != null)
                    {
                        try { kb.Send(leds); }
                        catch (InvalidOperationException ex) { keyboard.Lost(ex); }
                    }
                    RazerMouse m = mouse.Device;
                    if (m != null)
                    {
                        try { m.SetColor(mouseColor); }
                        catch (InvalidOperationException ex) { mouse.Lost(ex); }
                    }
                    LegionM600 lg = legion.Device;
                    LegionSetting want = legionWanted;
                    if (lg != null && lg.Applied != want)
                    {
                        try { lg.Apply(want); }
                        catch (InvalidOperationException ex) { legion.Lost(ex); }
                    }

                    frames++;
                    if (lastFrame > 0) maxGap = Math.Max(maxGap, t - lastFrame);
                    lastFrame = t;
                    if (t - statsStart >= 60)
                    {
                        Log(string.Format("frames={0} avg={1:F1}ms max={2:F1}ms", frames, (t - statsStart) * 1000 / frames, maxGap * 1000));
                        frames = 0; maxGap = 0; statsStart = t;
                    }

                    double sleepMs = FrameMs - (clock.Elapsed.TotalSeconds - t) * 1000;
                    if (sleepMs > 0) Thread.Sleep((int)sleepMs);
                }
            }
            catch (Exception ex)
            {
                Log("FATAL " + ex);
                tray.ContextMenuStrip.BeginInvoke(new Action(() =>
                {
                    MessageBox.Show(ex.Message, "RGB Sync stopped", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    ExitThread();
                }));
            }
        }

        readonly object logLock = new object();

        void Log(string line)
        {
            lock (logLock) File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + line + "\r\n");
        }

        IntPtr OnKeyboardHook(int code, IntPtr wParam, IntPtr lParam)
        {
            int msg = wParam.ToInt32();
            if (code >= 0 && (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN))
                keyPresses.Enqueue(Marshal.ReadInt32(lParam));
            return CallNextHookEx(hook, code, wParam, lParam);
        }

        // Loads the embedded app.ico at the tray's small-icon size, so it isn't scaled down from 32px.
        static Icon LoadAppIcon()
        {
            using (Stream s = typeof(TrayApp).Assembly.GetManifestResourceStream("app.ico"))
                return new Icon(s, SystemInformation.SmallIconSize);
        }

        bool exited;

        protected override void ExitThreadCore()
        {
            if (exited) return;
            exited = true;
            SystemEvents.SessionEnding -= OnSessionEnding;
            running = false;
            if (Thread.CurrentThread != renderThread) renderThread.Join();
            UnhookWindowsHookEx(hook);
            timeEndPeriod(1);
            RazerMouse m = mouse.Device;
            if (m != null)
            {
                try { m.Restore(); }
                catch (InvalidOperationException ex) { Log("Mouse restore failed: " + ex.Message); }
            }
            keyboard.Dispose();
            mouse.Dispose();
            legion.Dispose();
            tray.Visible = false;
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tray.Dispose();
            base.Dispose(disposing);
        }

        const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
        delegate IntPtr LowLevelKeyboardProc(int code, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, LowLevelKeyboardProc proc, IntPtr mod, uint threadId);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
    }
}
