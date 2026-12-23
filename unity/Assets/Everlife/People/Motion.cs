using System;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // How people move (src/render/people/motion.ts). A movement says how the trunk leans and WHERE hands and feet go;
    // Rig works out shoulders, elbows, wrists and knees from that.
    //   Motion.cs        data types, resting postures, walking
    //   Motion.Act.cs    every activity
    //   Motion.Rig.cs    the skeleton: inverse kinematics
    //   Motion.Live.cs   the living person: smoothing, face, breathing, props, sleeping (animation half of character.ts)
    //   Motion.Blanket.cs the blanket that lies on a sleeping body
    // Everything here runs every frame for every person, so nothing allocates after construction.

    /// <summary>Bone numbers, in the order of Skeleton.Bones.</summary>
    public static class Bn
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ClavL = 5, ClavR = 6, ArmL = 7, ForeL = 8, HandL = 9, ArmR = 10, ForeR = 11, HandR = 12, ThighL = 13, ShinL = 14, FootL = 15, ThighR = 16, ShinR = 17, FootR = 18, Count = 19;
        /// <summary>The two eyes come after the bones in skin indices.</summary>
        public const int EyeL = 19, EyeR = 20;
        public static readonly int[] Parent = { -1, Hips, Spine, Chest, Neck, Chest, Chest, ClavL, ArmL, ForeL, ClavR, ArmR, ForeR, Hips, ThighL, ShinL, Hips, ThighR, ShinR };
    }

    /// <summary>What a hand position is measured from: hips, chest, mouth (all in body sizes) or the floor (metres). x always grows outwards from the middle of the body.</summary>
    public enum Space : byte { Hips, Chest, Mouth, Floor }

    /// <summary>Where a hand goes. "next" is a second position it may be on its way to.</summary>
    public sealed class Hand
    {
        /// <summary>Position, direction of the fingers, direction of the thumb, where the elbow points.</summary>
        public V3 p, f, t, e; public Space s;
        /// <summary>How closed the fingers are (0–1), and how far it is towards "next" (0–1).</summary>
        public double g, k; public bool hasE, hasTo; public readonly Hand next;
        public Hand(int depth = 2) { if (depth > 0) next = new Hand(depth - 1); }
        public Hand Set(double px, double py, double pz, Space s, double fx, double fy, double fz, double tx, double ty, double tz, double g = 0)
        { p = new V3(px, py, pz); this.s = s; f = new V3(fx, fy, fz); t = new V3(tx, ty, tz); this.g = g; hasE = hasTo = false; k = 0; return this; }
        public Hand Elbow(double x, double y, double z) { e = new V3(x, y, z); hasE = true; return this; }
        /// <summary>On the way to another position, which is returned to be filled in.</summary>
        public Hand To(double k) { hasTo = true; this.k = k; return next; }
        /// <summary>Flat hand, palm down.</summary>
        public Hand Down(double px, double py, double pz, Space s, double g = 0.2) => Set(px, py, pz, s, -0.12, -0.12, 1, -1, 0.05, 0, g);
        public Hand Down(double px, double py, double pz, Space s, double g, double fx, double fy, double fz) => Set(px, py, pz, s, fx, fy, fz, -1, 0.05, 0, g);
        public void Copy(Hand o) { p = o.p; f = o.f; t = o.t; e = o.e; s = o.s; g = o.g; k = o.k; hasE = o.hasE; hasTo = o.hasTo; if (hasTo) next.Copy(o.next); }
    }
    /// <summary>Where a foot goes; a = tilt (+ = heel up).</summary>
    public struct Foot { public V3 p; public double a, yaw; public Foot(double x, double y, double z, double a = 0, double yaw = 0) { p = new V3(x, y, z); this.a = a; this.yaw = yaw; } }

    /// <summary>One posture at one moment. Only what is set counts; the rest keeps its natural position.</summary>
    public sealed class Motion
    {
        /// <summary>Rotation of each bone (radians); valid where the bit in "mask" is set.</summary>
        public readonly V3[] r = new V3[Bn.Count]; public int mask;
        public double y, dx, dz; public bool hasY, hasDx, hasDz;
        /// <summary>Fast and exact following is needed (walking, swimming).</summary>
        public bool tight;
        public Hand L = new Hand(), R = new Hand(); public bool hasL, hasR; public Foot FL, FR; public bool hasFL, hasFR;
        /// <summary>For an activity: the left hand explicitly has nothing to do, whatever the posture says.</summary>
        public bool freeL;
        public Motion Clear() { mask = 0; y = dx = dz = 0; hasY = hasDx = hasDz = tight = hasL = hasR = hasFL = hasFR = freeL = false; return this; }
        public bool Has(int b) => (mask & (1 << b)) != 0;
        public V3 Rot(int b) => Has(b) ? r[b] : V3.Zero;
        public void Set(int b, double x, double y, double z) { r[b] = new V3(x, y, z); mask |= 1 << b; }
        public void Y(double v) { y = v; hasY = true; }
        public void X(double v) { dx = v; hasDx = true; }
        public void Z(double v) { dz = v; hasDz = true; }
        public Hand Left() { hasL = true; return L; }
        public Hand Right() { hasR = true; return R; }
        public void Feet(Foot l, Foot r) { FL = l; FR = r; hasFL = hasFR = true; }
        /// <summary>Puts an activity on top of this posture. The two swap their hands, so "a" is used up.</summary>
        public void Add(Motion a)
        {
            for (int b = 0; b < Bn.Count; b++) if (a.Has(b)) r[b] = a.r[b]; mask |= a.mask;
            if (a.hasY) Y(a.y); if (a.hasDx) X(a.dx); if (a.hasDz) Z(a.dz); if (a.tight) tight = true;
            if (a.hasL) { var h = L; L = a.L; a.L = h; hasL = true; } else if (a.freeL) hasL = false; if (a.hasR) { var h = R; R = a.R; a.R = h; hasR = true; }
            if (a.hasFL) { FL = a.FL; hasFL = true; } if (a.hasFR) { FR = a.FR; hasFR = true; }
        }
    }

    public static partial class Motions
    {
        const double Tau = Math.PI * 2;
        static double S(double v) => Math.Sin(v);
        static double C(double v) => Math.Cos(v);
        static double Rnd(double n) { double x = S(n * 127.1 + 311.7) * 43758.5453; return x - Math.Floor(x); }
        /// <summary>0→1→0: rises over [a,b], falls over [c,d].</summary>
        static double Hill(double u, double a, double b, double c, double d) => Js.Smooth(a, b, u) * (1 - Js.Smooth(c, d, u));
        static double Cyc(double t, double per) { double x = t / per; return x - Math.Floor(x); }

        /// <summary>Smooth closed curve through the given points: time, value, time, value…</summary>
        static double Loop(double u, double[] K)
        {
            u -= Math.Floor(u); int n = K.Length / 2, i = n - 1; for (int j = 0; j < n; j++) if (u >= K[j * 2]) i = j; if (u < K[0]) i = -1;
            At(K, n, i - 1, out double a0, out double a1); At(K, n, i, out double b0, out double b1); At(K, n, i + 1, out double c0, out double c1); At(K, n, i + 2, out double d0, out double d1);
            double h = c0 - b0, x = (u - b0) / h, m1 = (c1 - a1) / (c0 - a0) * h, m2 = (d1 - b1) / (d0 - b0) * h, x2 = x * x, x3 = x2 * x; return (2 * x3 - 3 * x2 + 1) * b1 + (x3 - 2 * x2 + x) * m1 + (3 * x2 - 2 * x3) * c1 + (x3 - x2) * m2;
        }
        static void At(double[] K, int n, int i, out double t, out double v) { int q = i < 0 ? -1 - (-1 - i) / n : i / n, k = i - q * n; t = K[k * 2] + q; v = K[k * 2 + 1]; }

        // walking: the way of one foot during a full pair of steps (0 = heel touches the ground, 0.6 = push-off)
        static readonly double[] WZ = { 0, 0.3, 0.15, 0.108, 0.3, -0.085, 0.45, -0.277, 0.6, -0.45, 0.72, -0.27, 0.86, 0.14, 0.95, 0.31 };
        static readonly double[] WY = { 0, 0.018, 0.08, 0, 0.3, 0, 0.42, 0.012, 0.6, 0.115, 0.72, 0.135, 0.84, 0.06, 0.94, 0.045 };
        static readonly double[] WA = { 0, -0.3, 0.08, 0, 0.32, 0, 0.46, 0.22, 0.6, 0.85, 0.72, 0.75, 0.85, 0.05, 0.94, -0.28 };
        static readonly double[] RZ = { 0, 0.2, 0.17, -0.12, 0.34, -0.46, 0.5, -0.42, 0.68, 0.05, 0.85, 0.36, 0.94, 0.3 };
        static readonly double[] RY = { 0, 0.01, 0.15, 0, 0.34, 0.12, 0.5, 0.42, 0.66, 0.36, 0.85, 0.14, 0.94, 0.05 };
        static readonly double[] RA = { 0, -0.1, 0.12, 0, 0.34, 0.9, 0.5, 1.35, 0.68, 0.7, 0.85, -0.05, 0.94, -0.15 };

        static Foot Step(double q, bool run) => new Foot(run ? 0.05 : 0.062, Loop(q, run ? RY : WY), Loop(q, run ? RZ : WZ), Loop(q, run ? RA : WA), run ? 0.03 : 0.09);
        static void Swing(Motion M, double a, bool run, double ab, bool left)
        {
            double x = run ? a * 0.62 - 0.1 : a * 0.36 + 0.02, z = run ? ab + 0.06 : ab + 0.015, f = run ? -1.55 - a * 0.28 : -0.24 + Math.Min(0, a) * 0.32;
            M.Set(left ? Bn.ArmL : Bn.ArmR, x, 0, left ? z : -z); M.Set(left ? Bn.ForeL : Bn.ForeR, f, 0, 0);
        }
        static void Gait(Motion M, double ph, RigBody B, bool run)
        {
            double u = ph / Tau, sw = C(ph + 0.12), lat = S(ph - 0.1), b = C(ph * 2);
            M.tight = true; M.Y(run ? -0.055 - b * 0.035 : -0.026 - b * 0.016); M.X((run ? 0.008 : 0.02) * lat); M.Feet(Step(u, run), Step(u + 0.5, run));
            M.Set(Bn.Hips, run ? 0.1 : 0.02, -sw * (run ? 0.12 : 0.1), -lat * 0.035); M.Set(Bn.Spine, run ? 0.08 : 0.015, sw * 0.08, lat * 0.03); M.Set(Bn.Chest, 0, sw * (run ? 0.14 : 0.1), 0);
            M.Set(Bn.Neck, run ? -0.06 : 0, -sw * 0.05, 0); M.Set(Bn.Head, run ? -0.08 : 0.01, -sw * 0.03, 0); Swing(M, sw, run, B.ab, true); Swing(M, -sw, run, B.ab, false);
        }

        /// <summary>Resting posture. t = own time, ph = phase of the steps, seed = makes people differ.</summary>
        public static Motion Base(AnimState s, double t, double ph, double seed, RigBody B) { var M = new Motion(); Base(M, s, s.pose, t, ph, seed, B); return M; }
        /// <summary>The same without allocating: fills in M.</summary>
        public static void Base(Motion M, AnimState s, string pose, double t, double ph, double seed, RigBody B)
        {
            M.Clear(); double br = S(t * 1.5 + seed), T = t + seed * 7;
            if (s.still && s.stance == "stand") { M.Set(Bn.ArmL, 0.03, 0, B.ab); M.Set(Bn.ArmR, 0.03, 0, -B.ab); M.Set(Bn.ForeL, -0.17, 0, 0); M.Set(Bn.ForeR, -0.17, 0, 0); M.Set(Bn.ThighL, 0, 0.05, 0.02); M.Set(Bn.ThighR, 0, -0.05, -0.02); return; }
            switch (s.stance)
            {
                case "walk": Gait(M, ph, B, s.run); return;
                case "sit":
                {
                    double hy = s.surface / B.U + 0.095; bool dang = hy - B.legL / B.U * 0.485 > B.ank / B.U + 0.2; double fy = dang ? Math.Max(0, hy - B.legL / B.U * 0.5 - B.ank / B.U) : 0, fz = B.thigh / B.U * (dang ? 1 : 0.97), fa = dang ? 0.25 : 0;
                    M.Set(Bn.Hips, -0.08, 0, 0); M.Set(Bn.Spine, 0.07 + br * 0.01, 0, 0); M.Set(Bn.Chest, 0.06, S(T * 0.4) * 0.03, 0); M.Set(Bn.Neck, 0.03, 0, 0); M.Set(Bn.Head, 0.01, S(T * 0.33) * 0.16, 0);
                    M.Feet(new Foot(0.1, fy, fz + (dang ? 0 : 0.04), fa, 0.14), new Foot(0.1, fy, fz + (dang ? 0 : -0.02), fa, 0.14)); M.Left().Down(0.1, 0.1, 0.27, Space.Hips, 0.25, -0.3, -0.25, 0.9); M.Right().Down(0.1, 0.1, 0.25, Space.Hips, 0.25, -0.3, -0.25, 0.9); return;
                }
                case "tub":
                {
                    double L = B.legL / B.U, z = Math.Min(L * 0.93, 1.12 / B.U), d = -0.01 + 0.012 * S(T * 0.4); M.Feet(new Foot(0.085, d, z - d * 1.6, -0.75, 0.05), new Foot(0.085, 0.05, z - 0.05 * 1.6, -0.75, 0.05));
                    M.Set(Bn.Hips, -0.42, 0, 0); M.Set(Bn.Spine, 0.1, 0, 0); M.Set(Bn.Chest, 0.1 + br * 0.012, 0, 0); M.Set(Bn.ArmL, -0.25, 0, 0.5); M.Set(Bn.ArmR, -0.25, 0, -0.5); M.Set(Bn.ForeL, -0.75, 0, 0); M.Set(Bn.ForeR, -0.75, 0, 0); M.Set(Bn.Head, 0.24, S(T * 0.3) * 0.1, 0); return;
                }
                // sleep: on the back, arms beside the body, calm
                case "lie":
                {
                    double k = seed % 2 > 1 ? 1 : -1; M.Set(Bn.Chest, br * 0.014, 0, 0); M.Set(Bn.ArmL, 0.05, 0, B.ab + 0.07); M.Set(Bn.ArmR, 0.05, 0, -B.ab - 0.07); M.Set(Bn.ForeL, -0.14, 0, 0); M.Set(Bn.ForeR, -0.14, 0, 0); M.Set(Bn.ThighL, -0.02, 0.12, 0.07); M.Set(Bn.ThighR, -0.02, -0.12, -0.07);
                    M.Set(Bn.ShinL, 0.05, 0, 0); M.Set(Bn.ShinR, 0.05, 0, 0); M.Set(Bn.FootL, 0.5, 0, 0); M.Set(Bn.FootR, 0.5, 0, 0); M.Set(Bn.Neck, 0.1, 0, 0); M.Set(Bn.Head, 0.06, k * 0.3, 0); return;
                }
                // front crawl: circling arms, rolling trunk, kicking, breathing to the side
                case "swim":
                {
                    double w = T * 2.7, roll = S(w) * 0.42, air = Js.Smooth(0.5, 1, S(w * 0.5 + 0.6)), k0 = S(w * 3), k1 = S(w * 3 - 0.9); M.tight = true;
                    M.Set(Bn.Hips, 1.5, roll, 0); M.Set(Bn.Spine, -0.06, 0, 0); Stroke(M, w, true); Stroke(M, w + Math.PI, false); M.Set(Bn.ThighL, k0 * 0.24 - 0.02, 0, 0.03); M.Set(Bn.ThighR, -k0 * 0.24 - 0.02, 0, -0.03);
                    M.Set(Bn.ShinL, 0.14 + Math.Max(0, k1) * 0.35, 0, 0); M.Set(Bn.ShinR, 0.14 + Math.Max(0, -k1) * 0.35, 0, 0); M.Set(Bn.FootL, 0.75, 0, 0); M.Set(Bn.FootR, 0.75, 0, 0); M.Set(Bn.Neck, -0.22, air * 0.55, 0); M.Set(Bn.Head, -0.18, air * 0.6, 0); return;
                }
            }
            // standing: breathing, slowly shifting weight, sometimes folded hands
            {
                double low = s.mood < 30 ? 0.12 : 0, w = Js.Smooth(-0.35, 0.35, S(T * 0.21)) * 2 - 1, m = Rnd(Math.Floor(T / 11) + 3), fx = Math.Max(0.09, B.hipX / B.U - 0.005);
                M.Y(-0.008 + br * 0.001); M.X(w * 0.015); M.Feet(new Foot(fx, 0, w > 0 ? 0 : 0.035, 0, 0.16), new Foot(fx, 0, w > 0 ? 0.035 : 0, 0, 0.16));
                M.Set(Bn.Hips, 0, w * 0.04, -w * 0.035); M.Set(Bn.Spine, br * 0.01 + low, 0, w * 0.03); M.Set(Bn.Chest, low, -w * 0.03, w * 0.012); M.Set(Bn.Neck, low, 0, 0); M.Set(Bn.Head, low, S(t * 0.37 + seed * 3) * 0.2, 0);
                M.Set(Bn.ArmL, 0.03 + br * 0.008, 0, B.ab + 0.01); M.Set(Bn.ArmR, 0.03 + br * 0.008, 0, -B.ab - 0.01); M.Set(Bn.ForeL, -0.2, 0, 0); M.Set(Bn.ForeR, -0.24, 0, 0);
                if (pose == "all" && m > 0.62 && s.surface < 0.3) { M.Left().Set(-0.015, 0.05, 0.185, Space.Hips, -0.85, -0.45, 0.1, 0, 0.2, 1, 0.45); M.Right().Set(-0.01, 0.075, 0.215, Space.Hips, -0.85, -0.45, 0.1, 0, 0.3, 1, 0.45); }
            }
        }
        static void Stroke(Motion M, double a, bool left)
        {
            double rec = Math.Max(0, S(a)), z = 0.1 + rec * 0.45; M.Set(left ? Bn.ArmL : Bn.ArmR, -Math.PI + a, 0, left ? z : -z); M.Set(left ? Bn.ForeL : Bn.ForeR, -0.15 - rec * 1.15 - Math.Max(0, -S(a)) * 0.55, 0, 0);
        }
    }
}
