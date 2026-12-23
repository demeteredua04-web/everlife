using System.Collections.Generic;
using Everlife.Building;
using Everlife.Core;
using Everlife.Game;
using Everlife.Geometry;
using UnityEngine;
using UnityEngine.Rendering;
using Ray = Everlife.Game.Ray;

namespace Everlife.Unity
{
    /// <summary>The people on the lot. LotWorld asks it where they are and which chairs they pull.</summary>
    public interface ICrowd
    {
        void Open(GameSession g, Transform parent); void Close(); void Update(double dt, double speed); void ApplyQuality(Quality q);
        /// <summary>Places in the lot's own coordinates (every storey further along z), for the doors.</summary>
        IList<P2> Places { get; }
        /// <summary>Chairs pushed aside: object id and shift.</summary>
        Dictionary<string, P2> Chairs { get; }
        bool Pick(Ray r, out PersonHit hit); bool PersonAt(string simId, out V3 feet); bool BubbleAt(string simId, out V3 p);
    }

    /// <summary>Draws the lot that GameSession has open: ground, house, furniture, grass, building marks. LotView says what is where; this only keeps Unity's objects in step with it.</summary>
    public sealed class LotWorld : BoxWorld
    {
        /// <summary>Drawn pieces that are filled again and again without making new objects.</summary>
        sealed class Slots
        {
            struct One { public GameObject go; public MeshRenderer r; public Mesh mesh; } readonly List<One> l = new List<One>(); readonly Transform parent; int used; public Slots(Transform p) { parent = p; }
            public void Begin() => used = 0;
            public void Add(MeshData d, Material m, bool cast, bool receive)
            {
                if (d.TriangleCount == 0) return; if (used == l.Count) { var g = new GameObject("piece"); g.transform.SetParent(parent, false); var mesh = new Mesh(); g.AddComponent<MeshFilter>().sharedMesh = mesh; l.Add(new One { go = g, r = g.AddComponent<MeshRenderer>(), mesh = mesh }); }
                var o = l[used++]; o.go.SetActive(true); Convert.Fill(o.mesh, d); o.r.sharedMaterial = m; o.r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off; o.r.receiveShadows = receive;
            }
            public void End() { for (int i = used; i < l.Count; i++) l[i].go.SetActive(false); }
            public void Free() { foreach (var o in l) Object.Destroy(o.mesh); l.Clear(); }
        }
        sealed class Storey { public Transform floors, walls, roofs, things, doors; public Slots f, w, r; }
        sealed class Leaf { public DoorLeaf leaf; public Transform t; }
        sealed class Thing { public ObjectView view; public GameObject go; }

        public Stage stage; readonly Models models; readonly Finishes finishes; readonly ICrowd crowd; readonly bool phone;
        /// <summary>false while the character editor is open.</summary>
        public bool Shown { set { if (root != null && root.gameObject.activeSelf != value) root.gameObject.SetActive(value); } }
        Countryside country; // realistic look only: grass, land, woods, mountains
        Transform root, ground, helpers; LotView view; Storey[] storeys; readonly Dictionary<string, Thing> things = new Dictionary<string, Thing>(); readonly List<Leaf> leaves = new List<Leaf>(); Dictionary<MeshData, Mesh> doorMeshes = new Dictionary<MeshData, Mesh>(); readonly List<Mesh> own = new List<Mesh>();
        GameObject outer, inner, grassObject; Mesh grass; Material grassLook; MeshData[] shell; int marks = -1, ghost = -1; GameObject ghostObject, marksObject; Material ghostPlate; readonly List<Material> markLooks = new List<Material>(); static readonly P2[] Nobody = new P2[0]; static readonly int Wind = Shader.PropertyToID("_Wind"), Tone = Shader.PropertyToID("_Color");
        public LotWorld(Models models, ICrowd crowd, bool phone) { this.models = models; finishes = models.finishes; this.crowd = crowd; this.phone = phone; }

