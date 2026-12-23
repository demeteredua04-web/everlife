using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Game
{
    /// <summary>A piece of furniture under the pointer. color: the material that was hit; plain: visible, opaque and of one colour (the pipette can use it).</summary>
    public struct ObjectHit { public string id; public double distance; public Rgb color; public bool plain; }
    /// <summary>A person, or the mood heart above their head, under the pointer.</summary>
    public struct PersonHit { public string simId; public bool heart; public double distance; }

    /// <summary>
    /// What the drawing side has to offer. GameSession calls it; it reads everything it needs from the session.
    /// Rays and positions are in three.js space; the Unity adapter converts.
    /// </summary>
    public interface IWorld
    {
        /// <summary>A lot was opened (start, church trip, coming home): build ground, house, furniture and people from g.Lot.</summary>
        void Open(GameSession g);
        void Close();
        /// <summary>Walls, floors, roof and furniture changed.</summary>
        void Rebuild();
        /// <summary>Only furniture changed: added, removed, moved, recoloured, switched on or off, or hidden (g.Hidden).</summary>
        void SyncObjects();
        void MakeRoof();
        /// <summary>The grass avoids furniture and floors; also after a change of quality.</summary>
        void RefreshGrass();
        /// <summary>What is shown changed: g.Level, g.Outside, g.Eye, g.WallMode or g.ShowCeiling.</summary>
        void ShowLevel();
        void ApplyQuality(Quality q);
        /// <summary>Nearest person or heart, only visible ones.</summary>
        bool PickPerson(Ray r, out PersonHit hit);
        /// <summary>All visible furniture of the shown storey (from outside: of every storey) along the ray, nearest first.</summary>
        void PickObjects(Ray r, List<ObjectHit> hits);
        /// <summary>The building itself: walls, roofs, floors, the church's outer shell.</summary>
        bool PickShell(Ray r, out double distance);
        /// <summary>Where a person is drawn now (their feet).</summary>
        bool PersonAt(string simId, out V3 feet);
        /// <summary>Where their speech bubble starts, a little above the heart.</summary>
        bool BubbleAt(string simId, out V3 p);
        /// <summary>Moves the figures and everything else that lives. speed: 0 = the game stands still, else 1, 2, 3 (6 while skipping the night).</summary>
        void Update(double dt, double speed);
    }

    /// <summary>
    /// A world made of simple boxes that draws nothing. Enough for tests, and for the first Unity version until real meshes can be hit.
    /// </summary>
    public class BoxWorld : IWorld
    {
        protected GameSession g;
        public virtual void Open(GameSession g) => this.g = g; public virtual void Close() => g = null;
        public virtual void Rebuild() { } public virtual void SyncObjects() { } public virtual void MakeRoof() { } public virtual void RefreshGrass() { } public virtual void ShowLevel() { } public virtual void ApplyQuality(Quality q) { } public virtual void Update(double dt, double speed) { }

        /// <summary>Distance at which the ray enters a box; false if it misses.</summary>
        public static bool Box(Ray r, double x0, double y0, double z0, double x1, double y1, double z1, out double d)
        {
            double t0 = 0, t1 = 1e9; Slab(r.o.x, r.d.x, x0, x1, ref t0, ref t1); Slab(r.o.y, r.d.y, y0, y1, ref t0, ref t1); Slab(r.o.z, r.d.z, z0, z1, ref t0, ref t1); d = t0; return t0 <= t1;
        }
        internal static void Slab(double o, double d, double lo, double hi, ref double t0, ref double t1) { double a = (lo - o) / d, b = (hi - o) / d; t0 = Math.Max(t0, Math.Min(a, b)); t1 = Math.Min(t1, Math.Max(a, b)); }

        public virtual bool PickPerson(Ray r, out PersonHit hit)
        {
            hit = default; if (g?.Engine == null) return false; bool any = false;
            foreach (var s in g.Engine.Present)
            {
                if (!PersonAt(s.id, out var p) || Lots.LevelOf(g.Lot, s.position.z) != g.Level && !g.Outside) continue;
                if (Box(r, p.x - 0.3, p.y, p.z - 0.3, p.x + 0.3, p.y + 1.7, p.z + 0.3, out double d) && (!any || d < hit.distance)) { any = true; hit = new PersonHit { simId = s.id, distance = d }; }
                if (Box(r, p.x - 0.2, p.y + 1.75, p.z - 0.2, p.x + 0.2, p.y + 2.15, p.z + 0.2, out d) && (!any || d < hit.distance)) { any = true; hit = new PersonHit { simId = s.id, distance = d, heart = true }; }
            }
            return any;
        }
        public virtual void PickObjects(Ray r, List<ObjectHit> hits)
        {
            hits.Clear(); var l = g.Lot; int S = Lots.Stride(l);
            foreach (var o in l.objects.Values)
            {
                int n = Lots.LevelOf(l, Lots.Center(o).z); if ((!g.Outside && n != g.Level) || g.Hidden.Contains(o.id)) continue; var q = Lots.RectOf(o); double up = n * Lots.LevelH, back = n * S;
                if (Box(r, q.x0, q.y0 + up, q.z0 - back, q.x1, q.y1 + up, q.z1 - back, out double d)) hits.Add(new ObjectHit { id = o.id, distance = d, plain = o.colors.Count > 0, color = o.colors.Count > 0 ? Rgb.Hex(o.colors[0]) : default });
            }
            hits.Sort((a, b) => a.distance.CompareTo(b.distance));
        }
        public virtual bool PickShell(Ray r, out double distance) { distance = 0; return false; }
        public virtual bool PersonAt(string simId, out V3 feet)
        {
            feet = default; var s = g?.Engine == null ? null : g.State.sims[simId]; if (s == null || s.location != "home") return false; Lots.Lift(g.Lot, s.position.z, out double y, out double z, out _); feet = new V3(s.position.x, y + (s.position.h ?? 0), z); return true;
        }
        public virtual bool BubbleAt(string simId, out V3 p) { bool ok = PersonAt(simId, out p); p.y += 1.95; return ok; }
    }

    public enum MarkKind { Box, Tile, Post }
    /// <summary>A see-through helper shape while building; drawn over everything (no depth test). Box: centre and size. Tile: flat square. Post: cylinder, size.x is its width.</summary>
    public struct Mark { public MarkKind kind; public V3 pos, size; public string color; public double opacity; public int order; }

    /// <summary>Names of the sounds and the tones the browser game makes them from.</summary>
    public static class Sounds
    {
        public const string Tap = "tap", Good = "jo", Money = "penz", Bad = "rossz", Drop = "lerak";
        /// <summary>One sine tone: frequency (Hz), start and length (seconds).</summary>
        public struct Tone { public double hz, at, len; public Tone(double hz, double at, double len) { this.hz = hz; this.at = at; this.len = len; } }
        static readonly Dictionary<string, Tone[]> Table = new Dictionary<string, Tone[]>
        {
            [Tap] = new[] { new Tone(520, 0, 0.05) }, [Good] = new[] { new Tone(523, 0, 0.12), new Tone(659, 0.1, 0.12), new Tone(784, 0.2, 0.2) }, [Money] = new[] { new Tone(880, 0, 0.07), new Tone(1175, 0.07, 0.16) },
            [Bad] = new[] { new Tone(262, 0, 0.14), new Tone(208, 0.12, 0.2) }, [Drop] = new[] { new Tone(180, 0, 0.09), new Tone(240, 0.05, 0.07) },
        };
        public static Tone[] Of(string kind) => Table[kind];
        /// <summary>Loudest gain; every tone rises to it in 12 ms and then fades exponentially to silence.</summary>
        public static double Gain(string kind) => kind == Tap ? 0.035 : 0.07;
    }
}
