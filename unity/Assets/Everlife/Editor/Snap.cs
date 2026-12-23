using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Everlife.EditorTools
{
    /// <summary>
    /// Starts the game without a window, takes pictures and closes Unity. For checking changes from the command line:
    ///   Unity.exe -batchmode -projectPath … -executeMethod Everlife.EditorTools.Snap.Run -snap "folder;name,house,hour,view[,yaw];…"
    /// view: 0, 1, 2 = storey, o = from outside, t = from above, c0, c1, c2 = close to that person, s0… / f0… = that person in the character editor (whole / face), p = sheet of small menu pictures, n0… = nature, from places the player's camera cannot reach (see Wild), h0… / r0… = hair of that person in the character editor / in the room, with any style (see Hair).
    /// The saved game of each picture is written beside it, so that the browser version can show exactly the same moment.
    /// </summary>
    [InitializeOnLoad]
    public static class Snap
    {
        const string Key = "Everlife.Snap"; static string[] jobs; static int at, wait, late; static string dir; static RenderTexture film;
        static Snap() { if (SessionState.GetString(Key, "") != "") EditorApplication.update += Step; }
        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        public static void Run() { if (!File.Exists("Assets/Everlife/Everlife.unity")) Setup.Run(); SessionState.SetString(Key, Arg("-snap")); EditorSceneManager.OpenScene("Assets/Everlife/Everlife.unity"); Unity.Boot.Test = true; Unity.Boot.Look = Arg("-look") ?? "PC"; EditorApplication.update -= Step; EditorApplication.update += Step; EditorApplication.EnterPlaymode(); }
        static void Step()
        {
            try
            {
                if (!EditorApplication.isPlaying) return; if (Unity.Boot.Now == null) return; var b = Unity.Boot.Now; if (jobs == null) { Unity.Boot.Size = new Vector2Int(1600, 900); jobs = SessionState.GetString(Key, "").Split(';'); dir = jobs[0]; Directory.CreateDirectory(dir); at = 0; wait = 0; }
                if (wait > 0) { aim?.Invoke(); if (wild != null && wait == 135) { b.enabled = false; wild(b); } if (Unity.RealLook.On) { if (film == null) film = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); b.Stage.camera.targetTexture = film; b.Stage.camera.Render(); } if (((b.Crowd is Unity.Crowd c && c.Busy) || b.Studio.Busy || b.Thumbs.Busy) && ++late < 3000) return; if (wait == 2 && Unity.RealLook.On) { asked = false; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= Zones; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += Zones; } if (--wait == 0) { Shoot(b, jobs[at].Split(',')[0]); if (wild != null) { wild = null; b.enabled = true; } } return; }
                if (++at >= jobs.Length) { SessionState.EraseString(Key); Debug.Log("SNAP DONE"); EditorApplication.Exit(0); return; }
                var j = jobs[at].Split(','); aim = null; var t = System.Diagnostics.Stopwatch.StartNew(); b.Family(int.Parse(j[1])); b.Game.State.time.minute = double.Parse(j[2]) * 60; b.Game.State.time.speed = 0; if (j[3] == "o") { b.Game.SetLevel(0, true); } else if (j[3] == "t") b.Game.Camera.TopView(); else if (j[3] == "p") Sheet(b); else if (j[3][0] == 'n') Wild(b, int.Parse(j[3].Substring(1))); else if (j[3][0] == 'h' || j[3][0] == 'r') Hair(b, j); else if (char.IsLetter(j[3][0])) Person(b, j[3][0], int.Parse(j[3].Substring(1))); else b.Game.SetLevel(int.Parse(j[3])); if (j.Length > 4) b.Game.Camera.Turn(double.Parse(j[4])); b.Game.Camera.Snap(); Debug.Log("SNAP " + j[0] + " opened in " + t.ElapsedMilliseconds + " ms"); wait = Unity.RealLook.On ? j[3][0] == 'h' ? 45 : 150 : 12; late = 0; // the realistic look gathers its light over many frames
            }
            catch (Exception e) { Debug.LogException(e); SessionState.EraseString(Key); EditorApplication.Exit(3); }
        }
        /// <summary>Writes down whether the sun can throw shadows in this picture: Unity drops all of them when one of the four zones has nothing in it.</summary>
        static void Zones(UnityEngine.Rendering.ScriptableRenderContext x, Camera c)
        {
            var b = Unity.Boot.Now; if (asked || b == null || c != b.Stage.camera || !c.TryGetCullingParameters(out var p)) return; asked = true; p.shadowDistance = 60; var r = x.Cull(ref p); var o = new System.Text.StringBuilder("SNAP ZONES " + jobs[at].Split(',')[0]); var filler = GameObject.Find("Shadows always"); o.Append(", camera " + c.transform.position + ", filler " + (filler == null ? "none" : filler.transform.position + (filler.activeInHierarchy ? "" : " off")));
            for (int i = 0; i < r.visibleLights.Length; i++) { var l = r.visibleLights[i]; if (l.lightType != LightType.Directional) continue; o.Append("; " + l.light.name + " " + l.light.shadows + " casters " + r.GetShadowCasterBounds(i, out _) + " zones"); for (int k = 0; k < 4; k++) o.Append(" " + r.ComputeDirectionalShadowMatricesAndCullingPrimitives(i, k, 4, new Vector3(0.067f, 0.2f, 0.467f), 1024, l.light.shadowNearPlane, out _, out _, out _)); }
            Debug.Log(o);
        }
        static bool asked;
        // ---- nature ----
        static Action<Unity.Boot> wild;
        /// <summary>0 meadow and mountains from the garden at eye height, 1 a row of all plants, 2 bushes and flowers from near, 3 lawn from near, 4 along the street, 5 the mountains through a long lens, 6 twigs from near, 7 from high above, 8 meadow from near, 9 south, 10 the house from the garden gate, 11 along the side of the house, 12 indoor plants and vegetable beds, 13 a terrace just built and the vegetable beds just taken away, 20 and 21 how long a picture of 0 and of 10 takes at 1920x1080, with and without parts of the nature, 30-37 the player's camera at its flattest, all around, 40-47 the same from farthest away, 50-57 from near</summary>
        static void Wild(Unity.Boot b, int n)
        {
            if (n >= 30) { b.Game.SetLevel(0, true); var rig = b.Game.Camera; rig.Rotate(0, -1000); rig.Turn(n % 10 * Math.PI / 4); if (n >= 40) rig.Zoom(n < 50 ? 10 : 0.35); return; } // 30-37 the player's camera at its flattest, all around; 40-47 the same from farthest away, 50-57 from near
            if (n == 13) { var l = b.Game.Lot; int W = l.size.w, D = l.size.d; var tile = l.tiles.First(q => q != null); for (int z = D - 5; z < D - 1; z++) for (int x = W - 8; x < W - 3; x++) l.tiles[z * W + x] = tile; foreach (var id in l.objects.Values.Where(q => q.defId == "agyas").Select(q => q.id).ToList()) l.objects.Remove(id); b.World.Rebuild(); b.Game.SetLevel(0, true); return; } // building: a new terrace, the vegetable beds taken away
            if (n >= 20) { Wild(b, n == 20 ? 0 : 10); var look = wild; wild = q => { look(q); Measure(q); }; return; }
            b.Game.SetLevel(0, true); double w = b.Game.Lot.size.w, d = b.Game.Lot.size.d; Action show = null; void Put(string id, double x, double z, params string[] colors) => show += () => { var root = b.transform; foreach (var q in b.gameObject.scene.GetRootGameObjects()) foreach (var u in q.GetComponentsInChildren<Transform>()) if (u.name == "Lot " + b.Game.Lot.id) root = u; var o = n == 12 ? new Unity.Models(b.Finishes).Make("furniture/" + id, id.Split('_')[0], colors) : Unity.Greenery.Make("furniture/" + id, colors, id + x + z, null); o.transform.SetParent(root, false); o.transform.localPosition = Unity.Convert.V(x, 0, z); };
            if (n == 1 || n == 2 || n == 6) { double x = w / 2, z = -13; Put("fa", x - 7.5, z - 2); Put("fa", x - 2.6, z - 3.4); Put("gyumolcsfa", x + 1.6, z); Put("fenyo", x + 5.0, z - 1.5); Put("fenyo", x + 7.8, z - 3.5); Put("bokor", x - 2.9, z + 3.4); Put("bokor", x - 1.7, z + 3.6); Put("rozsabokor", x - 0.5, z + 3.5); Put("rozsabokor", x + 0.5, z + 3.6, "#f0d9c8", "#5c8a50"); Put("viragagyas", x + 1.7, z + 3.6); Put("viragagyas", x + 2.9, z + 3.4, "#e8a03a", "#8a5ac0"); Put("viragagyas", x - 4.2, z + 3.5, "#c2384a", "#f4efe6"); }
            if (n == 12) { double x = w / 2 - 3, z = -7; foreach (var id in new[] { "palma", "szobanoveny", "futonoveny", "agyas_0", "agyas_25", "agyas_50", "agyas_75", "agyas_100" }) { Put(id, x, z); x += id.StartsWith("agyas") ? 1.7 : 1.1; if (id == "futonoveny") { x = w / 2 - 3.4; z = -5; } } }
            var c = b.Stage.camera; void Look(double x, double y, double z, double tx, double ty, double tz, float fov = 40) => wild = q => { show?.Invoke(); c.transform.position = Unity.Convert.V(x, y, z); c.transform.LookAt(Unity.Convert.V(tx, ty, tz)); c.fieldOfView = fov; c.ResetProjectionMatrix(); };
            switch (n) { case 0: Look(w * 0.5, 1.65, 1.2, w * 0.5 - 6, 3.4, -60, 50); break; case 1: Look(w / 2 + 0.5, 1.9, -0.8, w / 2 - 0.3, 2.0, -14, 52); break; case 2: Look(w / 2, 1.25, -6.6, w / 2 - 0.2, 0.42, -9.6, 46); break; case 3: Look(1.2, 0.75, 1.2, 3.2, 0, 3.4, 46); break; case 4: Look(w + 14, 1.7, d + 3.4, -60, 3.2, d + 9, 50); break; case 5: Look(w / 2, 9, -3, w / 2 - 25, 14, -110, 16); break; case 6: Look(w / 2 - 2.6, 2.2, -12.2, w / 2 - 3.0, 2.9, -16.4, 40); break; case 7: Look(w / 2, 34, d + 42, w / 2, 0, -12, 46); break; case 8: Look(-1.5, 1.1, -1.5, -9, 0.2, -9, 50); break; case 10: Look(w * 0.62, 1.6, d + 1.2, w * 0.45, 1.5, 0, 56); break; case 12: Look(w / 2, 2.0, -0.6, w / 2 - 0.1, 0.5, -6, 50); break; case 11: Look(w - 1.2, 1.5, d - 1.0, w * 0.5, 1.7, 3, 60); break; default: Look(w * 0.5, 1.65, d - 1, w * 0.5 + 8, 3.6, d + 70, 50); break; }
        }
        /// <summary>What nature costs at 1920x1080: the parts are switched off in turn, picture by picture, so that other programs on the PC disturb all of them equally.</summary>
        static void Measure(Unity.Boot b)
        {
            var c = b.Stage.camera; var big = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); var one = new Texture2D(1, 1, TextureFormat.RGBA32, false); var before = c.targetTexture; c.targetTexture = big; void Wait() { RenderTexture.active = big; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; }
            var plants = new System.Collections.Generic.List<Renderer>(); var land = new System.Collections.Generic.List<Renderer>(); foreach (var q in b.gameObject.scene.GetRootGameObjects()) foreach (var r in q.GetComponentsInChildren<MeshRenderer>()) { string s = r.sharedMaterial != null ? r.sharedMaterial.shader.name : ""; if (s == "Everlife/Leaf" || s == "Everlife/Bark") plants.Add(r); else if (s == "Everlife/Land") land.Add(r); }
            void Set(int off) { Unity.Countryside.Off = off & 7; foreach (var r in plants) r.enabled = (off & 8) == 0; foreach (var r in land) r.enabled = (off & 16) == 0; }
            int[] kinds = { 0, 1, 2, 4, 8, 16, 31 }; string[] names = { "all", "no blades", "no flowers", "no woods", "no plants", "no land", "no nature" }; var all = new System.Collections.Generic.List<double>[7]; var main = new System.Collections.Generic.List<double>[7]; for (int k = 0; k < 7; k++) { all[k] = new System.Collections.Generic.List<double>(); main[k] = new System.Collections.Generic.List<double>(); } int tris = 0;
            for (int i = 0; i < 40; i++) for (int k = 0; k < 7; k++) { Set(kinds[k]); c.Render(); c.Render(); Wait(); var t = System.Diagnostics.Stopwatch.StartNew(); c.Render(); double m = t.Elapsed.TotalMilliseconds; Wait(); if (i == 0) { if (k == 0) tris = Unity.Countryside.Blades; continue; } all[k].Add(t.Elapsed.TotalMilliseconds); main[k].Add(m); }
            Set(0); var o = new System.Text.StringBuilder("SNAP COST fastest tenth / middle (processor part)"); for (int k = 0; k < 7; k++) { all[k].Sort(); main[k].Sort(); o.Append("; " + names[k] + " " + all[k][4].ToString("0.0") + " / " + all[k][20].ToString("0.0") + " (" + main[k][20].ToString("0.0") + ")"); } o.Append(" ms; grass triangles " + tris + ", plant parts " + plants.Count); Debug.Log(o); c.targetTexture = before; big.Release();
        }
        // ---- hair ----
        static Action aim;
        /// <summary>
        /// name,house,hour,h(person):style:colour:stage:fringe:front locks:second colour (melir or ombre before it, as in melir#d8b577),turn,zoom   e.g. a,1,11,h0:hosszu:#2a1a10:felnott:egyenes,0.6,0.7
        /// Everything after the person may be left empty = as the person is. turn in radians (0 = from the front), zoom below 1 = nearer. r instead of h: in the room, seen by the player's camera; there turn = quarter turns of that camera, zoom 1 = 4.2 m away.
        /// </summary>
        static void Hair(Unity.Boot b, string[] j)
        {
            var f = j[3].Split(':'); var s = b.Game.Engine.Members.ElementAt(int.Parse(f[0].Substring(1))); string F(int i) => f.Length > i && f[i] != "" ? f[i] : null; double N(int i, double or) => j.Length > i && j[i] != "" ? double.Parse(j[i], System.Globalization.CultureInfo.InvariantCulture) : or;
            var a = Core.Json.Read<Core.Appearance>(Core.Json.Write(s.appearance)); a.hair.style = F(1) ?? a.hair.style; a.hair.color = F(2) ?? a.hair.color; a.hair.bangs = F(4) ?? (F(1) != null ? "nincs" : a.hair.bangs); a.hair.strands = F(5) ?? (F(1) != null ? "nincs" : a.hair.strands); if (F(1) != null) a.hair.length = a.hair.volume = 0; if (F(6) is string two) { int i = two.IndexOf('#'); a.hair.mode = two.Substring(0, i); a.hair.color2 = two.Substring(i); } string stage = F(3) ?? s.stage;
            if (f[0][0] == 'r') { s.appearance = a; s.stage = stage; b.Game.SetLevel(0); var c = b.Game.Camera; c.Rotate(0, -70); aim = () => { c.Focus(s.position.x, 1.35, s.position.z, 4.2 * N(5, 1)); c.Snap(); }; return; }
            b.Game.InStudio = true; var t = b.Game.Studio; t.Reset(); t.Set(a, stage, "hetkoznapi"); t.Frame(true, N(4, 0.35)); t.ResetZoom(N(5, 0.72)); aim = t.Refresh; // Refresh: the camera follows the height of the finished body
        }
        static System.Collections.Generic.List<Texture> sheet;
        static void Person(Unity.Boot b, char how, int n)
        {
            var s = b.Game.Engine.Members.ElementAt(n); if (how == 'c') { b.Game.SetLevel(0); b.Game.Camera.Rotate(0, -70); b.Game.Camera.Focus(s.position.x, 0.95, s.position.z, 4.2); return; }
            b.Game.InStudio = true; b.Game.Studio.Reset(); b.Game.Studio.Set(s.appearance, s.stage, "hetkoznapi"); b.Game.Studio.Frame(how == 'f', 0.35);
        }
        static void Sheet(Unity.Boot b)
        {
            sheet = new System.Collections.Generic.List<Texture>(); void Add(Game.Picture p) => sheet.Add(b.Thumbs.Get(p)); foreach (var s in b.Game.Engine.Members) Add(Game.Picture.Of(s)); foreach (var id in Core.Db.Obj.Keys.Where((x, i) => i % 9 == 0).Take(24)) Add(Game.Picture.Of(Game.Picture.Object, id)); foreach (var id in Core.Db.Recipes.Keys.Take(6)) Add(Game.Picture.Of(Game.Picture.Food, id));
            foreach (var id in Core.Db.Door.Keys.Take(3)) Add(Game.Picture.Of(Game.Picture.Opening, "ajto:" + id, "#8a5a3a", "#f4efe6")); foreach (var id in Core.Db.Window.Keys.Take(3)) Add(Game.Picture.Of(Game.Picture.Opening, "ablak:" + id, "#f4efe6", "#f4efe6"));
        }
        static void Shoot(Unity.Boot b, string name)
        {
            File.WriteAllText(Path.Combine(dir, name + ".json"), Core.Json.Write(b.Game.State)); var c = b.Stage.camera; var wide = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { antiAliasing = 4 }; var r = new RenderTexture(1600, 900, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); if (film == null) { c.targetTexture = wide; b.Stage.Frame(); c.Render(); } Graphics.Blit(film != null ? film : wide, r); var was = RenderTexture.active; RenderTexture.active = r; if (sheet != null) { GL.Clear(true, true, new Color(0.93f, 0.95f, 0.92f)); GL.PushMatrix(); GL.LoadPixelMatrix(0, 1600, 900, 0); for (int i = 0; i < sheet.Count; i++) Graphics.DrawTexture(new Rect(10 + i % 9 * 176, 8 + i / 9 * 178, 172, 172), sheet[i]); GL.PopMatrix(); sheet = null; } var p = new Texture2D(1600, 900, TextureFormat.RGB24, false); p.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); p.Apply(); RenderTexture.active = was; if (film == null) c.targetTexture = null; File.WriteAllBytes(Path.Combine(dir, name + ".png"), p.EncodeToPNG()); r.Release(); wide.Release(); Debug.Log("SNAP saved " + name);
        }
    }
}
