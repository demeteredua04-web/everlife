using System.Collections.Generic;
using System.IO;
using Everlife.Core;
using Everlife.Game;
using Everlife.People;
using UnityEngine;
using UnityEngine.UIElements;

namespace Everlife.Unity
{
    /// <summary>The only component in the scene. Loads the data, puts the parts together and runs them once per frame.</summary>
    public sealed class Boot : MonoBehaviour
    {
        public static Boot Now { get; private set; }
        /// <summary>For pictures taken by a tool: a fixed picture size, and no saved games touched.</summary>
        public static Vector2Int Size; public static bool Test;
        /// <summary>Picture quality to start with: Telefon, PC (as in the browser) or Valodi (realistic); null = what suits this computer. Also: Everlife.exe -look PC</summary>
        public static string Look;
        /// <summary>Tests must set this (or start the game with -saves folder), otherwise they work in the player's own saved games.</summary>
        public static string SaveFolder;
        static string Word(string n) { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        public GameSession Game { get; private set; } public Stage Stage { get; private set; } public LotWorld World { get; private set; } public Finishes Finishes { get; private set; } public Audio Sound { get; private set; } public ICrowd Crowd; public StudioView Studio { get; private set; } public Thumbs Thumbs { get; private set; } public App App { get; private set; } public UiView View { get; private set; } IPeopleLooks looks; Controls controls;
        /// <summary>Screen pixels per point. The game and the interface count in points, like a browser: about 1/96 inch on a PC, 1/160 inch on a phone.</summary>
        public static float Scale { get { if (Size.x > 0) return 1; float d = Screen.dpi; return d <= 0 ? 1 : Phone ? Mathf.Clamp(d / 160, 1, 4) : Mathf.Clamp(Mathf.Round(d / 96 * 4) / 4, 1, 3); } }
        public static bool Phone => Application.isMobilePlatform;

        void Awake()
        {
            Now = this; Application.targetFrameRate = Phone ? 60 : -1; QualitySettings.vSyncCount = Phone ? 0 : 1; string look = Look ?? Word("-look") ?? (Phone ? "Telefon" : RealLook.Able ? RealLook.Level : "PC"); int level = System.Array.IndexOf(QualitySettings.names, look); if (level >= 0) QualitySettings.SetQualityLevel(level, true); Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (!Db.Ready) Db.Load(Files.Text("everlife-data")); Finishes = new Finishes(Art.Load(Files.Text("Models/art"))); PeopleData.Load(Files.Bytes("people")); Person.Prepare(); HairMaker.Prepare(); looks = new PeopleLooks(new Pictures(Phone ? 4 : 12), Finishes, Phone); Crowd = new Crowd(looks, Finishes, Phone); Studio = new StudioView(looks, Finishes, Phone); var models = new Models(Finishes); Thumbs = new Thumbs(models, looks, Finishes, Phone); World = new LotWorld(models, Crowd, Phone); Game = new GameSession(World, Test ? new MemoryStore() : (ISaveStore)new FileStore(SaveFolder ?? Word("-saves") ?? Path.Combine(Application.persistentDataPath, "mentesek")), Studio);
            Stage = new Stage(Game.Camera, Game.Light); World.stage = Stage; if (RealLook.On) Game.Camera.Lowest = 0.03; Sound = new Audio(gameObject); Game.OnSound = Sound.Play; if (!Test) { App = new App(Game); View = new UiView(App, Thumbs, new GameObject("Interface")); controls = new Controls(Game, View.Area); } if (Speed.Wanted) gameObject.AddComponent<Speed>(); if (Tour.Wanted) gameObject.AddComponent<Tour>();
        }
        /// <summary>A ready-made family in one of the three houses, for pictures taken by a tool.</summary>
        public void Family(int house, uint seed = 7)
        {
            Js.Random = Js.Rng(seed); var mum = Create.NewSim("female", "felnott", "Kovács"); var dad = Create.NewSim("male", "felnott", "Kovács"); var kid = Create.NewSim("female", "kisiskolas", "Kovács"); kid.parentIds = new List<string> { mum.id, dad.id }; mum.partnerId = dad.id; dad.partnerId = mum.id;
            Game.Load(Create.NewGame("Kovács", new List<Sim> { mum, dad, kid }, Db.T.HOUSES[house].Make(), 5000), "");
        }
        void Update()
        {
            double w = (Size.x > 0 ? Size.x : Screen.width) / Scale, h = (Size.y > 0 ? Size.y : Screen.height) / Scale; if (View != null) View.Resize(w, h, controls.Touch); else if (Game.Camera.Width != w || Game.Camera.Height != h) Game.Camera.Resize(w, h);
            controls?.Tick(); looks.Frame(); if (App != null) App.Tick(Time.unscaledDeltaTime); else Game.Tick(Time.unscaledDeltaTime); bool editing = Studio.Frame(Game.Studio, Game.InStudio, Stage, World, w, h); Stage.Frame(); Stage.Light(); View?.Tick(Time.unscaledDeltaTime); Thumbs.Tick(Stage, editing);
        }
        void OnApplicationPause(bool away) { if (Game == null) return; Game.InBackground = away; if (away) Game.Save(); else Finishes.Restore(); }
        void OnApplicationFocus(bool here) { if (Game == null) return; if (!here) { if (controls != null) controls.Off(); else Game.KeysOff(); } }
        void OnApplicationQuit() { if (Game != null) Game.Save(); }
        void OnDestroy() { if (Now == this) Now = null; }
    }
}
