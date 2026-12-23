using System;
using System.Collections.Generic;
using Everlife.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Everlife.Unity
{
    /// <summary>
    /// Mouse, fingers and keyboard for the game. "area" is an empty element that fills the screen behind all buttons and panels: it gets only what they leave.
    /// All places are in points, like the browser's pixels: the size of a point follows the screen's density (Boot.Scale).
    /// </summary>
    public sealed class Controls
    {
        readonly GameSession g; readonly VisualElement area; readonly HashSet<int> down = new HashSet<int>(); readonly Dictionary<KeyCode, string> held = new Dictionary<KeyCode, string>();
        /// <summary>The last pointer was a finger: the interface uses bigger buttons then.</summary>
        public bool Touch { get; private set; } = Application.isMobilePlatform; public Action OnTouch = () => { };
        public Controls(GameSession g, VisualElement area)
        {
            this.g = g; this.area = area; area.focusable = true; area.pickingMode = PickingMode.Position; area.RegisterCallback<PointerDownEvent>(Down); area.RegisterCallback<PointerMoveEvent>(Move); area.RegisterCallback<PointerUpEvent>(e => Up(e.pointerId, false, e)); area.RegisterCallback<PointerCancelEvent>(e => Up(e.pointerId, true, e));
            area.RegisterCallback<PointerCaptureOutEvent>(e => { if (down.Remove(e.pointerId)) g.PointerUp(e.pointerId, true); }); area.RegisterCallback<PointerLeaveEvent>(e => { if (down.Count == 0) g.PointerLeave(); }); area.RegisterCallback<WheelEvent>(Wheel);
            var top = area.parent ?? area; top.RegisterCallback<KeyDownEvent>(Key); top.RegisterCallback<KeyUpEvent>(e => { if (held.TryGetValue(e.keyCode, out var n)) { held.Remove(e.keyCode); g.KeyUp(n); } });
        }

        void Finger(string type) { bool t = type != UnityEngine.UIElements.PointerType.mouse; if (t == Touch) return; Touch = t; OnTouch(); }
        void Down(PointerDownEvent e)
        {
            Finger(e.pointerType); area.Focus(); bool mouse = !Touch; if (mouse && down.Contains(e.pointerId)) return; area.CapturePointer(e.pointerId); down.Add(e.pointerId); var p = e.localPosition; // buttons: 0 left, 1 right, 2 middle; the browser counts 1 middle, 2 right
            g.PointerDown(e.pointerId, p.x, p.y, e.button == 1 ? 2 : e.button == 2 ? 1 : 0, mouse, e.ctrlKey || e.commandKey, e.shiftKey, e.altKey); e.StopPropagation();
        }
        void Move(PointerMoveEvent e) { bool mouse = e.pointerType == UnityEngine.UIElements.PointerType.mouse; if (!mouse && !down.Contains(e.pointerId)) return; g.PointerMove(e.pointerId, e.localPosition.x, e.localPosition.y, mouse); }
        void Up(int id, bool cancelled, EventBase e) { if (!down.Remove(id)) return; g.PointerUp(id, cancelled); if (area.HasPointerCapture(id)) area.ReleasePointer(id); e.StopPropagation(); }
        /// <summary>One notch of a wheel is 3 in Unity's interface and about 100 in the browser.</summary>
        void Wheel(WheelEvent e) { double x = e.delta.x * 100 / 3, y = e.delta.y * 100 / 3; g.Wheel(x, y, e.ctrlKey || e.commandKey, e.shiftKey, Time.unscaledTimeAsDouble * 1000, Math.Abs(e.delta.y % 1) < 1e-4 ? -e.delta.y * 40 : -y * 1.2); e.StopPropagation(); }

        static readonly Dictionary<KeyCode, string> Names = new Dictionary<KeyCode, string>
        {
            [KeyCode.LeftArrow] = "ArrowLeft", [KeyCode.RightArrow] = "ArrowRight", [KeyCode.UpArrow] = "ArrowUp", [KeyCode.DownArrow] = "ArrowDown", [KeyCode.Space] = " ", [KeyCode.Escape] = "Escape", [KeyCode.Return] = "Enter", [KeyCode.KeypadEnter] = "Enter", [KeyCode.Delete] = "Delete", [KeyCode.Backspace] = "Backspace",
            [KeyCode.LeftShift] = "Shift", [KeyCode.RightShift] = "Shift", [KeyCode.PageUp] = "PageUp", [KeyCode.PageDown] = "PageDown", [KeyCode.Home] = "Home", [KeyCode.End] = "End", [KeyCode.KeypadPlus] = "+", [KeyCode.KeypadMinus] = "-", [KeyCode.Plus] = "+", [KeyCode.Minus] = "-", [KeyCode.Comma] = ",", [KeyCode.Period] = ".",
        };
        /// <summary>The letter on the key in the player's own layout (on Hungarian keyboards Z and Y are the other way round).</summary>
        static string Name(KeyCode k) => Names.TryGetValue(k, out var n) ? n : k >= KeyCode.A && k <= KeyCode.Z ? ((char)('a' + (k - KeyCode.A))).ToString() : k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9 ? ((char)('0' + (k - KeyCode.Alpha0))).ToString() : k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9 ? ((char)('0' + (k - KeyCode.Keypad0))).ToString() : k >= KeyCode.F1 && k <= KeyCode.F12 ? "F" + (1 + (k - KeyCode.F1)) : null;
        static bool IsField(IEventHandler t) { for (var v = t as VisualElement; v != null; v = v.parent) if (v is TextField || v is DropdownField) return true; return false; }
        void Key(KeyDownEvent e)
        {
            if (e.keyCode == KeyCode.None || IsField(e.target as IEventHandler)) return; var n = Name(e.keyCode); if (n == null) return; bool again = held.ContainsKey(e.keyCode); held[e.keyCode] = n; if (!again) g.KeyDown(n, e.ctrlKey || e.commandKey, e.shiftKey);
        }
        /// <summary>Every frame: if nothing has the keyboard, the game does.</summary>
        public void Tick() { var f = area.focusController; if (f != null && f.focusedElement == null) area.Focus(); }
        /// <summary>The window lost the keyboard, or the app went to the background.</summary>
        public void Off() { foreach (int id in new List<int>(down)) { g.PointerUp(id, true); if (area.HasPointerCapture(id)) area.ReleasePointer(id); } down.Clear(); held.Clear(); g.KeysOff(); }
    }
}
