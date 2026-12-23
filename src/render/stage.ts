import * as THREE from 'three';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { clamp, lerp, smooth } from '../core/util';
import { glowMats } from './materials';

const SKY: [number, string, string, number, string][] = [
  // óra, ég, napfény színe, erő, derítés
  [0, '#16203a', '#7f97d6', 0.35, '#39486e'], [5, '#25304f', '#8fa3d8', 0.35, '#46557c'], [6.3, '#e9a987', '#ffb07a', 1.6, '#a08f9c'], [8, '#b5d6ea', '#ffe0b8', 2.6, '#b9cbd8'], [12, '#9fd0ee', '#fff1da', 3.0, '#c5d8e4'],
  [16, '#aed4ea', '#ffe9c4', 3, '#bfd0dc'], [18.6, '#f0b183', '#ffa566', 2, '#b39a9c'], [20.2, '#4b4a72', '#a3a0d8', 0.6, '#57608a'], [22, '#19233f', '#7f97d6', 0.35, '#39486e'], [24, '#16203a', '#7f97d6', 0.35, '#39486e'],
];
export class Stage {
  renderer: THREE.WebGLRenderer; scene = new THREE.Scene(); camera = new THREE.PerspectiveCamera(36, 1, 0.3, 320);
  target = new THREE.Vector3(10, 0.8, 10); yaw = 0.55; pitch = 0.82; dist = 22;
  private g = { target: new THREE.Vector3(10, 0.8, 10), yaw: 0.55, pitch: 0.82, dist: 22 };
  sun = new THREE.DirectionalLight('#fff', 3); hemi = new THREE.HemisphereLight('#cfe3f0', '#8d9a72', 1);
  lamps: THREE.PointLight[] = []; night = 0; bounds = { w: 20, d: 20 }; insets = { left: 0, bottom: 0 };
  lampSpots: { pos: THREE.Vector3; color: string; power: number }[] = [];
  private ray = new THREE.Raycaster();
  constructor(public canvas: HTMLCanvasElement) {
    this.renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true, powerPreference: 'high-performance' });
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping; this.renderer.toneMappingExposure = 0.82;
    this.renderer.shadowMap.enabled = true; this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    const pm = new THREE.PMREMGenerator(this.renderer); this.scene.environment = pm.fromScene(new RoomEnvironment(), 0.04).texture; this.scene.environmentIntensity = 0.35; pm.dispose();
    this.sun.castShadow = true; this.sun.shadow.mapSize.set(2048, 2048); this.sun.shadow.bias = -0.0004; this.sun.shadow.normalBias = 0.03;
    this.scene.add(this.sun, this.sun.target, this.hemi); this.scene.fog = new THREE.Fog('#9fd0ee', 80, 190); this.scene.background = new THREE.Color('#9fd0ee');
    for (let i = 0; i < 6; i++) { const l = new THREE.PointLight('#ffd9a0', 0, 9, 1.6); this.lamps.push(l); this.scene.add(l); }
  }
  setQuality(q: 'alacsony' | 'kozepes' | 'magas') {
    const dpr = window.devicePixelRatio || 1; this.renderer.setPixelRatio(q === 'alacsony' ? Math.min(dpr, 1) : q === 'kozepes' ? Math.min(dpr, 1.6) : Math.min(dpr, 2.5));
    this.sun.castShadow = q !== 'alacsony'; const s = q === 'magas' ? 4096 : 2048; if (this.sun.shadow.mapSize.x !== s) { this.sun.shadow.mapSize.set(s, s); this.sun.shadow.map?.dispose(); (this.sun.shadow as { map: unknown }).map = null; }
    this.resize();
  }
  resize() { const w = this.canvas.clientWidth || innerWidth, h = this.canvas.clientHeight || innerHeight; this.renderer.setSize(w, h, false); this.camera.aspect = w / h; this.camera.fov = this.eye ? 62 : w < h ? 46 : 36; this.camera.updateProjectionMatrix(); this.liftNow += 1; }
  frame(w: number, d: number) { this.bounds = { w, d }; this.g.target.set(w * 0.48, 0.8, d * 0.5); this.g.dist = Math.max(w, d) * 1.02; this.g.yaw = 0.5; this.g.pitch = 0.86; this.snap(); }
  snap() { this.target.copy(this.g.target); this.yaw = this.g.yaw; this.pitch = this.g.pitch; this.dist = this.g.dist; }
  rotate(dx: number, dy: number) { if (this.eye) { this.g.yaw += dx * 0.0042; this.g.pitch = clamp(this.g.pitch - dy * 0.0042, -1.35, 0.7); return; } this.g.yaw -= dx * 0.006; this.g.pitch = clamp(this.g.pitch + dy * 0.005, 0.22, 1.5); }
  turn(a: number) { this.g.yaw += a; }
  /** Másik szintre emeli a képet. */
  toLevel(y: number) { this.g.target.y = 0.8 + y; }
  /** Távolról, az egész házat mutatva. */
  wide(y: number) { this.g.target.set(this.bounds.w * 0.48, 1.6 + y, this.bounds.d * 0.5); this.g.dist = Math.max(this.bounds.w, this.bounds.d) * 1.25; this.g.pitch = 0.4; }
  /** A templom épülete elölről. */
  facade() { this.g.target.set(this.bounds.w / 2, 9.5, this.bounds.d * 0.6); this.g.dist = 52; this.g.pitch = 0.16; this.g.yaw = 0.42; this.snap(); }
  get closeUp() { return this.g.dist; }
  /** Szemmagasságból nézve: a kamera a téren belül jár, húzásra körbenéz. A keret az a tér, ahol járhat. */
  eye: { x0: number; z0: number; x1: number; z1: number; posts: [number, number][] } | null = null;
  setEye(e: Stage['eye'], x = 0, z = 0, yaw = 0, pitch = -0.12) { this.eye = e; this.camera.fov = e ? 62 : 36; this.resize(); if (e) { this.g.target.set(x, 1.66, z); this.g.yaw = yaw; this.g.pitch = pitch; this.g.dist = 5; this.keepIn(); this.snap(); } }
  private keepIn() { const e = this.eye!, t = this.g.target; t.y = 1.66; for (const [x, z] of e.posts) { const dx = t.x - x, dz = t.z - z, r = 1.35; if (Math.abs(dx) < r && Math.abs(dz) < r) { if (Math.abs(dx) > Math.abs(dz)) t.x = x + (dx < 0 ? -r : r); else t.z = z + (dz < 0 ? -r : r); } } t.x = clamp(t.x, e.x0, e.x1); t.z = clamp(t.z, e.z0, e.z1); }
  /** Felülnézet és ferde nézet váltása. */
  topView() { if (this.eye) { this.g.pitch = this.g.pitch < -0.8 ? -0.12 : -1.25; return this.g.pitch < -0.8; } this.g.pitch = this.g.pitch > 1.35 ? 0.82 : 1.5; return this.g.pitch > 1.35; }
  zoom(f: number) { if (this.eye) { const L = Math.log(f) * 9; this.g.target.x += Math.sin(this.yaw) * L; this.g.target.z += Math.cos(this.yaw) * L; this.keepIn(); return; } this.g.dist = clamp(this.g.dist * f, 1.6, 85); }
  pan(dx: number, dy: number) { if (this.eye) { const q = 0.007, s = Math.sin(this.yaw), c = Math.cos(this.yaw); this.g.target.x -= (dx * c + dy * s) * q; this.g.target.z -= (-dx * s + dy * c) * q; this.keepIn(); return; } const k = this.dist * 0.0016, s = Math.sin(this.yaw), c = Math.cos(this.yaw); this.g.target.x = clamp(this.g.target.x - (dx * c + dy * s) * k, -4, this.bounds.w + 4); this.g.target.z = clamp(this.g.target.z - (-dx * s + dy * c) * k, -4, this.bounds.d + 4); }
  focus(x: number, y: number, z: number, dist?: number) { if (this.eye) { this.follow(x, z); return; } this.g.target.set(x, y, z); if (dist) this.g.dist = dist; }
  follow(x: number, z: number) { if (this.eye) { x += Math.sin(this.yaw) * 2.6; z += Math.cos(this.yaw) * 2.6; this.g.target.set(x, 1.66, z); this.keepIn(); return; } this.g.target.x = x; this.g.target.z = z; }

  setTime(hour: number) {
    let i = 0; while (i < SKY.length - 2 && SKY[i + 1][0] <= hour) i++;
    const a = SKY[i], b = SKY[i + 1], t = clamp((hour - a[0]) / (b[0] - a[0])), mix = (k: 1 | 2 | 4) => new THREE.Color(a[k]).lerp(new THREE.Color(b[k]), t);
    const sky = mix(1); (this.scene.background as THREE.Color).copy(sky); (this.scene.fog as THREE.Fog).color.copy(sky);
    this.sun.color.copy(mix(2)); this.sun.intensity = lerp(a[3], b[3], t); this.hemi.color.copy(mix(4));
    this.night = 1 - smooth(5.6, 7.2, hour) * (1 - smooth(18.4, 20, hour)); this.hemi.intensity = lerp(1.15, 0.75, this.night); this.scene.environmentIntensity = lerp(0.42, 0.2, this.night);
    // nap (éjjel hold) pályája; a legmélyebb állást korlátozzuk, hogy az árnyék ne nyúljon végtelenbe
    const day = hour > 5.8 && hour < 19.6, p = day ? (hour - 5.8) / 13.8 : ((hour + 24 - 19.6) % 24) / 10.2, ang = Math.PI * clamp(p, 0.1, 0.9);
    const cx = this.bounds.w / 2, cz = this.bounds.d / 2; this.sun.position.set(cx + Math.cos(ang) * 34, 10 + Math.sin(ang) * 30, cz + 17); this.sun.target.position.set(cx, 0, cz);
    const c = this.sun.shadow.camera, r = Math.max(this.bounds.w, this.bounds.d) * 0.78; if (c.right !== r) { c.left = c.bottom = -r; c.right = c.top = r; c.near = 1; c.far = 110; c.updateProjectionMatrix(); }
    this.dark = this.night; if (this.eye) { this.sun.intensity *= 0.45; this.hemi.intensity *= 0.95; this.scene.environmentIntensity *= 1.15; this.dark = Math.max(0.62, this.night); }
    for (const m of glowMats) m.emissiveIntensity = lerp(0.05, 1.5, this.dark);
  }
  /** Mennyire égjenek a lámpák (a templomban nappal is). */
  dark = 0;
  /** Mennyivel csússzon feljebb a kép, hogy az alsó panel ne takarjon. */
  lift = 0; private liftNow = 0;
  /** Ugyanez oldalra: a jobb oldali panel és a bal oldali menü szélességének különbsége. */
  side = 0; private sideNow = 0;
  update(dt: number) {
    if (Math.abs(this.lift - this.liftNow) > 0.5 || Math.abs(this.side - this.sideNow) > 0.5) { const e = Math.min(1, dt * 7); this.liftNow += (this.lift - this.liftNow) * e; this.sideNow += (this.side - this.sideNow) * e; const w = this.canvas.clientWidth, h = this.canvas.clientHeight; if (this.liftNow < 1 && !this.lift && Math.abs(this.sideNow) < 1 && !this.side) { this.liftNow = this.sideNow = 0; this.camera.clearViewOffset(); } else this.camera.setViewOffset(w, h, this.sideNow / 2, this.liftNow / 2, w, h); }
    const k = 1 - Math.exp(-dt * 10); this.target.lerp(this.g.target, k); this.yaw += (this.g.yaw - this.yaw) * k; this.pitch += (this.g.pitch - this.pitch) * k; this.dist += (this.g.dist - this.dist) * k;
    if (this.eye) { const c = Math.cos(this.pitch); this.camera.position.copy(this.target); this.camera.lookAt(this.target.x - Math.sin(this.yaw) * c, this.target.y - Math.sin(this.pitch), this.target.z - Math.cos(this.yaw) * c); this.lights(); return; }
    const cp = Math.cos(this.pitch), sp = Math.sin(this.pitch);
    this.camera.position.set(this.target.x + Math.sin(this.yaw) * cp * this.dist, Math.max(0.5, this.target.y + sp * this.dist), this.target.z + Math.cos(this.yaw) * cp * this.dist); this.camera.lookAt(this.target);
    this.lights();
  }
  private lights() {
    // a lámpafények közül mindig a legközelebbiek égnek
    const on = this.dark > 0.03 ? [...this.lampSpots].sort((a, b) => a.pos.distanceToSquared(this.target) - b.pos.distanceToSquared(this.target)) : [];
    this.lamps.forEach((l, i) => { const s = on[i]; if (s) { l.position.copy(s.pos); l.color.set(s.color); l.intensity = s.power * this.dark; } else l.intensity = 0; });
  }
  render() { this.renderer.render(this.scene, this.camera); }
  private ndc(px: number, py: number) { const r = this.canvas.getBoundingClientRect(); return new THREE.Vector2(((px - r.left) / r.width) * 2 - 1, -((py - r.top) / r.height) * 2 + 1); }
  ground(px: number, py: number, y = 0): { x: number; z: number } | null { this.ray.setFromCamera(this.ndc(px, py), this.camera); const o = this.ray.ray.origin, d = this.ray.ray.direction; if (d.y > -0.01) return null; const t = (y - o.y) / d.y; return { x: o.x + d.x * t, z: o.z + d.z * t }; }
  rayAt(px: number, py: number) { this.ray.setFromCamera(this.ndc(px, py), this.camera); return this.ray.ray; }
  pick(px: number, py: number, list: THREE.Object3D[]) { this.ray.setFromCamera(this.ndc(px, py), this.camera); return this.ray.intersectObjects(list, true); }
  screen(v: THREE.Vector3) { const p = v.clone().project(this.camera), r = this.canvas.getBoundingClientRect(); return { x: r.left + ((p.x + 1) / 2) * r.width, y: r.top + ((1 - p.y) / 2) * r.height, ok: p.z < 1 }; }
}
