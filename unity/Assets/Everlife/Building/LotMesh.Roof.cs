using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Building
{
    public static partial class LotMesh
    {
        /// <summary>Until the player chooses something else, a house has a gable roof.</summary>
        public static Roof RoofOf(Lot l) => l.roof ?? new Roof { kind = "nyereg", pattern = "cserep", color = "#a5583f", pitch = 0.6 };
        /// <summary>Roofs of all storeys (some may be empty). Churches have their own building instead.</summary>
        public static List<LevelMesh> Roofs(Lot l, Rooms rooms) { var r = new List<LevelMesh>(); if (l.wallH == 0) for (int n = 0; n < Lots.Levels(l); n++) r.Add(Roof(l, rooms, n)); return r; }

        struct Span4 { public int i0, i1, j0, j1; public bool alongX; }
        /// <summary>Roof over one storey: any floor plan, half a metre of eaves. Works on a grid of half cells.</summary>
        public static LevelMesh Roof(Lot l, Rooms rooms, int n)
        {
            var outp = new LevelMesh { level = n, offset = LevelOffset(l, n) }; var R = RoofOf(l); if (R.kind == "nincs") return outp; var ids = rooms.ids; double bas = WallHeight(l) + 0.075; // the wall must not poke through the tiles
            int w = l.size.w, d = l.size.d, S = Lots.Stride(l), z0 = n * S, W = 2 * w + 4, D = 2 * d + 4; int At(int i, int j) => j * W + i; var foot = new bool[W * D]; var up = new bool[W * D]; var reg = new bool[W * D]; var comp = new short[W * D]; bool any = false;
            for (int z = 0; z < d; z++) for (int x = 0; x < w; x++)
                {
                    int Z = z0 + z + S; bool cv = Lots.LevelOf(l, z0 + z) + 1 < Lots.Levels(l) && Lots.In(l, x, Z) && (l.tiles[Lots.Idx(l, x, Z)] != null || ids[Lots.Idx(l, x, Z)] > 0), f = !cv && ids[Lots.Idx(l, x, z0 + z)] > 0;
                    for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { int k = At(2 * x + 2 + a, 2 * z + 2 + b); if (cv) up[k] = true; if (f) foot[k] = true; } any |= f;
                }
            if (!any) return outp;
            for (int j = 1; j < D - 1; j++) for (int i = 1; i < W - 1; i++) if (!up[At(i, j)]) for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (foot[At(i + a, j + b)]) reg[At(i, j)] = true;
            // connected parts, each with its own ridge direction
            var boxes = new List<Span4>(); var st = new Stack<int>();
            for (int s = 0; s < W * D; s++)
            {
                if (!reg[s] || comp[s] != 0) continue; var b = new Span4 { i0 = int.MaxValue, i1 = -1, j0 = int.MaxValue, j1 = -1 }; short id = (short)(boxes.Count + 1); st.Push(s); comp[s] = id;
                void Go(int q) { if (reg[q] && comp[q] == 0) { comp[q] = id; st.Push(q); } }
                while (st.Count > 0) { int k = st.Pop(), i = k % W, j = k / W; b.i0 = Math.Min(b.i0, i); b.i1 = Math.Max(b.i1, i + 1); b.j0 = Math.Min(b.j0, j); b.j1 = Math.Max(b.j1, j + 1); Go(k - 1); Go(k + 1); Go(k - W); Go(k + W); }
                b.alongX = b.i1 - b.i0 >= b.j1 - b.j0 != R.turn; boxes.Add(b);
            }
            var rim = new List<Cell>(); if (R.kind == "kontyolt") for (int j = 0; j < D; j++) for (int i = 0; i < W; i++) if (!reg[At(i, j)] && !up[At(i, j)])
                        {
                            bool near = false; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (i + a >= 0 && j + b >= 0 && i + a < W && j + b < D && reg[At(i + a, j + b)]) near = true; if (near) rim.Add(new Cell(i, j));
                        }
            var memo = new Dictionary<double, double>(); // the key may repeat for half steps (chimneys); kept, because the original gets its chimney height that way
            double Hip(double i, double j) { double k = j * (W + 1) + i; if (memo.TryGetValue(k, out double m)) return m; m = 1e9; foreach (var c in rim) m = Math.Min(m, Math.Max(Math.Max(Math.Max(c.x - i, i - c.x - 1), Math.Max(c.z - j, j - c.z - 1)), 0)); if (m > 1e8) m = 1; return memo[k] = m; }
            // height at corner (a,b) of the half cell (i,j)
            double H(int i, int j, double a, double b)
            {
                if (R.kind == "lapos") return 0.16; var B = boxes[comp[At(i, j)] - 1]; if (R.kind == "kontyolt") return R.pitch * (Hip(i + a, j + b) - 1) * 0.5;
                double v = B.alongX ? j + b : i + a; if (R.kind == "felnyereg") return R.pitch * 0.55 * (v - (B.alongX ? B.j0 : B.i0) - 1) * 0.5;
                int C(int t) => B.alongX ? At(i, t) : At(t, j); int lo = B.alongX ? j : i, hi = lo; while (reg[C(lo - 1)]) lo--; while (reg[C(hi + 1)]) hi++; double L = up[C(lo - 1)] ? 1e9 : v - lo, G = up[C(hi + 1)] ? 1e9 : hi + 1 - v, m = Math.Min(L, G); return R.pitch * ((m > 1e8 ? 2 : m) - 1) * 0.5;
            }
            string pat = R.kind == "lapos" && (R.pattern == "cserep" || R.pattern == "hodfarku" || R.pattern == "nad" || R.pattern == "zsindely" || R.pattern == "pala") ? "lemez" : R.pattern, tile = Mats.Roof(pat, R.color), trim = Mats.DoubleSided("matt|#efe6d4"); var P = Batch.Rent();
            void Face(V3 a, V3 b, V3 c)
            { // the pattern always runs along the slope
                var n0 = (b - a).Cross(c - a).Normalized; if (n0.y < 0) { var t = a; a = c; c = t; n0 = -n0; } double hz = Js.Hypot(n0.x, n0.z); bool side = Math.Abs(n0.x) > Math.Abs(n0.z), flat = hz < 0.02;
                double U(V3 v) => flat ? v.x / 2 : (side ? v.z : v.x) / 2; double T(V3 v) => flat ? v.z / 2 : v.y / hz / 2; P.Tri(tile, a, b, c, U(a), T(a), U(b), T(b), U(c), T(c));
            }
            int Half(int i) => Js.Floor((i - 2) / 2.0);
            string WallMat(int i, int j, int di, int dj)
            { // the outside of the wall goes on up the gable
                int x = Half(i), z = z0 + Half(j); var w0 = di != 0 ? l.walls[Lots.WallKey('v', di > 0 ? x + 1 : x, z)] : l.walls[Lots.WallKey('h', x, dj > 0 ? z + 1 : z)]; if (w0 == null) return trim; bool b = di > 0 || dj > 0; return Mats.DoubleSided(Mats.Surface(b ? w0.patternB : w0.patternA, b ? w0.colorB : w0.colorA, false));
            }
            void Upright(string m, double ax, double az, double bx, double bz, double y0a, double y0b, double y1a, double y1b)
            {
                bool s = Math.Abs(ax - bx) > Math.Abs(az - bz); double ua = (s ? ax : az) / 2, ub = (s ? bx : bz) / 2; V3 A = new V3(ax, y0a, az), B = new V3(bx, y0b, bz), C = new V3(bx, y1b, bz), E = new V3(ax, y1a, az);
                P.Tri(m, A, B, C, ua, y0a / 2, ub, y0b / 2, ub, y1b / 2); P.Tri(m, A, C, E, ua, y0a / 2, ub, y1b / 2, ua, y1a / 2);
            }
            const double T0 = Lots.WallT - 0.004; double th = R.kind == "lapos" ? 0.24 : 0.13; var h = new double[4]; var c4 = new V3[4];
            for (int j = 1; j < D - 1; j++) for (int i = 1; i < W - 1; i++)
                {
                    if (!reg[At(i, j)]) continue; double X0 = i / 2.0 - 1, X1 = (i + 1) / 2.0 - 1, Z0 = z0 + j / 2.0 - 1, Z1 = z0 + (j + 1) / 2.0 - 1; h[0] = H(i, j, 0, 0) + bas; h[1] = H(i, j, 1, 0) + bas; h[2] = H(i, j, 1, 1) + bas; h[3] = H(i, j, 0, 1) + bas;
                    c4[0] = new V3(X0, h[0], Z0); c4[1] = new V3(X1, h[1], Z0); c4[2] = new V3(X1, h[2], Z1); c4[3] = new V3(X0, h[3], Z1);
                    if (Math.Abs(h[0] - h[2]) >= Math.Abs(h[1] - h[3])) { Face(c4[0], c4[1], c4[2]); Face(c4[0], c4[2], c4[3]); } else { Face(c4[0], c4[1], c4[3]); Face(c4[1], c4[2], c4[3]); }
                    for (int e = 0; e < 4; e++)
                    {
                        int di = e == 0 ? -1 : e == 1 ? 1 : 0, dj = e == 2 ? -1 : e == 3 ? 1 : 0, a = e == 1 ? 1 : e == 3 ? 3 : 0, b = e == 0 ? 3 : e == 2 ? 1 : 2, k = At(i + di, j + dj); V3 A = c4[a], B = c4[b];
                        if (!reg[k]) Upright(trim, A.x, A.z, B.x, B.z, h[a] - th, h[b] - th, h[a] + 0.012, h[b] + 0.012);
                        else if (di + dj > 0)
                        {
                            double op = H(i + di, j + dj, 0, 0) + bas, oq = (di != 0 ? H(i + di, j + dj, 0, 1) : H(i + di, j + dj, 1, 0)) + bas;
                            if (Math.Abs(op - h[a]) + Math.Abs(oq - h[b]) > 0.02) Upright(foot[At(i, j)] ? WallMat(i, j, di, dj) : trim, A.x, A.z, B.x, B.z, Math.Min(op, h[a]), Math.Min(oq, h[b]), Math.Max(op, h[a]), Math.Max(oq, h[b]));
                        }
                        bool open = !up[k] || l.walls[Lots.WallKey(di != 0 ? 'v' : 'h', Half(i) + (di > 0 ? 1 : 0), z0 + S + Half(j) + (dj > 0 ? 1 : 0))] == null;
                        if (foot[At(i, j)] && !foot[k] && open && (h[a] > bas - 0.07 || h[b] > bas - 0.07))
                        {
                            double Dn(double v, int q) => reg[k] ? Math.Min(v, v + (H(i + di, j + dj, q == 1 || q == 2 ? 1 : 0, q > 1 ? 1 : 0) + bas - v) * T0 * 2 - 0.004) : v; double ox = di * T0, oz = dj * T0, ya = Dn(h[a], a), yb = Dn(h[b], b);
                            Upright(WallMat(i, j, di, dj), A.x + ox, A.z + oz, B.x + ox, B.z + oz, bas - 0.09, bas - 0.09, Math.Max(bas - 0.09, ya), Math.Max(bas - 0.09, yb));
                        }
                    }
                }
            // a chimney above every fireplace
            foreach (var o in l.objects.Values)
            {
                if (Db.KindOf(o.defId) != "kandallo") continue; var c = Lots.Center(o); int lv = Lots.LevelOf(l, c.z), x = Js.Floor(c.x), z = Js.Floor(c.z) + (n - lv) * S; if (lv > n || !Lots.In(l, x, z)) continue; int i = Js.Floor(c.x * 2) + 2, j = Js.Floor((c.z - lv * S) * 2) + 2; if (!foot[At(i, j)]) continue;
                double y = bas + H(i, j, 0.5, 0.5), px = Math.Max(0.4, Math.Min(w - 0.4, c.x)), pz = z0 + j / 2.0 - 0.75, top = Math.Max(y + 0.9, bas + 1.5); P.Box("wall|tegla|#b0664a", 0.56, top - bas + 0.2, 0.56, px, (top + bas) / 2 - 0.1, pz); P.Box("matt|#d9cfbf", 0.68, 0.1, 0.68, px, top, pz); P.Box("matt|#a5583f", 0.3, 0.2, 0.3, px, top + 0.12, pz);
            }
            P.Finish(outp.pieces, true); return outp;
        }
    }
}
