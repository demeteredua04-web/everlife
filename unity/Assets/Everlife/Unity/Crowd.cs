using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Everlife.Core;
using Everlife.Game;
using Everlife.Geometry;
using Everlife.People;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Ray = Everlife.Game.Ray;

namespace Everlife.Unity
{
    /// <summary>Gives the pieces of a person their materials.</summary>
    public interface IPeopleLooks
    {
        /// <summary>Called on a worker thread after the body was built: paint the skin and so on.</summary>
        object Prepare(Person p, Appearance a, string stage);
        /// <summary>Main thread. prepared: what Prepare gave back.</summary>
        Material Of(Person p, PersonPart part, object prepared);
        /// <summary>Extra numbers of the vertices and the texture channel (1 to 7) the shaders expect them in.</summary>
        IReadOnlyDictionary<string, int> Channels { get; }
        void Release(object prepared);
        /// <summary>The mesh in the form the shaders expect.</summary>
        MeshData Shape(MeshData d);
        /// <summary>Main thread, every frame.</summary>
        void Frame();
    }

    /// <summary>One person as Unity objects: a flat set of 21 bones and one skinned mesh per piece.</summary>
    public sealed class Figure
    {
        public readonly GameObject root; public Person person { get; private set; } readonly Transform[] bones = new Transform[23]; readonly List<SkinnedMeshRenderer> skins = new List<SkinnedMeshRenderer>(); readonly List<PersonPart> parts = new List<PersonPart>(); readonly List<Mesh> own = new List<Mesh>(); object prepared; readonly IPeopleLooks looks; readonly Finishes finishes;
        GameObject props; int propVersion = -1, coverVersion = -1; MeshFilter cover; readonly List<(Transform t, Holder h)> hung = new List<(Transform, Holder)>(); readonly List<Mesh> propMeshes = new List<Mesh>(); static readonly Matrix4x4[] Rest = MakeRest(); static Matrix4x4[] MakeRest() { var m = new Matrix4x4[21]; for (int i = 0; i < 21; i++) m[i] = Matrix4x4.identity; return m; }
        static readonly string[] Shapes = { "blink", "smile", "sad", "open", "gripL", "gripR" }; bool fine = true, visible = true;
        public Figure(string name, Transform parent, IPeopleLooks looks, Finishes finishes) { this.looks = looks; this.finishes = finishes; root = new GameObject(name); root.transform.SetParent(parent, false); for (int i = 0; i < 21; i++) { bones[i] = new GameObject(i < 19 ? Skeleton.Bones[i] : i == 19 ? "eyeL" : "eyeR").transform; bones[i].SetParent(root.transform, false); } }

