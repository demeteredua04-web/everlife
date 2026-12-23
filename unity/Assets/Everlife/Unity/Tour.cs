using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Everlife.Core;
using Everlife.Game;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>
    /// For testing: the finished game plays by itself and saves pictures.  Everlife.exe -saves "test folder" -tour "steps.txt" -pictures "folder"
    /// One step per line: tap:text on a button (or its label), tap?:text (no error if missing), wait:seconds, pic:name, type:label=text, person:number, object:id, ground:x z, press:x y (a real tap at a place in the picture, 0–1), hour:number, speed:number, look:yaw pitch distance x y z, hud:0 or 1 (menus off or on), state.
    /// Only works with -saves, so that it can never touch the player's own saved games. Closes the game at the end; exit code = number of problems.
    /// </summary>
    public sealed class Tour : MonoBehaviour
    {
        static string Word(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        public static bool Wanted => Word("-tour") != null && Word("-saves") != null;
        int bad; readonly Dictionary<string, int> said = new Dictionary<string, int>(); string at = "start";
        void Start() { Application.runInBackground = true; Application.logMessageReceived += Hear; StartCoroutine(Go(File.ReadAllLines(Word("-tour")), Word("-pictures") ?? ".")); }
        void Hear(string text, string trace, LogType t) { if (t == LogType.Log || t == LogType.Warning || text.StartsWith("TOUR", StringComparison.Ordinal)) return; said.TryGetValue(text, out int n); said[text] = n + 1; if (n == 0) { bad++; Debug.Log("TOUR problem at '" + at + "': " + text); } }
        static Ui Find(Ui u, Func<Ui, bool> f) { if (u.Hidden) return null; for (int i = u.Kids.Count - 1; i >= 0; i--) { var r = Find(u.Kids[i], f); if (r != null) return r; } return f(u) ? u : null; }
        static bool Button(Ui u) => u.Kind == UiKind.Button && !u.Off;
        IEnumerator Go(string[] steps, string folder)
        {
            Directory.CreateDirectory(folder); while (Boot.Now == null || Boot.Now.App == null) yield return null; yield return new WaitForSecondsRealtime(1);
            foreach (string line in steps)
            {
                string s = line.Trim(); if (s == "" || s[0] == '#') continue; at = s; int c = s.IndexOf(':'); string k = c < 0 ? s : s.Substring(0, c), v = c < 0 ? "" : s.Substring(c + 1); float pause = 0.4f; string picture = null;
                try
                {
                    var b = Boot.Now; var a = b.App; var g = b.Game; double[] n = null; if (k == "ground" || k == "press" || k == "look") n = v.Split(' ').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    switch (k)
                    {
                        case "tap": case "tap?": { var u = Find(a.Root, x => Button(x) && ((x.AllText ?? "").Trim() == v || x.Label == v || x.Title == v)) ?? Find(a.Root, x => Button(x) && (x.AllText ?? "").Contains(v)); if (u != null) u.Tap(); else if (k == "tap") throw new Exception("no button " + v); break; }
                        case "wait": pause = float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); break;
                        case "pic": picture = Path.Combine(folder, v + ".png"); break;
                        case "type": { int e = v.IndexOf('='); string l = v.Substring(0, e); var u = Find(a.Root, x => x.Kind == UiKind.Input && (x.Label == l || x.Placeholder == l)); if (u == null) throw new Exception("no field " + l); u.Enter(v.Substring(e + 1)); break; }
                        case "person": g.OnTapSim(g.Engine.Members.ElementAt(int.Parse(v)), false); break;
                        case "object": g.OnTapObject(g.Lot.objects.Values.First(x => x.defId.StartsWith(v, StringComparison.Ordinal)), Screen.width / Boot.Scale * 0.4, Screen.height / Boot.Scale * 0.4); break;
                        case "ground": g.OnTapGround(n[0], n[1], Screen.width / Boot.Scale * 0.5, Screen.height / Boot.Scale * 0.5); break;
                        case "press": { double x = n[0] * Screen.width / Boot.Scale, y = n[1] * Screen.height / Boot.Scale; g.PointerMove(77, x, y); g.PointerDown(77, x, y); g.PointerUp(77); break; }
                        case "look": { var m = g.Camera; m.Focus(n[3], n[4], n[5]); m.Rotate((m.GoalYaw - n[0]) / 0.006, (n[1] - m.GoalPitch) / 0.005); m.Zoom(n[2] / m.GoalDist); pause = 1.5f; break; }
                        case "hud": a.Hud.Hidden = v == "0"; break;
                        case "hour": g.State.time.minute = double.Parse(v, System.Globalization.CultureInfo.InvariantCulture) * 60; break;
                        case "speed": g.State.time.speed = int.Parse(v); a.Refresh(); break;
                        case "state": Debug.Log("TOUR state: " + (g.State == null ? "no game" : g.State.sims.Count + " people, " + g.Lot.objects.Count + " objects, " + g.Lot.walls.Count + " walls, " + g.State.money + " money, day " + g.State.time.day + " minute " + Math.Round(g.State.time.minute) + ", mode " + g.Mode) + ", saves " + g.Saves.List().Count + ", editor " + (a.Editor == null ? "closed" : "open") + ", panel " + (a.Panel == null ? "none" : a.Panel.GetType().Name)); break;
                        default: throw new Exception("step?");
                    }
                }
                catch (Exception e) { bad++; Debug.Log("TOUR problem at '" + s + "': " + e.Message + " " + (e.StackTrace ?? "").Split('\n')[0]); }
                yield return new WaitForSecondsRealtime(pause);
                if (picture != null) { for (float t = 0; t < 8 && (Boot.Now.Studio.Busy || Boot.Now.Thumbs.Busy || Boot.Now.Crowd is Crowd w && w.Busy); t += 0.1f) yield return new WaitForSecondsRealtime(0.1f); ScreenCapture.CaptureScreenshot(picture); yield return new WaitForSecondsRealtime(0.5f); Debug.Log("TOUR picture " + picture); }
            }
            foreach (var p in said.Where(x => x.Value > 1)) Debug.Log("TOUR " + p.Value + " times: " + p.Key); Debug.Log("TOUR done, " + bad + " problems"); Application.Quit(bad);
        }
    }
}
