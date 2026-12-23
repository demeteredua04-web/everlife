using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Everlife.Core
{
    /// <summary>
    /// Small helpers that behave exactly like their JavaScript counterparts, so the C# rules give the same
    /// results as the original browser game (this is what the parity tests rely on).
    /// </summary>
    public static class Js
    {
        static readonly Random Sys = new Random();
        /// <summary>Math.random. Tests replace it with a seeded generator.</summary>
        public static Func<double> Random = () => Sys.NextDouble();
        /// <summary>Date.now.</summary>
        public static Func<long> NowMs = () => (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;

        public static int Floor(double v) => (int)Math.Floor(v);
        public static int Ceil(double v) => (int)Math.Ceiling(v);
        public static double Round(double v) { double f = Math.Floor(v); return v - f >= 0.5 ? f + 1 : f; }
        public static double Clamp(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Fixed(double v, int digits)
        {   // like toFixed: rounds the exact value of v (the product is split into halves so that nothing is lost)
            double p = Math.Pow(10, digits), a = Math.Abs(v), x = a * p, c = 134217729 * a, ah = c - (c - a), al = a - ah; c = 134217729 * p; double ph = c - (c - p), pl = p - ph, e = al * pl - (x - ah * ph - al * ph - ah * pl), n = Math.Floor(x);
            if (x - n - 0.5 + e >= 0) n++; n /= p; return v < 0 ? -n : n;
        }

        public static double Hypot(double x, double y)
        {
            x = Math.Abs(x); y = Math.Abs(y);
            double max = Math.Max(x, y); if (max == 0) return 0;
            double sum = 0, comp = 0;
            double n = x / max, s = n * n - comp, p = sum + s; comp = p - sum - s; sum = p;
            n = y / max; s = n * n - comp; p = sum + s; sum = p;
            return Math.Sqrt(sum) * max;
        }

        public static T Pick<T>(IList<T> a, Func<double> r = null) => a[Floor((r ?? Random)() * a.Count)];

        static int uidN;
        public static void ResetUid() => uidN = 0;
        public static string Uid(string p = "x") => p + Base36(NowMs()) + Base36(uidN++) + Base36(Floor(Random() * 1296));
        static string Base36(long v)
        {
            if (v == 0) return "0"; var s = new StringBuilder();
            while (v > 0) { s.Insert(0, "0123456789abcdefghijklmnopqrstuvwxyz"[(int)(v % 36)]); v /= 36; }
            return s.ToString();
        }

        /// <summary>Repeatable random numbers (mulberry32).</summary>
        public static Func<double> Rng(uint seed)
        {
            uint a = seed;
            return () =>
            {
                unchecked
                {
                    a += 0x6d2b79f5; uint t = a;
                    t = (t ^ (t >> 15)) * (t | 1);
                    t ^= t + (t ^ (t >> 7)) * (t | 61);
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            };
        }

        /// <summary>Hungarian number format: groups of three from five digits up.</summary>
        public static string Fmt(double n)
        {
            double r = Round(n); bool neg = r < 0; string s = Math.Abs(r).ToString("0", CultureInfo.InvariantCulture);
            if (s.Length > 4) for (int i = s.Length - 3; i > 0; i -= 3) s = s.Insert(i, "\u00a0");
            return neg ? "-" + s : s;
        }

        public static double Smooth(double a, double b, double v) { double t = Clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); }
        /// <summary>FNV-1a, the same numbers as hashStr in the browser game.</summary>
        public static uint HashStr(string s) { unchecked { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return h; } }

        // ---- colours ----
        public static void HexToRgb(string h, out int r, out int g, out int b)
        {
            int n = int.Parse(h.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture); r = (n >> 16) & 255; g = (n >> 8) & 255; b = n & 255;
        }
        public static string RgbToHex(double r, double g, double b)
        {
            string C(double v) => ((int)Round(Clamp(v, 0, 255))).ToString("x2", CultureInfo.InvariantCulture);
            return "#" + C(r) + C(g) + C(b);
        }
        public static string MixHex(string a, string b, double t)
        {
            HexToRgb(a, out int r0, out int g0, out int b0); HexToRgb(b, out int r1, out int g1, out int b1);
            return RgbToHex(Lerp(r0, r1, t), Lerp(g0, g1, t), Lerp(b0, b1, t));
        }
        public static string Shade(string h, double k) => k < 0 ? MixHex(h, "#000000", -k) : MixHex(h, "#ffffff", k);

        // ---- Array.sort ----
        /// <summary>
        /// Stable sort. Short lists follow V8's binary insertion step by step, so even "random" comparers
        /// use up the same amount of random numbers as in the browser.
        /// </summary>
        public static List<T> Sort<T>(List<T> a, Func<T, T, double> cmp)
        {
            int n = a.Count; if (n < 2) return a;
            if (n >= 64) { var l = a.OrderBy(x => x, new Cmp<T>(cmp)).ToList(); a.Clear(); a.AddRange(l); return a; }
            int run = n < 8 ? 1 : 2; if (run == 2) { bool desc = cmp(a[1], a[0]) < 0; T prev = a[1]; for (int i = 2; i < n; i++) { double o = cmp(a[i], prev); if (desc ? o >= 0 : o < 0) break; prev = a[i]; run++; } if (desc) a.Reverse(0, run); }
            for (int start = run; start < n; start++)
            {
                T pivot = a[start]; int left = 0, right = start;
                while (left < right) { int mid = left + ((right - left) >> 1); if (cmp(pivot, a[mid]) < 0) right = mid; else left = mid + 1; }
                for (int p = start; p > left; p--) a[p] = a[p - 1]; a[left] = pivot;
            }
            return a;
        }
        sealed class Cmp<T> : IComparer<T> { readonly Func<T, T, double> f; public Cmp(Func<T, T, double> f) { this.f = f; } public int Compare(T x, T y) => Math.Sign(f(x, y)); }
    }

    public interface IMap { Type ValueType { get; } void SetRaw(string k, object v); IEnumerable<KeyValuePair<string, object>> Raw(); int Count { get; } }

    /// <summary>
    /// Works like a plain JavaScript object: keeps insertion order, reading a missing key gives the default value,
    /// and looping goes over a snapshot, so items may be removed or added meanwhile.
    /// </summary>
    public sealed class Map<V> : IMap, IEnumerable<KeyValuePair<string, V>>
    {
        readonly Dictionary<string, int> ix = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly List<string> keys = new List<string>(); readonly List<V> vals = new List<V>();
        string[] ks; V[] vs;
        public int Count => keys.Count;
        public V this[string k]
        {
            get => k != null && ix.TryGetValue(k, out int i) ? vals[i] : default;
            set { if (ix.TryGetValue(k, out int i)) { vals[i] = value; vs = null; } else { ix[k] = keys.Count; keys.Add(k); vals.Add(value); ks = null; vs = null; } }
        }
        public V Get(string k, V otherwise) => k != null && ix.TryGetValue(k, out int i) ? vals[i] : otherwise;
        public bool Has(string k) => k != null && ix.ContainsKey(k);
        public void Add(string k, V v) => this[k] = v;
        public bool Remove(string k)
        {
            if (k == null || !ix.TryGetValue(k, out int i)) return false;
            keys.RemoveAt(i); vals.RemoveAt(i); ix.Remove(k); for (int j = i; j < keys.Count; j++) ix[keys[j]] = j; ks = null; vs = null; return true;
        }
        public string[] Keys => ks ?? (ks = keys.ToArray());
        public V[] Values => vs ?? (vs = vals.ToArray());
        public Map<V> Clone() { var m = new Map<V>(); for (int i = 0; i < keys.Count; i++) m[keys[i]] = vals[i]; return m; }
        public IEnumerator<KeyValuePair<string, V>> GetEnumerator() { var k = Keys; var v = Values; for (int i = 0; i < k.Length; i++) yield return new KeyValuePair<string, V>(k[i], v[i]); }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        Type IMap.ValueType => typeof(V);
        void IMap.SetRaw(string k, object v) => this[k] = v == null ? default : (V)v;
        IEnumerable<KeyValuePair<string, object>> IMap.Raw() { foreach (var p in this) yield return new KeyValuePair<string, object>(p.Key, p.Value); }
    }
}