        /// <summary>Puts on a finished body. Pieces that did not change keep their meshes only if the whole person did not change.</summary>
        public void Wear(Person p, object ready)
        {
            Undress(); person = p; prepared = ready; var bounds = new Bounds(new Vector3(0, 0.9f, 0), new Vector3(2.6f, 2.8f, 2.6f)); var bone = new Transform[21]; Array.Copy(bones, bone, 21);
            foreach (var x in p.parts)
            {
                var m = Convert.ToMesh(looks.Shape(x.mesh), x.name, looks.Channels); m.bindposes = Rest; own.Add(m); if (x.morphs != null) for (int i = 0; i < x.morphs.Length; i++) if (x.morphs[i] != null) m.AddBlendShapeFrame(Shapes[i], 100, Convert.Flip(x.morphs[i]), null, null); m.UploadMeshData(true);
                var g = new GameObject(x.name ?? x.material); g.transform.SetParent(root.transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = m; r.bones = bone; r.rootBone = root.transform; r.localBounds = bounds; r.updateWhenOffscreen = false; r.sharedMaterial = looks.Of(p, x, ready); r.shadowCastingMode = x.shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.quality = SkinQuality.Bone4; skins.Add(r); parts.Add(x);
            }
            fine = true;
        }
        void Undress() { foreach (var r in skins) Object.Destroy(r.gameObject); skins.Clear(); parts.Clear(); foreach (var m in own) Object.Destroy(m); own.Clear(); if (prepared != null) looks.Release(prepared); prepared = null; }
        public void Free() { Undress(); FreeProps(); if (cover != null && cover.sharedMesh != null) Object.Destroy(cover.sharedMesh); Object.Destroy(root); }
        void FreeProps() { if (props != null) Object.Destroy(props); props = null; hung.Clear(); foreach (var m in propMeshes) Object.Destroy(m); propMeshes.Clear(); }

        public void Show(bool on) { if (on != visible) { visible = on; root.SetActive(on); } }
        /// <summary>Hands the present posture to Unity.</summary>
        public void Pose(Rig rig, V3 place, double turned, bool near, double detail)
        {
            root.transform.localPosition = Convert.V(place); root.transform.localRotation = Convert.Yaw(turned); if (person == null || !rig.Ready) return;
            for (int b = 0; b < 21; b++) { rig.Bone(b, out var p, out var q); bones[b].localPosition = Convert.V(p - q.Rotate(rig.Bind[b])); bones[b].localRotation = Convert.Q(q); }
            for (int i = 0; i < skins.Count; i++) { var x = parts[i]; if (x.morphs != null) for (int k = 0, s = 0; k < x.morphs.Length; k++) if (x.morphs[k] != null) skins[i].SetBlendShapeWeight(s++, (float)rig.Face[k] * 100); if (x.fine && near != fine) skins[i].enabled = near; } fine = near;
            if (rig.PropVersion != propVersion) { propVersion = rig.PropVersion; Hold(rig, detail); } foreach (var h in hung) { rig.Hang(h.h, out int bone, out var p, out var q, out double s); if (bone >= 0) { rig.Bone(bone, out var bp, out var bq); p = bp + bq.Rotate(p); q = bq * q; } h.t.localPosition = Convert.V(p); h.t.localRotation = Convert.Q(q); h.t.localScale = Vector3.one * (float)s; }
            if (rig.CoverVersion != coverVersion) { coverVersion = rig.CoverVersion; Blankets(rig); }
        }
        void Hold(Rig rig, double detail)
        {
            FreeProps(); if (string.IsNullOrEmpty(rig.Prop) || rig.Prop == "all") return; props = new GameObject("In hand"); props.transform.SetParent(root.transform, false);
            foreach (var p in Props.Of(rig.Prop, rig.PropTable, rig.PropPot, rig.PropFood, detail)) { var t = new GameObject(p.holder.ToString()).transform; t.SetParent(props.transform, false); hung.Add((t, p.holder)); foreach (var d in p.meshes) { var m = Convert.ToMesh(d); propMeshes.Add(m); Models.Add(t, m, finishes.Named(d.Material), !d.Material.StartsWith("uveg|", StringComparison.Ordinal)); } }
        }
        void Blankets(Rig rig)
        {
            if (cover != null) cover.gameObject.SetActive(rig.Cover != null); if (rig.Cover == null) return; var d = person.Drape(rig); if (d == null) return; var m = Convert.ToMesh(d, "blanket");
            if (cover == null) cover = Models.Add(root.transform, m, finishes.Named("szovet|" + rig.Cover), true).GetComponent<MeshFilter>(); else { Object.Destroy(cover.sharedMesh); cover.sharedMesh = m; } cover.GetComponent<MeshRenderer>().sharedMaterial = finishes.Named("szovet|" + rig.Cover);
        }
    }

    /// <summary>Everybody on the lot. Actors decides where they are and what they do; this builds their bodies in the background and draws them.</summary>
    public sealed class Crowd : ICrowd
    {
        sealed class One { public Actor actor; public Figure figure; public Task<(Person, object)> work; public int building = -1, worn = -1; public Transform heart, sign; public Material tone, paper; public string color, need; public GameObject water; public Mesh drops; }
        readonly IPeopleLooks looks; readonly Finishes finishes; readonly bool phone; Actors actors; GameSession g; Transform root; readonly Dictionary<string, One> all = new Dictionary<string, One>(); readonly List<P2> places = new List<P2>(); Transform ring; Material ringLook; static Mesh heartShape, ringShape; Material waterLook; readonly float[] spray = new float[Actor.Drops * 6]; readonly Vector3[] ends = new Vector3[Actor.Drops * 2]; double time; Transform camera;
        public Crowd(IPeopleLooks looks, Finishes finishes, bool phone) { this.looks = looks; this.finishes = finishes; this.phone = phone; }
        public IList<P2> Places => places; public Dictionary<string, P2> Chairs => actors.Chairs; public Actors Actors => actors;
        /// <summary>1 = everything as in the browser game at its best.</summary>
        public double Detail => phone ? 0.4 : 1; public double HairDetail => phone ? 0.35 : 0.68;
        /// <summary>Is somebody's body still being made?</summary>
        public bool Busy { get { foreach (var o in all.Values) if (o.worn != o.actor.LookVersion) return true; return false; } }

