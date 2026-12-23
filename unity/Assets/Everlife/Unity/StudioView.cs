using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Everlife.Core;
using Everlife.Game;
using Everlife.Geometry;
using Everlife.People;
using UnityEngine;
using UnityEngine.Rendering;
using Ray = Everlife.Game.Ray;

namespace Everlife.Unity
{
    /// <summary>
    /// The character editor's picture: a small round stage with its own lights and one figure. The logic (camera, easing, shaping) is in Game/Studio.cs.
    /// The body is rebuilt in the background while sliders move: the newest wish always wins, older unfinished ones are skipped.
    /// </summary>
    public sealed class StudioView : IFigure
    {
        readonly IPeopleLooks looks; readonly Finishes finishes; readonly bool phone; readonly Rig rig = new Rig(); readonly AnimState state = new AnimState { stance = "stand", pose = "all", mood = 66, still = true };
        Transform root; Figure figure; Transform ring, glow; Mesh glowMesh; Material ringLook, glowLook; Task<(Person, object)> work; Appearance want; string wantStage, wantOutfit, shownPart = ""; bool newer; double yaw; float[] posed; static readonly Color Sky = Convert.Hex("#d9e6dc");
        public StudioView(IPeopleLooks looks, Finishes finishes, bool phone) { this.looks = looks; this.finishes = finishes; this.phone = phone; }

        void Make()
        {
            root = new GameObject("Studio").transform; root.gameObject.SetActive(false); Transform Add(Mesh m, string look, bool cast) => Models.Add(root, m, finishes.Named(look), cast);
            Add(Convert.ToMesh(Prim.Circle(12, 64), "floor"), "matt|#cfdccf", false).localRotation = Quaternion.Euler(-90, 0, 0); Add(Convert.ToMesh(Prim.Cylinder(0.62, 0.66, 0.05, 64), "disc"), "matt|#f7f3e8", false).localPosition = new Vector3(0, -0.024f, 0);
            Light Lamp(string color, double power, Vector3 from, bool shadow) { var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(root, false); l.type = LightType.Directional; l.color = Convert.Hex(color); l.intensity = (float)power / Mathf.PI; l.transform.rotation = Quaternion.LookRotation(-from); l.shadows = shadow ? LightShadows.Soft : LightShadows.None; return l; }
            Lamp("#fff0dc", 2.5, Convert.V(1.8, 2.4, 3), true); Lamp("#d6e6ff", 0.8, Convert.V(-3, 1.6, 2), false); Lamp("#ffffff", 1.3, Convert.V(-1, 2.6, -3), false); figure = new Figure("Figure", root, looks, finishes);
            Material Flat(Color c, int queue) { var m = new Material(Resources.Load<Shader>("Shaders/Mark")); m.SetColor("_Color", c); m.SetFloat("_Test", (float)CompareFunction.Always); m.renderQueue = queue; return m; }
            ringLook = Flat(new Color(1, 1, 1, 0.85f), 4001); glowLook = Flat(new Color(0.18f, 0.51f, 0.45f, 0.4f), 4000); ring = Models.Add(root, Convert.ToMesh(Prim.Ring(0.93, 1, 56), "ring"), ringLook, false, false); glowMesh = new Mesh { name = "glow" }; glow = Models.Add(figure.root.transform, glowMesh, glowLook, false, false); ring.gameObject.SetActive(false); glow.gameObject.SetActive(false);
        }

