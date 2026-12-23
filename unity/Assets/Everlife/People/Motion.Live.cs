using System;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    /// <summary>Things held in the hand or lying in front of a person hang on one of these.</summary>
    public enum Holder { HandL, HandR, Chest, Work }

    // The living person (animation half of src/render/character.ts).
    public sealed partial class Rig
    {
        // ---- results of a frame ----
        /// <summary>Local rotation of every bone.</summary>
        public readonly Quat[] Rot = new Quat[Bn.Count];
        /// <summary>Position of the hips bone; the other bones stay at Rest.</summary>
        public V3 Hip = new V3(0, 0.95, 0);
        /// <summary>The whole skeleton is turned and shifted by these (lying down, height of the surface).</summary>
        public Quat Tilt = Quat.Identity; public V3 Shift;
        /// <summary>Rotation of both eye bones.</summary>
        public Quat Eye = Quat.Identity;
        /// <summary>Weights of the shape keys, in the order of the body mesh: blink, smile, sad, open mouth, grip left, grip right.</summary>
        public readonly double[] Face = new double[6];
        /// <summary>What they hold: the pose the prop belongs to ("all" = nothing), served at a table, with a pot, and what is on the plate. PropVersion changes with any of them.</summary>
        public string Prop = "", PropFood = ""; public bool PropTable, PropPot; public int PropVersion;
        /// <summary>Colour of the blanket over them (null = none), its height, and a number that changes when a new one must be draped (see Blanket).</summary>
        public string Cover; public double CoverY; public int CoverVersion;
        /// <summary>Where the plate, chopping board, pot… stands (figure space).</summary>
        public V3 Work = new V3(0, 0.93, 0.36);

        // ---- state between frames ----
        internal double t = Js.Random() * 100, phase = 0, seed = Js.Random() * 97, blink = 2, since = 1, lieNow, surfNow, lookX, lookY, eyeX, eyeY; internal bool first = true; string lastStance = "", lastPose = ""; readonly Motion M = new Motion(), A = new Motion();

        /// <summary>A new body was put on: the face starts from rest, props have to be handed out again.</summary>
        void Refit() { Array.Clear(Face, 0, 6); eyeX = eyeY = 0; Eye = Quat.Identity; if (!Ready) first = true; Prop = PropFood = ""; PropTable = PropPot = false; PropVersion++; }

        static double Clamp(double v, double m) => Math.Max(-m, Math.Min(m, v));
        void Turn(int b, double y, double x) { var r = M.Rot(b); M.Set(b, r.x * (b == Bn.Head ? 0.5 : 1) + x, r.y + y, r.z); }
        static void Raise(Motion M, in Foot l, in Foot r, double up) { M.FL = l; M.FR = r; if (!(up > 0.004)) return; if (M.hasFL) { M.FL.p.y = up; M.FL.a = up * 6; } if (M.hasFR) { M.FR.p.y = up; M.FR.a = up * 6; } }

        /// <summary>Moves the person on by dt seconds.</summary>
        public void Update(double dt, AnimState s)
        {
            if (!Ready) return; double U = Scale; t += dt; phase += s.walked / U * (s.run ? 2.7 : 4.9); string st = s.stance; bool stand = st == "stand", walk = st == "walk", sit = st == "sit", tub = st == "tub", lies = st == "lie", swim = st == "swim"; double T = t;
            string pose = walk || lies || swim || s.still ? "all" : s.pose == "all" && !string.IsNullOrEmpty(s.talk) && !tub ? (s.talk == "mond" ? "beszel" : "hallgat") : s.pose; Motions.Base(M, s, pose, T, phase, seed, Body);
            if (pose != "all")
            {
                Motions.Act(A, pose, T, seed, sit, s.table, Body, s.mate, s.touch); if (sit || tub) { if (s.touch.HasValue && A.hasL && A.hasR) M.hasL = false; A.hasFL = A.hasFR = A.hasY = A.hasDz = false; A.mask &= ~(1 << Bn.Hips); }
                bool l = A.hasL, r = A.hasR; M.Add(A); if (stand) { if (!l) M.hasL = false; if (!r) M.hasR = false; }
            }
            // they look at whoever they talk to; the trunk turns a little too
            if (s.look.HasValue && !baby && !lies && !swim) { double a = Clamp(s.look.Value, 1.25) * (s.pose == "all" || s.pose == "eszik" ? 1 : 0.75); if (!walk) Turn(Bn.Chest, a * 0.16, 0); Turn(Bn.Neck, a * 0.34, 0); Turn(Bn.Head, a * 0.44, s.talk == "mond" ? Math.Sin(T * 2.6) * 0.035 : 0.02); }
            if (baby)
            {
                double w = s.asleep ? 0 : s.crying ? 1.6 : 0.6; M.Clear(); M.Set(Bn.ArmL, -0.9 + Math.Sin(T * 3.1) * 0.35 * w, 0, 0.5); M.Set(Bn.ArmR, -0.9 + Math.Sin(T * 2.7 + 1) * 0.35 * w, 0, -0.5); M.Set(Bn.ForeL, -1.3, 0, 0); M.Set(Bn.ForeR, -1.3, 0, 0);
                M.Set(Bn.ThighL, -0.9 + Math.Sin(T * 2.9) * 0.3 * w, 0, 0.35); M.Set(Bn.ThighR, -0.9 + Math.Sin(T * 3.3 + 2) * 0.3 * w, 0, -0.35); M.Set(Bn.ShinL, 1.1, 0, 0); M.Set(Bn.ShinR, 1.1, 0, 0); M.Set(Bn.Neck, 0.1, 0, 0); M.Set(Bn.Head, 0, Math.Sin(T * 0.6) * 0.3, 0);
            }
            // a new activity starts slowly, then is followed closely
            if (st != lastStance || pose != lastPose) { lastStance = st; lastPose = pose; since = 0; } since += dt; double k = first || (s.still && since > 1) ? 1 : 1 - Math.Exp(-dt * (M.tight ? Js.Lerp(10, 60, Js.Smooth(0.05, 0.4, since)) : Js.Lerp(7, 26, Js.Smooth(0.15, 0.8, since)))); first = false;
            double lie = lies ? 1 : 0, up = stand || walk ? s.surface : 0, y = lies ? LegY : sit ? s.surface + 0.095 * U : tub ? s.surface + 0.12 * U : swim ? s.surface - 0.075 * U : LegY + M.y * U; lift = up; var hip = Solve(M, y);
            // kissing: the hips move until the mouth is where it should be; small people stand on tiptoe
            if (stand && s.mate != null && s.mate.aim.HasValue)
            {
                V3 g = s.mate.aim.Value, m = Mouth; double u = T % 3.4 / 3.4, c = s.pose == "puszi" ? Js.Smooth(0.12, 0.3, u) * (1 - Js.Smooth(0.6, 0.78, u)) : 1, y0 = M.y, sy = 0; var w = V3.Lerp(m, g, c); Foot fl = M.FL, fr = M.FR;
                for (int i = 0; i < 3; i++) { sy = Math.Min(0.07 * U, sy + w.y - m.y); M.X(M.dx + (w.x - m.x) / U); M.Z(M.dz + (w.z - m.z) / U); Raise(M, fl, fr, sy / U); hip = Solve(M, y - y0 * U + sy); m = Mouth; }
            }
            for (int b = 0; b < Bn.Count; b++) Rot[b] = Slerp(Rot[b], unalign[b] * local[b] * align[b], k);
            // place of the hips, lying down
            Hip = V3.Lerp(Hip, hip, k); lieNow += (lie - lieNow) * k; Tilt = Quat.Euler(-Math.PI / 2 * lieNow, 0, 0); surfNow += ((lies ? s.surface + 0.115 * U : up) - surfNow) * k; Shift = new V3(0, surfNow, lieNow * Height * 0.5);
            Hold(pose, s.touch.HasValue && sit, s.pot, pose == "eszik" ? s.food ?? "" : ""); Work = s.touch ?? new V3(0, pose == "ir" ? 0.783 : 0.93, 0.36); double e = 1 - Math.Exp(-dt * 12); Face[4] += (gL - Face[4]) * e; Face[5] += (gR - Face[5]) * e;
            // face: blinking, where the eyes look, expression
            blink -= dt; if (blink < -0.16) blink = 1.6 + Js.Random() * 3.6; double bl = s.asleep ? 1 : blink < 0 ? Math.Sin(-blink / 0.16 * Math.PI) : s.mood < 25 ? 0.2 : 0;
            if (s.still) lookX = lookY = 0; else if (Js.Random() < dt * 0.5) { lookX = (Js.Random() - 0.5) * 0.3; lookY = (Js.Random() - 0.5) * 0.12; } double q = Math.Min(1, dt * 14); eyeY += (lookX - eyeY) * q; eyeX += (-lookY - eyeX) * q; Eye = Quat.Euler(eyeX, eyeY, 0);
            bool laugh = s.pose == "nevet"; Weight(0, bl, dt * 40); Weight(1, s.asleep ? 0.04 : laugh ? 1 : 0.12 + Js.Smooth(48, 85, s.mood) * 0.5, dt * 12); Weight(2, s.asleep ? 0 : s.crying ? 1 : Js.Smooth(42, 12, s.mood) * 0.85, dt * 12);
            Weight(3, s.crying ? 0.8 + Math.Sin(t * 9) * 0.2 : laugh ? 0.5 + Math.Sin(t * 9) * 0.2 : s.talking ? Math.Max(0, Math.Sin(t * 11) * 0.5 + Math.Sin(t * 7.3) * 0.4) : s.pose == "eszik" ? Math.Max(0, Math.Sin(t * 6)) * 0.3 : 0, dt * 12);
            // a blanket while sleeping
            string cover = lies && lieNow > 0.985 && !string.IsNullOrEmpty(s.blanket) ? s.blanket : null; if (cover != Cover) { Cover = cover; CoverVersion++; } if (Cover != null) CoverY = s.surface - 0.015;
        }
        void Weight(int i, double to, double k) { double v = Face[i] + (to - Face[i]) * Math.Min(1, k); Face[i] = v < 1e-9 && v > -1e-9 ? 0 : v; } // never crawls into denormal numbers, which are slow
        void Hold(string p, bool table, bool pot, string food) { if (p == Prop && table == PropTable && pot == PropPot && food == PropFood) return; Prop = p; PropTable = table; PropPot = pot; PropFood = food; PropVersion++; }

        // ---- places ----
        /// <summary>Where props are fixed. bone = the bone they move with (-1: the figure itself); scale = size of the prop.</summary>
        public void Hang(Holder h, out int bone, out V3 p, out Quat q, out double scale)
        {
            if (h == Holder.Work) { bone = -1; p = Work; q = Quat.Identity; scale = 1; return; } scale = Scale;
            if (h == Holder.Chest) { bone = Bn.Chest; p = new V3(0, 0.04 * Scale, 0.02 * Scale); q = align[Bn.Chest].Inverse; return; }
            bool L = h == Holder.HandL; bone = L ? Bn.HandL : Bn.HandR; var inv = align[bone].Inverse; p = inv.Rotate(L ? gripL : gripR); q = inv * (L ? hand0L : hand0R).Inverse;
        }
        /// <summary>Position and rotation of a bone in the person's own space (feet at the origin).</summary>
        public void Bone(int b, out V3 p, out Quat q)
        {
            if (b >= Bn.EyeL) { Bone(Bn.Head, out p, out q); p += q.Rotate(Bind[b] - Bind[Bn.Head]); q = q * Eye; return; }
            int a = Bn.Parent[b]; if (a < 0) { p = Tilt.Rotate(Hip) + Shift; q = Tilt * Rot[b]; return; } Bone(a, out p, out q); p += q.Rotate(Rest[b]); q = q * Rot[b];
        }
        /// <summary>Matrices that move the resting mesh into the present posture (21: bones, then the two eyes), in the person's own space.</summary>
        public void Skin(M4[] m)
        {
            for (int b = 0; b < Bn.Count + 2; b++)
            {
                if (b == 0) { at[0] = Tilt.Rotate(Hip) + Shift; to[0] = Tilt * Rot[0]; } else if (b < Bn.Count) { int a = Bn.Parent[b]; at[b] = at[a] + to[a].Rotate(Rest[b]); to[b] = to[a] * Rot[b]; } else { at[b] = at[Bn.Head] + to[Bn.Head].Rotate(Bind[b] - Bind[Bn.Head]); to[b] = to[Bn.Head] * Eye; }
                m[b] = M4.Compose(at[b] - to[b].Rotate(Bind[b]), to[b], V3.One);
            }
        }
        readonly V3[] at = new V3[Bn.Count + 2]; readonly Quat[] to = new Quat[Bn.Count + 2];
        /// <summary>Top of the head in the world, for a person standing at "at" and turned by "rotY".</summary>
        public V3 HeadTop(V3 at, double rotY) { if (!Ready) return at; Bone(Bn.Head, out var p, out var q); return AboutY(rotY).Rotate(p + q.Rotate(new V3(0, Head + 0.02, 0))) + at; }
    }
}
