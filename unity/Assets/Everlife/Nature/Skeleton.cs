using System;
using System.Collections.Generic;
using Everlife.Geometry;

namespace Everlife.Nature
{
    /// <summary>
    /// Branches that grow towards free space: points of light fill the crown, every point pulls the nearest twig towards it and goes out when a twig arrives ("space colonisation").
    /// Thickness follows from the number of twigs a branch carries.
    /// </summary>
    public sealed class Skeleton
    {
        /// <summary>One bulge of the crown.</summary>
        public struct Lobe { public V3 c, r; public Lobe(V3 c, V3 r) { this.c = c; this.r = r; } /// <summary>0 in the middle, 1 on the surface.</summary>
            public double Out(V3 p) { double x = (p.x - c.x) / r.x, y = (p.y - c.y) / r.y, z = (p.z - c.z) / r.z; return Math.Sqrt(x * x + y * y + z * z); } }
        public readonly List<V3> at = new List<V3>(); public readonly List<int> from = new List<int>(); public List<Lobe> lobes; public double[] thick; public int[] kids, twigs, limb; public double[] along;
        public int Add(V3 p, int parent) { at.Add(p); from.Add(parent); return at.Count - 1; }

        /// <summary>lights: how many points; step: length of a growing step; near: a twig this near puts the light out; lift: pull upwards.</summary>
        public void Grow(ref Dice d, int lights, double step, double near, double lift, double shell, int rounds = 120)
        {
            double all = 0; foreach (var l in lobes) all += l.r.x * l.r.y * l.r.z; var p = new List<V3>(); foreach (var l in lobes) { int n = (int)(lights * l.r.x * l.r.y * l.r.z / all); for (int i = 0; i < n; i++) { var b = d.Dir * Math.Pow(d.In(shell, 1), 0.5); p.Add(new V3(l.c.x + b.x * l.r.x, l.c.y + b.y * l.r.y, l.c.z + b.z * l.r.z)); } }
            int m = p.Count, seen = 0; var best = new double[m]; var who = new int[m]; for (int i = 0; i < m; i++) best[i] = 1e9; var pull = new Dictionary<int, V3>(); var stuck = new HashSet<long>();
            for (int round = 0; round < rounds && m > 0; round++)
            {
                for (int k = seen; k < at.Count; k++) { var q = at[k]; for (int i = 0; i < m; i++) { double x = p[i].x - q.x, y = p[i].y - q.y, z = p[i].z - q.z, e = x * x + y * y + z * z; if (e < best[i]) { best[i] = e; who[i] = k; } } } seen = at.Count;
                pull.Clear(); for (int i = m - 1; i >= 0; i--) { if (best[i] < near * near) { m--; p[i] = p[m]; best[i] = best[m]; who[i] = who[m]; continue; } pull.TryGetValue(who[i], out var v); pull[who[i]] = v + (p[i] - at[who[i]]).Normalized; }
                foreach (var g in pull) { var old = from[g.Key] >= 0 ? (at[g.Key] - at[from[g.Key]]).Normalized : V3.Up; var v = (g.Value.Normalized + old * 0.45 + new V3(0, lift, 0) + d.Ball * 0.22).Normalized; var q = at[g.Key] + v * step; long key = ((long)g.Key << 32) ^ ((long)Math.Round(v.x * 6) * 49 + (long)Math.Round(v.y * 6) * 7 + (long)Math.Round(v.z * 6) + 100000); if (!stuck.Add(key)) continue; Add(q, g.Key); }
                if (at.Count == seen) break;
            }
        }
        /// <summary>Works out thickness (tip and foot given), number of twigs behind each point, main limb and distance from the trunk.</summary>
        public void Measure(double tip, double foot, int trunk, double power = 2.35)
        {
            int n = at.Count; thick = new double[n]; kids = new int[n]; twigs = new int[n]; limb = new int[n]; along = new double[n]; var sum = new double[n]; for (int i = n - 1; i >= 0; i--) { if (kids[i] == 0) { sum[i] = Math.Pow(tip, power); twigs[i] = 1; } if (from[i] >= 0) { sum[from[i]] += sum[i]; kids[from[i]]++; twigs[from[i]] += twigs[i]; } }
            double most = 0; for (int i = 0; i < n; i++) if (from[i] < 0) most = Math.Max(most, sum[i]); double big = Math.Pow(most, 1 / power), k = (foot - tip) / Math.Max(1e-6, big - tip); for (int i = 0; i < n; i++) thick[i] = tip + (Math.Pow(sum[i], 1 / power) - tip) * k; int next = 1; for (int i = 0; i < n; i++) { int f = from[i]; if (f < 0 || i < trunk) { limb[i] = 0; along[i] = 0; continue; } limb[i] = limb[f] == 0 ? next++ : limb[f]; along[i] = along[f] + (at[i] - at[f]).Length; }
        }
        /// <summary>Takes the corners out of the branches.</summary>
        public void Smooth(int times, int keep) { for (int t = 0; t < times; t++) { var c = new V3[at.Count]; var w = new int[at.Count]; for (int i = 0; i < at.Count; i++) if (from[i] >= 0) { c[from[i]] += at[i]; w[from[i]]++; } for (int i = keep; i < at.Count; i++) if (w[i] > 0 && from[i] >= 0) at[i] = at[i] * 0.5 + (c[i] / w[i] + at[from[i]]) * 0.25; } }
        /// <summary>Openness to the sky: dark deep inside the crown and below it.</summary>
        public double Open(V3 p) { double deep = 0; foreach (var l in lobes) deep = Math.Max(deep, 1 - l.Out(p)) + 0.12 * Math.Max(0, 1 - l.Out(p)); return Math.Max(0.12, 1 - 0.95 * Math.Pow(Math.Min(1, deep * 1.25), 0.75)); }
        /// <summary>Which way is out of the crown here.</summary>
        public V3 Outward(V3 p, V3 middle) { double best = 1e9; var o = V3.Up; foreach (var l in lobes) { double k = l.Out(p); if (k < best) { best = k; o = new V3((p.x - l.c.x) / (l.r.x * l.r.x), (p.y - l.c.y) / (l.r.y * l.r.y), (p.z - l.c.z) / (l.r.z * l.r.z)).Normalized; } } return (o * 0.7 + (p - middle).Normalized * 0.45).Normalized; }
        /// <summary>Every branch from its fork to its tip as one piece.</summary>
        public IEnumerable<List<int>> Chains(double thinnest)
        {
            var main = new int[at.Count]; for (int i = 0; i < main.Length; i++) main[i] = -1; for (int i = 1; i < at.Count; i++) { int f = from[i]; if (f >= 0 && (main[f] < 0 || thick[i] > thick[main[f]])) main[f] = i; }
            for (int i = 0; i < at.Count; i++) { int f = from[i]; if (f >= 0 && main[f] == i) continue; var l = new List<int>(); if (f >= 0) l.Add(f); for (int k = i; k >= 0; k = main[k]) { if (thick[k] < thinnest && l.Count > 1) break; l.Add(k); } if (l.Count > 1 && thick[l[1]] >= thinnest) yield return l; }
        }
    }
}
