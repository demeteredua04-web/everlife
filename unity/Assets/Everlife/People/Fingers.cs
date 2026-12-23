using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;

namespace Everlife.People
{
    /// <summary>Body points of one finger: all of them, the tip, and the ten at the root.</summary>
    public sealed class Finger { public int[] all, root; public int tip; }
    /// <summary>Where a ring sits: middle, direction of the finger, radius, and the body points it moves with.</summary>
    public sealed class RingSpot { public double[] c, d; public double r; public int[] near; }

    /// <summary>
    /// Finds the fingers on the hand (fingers.ts). The point numbers are nearly the same for every body, so one search is enough: as in the
    /// original, the first body asked about decides. A newborn's fist gives no fingers; unlike the original such a result is not kept.
    /// </summary>
    public static class Fingers
    {
        static readonly List<Finger>[] Memo = new List<Finger>[2];
        /// <summary>Index, middle, ring and little finger. side: 'L' or 'R'.</summary>
        public static List<Finger> Of(BodyShape S, char side)
        {
            int k = side == 'L' ? 0 : 1; lock (Memo) if (Memo[k] != null) return Memo[k];
            var r = Search(S, side); if (r.Count < 4) return r; lock (Memo) return Memo[k] ?? (Memo[k] = r);
        }
        static List<Finger> Search(BodyShape S, char side)
        {
            const int Body = Shaping.Body; var h = S.J["hand" + side]; var f = S.J["fing" + side]; double l = Num.Hypot(f[0] - h[0], f[1] - h[1], f[2] - h[2]), u0 = (f[0] - h[0]) / l, u1 = (f[1] - h[1]) / l, u2 = (f[2] - h[2]) / l; var si = PeopleData.U8("si"); var rv = PeopleData.U16("b.rv"); var ix = PeopleData.U16("b.idx"); int bone = side == 'L' ? 9 : 12; var P = S.P;
            double T(int i) => (P[i * 3] - h[0]) * u0 + (P[i * 3 + 1] - h[1]) * u1 + (P[i * 3 + 2] - h[2]) * u2;
            double Z(Finger g) { double s = 0; foreach (int i in g.all) s += P[i * 3 + 2]; return s / g.all.Length; }
            var best = new List<Finger>(); Finger small = null; var par = new int[Body];
            int Find(int a) { int p = par[a]; while (p != par[p]) p = par[p]; par[a] = p; return p; }
            for (double c = 0.75; c < 1.2 && best.Count < 4; c += 0.03)
            {
                var keys = new List<int>(); for (int i = 0; i < Body; i++) { par[i] = -1; if (si[i * 4] == bone && T(i) > l * c) { par[i] = i; keys.Add(i); } }
                for (int i = 0; i < ix.Length; i += 3) { int a = rv[ix[i]], b = rv[ix[i + 1]], d = rv[ix[i + 2]]; if (a < Body && b < Body && par[a] >= 0 && par[b] >= 0) { int x = Find(a); par[x] = Find(b); } if (b < Body && d < Body && par[b] >= 0 && par[d] >= 0) { int x = Find(b); par[x] = Find(d); } }
                var groups = new Dictionary<int, List<int>>(); var order = new List<List<int>>(); foreach (int i in keys) { int r = Find(i); if (!groups.TryGetValue(r, out var g)) { groups[r] = g = new List<int>(); order.Add(g); } g.Add(i); }
                var L = order.Where(g => g.Count > 150).Select(g => { var s = g.OrderBy(T).ToArray(); return new Finger { all = g.ToArray(), tip = s[s.Length - 1], root = s.Take(10).ToArray() }; }).ToList();
                if (small == null && L.Count >= 2) { L = L.OrderBy(Z).ToList(); small = L[0]; }
                if (small != null && L.Count >= 3) { var M = L.Where(g => Array.IndexOf(g.all, small.tip) < 0).ToList(); if (M.Count >= 3) { best = M.OrderByDescending(Z).Take(3).ToList(); best.Add(small); } }
            }
            return best;
        }
        /// <summary>The place of a ring on finger n (0 index … 3 little finger), t of the way along it. Null if there is no such finger.</summary>
        public static RingSpot RingAt(BodyShape S, char side, int n, double t = 0.3)
        {
            var all = Of(S, side); if (n < 0 || n >= all.Count) return null; var F = all[n]; var P = S.P; var a = new double[3]; var b = new double[] { P[F.tip * 3], P[F.tip * 3 + 1], P[F.tip * 3 + 2] };
            foreach (int i in F.root) for (int k = 0; k < 3; k++) a[k] += (double)P[i * 3 + k] / F.root.Length; double L = Num.Hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]); var d = new[] { (b[0] - a[0]) / L, (b[1] - a[1]) / L, (b[2] - a[2]) / L }; var c = a; var near = new int[0];
            for (int it = 0; it < 2; it++)
            {
                near = F.all.Where(i => Math.Abs(d[0] * (P[i * 3] - a[0]) + d[1] * (P[i * 3 + 1] - a[1]) + d[2] * (P[i * 3 + 2] - a[2]) - t * L) < 0.09 * L).ToArray(); var lo = new double[] { 9, 9, 9 }; var hi = new double[] { -9, -9, -9 };
                foreach (int i in near) for (int k = 0; k < 3; k++) { lo[k] = Math.Min(lo[k], P[i * 3 + k]); hi[k] = Math.Max(hi[k], P[i * 3 + k]); } c = new[] { (lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, (lo[2] + hi[2]) / 2 }; if (it > 0) break;
                double e0 = b[0] - c[0], e1 = b[1] - c[1], e2 = b[2] - c[2], m = Num.Hypot(e0, e1, e2); d = new[] { e0 / m, e1 / m, e2 / m };
            }
            var rs = near.Select(i => { double q0 = P[i * 3] - c[0], q1 = P[i * 3 + 1] - c[1], q2 = P[i * 3 + 2] - c[2], s = q0 * d[0] + q1 * d[1] + q2 * d[2]; return Num.Hypot(q0 - s * d[0], q1 - s * d[1], q2 - s * d[2]); }).OrderBy(x => x).ToArray();
            int j = Js.Floor(rs.Length * 0.8); return new RingSpot { c = c, d = d, r = j < rs.Length ? rs[j] : 0.009, near = near };
        }
    }
}