        // ---- opening and closing ----
        public override void Open(GameSession g)
        {
            base.Open(g); var lot = g.Lot; root = new GameObject("Lot " + lot.id).transform; Transform Child(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
            ground = Child("Ground", root); helpers = Child("Helpers", root); storeys = new Storey[Lots.Levels(lot)];
            for (int n = 0; n < storeys.Length; n++) { var t = Child("Storey " + n, root); t.localPosition = Convert.V(LotMesh.LevelOffset(lot, n)); var s = storeys[n] = new Storey { floors = Child("Floors", t), walls = Child("Walls", t), roofs = Child("Roof", t), things = Child("Furniture", t) }; s.doors = Child("Doors", s.walls); s.f = new Slots(s.floors); s.w = new Slots(s.walls); s.r = new Slots(s.roofs); }
            grassObject = new GameObject("Grass"); grassObject.transform.SetParent(root, false); grass = new Mesh { indexFormat = IndexFormat.UInt32 }; grassLook = new Material(Resources.Load<Shader>("Shaders/Grass")); grassObject.AddComponent<MeshFilter>().sharedMesh = grass; var gr = grassObject.AddComponent<MeshRenderer>(); gr.sharedMaterial = grassLook; gr.shadowCastingMode = ShadowCastingMode.Off;
            view = new LotView(lot, g.Camera.Yaw, Quality.Of(g.State.settings.quality).grass, LotMesh.ModeOf(g.WallMode)); if (RealLook.On) country = new Countryside(lot.size.w, lot.size.d, root, stage); Church(lot.id); crowd?.Open(g, root); Send();
        }
        void Church(string id)
        {
            var c = view.church ? finishes.art.churches[id] : null; if (c == null) return; GameObject Part(string m) { var o = models.Make(m, null, null); o.transform.SetParent(root, false); return o; } outer = Part(c.outer); inner = Part(c.inner); Part(c.floor);
        }
        public override void Close()
        {
            if (root == null) { base.Close(); return; } country?.Close(); country = null; crowd?.Close(); foreach (var s in storeys) { s.f.Free(); s.w.Free(); s.r.Free(); } foreach (var m in doorMeshes.Values) Object.Destroy(m); foreach (var m in own) Object.Destroy(m); Object.Destroy(grass); Object.Destroy(grassLook); foreach (var m in markLooks) Object.Destroy(m); if (ghostPlate != null) Object.Destroy(ghostPlate);
            doorMeshes.Clear(); own.Clear(); things.Clear(); leaves.Clear(); markLooks.Clear(); ghostPlate = null; Object.Destroy(root.gameObject); root = null; view = null; storeys = null; outer = inner = ghostObject = marksObject = null; shell = null; marks = ghost = -1; base.Close();
        }

        // ---- what GameSession asks for ----
        void Hide() { view.hidden.Clear(); foreach (var id in g.Hidden) view.hidden.Add(id); }
        public override void Rebuild() { Hide(); view.Yaw = g.Camera.Yaw; view.Rebuild(); Send(); }
        public override void SyncObjects() { Hide(); view.SyncObjects(); Send(); }
        public override void MakeRoof() { view.MakeRoof(); Send(); }
        public override void RefreshGrass() { view.RefreshGrass(); Send(); }
        public override void ShowLevel()
        {
            view.Yaw = g.Camera.Yaw; var m = LotMesh.ModeOf(g.WallMode); if (m != view.mode) view.SetWallMode(m); if (g.ShowCeiling != view.showCeiling) view.SetShowCeiling(g.ShowCeiling); if (g.Level != view.view || g.Outside != view.outside || g.Eye != view.eye) view.SetView(g.Level, g.Outside, g.Eye); Send();
        }
        public override void ApplyQuality(Quality q) { stage?.SetQuality(q, phone); crowd?.ApplyQuality(q); if (view != null) { view.SetDensity(q.grass); Send(); } }
        public override void Update(double dt, double speed)
        {
            if (view == null) return; finishes.Dark(g.Light.Dark); crowd?.Update(dt, speed); if (crowd != null && view.Nudge(crowd.Chairs)) foreach (var id in crowd.Chairs.Keys) Place(id); view.Update(dt, g.Camera.Yaw, crowd?.Places ?? Nobody); Send();
            foreach (var l in leaves) { l.t.localPosition = Convert.V(l.leaf.Pos); l.t.localRotation = Convert.Yaw(l.leaf.Yaw); } grassLook.SetFloat(Wind, (float)view.Wind); country?.Frame(view.Wind); Helpers();
        }

        // ---- keeping Unity's objects in step ----
        void Send()
        {
            var c = view.TakeChanged(); if (c == LotParts.None) return;
            if ((c & LotParts.Ground) != 0) Ground(); if ((c & LotParts.Grass) != 0) Grass();
            if ((c & LotParts.Floors) != 0) Fill(view.floors, s => s.f); if ((c & LotParts.Roofs) != 0) Fill(view.roofs, s => s.r); if ((c & LotParts.Walls) != 0) { Fill(view.walls, s => s.w); Doors(); }
            if ((c & LotParts.Objects) != 0) Things(); Visible();
        }
        void Fill(List<LevelMesh> l, System.Func<Storey, Slots> of)
        {
            foreach (var s in storeys) of(s).Begin(); foreach (var m in l) { var s = of(storeys[m.level]); foreach (var p in m.pieces) s.Add(p.mesh, finishes.Named(p.Material), p.cast, p.receive); foreach (var i in m.instances) if (i.at.Length > 0) s.Add(Hit.Repeat(i.mesh, i.at), finishes.Named(i.mesh.Material), i.cast, i.receive); } foreach (var s in storeys) of(s).End();
        }
        void Ground()
        {
            var a = view.ground; Transform One(MeshData d, bool cast, bool receive) { var m = Convert.ToMesh(d); own.Add(m); return Models.Add(ground, m, finishes.Named(d.Material), cast, receive); } foreach (var p in a.pieces) if (country == null || !p.mesh.Material.StartsWith("floor|szonyegpadlo|")) /* the realistic look brings its own lawn */ One(p.mesh, p.cast, p.receive); if (a.posts != null && a.posts.at.Length > 0) One(Hit.Repeat(a.posts.mesh, a.posts.at), a.posts.cast, a.posts.receive);
            foreach (var t in a.trees) { var o = models.Make(finishes.art.ModelOf(t.defId, t.colors, null), t.defId, t.colors); var p = o.transform; p.SetParent(ground, false); p.localPosition = Convert.V(t.pos); p.localRotation = Convert.Yaw(t.rotY); p.localScale = Vector3.one * (float)t.scale; if (!t.cast) foreach (var r in o.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off; }
        }
        void Doors()
        {
            foreach (var l in leaves) Object.Destroy(l.t.gameObject); leaves.Clear(); var now = new Dictionary<MeshData, Mesh>();
            foreach (var d in view.doors) foreach (var f in d.leaves)
                {
                    var t = new GameObject("Door").transform; t.SetParent(storeys[d.level].doors, false); foreach (var p in f.pieces) { if (!now.TryGetValue(p.mesh, out var m)) { if (doorMeshes.TryGetValue(p.mesh, out m)) doorMeshes.Remove(p.mesh); else m = Convert.ToMesh(p.mesh); now[p.mesh] = m; } Models.Add(t, m, finishes.Named(p.Material), p.cast, p.receive); }
                    t.localPosition = Convert.V(f.Pos); t.localRotation = Convert.Yaw(f.Yaw); leaves.Add(new Leaf { leaf = f, t = t });
                }
            foreach (var m in doorMeshes.Values) Object.Destroy(m); doorMeshes = now;
        }
        readonly List<string> gone = new List<string>();
        void Things()
        {
            gone.Clear(); foreach (var id in things.Keys) if (!view.objects.Has(id)) gone.Add(id); foreach (var id in gone) { Object.Destroy(things[id].go); things.Remove(id); }
            foreach (var e in view.objects.Values)
            {
                things.TryGetValue(e.o.id, out var t); if (t == null || t.view != e || e.Fresh) { if (t != null) Object.Destroy(t.go); things[e.o.id] = t = new Thing { view = e, go = models.Make(e.o, e.model) }; e.Fresh = false; } if (t.go.transform.parent != storeys[e.level].things) t.go.transform.SetParent(storeys[e.level].things, false); Place(e.o.id);
            }
        }
        void Place(string id) { if (!things.TryGetValue(id, out var t)) return; t.go.transform.localPosition = Convert.V(t.view.pos); t.go.transform.localRotation = Convert.Yaw(t.view.rotY); }
        static void Show(GameObject o, bool on) { if (o != null && o.activeSelf != on) o.SetActive(on); }
        void Visible()
        {
            for (int n = 0; n < storeys.Length; n++) { var s = storeys[n]; Show(s.floors.gameObject, view.FloorVisible(n)); Show(s.things.gameObject, view.FloorVisible(n)); Show(s.walls.gameObject, view.WallVisible(n)); Show(s.roofs.gameObject, view.RoofVisible(n)); }
            foreach (var t in things.Values) Show(t.go, t.view.visible); Show(grassObject, view.GrassVisible); if (country != null) country.Shown = view.GrassVisible; Show(outer, view.ChurchOuter); Show(inner, view.ChurchInner);
        }
        void Grass()
        {
            if (country != null) { country.Grass(view.grass); return; } grass.Clear(); var a = view.grass; if (a == null || a.count == 0) return; var b = a.blade; int k = b.VertexCount, t = b.TriangleCount, n = a.count * k; var p = new Vector3[n]; var c = new Color[n]; var uv = new Vector2[n]; var at = new Vector4[n]; var ix = new int[a.count * t * 3]; var d = a.data;
            for (int i = 0, v = 0, x = 0; i < a.count; i++)
            {
                int s = i * GrassMesh.Stride, first = v; float px = d[s], pz = d[s + 1], cos = Mathf.Cos(d[s + 2]), sin = Mathf.Sin(d[s + 2]), h = d[s + 3]; var col = new Color(d[s + 4], d[s + 5], d[s + 6]); var place = new Vector4(px, pz, cos, sin);
                for (int j = 0; j < k; j++, v++) { float X = b.P[j * 3] * 1.1f, Y = b.P[j * 3 + 1] * h, Z = b.P[j * 3 + 2] * 1.1f; p[v] = new Vector3(-(px + X * cos + Z * sin), Y - 0.01f, pz - X * sin + Z * cos); c[v] = col; uv[v] = new Vector2(0, b.P[j * 3 + 1]); at[v] = place; }
                for (int j = 0; j < t; j++) { int q = j * 3; ix[x++] = first + (b.I != null ? b.I[q] : q); ix[x++] = first + (b.I != null ? b.I[q + 2] : q + 2); ix[x++] = first + (b.I != null ? b.I[q + 1] : q + 1); }
            }
            grass.vertices = p; grass.SetColors(c); grass.SetUVs(0, uv); grass.SetUVs(1, at); grass.SetTriangles(ix, 0); grass.RecalculateBounds();
        }

        // ---- marks while building, furniture in the hand ----
        static Mesh box, tile, post, arrow;
        static void Shapes()
        {
            if (box != null) return; box = Convert.ToMesh(Prim.Box(1, 1, 1), "box"); post = Convert.ToMesh(Prim.Cylinder(0.5, 0.5, 1, 20), "post"); tile = new Mesh { name = "tile", vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; tile.RecalculateBounds();
            arrow = new Mesh { name = "arrow", vertices = new[] { new Vector3(-0.11f, 0, -0.12f), new Vector3(0, 0, 0.12f), new Vector3(0.11f, 0, -0.12f) }, triangles = new[] { 0, 1, 2 } }; arrow.RecalculateBounds();
        }
        static Material Plain(string color, double opacity) { var m = new Material(Resources.Load<Shader>("Shaders/Mark")); m.SetColor(Tone, Convert.Hex(color, (float)opacity)); return m; }
        static Transform Flat(Transform parent, Mesh mesh, Material m, int order) { var t = Models.Add(parent, mesh, m, false, false); t.GetComponent<MeshRenderer>().sortingOrder = order; return t; }
        void Helpers()
        {
            Shapes(); if (marks != g.MarksVersion)
            {
                marks = g.MarksVersion; if (marksObject != null) Object.Destroy(marksObject); foreach (var m in markLooks) Object.Destroy(m); markLooks.Clear(); marksObject = null;
                if (g.Marks.Count > 0) { marksObject = new GameObject("Marks"); marksObject.transform.SetParent(helpers, false); var looks = new Dictionary<string, Material>(); foreach (var k in g.Marks) { string key = k.color + k.opacity; if (!looks.TryGetValue(key, out var m)) { looks[key] = m = Plain(k.color, k.opacity); markLooks.Add(m); } var t = Flat(marksObject.transform, k.kind == MarkKind.Box ? box : k.kind == MarkKind.Tile ? tile : post, m, k.order); t.localPosition = Convert.V(k.pos); t.localScale = new Vector3((float)k.size.x, k.kind == MarkKind.Tile ? 1 : (float)k.size.y, (float)(k.kind == MarkKind.Post ? k.size.x : k.size.z)); } }
            }
            var v = g.GhostView; if (v.parts.Count == 0) { if (ghostObject != null) { Object.Destroy(ghostObject); ghostObject = null; } ghost = -1; return; }
            if (ghost != v.version || ghostObject == null)
            {
                ghost = v.version; if (ghostObject != null) Object.Destroy(ghostObject); ghostObject = new GameObject("In the hand"); ghostObject.transform.SetParent(helpers, false); foreach (var p in v.parts) { var o = models.Make(new PlacedObject { id = "ghost", defId = p.defId, colors = p.colors, state = p.state ?? new ObjState() }); o.transform.SetParent(ghostObject.transform, false); o.transform.localPosition = Convert.V(p.pos); o.transform.localRotation = Convert.Yaw(p.rotY); }
                if (ghostPlate == null) ghostPlate = Plain("#ffffff", 0.5); var q = Flat(ghostObject.transform, tile, ghostPlate, 4); q.localPosition = Convert.V(v.plate); q.localScale = new Vector3((float)v.plateW, 1, (float)v.plateH); if (v.plateUpright) q.localRotation = Quaternion.Euler(90, 0, 0); if (v.arrow) Flat(ghostObject.transform, arrow, ghostPlate, 4).localPosition = Convert.V(v.arrowPos);
            }
            ghostObject.transform.localPosition = Convert.V(v.pos); ghostObject.transform.localRotation = Convert.Yaw(v.rotY); if (v.color != null) ghostPlate.SetColor(Tone, Convert.Hex(v.color, 0.5f));
        }

        // ---- what is under the pointer ----
        public override bool PickPerson(Ray r, out PersonHit hit) => crowd != null ? crowd.Pick(r, out hit) : base.PickPerson(r, out hit);
        public override bool PersonAt(string simId, out V3 feet) => crowd != null ? crowd.PersonAt(simId, out feet) : base.PersonAt(simId, out feet);
        public override bool BubbleAt(string simId, out V3 p) => crowd != null ? crowd.BubbleAt(simId, out p) : base.BubbleAt(simId, out p);
        public override void PickObjects(Ray r, List<ObjectHit> hits)
        {
            hits.Clear(); if (view == null) return;
            foreach (var e in view.objects.Values)
            {
                if (!view.Pickable(e)) continue; LotView.PickBox(e.o.defId, out var c, out var s); var up = LotMesh.LevelOffset(g.Lot, e.level); double x = r.o.x - e.pos.x - up.x, y = r.o.y - e.pos.y - up.y, z = r.o.z - e.pos.z - up.z, cos = System.Math.Cos(e.rotY), sin = System.Math.Sin(e.rotY);
                var q = new Ray(new V3(x * cos - z * sin, y, x * sin + z * cos), new V3(r.d.x * cos - r.d.z * sin, r.d.y, r.d.x * sin + r.d.z * cos)); if (!Box(q, c.x - s.x / 2, c.y - s.y / 2, c.z - s.z / 2, c.x + s.x / 2, c.y + s.y / 2, c.z + s.z / 2, out double d)) continue;
                bool own = e.o.colors != null && e.o.colors.Count > 0; hits.Add(new ObjectHit { id = e.o.id, distance = d, plain = own, color = own ? Rgb.Hex(e.o.colors[0]) : default });
            }
            hits.Sort((a, b) => a.distance.CompareTo(b.distance));
        }
        public override bool PickShell(Ray r, out double distance)
        {
            double best = 1e9; bool any = false; if (view == null) { distance = 0; return false; } void Go(List<LevelMesh> l, System.Func<int, bool> shown) { foreach (var m in l) if (shown(m.level)) { var o = new V3(r.o.x - m.offset.x, r.o.y - m.offset.y, r.o.z - m.offset.z); foreach (var p in m.pieces) any |= Hit.Cast(p.mesh, o, r.d, p.Material.StartsWith("roof|") || p.Material.EndsWith("|2s"), ref best); } }
            Go(view.walls, view.WallVisible); Go(view.roofs, view.RoofVisible); Go(view.floors, view.FloorVisible); if (outer != null && view.outside) { shell = shell ?? models.Shape(finishes.art.churches[g.Lot.id].outer); foreach (var m in shell) any |= Hit.Cast(m, r.o, r.d, false, ref best); } distance = best; return any;
        }
    }
}