        public void Open(GameSession g, Transform parent)
        {
            this.g = g; root = new GameObject("People").transform; root.SetParent(parent, false); actors = new Actors(g.Engine) { OnLook = Look, OnGone = Gone }; if (heartShape == null) { heartShape = Heart(); ringShape = Convert.ToMesh(Prim.Ring(0.33, 0.4, 40), "ring"); }
            waterLook = new Material(Resources.Load<Shader>("Shaders/Mark")); waterLook.SetColor("_Color", Convert.Hex("#dff1fa", 0.75f)); waterLook.SetFloat("_Test", (float)CompareFunction.LessEqual);
            ringLook = new Material(Resources.Load<Shader>("Shaders/Mark")); ringLook.SetColor("_Color", new Color(1, 1, 1, 0.85f)); ringLook.SetFloat("_Test", (float)CompareFunction.LessEqual); ring = Models.Add(root, ringShape, ringLook, false, false); ring.localRotation = Quaternion.Euler(-90, 0, 0); ring.gameObject.SetActive(false);
        }
        public void Close() { foreach (var o in all.Values) Drop(o); all.Clear(); places.Clear(); if (ringLook != null) Object.Destroy(ringLook); if (waterLook != null) Object.Destroy(waterLook); if (root != null) Object.Destroy(root.gameObject); root = null; actors = null; }
        void Drop(One o) { o.figure.Free(); Object.Destroy(o.heart.gameObject); Object.Destroy(o.tone); if (o.sign != null) Object.Destroy(o.sign.gameObject); if (o.paper != null) Object.Destroy(o.paper); Dry(o); }
        void Dry(One o) { if (o.water != null) Object.Destroy(o.water); if (o.drops != null) Object.Destroy(o.drops); o.water = null; o.drops = null; }
        /// <summary>The falling water of a running shower.</summary>
        void Rain(One o)
        {
            if (o.water == null) { o.drops = new Mesh { name = "water" }; o.drops.MarkDynamic(); o.water = Models.Add(root, o.drops, waterLook, false, false).gameObject; o.water.name = "Water"; } o.actor.Spray(spray, time); for (int i = 0; i < ends.Length; i++) ends[i] = new Vector3(-spray[i * 3], spray[i * 3 + 1], spray[i * 3 + 2]); o.drops.vertices = ends;
            if (o.drops.subMeshCount == 0 || o.drops.GetIndexCount(0) == 0) { var ix = new int[ends.Length]; for (int i = 0; i < ix.Length; i++) ix[i] = i; o.drops.SetIndices(ix, MeshTopology.Lines, 0); } o.drops.bounds = new Bounds(Convert.V(new V3(o.actor.ShowerAt.x, 1.2, o.actor.ShowerAt.z)), new Vector3(2, 3, 2)); o.water.transform.localPosition = new Vector3(0, (float)o.actor.ShowerAt.y, 0);
        }
        /// <summary>The little sign of an urgent need beside the heart.</summary>
        void Sign(One o)
        {
            var a = o.actor; bool on = a.Need != null && a.Visible && o.figure.person != null; if (o.sign == null) { if (!on) return; o.paper = new Material(Resources.Load<Shader>("Shaders/Mark")) { renderQueue = 4001 }; o.paper.SetColor("_Color", Color.white); o.sign = Models.Add(root, Signs.Square, o.paper, false, false); o.sign.name = "Need"; }
            if (o.sign.gameObject.activeSelf != on) o.sign.gameObject.SetActive(on); if (!on) return; if (o.need != a.Need) { o.need = a.Need; o.paper.SetTexture("_MainTex", Signs.Of(a.Need)); } if (camera == null && Camera.main != null) camera = Camera.main.transform; o.sign.localPosition = Convert.V(a.NeedAt); o.sign.localScale = Vector3.one * (float)a.NeedSize; if (camera != null) o.sign.rotation = camera.rotation;
        }
        public void ApplyQuality(Quality q) { }

