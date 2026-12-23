using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Game
{
    /// <summary>Where the pointer touches the body: nearest vertex, place and surface direction in the studio, distance from the camera.</summary>
    public struct BodyHit { public int v; public V3 p, n; public double d; }

    /// <summary>The person standing in the character editor. The drawing side implements it with the people code.</summary>
    public interface IFigure
    {
        /// <summary>Show this appearance (called often while something is changing).</summary>
        void Set(Appearance a, string stage, string outfit);
        /// <summary>Metres, after the last Set.</summary>
        double Height { get; }
        /// <summary>Turned to this angle; babies lie. Also moves breathing, blinking and so on.</summary>
        void Update(double dt, double yaw, bool lying);
        bool Hit(Ray r, out BodyHit hit);
        /// <summary>Body region of a vertex: an id from BodyParts.</summary>
        string RegionOf(int v);
        /// <summary>The vertex on the unchanged base body (data units, about a tenth of a millimetre).</summary>
        V3 BasePoint(int v);
        /// <summary>A movement in the studio turned into data units at this vertex.</summary>
        V3 ToBase(int v, V3 move);
    }

    /// <summary>
    /// The character editor's stage: a figure that can be turned, zoomed and shaped by dragging (src/render/studio.ts).
    /// Changes are eased, so the figure never jumps. Works without a figure too (nothing can be touched then).
    /// </summary>
    public sealed class Studio
    {
        public IFigure Figure; public Studio(IFigure figure = null) { Figure = figure; }
        /// <summary>Size of the picture, and how much of it the editor's panel covers on the left and at the bottom (px).</summary>
        public double Width = 1280, Height = 720, InsetLeft, InsetBottom;

        // ---- camera ----
        double yaw, bodyYaw, y = 1, d = 4, ty = 1, td = 4, headY = 1.6, tilt = 0.05, tiltNow = 0.05; bool lying;
        public const double Fov = 30; public double ZoomFactor { get; private set; } = 1; public bool Face { get; private set; } public double Yaw => yaw;
        public V3 CamPos { get; private set; } public V3 CamLookAt => new V3(0, y, 0); public V3 Right { get; private set; } = new V3(1, 0, 0); public V3 Up { get; private set; } = V3.Up; public V3 Back { get; private set; } = new V3(0, 0, 1);
        /// <summary>The picture is shifted by this many pixels, so the figure stands in the free part.</summary>
        public double ShiftX => -InsetLeft / 2; public double ShiftY => InsetBottom / 2;
        public void Frame(bool face, double? turn = null) { if ((turn != null && face != Face) || (turn ?? 0) != 0) yaw = turn ?? 0; Face = face; Aim(); }
        void Aim() { if (lying) { ty = 0.12; td = Face ? 1.3 : 2; return; } ty = Face ? headY - 0.13 : headY * 0.5; td = Face ? 1.05 : headY * 2.35; }
        public void Rotate(double dx, double dy = 0) { yaw += dx * 0.01; tilt = Math.Max(-0.5, Math.Min(0.9, tilt + dy * 0.006)); }
        public void Zoom(double f) => ZoomFactor = Math.Max(0.35, Math.Min(1.8, ZoomFactor * f)); public void ResetZoom(double k = 1) => ZoomFactor = k;
        public Ray RayAt(double px, double py)
        {
            double tan = Math.Tan(Fov * Math.PI / 360), nx = px / Width * 2 - 1, ny = 1 - py / Height * 2; return new Ray(CamPos, (Right * (tan * Width / Height * (nx + 2 * ShiftX / Width)) + Up * (tan * (ny - 2 * ShiftY / Height)) - Back).Normalized);
        }

        // ---- easing towards the wanted appearance ----
        Appearance want, shown; string stage, outfit; bool dirty; double clock, skinT = -1e9;
        public Appearance Wanted => want;
        public void Set(Appearance a, string st, string o) { bool n = want == null || stage != st; want = a; stage = st; outfit = o; lying = st == "ujszulott"; if (n) shown = null; dirty = true; }
        public void Refresh() => dirty = true;
        static T Copy<T>(T v) => Json.Read<T>(Json.Write(v));
        static bool Same(object a, object b) => Json.Write(a) == Json.Write(b);
        /// <summary>Numbers approach the wanted ones, everything else is taken over at once. True while not there yet.</summary>
        bool Ease(double k)
        {
            var T = want; if (shown == null) { shown = Copy(T); return false; } var S = shown; bool far = false; double Go(double c, double t, double e) { double q = t - c; if (Math.Abs(q) < e) return t; far = true; return c + q * k; }
            foreach (var key in S.morphs.Keys.Concat(T.morphs.Keys).Distinct().ToList()) { double v = Go(S.morphs[key], T.morphs[key], 0.004); if (v != 0 || T.morphs.Has(key)) S.morphs[key] = v; else S.morphs.Remove(key); }
            S.height = Go(S.height, T.height, 0.0004); var h = T.hair; var H = new Hair { style = h.style, color = h.color, color2 = h.color2, mode = h.mode, bangs = h.bangs, strands = h.strands };
            H.length = Go(S.hair.length, h.length, 0.012); H.volume = Go(S.hair.volume, h.volume, 0.012); H.bangLen = Go(S.hair.bangLen ?? 0, h.bangLen ?? 0, 0.012); H.strandLen = Go(S.hair.strandLen ?? 0, h.strandLen ?? 0, 0.012); S.hair = H;
            // shaped points that are new start from zero, removed ones fade out to zero
            string Id(Sculpt q) => q.v + "|" + q.r + "|" + q.m + "|" + q.z; var old = new Map<Sculpt>(); foreach (var q in S.sculpt ?? new List<Sculpt>()) old[Id(q)] = q; var o = new List<Sculpt>();
            foreach (var t in T.sculpt ?? new List<Sculpt>()) { var p = old[Id(t)]; old.Remove(Id(t)); o.Add(new Sculpt { v = t.v, r = t.r, m = t.m, z = t.z, d = t.d.Select((v, n) => Go(p != null ? p.d[n] : 0, v, 1.2)).ToArray() }); }
            foreach (var p in old.Values) { var q = p.d.Select(v => Go(v, 0, 1.2)).ToArray(); if (q.Any(v => v != 0)) o.Add(new Sculpt { v = p.v, r = p.r, m = p.m, z = p.z, d = q }); } S.sculpt = o;
            if (!Same(S.skin, T.skin) || !Same(S.makeup, T.makeup)) { if (clock - skinT > 0.09) { skinT = clock; S.skin = T.skin.Clone(); S.makeup = T.makeup.Clone(); } else far = true; }
            S.baseBody = T.baseBody; S.presets = T.presets; S.eyeColor = T.eyeColor; S.facialHair = T.facialHair; S.glasses = T.glasses; S.jewel = T.jewel; S.stole = T.stole; S.under = T.under; S.outfits = T.outfits; return far;
        }

        // ---- looking at the body: only for editing, the person's clothes do not change ----
        /// <summary>Show in underwear, or without hair.</summary>
        public bool ViewUnder, ViewBald;
        /// <summary>Underwear is shown because the underwear page is open.</summary>
        public bool ForceUnder;
        Appearance Worn(Appearance a)
        {
            bool un = ViewUnder || ForceUnder; if (!un && !ViewBald) return a; var h = a.hair; var outfits = a.outfits; if (un) { outfits = a.outfits.Clone(); outfits[outfit] = new Outfit(); }
            return new Appearance { baseBody = a.baseBody, presets = a.presets, morphs = a.morphs, skin = a.skin, eyeColor = a.eyeColor, hair = !ViewBald ? h : new Hair { style = "kopasz", color = h.color, color2 = h.color2, mode = h.mode, length = h.length, volume = h.volume, bangs = h.bangs, bangLen = h.bangLen, strands = h.strands, strandLen = h.strandLen }, facialHair = a.facialHair, makeup = a.makeup, glasses = a.glasses, under = a.under, jewel = a.jewel, stole = a.stole, vest = a.vest, height = a.height, sculpt = a.sculpt, outfits = outfits };
        }

        // ---- shaping with the mouse or a finger ----
        public const string Pull = "huz", Swell = "dagaszt", Smooth = "vissza";
        public bool SculptOn, Mirror = true; public string SculptMode = Pull; public double BrushSize = 0.4;
        /// <summary>The body part being shaped ("" = none); BodyParts has the names.</summary>
        public string Part { get; private set; } = "";
        public Action OnPart = () => { }, OnSculpt = () => { };
        /// <summary>Faint highlight of the chosen part; 0 = not shown.</summary>
        public double GlowOpacity { get; private set; }
        double glowT;
        /// <summary>Ring around the area that will move. Radius is of its outer edge; Normal is the direction it faces.</summary>
        public bool RingVisible { get; private set; } public V3 RingPos { get; private set; } public V3 RingNormal { get; private set; } public double RingRadius { get; private set; }
        readonly List<string> undo = new List<string>(); public bool CanUndo => undo.Count > 0; public void ResetUndo() => undo.Clear();
        sealed class Grabbed { public int v; public V3 at, n; public Sculpt q; public double[] from; public double dist; }
        Grabbed grab;
        static double Len(double[] d) => Math.Sqrt(d[0] * d[0] + d[1] * d[1] + d[2] * d[2]);
        static List<Sculpt> ReadList(string s) => Json.Read<List<Sculpt>>(s); string WriteList() => Json.Write(want.sculpt ?? new List<Sculpt>());
        /// <summary>No part is chosen any more; nobody is told.</summary>
        public void Unpick() => Part = "";
        /// <summary>The editor opens: seen from the front, normal size, nothing to undo.</summary>
        public void Reset() { yaw = 0; ZoomFactor = 1; undo.Clear(); }
        /// <summary>The editor closes.</summary>
        public void Close() { ViewUnder = ViewBald = ForceUnder = SculptOn = false; Part = ""; Leave(); InsetLeft = InsetBottom = 0; }
        public void Pick(string id) { Part = id ?? ""; glowT = Part != "" ? 1.6 : 0; Glow(); OnPart(); }
        void Glow() => GlowOpacity = Part != "" && SculptOn && glowT > 0 ? 0.42 * Math.Min(1, glowT / 0.5) : 0;
        public void Undo() { if (undo.Count == 0 || want == null) return; string p = undo[undo.Count - 1]; undo.RemoveAt(undo.Count - 1); want.sculpt = ReadList(p); dirty = true; OnSculpt(); }
        /// <summary>Forgets the shaping of the chosen part, or of the whole face or body.</summary>
        public void Clear(bool face) { if (want == null) return; undo.Add(WriteList()); want.sculpt = (want.sculpt ?? new List<Sculpt>()).Where(q => Part != "" ? q.z != Part : IsFace(q.v) != face).ToList(); dirty = true; OnSculpt(); }
        bool IsFace(int v) => Figure != null && Figure.BasePoint(v).y > 6250;
        /// <summary>Radius of the brush on the body, decimetres.</summary>
        double Radius(int v) => IsFace(v) ? 0.12 + BrushSize * 0.55 : 0.5 + BrushSize * 1.6;
        bool Hit(double px, double py, out BodyHit h) { h = default; return Figure != null && Figure.Hit(RayAt(px, py), out h); }
        /// <summary>Shows how big an area would move; true over the body.</summary>
        public bool Hover(double px, double py) { if (SculptOn && !lying && Hit(px, py, out var h)) { ShowRing(h); return true; } RingVisible = false; return false; }
        public void Leave() { if (grab == null) RingVisible = false; }
        void ShowRing(BodyHit h) { RingVisible = true; RingRadius = Radius(h.v) * 0.1 * 0.62 * (Figure.Height / 1.72); RingPos = h.p; RingNormal = V3.Lerp(h.n, (CamPos - h.p).Normalized, 0.5).Normalized; }
        /// <summary>Pointer down: true if a point of the body was taken hold of. Touching another part only selects that part.</summary>
        public bool GrabAt(double px, double py)
        {
            if (!SculptOn || want == null || lying || !Hit(px, py, out var h)) return false; string part = Figure.RegionOf(h.v); if (part != Part) { Pick(part); return false; }
            glowT = Math.Min(glowT, 0.3); undo.Add(WriteList()); if (undo.Count > 40) undo.RemoveAt(0); ShowRing(h);
            if (SculptMode == Smooth) { grab = new Grabbed { v = h.v, at = h.p, n = h.n, from = new double[3], dist = h.d }; Fade(h.v, 0.8); return true; }
            double r = Js.Round(Radius(h.v) * 100) / 100; var B = Figure.BasePoint(h.v); var L = want.sculpt ?? (want.sculpt = new List<Sculpt>()); bool mid = Math.Abs(B.x) < r * 140, m = Mirror && !mid; var q = L.Find(x => x.v == h.v && x.r == r && x.m == m && x.z == part);
            if (q == null && L.Count >= 90) q = Js.Sort(L.Where(x => x.m == m && x.z == part).ToList(), (x, y) => Near(x.v, h.v) - Near(y.v, h.v)).FirstOrDefault();
            if (q == null) { if (L.Count >= 120) L.RemoveAt(0); q = new Sculpt { v = h.v, r = r, m = m, d = new double[3], z = part }; L.Add(q); }
            grab = new Grabbed { v = h.v, at = h.p, n = h.n, q = q, from = (double[])q.d.Clone(), dist = h.d }; return true;
        }
        double Near(int a, int b, bool mirrored = false) { var p = Figure.BasePoint(a); if (mirrored) p.x = -p.x; return (p - Figure.BasePoint(b)).Length; }
        void Fade(int v, double k)
        {
            double R = Radius(v) * 1000; foreach (var q in want.sculpt ?? new List<Sculpt>()) { if (!string.IsNullOrEmpty(q.z) && q.z != Part) continue; double d = Math.Min(Near(q.v, v), q.m ? Near(q.v, v, true) : 1e9); if (d < R) q.d = q.d.Select(x => x * (1 - (1 - k) * (1 - d / R))).ToArray(); }
            want.sculpt = (want.sculpt ?? new List<Sculpt>()).Where(q => Len(q.d) > 3).ToList(); dirty = true;
        }
        /// <summary>Pointer moved: where it is now, and how far from where it went down.</summary>
        public void DragTo(double px, double py, double dx, double dy)
        {
            var g = grab; if (g == null || want == null) return; if (g.q == null) { if (Hit(px, py, out var h)) { ShowRing(h); Fade(h.v, 0.86); } return; }
            // the movement lies in the plane of the screen and is as long as the pointer's
            double dist = (CamPos - g.at).Length, one = 2 * dist * Math.Tan(Fov * Math.PI / 360) / Height; var w = SculptMode == Swell ? g.n * ((dx - dy) * one * 0.6) : Right * (dx * one) + Up * (-dy * one);
            var e = Figure.ToBase(g.v, w); double lim = Math.Min(g.q.r * 1000 * 0.4, BodyParts.LimitOf(Part)); var d = new[] { g.from[0] + e.x * 0.6, g.from[1] + e.y * 0.6, g.from[2] + e.z * 0.6 }; double l = Len(d), f = l > 1 ? lim * Math.Tanh(l / lim) / l : 1; // resists softly: cannot be distorted
            g.q.d = d.Select(x => Js.Round(x * f)).ToArray(); if (Math.Abs(Figure.BasePoint(g.v).x) < 60 && Mirror) g.q.d[0] = 0; RingPos = g.at + w; dirty = true;
        }
        public void Drop() { if (grab != null && want?.sculpt != null) want.sculpt = want.sculpt.Where(q => Len(q.d) > 2).ToList(); grab = null; OnSculpt(); }

        // ---- every frame ----
        public void Update(double dt)
        {
            clock += dt; if (GlowOpacity > 0) { glowT -= dt; Glow(); }
            if (want != null && dirty) { bool far = Ease(1 - Math.Exp(-dt * (grab != null ? 40 : 17))); if (Figure != null) { Figure.Set(Worn(shown), stage, outfit); if (Figure.Height != headY) { headY = Figure.Height; Aim(); } } if (!far) { dirty = false; if (grab == null) RingVisible = false; } }
            bodyYaw += (yaw - bodyYaw) * Math.Min(1, dt * 12); if (lying) bodyYaw = yaw + 1.2; Figure?.Update(dt, bodyYaw, lying);
            double k = 1 - Math.Exp(-dt * 6); y += (ty - y) * k; d += (td * ZoomFactor - d) * k; double vw = Width - InsetLeft, vh = Height - InsetBottom, narrow = Math.Min(1, vw / vh / 0.62), dist = d * (Height / vh) / narrow; tiltNow += (tilt - tiltNow) * k;
            double up = lying ? 0.9 : Math.Sin(tiltNow), fw = lying ? 0.7 : Math.Cos(tiltNow); CamPos = new V3(0, Math.Max(0.06, y + dist * up), dist * fw); Back = (CamPos - CamLookAt).Normalized; Right = V3.Up.Cross(Back).Normalized; Up = Back.Cross(Right);
        }
    }
}
