import * as THREE from 'three';
import type { Appearance, LifeStage, OutfitKey, Sculpt } from '../core/types';
import { createCharacter, type CharacterModel, type HumanCharacter } from './character';
import { arr } from './people/data';
import type { Stage } from './stage';
import { REGION, regionOf, regionWeights } from './people/regions';

const near = (B: ArrayLike<number>, a: number, b: number, mir = false) => Math.hypot(B[a * 3] * (mir ? -1 : 1) - B[b * 3], B[a * 3 + 1] - B[b * 3 + 1], B[a * 3 + 2] - B[b * 3 + 2]);
/** Karakterszerkesztő stúdió: jó fények, forgatható figura, arcnál közelítés. */
export class Studio {
  scene = new THREE.Scene(); cam = new THREE.PerspectiveCamera(30, 1, 0.05, 40); model: CharacterModel; yaw = 0; private y = 1; private d = 4; private ty = 1; private td = 4; zoomK = 1; face = false; private headY = 1.6; private stance: 'stand' | 'lie' = 'stand';
  constructor(private stage: Stage) {
    this.scene.background = new THREE.Color('#d9e6dc'); this.scene.environment = stage.scene.environment; this.scene.environmentIntensity = 0.45;
    const fl = new THREE.Mesh(new THREE.CircleGeometry(12, 64).rotateX(-Math.PI / 2), new THREE.MeshStandardMaterial({ color: '#cfdccf', roughness: 0.95 })); fl.receiveShadow = true; this.scene.add(fl); this.scene.fog = new THREE.Fog('#d9e6dc', 6, 13);
    const disc = new THREE.Mesh(new THREE.CylinderGeometry(0.62, 0.66, 0.05, 64), new THREE.MeshStandardMaterial({ color: '#f7f3e8', roughness: 0.6 })); disc.position.y = -0.024; disc.receiveShadow = true; this.scene.add(disc);
    const key = new THREE.DirectionalLight('#fff0dc', 2.5); key.position.set(1.8, 3.4, 3); key.target.position.set(0, 1, 0); key.castShadow = true; key.shadow.mapSize.set(2048, 2048); Object.assign(key.shadow.camera, { left: -1.4, right: 1.4, top: 1.6, bottom: -1.6, near: 0.5, far: 9 }); key.shadow.bias = -0.0003; key.shadow.normalBias = 0.012; key.shadow.radius = 4;
    const fill = new THREE.DirectionalLight('#d6e6ff', 0.8); fill.position.set(-3, 1.6, 2); const rim = new THREE.DirectionalLight('#ffffff', 1.3); rim.position.set(-1, 2.6, -3); this.scene.add(key, key.target, fill, rim, new THREE.HemisphereLight('#f2f6ff', '#b9b09a', 0.75)); this.model = createCharacter(2048); this.scene.add(this.model.root);
  }
  // ---- folyamatos átmenet: a látott figura képkockánként közelít a beállított felé ----
  private want: { a: Appearance; st: LifeStage; o: OutfitKey } | null = null; private shown: Appearance | null = null; private dirty = 0; private skinT = 0;
  set(a: Appearance, st: LifeStage, o: OutfitKey) { const n = !this.want || this.want.st !== st; this.want = { a, st, o }; this.stance = st === 'ujszulott' ? 'lie' : 'stand'; if (n) this.shown = null; this.dirty = 1; }
  /** A számokat finoman közelíti, minden mást azonnal átvesz. Igaz, ha még nem ért oda. */
  private ease(k: number): boolean {
    const w = this.want!, T = w.a; if (!this.shown) { this.shown = JSON.parse(JSON.stringify(T)) as Appearance; return false; }
    const S = this.shown; let far = false; const go = (c: number, t: number, e: number) => { const d = t - c; if (Math.abs(d) < e) return t; far = true; return c + d * k; };
    for (const key of new Set([...Object.keys(S.morphs), ...Object.keys(T.morphs)])) { const v = go(S.morphs[key] ?? 0, T.morphs[key] ?? 0, 0.004); if (v || key in T.morphs) S.morphs[key] = v; else delete S.morphs[key]; }
    S.height = go(S.height, T.height, 0.0004); const H = { ...T.hair }; for (const q of ['length', 'volume', 'bangLen', 'strandLen'] as const) H[q] = go(S.hair[q] ?? 0, T.hair[q] ?? 0, 0.012); S.hair = H;
    // ha megváltozott a formált pontok listája, a hiányzók nulláról indulnak, a törölt pontok nullára csengenek le
    const id = (q: Sculpt) => `${q.v}|${q.r}|${q.m}|${q.z ?? ''}`, old = new Map((S.sculpt ?? []).map(q => [id(q), q])), out: Sculpt[] = []; for (const t of T.sculpt ?? []) { const o = old.get(id(t)); old.delete(id(t)); out.push({ ...t, d: t.d.map((v, n) => go(o?.d[n] ?? 0, v, 1.2)) as Sculpt['d'] }); } for (const o of old.values()) { const d = o.d.map(v => go(v, 0, 1.2)) as Sculpt['d']; if (d.some(v => v)) out.push({ ...o, d }); } S.sculpt = out;
    const now = performance.now(); if (JSON.stringify(S.skin) !== JSON.stringify(T.skin) || JSON.stringify(S.makeup) !== JSON.stringify(T.makeup)) { if (now - this.skinT > 90) { this.skinT = now; S.skin = { ...T.skin }; S.makeup = { ...T.makeup }; } else far = true; }
    S.baseBody = T.baseBody; S.presets = T.presets; S.eyeColor = T.eyeColor; S.facialHair = T.facialHair; S.glasses = T.glasses; S.jewel = T.jewel; S.stole = T.stole; S.under = T.under; S.outfits = T.outfits; return far;
  }
  frame(face: boolean, yaw?: number) { if (yaw !== undefined && face !== this.face || yaw) this.yaw = yaw ?? 0; this.face = face; this.lift = 0; this.aim(); }
  private lift = 0; private aim() { const H = this.headY, face = this.face; if (this.stance === 'lie') { this.ty = 0.12; this.td = face ? 1.3 : 2; return; } this.ty = (face ? H - 0.13 : H * 0.5) + this.lift; this.td = face ? 1.05 : H * 2.35; }
  rotate(dx: number, dy = 0) { this.yaw += dx * 0.01; this.tilt = Math.max(-0.5, Math.min(0.9, this.tilt + dy * 0.006)); } private tilt = 0.05; private tiltNow = 0.05; zoom(f: number) { this.zoomK = Math.max(0.35, Math.min(1.8, this.zoomK * f)); }