        void Look(Actor a)
        {
            if (!all.TryGetValue(a.Id, out var o)) { var tone = new Material(finishes.Named("fenyes|#58b368")); all[a.Id] = o = new One { actor = a, figure = new Figure(a.Id, root, looks, finishes), tone = tone, heart = Models.Add(root, heartShape, tone, false, false) }; o.heart.name = "Heart"; o.heart.gameObject.SetActive(false); } Start(o);
        }
        void Gone(Actor a) { if (all.TryGetValue(a.Id, out var o)) { Drop(o); all.Remove(a.Id); } }
        void Start(One o)
        {
            if (o.work != null) return; var a = o.actor; o.building = a.LookVersion; var before = o.figure.person; var looksLike = Json.Read<Appearance>(Json.Write(a.Sim.appearance)); string stage = a.Stage, outfit = a.Outfit; bool preg = a.Pregnant, bare = a.NoGlasses; double d = Detail, h = HairDetail; var l = looks;
            o.work = Task.Run(() => { var p = Person.Build(looksLike, stage, outfit, preg, d, h, before, bare); return (p, l.Prepare(p, looksLike, stage)); });
        }
        /// <summary>At most one finished body is put on per frame.</summary>
        void Finish()
        {
            foreach (var o in all.Values)
            {
                if (o.work == null || !o.work.IsCompleted) continue; var w = o.work; o.work = null; if (w.IsFaulted) { Debug.LogException(w.Exception.InnerException ?? w.Exception); o.worn = o.building; continue; }
                var (p, ready) = w.Result; o.figure.Wear(p, ready); o.actor.Girth = p.Fit(o.actor.Rig); o.worn = o.building; if (o.worn != o.actor.LookVersion) Start(o); return;
            }
        }
        public void Update(double dt, double speed)
        {
            if (actors == null) return; time += dt; actors.View = g.Level; actors.Outside = g.Outside; actors.Selected = g.Selected; Finish(); actors.Update(dt, (int)speed, new Eyes { pos = g.Camera.Position, yaw = g.Camera.Yaw, fov = g.Camera.Fov }); actors.Walkers(places);
            foreach (var o in all.Values)
            {
                var a = o.actor; bool on = a.Visible && o.figure.person != null; o.figure.Show(on); Sign(o); if (on && a.Shower) Rain(o); else if (o.water != null) Dry(o); if (on) o.figure.Pose(a.Rig, a.Place, a.Turned, a.Fine && !phone, Detail); var h = o.heart.gameObject; bool heart = on; if (h.activeSelf != heart) h.SetActive(heart); if (!heart) continue;
                o.heart.localPosition = Convert.V(a.Heart); o.heart.localRotation = Convert.Yaw(a.HeartTurn); o.heart.localScale = Vector3.one * (float)a.HeartSize; if (o.color != a.HeartColor) { o.color = a.HeartColor; o.tone.SetColor("_BaseColor", Convert.Hex(a.HeartColor)); }
            }
            bool r = actors.RingVisible && g.Mode == Modes.Live; if (ring.gameObject.activeSelf != r) ring.gameObject.SetActive(r); if (r) { ring.localPosition = Convert.V(actors.Ring); ring.localScale = Vector3.one * (float)actors.RingSize; }
        }

