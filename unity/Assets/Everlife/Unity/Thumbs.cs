using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Everlife.Building;
using Everlife.Core;
using Everlife.Game;
using Everlife.Geometry;
using Everlife.People;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Picture = Everlife.Game.Picture;

namespace Everlife.Unity
{
    /// <summary>
    /// The small pictures in the menus: furniture, meals, churches, doors and windows, wall and floor patterns, and portraits. They are taken by the game's own camera
    /// of a little scene far below the lot, one per frame, so that opening a menu never stops the game. Get returns a picture at once; it is empty until its turn comes.
    /// </summary>
    public sealed class Thumbs
    {
        const int Size = 176, Layer = 31; static readonly Vector3 Place = new Vector3(0, -400, 0);
        sealed class Shot { public RenderTexture tex; public Picture want; public string key; public bool ready, waits; public int used; public Task<(Person, object)> work; }
        readonly Dictionary<string, Shot> all = new Dictionary<string, Shot>(StringComparer.Ordinal); readonly LinkedList<Shot> queue = new LinkedList<Shot>(); readonly Models models; readonly IPeopleLooks looks; readonly Finishes finishes; readonly int keep; readonly bool phone;
        Camera cam; Light sun; Transform root; int clock;
        public Thumbs(Models models, IPeopleLooks looks, Finishes finishes, bool phone) { this.models = models; this.looks = looks; this.finishes = finishes; this.phone = phone; keep = phone ? 120 : 400; }
        public bool Busy => queue.Count > 0;

        void Make()
        {
            root = new GameObject("Small pictures").transform; root.position = Place; cam = new GameObject("Camera").AddComponent<Camera>(); cam.transform.SetParent(root, false); cam.enabled = false; cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.allowHDR = true; cam.aspect = 1; if (RealLook.On) { var how = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); how.SetRenderer(1); how.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
            var x = cam.GetUniversalAdditionalCameraData(); x.renderPostProcessing = true; x.renderShadows = false; sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(root, false); sun.type = LightType.Directional; sun.color = Convert.Hex("#fff1dd"); sun.intensity = 2.4f / Mathf.PI * 0.95f / 0.82f; sun.transform.rotation = Quaternion.LookRotation(-Convert.V(3, 5, 4)); sun.enabled = false;
        }

        static string KeyOf(Picture p) => p.Kind != Picture.Portrait ? p.Key : p.Kind + ":" + p.Id;
        static string LooksOf(Sim s) { var a = s.appearance; return Json.Write(new List<object> { a.baseBody, a.presets, a.morphs, a.sculpt, a.skin, a.eyeColor, a.hair, a.facialHair, a.makeup, a.glasses, a.jewel, a.stole, a.vest, a.under, a.height, a.outfits?["hetkoznapi"], s.stage }); }
        /// <summary>Main thread. The same texture for equal pictures; portraits are taken again when the person's looks changed.</summary>
        public Texture Get(Picture p)
        {
            if (p == null) return null; string k = KeyOf(p); if (!all.TryGetValue(k, out var s)) all[k] = s = new Shot { tex = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = k, filterMode = FilterMode.Bilinear } }; s.used = ++clock; string now = p.Kind == Picture.Portrait ? LooksOf(p.Sim) : k;
            if (s.key != now || (s.ready && !s.tex.IsCreated())) { s.want = p; s.key = now; s.ready = false; if (!s.waits) { if (!s.tex.IsCreated()) { s.tex.Create(); var was = RenderTexture.active; RenderTexture.active = s.tex; GL.Clear(true, true, Color.clear); RenderTexture.active = was; } s.waits = true; queue.AddLast(s); } } return s.tex;
        }
        /// <summary>Every frame: takes at most one picture.</summary>
        public void Tick(Stage stage, bool studio)
        {
            for (var n = queue.First; n != null; n = n.Next)
            {
                var s = n.Value; if (s.want.Kind == Picture.Portrait)
                {
                    if (s.work == null) { var a = Json.Read<Appearance>(Json.Write(s.want.Sim.appearance)); string st = s.want.Sim.stage; double d = phone ? 0.5 : 1; var l = looks; s.work = Task.Run(() => { var p = Person.Build(a, st, "hetkoznapi", false, d, d); return (p, l.Prepare(p, a, st)); }); continue; }
                    if (!s.work.IsCompleted) continue;
                }
                queue.Remove(n); s.waits = false; try { Take(s, stage, studio); } catch (Exception e) { Debug.LogException(e); } s.ready = true; if (all.Count > keep) Forget(); return;
            }
        }
        void Forget() { Shot old = null; string k = null; foreach (var p in all) if (p.Value.ready && !p.Value.waits && (old == null || p.Value.used < old.used)) { old = p.Value; k = p.Key; } if (old == null || clock - old.used < keep) return; all.Remove(k); old.tex.Release(); Object.Destroy(old.tex); }

