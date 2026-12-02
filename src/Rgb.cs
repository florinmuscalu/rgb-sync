using System;

namespace RgbSync
{
    public struct Rgb
    {
        public byte R, G, B;

        public Rgb(byte r, byte g, byte b) { R = r; G = g; B = b; }

        public static readonly Rgb Black = new Rgb(0, 0, 0);

        public static Rgb FromUnit(double r, double g, double b)
        {
            return new Rgb(ToByte(r), ToByte(g), ToByte(b));
        }

        public Rgb Scale(double k)
        {
            return FromUnit(R / 255.0 * k, G / 255.0 * k, B / 255.0 * k);
        }

        public static Rgb Lerp(Rgb a, Rgb b, double t)
        {
            return FromUnit((a.R + (b.R - a.R) * t) / 255.0, (a.G + (b.G - a.G) * t) / 255.0, (a.B + (b.B - a.B) * t) / 255.0);
        }

        // h in [0,1), full saturation and value.
        public static Rgb FromHue(double h)
        {
            h = (h - Math.Floor(h)) * 6.0;
            int sector = (int)h;
            double f = h - sector;
            switch (sector)
            {
                case 0: return FromUnit(1, f, 0);
                case 1: return FromUnit(1 - f, 1, 0);
                case 2: return FromUnit(0, 1, f);
                case 3: return FromUnit(0, 1 - f, 1);
                case 4: return FromUnit(f, 0, 1);
                default: return FromUnit(1, 0, 1 - f);
            }
        }

        static byte ToByte(double v)
        {
            if (v <= 0) return 0;
            if (v >= 1) return 255;
            return (byte)Math.Round(v * 255.0);
        }
    }
}