        // ---- under the pointer ----
        static bool Ball(Ray r, V3 c, double rad, out double d) { double x = c.x - r.o.x, y = c.y - r.o.y, z = c.z - r.o.z, b = x * r.d.x + y * r.d.y + z * r.d.z, q = x * x + y * y + z * z - b * b; d = b - Math.Sqrt(Math.Max(0, rad * rad - q)); return b > 0 && q <= rad * rad; }
        public bool Pick(Ray r, out PersonHit hit)
        {
            hit = default; bool any = false; foreach (var o in all.Values)
            {
                var a = o.actor; if (!a.Visible) continue; void Try(V3 c, double rad, bool heart, ref PersonHit h) { if (Ball(r, c, rad, out double d) && (!any || d < h.distance)) { any = true; h = new PersonHit { simId = a.Id, heart = heart, distance = d }; } }
                for (int i = 0; i <= 4; i++) Try(a.Pick + a.PickTurn.Rotate(new V3(0, (i / 4.0 - 0.5) * 1.1 * a.PickSize, 0)), 0.3 * a.PickSize, false, ref hit); Try(a.Heart, 0.2 * a.HeartSize, true, ref hit);
            }
            return any;
        }
        public bool PersonAt(string id, out V3 feet) { var a = actors?.Find(id); feet = a != null ? a.Pos : V3.Zero; return a != null; }
        public bool BubbleAt(string id, out V3 p) { p = V3.Zero; return actors != null && actors.BubbleAt(id, out p); }

        /// <summary>A plump heart about 13 cm wide.</summary>
        static Mesh Heart()
        {
            var o = new List<Vector2>(); void Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { for (int i = 0; i < 14; i++) { float t = i / 14f, u = 1 - t; o.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d); } } Vector2 P(double x, double y) => new Vector2((float)x, (float)y);
            Curve(P(0, -0.95), P(-0.35, -0.6), P(-1.05, -0.2), P(-1.05, 0.38)); Curve(P(-1.05, 0.38), P(-1.05, 0.88), P(-0.35, 1.05), P(0, 0.52)); Curve(P(0, 0.52), P(0.35, 1.05), P(1.05, 0.88), P(1.05, 0.38)); Curve(P(1.05, 0.38), P(1.05, -0.2), P(0.35, -0.6), P(0, -0.95));
            const int L = 9; int n = o.Count; var v = new List<Vector3>(); var ix = new List<int>(); for (int k = 0; k <= L; k++) { float a = Mathf.PI * k / L, s = Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), 0.45f), z = -Mathf.Cos(a) * 0.36f; foreach (var q in o) v.Add(new Vector3(q.x * 1.12f * s, (q.y * 1.12f - 0.1f) * s, z) * 0.062f); }
            for (int k = 0; k < L; k++) for (int i = 0; i < n; i++) { int a = k * n + i, b = k * n + (i + 1) % n, c = a + n, d = b + n; ix.Add(a); ix.Add(b); ix.Add(c); ix.Add(b); ix.Add(d); ix.Add(c); } var m = new Mesh { name = "heart" }; m.SetVertices(v); m.SetTriangles(ix, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
    }

    /// <summary>Simple one-coloured materials for people until the real shaders are connected: every piece shows its average colour.</summary>
    public sealed class PlainLooks : IPeopleLooks
    {
        readonly Finishes finishes; readonly Dictionary<string, int> none = new Dictionary<string, int>(); public PlainLooks(Finishes f) { finishes = f; }
        public object Prepare(Person p, Appearance a, string stage) => null; public IReadOnlyDictionary<string, int> Channels => none; public void Release(object prepared) { } public MeshData Shape(MeshData d) => d; public void Frame() { }
        public Material Of(Person p, PersonPart x, object prepared)
        {
            string hex = "#8a8a8a"; if (x.material == "bor") hex = Mix(p.skinColor, 1, 0, 3); else { var t = x.mesh.Get("aTint") ?? x.mesh.Get("color"); if (t != null) hex = Mix(t, t.Length / 3, 0, 3); else { int i = x.material.IndexOf('#'); if (i >= 0) hex = x.material.Substring(i, 7); else if (x.material == "fog") hex = "#f1ece2"; } } var m = new Material(finishes.Named("matt|" + hex)); m.SetFloat("_Cull", 0); return m;
        }
        static string Mix(double[] c, int n, int o, int s) => new Rgb(Math.Min(1, c[0]), Math.Min(1, c[1]), Math.Min(1, c[2])).ToHex();
        static string Mix(float[] c, int n, int o, int s) { double r = 0, g = 0, b = 0; for (int i = 0; i < n; i++) { r += c[i * s]; g += c[i * s + 1]; b += c[i * s + 2]; } return new Rgb(Math.Min(1, r / n), Math.Min(1, g / n), Math.Min(1, b / n)).ToHex(); }
    }
}
