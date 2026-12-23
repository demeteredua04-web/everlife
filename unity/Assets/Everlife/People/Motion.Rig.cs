using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    /// <summary>
    /// The skeleton of one person. Fit gives it a body, Update moves it on by one frame (Motion.Live.cs).
    /// All arrays are in the order of Skeleton.Bones. No allocation after Fit.
    /// </summary>
    public sealed partial class Rig
    {
        /// <summary>Resting place of each joint relative to its parent (the hips: from the ground).</summary>
        public readonly V3[] Rest = new V3[Bn.Count];
        /// <summary>Resting place of each joint in the figure, eyes included: the bind pose is a plain shift by these.</summary>
        public readonly V3[] Bind = new V3[Bn.Count + 2];
        /// <summary>Measures the movements need.</summary>
        public readonly RigBody Body = new RigBody();
        public bool Ready { get; private set; }
        /// <summary>Body size compared with an adult of 1.72 m; total height; size of the head.</summary>
        public double Scale = 1, Height = 1.75, Head = 0.24;
        /// <summary>Height of the hips when standing on straight legs.</summary>
        public double LegY = 0.95;

        readonly Quat[] align = new Quat[Bn.Count], unalign = new Quat[Bn.Count], W = new Quat[Bn.Count], G = new Quat[Bn.Count], local = new Quat[Bn.Count]; readonly V3[] P = new V3[Bn.Count];
        V3 mouth, gripL, gripR; Quat hand0L, hand0R, thighL, thighR, shinL, shinR; double gL, gR, lift; bool baby;

        // ---- three.js maths that Geo.cs does not have ----
        /// <summary>slerp of the three.js version the game uses (r188): short ways are a straight line.</summary>
        internal static Quat Slerp(in Quat a, in Quat b, double t)
        {
            double x = b.x, y = b.y, z = b.z, w = b.w, dot = a.x * x + a.y * y + a.z * z + a.w * w; if (dot < 0) { x = -x; y = -y; z = -z; w = -w; dot = -dot; } double s = 1 - t;
            if (dot < 0.9995) { double th = Math.Acos(dot), sn = Math.Sin(th); s = Math.Sin(s * th) / sn; t = Math.Sin(t * th) / sn; return new Quat(a.x * s + x * t, a.y * s + y * t, a.z * s + z * t, a.w * s + w * t); }
            return new Quat(a.x * s + x * t, a.y * s + y * t, a.z * s + z * t, a.w * s + w * t).Normalized;
        }
        static Quat EulerZXY(in V3 r)
        {
            double c1 = Math.Cos(r.x / 2), c2 = Math.Cos(r.y / 2), c3 = Math.Cos(r.z / 2), s1 = Math.Sin(r.x / 2), s2 = Math.Sin(r.y / 2), s3 = Math.Sin(r.z / 2);
            return new Quat(s1 * c2 * c3 - c1 * s2 * s3, c1 * s2 * c3 + s1 * c2 * s3, c1 * c2 * s3 + s1 * s2 * c3, c1 * c2 * c3 - s1 * s2 * s3);
        }
        static Quat EulerYX(double x, double y) { double c1 = Math.Cos(x / 2), c2 = Math.Cos(y / 2), s1 = Math.Sin(x / 2), s2 = Math.Sin(y / 2); return new Quat(s1 * c2, c1 * s2, -s1 * s2, c1 * c2); }
        static Quat AboutY(double a) => new Quat(0, Math.Sin(a / 2), 0, Math.Cos(a / 2));
        /// <summary>Rotation with these three axes (setFromRotationMatrix).</summary>
        static Quat Axes(in V3 x, in V3 y, in V3 z)
        {
            double m11 = x.x, m21 = x.y, m31 = x.z, m12 = y.x, m22 = y.y, m32 = y.z, m13 = z.x, m23 = z.y, m33 = z.z, tr = m11 + m22 + m33, s;
            if (tr > 0) { s = 0.5 / Math.Sqrt(tr + 1); return new Quat((m32 - m23) * s, (m13 - m31) * s, (m21 - m12) * s, 0.25 / s); }
            if (m11 > m22 && m11 > m33) { s = 2 * Math.Sqrt(1 + m11 - m22 - m33); return new Quat(0.25 * s, (m12 + m21) / s, (m13 + m31) / s, (m32 - m23) / s); }
            if (m22 > m33) { s = 2 * Math.Sqrt(1 + m22 - m11 - m33); return new Quat((m12 + m21) / s, 0.25 * s, (m23 + m32) / s, (m13 - m31) / s); }
            s = 2 * Math.Sqrt(1 + m33 - m11 - m22); return new Quat((m13 + m31) / s, (m23 + m32) / s, 0.25 * s, (m21 - m12) / s);
        }
        static Quat Basis(in V3 x, in V3 y) => Axes(x, y, x.Cross(y));
        static V3 Ortho(in V3 v, in V3 n) => (v + n * -v.Dot(n)).Normalized;
        /// <summary>From the directions of fingers and thumb to the hand's rotation: y = thumb, z = fingers.</summary>
        static Quat HandBasis(in V3 f, in V3 t) { V3 z = f.Normalized, y = Ortho(t, z); return Axes(y.Cross(z), y, z); }

        /// <summary>
        /// Gives the skeleton a body: joint positions by name (as in BodyShape.J), height, size of the head (BodyShape.head), how far the
        /// arms hang from the body (ArmGap) and whether it is a newborn. May be called again when the looks change; the movement goes on.
        /// </summary>
        public void Fit(IDictionary<string, double[]> J, double height, double head, double ab, bool newborn)
        {
            V3 A(string k) { var q = J[k]; return new V3(q[0], q[1], q[2]); }
            Height = height; Scale = height / 1.72; Head = head; baby = newborn; double U = Scale, hs = head / 0.143;
            for (int b = 0; b < Bn.Count; b++) { Bind[b] = A(Skeleton.Bones[b]); int p = Bn.Parent[b]; Rest[b] = p < 0 ? Bind[b] : Bind[b] - Bind[p]; align[b] = unalign[b] = Quat.Identity; if (!Ready) Rot[b] = Quat.Identity; }
            Bind[Bn.EyeL] = A("eyeL"); Bind[Bn.EyeR] = A("eyeR"); Quat To(string a, string b) => Quat.Between((A(b) - A(a)).Normalized, new V3(0, -1, 0));
            for (int i = 0; i < 2; i++)
            {
                bool L = i == 0; string s = L ? "L" : "R"; int cl = L ? Bn.ClavL : Bn.ClavR, arm = L ? Bn.ArmL : Bn.ArmR, th = L ? Bn.ThighL : Bn.ThighR;
                align[cl] = Quat.Axis(new V3(0, 0, 1), L ? -0.16 : 0.16); unalign[arm] = align[cl].Inverse; align[arm] = To("arm" + s, "fore" + s); align[arm + 1] = To("fore" + s, "hand" + s); unalign[arm + 1] = align[arm].Inverse; align[arm + 2] = To("hand" + s, "fing" + s); unalign[arm + 2] = align[arm + 1].Inverse;
                align[th] = Slerp(Quat.Identity, To("thigh" + s, "shin" + s), 0.85); align[th + 1] = Slerp(Quat.Identity, To("shin" + s, "foot" + s), 0.85); unalign[th + 1] = align[th].Inverse; unalign[th + 2] = align[th + 1].Inverse;
            }
            // how much lower the sole gets when the leg is straightened
            V3 leg = align[Bn.ThighL].Rotate(Rest[Bn.ShinL]) + align[Bn.ShinL].Rotate(Rest[Bn.FootL]); LegY = Bind[0].y + (-leg.y - (Bind[Bn.ThighL].y - Bind[Bn.FootL].y));
            mouth = (Bind[Bn.EyeL] + Bind[Bn.EyeR]) * 0.5 - Bind[Bn.Head] + new V3(0, -0.066 * hs, 0.022 * hs);
            for (int i = 0; i < 2; i++)
            {
                bool L = i == 0; string s = L ? "L" : "R"; int hand = L ? Bn.HandL : Bn.HandR, th = L ? Bn.ThighL : Bn.ThighR; var a = align[hand]; V3 idx = A("idx" + s), pin = A("pin" + s);
                var B0 = HandBasis(new V3(0, -1, 0), a.Rotate(idx - pin)); var g = a.Rotate((idx + pin) * 0.5 - Bind[hand]) * 0.95 + B0.Rotate(new V3(L ? -1 : 1, 0, 0)) * (0.026 * U); if (L) { hand0L = B0.Inverse; gripL = g; } else { hand0R = B0.Inverse; gripR = g; }
                Quat Straight(int b) { var d = -align[b].Rotate(Rest[b + 1]).Normalized; return Basis(Ortho(new V3(1, 0, 0), d), d).Inverse; } if (L) { thighL = Straight(th); shinL = Straight(th + 1); } else { thighR = Straight(th); shinR = Straight(th + 1); }
            }
            Body.thigh = Rest[Bn.ShinL].Length; Body.legL = Body.thigh + Rest[Bn.FootL].Length; Body.ab = ab; Body.ank = Bind[Bn.FootL].y; Body.U = U; Body.hipX = Math.Abs(Bind[Bn.ThighL].x);
            Refit(); Ready = true;
        }

        void Put(int b) { int p = Bn.Parent[b]; W[b] = G[b] * align[b]; if (p >= 0) P[b] = W[p].Rotate(Rest[b]) + P[p]; }

        struct Goal { public V3 p, e; public Quat q; public double g; }
        Goal Place(Hand h, double sg, in V3 hip)
        {
            double U = Scale; Goal o; V3 p = new V3(h.p.x * sg, h.p.y, h.p.z); o.q = HandBasis(new V3(h.f.x * sg, h.f.y, h.f.z), new V3(h.t.x * sg, h.t.y, h.t.z)); o.e = h.hasE ? new V3(h.e.x * sg, h.e.y, h.e.z) : new V3(0.45 * sg, -1, -0.35); o.g = h.g;
            switch (h.s)
            {
                case Space.Floor: p.y -= lift; break;
                case Space.Hips: p = p * U + new V3(0, hip.y, hip.z); break;
                case Space.Chest: p = G[Bn.Chest].Rotate(p * U) + (W[Bn.Chest].Rotate(new V3(0, 0.04 * U, 0.02 * U)) + P[Bn.Chest]); o.q = G[Bn.Chest] * o.q; break;
                default: p = G[Bn.Head].Rotate(p * U) + Mouth; o.q = G[Bn.Head] * o.q; break;
            }
            o.p = p; if (h.hasTo && h.k != 0) { var n = Place(h.next, sg, hip); o.p = V3.Lerp(o.p, n.p, h.k); o.q = Slerp(o.q, n.q, h.k); o.e = V3.Lerp(o.e, n.e, h.k); o.g = Js.Lerp(o.g, n.g, h.k); } return o;
        }
        /// <summary>Where the mouth is in the figure's space, after the last Solve.</summary>
        V3 Mouth => W[Bn.Head].Rotate(mouth) + P[Bn.Head];

        /// <summary>Works out the local rotation of every bone; returns the place of the hips.</summary>
        V3 Solve(Motion M, double hipY)
        {
            double U = Scale; var hip = new V3(M.dx * U, hipY, M.dz * U); P[0] = hip; gL = M.hasL ? 0 : 0.05; gR = M.hasR ? 0 : 0.05;
            for (int b = 0; b < Bn.Count; b++)
            {
                int p = Bn.Parent[b]; if (!M.Has(b)) local[b] = Quat.Identity; else { var r = M.r[b]; local[b] = b == Bn.ArmL || b == Bn.ArmR ? EulerZXY(r) : Quat.Euler(r.x, r.y, r.z); }
                G[b] = p >= 0 ? G[p] * local[b] : local[b]; Put(b);
            }
            if (M.hasL) Arm(true, M.L, hip); if (M.hasFL) Leg(true, M.FL); if (M.hasR) Arm(false, M.R, hip); if (M.hasFR) Leg(false, M.FR); return hip;
        }
        void Rel(int b) => local[b] = G[Bn.Parent[b]].Inverse * G[b];
        /// <summary>Two-bone chain from one point to another: d = direction to the goal, n = where the joint bends, u and v = directions of the two bones.</summary>
        static void Bend(in V3 from, in V3 to, double a, double b, in V3 pole, out V3 d, out V3 n, out V3 u, out V3 v)
        {
            d = to - from; double l = d.Length, D = Math.Min((a + b) * 0.997, Math.Max(Math.Abs(a - b) * 1.05 + 0.02, l)); d = d / (l == 0 ? 1 : l); n = Ortho(pole, d);
            double c = Math.Max(-1, Math.Min(1, (a * a + D * D - b * b) / (2 * a * D))), sn = Math.Sqrt(1 - c * c); V3 mid = d * (a * c) + n * (a * sn); u = mid.Normalized; v = (d * D - mid).Normalized;
        }
        void Arm(bool L, Hand h, in V3 hip)
        {
            double sg = L ? 1 : -1; int cl = L ? Bn.ClavL : Bn.ClavR, a = L ? Bn.ArmL : Bn.ArmR, f = a + 1, w = a + 2; var o = Place(h, sg, hip); if (L) gL = o.g; else gR = o.g; var turn = o.q * (L ? hand0L : hand0R); V3 wrist = o.p - turn.Rotate(L ? gripL : gripR);
            // the shoulder moves too when reaching high or far
            V3 d0 = G[Bn.Chest].Inverse.Rotate(wrist - P[a]); double up = Js.Smooth(-0.05, 0.5, d0.y / Scale) * 0.42, fw = Js.Smooth(0.3, 0.55, d0.z / Scale) * 0.2; local[cl] = Quat.Euler(0, -fw * sg, up * sg); G[cl] = G[Bn.Chest] * local[cl]; Put(cl); Put(a);
            Bend(P[a], wrist, Rest[f].Length, Rest[w].Length, o.e, out var d, out var n, out var u, out var v); V3 x = d.Cross(n).Normalized; G[a] = Basis(x, -u); G[f] = Basis(x, -v);
            var r = G[f].Inverse * turn; if (r.w < 0) r = new Quat(-r.x, -r.y, -r.z, -r.w); double tw = 2 * Math.Atan2(r.y, r.w); if (tw > Math.PI) tw -= Math.PI * 2; if (tw < -Math.PI) tw += Math.PI * 2; double tl = Math.Max(-1.9, Math.Min(1.9, tw));
            var swing = r * AboutY(-tw); double ang = 2 * Math.Acos(Math.Min(1, Math.Abs(swing.w))); if (ang > 1.35) swing = Slerp(swing, Quat.Identity, 1 - 1.35 / ang);
            // most of the wrist's turning is done by the forearm, as in real life
            G[a] = G[a] * AboutY(tl * 0.12); G[w] = G[f] * swing * AboutY(tl); G[f] = G[f] * AboutY(tl * 0.62); Rel(a); Rel(f); Rel(w);
        }
        void Leg(bool L, in Foot F)
        {
            double sg = L ? 1 : -1, U = Scale, yaw = F.yaw * sg; int t = L ? Bn.ThighL : Bn.ThighR, k = t + 1, f = t + 2; var ank = new V3(F.p.x * sg * U, Body.ank + F.p.y * U, F.p.z * U);
            Bend(P[t], ank, Rest[k].Length, Rest[f].Length, new V3(Math.Sin(yaw) * 1.2, 0.12, 1), out var d, out var n, out var u, out var v); V3 x = n.Cross(d).Normalized;
            G[t] = Basis(x, -u) * (L ? thighL : thighR); G[k] = Basis(x, -v) * (L ? shinL : shinR); G[f] = EulerYX(F.a, yaw); Rel(t); Rel(k); Rel(f);
        }

        // ---- measuring a finished body ----
        /// <summary>How far the arms must hang from the body so that they do not cut into the hips or a wide skirt.</summary>
        public static double ArmGap(BodyShape S, bool skirt)
        {
            double U = S.height / 1.72, w = 0; var si = PeopleData.U8("si"); var J = S.J; for (int i = 0; i < 13380; i++) { int b = si[i * 4]; double y = S.P[i * 3 + 1] / S.height; if (y > 0.4 && y < 0.56 && (b == Bn.Hips || b == Bn.ThighL || b == Bn.ThighR)) w = Math.Max(w, Math.Abs(S.P[i * 3])); }
            double D(string a, string b) { double[] p = J[a], q = J[b]; return new V3(q[0] - p[0], q[1] - p[1], q[2] - p[2]).Length; } double la = D("armL", "foreL") + D("foreL", "handL") + 0.06 * U;
            return Math.Max(0.07, Math.Min(0.55, Math.Asin(Math.Max(0, Math.Min(0.6, (w + (skirt ? 0.085 : 0.055) * U - J["armL"][0]) / la)))));
        }
        /// <summary>Measures for closeness: how far the body reaches forwards and backwards, height of the shoulders, place of the mouth. Call after Fit.</summary>
        public Girth Measure(BodyShape S)
        {
            var si = PeopleData.U8("si"); var J = S.J; double z0 = J["hips"][2], f = 0, b = 0, hs = S.head / 0.143, dy = LegY - J["hips"][1];
            for (int i = 0; i < 13380; i++) { double y = S.P[i * 3 + 1] / S.height, z = S.P[i * 3 + 2] - z0; if (si[i * 4] > 2 || y < 0.52 || y > 0.8) continue; f = Math.Max(f, z); if (y > 0.6) b = Math.Max(b, -z); }
            return new Girth { front = f + 0.008, back = b + 0.012, sh = J["armL"][1] + dy, my = (J["eyeL"][1] + J["eyeR"][1]) / 2 - 0.066 * hs + dy, mz = J["eyeL"][2] + 0.022 * hs - z0 };
        }
    }
}