        // ---- IFigure ----
        public void Set(Appearance a, string stage, string outfit) { want = Json.Read<Appearance>(Json.Write(a)); wantStage = stage; wantOutfit = outfit; newer = true; if (Height == 0) Height = stage == "ujszulott" ? 0.5 : 1.7; Begin(); }
        public double Height { get; private set; } public bool Busy => work != null || newer;
        void Begin()
        {
            if (work != null || !newer) return; newer = false; var a = want; string s = wantStage, o = wantOutfit; var before = figure?.person; var l = looks; double d = phone ? 0.6 : 1; work = Task.Run(() => { var p = Person.Build(a, s, o, false, d, d, before); return (p, p == before ? null : l.Prepare(p, a, s)); });
        }
        public void Update(double dt, double yaw, bool lying)
        {
            if (root == null) Make(); this.yaw = yaw; if (work != null && work.IsCompleted) { var w = work; work = null; if (w.IsFaulted) Debug.LogException(w.Exception.InnerException ?? w.Exception); else if (w.Result.Item1 != figure.person) { var (p, ready) = w.Result; figure.Wear(p, ready); p.Fit(rig); Height = p.height; shownPart = null; } Begin(); }
            state.stance = lying ? "lie" : "stand"; state.surface = lying ? 0.02 : 0; if (rig.Ready) rig.Update(dt, state); posed = null; figure.Pose(rig, V3.Zero, yaw, true, 1);
        }
        /// <summary>The bare body as it stands now, in its own space.</summary>
        float[] Points()
        {
            if (posed != null || figure?.person == null || !rig.Ready) return posed; var P = figure.person.shape.P; byte[] si = PeopleData.U8("si"), sw = PeopleData.U8("sw"); int n = Math.Min(13380, P.Length / 3); var at = new V3[Bn.Count]; var turn = new Quat[Bn.Count]; for (int b = 0; b < Bn.Count; b++) { rig.Bone(b, out at[b], out turn[b]); at[b] -= turn[b].Rotate(rig.Bind[b]); }
            var o = new float[n * 3]; for (int i = 0; i < n; i++) { var p = new V3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); var s = V3.Zero; for (int k = 0; k < 4; k++) { double w = sw[i * 4 + k] / 255.0; if (w == 0) continue; int b = si[i * 4 + k]; s += (turn[b].Rotate(p) + at[b]) * w; } o[i * 3] = (float)s.x; o[i * 3 + 1] = (float)s.y; o[i * 3 + 2] = (float)s.z; } return posed = o;
        }
        static V3 AboutY(V3 v, double r) { double c = Math.Cos(r), s = Math.Sin(r); return new V3(v.x * c + v.z * s, v.y, v.z * c - v.x * s); }
        public bool Hit(Ray r, out BodyHit hit)
        {
            hit = default; var P = Points(); if (P == null) return false; var o = AboutY(r.o, -yaw); var d = AboutY(r.d, -yaw); ushort[] rv = PeopleData.U16("b.rv"), ix = PeopleData.U16("b.idx"); double best = 1e9, U = 0, W = 0; int T = -1; V3 At(int v) => new V3(P[v * 3], P[v * 3 + 1], P[v * 3 + 2]);
            for (int i = 0; i < ix.Length; i += 3) { var a = At(rv[ix[i]]); V3 e = At(rv[ix[i + 1]]) - a, f = At(rv[ix[i + 2]]) - a, h = d.Cross(f); double q = e.Dot(h); if (q < 1e-12) continue; var s = o - a; double u = s.Dot(h) / q; if (u < 0 || u > 1) continue; var g = s.Cross(e); double w = d.Dot(g) / q; if (w < 0 || u + w > 1) continue; double t = f.Dot(g) / q; if (t > 0 && t < best) { best = t; T = i; U = u; W = w; } }
            if (T < 0) return false; int x = rv[ix[T]], y = rv[ix[T + 1]], z = rv[ix[T + 2]]; var n = (At(y) - At(x)).Cross(At(z) - At(x)).Normalized; double R = 1 - U - W; hit = new BodyHit { v = R > U ? (R > W ? x : z) : U > W ? y : z, p = r.o + r.d * best, n = AboutY(n, yaw), d = best }; return true;
        }
        public string RegionOf(int v) => Regions.Of(v);
        public V3 BasePoint(int v) { var b = PeopleData.I16("base"); return new V3(b[v * 3], b[v * 3 + 1], b[v * 3 + 2]); }
        public V3 ToBase(int v, V3 move)
        {
            byte[] si = PeopleData.U8("si"), sw = PeopleData.U8("sw"); int b = 0, m = -1; for (int k = 0; k < 4; k++) if (sw[v * 4 + k] > m) { m = sw[v * 4 + k]; b = si[v * 4 + k]; } if (figure?.person == null) return V3.Zero; rig.Bone(b, out _, out var q); return q.Inverse.Rotate(AboutY(move, -yaw)) * (1 / figure.person.shape.unit);
        }

        // ---- the picture ----
        /// <summary>The faint highlight over the chosen part of the body.</summary>
        void Part(string id)
        {
            shownPart = id; if (id == "") return; var P = Points(); var w = Regions.Weights(id); if (P == null || w == null) return; ushort[] rv = PeopleData.U16("b.rv"), ix = PeopleData.U16("b.idx"); var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int i = 0; i < ix.Length; i += 3) { int a = rv[ix[i]], b = rv[ix[i + 1]], e = rv[ix[i + 2]]; if (w[a] + w[b] + w[e] < 0.4f) continue; foreach (int k in new[] { a, e, b }) { t.Add(v.Count); v.Add(Convert.V(P[k * 3], P[k * 3 + 1], P[k * 3 + 2])); c.Add(new Color(1, 1, 1, Mathf.Clamp01(w[k]))); } }
            glowMesh.Clear(); glowMesh.indexFormat = IndexFormat.UInt32; glowMesh.SetVertices(v); glowMesh.SetColors(c); glowMesh.SetTriangles(t, 0); glowMesh.RecalculateBounds();
        }
        /// <summary>Main thread, instead of the lot's camera and light. False while the editor is closed.</summary>
        public bool Frame(Studio s, bool open, Stage stage, LotWorld world, double width, double height)
        {
            if (!open) { if (root != null && root.gameObject.activeSelf) { root.gameObject.SetActive(false); stage.Hand(true); world.Shown = true; } return false; } if (root == null) Make(); if (!root.gameObject.activeSelf) { root.gameObject.SetActive(true); stage.Hand(false); } world.Shown = false;
            s.Width = width; s.Height = height; var cam = stage.camera; Vector3 at = Convert.V(s.CamPos); cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Convert.V(s.CamLookAt) - at, Vector3.up)); cam.fieldOfView = (float)Studio.Fov; cam.ResetProjectionMatrix(); var m = cam.projectionMatrix; m.m02 += (float)(2 * s.ShiftX / width); m.m12 -= (float)(2 * s.ShiftY / height); cam.projectionMatrix = m;
            cam.backgroundColor = Sky; RenderSettings.fogColor = Sky; RenderSettings.fogStartDistance = 6; RenderSettings.fogEndDistance = 13; RoomLight.Set(RoomLight.Linear("#f2f6ff"), RoomLight.Linear("#b9b09a"), 0.75, 0.45);
            ring.gameObject.SetActive(s.RingVisible); if (s.RingVisible) { ring.localPosition = Convert.V(s.RingPos); ring.localRotation = Quaternion.LookRotation(Convert.V(s.RingNormal)); ring.localScale = Vector3.one * (float)s.RingRadius; }
            bool g = s.GlowOpacity > 0; if (g && shownPart != s.Part) Part(s.Part); glow.gameObject.SetActive(g); if (g) { var c = glowLook.GetColor("_Color"); c.a = (float)s.GlowOpacity; glowLook.SetColor("_Color", c); } return true;
        }
    }
}
