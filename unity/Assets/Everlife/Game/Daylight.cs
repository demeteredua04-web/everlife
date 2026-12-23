using System;
using System.Collections.Generic;
using System.Globalization;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Game
{
    /// <summary>A colour in linear light, as three.js keeps it and as a linear-space Unity project wants it.</summary>
    public struct Rgb
    {
        public double r, g, b; public Rgb(double r, double g, double b) { this.r = r; this.g = g; this.b = b; }
        public static double ToLinear(double c) => c < 0.04045 ? c * 0.0773993808 : Math.Pow(c * 0.9478672986 + 0.0521327014, 2.4);
        public static double ToSrgb(double c) => c < 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 0.41666) - 0.055;
        public static Rgb Hex(string h) { Js.HexToRgb(h, out int r, out int g, out int b); return new Rgb(ToLinear(r / 255.0), ToLinear(g / 255.0), ToLinear(b / 255.0)); }
        /// <summary>Back to #rrggbb.</summary>
        public string ToHex() => "#" + H(r) + H(g) + H(b); static string H(double c) => ((int)Js.Round(Js.Clamp(ToSrgb(c) * 255, 0, 255))).ToString("x2", CultureInfo.InvariantCulture);
        public static Rgb Lerp(Rgb a, Rgb b, double t) => new Rgb(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
        public double Distance(Rgb c) { double x = r - c.r, y = g - c.g, z = b - c.b; return Math.Sqrt(x * x + y * y + z * z); }
    }

    /// <summary>A place where a lamp shines.</summary>
    public sealed class LampSpot { public V3 pos; public string color; public double power; }
    /// <summary>One of the few real point lights: always the ones nearest to the camera's target are lit.</summary>
    public struct LampLight { public bool on; public V3 pos; public string color; public double intensity; }

    /// <summary>
    /// Sun, sky and lamps for a time of day, as numbers (Stage.setTime and Stage.lights in src/render/stage.ts).
    /// Intensities are three.js units: directional and hemisphere light with physically based materials, ACES filmic tone mapping.
    /// </summary>
    public sealed class Daylight
    {
        struct Row { public double hour, power; public Rgb sky, sun, fill; public Row(double h, string sky, string sun, double p, string fill) { hour = h; power = p; this.sky = Rgb.Hex(sky); this.sun = Rgb.Hex(sun); this.fill = Rgb.Hex(fill); } }
        // hour, sky, sunlight colour, its strength, fill light
        static readonly Row[] Table =
        {
            new Row(0, "#16203a", "#7f97d6", 0.35, "#39486e"), new Row(5, "#25304f", "#8fa3d8", 0.35, "#46557c"), new Row(6.3, "#e9a987", "#ffb07a", 1.6, "#a08f9c"), new Row(8, "#b5d6ea", "#ffe0b8", 2.6, "#b9cbd8"), new Row(12, "#9fd0ee", "#fff1da", 3.0, "#c5d8e4"),
            new Row(16, "#aed4ea", "#ffe9c4", 3, "#bfd0dc"), new Row(18.6, "#f0b183", "#ffa566", 2, "#b39a9c"), new Row(20.2, "#4b4a72", "#a3a0d8", 0.6, "#57608a"), new Row(22, "#19233f", "#7f97d6", 0.35, "#39486e"), new Row(24, "#16203a", "#7f97d6", 0.35, "#39486e"),
        };
        public const double Exposure = 0.82, FogNear = 80, FogFar = 190, ShadowBias = -0.0004, ShadowNormalBias = 0.03, ShadowNear = 1, ShadowFar = 110; public const int LampCount = 6; public const double LampRange = 9, LampDecay = 1.6;
        /// <summary>Light from below in the hemisphere light (grass).</summary>
        public static readonly Rgb GroundFill = Rgb.Hex("#8d9a72");

        /// <summary>Colour of the sky background and of the fog.</summary>
        public Rgb Sky { get; private set; }
        public Rgb Sun { get; private set; } public double SunPower { get; private set; } public V3 SunPos { get; private set; } public V3 SunTarget { get; private set; }
        /// <summary>Half the width of the square the sun's shadow map covers, metres.</summary>
        public double ShadowSize { get; private set; }
        public Rgb Fill { get; private set; } public double FillPower { get; private set; }
        /// <summary>Strength of the reflections from the surroundings.</summary>
        public double Environment { get; private set; }
        /// <summary>0 = day, 1 = night.</summary>
        public double Night { get; private set; }
        /// <summary>How bright the lamps burn (in the church by day, too).</summary>
        public double Dark { get; private set; }
        /// <summary>Glow of lampshades and candles.</summary>
        public double Glow { get; private set; }

        /// <summary>hour 0–24; w and d are the size of the lot; eye = looking from eye height inside the church.</summary>
        public void Set(double hour, double w, double d, bool eye = false)
        {
            int i = 0; while (i < Table.Length - 2 && Table[i + 1].hour <= hour) i++; Row a = Table[i], b = Table[i + 1]; double t = Js.Clamp((hour - a.hour) / (b.hour - a.hour));
            Sky = Rgb.Lerp(a.sky, b.sky, t); Sun = Rgb.Lerp(a.sun, b.sun, t); SunPower = Js.Lerp(a.power, b.power, t); Fill = Rgb.Lerp(a.fill, b.fill, t);
            Night = 1 - Js.Smooth(5.6, 7.2, hour) * (1 - Js.Smooth(18.4, 20, hour)); FillPower = Js.Lerp(1.15, 0.75, Night); Environment = Js.Lerp(0.42, 0.2, Night);
            // path of the sun (the moon at night); the lowest position is limited, so shadows do not get endless
            bool day = hour > 5.8 && hour < 19.6; double p = day ? (hour - 5.8) / 13.8 : (hour + 24 - 19.6) % 24 / 10.2, ang = Math.PI * Js.Clamp(p, 0.1, 0.9), cx = w / 2, cz = d / 2;
            SunPos = new V3(cx + Math.Cos(ang) * 34, 10 + Math.Sin(ang) * 30, cz + 17); SunTarget = new V3(cx, 0, cz); ShadowSize = Math.Max(w, d) * 0.78;
            Dark = Night; if (eye) { SunPower *= 0.45; FillPower *= 0.95; Environment *= 1.15; Dark = Math.Max(0.62, Night); } Glow = Js.Lerp(0.05, 1.5, Dark);
        }

        public readonly LampLight[] Lamps = new LampLight[LampCount]; readonly double[] near = new double[LampCount];
        /// <summary>Gives the real lights to the lamps nearest to where the camera looks.</summary>
        public void SetLamps(List<LampSpot> spots, V3 target)
        {
            for (int i = 0; i < LampCount; i++) { Lamps[i] = default; near[i] = double.MaxValue; } if (Dark <= 0.03) return; int n = 0;
            foreach (var s in spots)
            {
                double d = (s.pos - target).LengthSq; int at = n; while (at > 0 && d < near[at - 1]) at--; if (at >= LampCount) continue; if (n < LampCount) n++;
                for (int i = n - 1; i > at; i--) { Lamps[i] = Lamps[i - 1]; near[i] = near[i - 1]; } Lamps[at] = new LampLight { on = true, pos = s.pos, color = s.color, intensity = s.power * Dark }; near[at] = d;
            }
        }
    }

    /// <summary>What the three picture qualities mean (Stage.setQuality, Game.applyGrass, SimView.smallTex).</summary>
    public sealed class Quality
    {
        /// <summary>Highest number of rendered pixels per screen point.</summary>
        public double maxPixelRatio; public bool shadows, smallTextures; public int shadowMap; public double grass;
        public static readonly Quality Low = new Quality { maxPixelRatio = 1, shadows = false, shadowMap = 2048, grass = 0.25, smallTextures = true }, Middle = new Quality { maxPixelRatio = 1.6, shadows = true, shadowMap = 2048, grass = 1 }, High = new Quality { maxPixelRatio = 2.5, shadows = true, shadowMap = 4096, grass = 2 };
        public static Quality Of(string q) => q == "alacsony" ? Low : q == "magas" ? High : Middle;
    }
}
