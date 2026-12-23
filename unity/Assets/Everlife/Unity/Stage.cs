using System.Collections.Generic;
using Everlife.Core;
using Everlife.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Everlife.Unity
{
    /// <summary>Camera, sun, sky and lamps. All numbers come from CameraRig and Daylight; this only hands them to Unity.</summary>
    public sealed class Stage
    {
        // The browser counts light as energy, Unity as brightness of a white surface: they differ by pi.
        const float Pi = Mathf.PI;
        public readonly Transform root; public readonly Camera camera; public readonly Light sun; readonly Light[] lamps = new Light[Daylight.LampCount];
        public readonly CameraRig rig; public readonly Daylight day; readonly ColorAdjustments grade; readonly Bloom bloom;
        /// <summary>The browser's tone mapping multiplies the exposure (0.82) by 1/0.6 before the film curve; Unity's does not.</summary>
        public const float Exposure = 0.82f / 0.6f;

        public Stage(CameraRig rig, Daylight day)
        {
            this.rig = rig; this.day = day; root = new GameObject("Stage").transform;
            camera = new GameObject("Camera").AddComponent<Camera>(); camera.transform.SetParent(root); camera.tag = "MainCamera"; camera.nearClipPlane = (float)CameraRig.Near; camera.farClipPlane = (float)CameraRig.Far; camera.clearFlags = CameraClearFlags.SolidColor; camera.allowHDR = true;
            var extra = camera.GetUniversalAdditionalCameraData(); extra.renderPostProcessing = true; camera.gameObject.AddComponent<AudioListener>();
            sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(root); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; RenderSettings.sun = sun; Fill(root);
            for (int i = 0; i < lamps.Length; i++) { var l = lamps[i] = new GameObject("Lamp " + i).AddComponent<Light>(); l.transform.SetParent(root); l.type = LightType.Point; l.range = 9; l.enabled = false; }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = (float)Daylight.FogNear; RenderSettings.fogEndDistance = (float)Daylight.FogFar;
            var v = new GameObject("Look").AddComponent<Volume>(); v.transform.SetParent(root); v.isGlobal = true; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p;
            p.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES); grade = p.Add<ColorAdjustments>(true); grade.postExposure.Override(Mathf.Log(Exposure, 2)); bloom = p.Add<Bloom>(true); bloom.intensity.Override(0.25f); bloom.threshold.Override(1.1f); bloom.active = false; // the browser game has no glow around bright things; the realistic look switches it on
            if (RealLook.On) real = new RealLook(camera, sun, p, grade, bloom);
        }
        readonly RealLook real;

        /// <summary>
        /// Unity leaves out ALL shadows of the sun when one zone of its shadow map (say the air right before a high camera) has nothing in it that throws a shadow.
        /// This thing without a surface belongs to every zone, so that never happens.
        /// </summary>
        void Fill(Transform root)
        {
            var g = new GameObject("Shadows always"); g.transform.SetParent(root, false); var m = new Mesh { name = "nothing", vertices = new Vector3[3], triangles = new[] { 0, 1, 2 } }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 160); m.UploadMeshData(true); g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Resources.Load<Material>("Materials/Solid"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; everywhere = g.transform;
        }
        Transform everywhere;
        /// <summary>PC gets soft shadows, phones hard ones.</summary>
        public void SetQuality(Quality q, bool phone) { sun.shadows = q.shadows ? phone ? LightShadows.Hard : LightShadows.Soft : LightShadows.None; }

        /// <summary>false: something else (character editor, small pictures) lights the scene for now.</summary>
        public void Hand(bool mine) { handed = !mine; real?.Hand(mine); sun.enabled = mine; if (!mine) foreach (var l in lamps) l.enabled = false; else { RenderSettings.fogStartDistance = (float)Daylight.FogNear; RenderSettings.fogEndDistance = (float)Daylight.FogFar; } } bool handed;

        public void Resize() { if (rig.Width != Screen.width || rig.Height != Screen.height) rig.Resize(Screen.width, Screen.height); }
        public void Frame()
        {
            if (handed) return;
            camera.transform.SetPositionAndRotation(Convert.V(rig.Position), Quaternion.LookRotation(Convert.V(rig.LookAt) - Convert.V(rig.Position), Convert.V(rig.Up))); everywhere.position = camera.transform.position;
            camera.fieldOfView = (float)rig.Fov; camera.ResetProjectionMatrix();
            if (rig.ShiftX != 0 || rig.ShiftY != 0) { var m = camera.projectionMatrix; m.m02 += (float)(2 * rig.ShiftX / rig.Width); m.m12 -= (float)(2 * rig.ShiftY / rig.Height); camera.projectionMatrix = m; }
        }
        public void Light()
        {
            if (handed) return; if (real != null) { real.Light(day, sun, lamps); return; }
            Color C(Rgb c, double k) => Convert.Linear(c.r * k, c.g * k, c.b * k); var sky = C(day.Sky, 1); camera.backgroundColor = sky; RenderSettings.fogColor = sky;
            sun.color = C(day.Sun, 1); sun.intensity = (float)day.SunPower / Pi; sun.transform.SetPositionAndRotation(Convert.V(day.SunPos), Quaternion.LookRotation(Convert.V(day.SunTarget) - Convert.V(day.SunPos)));
            RoomLight.Set(day.Fill, Daylight.GroundFill, day.FillPower, day.Environment);
            for (int i = 0; i < lamps.Length; i++) { var s = day.Lamps[i]; var l = lamps[i]; if (l.enabled != s.on) l.enabled = s.on; if (!s.on) continue; l.transform.position = Convert.V(s.pos); l.color = Convert.Hex(s.color); l.intensity = (float)s.intensity / Pi; }
        }
    }
}
