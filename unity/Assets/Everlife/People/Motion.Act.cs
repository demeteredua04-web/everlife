using System;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    public static partial class Motions
    {
        static readonly Mate NoMate = new Mate { d = 0.3, back = 0.12, sh = 1.36, side = 1 };
        static double Half(double v, double m) => Math.Max(-m, Math.Min(m, v * 0.5));
        /// <summary>Hands folded in prayer.</summary>
        static Hand Pray(Hand h) => h.Set(0.027, 0.07, 0.215, Space.Chest, -0.05, 0.9, 0.35, 0, 0.36, -0.93, -0.25).Elbow(0.75, -1, -0.1);
        static void Crouch(Motion M, double d) { M.Y(-d); M.Z(-d * 0.42); M.Feet(new Foot(0.12, 0, 0.1, 0, 0.2), new Foot(0.12, d > 0.25 ? 0.03 : 0, -0.14, d > 0.25 ? 0.6 : 0, 0.2)); }

        /// <summary>One activity: what changes compared with the resting posture. sit: seated; table: at a table; W: the point to touch (in the person's space, metres).</summary>
        public static Motion Act(string pose, double t, double seed, bool sit, bool table, RigBody B, Mate m = null, V3? W = null) { var M = new Motion(); Act(M, pose, t, seed, sit, table, B, m, W); return M; }
        /// <summary>The same without allocating: fills in M.</summary>
        public static void Act(Motion M, string pose, double t, double seed, bool sit, bool table, RigBody B, Mate m, V3? W)
        {
            M.Clear(); bool at = W.HasValue; V3 w0 = W.GetValueOrDefault(); const double desk = 0.79; double T = t + seed * 3, U = B.U;
            switch (pose)
            {
                case "hasznal":
                {
                    V3 q = at ? w0 : new V3(-0.04, 1.16, 0.5); double a = S(T * 1.3), b = S(T * 1.9); M.Set(Bn.Chest, 0.1, 0, 0); M.Set(Bn.Head, Half(1.45 * U - q.y, 0.3), S(T * 0.9) * 0.08, 0);
                    M.Right().Set(-q.x + a * 0.05, q.y + b * 0.045, q.z - 0.045 + Hill(Cyc(T, 2.4), 0.2, 0.35, 0.5, 0.7) * 0.02, Space.Floor, -0.1, 0.15, 1, -0.6, 0.8, 0, 0.35 + b * 0.15); M.Left().Down(0.19, Math.Min(q.y, 0.93) + 0.02, q.z - 0.13, Space.Floor, 0.25); return;
                }
                // cooking: the spoon reaches the bottom of the pot, the other hand holds its handle
                case "foz":
                {
                    double w = T * 2.4; V3 q = at ? w0 : new V3(-0.05, 0.99, 0.42); M.Set(Bn.Spine, 0.05, 0, 0); M.Set(Bn.Chest, 0.09, S(w) * 0.02, 0); M.Set(Bn.Neck, 0.12, 0, 0); M.Set(Bn.Head, 0.26, S(T * 0.5) * 0.06, 0);
                    M.Right().Set(-q.x + 0.03 + C(w) * 0.022, q.y + 0.18, q.z - 0.035 + S(w) * 0.022, Space.Floor, -0.62, -0.3, 0.72, 0.16 - C(w) * 0.11, 1, -0.16 - S(w) * 0.11, 1).Elbow(0.8, -1, -0.3); M.Left().Down(q.x + 0.135, q.y + 0.035, q.z, Space.Floor, 0.7, -0.5, -0.1, 0.85); return;
                }
                case "vag":
                {
                    V3 q = at ? w0 : new V3(0, 0.93, 0.42); double k = Math.Abs(S(T * 5)); M.Set(Bn.Spine, 0.07, 0, 0); M.Set(Bn.Chest, 0.1, 0, 0); M.Set(Bn.Neck, 0.12, 0, 0); M.Set(Bn.Head, 0.3, 0.04, 0);
                    M.Right().Set(-q.x + 0.05, q.y + 0.055 + k * 0.03, q.z - 0.05, Space.Floor, -0.45, -0.5, 0.75, 0.1, 0.12 - k * 0.12, 1, 1).Elbow(0.8, -1, -0.3); M.Left().Set(q.x + 0.075, q.y + 0.06, q.z + 0.01, Space.Floor, -0.6, -0.55, 0.55, -0.4, 0.4, 0.8, 0.5); return;
                }
                // eating: the plate is on the table; the tip of the fork goes to the plate, then to the mouth
                case "eszik":
                {
                    double u = Cyc(T, 4.4), k = Hill(u, 0.2, 0.4, 0.5, 0.7), dip = Hill(u, 0, 0.08, 0.12, 0.2);
                    M.Set(Bn.Spine, 0.06 + k * 0.03, 0, 0); M.Set(Bn.Chest, 0.08 + k * 0.06, 0, 0); M.Set(Bn.Neck, 0.06, 0, 0); M.Set(Bn.Head, Js.Lerp(0.24, 0.08, k), 0, 0); var R = M.Right();
                    if (at) R.Set(-w0.x + 0.095 + S(T * 1.1) * 0.012, w0.y + 0.115 - dip * 0.018, w0.z - 0.075, Space.Floor, -0.62, -0.62, 0.48, 0.1, 0.6, 0.8, 0.8); else R.Set(0.075, 0.33 - dip * 0.02, 0.3, Space.Hips, -0.8, -0.45, 0.35, 0.1, 0.75, 0.6, 0.8);
                    R.To(k).Set(0.115, -0.095, 0.1, Space.Mouth, -0.78, 0.5, -0.38, 0.25, 0.85, 0.35, 0.8);
                    if (at) M.Left().Down(w0.x + 0.17, w0.y + 0.02, w0.z - 0.06, Space.Floor, 0.25, -0.65, -0.05, 0.75); else M.Left().Set(0.03, 0.235, 0.31, Space.Hips, -0.55, 0.05, 0.85, 0.85, 0.05, 0.5, 0.3); return;
                }
                case "iszik":
                {
                    double u = Cyc(T, 5.6), k = Hill(u, 0.12, 0.3, 0.55, 0.74), tip = Hill(u, 0.26, 0.42, 0.5, 0.6); M.Set(Bn.Chest, 0.02 - tip * 0.03, 0, 0); M.Set(Bn.Head, 0.06 - tip * 0.24, 0, 0);
                    M.Right().Set(0.1, 0.31, 0.27, Space.Hips, -0.72, 0, 0.7, 0, 1, 0, 0.75).To(k).Set(0.03, -0.052 + tip * 0.012, 0.085, Space.Mouth, -0.93, 0.05, 0.36, 0.05, 1 - tip * 0.25, -0.2 - tip * 0.6, 0.75); return;
                }
                case "gepel":
                {
                    double ky = at ? w0.y + 0.03 : desk + 0.025, kz = at ? w0.z - 0.055 : 0.4; M.Set(Bn.Spine, 0.06, 0, 0); M.Set(Bn.Chest, 0.06, 0, 0); M.Set(Bn.Head, 0.06 + S(T * 0.8) * 0.02, S(T * 0.5) * 0.05, 0); Typing(M.Left(), T, ky, kz, 0); Typing(M.Right(), T, ky, kz, 2.1); return;
                }
                case "ir":
                    M.Set(Bn.Spine, 0.14, 0, 0); M.Set(Bn.Chest, 0.14, 0, 0); M.Set(Bn.Neck, 0.1, 0, 0); M.Set(Bn.Head, 0.28, -0.08, 0.05);
                    M.Right().Set(0.09 - Cyc(T, 5) * 0.09 + S(T * 9) * 0.004, (at ? w0.y : desk) + 0.03, (at ? w0.z - 0.02 : 0.36) + S(T * 11) * 0.006, Space.Floor, -0.45, -0.35, 0.8, -0.55, 0.75, 0.2, 0.7); M.Left().Down(0.12, at ? w0.y + 0.02 : desk, at ? w0.z - 0.05 : 0.33, Space.Floor, 0.15, -0.75, -0.05, 0.6); return;
                case "zongora":
                {
                    double ky = (at ? w0.y : 0.748) + 0.034, kz = (at ? w0.z : 0.46) - 0.07; M.Set(Bn.Hips, -0.04, 0, 0); M.Set(Bn.Spine, 0.06 + S(T * 0.9) * 0.025, 0, S(T * 0.6) * 0.03); M.Set(Bn.Chest, 0.05, S(T * 0.8) * 0.04, 0); M.Set(Bn.Head, 0.15 + S(T * 1.8) * 0.03, S(T * 0.7) * 0.1, S(T * 0.6) * 0.05);
                    Piano(M.Left(), T, ky, kz, 0); Piano(M.Right(), T, ky, kz, 2.4); return;
                }
                case "fest":
                {
                    double a = S(T * 1.7), b = S(T * 0.55), dip = Hill(Cyc(T, 9), 0.8, 0.87, 0.92, 0.99); M.Set(Bn.Chest, 0.04, -b * 0.05, 0); M.Set(Bn.Head, 0.04 + dip * 0.2, S(T * 0.4) * 0.07 + dip * 0.2, S(T * 0.3) * 0.08);
                    M.Right().Set(0.06 + b * 0.1 + a * 0.03, 0.42 + S(T * 0.8) * 0.09 + S(T * 3.4) * 0.018, 0.43, Space.Hips, -0.35, -0.1, 0.95, -0.15, 1, 0.15, 0.8).To(dip).Set(-0.05, 0.3, 0.34, Space.Hips, -0.8, -0.35, 0.5, 0, 0.8, 0.5, 0.8); M.Left().Set(0.1, 0.2, 0.27, Space.Hips, -0.5, 0.05, 0.85, 0.85, 0.1, 0.5, 0.55); return;
                }
                case "gitar":
                {
                    double st = S(T * 7.5), n = Rnd(Math.Floor(T / 1.8)) * 0.16, w = S(T * 1.9); M.Set(Bn.Hips, 0, 0, w * 0.015); M.Set(Bn.Spine, 0.03, 0, 0); M.Set(Bn.Chest, 0.03, 0, w * 0.02); M.Set(Bn.Neck, 0.08, 0, 0); M.Set(Bn.Head, 0.16 + S(T * 3.8) * 0.03, 0.22, w * 0.05);
                    M.Left().Set(0.3 + n, 0.045 + n * 0.45, 0.165, Space.Chest, -0.35, 0.5, 0.8, -0.3, 0.8, -0.5, 0.72).Elbow(0.5, -1, -0.1); M.Right().Set(0.0, -0.05 + st * 0.05, 0.255, Space.Chest, -0.86, -0.5, -0.05, -0.4, 0.8, 0.35, 0.5).Elbow(1, -0.15, -0.3); return;
                }
                case "beszel": Talk(M, T, sit); return;
                case "hallgat": { double c = Cyc(T, 3.7), nod = Hill(c, 0.5, 0.58, 0.62, 0.72) + Hill(c, 0.7, 0.76, 0.8, 0.9) * 0.7; M.Set(Bn.Chest, 0.02, 0, 0); M.Set(Bn.Neck, nod * 0.05, 0, 0); M.Set(Bn.Head, 0.02 + nod * 0.12, S(T * 0.6) * 0.04, S(T * 0.45) * 0.07); return; }
                case "nevet":
                {
                    double q = S(T * 10) * Hill(Cyc(T, 3.4), 0, 0.1, 0.65, 0.85); M.Set(Bn.Spine, -0.03 + q * 0.02, 0, 0); M.Set(Bn.Chest, -0.05 + q * 0.035, 0, 0); M.Set(Bn.Neck, -0.06, 0, 0); M.Set(Bn.Head, -0.14 + q * 0.03, 0, 0.07 + S(T * 1.1) * 0.05);
                    M.Right().Set(-0.01, -0.13 + q * 0.008, 0.155, Space.Chest, -0.95, 0.12, 0, 0, 1, 0.1, 0.25); return;
                }
                // hug: chest to chest, leaning over each other's shoulder, arms around the other's back
                case "olel":
                {
                    var q = m ?? NoMate; double w = S(T * 0.9) * 0.025, pat = Math.Max(0, S(T * 5)) * Hill(Cyc(T, 7), 0.5, 0.55, 0.75, 0.8) * 0.03, up = Math.Min(1.62 * U, q.sh * 0.93), lo = Math.Min(1.25 * U, q.sh * 0.76); M.X(-0.035 + w * 0.6); M.Z(0.012); M.Feet(new Foot(0.1, 0, -0.07, 0, 0.2), new Foot(0.1, 0, -0.11, 0, 0.2));
                    M.Set(Bn.Hips, 0.05, 0, 0.02 + w); M.Set(Bn.Spine, 0.03, 0, 0.09); M.Set(Bn.Chest, 0.05, 0, 0.09); M.Set(Bn.Neck, 0.06, 0.1, 0.03); M.Set(Bn.Head, 0.1, 0.25, -0.05);
                    M.Left().Set(0.02, up, q.d + q.back * 0.72 + pat, Space.Floor, -0.92, -0.25, -0.35, -0.3, 0.95, 0, 0.1).Elbow(1, -0.1, 0.1); M.Right().Set(0.0, lo + S(T * 0.8) * 0.02, q.d + q.back * 0.7, Space.Floor, -0.94, 0.12, -0.35, 0.12, 1, 0, 0.1).Elbow(1, -0.8, 0); return;
                }
                // kiss: the mouths meet, the heads tilt opposite ways
                case "csok":
                {
                    var q = m ?? NoMate; double D = q.drop ?? 0, up = Math.Min(1.5 * U, q.sh * 0.98), w = S(T * 1.1) * 0.03; M.Feet(new Foot(0.1, 0, -0.05, 0, 0.2), new Foot(0.09, 0, -0.13, 0.12, 0.15));
                    M.Set(Bn.Hips, 0.02 + D * 0.4, 0, 0); M.Set(Bn.Spine, 0.02 + Math.Min(0.24, D * 1.6), 0, 0.03); M.Set(Bn.Chest, 0.03 + Math.Min(0.16, D), 0, 0.03); M.Set(Bn.Neck, Math.Max(-0.22, Math.Min(0.3, D * 2)), 0, 0.09); M.Set(Bn.Head, -0.06 + Math.Max(-0.2, Math.Min(0.24, D * 1.8)) + w, 0.04, 0.19 + w);
                    if (D > 0.005) { M.Left().Set(0.03, q.sh * 0.76, q.d + q.back * 0.72, Space.Floor, -0.95, 0.12, -0.32, 0.12, 1, 0, 0.12).Elbow(1, -0.7, 0); M.Right().Set(0.05, q.sh * 0.85, q.d + q.back * 0.72, Space.Floor, -0.92, 0.3, -0.32, 0.3, 0.95, 0, 0.12).Elbow(1, -0.6, 0); }
                    else { M.Left().Set(0.05, up + 0.02, q.d + q.back * 0.5, Space.Floor, -0.8, 0.1, 0.35, -0.2, 0.75, -0.6, 0.2).Elbow(1, -0.15, 0); M.Right().Set(0.1, up - 0.03, q.d + q.back * 0.3, Space.Floor, -0.6, 0.3, 0.7, -0.35, 0.8, -0.45, 0.15).Elbow(1, -0.3, 0); } return;
                }
                // a short kiss on the cheek; the other one turns the cheek towards it
                case "puszi":
                {
                    var q = m ?? NoMate; double D = q.drop ?? 0, k = Hill(Cyc(T, 3.4), 0.12, 0.3, 0.6, 0.78); M.Feet(new Foot(0.1, 0, 0.02, 0, 0.2), new Foot(0.1, 0, -0.1, 0.15 * k, 0.2));
                    M.Set(Bn.Hips, 0.02 + D * 0.4 * k, 0, 0); M.Set(Bn.Spine, 0.02 + Math.Min(0.24, D * 1.6) * k, 0, 0); M.Set(Bn.Chest, 0.05 + Math.Min(0.16, D) * k, 0, 0); M.Set(Bn.Neck, Math.Min(0.3, D * 2) * k, 0, 0.05 * k); M.Set(Bn.Head, 0.02, 0.05, 0.1 * k);
                    M.Right().Set(0.17, q.sh * 0.86, q.d - 0.03, Space.Floor, -0.25, 0.3, 0.9, -0.7, 0.7, 0, 0.25).Elbow(1, -0.7, 0); return;
                }
                case "puszitkap": { double D = m?.drop ?? 0; M.Set(Bn.Hips, Math.Min(0.2, D * 0.5), 0, 0); M.Set(Bn.Spine, 0.02 + Math.Min(0.35, D), 0, 0); M.Set(Bn.Chest, Math.Min(0.2, D * 0.6), 0.05, 0); M.Set(Bn.Neck, 0.02, 0.3, 0); M.Set(Bn.Head, 0.02 + S(T * 1.2) * 0.02, 0.42, -0.05); return; }
                // cuddling: side by side, one arm around the other, holding hands
                case "osszebuj":
                {
                    var q = m ?? NoMate; double s = q.side, w = S(T * 0.8) * 0.02, H = sit ? 0.62 : 0.93 * U; M.Set(Bn.Hips, 0, 0, 0); M.Set(Bn.Spine, 0.02, 0, -s * (0.05 + w)); M.Set(Bn.Chest, 0.02, s * 0.08, -s * 0.07); M.Set(Bn.Neck, 0.03, s * 0.08, -s * 0.12); M.Set(Bn.Head, 0.08, s * 0.14, -s * (0.2 + w));
                    M.hasL = M.hasR = true; (s > 0 ? M.L : M.R).Set(q.d + 0.07, q.sh * (s > 0 ? 0.9 : 0.74), -q.back * 0.92, Space.Floor, 0.96, -0.1, 0.25, 0.1, 1, 0, 0.18).Elbow(0.6, -0.8, -0.9); (s > 0 ? M.R : M.L).Set(-q.d / 2, H + w * 0.3, 0.24, Space.Floor, -0.75, -0.1, 0.55, -0.15, 0.9, 0.4, 0.5).Elbow(0.9, -1, -0.1); return;
                }
                case "integet": { double q = S(T * 7); M.Set(Bn.Chest, 0.02, 0, -0.03); M.Set(Bn.Head, 0.0, 0, 0.07); M.Right().Set(0.3 + q * 0.07, 0.74, 0.16, Space.Hips, q * 0.42 - 0.05, 1, 0.05, -1, q * 0.4, 0, 0).Elbow(0.7, -1, 0); return; }
                case "olvas":
                {
                    double k = Hill(Cyc(T, 9), 0.86, 0.91, 0.94, 0.99); M.Set(Bn.Spine, 0.03, 0, 0); M.Set(Bn.Chest, 0.03, 0, 0); M.Set(Bn.Neck, 0.1, 0, 0); M.Set(Bn.Head, 0.24, S(T * 0.9) * 0.05 + k * 0.05, 0);
                    M.Left().Set(0.135, -0.13, 0.3, Space.Chest, -0.3, 0.3, 0.9, 0.75, 0.65, -0.1, 0.5); M.Right().Set(0.135, -0.13, 0.3, Space.Chest, -0.3, 0.3, 0.9, 0.75, 0.65, -0.1, 0.5).To(k).Set(-0.02, -0.02, 0.33, Space.Chest, -0.8, 0.2, 0.6, 0, 1, 0, 0.4); return;
                }
                case "ringat":
                {
                    double w = S(T * 1.7); M.Set(Bn.Hips, 0, w * 0.1, w * 0.02); M.Set(Bn.Chest, -0.02, w * 0.05, 0); M.Set(Bn.Neck, 0.12, 0.08, 0); M.Set(Bn.Head, 0.24, 0.24, 0.06);
                    M.Left().Set(-0.02, -0.12, 0.25, Space.Chest, -1, 0.05, 0.2, 0.1, 0.35, 1, 0.3).Elbow(1, -0.8, 0); M.Right().Set(-0.07, -0.17, 0.27, Space.Chest, -1, 0.1, 0.15, 0.1, 0.35, 1, 0.3).Elbow(1, -0.8, 0); return;
                }
                case "mosakszik":
                {
                    double a = S(T * 5) * 0.028; V3 q = at ? w0 : new V3(0, 1.0, 0.45); M.Set(Bn.Spine, 0.12, 0, 0); M.Set(Bn.Chest, 0.14, 0, 0); M.Set(Bn.Head, 0.28, 0, 0);
                    M.Left().Set(q.x + 0.018, q.y + a * 0.3, q.z - 0.02 + a, Space.Floor, -0.25, -0.3, 0.9, -0.15, 1, 0.3, 0.25); M.Right().Set(-q.x + 0.02, q.y - a * 0.3, q.z - 0.02 - a, Space.Floor, -0.25, -0.3, 0.9, -0.15, 1, 0.3, 0.25); return;
                }
                // washing up: the bottom of the plate is in the water, the sponge circles on its face
                case "mosogat":
                {
                    double w = T * 4.4, rinse = Hill(Cyc(T, 9), 0.7, 0.78, 0.9, 0.98); V3 q = at ? w0 : new V3(0, 0.87, 0.46); double Y0 = q.y + 0.075 + rinse * 0.07; M.Set(Bn.Spine, 0.13, 0, 0); M.Set(Bn.Chest, 0.15, 0, 0); M.Set(Bn.Neck, 0.08, 0, 0); M.Set(Bn.Head, 0.28, 0.04, 0);
                    M.Left().Set(q.x + 0.1, Y0, q.z - 0.05, Space.Floor, -0.72, -0.05, 0.69, 0.05, 1, 0.1, 0.55).Elbow(0.9, -0.8, -0.2);
                    M.Right().Set(-q.x + 0.005 + C(w) * 0.03 * (1 - rinse), Y0 + 0.055 + S(w) * 0.03 * (1 - rinse), q.z - 0.045 - C(w) * 0.02, Space.Floor, -0.72, 0.1, 0.55, 0.1, 1, 0.1, 0.25).Elbow(0.9, -0.8, -0.2); return;
                }
                case "fogmos":
                {
                    double a = S(T * 15) * 0.014; M.Set(Bn.Spine, 0.08, 0, 0); M.Set(Bn.Chest, 0.1, 0, 0); M.Set(Bn.Head, 0.08, 0.05, 0);
                    M.Right().Set(0.125 + a, -0.03, 0.075, Space.Mouth, -0.93, 0.12, -0.2, 0.1, 0.95, 0.3, 0.85).Elbow(1, -0.6, 0.1); M.Left().Down(0.2, at ? w0.y - 0.07 : 0.83, at ? w0.z - 0.12 : 0.36, Space.Floor, 0.25); return;
                }
                case "zuhany":
                {
                    double u = Cyc(T, 17), body = Hill(u, 0.55, 0.58, 0.88, 0.92), sw = Hill(u, 0.72, 0.745, 0.96, 1), w = T * 4.2; M.Set(Bn.Chest, 0.02, 0, 0); M.Set(Bn.Neck, 0.02, 0, 0); M.Set(Bn.Head, Js.Lerp(0.1 + S(w * 0.5) * 0.03, -0.06, body), 0, 0);
                    Rub(Rest(Shampoo(M.Left(), w, 0).To(body)).To(sw), w); Rest(Rub(Shampoo(M.Right(), w, 2.2).To(body), w).To(sw)); return;
                }
                case "telefon": Talk(M, T, sit); M.Set(Bn.Head, 0.03, S(T * 0.5) * 0.1, -0.1); M.freeL = !M.hasL; M.Right().Set(0.098, 0.045, -0.055, Space.Mouth, -0.12, 0.85, -0.5, 0.05, -0.5, -0.85, 0.6).Elbow(0.7, -1, 0.15); return;
                // watering: the spout of the can is over the bed
                case "kertesz":
                {
                    double w = S(T * 0.9); V3 q = at ? w0 : new V3(0, 0.25, 0.6); Crouch(M, 0.05); M.Set(Bn.Spine, 0.2, 0, 0); M.Set(Bn.Chest, 0.16, w * 0.1, 0); M.Set(Bn.Head, 0.26, 0, 0);
                    M.Right().Set(-q.x + 0.06 + w * 0.12, Math.Max(0.62 * U, q.y + 0.46), Math.Max(0.3, q.z - 0.24), Space.Floor, -0.15, -0.5, 0.85, -0.1, 0.55, 0.85, 1); M.Left().Set(0.17, -0.02, 0.2, Space.Hips, -0.2, -0.75, 0.6, -0.6, 0.4, 0.6, 0.2); return;
                }
                // digging: on one knee; the blade goes into the soil, then lifts it
                case "as":
                {
                    double u = Cyc(T, 2.6), k = Hill(u, 0.04, 0.26, 0.38, 0.6), lift = Hill(u, 0.4, 0.6, 0.72, 0.95), ty = -0.8 + lift * 0.85, tz = 0.6 + lift * 0.3, l = Math.Sqrt(0.05 * 0.05 + ty * ty + tz * tz); const double tip = 0.185; V3 q = at ? w0 : new V3(0, 0.21, 0.5);
                    M.Y(-(B.legL / U) * 0.42); M.Z(-0.06); M.Feet(new Foot(0.13, 0, 0.22, 0, 0.25), new Foot(0.1, 0, -0.32, 1.25, 0.1)); M.Set(Bn.Hips, 0.12, 0, 0); M.Set(Bn.Spine, 0.26, 0, 0); M.Set(Bn.Chest, 0.24, 0.06, 0); M.Set(Bn.Neck, 0.02, 0, 0); M.Set(Bn.Head, 0.16, 0, 0);
                    M.Right().Set(-q.x + 0.05, q.y + 0.8 / l * tip + 0.03 - k * 0.055 + lift * 0.02, q.z - 0.6 / l * tip - 0.05 + k * 0.03, Space.Floor, -0.5, -0.45 - lift * 0.3, 0.6, -0.05, ty, tz, 1).Elbow(0.8, -0.6, -0.5); M.Left().Down(q.x + 0.15, q.y + 0.035, q.z - 0.08, Space.Floor, 0.3, -0.2, -0.35, 0.9); return;
                }
                case "jatszik":
                {
                    double k = Hill(Cyc(T, 4.2), 0.15, 0.35, 0.55, 0.8), y = at ? w0.y + 0.05 : sit ? desk + 0.05 : 0.42, jz = at ? w0.z - 0.08 : 0.38; if (!sit) Crouch(M, 0.38); M.Set(Bn.Spine, sit ? 0.1 : 0.2, 0, 0); M.Set(Bn.Chest, sit ? 0.1 : 0.18, -k * 0.08, 0); M.Set(Bn.Head, 0.18, S(T * 0.7) * 0.14, 0);
                    M.Right().Set(0.14 - k * 0.16, y + S(k * Math.PI) * 0.09, jz + k * 0.1, Space.Floor, -0.35, -0.55, 0.8, -0.8, 0.4, 0.3, 0.5); M.Left().Down(0.15, y - (sit ? 0.03 : 0), 0.34, Space.Floor, 0.3, -0.6, -0.15, 0.75); return;
                }
                case "suly": M.Set(Bn.Chest, -0.03, 0, 0); M.Set(Bn.Head, 0, 0, 0); Weight(M.Left(), T, 0); Weight(M.Right(), T, Math.PI); return;
                case "torna": Gym(M, T, B); return;
                case "tancol":
                {
                    double w = T * 4.6, a = S(w), b = S(w / 2), l0 = Math.Max(0, S(w / 2)), l1 = Math.Max(0, S(w / 2 + Math.PI)); int v = (int)(Math.Floor(T / 7) % 3); l0 *= l0; l1 *= l1; M.Y(-0.045 + Math.Abs(a) * 0.022); M.X(b * 0.05);
                    M.Feet(new Foot(0.15 - l0 * 0.03, l0 * 0.07, 0.03, l0 * 0.45, 0.25), new Foot(0.15 - l1 * 0.03, l1 * 0.07, 0.03, l1 * 0.45, 0.25)); M.Set(Bn.Hips, 0, b * 0.25, -b * 0.08); M.Set(Bn.Spine, 0, -b * 0.16, b * 0.09); M.Set(Bn.Chest, 0.02, -b * 0.14, b * 0.04); M.Set(Bn.Head, 0.03 + a * 0.05, b * 0.12, a * 0.05);
                    if (v == 2) M.Left().Set(0.26 + a * 0.04, 0.72 + a * 0.05, 0.12, Space.Hips, -0.1, 1, 0.1, -0.4, 0, -0.8, 0.2); else M.Left().Set(0.22 + b * 0.05, 0.26 + a * 0.06, 0.26 + b * 0.06, Space.Hips, -0.45, 0.35, 0.85, -0.2, 1, -0.1, 0.6);
                    M.Right().Set(0.22 - b * 0.05, 0.26 - a * 0.06, 0.26 - b * 0.06, Space.Hips, -0.45, 0.35, 0.85, -0.2, 1, -0.1, 0.6); return;
                }
                case "fut": Gait(M, T * 8.6, B, true); return;
                // faith
                case "ima": M.Set(Bn.Chest, 0.03, 0, 0); M.Set(Bn.Neck, 0.12, 0, 0); M.Set(Bn.Head, 0.26 + S(T * 0.6) * 0.015, 0, 0); Pray(M.Left()); Pray(M.Right()); return;
                case "terdel": M.Y(-(B.legL / U) * 0.485); M.Z(0); M.Feet(new Foot(0.1, 0.0, -0.4, 1.35), new Foot(0.1, 0.0, -0.4, 1.35)); M.Set(Bn.Chest, 0.05, 0, 0); M.Set(Bn.Neck, 0.12, 0, 0); M.Set(Bn.Head, 0.28, 0, 0); Pray(M.Left()); Pray(M.Right()); return;
                case "keresztvet":
                {
                    double u = Cyc(T, 6.5); int n = Math.Min(3, (int)Math.Floor(u * 6)); var R = M.Right(); if (u < 0.667) Cross((n > 0 ? Cross(R, n - 1) : Pray(R)).To(Js.Smooth(0.1, 0.8, u * 6 - n)), n); else Pray(Cross(R, 3).To(Js.Smooth(0.667, 0.78, u)));
                    M.Set(Bn.Neck, 0.06, 0, 0); M.Set(Bn.Head, 0.1 + Js.Smooth(0.6, 0.8, u) * Hill(u, 0.6, 0.78, 0.92, 1) * 0.2, 0, 0); M.Left().Set(0, -0.08, 0.17, Space.Chest, -0.9, 0.35, 0, 0, 1, 0.1, 0.15); return;
                }
                case "gyertya":
                {
                    double k = Hill(Cyc(T, 8), 0.1, 0.3, 0.75, 0.95); M.Set(Bn.Spine, k * 0.06, 0, 0); M.Set(Bn.Chest, 0.04 + k * 0.08, 0, 0); M.Set(Bn.Neck, 0.05, 0, 0); M.Set(Bn.Head, 0.12, 0, 0);
                    M.Right().Set(0.05, 0.27, 0.27, Space.Hips, -0.7, 0.1, 0.7, 0, 1, 0.1, 0.8).To(k).Set(-0.01, 1.06, 0.5, Space.Floor, -0.4, 0, 0.9, 0, 1, 0.25, 0.8); M.Left().Set(0, -0.06, 0.17, Space.Chest, -0.9, 0.35, 0, 0, 1, 0.1, 0.15); return;
                }
                case "ikon": { double k = Hill(Cyc(T, 7), 0.15, 0.4, 0.6, 0.85); M.Set(Bn.Hips, k * 0.22, 0, 0); M.Set(Bn.Spine, k * 0.3, 0, 0); M.Set(Bn.Chest, 0.03 + k * 0.26, 0, 0); M.Set(Bn.Neck, 0.05, 0, 0); M.Set(Bn.Head, 0.12 + k * 0.05, 0, 0); M.Z(-k * 0.05); Pray(M.Left()); Pray(M.Right()); return; }
                case "aldas":
                {
                    double u = Cyc(T, 7), a = Hill(u, 0.1, 0.2, 0.3, 0.4), b = Hill(u, 0.4, 0.5, 0.6, 0.7) - Hill(u, 0.6, 0.68, 0.75, 0.85); M.Set(Bn.Chest, 0.02, 0, 0); M.Set(Bn.Head, 0.06, 0, 0);
                    M.Right().Set(0.1 + b * 0.09, 0.55 - a * 0.14, 0.42, Space.Hips, -0.1, 0.95, 0.3, -1, 0, 0.1, 0.3); M.Left().Set(0.0, -0.05, 0.18, Space.Chest, -0.9, 0.3, 0, 0, 1, 0.1, 0.15); return;
                }
                case "pap": { double h = 0.42 + S(T * 0.7) * 0.02; M.Set(Bn.Chest, 0, 0, 0); M.Set(Bn.Head, 0.06, S(T * 0.5) * 0.08, 0); M.Left().Set(0.26, h, 0.28, Space.Hips, 0.05, 0.75, 0.65, -0.4, 0.4, -0.8, 0.12); M.Right().Set(0.26, h, 0.28, Space.Hips, 0.05, 0.75, 0.65, -0.4, 0.4, -0.8, 0.12); return; }
            }
        }
        static void Typing(Hand h, double T, double ky, double kz, double o) => h.Down(0.1 + S(T * 1.7 + o) * 0.015, ky + Math.Max(0, S(T * 13 + o)) * 0.006, kz + S(T * 2.3 + o) * 0.012, Space.Floor, 0.35 + S(T * 15 + o) * 0.12);
        static void Piano(Hand h, double T, double ky, double kz, double o) => h.Down(0.18 + S(T * 0.7 + o) * 0.09 + S(T * 1.9 + o) * 0.02, ky + Math.Max(0, S(T * 6.5 + o)) * 0.014, kz, Space.Floor, 0.42 + S(T * 9 + o) * 0.16, -0.05, -0.12, 1);
        static void Weight(Hand h, double T, double o) { double k = (S(T * 2.1 + o) + 1) / 2, a = 0.12 + Js.Smooth(0, 1, k) * 2.35; h.Set(0.2 - k * 0.02, 0.17 - C(a) * 0.32, 0.03 + S(a) * 0.32, Space.Hips, 0, -C(a), S(a), 1, 0, 0, 1).Elbow(0.25, -1, -0.5); }
        // shower
        static Hand Shampoo(Hand h, double w, double o) => h.Set(0.075 + S(w * 0.5 + o) * 0.012, 0.18 + S(w + o) * 0.03, -0.075 + C(w + o) * 0.045, Space.Mouth, -0.45, 0.85, -0.25, 0.1, 0.3, -0.95, 0.35 + S(w * 2 + o) * 0.15).Elbow(1, -0.35, 0.35);
        static Hand Rub(Hand h, double w) => h.Set(-0.19, -0.02 + S(w) * 0.09, 0.09, Space.Chest, -0.95, 0.1, -0.35, 0, 1, 0.1, 0.3).Elbow(0.5, -1, 0.6);
        static Hand Rest(Hand h) => h.Set(0.2, -0.02, 0.1, Space.Hips, 0, -1, 0.15, 0, 0.1, 1, 0.1);
        /// <summary>Making the sign of the cross: forehead, chest, one shoulder, the other.</summary>
        static Hand Cross(Hand h, int n)
        {
            if (n == 0) return h.Set(-0.005, 0.105, 0.075, Space.Mouth, -0.6, 0.62, -0.5, 0.55, 0.75, 0.2, 0.55); if (n == 1) return h.Set(-0.01, -0.2, 0.17, Space.Chest, -0.85, -0.1, -0.35, 0, 0.9, 0.2, 0.55);
            return n == 2 ? h.Set(0.12, 0.05, 0.13, Space.Chest, -0.6, 0.45, -0.6, 0.5, 0.8, 0.2, 0.55).Elbow(1, -0.8, 0) : h.Set(-0.14, 0.05, 0.13, Space.Chest, -0.9, 0.2, -0.35, 0.1, 1, 0.1, 0.55);
        }

        /// <summary>Gestures while speaking, in random order.</summary>
        static void Talk(Motion M, double T, bool sit)
        {
            double i = Math.Floor(T / 2.3), beat = S(T * 5.2) * 0.02, dy = sit ? 0.02 : 0, h = Rnd(i); bool two = Rnd(i + 0.5) > 0.6;
            M.Set(Bn.Spine, 0.02, 0, 0); M.Set(Bn.Chest, 0.03 + beat * 0.5, S(T * 0.7) * 0.05, 0); M.Set(Bn.Neck, 0, 0, 0); M.Set(Bn.Head, S(T * 2.6) * 0.035 + 0.02, S(T * 0.9) * 0.08, S(T * 1.2) * 0.05);
            M.hasR = Gesture(M.R, h, 0, beat, dy); M.hasL = Gesture(M.L, two ? h : Rnd(i + 40) * 0.9 + 0.3, 1, beat, dy);
        }
        static bool Gesture(Hand h, double pick, double o, double beat, double dy)
        {
            switch ((int)Math.Floor(pick * 7))
            {
                case 0: h.Set(0.19 + o * 0.02, 0.27 + dy + beat, 0.31, Space.Hips, 0.12, 0.22, 1, 0.95, 0.35, 0, 0.18); return true;
                case 1: h.Set(0.1, 0.32 + dy + beat * 1.6, 0.32, Space.Hips, -0.25, 0.2, 0.95, -0.1, 1, -0.15, 0.2); return true;
                case 2: h.Set(0.02, 0, 0.145, Space.Chest, -0.92, 0.32, 0, 0, 1, 0.1, 0.15); return true;
                case 3: h.Set(0.25, 0.33 + dy + beat, 0.25, Space.Hips, 0.35, 0.4, 0.85, 0.6, 0.75, -0.2, 0.15); return true;
                case 4: h.Set(0.12, 0.44 + dy + beat, 0.29, Space.Hips, -0.2, 0.75, 0.6, -0.55, 0.5, -0.6, 0.5); return true;
            }
            return false;
        }
        /// <summary>Morning exercise: raising the arms, squats, side bends, touching the toes.</summary>
        static void Gym(Motion M, double T, RigBody B)
        {
            int n = (int)(Math.Floor(T / 9) % 4); double k = (1 - C(T * 2.1)) / 2; M.Feet(new Foot(0.17, 0, 0, 0, 0.2), new Foot(0.17, 0, 0, 0, 0.2)); M.Y(-0.02);
            if (n == 0) { M.Set(Bn.Head, -0.08 * k, 0, 0); M.Set(Bn.ArmL, 0, 0, B.ab + k * 2.75); M.Set(Bn.ArmR, 0, 0, -B.ab - k * 2.75); M.Set(Bn.ForeL, -0.08, 0, 0); M.Set(Bn.ForeR, -0.08, 0, 0); return; }
            if (n == 1) { M.Y(-0.02 - k * 0.36); M.Z(-k * 0.13); M.Set(Bn.Hips, k * 0.35, 0, 0); M.Set(Bn.Spine, k * 0.18, 0, 0); M.Set(Bn.Head, -k * 0.3, 0, 0); M.Set(Bn.ArmL, -1.5 * k, 0, B.ab * (1 - k)); M.Set(Bn.ArmR, -1.5 * k, 0, -B.ab * (1 - k)); M.Set(Bn.ForeL, -0.08, 0, 0); M.Set(Bn.ForeR, -0.08, 0, 0); return; }
            if (n == 2) { double q = S(T * 1.05); M.X(-q * 0.03); M.Set(Bn.Hips, 0, 0, 0); M.Set(Bn.Spine, 0, 0, -q * 0.26); M.Set(Bn.Chest, 0, 0, -q * 0.24); M.Set(Bn.Head, 0, 0, -q * 0.1); M.Set(Bn.ArmL, 0, 0, q < 0 ? B.ab + -q * 2.8 : B.ab); M.Set(Bn.ArmR, 0, 0, q > 0 ? -B.ab - q * 2.8 : -B.ab); M.Set(Bn.ForeL, -0.2, 0, 0); M.Set(Bn.ForeR, -0.2, 0, 0); return; }
            M.Z(-k * 0.12); M.Set(Bn.Hips, k * 0.95, 0, 0); M.Set(Bn.Spine, k * 0.5, 0, 0); M.Set(Bn.Chest, k * 0.35, 0, 0); M.Set(Bn.Head, k * 0.2, 0, 0); M.Set(Bn.ArmL, -2.9 + k * 1.3, 0, 0.12); M.Set(Bn.ArmR, -2.9 + k * 1.3, 0, -0.12); M.Set(Bn.ForeL, -0.06, 0, 0); M.Set(Bn.ForeR, -0.06, 0, 0);
        }
    }
}
