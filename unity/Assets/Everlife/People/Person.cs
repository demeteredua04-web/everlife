using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // A complete person: body, face, hair, clothes, jewels (the building half of HumanCharacter in src/render/character.ts).
    //   Person.cs        body, eyes, teeth, lashes, brows, hair, beard, glasses, and what keeps a person together
    //   Person.Wear.cs   everything worn, from the inside out
    //   Person.Props.cs  things held in the hands or standing in front of them
    // The living half (posture, blinking, glances) is Rig in Motion.Live.cs; the blanket is Blanket; the skin picture is SkinPaint.
    //
    // MATERIAL NAMES of the parts made here (exact settings: SHADERS.md):
    //   bor                                    skin: colour Person.skinColor, picture SkinPaint.Take(...)
    //   szem|#rrggbb                           eyeballs with an iris of this colour (SkinPaint.Iris)
    //   fog                                    teeth and gums, picture "fog"
    //   szemuveg|picture                       glasses, see-through
    //   pilla|#rrggbb                          eyelashes
    //   haj                                    hair and moustache (SHADERS-hair.md)
    //   festett|picture|kind|cut|order|plain   ready-made clothes, brows, beards: grey picture times vertex colour aTint. kind = ruha, selyem, cipo, haj, szor;
    //                                          cut = 1: aCut trims the edge; order = layer, depth offset -60 * order; plain = 1: weave only, no pattern. No picture: "-"
    //   szovet|…  trim|…  papi|…  ekszer-…  gyuru-…  stola     see Fabrics.cs, Trims.cs, Vestments.cs, Jewel.Pieces.cs
    //
    // VERTEX DATA: Extra "si" (4 bone numbers: Skeleton.Bones, then 19 left eye, 20 right eye) and "sw" (4 weights, 0 … 1), "aTint" (3, linear), "aCut" (4),
    // and for sewn clothes "aTwo", "aF", "aRib". Arrays may be shared between people: never change them in place.

    /// <summary>One mesh of a person. morphs: movements of the vertices (3 per vertex) for Rig.Face, in its order: blink, smile, sad, open mouth, then grip left and right (body and rings only).</summary>
    public sealed class PersonPart
    {
        public string name; public Part part; public float[][] morphs; public bool shadow = true; /// <summary>Too small to be seen from afar: teeth, lashes.</summary>
        public bool fine;
        public MeshData mesh => part.mesh; public string material => part.material;
    }

    /// <summary>
    /// A finished person. Build may run on any thread and for several people at once; the result is not changed afterwards.
    /// Nobody is ever built without clothes: Clothes.Dress always adds a bottom layer, and an error anywhere means no person at all, never one with pieces missing.
    /// </summary>
    public sealed partial class Person
    {
        public BodyShape shape; public List<PersonPart> parts = new List<PersonPart>(); public string stage, key; public bool baby;
        /// <summary>Total height in metres; size compared with an adult of 1.72 m; how far the arms hang from the body.</summary>
        public double height, scale, ab;
        /// <summary>Skin tone, and the colour of the skin material (linear, may exceed 1).</summary>
        public string skinHex; public double[] skinColor;
        public int Triangles { get { int n = 0; foreach (var p in parts) n += p.mesh.TriangleCount; return n; } }
        string shapeKey, hairKey; MeshData hair;

        /// <summary>
        /// Makes a person. stage: life stage; outfit: which of the appearance's outfits (Names.Outfits); before: the same person's earlier look, so that body and hair
        /// can be kept if they did not change (the same object is returned if nothing did). noGlasses: in bed, in the bath.
        /// detail: 1 = everything as in the original at its best; less gives fewer locks of hair and lashes and simpler edges on tight clothes, about 0.4 is meant for phones.
        /// hairDetail: hair alone (the browser game draws people with 0.68, and only the mirror and portraits with 1).
        /// </summary>
        public static Person Build(Appearance a, string stage, string outfit, bool pregnant = false, double detail = 1, double? hairDetail = null, Person before = null, bool noGlasses = false)
        {
            var o = a.outfits?[outfit]; double hd = hairDetail ?? detail; string key = Json.Write(new List<object> { a.baseBody, a.presets, a.morphs, a.sculpt, a.skin, a.eyeColor, a.hair, a.facialHair, a.makeup, noGlasses ? null : a.glasses, a.jewel, a.stole, a.vest, a.under, a.height, o, stage, pregnant, detail, hd });
            if (before != null && before.key == key) return before; return new Maker(a, o, stage, pregnant, detail, hd, before, noGlasses, key).Make();
        }
        /// <summary>Reads everything the builders share, so that later calls from several threads only read. Build does it by itself.</summary>
        public static void Prepare() => Warm.Up();

        /// <summary>Gives the skeleton this body. Call on the thread that updates the rig; returns the measures for hugs and tables.</summary>
        public Girth Fit(Rig rig) { rig.Fit(shape.J, shape.height, shape.head, ab, baby); return rig.Measure(shape); }
        /// <summary>The blanket over a lying person, for Rig.CoverVersion (see Blanket).</summary>
        public MeshData Drape(Rig rig) => Blanket.Drape(rig, shape, parts.Select(p => p.part).ToList(), rig.CoverY);

        // ---- constant data of the vertices, shared by everyone ----
        static readonly Once<float[]> Floats = new Once<float[]>(); static readonly Once<int[]> Ints = new Once<int[]>();
        static float[] Uv(string k) => Floats.Get(k, () => { var u = PeopleData.I16(k); var o = new float[u.Length]; for (int i = 0; i < u.Length; i++) o[i] = (float)(u[i] / 8192.0); return o; });
        static int[] Index(string k) => Ints.Get(k, () => { var u = PeopleData.U16(k); var o = new int[u.Length]; for (int i = 0; i < u.Length; i++) o[i] = u[i]; return o; });
        static float[] BodyBones(string rk, bool weight) => Floats.Get(rk + (weight ? "#w" : "#i"), () => { var rv = PeopleData.U16(rk); var s = PeopleData.U8(weight ? "sw" : "si"); var o = new float[rv.Length * 4]; for (int i = 0; i < rv.Length; i++) for (int k = 0; k < 4; k++) o[i * 4 + k] = weight ? s[rv[i] * 4 + k] / 255f : s[rv[i] * 4 + k]; return o; });
        static float[] FineBones(Fine F, string id, bool weight) => Floats.Get("t#" + id + (weight ? "#w" : "#i"), () => { var s = weight ? F.sw : F.si; var o = new float[s.Length]; for (int i = 0; i < o.Length; i++) o[i] = weight ? s[i] / 255f : s[i]; return o; });
        /// <summary>Weights of a fitted piece: a mixture of those of its three carrying points.</summary>
        static float[] PieceBones(PieceRef p, bool weight) => Floats.Get(p.k + (weight ? "#w" : "#i"), () =>
        {
            var rv = PeopleData.U16(p.k + ".rv"); var r = PeopleData.U16(p.k + ".r"); var w = PeopleData.I16(p.k + ".w"); var si = PeopleData.U8("si"); var sw = PeopleData.U8("sw"); int n = r.Length / 3; var src = new int[n * 4];
            var bone = new int[12]; var wt = new double[12];
            for (int i = 0; i < n; i++)
            {
                int c = 0; for (int k = 0; k < 3; k++) { int v = r[i * 3 + k]; double x = Math.Max(0, (int)w[i * 3 + k]); for (int q = 0; q < 4; q++) { double y = sw[v * 4 + q] * x; if (y == 0) continue; int b = si[v * 4 + q], j = 0; while (j < c && bone[j] != b) j++; if (j == c) { bone[c] = b; wt[c++] = 0; } wt[j] += y; } }
                for (int j = 1; j < c; j++) { int b = bone[j]; double x = wt[j]; int m = j; while (m > 0 && wt[m - 1] < x) { bone[m] = bone[m - 1]; wt[m] = wt[m - 1]; m--; } bone[m] = b; wt[m] = x; }
                c = Math.Min(4, c); double s = 0; for (int j = 0; j < c; j++) s += wt[j]; if (s == 0) s = 1; int rest = 255; for (int j = 0; j < c; j++) { int x = j == c - 1 ? rest : Math.Min(rest, (int)Js.Round(wt[j] / s * 255)); src[i * 4 + j] = weight ? x : bone[j]; rest -= x; } if (c == 0) src[i * 4] = weight ? 255 : 4;
            }
            var o = new float[rv.Length * 4]; for (int i = 0; i < rv.Length; i++) for (int k = 0; k < 4; k++) o[i * 4 + k] = weight ? src[rv[i] * 4 + k] / 255f : src[rv[i] * 4 + k]; return o;
        });
        /// <summary>The eyeballs hang on two bones of their own.</summary>
        static float[] EyeBones(PieceRef p) => Floats.Get("szem#b", () => { var r = PeopleData.U16(p.k + ".rv"); var rf = PeopleData.U16(p.k + ".r"); var b = PeopleData.I16("base"); var q = new float[r.Length * 4]; for (int i = 0; i < r.Length; i++) for (int k = 0; k < 4; k++) q[i * 4 + k] = b[rf[r[i] * 3] * 3] > 0 ? Bn.EyeL : Bn.EyeR; return q; });

        // ---- names ----
        static string Tint(string tex, string kind, bool cut, int order, bool plain) => "festett|" + (tex ?? "-") + "|" + kind + "|" + (cut ? "1" : "0") + "|" + order.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + (plain ? "1" : "0");
        /// <summary>Drawing of the eyebrows for the chosen basic type.</summary>
        static int Brow(Appearance a)
        {
            bool f = a.baseBody == "female"; switch (a.presets["brows"]) { case "puha": return f ? 1 : 4; case "egyenesb": return 3; case "ives": return f ? 1 : 3; case "vastag": return 4; case "vekonyb": return f ? 8 : 1; case "szigoru": return 11; default: return f ? 1 : 4; }
        }
        static double ClampN(double v) => Math.Max(-1.2, Math.Min(1.2, v));
        /// <summary>Expressions: blinking, smile, sadness, open mouth.</summary>
        static readonly KeyValuePair<string, double>[][] Faces = { new[] { E("x_blink", 1) }, new[] { E("x_smile", 0.8), E("x_slit", 0.3), E("x_part", 0.12) }, new[] { E("x_sad", 0.75), E("x_browUp", 0.8) }, new[] { E("x_open", 0.42) } };
        static KeyValuePair<string, double> E(string k, double v) => new KeyValuePair<string, double>(k, v);

        sealed partial class Maker
        {
            readonly Appearance a; readonly Outfit outfit; readonly string stage; readonly double detail, hairDetail; readonly bool female, baby, child, noGlasses; readonly Person p; readonly Person before;
            readonly BodyShape S; readonly float[] P, NB; readonly Dictionary<string, double[]> J; readonly double U, fs; readonly float[][] E4; float[][] all6; readonly PeopleMeta M = PeopleData.Meta; HeadMap HM;
            public Maker(Appearance a, Outfit o, string stage, bool pregnant, double detail, double hairDetail, Person before, bool noGlasses, string key)
            {
                Warm.Up(); this.a = a; outfit = o; this.stage = stage; this.detail = detail; this.hairDetail = hairDetail; this.before = before; this.noGlasses = noGlasses; female = a.baseBody == "female"; baby = stage == "ujszulott"; child = Looks.IsKid(stage);
                string sk = Json.Write(new List<object> { a.baseBody, a.presets, a.morphs, a.sculpt, a.skin.wrinkles, a.height, stage, pregnant }); S = before != null && before.shapeKey == sk ? before.shape : Shaping.Shape(a, stage, pregnant ? 0.85 : 0); P = S.P; J = S.J; U = S.height / 1.72; fs = S.head / 0.235;
                string hex = SkinPaint.SkinHex(a); bool skirt = o?.items != null && o.items.Any(i => Clothes.HasSkirt(i.id)); p = new Person { shape = S, stage = stage, key = key, shapeKey = sk, baby = baby, height = S.height, scale = U, ab = Rig.ArmGap(S, skirt), skinHex = hex, skinColor = SkinPaint.SkinColor(hex) };
                NB = Shaping.Normals(P, PeopleData.U16("b.idx"), PeopleData.U16("b.rv")); E4 = Faces.Select(m => Shaping.Expression(m, fs)).ToArray();
            }
            /// <summary>Movements of the body points: the four expressions and the two grips.</summary>
            float[][] All6() => all6 ?? (all6 = E4.Concat(new[] { Shaping.Expression(new[] { E("gripL", 1) }, U), Shaping.Expression(new[] { E("gripR", 1) }, U) }).ToArray());

            public Person Make() { Body(); Face(); Hair(); Beard(); Wear(); return p; }
            PersonPart Add(string name, MeshData g, string material, bool shadow = true) { g.Material = material; var x = new PersonPart { name = name, part = new Part { mesh = g, material = material }, shadow = shadow }; p.parts.Add(x); return x; }

            // ---- body ----
            MeshData skin;
            void Body()
            {
                Layers(); var rv = PeopleData.U16("b.rv"); skin = new MeshData { P = Shaping.Expand(P, rv), N = Shaping.Expand(NB, rv), UV = Uv("b.uv"), I = Uncovered() }; skin.Set("si", BodyBones("b.rv", false), 4); skin.Set("sw", BodyBones("b.rv", true), 4);
                Add("test", skin, "bor").morphs = All6().Select(d => Shaping.Expand(d, rv)).ToArray();
            }

            // ---- fitted pieces ----
            /// <summary>puff: how far it stands off; round: hair-like piece, normals as on a ball; cut: has a trimmed edge; skip: points left out.</summary>
            sealed class Opt { public double puff, round, rank = 5; public bool morph, shadow = true, cut; public Func<int, double[]> tint; public Action<float[]> warp; public float[] bones; public Mask mask; public Func<int, bool> skip; }
            PersonPart Piece(string name, PieceRef piece, string material, Opt q)
            {
                var pt = Shaping.Fit(piece, P); var r = PeopleData.U16(piece.k + ".rv"); var ix = PeopleData.U16(piece.k + ".i"); q.warp?.Invoke(pt); var n = Shaping.Normals(pt, ix, r);
                if (q.round != 0)
                {
                    var c = J["head"]; double o = 0.09 * S.head / 0.235; for (int i = 0; i < pt.Length; i += 3)
                    {
                        double x = pt[i] - c[0], y = pt[i + 1] - (c[1] + o), z = pt[i + 2] - c[2], l = Num.Hypot(x, y * 0.7, z); if (l == 0) l = 1; double s = n[i] * x + n[i + 1] * y + n[i + 2] * z < 0 ? -1 : 1;
                        n[i] = (float)(n[i] * s * q.round + x / l * (1.15 - q.round)); n[i + 1] = (float)(n[i + 1] * s * q.round + y * 0.7 / l * (1.15 - q.round)); n[i + 2] = (float)(n[i + 2] * s * q.round + z / l * (1.15 - q.round));
                    }
                }
                if (q.puff != 0) for (int i = 0; i < pt.Length; i++) pt[i] = (float)(pt[i] + n[i] * q.puff * U); int[] near = q.mask != null ? Clothes.NearWear(piece) : null; if (q.mask != null) Seat(pt, near, q.mask, q.rank);
                var g = new MeshData { P = Shaping.Expand(pt, r), N = Shaping.Expand(n, r), UV = Uv(piece.k + ".uv") }; g.Set("si", q.bones ?? PieceBones(piece, false), 4); g.Set("sw", PieceBones(piece, true), 4);
                if (q.mask != null || q.skip != null)
                {
                    var H = q.mask?.hide; var l = new List<int>(ix.Length); bool Gone(int v) => near[v] >= 0 && H[near[v]] != 0;
                    for (int i = 0; i < ix.Length; i += 3) { int v0 = r[ix[i]], v1 = r[ix[i + 1]], v2 = r[ix[i + 2]]; if (q.skip != null && q.skip(v0)) continue; if (near != null && Gone(v0) && Gone(v1) && Gone(v2)) continue; l.Add(ix[i]); l.Add(ix[i + 1]); l.Add(ix[i + 2]); } g.I = l.ToArray();
                }
                else g.I = Index(piece.k + ".i");
                if (q.tint != null)
                {
                    var c = new float[r.Length * 3]; for (int i = 0; i < r.Length; i++) { var t = q.tint(r[i]); c[i * 3] = (float)t[0]; c[i * 3 + 1] = (float)t[1]; c[i * 3 + 2] = (float)t[2]; } g.Set("aTint", c, 3);
                    if (q.cut) { var y = PeopleData.I16(piece.k + ".y"); var k = new float[r.Length * 4]; for (int i = 0; i < r.Length; i++) { k[i * 4] = (float)(y[r[i]] / 10000.0 + 0.0011); k[i * 4 + 1] = c[i * 3]; k[i * 4 + 2] = c[i * 3 + 1]; k[i * 4 + 3] = c[i * 3 + 2]; } g.Set("aCut", k, 4); }
                }
                var x1 = Add(name, g, material, q.shadow); if (q.morph) x1.morphs = E4.Select(d => Shaping.Expand(Shaping.FitDelta(piece, d), r)).ToArray(); return x1;
            }
            /// <summary>Fits the points of a layer to the others: what is under something is pressed to the body, what is over something is lifted above it.</summary>
            void Seat(float[] pt, int[] near, Mask K, double rank)
            {
                double H = (0.0006 + rank * 0.0015) * U; for (int i = 0; i < near.Length; i++)
                {
                    int v = near[i]; if (v < 0) continue; int t = K.tuck[v], u = K.inner[v]; if (t == 0 && u == 0) continue; int q = i * 3, b = v * 3;
                    double d = ((double)pt[q] - P[b]) * NB[b] + ((double)pt[q + 1] - P[b + 1]) * NB[b + 1] + ((double)pt[q + 2] - P[b + 2]) * NB[b + 2], C = t == 2 ? (0.0003 + rank * 0.0005) * U : H, k = t != 0 && d > C ? C - d : u != 0 && d > -0.03 && d < H ? H - d : 0; if (k != 0) for (int e = 0; e < 3; e++) pt[q + e] = (float)(pt[q + e] + NB[b + e] * k);
                }
            }

            // ---- eyes, teeth, lashes, brows ----
            void Face()
            {
                var X = M.extra; Piece("szem", X["szem"], "szem|" + a.eyeColor, new Opt { shadow = false, bones = EyeBones(X["szem"]) });
                if (!baby)
                {
                    Piece("fog", X["fog"], "fog", new Opt { morph = true, shadow = false, warp = q => { for (int i = 2; i < q.Length; i += 3) q[i] = (float)(q[i] - 0.0032 * fs); } }).fine = true;
                    var l = Lashes.Build(a, P, E4, fs, stage == "ovodas" || stage == "kisiskolas", out var mo, detail); if (l != null) { var x = Add("pilla", l, l.Material, false); x.morphs = mo; x.fine = true; }
                }
                var br = SkinPaint.Linear(Js.MixHex(a.hair.color, "#241812", stage == "idos" ? 0.12 : 0.48)); var bs = X["szemoldok" + Brow(a).ToString(System.Globalization.CultureInfo.InvariantCulture)]; Piece("szemoldok", bs, Tint(bs.tex, "szor", false, 2, false), new Opt { morph = true, shadow = false, tint = _ => br, warp = ShapeBrows });
            }
            void ShapeBrows(float[] q)
            {
                double Own(string k) => ClampN(a.morphs[k] + Looks.PresetMorph(a, "brows", k)); bool male = a.baseBody == "male"; double th = 1 + Own("browThick") * 0.4, ar = Own("browArch") * 0.0035 * fs, bl = 1 + Own("browLen") * 0.3; double[] cy = { 0, 0 }, n = { 0, 0 }, xi = { 1e9, 1e9 }, ex = { Math.Abs(J["eyeL"][0]), Math.Abs(J["eyeR"][0]) };
                for (int i = 0; i < q.Length; i += 3) { int s = q[i] > 0 ? 0 : 1; cy[s] += q[i + 1]; n[s]++; xi[s] = Math.Min(xi[s], Math.Abs((double)q[i])); }
                for (int i = 0; i < q.Length; i += 3)
                {
                    int s = q[i] > 0 ? 0 : 1; double m = cy[s] / n[s], u = (Math.Abs((double)q[i]) - ex[s]) / (0.022 * fs), sg = s == 1 ? -1 : 1;
                    q[i + 1] = (float)(m + (q[i + 1] - m) * th + ar * (1 - u * u * 0.8) + (male ? 0.0024 : 0.0006) * fs * Math.Max(0, 0.35 - u) - (male ? 0.0004 * fs * Math.Max(0, u) : 0));
                    double o = (Math.Abs((double)q[i]) - xi[s]) * (bl - 1); q[i] = (float)(q[i] + sg * o); q[i + 2] = (float)(q[i + 2] - o * 0.55 * Math.Max(0, u + 0.2)); q[i + 1] = (float)(q[i + 1] - Math.Max(0, o) * 0.12); q[i + 2] = (float)(q[i + 2] + 0.0006);
                }
            }

            // ---- hair, beard, glasses ----
            List<OutfitItem> hats;
            void Hair()
            {
                hats = baby || outfit?.items == null ? new List<OutfitItem>() : outfit.items.Where(i => Trims.HeadwearIds.Contains(i.id)).ToList(); if (baby) return; HM = new HeadMap(S); var h = a.hair; var look = a;
                if (hats.Any(i => Trims.FlatHair.Contains(i.id)) && h.style != "kopasz") { h = new Hair { style = "hatrafesult", color = h.color, color2 = h.color2, mode = h.mode, length = -0.8, volume = -0.9, bangs = "nincs", bangLen = h.bangLen, strands = "nincs", strandLen = h.strandLen }; look = new Appearance { baseBody = a.baseBody, hair = h, vest = a.vest }; }
                p.hairKey = Json.Write(h) + string.Join(",", hats.Select(i => i.id)) + (a.vest ?? "") + HM.Sig() + "|" + hairDetail.ToString("R", System.Globalization.CultureInfo.InvariantCulture); MeshData g;
                if (before != null && before.hairKey == p.hairKey) g = before.hair;
                else { g = HairMaker.Build(look, S, hairDetail, HM); var on = hats.Select(i => i.id).ToList(); if (Vestments.Of(a.vest)?.hat == true) on.Add("kotott_sapka"); if (g != null && on.Count > 0) Trims.Flatten(g, HM, S, on); }
                p.hair = g; if (g != null) Add("haj", g, HairMaker.Material);
            }
            void Beard()
            {
                var X = M.extra; string style = a.facialHair?.style ?? "nincs"; bool full = style == "teljes", @long = style == "hosszuszakall"; var bd = child ? null : full ? X["szakall_teljes"] : @long ? X["szakall_hosszu"] : null;
                if (bd != null)
                {
                    var c = SkinPaint.Linear(a.facialHair.color); var t = @long ? new[] { c[0] * 1.35, c[1] * 1.32, c[2] * 1.28 } : new[] { c[0] * 0.74, c[1] * 0.72, c[2] * 0.7 }; double y1 = J["neck"][1] + 0.075 * U; Action<float[]> over = null;
                    if (!string.IsNullOrEmpty(a.vest)) over = q => { for (int i = 0; i < q.Length; i += 3) q[i + 2] = (float)(q[i + 2] + 0.045 * U * ClampN((y1 - q[i + 1]) / (0.075 * U))); }; // lies on the vestment
                    Piece("szakall", bd, Tint(bd.tex, "haj", false, 0, false), new Opt { morph = true, round = 0.55, warp = over, tint = _ => t });
                }
                if (!child && (style == "bajusz" || @long)) { var g = HairMaker.Moustache(S, Shaping.Fit(X["szakall_bajusz"], P), a.facialHair.color); if (g != null) Add("bajusz", g, HairMaker.Material); }
                var gl = baby || noGlasses || a.glasses == null ? null : X["szemuveg_" + a.glasses.style]; if (gl != null) Piece("szemuveg", gl, "szemuveg|" + gl.tex, new Opt { shadow = false });
            }
        }
    }

    /// <summary>
    /// PeopleData and Json fill their tables on first use without locks. This touches everything once under a lock, so that building people on several threads only reads.
    /// </summary>
    internal static class Warm
    {
        static readonly object Gate = new object(); static volatile object done;
        public static void Up()
        {
            var m = PeopleData.Meta; if (ReferenceEquals(done, m)) return; lock (Gate)
            {
                if (ReferenceEquals(done, m)) return; foreach (var e in m.arr) { string t = (string)e.Value[2]; if (t == "b") PeopleData.U8(e.Key); else if (t == "u") PeopleData.U16(e.Key); else PeopleData.I16(e.Key); }
                Looks.PartOf("brows"); Looks.Sides(""); var w = Wardrobe.Sewing; HairMaker.Prepare(); Json.Write(new List<object> { new Appearance(), new Outfit { items = new List<OutfitItem> { new OutfitItem() } }, new Core.Skin(), new Hair(), new StyleColor(), new Makeup(), new Core.Jewel(), new Under(), new Sculpt() });
                // the fingers for rings are chosen on the first body asked and then kept (as in the original): always the same plain adult, whoever is built first
                var plain = Shaping.Shape(new Appearance { baseBody = "female", presets = new Map<string>(), skin = new Core.Skin() }, "felnott"); Fingers.Of(plain, 'L'); Fingers.Of(plain, 'R'); done = m;
            }
        }
    }
}