        void Take(Shot s, Stage stage, bool studio)
        {
            if (cam == null) Make(); GameObject what = null; Figure figure = null; var meshes = new List<Mesh>(); cam.fieldOfView = 28; cam.nearClipPlane = 0.02f; cam.farClipPlane = 200; var p = s.want; void Look(double x, double y, double z, double ax, double ay, double az) { Vector3 at = Place + Convert.V(x, y, z); cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Place + Convert.V(ax, ay, az) - at)); }
            void Around(GameObject o, double k, double dx, double dy, double dz) { var b = new Bounds(); bool any = false; foreach (var r in o.GetComponentsInChildren<Renderer>()) { if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } } var c = Convert.Back(b.center - Place); double D = b.size.magnitude / 2 / Math.Sin(14 * Math.PI / 180) * k; Look(c.x + D * dx, c.y + D * dy, c.z + D * dz, c.x, c.y, c.z); }
            GameObject Put(GameObject o) { o.transform.SetParent(root, false); return o; }
            try
            {
                switch (p.Kind)
                {
                    case Picture.Object: { var d = Db.Obj[p.Id]; IEnumerable<string> colors = d.colors; if (p.Color != null) colors = p.Color.Split(','); what = Put(models.Make(new PlacedObject { defId = p.Id, colors = new List<string>(colors), state = new ObjState { stage = 1, growth = 100 } })); bool flat = d.layer == "floor"; Around(what, 0.97, 0.42, flat ? 0.8 : 0.42, flat ? 0.45 : 0.8); break; }
                    case Picture.Food: what = Put(models.Make(new PlacedObject { defId = "etel", colors = new List<string>(), state = new ObjState { food = p.Id, portions = 4 } })); Around(what, 0.68, 0.2, 0.75, 0.63); break;
                    case Picture.Church: what = Put(models.Make(finishes.art.churches[p.Id].outer, null, null)); cam.fieldOfView = 26; Look(42, 15, 84, 16, 11.5, 24); break;
                    case Picture.Opening: what = Put(Opening(p, meshes)); bool w = p.Id.StartsWith("ablak", StringComparison.Ordinal); cam.fieldOfView = 26; Look(2.3, w ? 1.75 : 1.5, w ? 4.6 : 6.2, 1.5, w ? 1.42 : 1.12, 1); break;
                    case Picture.Surface: { what = Put(new GameObject("Pattern")); var m = Convert.ToMesh(Prim.Plane(1, 1), "pattern"); meshes.Add(m); Models.Add(what.transform, m, finishes.Named("wall|" + p.Id + "|" + p.Color), false); cam.fieldOfView = 28; Look(0, 0, 2, 0, 0, 0); break; }
                    case Picture.Portrait:
                    {
                        var work = s.work; s.work = null; var (body, ready) = work.Result; figure = new Figure("Portrait", root, looks, finishes); figure.Wear(body, ready); var rig = new Rig(); body.Fit(rig); rig.Update(0.01, new AnimState { stance = "stand", pose = "all", mood = 85 }); figure.Pose(rig, V3.Zero, 0, true, 1); what = figure.root;
                        var t = rig.HeadTop(V3.Zero, 0); double kid = p.Sim.stage == "ujszulott" ? 0.6 : 1; cam.fieldOfView = 24; Look(t.x + 0.2 * kid, t.y - 0.07, t.z + 0.98 * kid, t.x, t.y - 0.135 * kid, t.z); break;
                    }
                }
                if (what == null) return; foreach (var t in what.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer; Shoot(s.tex, stage, studio);
            }
            finally { if (figure != null) figure.Free(); else if (what != null) Object.DestroyImmediate(what); foreach (var m in meshes) Object.Destroy(m); }
        }
        GameObject Opening(Picture p, List<Mesh> meshes)
        {
            int i = p.Id.IndexOf(':'); string kind = p.Id.Substring(0, i), variant = p.Id.Substring(i + 1); Wall Seg(string k, string v) => new Wall { kind = k, variant = v, colorA = "#a9bfae", colorB = "#a9bfae", patternA = "sima", patternB = "sima", color = k == "fal" ? null : p.Color, color2 = k == "fal" ? null : p.Color2 };
            var lot = new Lot { id = "x", name = "", size = new LotSize { w = 3, d = 3 }, tiles = new List<TileSurface>(new TileSurface[9]), walls = new Map<Wall> { ["h:1,1"] = Seg(kind, variant), ["h:0,1"] = Seg("fal", "alap"), ["h:2,1"] = Seg("fal", "alap") }, objects = new Map<PlacedObject>() }; var o = new GameObject("Opening");
            Mesh Own(MeshData d) { var m = Convert.ToMesh(d); meshes.Add(m); return m; } foreach (var l in LotMesh.WallPiece(lot, out var doors)) { foreach (var q in l.pieces) Models.Add(o.transform, Own(q.mesh), finishes.Named(q.Material), false); if (doors != null) foreach (var d in doors) foreach (var f in d.leaves) foreach (var q in f.pieces) { var t = Models.Add(o.transform, Own(q.mesh), finishes.Named(q.Material), false); t.localPosition = Convert.V(f.Pos); t.localRotation = Convert.Yaw(f.Yaw); } doors = null; } return o;
        }
        /// <summary>The lot's lights are off while the picture is taken, so every picture has the same light by day and by night.</summary>
        void Shoot(RenderTexture to, Stage stage, bool studio)
        {
            // these pictures are a little brighter than the game: exposure 0.95 instead of 0.82
            const double More = 0.95 / 0.82; var soft = RenderSettings.ambientProbe; float shine = RenderSettings.reflectionIntensity; bool fog = RenderSettings.fog; if (!studio) stage.Hand(false); sun.enabled = true; RenderSettings.fog = false; RoomLight.Plain(RoomLight.Linear("#ffffff"), RoomLight.Linear("#b8a890"), 2.1 * More);
            int k = RealLook.On ? 2 : 1; var wide = RenderTexture.GetTemporary(to.width * k, to.height * k, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear, 4 / k / k); cam.targetTexture = wide; cam.Render(); cam.targetTexture = null; Graphics.Blit(wide, to); RenderTexture.ReleaseTemporary(wide); // through a wide-range picture: Unity cuts bright spots off before the film curve otherwise
            sun.enabled = false; RenderSettings.fog = fog; RenderSettings.reflectionIntensity = shine; RenderSettings.ambientProbe = soft; if (!studio) stage.Hand(true);
        }
    }
}
