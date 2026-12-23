using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Everlife.Building;
using Everlife.Nature;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Everlife.Unity
{
    /// <summary>
    /// Everything that grows around the house in the realistic look, and the country behind it: lawn and meadow blade by blade, fields, woods, hills and mountains up to 12 km away.
    /// Lot and street stay flat and where they were; LotWorld opens it with the lot and tells it where grass may grow. Shaders: Land, Blades, Woods (with Nature.hlsl). Maps: Resources/Nature.
    /// </summary>
    public sealed class Countryside
    {
        const float Far = 14000, Reach = 85, CardReach = 112; const int Views = 8, Shot = 256; static readonly string[] Trees = { "fa", "fa", "fa", "fa", "fenyo", "fenyo", "bokor", "bokor" }; static readonly int[] Which = { 0, 1, 2, 3, 0, 1, 0, 1 };
        /// <summary>Things that stay for the whole game: maps, meshes, pictures of trees.</summary>
        sealed class Stock
        {
            public Texture2D height; public Mesh disc, near, far; public Mesh[] blades, cards; public Material land, flat, far4, cardLook, woods, shade, shadeNear; public Material[] bladeLooks; public ComputeBuffer spare; public GraphicsBuffer trees; public int count; public RenderTexture woodC, woodN; public Task<Vector4[]> forest;
        }
        static Stock s; static T Load<T>(string n) where T : Object => Resources.Load<T>(n); static Texture2D Map(string n) => Load<Texture2D>("Nature/" + n);
        static int Id(string n) => Shader.PropertyToID(n); static readonly int TimeId = Id("_NTime"), TilesId = Id("_Tiles"), FirstId = Id("_First"), MuchId = Id("_Much"), MaskId = Id("_NMask");
        readonly Transform root; readonly Stage stage; readonly Texture2D mask; readonly GraphicsBuffer tiles; readonly Vector4[] list = new Vector4[4096]; readonly List<Vector4>[] want = { new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>() }; // 0-4 blades from near to far, 5 cards, 6 lawn cards, 7 few cards, 8-11 blades 0-3 of the meadow
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock(); readonly Plane[] planes = new Plane[6]; readonly GraphicsBuffer garden = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 256, 16); int gardenTrees, look; readonly int w, d; float clock, before; int picture; bool open; float much = 1; readonly Vector2 middle;
        /// <summary>false where the game hides the grass (inside the church).</summary>
        public bool Shown = true;
        /// <summary>For measuring: parts to leave out. 1 grass blades, 2 tufts and flowers, 4 woods with their shade.</summary>
        public static int Off; public static int Blades { get; private set; }

        /// <summary>Starts reading and growing things before the first lot is opened.</summary>
        public static void Prepare() { Greenery.Prepare(); }
        static Stock Ready()
        {
            if (s != null && s.height != null) return s; var t = System.Diagnostics.Stopwatch.StartNew(); s = new Stock(); byte[] raw = Load<TextAsset>("Nature/land").bytes, list = Load<TextAsset>("Nature/trees").bytes; s.forest = Task.Run(() => Forest(list)); s.height = new Texture2D(Land.Side, Land.Side, TextureFormat.R16, false, true) { name = "land", wrapMode = TextureWrapMode.Clamp }; s.height.LoadRawTextureData(raw); s.height.Apply(false, true);
            Material M(string shader) => new Material(Load<Shader>("Shaders/" + shader)); s.land = M("Land"); s.flat = M("Land"); s.flat.SetFloat("_Flat", 1); s.disc = Round(new[] { 0f, 4, 12, 24, 40, 62.4f }, 64, 360, true); s.near = Ring(62, 905, 100, 48, 40); s.far = Ring(895, 11950, 440, 128, 1300);
            float[] dense = { 2200, 800, 320, 130, 26 }; float[] size = { 2, 2, 4, 8, 16 }; s.blades = new Mesh[5]; s.bladeLooks = new Material[5]; for (int i = 0; i < 5; i++) { s.blades[i] = Tuft((int)(dense[i] * size[i] * size[i]), i == 0 ? 2 : 1, i); var m = s.bladeLooks[i] = M("Blades"); m.SetFloat("_Dense", dense[i]); m.SetFloat("_Reach", Reach); if (i > 2) { m.EnableKeyword("NATURE_FAR_GRASS"); m.SetShaderPassEnabled("DepthNormals", false); } if (i > 0) m.SetShaderPassEnabled("MotionVectors", false); /* farther away the wind moves a blade by less than a pixel */ }
            s.cards = new[] { Quads(9 * 16, 31), Quads(70 * 4, 32) }; s.cardLook = M("Blades"); s.cardLook.EnableKeyword("_CARDS"); s.cardLook.SetFloat("_Dense", 9); s.cardLook.SetFloat("_Reach", CardReach); s.far4 = new Material(s.cardLook); s.far4.SetFloat("_Dense", 70); foreach (var m in new[] { s.cardLook, s.far4 }) { m.SetTexture("_LeafC", Map("leaves_c")); m.SetTexture("_LeafN", Map("leaves_n")); m.renderQueue = (int)RenderQueue.AlphaTest; } Pictures();
            Shader.SetGlobalTexture("_NHeight", s.height); Shader.SetGlobalTexture("_NGrain", Map("grain")); Shader.SetGlobalTexture("_NSlope", Map("land_n")); Shader.SetGlobalTexture("_NFields", Map("land_c")); Shader.SetGlobalTexture("_NTurf", Map("turf_c")); Shader.SetGlobalTexture("_NTurfN", Map("turf_n"));
            Snapshots(); var f = s.forest.Result; s.count = f.Length; s.trees = new GraphicsBuffer(GraphicsBuffer.Target.Structured, f.Length, 16); s.trees.SetData(f); s.woods = M("Woods"); s.woods.SetTexture("_WoodC", s.woodC); s.woods.SetTexture("_WoodN", s.woodN); s.woods.SetBuffer("_Trees", s.trees); s.shade = M("Shade"); s.shade.SetBuffer("_Trees", s.trees); s.shadeNear = M("Shade"); s.shadeNear.SetFloat("_Near", 1); Application.quitting += Free; Debug.Log("Countryside ready in " + t.ElapsedMilliseconds + " ms"); return s;
        }
        static void Free() { s?.trees?.Dispose(); s = null; }

        // ---- shapes ----
        static Mesh Shape(string name, Vector3[] p, int[] i, Bounds b) { var m = new Mesh { name = name, indexFormat = p.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = p; m.SetTriangles(i, 0, false); m.bounds = b; return m; }
        /// <summary>Rings of points around the middle, all or a slice of the circle.</summary>
        static Mesh Round(float[] r, int around, float degrees, bool rays, Bounds? box = null)
        {
            var p = new Vector3[r.Length * (around + 1)]; var ix = new List<int>(); for (int j = 0; j < r.Length; j++) for (int i = 0; i <= around; i++) { float a = degrees * i / around * Mathf.Deg2Rad; p[j * (around + 1) + i] = new Vector3(Mathf.Sin(a) * r[j], 0, Mathf.Cos(a) * r[j]); } for (int j = 0; j < r.Length - 1; j++) for (int i = 0; i < around; i++) { int k = j * (around + 1) + i, q = k + around + 1; ix.Add(k); ix.Add(q); ix.Add(q + 1); if (r[j] > 0) { ix.Add(k); ix.Add(q + 1); ix.Add(k + 1); } }
            var m = new Mesh { name = "land", indexFormat = p.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; if (rays) { m.vertexBufferTarget |= GraphicsBuffer.Target.Raw; m.indexBufferTarget |= GraphicsBuffer.Target.Raw; } m.vertices = p; if (rays) { var n = new Vector3[p.Length]; var uv = new Vector2[p.Length]; for (int i = 0; i < p.Length; i++) { n[i] = Vector3.up; uv[i] = new Vector2(p[i].x, p[i].z) / 130 + Vector2.one * 0.5f; } m.normals = n; m.uv = uv; m.uv2 = uv; } m.SetTriangles(ix, 0); if (box.HasValue) m.bounds = box.Value; else m.RecalculateBounds(); return m;
        }
        const int Slices = 32;
        static Mesh Ring(float from, float to, int rings, int around, float high) { var r = new float[rings + 1]; for (int i = 0; i <= rings; i++) r[i] = from * Mathf.Pow(to / from, (float)i / rings); var b = new Bounds(new Vector3(0, high / 2, from), Vector3.zero); float a = 360f / Slices * Mathf.Deg2Rad; b.Encapsulate(new Vector3(Mathf.Sin(a) * to, high, to)); b.Encapsulate(new Vector3(0, -20, Mathf.Cos(a) * from)); return Round(r, around, 360f / Slices, false, b); }
        static Mesh Tuft(int n, int rows, int seed)
        {
            var d = new Dice((uint)seed + 3); int k = rows * 2 + 1; var p = new Vector3[n * k]; var at = new Vector2[n * k]; var c = new Vector2[n * k]; var ix = new int[n * (rows * 2 - 1) * 3]; int x = 0; for (int i = 0; i < n; i++)
            {
                var place = new Vector2((float)d.D, (float)d.D); var luck = new Vector2((float)d.D, (float)d.D); float rank = (i + 0.5f) / n; int o = i * k; for (int j = 0; j < k; j++) { p[o + j] = new Vector3(j == k - 1 ? 0 : (j & 1) * 2 - 1, j == k - 1 ? 1 : (j / 2) / (float)rows, rank); at[o + j] = place; c[o + j] = luck; }
                for (int j = 0; j < rows - 1; j++) { int q = o + j * 2; ix[x++] = q; ix[x++] = q + 2; ix[x++] = q + 1; ix[x++] = q + 1; ix[x++] = q + 2; ix[x++] = q + 3; } ix[x++] = o + k - 3; ix[x++] = o + k - 1; ix[x++] = o + k - 2;
            }
            var m = Shape("blades", p, ix, new Bounds(Vector3.zero, Vector3.one * 40)); m.subMeshCount = 2; m.SetIndices(ix, 0, (int)(n * 0.45f) * (rows * 2 - 1) * 3, MeshTopology.Triangles, 1, false); /* the first ones again: a meadow never shows more */ m.uv = at; m.uv2 = c; m.UploadMeshData(true); return m;
        }
        static Mesh Quads(int n, int seed)
        {
            var d = new Dice((uint)seed); var p = new Vector3[n * 6]; var at = new Vector2[n * 6]; var c = new Vector2[n * 6]; var ix = new int[n * 12]; for (int i = 0; i < n; i++) { var place = new Vector2((float)d.D, (float)d.D); var luck = new Vector2((float)d.D, (float)d.D); for (int j = 0; j < 6; j++) { p[i * 6 + j] = new Vector3((j & 1) * 2 - 1, j / 2 * 0.5f, (i + 0.5f) / n); at[i * 6 + j] = place; c[i * 6 + j] = luck; } for (int j = 0; j < 2; j++) { int o = i * 6 + j * 2, q = i * 12 + j * 6; ix[q] = o; ix[q + 1] = o + 2; ix[q + 2] = o + 1; ix[q + 3] = o + 1; ix[q + 4] = o + 2; ix[q + 5] = o + 3; } }
            var m = Shape("cards", p, ix, new Bounds(Vector3.zero, Vector3.one * 40)); m.subMeshCount = 2; int few = (int)(n * 0.3f) * 12; m.SetIndices(ix, 0, few, MeshTopology.Triangles, 1, false); /* the first ones again, for far away */ m.uv = at; m.uv2 = c; m.UploadMeshData(true); return m;
        }
        /// <summary>Which pictures of the leaf sheet stand in the meadow and lie in the lawn; the numbers are used in Blades.shader.</summary>
        static void Pictures()
        {
            var uv = new Vector4[32]; var size = new Vector4[32]; void Put(int i, string n, int v, float high) { var a = Sprites.Of(n); var q = a[v % a.Length]; uv[i] = new Vector4((float)q.U0, (float)q.V0, (float)q.U1, (float)q.V1); size[i] = new Vector4(high * q.w / q.h, high, 0, 0); }
            for (int i = 0; i < 4; i++) { Put(i, "tuft", i, 0.40f); Put(4 + i, "seed", i, 0.66f); } string[] wild = { "poppyPlant", "daisyPlant", "sage", "cornPlant", "yarrow", "butterPlant", "cloverPlant", "poppyPlant" }; float[] high = { 0.50f, 0.52f, 0.56f, 0.55f, 0.56f, 0.46f, 0.34f, 0.46f }; for (int i = 0; i < 8; i++) Put(8 + i, wild[i], i, high[i]); Put(20, "cloverLeaf", 0, 0.026f); Put(21, "cloverLeaf", 1, 0.022f); Put(22, "cloverBloom", 0, 0.022f); Put(23, "dandelion", 0, 0.034f); Shader.SetGlobalVectorArray("_Cards", uv); Shader.SetGlobalVectorArray("_CardSize", size);
        }

        // ---- the woods ----
        static Vector4[] Forest(byte[] b)
        {
            int n = b.Length / 6, all = n; var l = new Vector4[n * 2]; var far = new float[n * 2]; var d = new Dice(77); for (int i = 0; i < n; i++) { int o = i * 6; float x = (short)(b[o] | b[o + 1] << 8) / 6f, z = (short)(b[o + 2] | b[o + 3] << 8) / 6f; l[i] = new Vector4(x, z, b[o + 4] / 12f, (b[o + 5] & 7) + ((b[o + 5] >> 3) + 0.5f) / 33f); far[i] = x * x + z * z; if (far[i] < 1600 * 1600 && d.D < 0.85) { double a = d.D * 6.28, r = d.In(0.8, 3.2); var q = new Vector4(x + (float)(Math.Cos(a) * r), z + (float)(Math.Sin(a) * r), (float)d.In(1.5, 3.8), 6 + (float)d.D * 1.98f); l[all] = q; far[all++] = q.x * q.x + q.y * q.y; } } Array.Resize(ref l, all); Array.Resize(ref far, all); Array.Sort(far, l); return l; // near ones first: they hide the rest
        }
        /// <summary>Takes a picture of every kind of tree from eight sides, colour and relief.</summary>
        static void Snapshots()
        {
            int rows = Trees.Length; RenderTexture Rt(RenderTextureReadWrite how, int depth) { var r = new RenderTexture(Views * Shot, rows * Shot, depth, RenderTextureFormat.ARGB32, how) { name = "woods", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 2 }; r.Create(); return r; } s.woodC = Rt(RenderTextureReadWrite.sRGB, 24); s.woodN = Rt(RenderTextureReadWrite.Linear, 0); var size = new Vector4[8];
            var c = new CommandBuffer { name = "Trees of the woods" }; c.SetRenderTarget(new RenderTargetIdentifier[] { s.woodC.colorBuffer, s.woodN.colorBuffer }, s.woodC.depthBuffer); c.ClearRenderTarget(true, true, Color.clear); float up = SystemInfo.graphicsUVStartsAtTop ? -1 : 1; bool back = SystemInfo.usesReversedZBuffer;
            for (int k = 0; k < rows; k++)
            {
                bool needles = Trees[k] == "fenyo"; var kind = Greenery.Of(Trees[k]); var mesh = kind.shapes[Which[k]][0]; var b = kind.boxes[Which[k]]; float W = Mathf.Max(b.extents.x + Mathf.Abs(b.center.x), b.extents.z + Mathf.Abs(b.center.z)) * 1.01f, H = b.max.y * 1.01f; size[k] = new Vector4(W, H); Material wood = Greenery.Wood(needles ? "#5d4433" : "#6f5139", needles), leaf = Greenery.Leaves(needles ? "#3f6b4a" : k > 5 ? "#5c8a45" : k % 2 == 0 ? "#6a9649" : "#557f45", null, null, needles);
                for (int v = 0; v < Views; v++)
                {
                    float a = v * Mathf.PI * 2 / Views; var to = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var side = Vector3.Cross(Vector3.up, -to); var m = Matrix4x4.zero; m.SetRow(0, new Vector4(side.x / W, side.y / W, side.z / W, 0)); m.SetRow(1, new Vector4(0, up * 2 / H, 0, -up)); m.SetRow(2, new Vector4(to.x, 0, to.z, 0) * ((back ? 0.5f : -0.5f) / (W * 1.5f)) + new Vector4(0, 0, 0, 0.5f)); m.SetRow(3, new Vector4(0, 0, 0, 1));
                    c.SetViewport(new Rect(v * Shot, k * Shot, Shot, Shot)); c.SetGlobalMatrix("_CardView", m); c.SetGlobalVector("_CardX", side); c.SetGlobalVector("_CardZ", to); c.DrawMesh(mesh, Matrix4x4.identity, wood, 0, wood.passCount - 1); c.DrawMesh(mesh, Matrix4x4.identity, leaf, 1, leaf.passCount - 1);
                }
            }
            Graphics.ExecuteCommandBuffer(c); c.Release(); s.woodC.GenerateMips(); s.woodN.GenerateMips(); Shader.SetGlobalVectorArray("_WoodSize", size); Shader.SetGlobalVector("_WoodGrid", new Vector4(rows, Views * Shot, rows * Shot, 0));
        }

        // ---- one lot ----
        public Countryside(int w, int d, Transform root, Stage stage)
        {
            Ready(); this.w = w; this.d = d; this.root = root; this.stage = stage; middle = new Vector2(-w / 2f, d + 5.4f - (float)Land.Street); Shader.SetGlobalVector("_NMid", new Vector4(middle.x, middle.y, w / 2f, d / 2f)); Shader.SetGlobalVector("_NLot", new Vector4(-w, 0, w, d)); mask = new Texture2D(w, d, TextureFormat.R8, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; Fill(null); Shader.SetGlobalTexture(MaskId, mask);
            var land = new GameObject("Land").transform; land.SetParent(root, false); land.localPosition = new Vector3(middle.x, -0.02f, middle.y); void Add(Mesh m, Material look, float turn, uint layer) { var g = new GameObject(m.name); g.transform.SetParent(land, false); g.transform.localRotation = Quaternion.Euler(0, turn, 0); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = look; r.shadowCastingMode = ShadowCastingMode.Off; if (layer != 0) r.renderingLayerMask = layer; }
            Add(s.disc, s.flat, 0, 0); for (int i = 0; i < Slices; i++) { Add(s.near, s.land, 360f / Slices * i, RealLook.Shining); Add(s.far, s.land, 360f / Slices * i, RealLook.Shining); } // only the disc sends light back to the house
            tiles = new GraphicsBuffer(GraphicsBuffer.Target.Structured, list.Length, 16); stage.camera.farClipPlane = Far; RenderPipelineManager.beginCameraRendering += Draw; open = true;
        }
        void Fill(GrassMesh g) { var a = new byte[w * d]; if (g != null) foreach (var c in g.cells) a[c.z * w + c.x] = 255; mask.LoadRawTextureData(a); mask.Apply(false); }
        /// <summary>Where grass may grow has changed.</summary>
        public void Grass(GrassMesh g) { Fill(g); much = g == null ? 0 : Mathf.Lerp(0.45f, 1, Mathf.InverseLerp(12, 92, g.perCell)); }
        public void Close() { if (!open) return; open = false; RenderPipelineManager.beginCameraRendering -= Draw; tiles.Dispose(); garden.Dispose(); Object.Destroy(mask); stage.camera.farClipPlane = (float)Game.CameraRig.Far; }
        /// <summary>Once per frame, after sun and sky.</summary>
        public void Frame(double wind) { clock = (float)(wind % 7200); if (look-- <= 0) { look = 90; Gather(); } }
        /// <summary>The trees of the garden and around it, for their soft shade where the real shadows end.</summary>
        void Gather() { var l = new List<Vector4>(); foreach (var g in root.GetComponentsInChildren<LODGroup>()) { string n = g.name; if (l.Count >= 256 || (n != "fa" && n != "fenyo" && n != "gyumolcsfa")) continue; var p = g.transform.position; float s = g.transform.lossyScale.y; l.Add(new Vector4(middle.x - p.x, p.z - middle.y, (n == "gyumolcsfa" ? 3f : 4.8f) * s, n == "fenyo" ? 4 : 0)); } gardenTrees = l.Count; if (l.Count > 0) garden.SetData(l); }

        // ---- drawing ----
        static readonly int[] Sky = { Id("_SkySun"), Id("_SkyTop"), Id("_SkyRim"), Id("_SkyShine") }, Own = { Id("_NSun"), Id("_NTop"), Id("_NRim"), Id("_NShine") };
        void Draw(ScriptableRenderContext x, Camera camera)
        {
            if (camera != stage.camera || root == null || !root.gameObject.activeInHierarchy) { if (camera != stage.camera) Shader.SetGlobalVector(TimeId, new Vector4(0, 0, picture, 0)); return; }
            var sky = RenderSettings.skybox; if (sky != null && sky.HasVector(Sky[0])) for (int i = 0; i < 4; i++) Shader.SetGlobalVector(Own[i], sky.GetVector(Sky[i])); RenderSettings.fogStartDistance = 1500; RenderSettings.fogEndDistance = 30000; // near things need no haze; the land brings its own
            Shader.SetGlobalVector(TimeId, new Vector4(clock, before, ++picture, 1)); before = clock; Shader.SetGlobalTexture(MaskId, mask); var all = new Bounds(new Vector3(middle.x, 300, middle.y), new Vector3(26000, 3000, 26000));
            var rp = new RenderParams(s.woods) { worldBounds = all, camera = camera, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }; if ((Off & 4) == 0) { Graphics.RenderPrimitives(rp, MeshTopology.Triangles, 6, s.count); rp.material = s.shade; Graphics.RenderPrimitives(rp, MeshTopology.Triangles, 6, Mathf.Min(s.count, 9000)); if (gardenTrees > 0) { rp.material = s.shadeNear; rp.matProps = null; s.shadeNear.SetBuffer("_Trees", garden); Graphics.RenderPrimitives(rp, MeshTopology.Triangles, 6, gardenTrees); } } if (much <= 0 || !Shown) return;
            foreach (var l in want) l.Clear(); GeometryUtility.CalculateFrustumPlanes(camera, planes); planes[5].distance = 1e9f; planes[5].normal = Vector3.up; var eye = camera.transform.position; const float T = 16; int cx = Mathf.FloorToInt(eye.x / T), cz = Mathf.FloorToInt(eye.z / T), R = Mathf.CeilToInt(CardReach / T); for (int j = -R; j <= R; j++) for (int i = -R; i <= R; i++) Tile((cx + i) * T, (cz + j) * T, T, eye);
            int n = 0; Blades = 0; for (int k = 0; k < want.Length; k++) { var l = want[k]; int first = n; for (int i = 0; i < l.Count && n < list.Length; i++) list[n++] = l[i]; int many = n - first; bool card = k > 4 && k < 8; if (many == 0 || (Off & (card ? 2 : 1)) != 0) continue; int part = k > 6 ? 1 : 0, b = k > 7 ? k - 8 : k; var look = card ? k == 6 ? s.far4 : s.cardLook : s.bladeLooks[b]; var mesh = card ? s.cards[k == 6 ? 1 : 0] : s.blades[b]; block.Clear(); block.SetInt(FirstId, first); block.SetBuffer(TilesId, tiles); look.SetFloat(MuchId, much); Blades += many * (int)(mesh.GetIndexCount(part) / 3); var q = new RenderParams(look) { worldBounds = all, camera = camera, matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, motionVectorMode = MotionVectorGenerationMode.Object }; Graphics.RenderMeshPrimitives(q, mesh, part, many); } if (n > 0) tiles.SetData(list, 0, 0, n);
        }
        static float Luck(float x, float z) { int a = Mathf.RoundToInt(x), b = Mathf.RoundToInt(z); unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 1023) / 1024f; } }
        /// <summary>Splits a tile until it is fine enough for its distance.</summary>
        void Tile(float x, float z, float size, Vector3 eye)
        {
            float h = size / 2; var c = new Vector3(x + h, 0.2f, z + h); float dx = Mathf.Max(0, Mathf.Abs(eye.x - c.x) - h), dz = Mathf.Max(0, Mathf.Abs(eye.z - c.z) - h), far = Mathf.Sqrt(dx * dx + dz * dz + eye.y * eye.y); if (far > CardReach) return; float r = Mathf.Sqrt((c.x - middle.x) * (c.x - middle.x) + (c.z - middle.y) * (c.z - middle.y)); float up = r > 55 ? 8 : 0.6f; var b = new Bounds(new Vector3(c.x, up / 2 - 0.2f, c.z), new Vector3(size + 0.5f, up + 0.4f, size + 0.5f)); if (!GeometryUtility.TestPlanesAABB(planes, b)) return;
            var t = new Vector4(x, z, size, Luck(x, z)); if (size > 15 && far > 44) { if (far < Reach) want[4].Add(t); goto cards; } int thin = Meadow(x, z, size) ? 8 : 0; if (size > 7 && size < 15 && far > 25) { want[thin + 3].Add(t); return; } if (size > 3 && size < 7 && far > 13) { want[thin + 2].Add(t); return; } if (size < 3) { want[thin + (far > 6.5f ? 1 : 0)].Add(t); if (far < 15 && Inside(x, z, size)) want[6].Add(t); return; }
            for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) Tile(x + i * h, z + j * h, h, eye); cards: if (size > 15 && far < CardReach) for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) { float X = x + i * 4, Z = z + j * 4; if (Inside(X, Z, 4) && Inside(X + 3.9f, Z + 3.9f, 0)) continue; var q = new Bounds(new Vector3(X + 2, 0.5f, Z + 2), new Vector3(5, r > 55 ? 14 : 1.4f, 5)); float away = (q.center - eye).sqrMagnitude; if (away < CardReach * CardReach && GeometryUtility.TestPlanesAABB(planes, q)) want[away > 42 * 42 ? 7 : 5].Add(new Vector4(X, Z, 4, Luck(X, Z))); }
        }
        /// <summary>Nothing but meadow here: no lawn, no roadside (Blades.shader: the grass is denser there).</summary>
        bool Meadow(float x, float z, float size) { float way = z - middle.y - 15.4f; return !Inside(x, z, size) && (way > 7.9f || way + size < -7.9f) && Mathf.Abs(x - middle.x) < 115; }
        bool Inside(float x, float z, float size) => x + size > -w && x < 0 && z + size > 0 && z < d;
    }
}
