using System;
using System.Collections.Generic;
using System.IO;
using Everlife.Core;
using Everlife.Game;
using Everlife.Geometry;

/// <summary>Replays camera.mjs on CameraRig and Daylight and reports the largest difference.</summary>
static class CameraCheck
{
    sealed class Op { public string n; public List<double> a; }
    sealed class Lit { public List<double[]> spots, lit; public double[] target; }
    sealed class Data { public List<Op> ops; public List<double[]> @out, light; public Lit lamps; }
    static double worst; static string where; static int bad, count;
    static void Same(string w, double a, double b) { count++; double d = Math.Abs(a - b) / Math.Max(1, Math.Abs(b)); if (!(d <= worst)) { worst = d; where = w + " C# " + a + " original " + b; } if (!(d < 1e-6)) { if (bad++ < 12) Console.WriteLine("DIFFERS " + w + ": C# " + a + ", original " + b); } }
    static void Report(string name) { Console.WriteLine(name + ": " + count + " numbers, " + bad + " differ, largest difference " + worst.ToString("0.0e0") + (where != null ? " (" + where + ")" : "")); worst = 0; where = null; count = 0; bad = 0; }
    public static int Run(string file)
    {
        var d = Json.Read<Data>(File.ReadAllText(file)); var c = new CameraRig(); int total = 0; string[] names = { "target.x", "target.y", "target.z", "yaw", "pitch", "dist", "goal dist", "fov", "pos.x", "pos.y", "pos.z", "ray1.x", "ray1.y", "ray1.z", "ray2.x", "ray2.y", "ray2.z", "ground.x", "ground.z", "screen.x", "screen.y" };
        var eye = new EyeBox { x0 = 8.7, x1 = 23.3, z0 = 8.8, z1 = 35.2, posts = new[] { new double[] { 11, 14 }, new double[] { 21, 14 }, new double[] { 11, 24 }, new double[] { 21, 24 } } };
        for (int i = 0; i < d.ops.Count; i++)
        {
            var a = d.ops[i].a; double A(int k) => k < a.Count ? a[k] : 0;
            switch (d.ops[i].n)
            {
                case "resize": c.Resize(A(0), A(1)); break; case "eye": c.SetEye(A(0) != 0 ? eye : null, A(1), A(2), A(3), A(4)); break; case "lift": c.Lift = A(0); c.Side = A(1); break; case "update": c.Update(A(0)); break;
                case "frame": c.Frame(A(0), A(1)); break; case "rotate": c.Rotate(A(0), A(1)); break; case "pan": c.Pan(A(0), A(1)); break; case "zoom": c.Zoom(A(0)); break; case "turn": c.Turn(A(0)); break; case "focus": c.Focus(A(0), A(1), A(2), A(3)); break; case "follow": c.Follow(A(0), A(1)); break;
                case "topView": c.TopView(); break; case "wide": c.Wide(A(0)); break; case "facade": c.Facade(); break; case "toLevel": c.ToLevel(A(0)); break; default: throw new Exception(d.ops[i].n);
            }
            if (d.ops[i].n != "update") continue; // rays of the original follow the last drawn picture
            var r1 = c.RayAt(333, 222).d; var r2 = c.RayAt(900, 500).d; double gx = 0, gz = 0; if (!CameraRig.Ground(c.RayAt(700, 600), 0.4, out gx, out gz)) gx = gz = 0; if (!c.Screen(new V3(9, 1, 8), out double sx, out double sy)) sx = sy = 0;
            double[] v = { c.Target.x, c.Target.y, c.Target.z, c.Yaw, c.Pitch, c.Dist, c.GoalDist, c.Fov, c.Position.x, c.Position.y, c.Position.z, r1.x, r1.y, r1.z, r2.x, r2.y, r2.z, gx, gz, sx, sy }; for (int k = 0; k < v.Length; k++) Same("step " + i + " " + names[k], v[k], d.@out[i][k]);
        }
        total += bad; Report("camera"); var L = new Daylight();
        for (int i = 0; i < d.light.Count; i++)
        {
            L.Set(i % 96 / 4.0, 26, 24, i >= 96); double[] v = { L.Sky.r, L.Sky.g, L.Sky.b, L.Sun.r, L.Sun.g, L.Sun.b, L.SunPower, L.SunPos.x, L.SunPos.y, L.SunPos.z, L.SunTarget.x, L.SunTarget.z, L.ShadowSize, L.Fill.r, L.Fill.g, L.Fill.b, L.FillPower, L.Environment, L.Night, L.Dark };
            for (int k = 0; k < v.Length; k++) Same("quarter " + i + " value " + k, v[k], d.light[i][k]);
        }
        total += bad; Report("daylight"); var spots = new List<LampSpot>(); foreach (var s in d.lamps.spots) spots.Add(new LampSpot { pos = new V3(s[0], s[1], s[2]), color = "#ffd9a0", power = s[3] });
        L.Set(22, 26, 24); L.SetLamps(spots, new V3(d.lamps.target[0], d.lamps.target[1], d.lamps.target[2])); for (int i = 0; i < 6; i++) { var l = L.Lamps[i]; Same("lamp " + i, l.pos.x, d.lamps.lit[i][0]); Same("lamp " + i, l.pos.y, d.lamps.lit[i][1]); Same("lamp " + i, l.pos.z, d.lamps.lit[i][2]); Same("lamp power " + i, l.intensity, d.lamps.lit[i][3]); }
        total += bad; Report("lamps"); return total;
    }
}
