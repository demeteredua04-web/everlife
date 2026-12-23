using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Game
{
    /// <summary>A line of sight: where it starts and its direction (length 1).</summary>
    public struct Ray { public V3 o, d; public Ray(V3 o, V3 d) { this.o = o; this.d = d; } }

    /// <summary>Where the camera may walk when looking from eye height, and the square pillars it goes around.</summary>
    public sealed class EyeBox { public double x0, z0, x1, z1; public double[][] posts; }

    /// <summary>
    /// The camera: a point it looks at, yaw, pitch and distance. Input changes the goal, Update() eases towards it.
    /// Same numbers as src/render/stage.ts. Angles are radians, space is three.js space (right-handed, y up).
    /// </summary>
    public sealed class CameraRig
    {
        struct View { public V3 target; public double yaw, pitch, dist; }
        static readonly View Start = new View { target = new V3(10, 0.8, 10), yaw = 0.55, pitch = 0.82, dist = 22 }; View now = Start, goal = Start;
        public const double Near = 0.3, Far = 320;

        public V3 Target => now.target; public double Yaw => now.yaw; public double Pitch => now.pitch; public double Dist => now.dist;
        public V3 GoalTarget => goal.target; public double GoalYaw => goal.yaw; public double GoalPitch => goal.pitch;
        /// <summary>The distance it is moving to ("closeUp").</summary>
        public double GoalDist => goal.dist;
        /// <summary>Size of the lot; limits panning.</summary>
        public double BoundsW = 20, BoundsD = 20;
        /// <summary>The flattest angle when turning. 0.22 as in the browser; the realistic look goes lower, because there is a landscape to see.</summary>
        public double Lowest = 0.22;

        // ---- screen ----
        public double Width = 1280, Height = 720;
        /// <summary>Vertical field of view, degrees.</summary>
        public double Fov { get; private set; } = 36;
        public double Aspect { get; private set; } = 1;
        /// <summary>Height of a panel at the bottom (px): the picture slides up so that nothing important is hidden.</summary>
        public double Lift;
        /// <summary>The same sideways: width of the panel on the right minus the menu on the left (px).</summary>
        public double Side;
        double liftNow, sideNow, offX, offY;
        /// <summary>By how many pixels the picture is shifted right now (three.js setViewOffset x and y).</summary>
        public double ShiftX => offX; public double ShiftY => offY;
        public void Resize(double w, double h) { Width = w; Height = h; Aspect = w / h; Fov = Eye != null ? 62 : w < h ? 46 : 36; liftNow += 1; }

        // ---- moving ----
        public void Frame(double w, double d) { BoundsW = w; BoundsD = d; goal.target = new V3(w * 0.48, 0.8, d * 0.5); goal.dist = Math.Max(w, d) * 1.02; goal.yaw = 0.5; goal.pitch = 0.86; Snap(); }
        /// <summary>Jumps to the goal at once.</summary>
        public void Snap() => now = goal;
        /// <summary>Dragging by dx, dy pixels to look around.</summary>
        public void Rotate(double dx, double dy) { if (Eye != null) { goal.yaw += dx * 0.0042; goal.pitch = Js.Clamp(goal.pitch - dy * 0.0042, -1.35, 0.7); return; } goal.yaw -= dx * 0.006; goal.pitch = Js.Clamp(goal.pitch + dy * 0.005, Lowest, 1.5); }
        public void Turn(double a) => goal.yaw += a;
        /// <summary>Lifts the view to another storey.</summary>
        public void ToLevel(double y) => goal.target.y = 0.8 + y;
        /// <summary>From far away, showing the whole house.</summary>
        public void Wide(double y) { goal.target = new V3(BoundsW * 0.48, 1.6 + y, BoundsD * 0.5); goal.dist = Math.Max(BoundsW, BoundsD) * 1.25; goal.pitch = 0.4; }
        /// <summary>The church building from the front.</summary>
        public void Facade() { goal.target = new V3(BoundsW / 2, 9.5, BoundsD * 0.6); goal.dist = 52; goal.pitch = 0.16; goal.yaw = 0.42; Snap(); }

        /// <summary>Looking from eye height: the camera walks inside the space, dragging looks around. Null = normal view.</summary>
        public EyeBox Eye { get; private set; }
        public void SetEye(EyeBox e, double x = 0, double z = 0, double yaw = 0, double pitch = -0.12) { Eye = e; Resize(Width, Height); if (e != null) { goal.target = new V3(x, 1.66, z); goal.yaw = yaw; goal.pitch = pitch; goal.dist = 5; KeepIn(); Snap(); } }
        void KeepIn()
        {
            var e = Eye; goal.target.y = 1.66; const double r = 1.35;
            foreach (var p in e.posts) { double dx = goal.target.x - p[0], dz = goal.target.z - p[1]; if (Math.Abs(dx) < r && Math.Abs(dz) < r) { if (Math.Abs(dx) > Math.Abs(dz)) goal.target.x = p[0] + (dx < 0 ? -r : r); else goal.target.z = p[1] + (dz < 0 ? -r : r); } }
            goal.target.x = Js.Clamp(goal.target.x, e.x0, e.x1); goal.target.z = Js.Clamp(goal.target.z, e.z0, e.z1);
        }
        /// <summary>Switches between looking straight down and at an angle; true when it is now from above.</summary>
        public bool TopView() { if (Eye != null) { goal.pitch = goal.pitch < -0.8 ? -0.12 : -1.25; return goal.pitch < -0.8; } goal.pitch = goal.pitch > 1.35 ? 0.82 : 1.5; return goal.pitch > 1.35; }
        public void Zoom(double f)
        {
            if (Eye != null) { double L = Math.Log(f) * 9; goal.target.x += Math.Sin(now.yaw) * L; goal.target.z += Math.Cos(now.yaw) * L; KeepIn(); return; }
            goal.dist = Js.Clamp(goal.dist * f, 1.6, 85);
        }
        /// <summary>Dragging the ground by dx, dy pixels.</summary>
        public void Pan(double dx, double dy)
        {
            double s = Math.Sin(now.yaw), c = Math.Cos(now.yaw);
            if (Eye != null) { const double q = 0.007; goal.target.x -= (dx * c + dy * s) * q; goal.target.z -= (-dx * s + dy * c) * q; KeepIn(); return; }
            double k = now.dist * 0.0016; goal.target.x = Js.Clamp(goal.target.x - (dx * c + dy * s) * k, -4, BoundsW + 4); goal.target.z = Js.Clamp(goal.target.z - (-dx * s + dy * c) * k, -4, BoundsD + 4);
        }
        /// <summary>Moves over to a place; dist 0 keeps the distance.</summary>
        public void Focus(double x, double y, double z, double dist = 0) { if (Eye != null) { Follow(x, z); return; } goal.target = new V3(x, y, z); if (dist != 0) goal.dist = dist; }
        public void Follow(double x, double z) { if (Eye != null) { x += Math.Sin(now.yaw) * 2.6; z += Math.Cos(now.yaw) * 2.6; goal.target = new V3(x, 1.66, z); KeepIn(); return; } goal.target.x = x; goal.target.z = z; }

        // ---- every frame ----
        public V3 Position { get; private set; }
        /// <summary>The point it looks at (not the same as Target when looking from eye height).</summary>
        public V3 LookAt { get; private set; }
        /// <summary>Camera axes: to the right, up, and backwards (away from what it sees).</summary>
        public V3 Right { get; private set; } = new V3(1, 0, 0); public V3 Up { get; private set; } = V3.Up; public V3 Back { get; private set; } = new V3(0, 0, 1);
        public void Update(double dt)
        {
            if (Math.Abs(Lift - liftNow) > 0.5 || Math.Abs(Side - sideNow) > 0.5)
            {
                double e = Math.Min(1, dt * 7); liftNow += (Lift - liftNow) * e; sideNow += (Side - sideNow) * e;
                if (liftNow < 1 && Lift == 0 && Math.Abs(sideNow) < 1 && Side == 0) { liftNow = sideNow = 0; offX = offY = 0; } else { offX = sideNow / 2; offY = liftNow / 2; }
            }
            double k = 1 - Math.Exp(-dt * 10); now.target = V3.Lerp(now.target, goal.target, k); now.yaw += (goal.yaw - now.yaw) * k; now.pitch += (goal.pitch - now.pitch) * k; now.dist += (goal.dist - now.dist) * k;
            var t = now.target; double cp = Math.Cos(now.pitch), sp = Math.Sin(now.pitch), sy = Math.Sin(now.yaw), cy = Math.Cos(now.yaw);
            if (Eye != null) { Position = t; LookAt = new V3(t.x - sy * cp, t.y - sp, t.z - cy * cp); } else { Position = new V3(t.x + sy * cp * now.dist, Math.Max(0.5, t.y + sp * now.dist), t.z + cy * cp * now.dist); LookAt = t; }
            var back = Position - LookAt; if (back.LengthSq == 0) back.z = 1; back = back.Normalized; var right = V3.Up.Cross(back); if (right.LengthSq == 0) { back.z += 0.0001; back = back.Normalized; right = V3.Up.Cross(back); }
            Right = right.Normalized; Back = back; Up = back.Cross(Right);
        }

        // ---- between screen and world (pixels from the top left corner of the picture) ----
        public Ray RayAt(double px, double py)
        {
            double nx = px / Width * 2 - 1, ny = 1 - py / Height * 2, tan = Math.Tan(Fov * Math.PI / 360);
            var d = Right * (tan * Aspect * (nx + 2 * offX / Width)) + Up * (tan * (ny - 2 * offY / Height)) - Back; return new Ray(Position, d.Normalized);
        }
        /// <summary>Where the ray meets the horizontal plane at height y; false when it looks upwards.</summary>
        public static bool Ground(Ray r, double y, out double x, out double z) { x = z = 0; if (r.d.y > -0.01) return false; double t = (y - r.o.y) / r.d.y; x = r.o.x + r.d.x * t; z = r.o.z + r.d.z * t; return true; }
        /// <summary>Where a point of the world is on the screen; false when it is behind the camera or too far.</summary>
        public bool Screen(V3 p, out double x, out double y)
        {
            var q = p - Position; double w = -q.Dot(Back), tan = Math.Tan(Fov * Math.PI / 360), nx = q.Dot(Right) / (w * tan * Aspect) - 2 * offX / Width, ny = q.Dot(Up) / (w * tan) + 2 * offY / Height;
            x = (nx + 1) / 2 * Width; y = (1 - ny) / 2 * Height; double pz = (Far + Near) / (Far - Near) - 2 * Far * Near / (Far - Near) / w; return pz < 1;
        }
    }
}