  // ---- formálás egérrel vagy ujjal ----
  sculpt = { on: false, mode: 'huz' as 'huz' | 'dagaszt' | 'vissza', size: 0.4, mirror: true, part: '' };
  /** Alsóneműs, illetve haj nélküli nézet: csak a szerkesztéshez, a figura öltözetét nem változtatja. */
  view = { under: false, bald: false }; forceUnder = false; refresh() { this.dirty = 1; }
  private worn(a: Appearance): Appearance { const un = this.view.under || this.forceUnder; if (!un && !this.view.bald) return a; const o = this.want!.o; return { ...a, hair: this.view.bald ? { ...a.hair, style: 'kopasz' } : a.hair, outfits: un ? { ...a.outfits, [o]: { items: [] } } : a.outfits }; }
  private glow: THREE.Mesh | null = null; private glowT = 0; onPart = () => {};
  /** A kijelölt rész halvány kiemelése a figurán. */
  private showPart() {
    const id = this.sculpt.part; if (this.glow) { this.glow.removeFromParent(); this.glow.geometry.dispose(); this.glow = null; } if (!id || !this.sculpt.on || this.glowT <= 0) return; const m = this.model as unknown as HumanCharacter, P = m.bodyPoints(), w = regionWeights(id), rv = arr<Uint16Array>('b.rv'), ix = arr<Uint16Array>('b.idx'), p: number[] = [], c: number[] = []; for (let i = 0; i < ix.length; i += 3) { const t = [rv[ix[i]], rv[ix[i + 1]], rv[ix[i + 2]]]; if (w[t[0]] + w[t[1]] + w[t[2]] < 0.4) continue; for (const v of t) { p.push(P[v * 3], P[v * 3 + 1], P[v * 3 + 2]); c.push(0.12, 0.72, 0.66, w[v]); } }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(c, 4)); this.glow = new THREE.Mesh(g, new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, opacity: 0.4, depthWrite: false, depthTest: !this.isBodyPart(id), polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -40 })); this.glow.renderOrder = 8; this.model.root.add(this.glow);
  }
  private isBodyPart(id: string) { return !REGION[id]?.face; }
  pick(id: string) { this.sculpt.part = id; this.glowT = id ? 1.6 : 0; this.showPart(); this.onPart(); } onSculpt = () => {}; private undoL: string[] = []; private ring: THREE.Mesh | null = null; private grab: { v: number; at: THREE.Vector3; n: THREE.Vector3; q: Sculpt | null; from: [number, number, number]; dist: number } | null = null;
  get canUndo() { return this.undoL.length > 0; }
  resetUndo() { this.undoL = []; }
  undo() { const p = this.undoL.pop(); if (p !== undefined && this.want) { this.want.a.sculpt = JSON.parse(p) as Sculpt[]; this.dirty = 1; this.onSculpt(); } }
  clear(face: boolean) { const a = this.want?.a; if (!a) return; this.undoL.push(JSON.stringify(a.sculpt ?? [])); a.sculpt = (a.sculpt ?? []).filter(q => (this.sculpt.part ? q.z !== this.sculpt.part : this.isFace(q.v) !== face)); this.dirty = 1; this.onSculpt(); }
  private isFace(v: number) { return arr('base')[v * 3 + 1] > 6250; }
  /** Az ecset sugara a testen, deciméterben. */
  private radius(v: number) { return this.isFace(v) ? 0.12 + this.sculpt.size * 0.55 : 0.5 + this.sculpt.size * 1.6; }
  private hit(px: number, py: number): { v: number; p: THREE.Vector3; n: THREE.Vector3; d: number } | null {
    const m = this.model as unknown as HumanCharacter, r = this.stage.canvas.getBoundingClientRect(), rc = new THREE.Raycaster(); rc.setFromCamera(new THREE.Vector2(((px - r.left) / r.width) * 2 - 1, -((py - r.top) / r.height) * 2 + 1), this.cam); const inv = m.root.matrixWorld.clone().invert(), o = rc.ray.origin.clone().applyMatrix4(inv), d = rc.ray.direction.clone().transformDirection(inv);
    const P = m.bodyPoints(), rv = arr<Uint16Array>('b.rv'), ix = arr<Uint16Array>('b.idx'); let best = 1e9, T: number[] | null = null, U = 0, W = 0; for (let i = 0; i < ix.length; i += 3) { const a = rv[ix[i]] * 3, b = rv[ix[i + 1]] * 3, c = rv[ix[i + 2]] * 3, x1 = P[b] - P[a], y1 = P[b + 1] - P[a + 1], z1 = P[b + 2] - P[a + 2], x2 = P[c] - P[a], y2 = P[c + 1] - P[a + 1], z2 = P[c + 2] - P[a + 2], hx = d.y * z2 - d.z * y2, hy = d.z * x2 - d.x * z2, hz = d.x * y2 - d.y * x2, q = x1 * hx + y1 * hy + z1 * hz; if (q < 1e-12) continue; const sx = o.x - P[a], sy = o.y - P[a + 1], sz = o.z - P[a + 2], u = (sx * hx + sy * hy + sz * hz) / q; if (u < 0 || u > 1) continue; const rx = sy * z1 - sz * y1, ry = sz * x1 - sx * z1, rz = sx * y1 - sy * x1, v = (d.x * rx + d.y * ry + d.z * rz) / q; if (v < 0 || u + v > 1) continue; const t = (x2 * rx + y2 * ry + z2 * rz) / q; if (t > 0 && t < best) { best = t; T = [a / 3, b / 3, c / 3]; U = u; W = v; } }
    if (!T) return null; const p = o.clone().addScaledVector(d, best), a = new THREE.Vector3().fromArray(P, T[0] * 3), b = new THREE.Vector3().fromArray(P, T[1] * 3), c = new THREE.Vector3().fromArray(P, T[2] * 3), n = b.clone().sub(a).cross(c.sub(a)).normalize(), v = 1 - U - W > U ? (1 - U - W > W ? T[0] : T[2]) : U > W ? T[1] : T[2]; return { v, p: m.root.localToWorld(p), n: n.transformDirection(m.root.matrixWorld), d: best };
  }
  /** A kör megmutatja, mekkora rész mozdul. */
  hover(px: number, py: number): boolean { const h = this.sculpt.on && this.stance === 'stand' ? this.hit(px, py) : null; if (!h) { if (this.ring) this.ring.visible = false; return false; } this.showRing(h.v, h.p, h.n); return true; }
  leave() { if (this.ring && !this.grab) this.ring.visible = false; }
  private showRing(v: number, p: THREE.Vector3, n: THREE.Vector3) { if (!this.ring) { this.ring = new THREE.Mesh(new THREE.RingGeometry(0.93, 1, 56), new THREE.MeshBasicMaterial({ color: '#ffffff', transparent: true, opacity: 0.85, depthTest: false, side: THREE.DoubleSide })); this.ring.renderOrder = 9; this.scene.add(this.ring); } this.ring.visible = true; this.ring.scale.setScalar(this.radius(v) * 0.1 * 0.62 * (this.model.height / 1.72)); this.ring.position.copy(p); this.ring.quaternion.setFromUnitVectors(new THREE.Vector3(0, 0, 1), n.clone().lerp(this.cam.position.clone().sub(p).normalize(), 0.5).normalize()); }
  grabAt(px: number, py: number): boolean {
    if (!this.sculpt.on || !this.want || this.stance !== 'stand') return false; const h = this.hit(px, py); if (!h) return false; const part = regionOf(h.v), S = this.sculpt; if (part !== S.part) { this.pick(part); return false; } this.glowT = Math.min(this.glowT, 0.3); const a = this.want.a; this.undoL.push(JSON.stringify(a.sculpt ?? [])); if (this.undoL.length > 40) this.undoL.shift(); this.showRing(h.v, h.p, h.n);
    if (this.sculpt.mode === 'vissza') { this.grab = { v: h.v, at: h.p, n: h.n, q: null, from: [0, 0, 0], dist: h.d }; this.fade(h.v, 0.8); return true; }
    const r = Math.round(this.radius(h.v) * 100) / 100, B = arr('base'), L = (a.sculpt ??= []); const mid = Math.abs(B[h.v * 3]) < r * 140, m = this.sculpt.mirror && !mid; let q = L.find(x => x.v === h.v && x.r === r && x.m === m && x.z === part); if (!q && L.length >= 90) { q = L.filter(x => x.m === m && x.z === part).sort((x, y) => near(B, x.v, h.v) - near(B, y.v, h.v))[0]; } if (!q) { if (L.length >= 120) L.shift(); q = { v: h.v, r, m, d: [0, 0, 0], z: part }; L.push(q); }
    this.grab = { v: h.v, at: h.p, n: h.n, q, from: [...q.d], dist: h.d }; return true;
  }
  private fade(v: number, k: number) { const a = this.want!.a, B = arr('base'), R = this.radius(v) * 1000; for (const q of a.sculpt ?? []) { if (q.z && q.z !== this.sculpt.part) continue; const d = Math.min(near(B, q.v, v), q.m ? near(B, q.v, v, true) : 1e9); if (d < R) q.d = q.d.map(x => x * (1 - (1 - k) * (1 - d / R))) as Sculpt['d']; } a.sculpt = (a.sculpt ?? []).filter(q => Math.hypot(...q.d) > 3); this.dirty = 1; }
  dragTo(px: number, py: number, dx: number, dy: number) {
    const g = this.grab; if (!g || !this.want) return; if (!g.q) { const h = this.hit(px, py); if (h) { this.showRing(h.v, h.p, h.n); this.fade(h.v, 0.86); } return; }
    // az elmozdulás a képernyő síkjában, akkora, amennyit az egér ment
    const c = this.stage.canvas, dist = this.cam.position.distanceTo(g.at), px2 = (2 * dist * Math.tan((this.cam.fov * Math.PI) / 360)) / c.clientHeight, R = new THREE.Vector3().setFromMatrixColumn(this.cam.matrixWorld, 0), U = new THREE.Vector3().setFromMatrixColumn(this.cam.matrixWorld, 1), w = this.sculpt.mode === 'dagaszt' ? g.n.clone().multiplyScalar((dx - dy) * px2 * 0.6) : R.multiplyScalar(dx * px2).addScaledVector(U, -dy * px2);
    const e = (this.model as unknown as HumanCharacter).toBase(g.v, w), lim = Math.min(g.q.r * 1000 * 0.4, REGION[this.sculpt.part]?.lim ?? 60), d = [0, 1, 2].map(k => g.from[k] + e[k] * 0.6), l = Math.hypot(d[0], d[1], d[2]); const f = l > 1 ? (lim * Math.tanh(l / lim)) / l : 1; // puhán telik: nem lehet eltorzítani
    g.q.d = d.map(x => Math.round(x * f)) as Sculpt['d']; if (Math.abs(arr('base')[g.v * 3]) < 60 && this.sculpt.mirror) g.q.d[0] = 0; if (this.ring) this.ring.position.copy(g.at).add(w); this.dirty = 1;
  }
  drop() { const a = this.want?.a; if (this.grab && a?.sculpt) a.sculpt = a.sculpt.filter(q => Math.hypot(...q.d) > 2); this.grab = null; this.onSculpt(); }

  update(dt: number) {
    if (this.glow) { this.glowT -= dt; if (this.glowT <= 0 || !this.sculpt.on) { this.glow.removeFromParent(); this.glow.geometry.dispose(); this.glow = null; } else (this.glow.material as THREE.MeshBasicMaterial).opacity = 0.42 * Math.min(1, this.glowT / 0.5); }
    if (this.want && this.dirty) { const far = this.ease(1 - Math.exp(-dt * (this.grab ? 40 : 17))); this.model.setAppearance(this.worn(this.shown!), this.want.st, this.want.o, false); if (this.model.height !== this.headY) { this.headY = this.model.height; this.aim(); } if (!far) { this.dirty = 0; if (this.ring && !this.grab) this.ring.visible = false; } }
    this.model.root.rotation.y += (this.yaw - this.model.root.rotation.y) * Math.min(1, dt * 12); if (this.stance === 'lie') { this.model.root.rotation.y = this.yaw + 1.2; }
    this.model.update(dt, { stance: this.stance, pose: 'all', surface: this.stance === 'lie' ? 0.02 : 0, asleep: false, mood: 66, talking: false, walked: 0, still: true }); const k = 1 - Math.exp(-dt * 6); this.y += (this.ty - this.y) * k; this.d += (this.td * this.zoomK - this.d) * k;
    const c = this.stage.canvas, w = c.clientWidth, h = c.clientHeight, { left, bottom } = this.stage.insets; this.cam.aspect = w / h; const vw = w - left, vh = h - bottom, narrow = Math.min(1, (vw / vh) / 0.62); this.cam.fov = 30; const dist = (this.d * (h / vh)) / narrow; this.cam.setViewOffset(w, h, -left / 2, bottom / 2, w, h); this.tiltNow += (this.tilt - this.tiltNow) * k; const up = this.stance === 'lie' ? 0.9 : Math.sin(this.tiltNow), fw = this.stance === 'lie' ? 0.7 : Math.cos(this.tiltNow); this.cam.position.set(0, Math.max(0.06, this.y + dist * up), dist * fw); this.cam.lookAt(0, this.y, 0); this.cam.updateProjectionMatrix();
  }
  render() { this.stage.renderer.render(this.scene, this.cam); }
}
