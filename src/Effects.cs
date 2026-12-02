using System;
using System.Collections.Generic;

namespace RgbSync
{
    // An effect is a color field over the desk: keyboard keys and the mouse are points in it.
    // Coordinates are key units; the keyboard spans x 0..14, y 0..4, the mouse sits to its right.
    public abstract class Effect
    {
        public abstract Rgb ColorAt(Pos p, double t);
        public virtual void KeyPressed(Pos p, double t) { }
    }

    public sealed class SolidEffect : Effect
    {
        readonly Rgb color;
        public SolidEffect(Rgb color) { this.color = color; }
        public override Rgb ColorAt(Pos p, double t) { return color; }
    }

    public sealed class BreatheEffect : Effect
    {
        const double PeriodSeconds = 4.0;
        readonly Rgb color;
        public BreatheEffect(Rgb color) { this.color = color; }

        public override Rgb ColorAt(Pos p, double t)
        {
            double k = 0.5 - 0.5 * Math.Cos(2 * Math.PI * t / PeriodSeconds);
            return color.Scale(0.05 + 0.95 * k);
        }
    }

    public sealed class RainbowWaveEffect : Effect
    {
        const double Width = 20.0, Speed = 0.25; // key units per full hue cycle, cycles per second
        public override Rgb ColorAt(Pos p, double t)
        {
            return Rgb.FromHue(p.X / Width - t * Speed);
        }
    }

    // Rings expand from each pressed key and travel across the keyboard to the mouse.
    public sealed class RippleEffect : Effect
    {
        const double Speed = 12.0, RingWidth = 1.5, LifeSeconds = 2.0, Background = 0.08;
        readonly Rgb color;
        readonly List<KeyValuePair<Pos, double>> presses = new List<KeyValuePair<Pos, double>>();

        public RippleEffect(Rgb color) { this.color = color; }

        public override void KeyPressed(Pos p, double t)
        {
            presses.Add(new KeyValuePair<Pos, double>(p, t));
        }

        public override Rgb ColorAt(Pos p, double t)
        {
            presses.RemoveAll(e => t - e.Value > LifeSeconds);
            double level = Background;
            foreach (var e in presses)
            {
                double age = t - e.Value;
                double dx = p.X - e.Key.X, dy = p.Y - e.Key.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                double ring = 1.0 - Math.Abs(dist - age * Speed) / RingWidth;
                if (ring > 0) level = Math.Max(level, ring * (1.0 - age / LifeSeconds));
            }
            return color.Scale(level);
        }
    }
}
