using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Game
{
    public sealed partial class GameSession
    {
        // The drawing side passes on every pointer (mouse button or finger) and key; pixels from the top left corner of the picture.
        // Taps on buttons and panels must not be passed on.

        /// <summary>What a drag does: move or turn the camera, draw, pull the ghost, pick up a placed piece, push it, shape the figure.</summary>
        enum Gest { Move, Turn, Draw, Ghost, PickUp, Push, Shape }
        sealed class Pointer { public int id, button; public double x, y, sx, sy; public bool mouse; }
        readonly List<Pointer> pointers = new List<Pointer>(); bool moved, multi, pad; double fingers, angle, midX, midY, padT = -1e9; Gest act;
        struct Edge { public double x, y; public bool draw; }
        Edge? edge; readonly HashSet<string> keys = new HashSet<string>(); double CamSpeed => Engine?.st.settings.camSpeed ?? 1;
        /// <summary>Camera movement from the buttons on the screen, each -1…1.</summary>
        public double PadX, PadY, PadTurn, PadZoom;
        /// <summary>"" = normal, "crosshair" while the pipette waits, "grab" over a part that can be shaped.</summary>
        public string Cursor { get; private set; } = "";

        public void PointerDown(int id, double x, double y, int button = 0, bool mouse = true, bool ctrl = false, bool shift = false, bool alt = false)
        {
            pointers.RemoveAll(q => q.id == id); pointers.Add(new Pointer { id = id, x = x, y = y, sx = x, sy = y, button = button, mouse = mouse });
            if (pointers.Count == 1) { moved = multi = false; act = Engine != null || InStudio ? Gesture(x, y, button, mouse, ctrl || shift || alt) : Gest.Move; if (Eye && !InStudio && act == Gest.Move && button != 1) act = Gest.Turn; return; }
            multi = true; if (act == Gest.Shape) Studio.Drop(); if (act == Gest.Draw) { drag = null; ClearMarks(); } edge = null; Two(out fingers, out angle, out midX, out midY);
        }
        void Two(out double d, out double an, out double mx, out double my) { Pointer a = pointers[0], b = pointers[1]; d = Js.Hypot(a.x - b.x, a.y - b.y); an = Math.Atan2(b.y - a.y, b.x - a.x); mx = (a.x + b.x) / 2; my = (a.y + b.y) / 2; }
        /// <summary>What the drag that starts now should do. The camera can always be moved, even with a tool in hand.</summary>
        Gest Gesture(double x, double y, int button, bool mouse, bool modifier)
        {
            if (InStudio) return button == 0 && Studio.GrabAt(x, y) ? Gest.Shape : Gest.Turn; if (button == 1 || (Sampler != null && button == 0)) return Gest.Move; if (button == 2 || modifier) return Gest.Turn; if (keys.Contains(" ")) return Gest.Move;
            var r = Camera.RayAt(x, y); if (Ghost != null) return OnGhostAt(r, mouse ? 0.15 : 0.7) ? Gest.Ghost : Gest.Move; if (Picked != null && Mode == Modes.Buy && PickObject(r, out var o, out _) && o.id == Picked) return Gest.PickUp;
            if (Mode == Modes.Build && (Tool == Tools.Wall || Tool == Tools.Room || Tool == Tools.Floor) && CameraRig.Ground(r, Level * Lots.LevelH, out double gx, out double gz) && gx > -0.6 && gz > -0.6 && gx < Lot.size.w + 0.6 && gz < Lot.size.d + 0.6 && StartDraw(r)) return Gest.Draw; return Gest.Move;
        }
        public void PointerMove(int id, double x, double y, bool mouse = true)
        {
            var p = pointers.Find(q => q.id == id);
            if (p == null)
            {   // hovering
                if (!mouse) return; if (InStudio) { Cursor = Studio.Hover(x, y) ? "grab" : ""; return; } if (Engine == null) return; Cursor = Sampler != null ? "crosshair" : ""; if (Sampler != null) return; var h = Camera.RayAt(x, y); if (Ghost != null) GhostTo(h); else if (Mode == Modes.Build && Tool != null) MoveDraw(h, true); return;
            }
            double dx = x - p.x, dy = y - p.y; p.x = x; p.y = y; bool far = Js.Hypot(p.x - p.sx, p.y - p.sy) > (p.mouse ? 5 : 9);
            if (far && !moved && !multi) { moved = true; if (act == Gest.PickUp) { var o = Picked != null ? Lot.objects[Picked] : null; act = Gest.Move; if (o != null) { StartGhost(o.defId, o.colors.ToList(), o); act = Gest.Push; } } } if (!moved && !multi) return;
            if (multi && pointers.Count >= 2)
            {
                Two(out double d, out double an, out double mx, out double my); if (fingers > 0) { double f = fingers / Math.Max(20, d); if (InStudio) Studio.Zoom(f); else Camera.Zoom(f); } double da = an - angle; if (da > Math.PI) da -= Math.PI * 2; if (da < -Math.PI) da += Math.PI * 2;
                if (!InStudio) { if (d > 60) Camera.Turn(da); Camera.Pan((mx - midX) * CamSpeed, (my - midY) * CamSpeed); Following = false; } fingers = d; angle = an; midX = mx; midY = my; return;
            }
            if (multi) return; if (InStudio) { if (act == Gest.Shape) Studio.DragTo(p.x, p.y, p.x - p.sx, p.y - p.sy); else Studio.Rotate(dx, dy); return; }
            if (act == Gest.Draw) { MoveDraw(Camera.RayAt(p.x, p.y)); edge = new Edge { x = p.x, y = p.y, draw = true }; } else if (act == Gest.Ghost || act == Gest.Push) { if (Ghost != null) GhostTo(Camera.RayAt(p.x, p.y)); edge = new Edge { x = p.x, y = p.y }; }
            else if (act == Gest.Turn) Camera.Rotate(dx * CamSpeed, dy * CamSpeed); else { Camera.Pan(dx * CamSpeed, dy * CamSpeed); Following = false; }
        }
        /// <summary>cancelled: the system took the pointer away.</summary>
        public void PointerUp(int id, bool cancelled = false)
        {
            var p = pointers.Find(q => q.id == id); if (p == null) return; pointers.Remove(p); edge = null; if (multi) { if (pointers.Count == 0) multi = false; return; } if (InStudio) { if (act == Gest.Shape) Studio.Drop(); return; }
            if (act == Gest.Draw) { if (!cancelled) EndDraw(Camera.RayAt(p.x, p.y), moved); else { drag = null; ClearMarks(); } return; }
            if (act == Gest.Push) { if (moved && Ghost != null) { if (!cancelled && Ghost.ok) { string was = Ghost.moving; if (PlaceGhost() && was != null) OnTapObject(Lot.objects[was], p.x, p.y); } else OnMsg("Ide nem fér. Húzd máshová, vagy nyomd meg a Mégse gombot."); } return; }
            if (!moved && !cancelled && p.button == 0) Tap(p.x, p.y, p.mouse);
        }
        /// <summary>The mouse left the picture.</summary>
        public void PointerLeave() { if (pointers.Count == 0) ClearMarks(); Studio.Leave(); }
        /// <summary>
        /// Mouse wheel zooms; on a touchpad two fingers move and pinching (arrives as ctrl) zooms. dx, dy: pixels as in a browser (one notch is about 100).
        /// notch: the raw wheel value, a multiple of 120 for a real wheel; pixels = false when the system counts in lines. ms: any running clock.
        /// </summary>
        public void Wheel(double dx, double dy, bool ctrl, bool shift, double ms, double notch = 120, bool pixels = true)
        {
            if (ms - padT > 250) pad = false; if (!ctrl && pixels && (dx != 0 || (Math.Abs(dy) < 40 && Math.Abs(notch) % 120 != 0))) pad = true; padT = ms; if (InStudio) { Studio.Zoom(Math.Exp(Js.Clamp(dy, -60, 60) * (ctrl ? 0.01 : 0.0022))); return; }
            if (ctrl) Camera.Zoom(Math.Exp(Js.Clamp(dy, -40, 40) * 0.011)); else if (shift && !Eye) Camera.Rotate((dx != 0 ? dx : dy) * 0.6, 0); else if (pad) { Camera.Pan(-dx * CamSpeed, -dy * CamSpeed); Following = false; } else Camera.Zoom(Math.Exp(Js.Clamp(dy, -60, 60) * 0.0022));
        }
        /// <summary>key: as in a browser, lower case ("a", " ", "escape", "."). Do not pass on keys typed into a text field.</summary>
        public void KeyDown(string key, bool ctrl = false, bool shift = false)
        {
            string k = key.ToLowerInvariant(); if (ctrl && (k == "z" || k == "y")) { if (k == "y" || shift) Redo(); else Undo(); return; } if (ctrl) return; keys.Add(k);
            if (Ghost != null && (k == "r" || k == ".")) RotateGhost(1); if (Ghost != null && k == ",") RotateGhost(-1); OnKey(k);
        }
        public void KeyUp(string key) => keys.Remove(key.ToLowerInvariant());
        /// <summary>The window lost the keyboard.</summary>
        public void KeysOff() => keys.Clear();

        void CameraKeys(double dt)
        {
            double s = dt * 620; bool w = keys.Contains("w"), a = keys.Contains("a"), z = keys.Contains("s"), d = keys.Contains("d"), plus = keys.Contains("+"); if (w) Camera.Pan(0, s); if (z) Camera.Pan(0, -s); if (a) Camera.Pan(s, 0); if (d) Camera.Pan(-s, 0);
            if (keys.Contains("q")) Camera.Rotate(dt * 280, 0); if (keys.Contains("e")) Camera.Rotate(-dt * 280, 0); if (w || a || z || d) Following = false;
            if (PadX != 0 || PadY != 0) Camera.Pan(-PadX * dt * 780, -PadY * dt * 780); if (PadTurn != 0) Camera.Rotate(-PadTurn * dt * 280, 0); if (PadZoom != 0 || plus || keys.Contains("-")) Camera.Zoom(Math.Exp((PadZoom != 0 ? PadZoom : plus ? -1 : 1) * dt * 1.5));
            // while drawing or dragging, the picture scrolls by itself near the edge of the screen
            if (edge == null) return; var E = edge.Value; const double m = 46; double bottom = Camera.Height - Camera.Lift, left = Camera.Side != 0 ? 84 : 0, right = Camera.Width - Math.Max(0, Camera.Side + left); int ex = E.x < m + left ? -1 : E.x > right - m ? 1 : 0, ey = E.y < m + 50 ? -1 : E.y > bottom - m ? 1 : 0;
            if (ex != 0 || ey != 0) { Camera.Pan(-ex * dt * 420, -ey * dt * 420); var r = Camera.RayAt(E.x, E.y); if (E.draw) MoveDraw(r); else if (Ghost != null) GhostTo(r); }
        }

        /// <summary>A tap or click that was not a drag.</summary>
        public void Tap(double px, double py, bool mouse)
        {
            if (Engine == null) return; var r = Camera.RayAt(px, py); if (Sampler != null) { TakeSample(r); return; } if (Ghost != null) { GhostTo(r); if (mouse) PlaceGhost(); return; }
            if (Outside && InChurch) { arriving = false; SetEye(); return; }
            if (Mode == Modes.Live || Mode == Modes.Family)
            {
                bool person = World.PickPerson(r, out var s), thing = PickObject(r, out var o, out double d); if (person && (!thing || s.distance < d + 0.6 || s.heart)) { Beep(Sounds.Tap); OnTapSim(State.sims[s.simId], s.heart); return; }
                if (thing) { Beep(Sounds.Tap); OnTapObject(o, px, py); return; } if (Gnd(r, 0, out double x, out double z)) OnTapGround(x, z, px, py); return;
            }
            if (Mode == Modes.Build && Tool != null) { MoveDraw(r); EndDraw(r, false); return; }
            if (Mode == Modes.Buy || Mode == Modes.Build) { bool hit = PickObject(r, out var o, out _); Picked = hit ? o.id : null; if (hit) { Beep(Sounds.Tap); OnTapObject(o, px, py); } else OnTapGround(-1, -1, px, py); }
        }
        readonly List<ObjectHit> hits = new List<ObjectHit>();
        /// <summary>The furniture meant by a tap: carpets and ceiling lamps do not cover what stands behind them.</summary>
        bool PickObject(Ray r, out PlacedObject o, out double distance)
        {
            o = null; distance = 0; World.PickObjects(r, hits); int n = hits.Count; if ((Outside || Eye) && World.PickShell(r, out double wall)) while (n > 0 && hits[n - 1].distance > wall + 0.05) n--;
            double best = 1e9; for (int i = 0; i < n; i++) { var q = Lot.objects[hits[i].id]; if (q == null) continue; string l = Db.Obj[q.defId].layer; double d = hits[i].distance + (l == "floor" ? 3 : l == "ceiling" ? 1.5 : 0); if (d < best) { best = d; o = q; distance = hits[i].distance; } } return o != null;
        }
        /// <summary>The point of the shown storey's floor (or y metres above it) along the ray, as a place on the plan.</summary>
        public bool Gnd(Ray r, double y, out double x, out double z) { bool ok = CameraRig.Ground(r, y + Level * Lots.LevelH, out x, out z); z += Level * Lots.Stride(Lot); return ok; }
    }
}
