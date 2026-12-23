using System;
using System.Collections.Generic;
using Everlife.Geometry;

namespace Everlife.People
{
    public static partial class Sewing
    {
        internal const int HIP = 0, THL = 13, SHL = 14, THR = 16, SHR = 17;

        /// <summary>A skirt made of rings: falls from the waist over the hips, with folds. c0 colour, c1 pattern, c2 seam (linear RGB).</summary>
        public static MeshData Skirt(SkirtPart o, BodyShape S, Body B, double[] c0, double[] c1, double[] c2)
        {
            var J = S.J; double U = S.height / 1.72, foot = J["footL"][1] - 0.075 * U, waist = J["spine"][1] + 0.045 * U, y1 = foot + (waist - foot) * o.top, y0 = foot + (waist - foot) * o.hem, th = J["thighL"][1], hip = th, kn = J["shinL"][1], op = o.open; bool tight = o.tight != 0;
            const int R = 34; int C = o.folds > 22 ? 168 : 112; var H = Hang(B.L, B, hip + 0.1 * U, tight ? 0.3 : 0); double ease = (o.ease ?? 0.006) * U, depth = (o.depth ?? 0.012) * U; var M = new Mesher(R * C, R * C * 6);
            for (int i = 0; i < R; i++)
            {
                double t = (double)i / (R - 1), y = Lp(y1, y0, t), d = Math.Max(0, (hip + 0.06 * U - y) / U), cz = ZAt(B, Math.Max(y, hip - 0.12 * U)), tier = o.tiers != 0 ? Math.Floor(t * o.tiers * 0.999) : 0, tl = o.tiers != 0 ? t * o.tiers - tier : t, below = Sm(0, 0.5, d + 0.1 * t);
                double add = o.flare * U * d + (o.tiers != 0 ? 0.03 * U * tier + 0.022 * U * tl : 0) + (o.mermaid != 0 ? o.mermaid * U * Math.Pow(Sm(0.72, 1, t), 1.4) : 0), wh = 1 - Sm(th + 0.07 * U, th - 0.24 * U, y) * 0.94, ws = Sm(kn + 0.06 * U, kn - 0.16 * U, y) * (tight ? 0.75 : 0.42), wl = 1 - wh, edge = ((1 - t) * (y1 - y0)) / U * 0.2 + 0.0002, fold = o.sharp ? Sm(0, 0.18, t) : o.tiers != 0 ? 0.35 + tl : below;
                for (int j = 0; j < C; j++)
                {
                    double f = (double)j / C, a = op != 0 ? op + f * (Math.PI * 2 - 2 * op) * ((double)C / (C - 1)) : f * Math.PI * 2, ca = Math.Cos(a), sa = Math.Sin(a), r = At(H, B, a, y) + ease; if (tight) { double q = Math.Min(1, d * 4); r = Lp(r, Math.Max(r * 0.985, Hyp(sa * 0.165, ca * 0.12) * U), q * 0.75); }
                    r += add;
                    if (o.folds != 0) { double ph = a * o.folds + Math.Sin(a * 3) * (o.sharp ? 0 : 0.9), w = o.sharp ? Math.Abs(((ph / Math.PI) % 2 + 2) % 2 - 1) * 2 - 1 : Math.Sin(ph); r += depth * w * fold; }
                    double x = sa * r, z = cz + ca * r, sl = o.slit != 0 && t > 1 - o.slit ? Math.Max(0, 0.13 * (t - 1 + o.slit) / o.slit - Math.Abs(Math.Atan2(Math.Sin(a - 0.62), Math.Cos(a - 0.62)))) : 0;
                    double s = Cl(x / (0.11 * U) * 0.5 + 0.5); M.Bone(HIP, wh).Bone(THL, wl * s * (1 - ws)).Bone(SHL, wl * s * ws).Bone(THR, wl * (1 - s) * (1 - ws)).Bone(SHR, wl * (1 - s) * ws);
                    M.V(x, y, z, sa, 0, ca, sa, ca, y / U, 0, sl > 0 ? -1 : Math.Min(Math.Min(0.05, edge), op != 0 ? 0.0002 + Math.Min(j, C - 1 - j) * 0.001 : 1));
                }
            }
            M.Grid(R, C, 0, op == 0); return M.Done(c0, c1, c2);
        }

