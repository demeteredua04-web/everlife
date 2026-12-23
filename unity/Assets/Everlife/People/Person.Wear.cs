using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    public sealed partial class Person
    {
        static readonly Once<int[]> Skins = new Once<int[]>();

        /// <summary>The largest radius of a garment by direction and height, so that what is worn over it can go around it.</summary>
        sealed class Bulge
        {
            const int A = 40; readonly double H, cz; readonly Dictionary<int, double> m = new Dictionary<int, double>();
            static int Key(int a, int h) => h * A + (a % A + A) % A;
            public Bulge(MeshData g, double cz, double U)
            {
                H = 0.022 * U; this.cz = cz; var p = g.P; var ix = g.I; double[] ka = { 1, 0, 0, 0.5, 0, 0.5, 0.34 }, kb = { 0, 1, 0, 0.5, 0.5, 0, 0.33 }, kc = { 0, 0, 1, 0, 0.5, 0.5, 0.33 };
                for (int i = 0; i < ix.Length; i += 3) { int v0 = ix[i] * 3, v1 = ix[i + 1] * 3, v2 = ix[i + 2] * 3; for (int k = 0; k < 7; k++) { double a = ka[k], b = kb[k], c = kc[k]; Put(a * p[v0] + b * p[v1] + c * p[v2], a * p[v0 + 1] + b * p[v1 + 1] + c * p[v2 + 1], a * p[v0 + 2] + b * p[v1 + 2] + c * p[v2 + 2]); } }
            }
            void Put(double x, double y, double z) { int a = (int)Js.Round(Math.Atan2(x, z - cz) / (Math.PI * 2) * A), h = (int)Js.Round(y / H), k = Key(a, h); double r = Js.Hypot(x, z - cz); if (r > (m.TryGetValue(k, out var o) ? o : 0)) m[k] = r; }
            public double At(double ang, double y) { int a = (int)Js.Round(ang / (Math.PI * 2) * A), h = (int)Js.Round(y / H); double r = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (m.TryGetValue(Key(a + i, h + j), out var v) && v > r) r = v; return r; }
        }

        sealed partial class Maker
        {
            Dressed worn; List<Worn> layers; Sewing.Body Bd;
            void Layers() { worn = Clothes.Dress(a, outfit, stage, null, p.skinHex); layers = worn.wears.Cast<Worn>().Concat(worn.tights).ToList(); if (worn.tights.Any(w => w.sew != null) || worn.skirts.Count > 0 || worn.extras.Count > 0) Bd = Sewing.Sections(S, PeopleData.U8("si")); }
            /// <summary>Triangles of the body that no garment covers for certain. The rest is not drawn at all.</summary>
            int[] Uncovered()
            {
                var names = worn.wears.Select(w => w.piece.k).ToArray(); Array.Sort(names, StringComparer.Ordinal); string f = female ? "true" : "false";
                return Skins.Get(string.Join(",", names) + "/" + string.Join(",", worn.tights.Select(w => w.id + f)) + (worn.wears.Count > 0 ? "/" + string.Join(",", worn.wears.Where(w => w.shoe).Select(w => w.colors.Length < 2 ? "1" : "2")) : ""), () =>
                {
                    var rv = PeopleData.U16("b.rv"); var idx = PeopleData.U16("b.idx"); var D = new bool[M.N]; foreach (var w in layers) { var c = w is Wear x && !x.shoe ? Clothes.Inside(w, female) : Clothes.CoverOf(w, female); for (int v = 0; v < c.Length; v++) if (c[v] != 0) D[v] = true; }
                    var l = new List<int>(idx.Length); for (int i = 0; i < idx.Length; i += 3) if (!D[rv[idx[i]]] || !D[rv[idx[i + 1]]] || !D[rv[idx[i + 2]]]) { l.Add(idx[i]); l.Add(idx[i + 1]); l.Add(idx[i + 2]); } return l.ToArray();
                });
            }

            static double[] Lin(string h) => SkinPaint.Linear(h ?? "#ffffff");
            static int Rd(double v) => (int)Js.Round(v);
            /// <summary>Lays the lower edge of a top over the skirt it covers.</summary>
            void Lay(MeshData g, Bulge sk)
            {
                var q = g.P; var F = g.Get("aF"); double cz = J["hips"][2], top = J["hips"][1] + 0.2 * U; for (int i = 0; i < q.Length; i += 3)
                {
                    double x = q[i], y = q[i + 1], z = q[i + 2] - cz; if (y > top || Math.Abs(x) > 0.34 * U || F[i / 3 * 4 + 3] > 1.5) continue; double r = Js.Hypot(x, z), W = sk.At(Math.Atan2(x, z), y) + 0.007 * U; if (r >= W || W <= 0.01 * U || r < 0.02) continue;
                    double k = (r + (W - r) * Math.Min(1, (top - y) / (0.05 * U))) / r; q[i] = (float)(x * k); q[i + 2] = (float)(cz + z * k);
                }
            }

            void Wear()
            {
                var geos = new List<MeshData> { skin }; var own = new Dictionary<string, List<MeshData>>(StringComparer.Ordinal); void Keep(string id, MeshData g) { id = id.Split('#')[0]; if (!own.TryGetValue(id, out var l)) own[id] = l = new List<MeshData>(); l.Add(g); }
                double cz = J["hips"][2]; Bulge skirt = null; var items = outfit?.items ?? new List<OutfitItem>(); bool outer = worn.wears.Any(x => x.rank > 5);
                // ready-made clothes, from the inside out
                foreach (var w in worn.wears.OrderBy(x => x.rank))
                {
                    if (baby && w.shoe) continue; var cs = w.colors.Select(Lin).ToArray(); string pk = w.piece.k + ".p"; var pt = PeopleData.Has(pk) ? PeopleData.U8(pk) : null; bool cut = PeopleData.Has(w.piece.k + ".y"); var def = Db.Cloth[w.id]; var none = new double[] { 1, 1, 1 }; string slot = def?.slot;
                    bool plain = !w.shoe && Looks.Patterned(w.id) && items.FirstOrDefault(i => i.id == w.id)?.pat != "mintas"; string mat = Tint(w.piece.tex, w.shoe ? "cipo" : def != null && def.shiny ? "selyem" : "ruha", cut, Rd(w.rank) + 2 + (w.order > 1 ? 1 : 0), plain);
                    var g = Piece(w.id, w.piece, mat, new Opt { puff = w.puff, cut = cut, mask = w.id == "lepcsoshosszu" && outer ? null : Clothes.MaskFor(w, layers, female), rank = w.rank, skip = w.shoe && pt != null && def.parts.Count < 2 ? v => pt[v] == 1 : (Func<int, bool>)null, tint = i => { int k = pt != null ? pt[i] : 0; return k < cs.Length ? cs[k] : cs.Length > 0 ? cs[0] : none; } }).mesh; if (!w.shoe) geos.Add(g);
                    if (slot == "also" && Clothes.HasSkirt(w.id)) skirt = new Bulge(g, cz, U);
                    else if (skirt != null && slot == "felso" && w.rank > 4 && w.order > 1)
                    {
                        // the lower edge of a jacket or jumper stays outside a wide skirt
                        var q = g.P; double top = J["hips"][1] + 0.16 * U; for (int i = 0; i < q.Length; i += 3) { double x = q[i], y = q[i + 1], z = q[i + 2] - cz; if (y > top || Math.Abs(x) > 0.34 * U) continue; double r = Js.Hypot(x, z), W = skirt.At(Math.Atan2(x, z), y) + 0.007 * U; if (r >= W || W <= 0.01 * U || r < W - 0.16 * U || r < 0.02) continue; double k = (r + (W - r) * Math.Min(1, (top - y) / (0.05 * U))) / r; q[i] = (float)(x * k); q[i + 2] = (float)(cz + z * k); }
                    }
                }
                // sewn skirts
                foreach (var w in worn.skirts.OrderBy(x => x.rank))
                {
                    double[] c0 = Lin(w.colors[0]), c1 = Lin(w.Color(1) ?? w.colors[0]); var g = Sewing.Skirt(w.part, S, Bd, c0, c1, c1); if (w.rank > 5 && skirt != null) Lay(g, skirt);
                    Add(w.id, g, Fabrics.FabricMat(w.part.fab, w.pat ?? "sima", Rd(w.rank) + 2, w.part.trim != 0)); geos.Add(g); Keep(w.id, g); if (w.rank < 5) skirt = new Bulge(g, cz, U);
                }
                foreach (var w in worn.tights.Concat(worn.trims)) { if (baby && w.sew != null && !string.IsNullOrEmpty(w.sew.cut.shoe)) continue; var g = Snug(w, skirt); geos.Add(g); Keep(w.id, g); }
                Extras(geos, own);
            }

            // ---- garments made from the body's own surface ----
            float[] tP, tN;
            MeshData Snug(Tight w, Bulge skirt)
            {
                var F = Clothes.FineTight(w, female, detail >= 1 ? 3 : detail >= 0.5 ? 2 : 1); var r = PeopleData.U16("t.rv"); var sew = w.sew; bool shoe = sew != null && !string.IsNullOrEmpty(sew.cut.shoe); if (tP == null) { tP = Shaping.Expand(P, r); tN = Shaping.Expand(Shaping.Normals(P, PeopleData.U16("t.idx"), r), r); }
                int n = F.n; var q = new float[n * 3]; var nn = new float[n * 3]; var cu = new float[n * 4]; var ti = new float[n * 3]; double[] c0 = Lin(w.colors[0]), c1 = Lin(w.Color(1) ?? w.colors[0]); var K = Clothes.MaskFor(w, layers, female); Array.Copy(tP, q, tP.Length); Array.Copy(tN, nn, tN.Length);
                for (int i = 0; i < F.pa.Length; i++) { int s = F.pa[i] * 3, e = F.pb[i] * 3, o = (F.n0 + i) * 3; for (int d = 0; d < 3; d++) { q[o + d] = (float)(((double)q[s + d] + q[e + d]) / 2); nn[o + d] = (float)(((double)nn[s + d] + nn[e + d]) / 2); } }
                // cut away what lies under the layers above
                var over = w.trim || shoe ? new Tight[0] : worn.tights.Where(x => !(x.sheer > 0) && x.rank > w.rank && x.rank < 7).ToArray(); bool tucked = worn.skirts.Count > 0 && !w.trim && w.rank < 4 && sew != null && sew.cut.hem.HasValue;
                for (int i = 0; i < n; i++)
                {
                    double ct = F.cut[i], x = F.pos[i * 3], y = F.pos[i * 3 + 1], z = F.pos[i * 3 + 2]; foreach (var t in over) ct = Math.Min(ct, 0.12 - t.cut(x, y, z)); if (tucked && y < 2.2 && Math.Abs(x) < 2.2) ct = Math.Min(ct, y - 1.5);
                    cu[i * 4] = (float)(ct * 0.012); for (int d = 0; d < 3; d++) { q[i * 3 + d] = (float)(q[i * 3 + d] + nn[i * 3 + d] * w.puff * U); ti[i * 3 + d] = (float)c0[d]; cu[i * 4 + 1 + d] = (float)c1[d]; }
                }
                var fr = sew != null ? Sewing.Sew(sew, F, q, nn, S, Bd) : null; if (fr?.fold != null) for (int i = 0; i < n; i++) foreach (var t in over) { double k = Math.Max(0, Math.Min(1, (0.12 - t.cut(F.pos[i * 3], F.pos[i * 3 + 1], F.pos[i * 3 + 2])) / 0.6)); fr.fold[i * 4 + 1] *= (float)k; } // smooth where the next garment lies on top if (!w.trim && !shoe) Seat(q, F.near, K, w.rank);
                string id = w.id + (female ? "true" : "false") + (detail >= 1 ? "" : detail >= 0.5 ? "|2" : "|1"); var g = new MeshData { P = q, N = nn, UV = F.uv }; g.Set("aTint", ti, 3); g.Set("aCut", cu, 4); g.Set("si", FineBones(F, id, false), 4); g.Set("sw", FineBones(F, id, true), 4);
                if (fr != null) { var tw = new float[n * 3]; for (int i = 0; i < n; i++) for (int d = 0; d < 3; d++) tw[i * 3 + d] = (float)c1[d]; g.Set("aTwo", tw, 3); g.Set("aF", fr.aF, 4); g.Set("aRib", fr.rib, 1); if (fr.fold != null) g.Set("aFold", fr.fold, 4); }
                else if (w.sheer > 0) { var one = new float[n * 4]; for (int i = 0; i < one.Length; i++) one[i] = 1; g.Set("aTwo", ti, 3); g.Set("aF", one, 4); g.Set("aRib", new float[n], 1); }
                var l = new List<int>(F.idx.Length); var H = K.hide; var ne = F.near; bool Gone(int v) => ne[v] >= 0 && H[ne[v]] != 0; for (int i = 0; i < F.idx.Length; i += 3) { int v0 = F.idx[i], v1 = F.idx[i + 1], v2 = F.idx[i + 2]; if (w.trim || !(Gone(v0) && Gone(v1) && Gone(v2))) { l.Add(v0); l.Add(v1); l.Add(v2); } } g.I = l.ToArray();
                if (sew != null && skirt != null && w.rank > 4 && sew.cut.hem.HasValue && sew.cut.hem < 1.4) Lay(g, skirt); if (sew != null) { g.N = Sewing.SmoothNormals(F, q, g.I); if (fr.alt != null && (Sewing.Folds || !string.IsNullOrEmpty(w.pat))) Sewing.Unseam(g, fr.alt); }
                Add(w.id, g, sew != null ? Fabrics.FabricMat(sew.fab, w.pat ?? "sima", Rd(w.rank) + (w.trim ? 3 : 2), sew.trim != 0, sew.rib != 0 || sew.cuff != 0 || sew.legCuff != 0) : w.sheer > 0 ? Fabrics.FabricMat("harisnya", "sima", 2, false, false, w.sheer) : Tint(w.tex, "ruha", true, Rd(w.rank) + 2, false));
                if (shoe) { string sh = sew.cut.shoe; Add(w.id + "/talp", Sewing.Sole(S, PeopleData.U8("si"), sew.sole ?? 0.01, sh == "hegyes", sh == "belelt" || sh == "papucs" ? new[] { c1[0] * 0.8, c1[1] * 0.8, c1[2] * 0.8 } : Lin("#2a211c")), Fabrics.FabricMat("bor", "sima", 4)); }
                return g;
            }

            // ---- buttons, belts, headwear, vestments, jewels ----
            void Extras(List<MeshData> geos, Dictionary<string, List<MeshData>> own)
            {
                foreach (var e in worn.extras)
                {
                    var b = Wardrobe.Sewing[e.id].Parts[0]; var cut = (b as SewnPart)?.cut; string slot = Db.Cloth[e.id].slot; var under = new List<MeshData> { skin }; if (own.TryGetValue(e.id, out var mine)) under.AddRange(mine);
                    foreach (var t in Trims.Extras(e.kinds, e.colors, e.id, under, S, Bd, slot, cut?.open ?? 0, cut?.hem ?? 1)) { bool satin = t.cloth == "szaten"; Add(e.id + "/" + (t.kind ?? "szegely"), t.g, !string.IsNullOrEmpty(t.cloth) ? Fabrics.FabricMat(satin ? "szaten" : b.fab, satin ? "sima" : e.pat ?? "sima", slot == "kabat" ? 11 : 6) : Trims.TrimMat(t.c, t.kind, slot == "also" ? -520 : -900)); }
                }
                foreach (var i in hats)
                {
                    string c0 = i.colors[0], c1 = i.colors.Count > 1 ? i.colors[1] : c0; if (i.id == "hajmasni") { Add(i.id, Trims.HairBow(S, HM), Trims.TrimMat(c0, "anyag")); continue; }
                    foreach (var t in Trims.Headwear(i.id, S, HM, geos, Lin(c0), Lin(c1))) Add(i.id, t.g, Fabrics.FabricMat(t.fab, i.pat ?? "sima", 9, false, t.rib));
                }
                if (baby) return; if (!string.IsNullOrEmpty(a.vest)) foreach (var t in Vestments.Make(a.vest, geos.ToList(), S, HM)) { Add("papi", t.mesh, t.material); geos.Add(t.mesh); }
                var j = a.jewel; if (j != null || !string.IsNullOrEmpty(a.stole)) foreach (var t in Jewels.Jewel(j?.style ?? "nincs", j?.color ?? "#d9b45a", geos, J, U, Bn.Chest, Bn.Hips, a.stole, S, j, PeopleData.U8("si"))) Add("ekszer", t.mesh, t.material);
                if (j != null && !string.IsNullOrEmpty(j.ring) && j.ring != "nincs") foreach (var t in Jewels.Rings(j.ring, j.color, S))
                    {
                        int n = t.mesh.VertexCount; var x = Add("gyuru", t.mesh, t.material); x.part.near = t.near; x.morphs = All6().Select(D => { double v0 = 0, v1 = 0, v2 = 0; foreach (int i in t.near) { v0 += (double)D[i * 3] / t.near.Length; v1 += (double)D[i * 3 + 1] / t.near.Length; v2 += (double)D[i * 3 + 2] / t.near.Length; } var o = new float[n * 3]; for (int i = 0; i < n; i++) { o[i * 3] = (float)v0; o[i * 3 + 1] = (float)v1; o[i * 3 + 2] = (float)v2; } return o; }).ToArray();
                    }
            }
        }
    }
}
