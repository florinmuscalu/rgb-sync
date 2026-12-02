using Microsoft.Win32;
using System.Windows.Forms;

namespace RgbSync
{
    // User choices live in HKCU\Software\RgbSync; autostart is the standard HKCU Run key.
    public static class Settings
    {
        const string AppKey = @"Software\RgbSync";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValue = "RgbSync";

        public static string LoadEffect(string defaultName)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(AppKey))
                return k == null ? defaultName : (string)k.GetValue("Effect", defaultName);
        }

        public static Rgb LoadColor(Rgb defaultColor)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(AppKey))
            {
                if (k == null) return defaultColor;
                int v = (int)k.GetValue("Color", (defaultColor.R << 16) | (defaultColor.G << 8) | defaultColor.B);
                return new Rgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
            }
        }

        public static void Save(string effect, Rgb color)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AppKey))
            {
                k.SetValue("Effect", effect);
                k.SetValue("Color", (color.R << 16) | (color.G << 8) | color.B, RegistryValueKind.DWord);
            }
        }

        public static bool StartWithWindows
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue(RunValue) != null;
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue(RunValue, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(RunValue, false);
                }
            }
        }
    }
}