        /// <summary>Belt or waistband, with a buckle if metal is given (second mesh). geo: radius of the clothes underneath.</summary>
        public static List<MeshData> Belt(BodyShape S, Body B, double y, double h, double off, double[] c, double[] metal, Func<double, double> geo = null)
        {
            const int C = 72; double U = S.height / 1.72, sp = S.J["spine"][1], cz = ZAt(B, y), wh = Sm(sp + 0.09 * U, sp - 0.02 * U, y), ws = Sm(sp - 0.05 * U, sp + 0.06 * U, y); var M = new Mesher(4 * C, 3 * C * 6);
            double Rr(double a) => Math.Max(At(B.R, B, a, y), geo?.Invoke(a) ?? 0) + off * U;
            for (int i = 0; i < 4; i++) for (int j = 0; j < C; j++) { double a = ((double)j / C) * Math.PI * 2, dy = (i / 3.0 - 0.5) * h * U, r = Rr(a) - (i == 0 || i == 3 ? 0.002 * U : 0), sa = Math.Sin(a), ca = Math.Cos(a); M.Bone(HIP, wh).Bone(1, ws).V(sa * r, y + dy, cz + ca * r, sa, 0, ca, sa, ca, y / U, 0, 1); }
            M.Grid(4, C, 0); var o = new List<MeshData> { M.Done(c, c) }; if (metal == null) return o;
            var K = new Mesher(48, 144); double z = cz + Rr(0) + 0.002 * U, w = h * U * 0.72;
            for (int m = 0; m < 2; m++) for (int i = 0; i < 24; i++) { double k = m == 0 ? 1 : 0.66, a = (i / 24.0) * 6.2832, c4 = Math.Sign(Math.Cos(a)) * Math.Pow(Math.Abs(Math.Cos(a)), 0.45), s4 = Math.Sign(Math.Sin(a)) * Math.Pow(Math.Abs(Math.Sin(a)), 0.45); K.Bone(HIP, 0.7).Bone(1, 0.3).V(c4 * w * k, y + s4 * w * 0.82 * k, z, 0, 0, 1, 0, 1, 0, 0, 1); }
            for (int i = 0; i < 24; i++) { int b = (i + 1) % 24; K.Tri(i, b, i + 24); K.Tri(b, b + 24, i + 24); } o.Add(K.Done(metal, metal)); return o;
        }

        /// <summary>Shoe soles for both feet, from the outline of the foot. si: the body's skin indices; point: pointed toes.</summary>
        public static MeshData Sole(BodyShape S, byte[] si, double h, bool point, double[] c, double platform = 0)
        {
            const int C = 40; double U = S.height / 1.72, y1 = 0.028 * U; var M = new Mesher(2 * (5 * C + 1), 2 * (4 * C * 6 + C * 3)); var P = S.P; var o = new float[C];
            for (int side = 0; side < 2; side++)
            {
                int bone = side == 0 ? 15 : 18; double sg = side == 0 ? 1 : -1, zc = 0, xc = 0; int k = 0; var R = new float[C]; bool Skip(int i) => P[i * 3 + 1] > y1 || P[i * 3] * sg < 0 || si[i * 4] < 13;
                for (int i = 0; i < BodyVerts; i++) { if (Skip(i)) continue; zc += P[i * 3 + 2]; xc += P[i * 3]; k++; } zc /= k; xc /= k;
                for (int i = 0; i < BodyVerts; i++) { if (Skip(i)) continue; double x = P[i * 3] - xc, z = P[i * 3 + 2] - zc; int a = (int)(Math.Floor((Math.Atan2(x, z) / 6.28318 + 1) * C + 0.5) % C); R[a] = (float)Math.Max(R[a], Hyp(x, z)); }
                for (int r = 0; r < 2; r++) { Array.Copy(R, o, C); for (int q = 0; q < C; q++) { double u = (double)o[(q + 1) % C], v = o[(q + C - 1) % C]; R[q] = (float)(o[q] > 0 ? (u + o[q] * 2.0 + v) / 4 : (u + v) / 2); } }
                int at = M.Count;
                for (int row = 0; row < 5; row++)
                {
                    double y = row < 2 ? 0 : row == 2 ? h * 0.3 : h, w = row == 0 ? 0.9 : row == 1 ? 0.98 : row == 4 ? 0.8 : 1.03;
                    for (int q = 0; q < C; q++) { double a = ((double)q / C) * 6.28318, sa = Math.Sin(a), ca = Math.Cos(a), r = (R[q] + 0.005 * U) * w, x = sa * r, z = ca * r; if (point) { double t = Sm(0.045 * U, 0.125 * U, z); x = Lp(x, x * 0.35 + sg * 0.004 * U, t * 0.8); z += t * 0.03 * U; } M.Bone(bone, 1).V(xc + x, y * U + 0.0005, zc + z, sa, 0, ca, sa, ca, y, 1, 1); }
                }
                M.Grid(5, C, at); int c0 = M.Bone(bone, 1).V(xc, 0.0005, zc, 0, -1, 0, 0, 1, 0, 1, 1); for (int q = 0; q < C; q++) M.Tri(at + q, c0, at + (q + 1) % C);
            }
            return M.Done(c, c);
        }
    }
}
