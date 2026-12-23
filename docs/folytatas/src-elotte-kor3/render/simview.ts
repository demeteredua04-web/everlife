import * as THREE from 'three';
import type { Lot, OutfitKey, Pose, Sim } from '../core/types';
import type { Engine } from '../sim/engine';
import { ACTION, SOCIAL } from '../data/actions';
import { NEED_INFO } from '../data/life';
import { kindOf, OBJ } from '../data/objects';
import { mood, moodColor, MOOD_HEX } from '../sim/rules';
import { createCharacter, type AnimState, type CharacterModel, type Stance } from './character';
import type { Stage } from './stage';

function heartGeo() { const s = new THREE.Shape(); s.moveTo(0, -0.95); s.bezierCurveTo(-0.35, -0.6, -1.05, -0.2, -1.05, 0.38); s.bezierCurveTo(-1.05, 0.88, -0.35, 1.05, 0, 0.52); s.bezierCurveTo(0.35, 1.05, 1.05, 0.88, 1.05, 0.38); s.bezierCurveTo(1.05, -0.2, 0.35, -0.6, 0, -0.95); const g = new THREE.ExtrudeGeometry(s, { depth: 0.3, bevelEnabled: true, bevelSize: 0.16, bevelThickness: 0.2, bevelSegments: 5, curveSegments: 18 }); g.center(); g.scale(0.062, 0.062, 0.062); return g; }
const WATER = new THREE.LineBasicMaterial({ color: '#dff1fa', transparent: true, opacity: 0.75, depthWrite: false });
const HEART = heartGeo(), PROXY = new THREE.MeshBasicMaterial({ visible: false });
const iconTex = new Map<string, THREE.Texture>();
/** Apró jelek a sürgős igényekhez – saját rajz. */
function needIcon(id: string) {
  let t = iconTex.get(id); if (t) return t; const cv = document.createElement('canvas'); cv.width = cv.height = 96; const c = cv.getContext('2d')!; c.fillStyle = '#fffaf0'; c.strokeStyle = '#c9553d'; c.lineWidth = 6; c.beginPath(); c.arc(48, 48, 42, 0, 7); c.fill(); c.stroke(); c.lineCap = c.lineJoin = 'round'; c.strokeStyle = c.fillStyle = '#7a3a2a'; c.lineWidth = 6; const L = (...p: number[]) => { c.beginPath(); for (let i = 0; i < p.length; i += 2) i ? c.lineTo(p[i], p[i + 1]) : c.moveTo(p[i], p[i + 1]); c.stroke(); };
  if (id === 'ehseg') { L(34, 24, 34, 72); L(26, 24, 26, 38, 42, 38, 42, 24); L(62, 72, 62, 24, 54, 44, 62, 48); } else if (id === 'energia') { c.font = 'bold 40px sans-serif'; c.fillText('z', 26, 62); c.font = 'bold 28px sans-serif'; c.fillText('z', 54, 44); } else if (id === 'higienia') { c.beginPath(); c.moveTo(48, 20); c.bezierCurveTo(70, 48, 68, 74, 48, 74); c.bezierCurveTo(28, 74, 26, 48, 48, 20); c.fill(); } else if (id === 'mosdo') { L(30, 26, 30, 48, 68, 48); L(34, 48, 40, 64, 58, 64, 66, 48); L(44, 64, 44, 74, 58, 74); } else if (id === 'szorakozas') { L(28, 60, 40, 44, 56, 44, 68, 60); c.beginPath(); c.arc(36, 32, 4, 0, 7); c.arc(60, 32, 4, 0, 7); c.fill(); } else { L(26, 32, 70, 32, 70, 58, 48, 58, 38, 70, 38, 58, 26, 58, 26, 32); }
  t = new THREE.CanvasTexture(cv); t.colorSpace = THREE.SRGBColorSpace; iconTex.set(id, t); return t;
}
interface V { model: CharacterModel; heart: THREE.Mesh; icon: THREE.Sprite; proxy: THREE.Mesh; heartProxy: THREE.Mesh; pos: THREE.Vector3; rot: number; stance: Stance; wasSeat: boolean; waits?: boolean; spray?: THREE.LineSegments; off: THREE.Vector2 }
export class SimView {
  root = new THREE.Group(); map = new Map<string, V>(); selected: string | null = null; private ring: THREE.Mesh; private time = 0; private tmp = new THREE.Vector3(); smallTex = false; private budget = 0;
  constructor(private stage: Stage, private engine: Engine) { stage.scene.add(this.root); this.ring = new THREE.Mesh(new THREE.RingGeometry(0.33, 0.4, 40).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: '#ffffff', transparent: true, opacity: 0.85, depthWrite: false })); this.ring.renderOrder = 2; this.root.add(this.ring); }
  dispose() { for (const v of this.map.values()) v.model.dispose(); this.stage.scene.remove(this.root); }
  private outfit(s: Sim): OutfitKey { const q = s.queue[0]; if (q?.phase === 'do') { const o = ACTION[q.actionId]?.outfit; if (o) return o; } if (q?.phase === 'walk' && q.actionId === 'munkaba') return 'munka'; if (s.asleep) return 'alvas'; return this.engine.visitors.includes(s) || !s.moodlets.some(m => m.id === 'szulinap' && m.expiresAtMinute > this.engine.now) ? 'hetkoznapi' : 'unnepi'; }
  private anim(s: Sim, lot: Lot, walked: number): AnimState {
    const q = s.queue[0], a = q ? ACTION[q.actionId] : undefined, so = q ? SOCIAL[q.actionId] : undefined, doing = q?.phase === 'do', md = mood(s, this.engine.now), obj = s.seat ? lot.objects[s.seat.objectId] : null;
    let stance: Stance = 'stand', pose: Pose = 'all', surface = 0, talking = false, blanket: string | null = null;
    if (s.stage === 'ujszulott') return { stance: 'lie', pose: 'fekszik', surface: obj ? 0.47 : 0.03, asleep: s.asleep, mood: md, talking: false, walked: 0, crying: !s.asleep && Math.min(s.needs.ehseg, s.needs.mosdo, s.needs.tarsasag) < 32 };
    if (walked > 0.0005) stance = 'walk';
    if (s.seat && obj) {
      const sl = this.engine.slotPos(s.seat.objectId, s.seat.slot, q?.actionId === 'szundi' && doing); surface = sl?.y ?? 0.45; const use = OBJ[obj.defId];
      stance = doing && a?.base === 'lie' ? 'lie' : a?.id === 'furdes' && doing ? 'tub' : a?.id === 'uszas' && doing ? 'swim' : doing && a?.base === 'on' ? 'stand' : use.seat || a?.base === 'sit' || ['szamitogep', 'zongora', 'sakkasztal', 'wc', 'hintalo'].includes(kindOf(obj.defId)) ? 'sit' : kindOf(obj.defId) === 'kad' ? 'tub' : kindOf(obj.defId).includes('agy') ? 'sit' : 'stand';
      if (stance === 'lie' && kindOf(obj.defId).endsWith('agy') && a?.id === 'alvas') blanket = obj.colors[1];
    } else if (doing && a?.id === 'foldon_alvas') { stance = 'lie'; surface = 0.02; }
    if (doing) { pose = so ? so.anim : a!.anim; if (so) talking = ['beszel', 'nevet'].includes(so.anim); if (a?.id === 'telefon' || a?.id === 'tukor') talking = true; }
    if (q?.actionId === 'varakozik') { const by = this.engine.present.find(x => x.queue[0]?.targetSimId === s.id && x.queue[0].phase === 'do' && SOCIAL[x.queue[0].actionId]); if (by) pose = SOCIAL[by.queue[0].actionId].other; }
    // aki épp mondja a mondatát, gesztikulál; a másik hallgatja
    if ((doing && so) || q?.actionId === 'varakozik') { const say = this.says.has(s.id), pair = doing ? q!.targetSimId : this.engine.present.find(x => x.queue[0]?.targetSimId === s.id && x.queue[0].phase === 'do')?.id, other = !!pair && this.says.has(pair); talking = say; if (say || other) { if (pose === 'beszel' || pose === 'hallgat' || pose === 'all') pose = say ? 'beszel' : 'hallgat'; } }
    if (doing && a?.id === 'liturgia') { const p = (q!.progress % 16) / 16; pose = p < 0.4 ? 'pap' : p < 0.6 ? 'beszel' : p < 0.75 ? 'aldas' : 'olvas'; talking = p < 0.75; }
    if (doing && a?.id === 'mise') pose = (q!.progress + s.id.length) % 14 < 7 ? 'all' : 'ima';
    let table = false; if (stance === 'sit' && s.seat && obj && OBJ[obj.defId].seat) { const x = s.position.x + Math.sin(s.position.rotY) * 0.75, z = s.position.z + Math.cos(s.position.rotY) * 0.75; table = Object.values(lot.objects).some(o => { const d = OBJ[o.defId]; if (!d.table || d.h < 0.6) return false; const w = o.rot % 2 ? d.d : d.w, e = o.rot % 2 ? d.w : d.d; return x > o.x && x < o.x + w && z > o.z && z < o.z + e; }); }
    return { stance, pose: pose === 'ul' || pose === 'fekszik' ? 'all' : pose, surface, asleep: s.asleep, mood: md, talking, walked, blanket, table };
  }
  update(dt: number, speed: number) {
    this.time += dt; this.says.clear(); for (const l of this.engine.speech()) this.says.set(l.simId, l.text); this.spread(dt); const vis = new Set<string>(); this.budget = 1; const lot = this.engine.lot;
    for (const s of this.engine.present) {
      let v = this.map.get(s.id); vis.add(s.id);
      if (!v) { if (this.budget-- <= 0) continue; const model = createCharacter(this.smallTex ? 512 : 1024); const heart = new THREE.Mesh(HEART, new THREE.MeshPhysicalMaterial({ color: '#58b368', roughness: 0.25, clearcoat: 0.8, emissive: '#58b368', emissiveIntensity: 0.35 })), icon = new THREE.Sprite(new THREE.SpriteMaterial({ transparent: true, depthTest: false })); icon.scale.setScalar(0.17); const proxy = new THREE.Mesh(new THREE.CapsuleGeometry(0.3, 1.1, 4, 8), PROXY), hp = new THREE.Mesh(new THREE.SphereGeometry(0.2, 8, 6), PROXY); proxy.userData.simId = hp.userData.simId = s.id; hp.userData.heart = true; v = { model, heart, icon, proxy, heartProxy: hp, pos: new THREE.Vector3(s.position.x, 0, s.position.z), rot: s.position.rotY, stance: 'stand', wasSeat: false, off: new THREE.Vector2() }; this.map.set(s.id, v); this.root.add(model.root, heart, icon, proxy, hp); }
      const fit = this.outfit(s), bare = (fit === 'furdo' || fit === 'alvas') && s.appearance.glasses.style !== 'nincs'; v.model.setAppearance(bare ? { ...s.appearance, glasses: { ...s.appearance.glasses, style: 'nincs' } } : s.appearance, s.stage, fit, !!s.pregnancy);
      this.shower(v, s.queue[0]?.actionId === 'zuhanyzas' && s.queue[0].phase === 'do' && speed > 0);
      const px = v.pos.x, pz = v.pos.z, far = Math.hypot(s.position.x - px, s.position.z - pz), k = far > 3 ? 1 : 1 - Math.exp(-dt * (s.seat ? 8 : 18)); v.pos.x += (s.position.x - px) * k; v.pos.z += (s.position.z - pz) * k;
      const walking = s.queue[0]?.phase === 'walk' && s.path.length > 0 && speed > 0, moved = walking ? Math.hypot(v.pos.x - px, v.pos.z - pz) : 0;
      let dr = s.position.rotY - v.rot; dr = Math.atan2(Math.sin(dr), Math.cos(dr)); v.rot += dr * (1 - Math.exp(-dt * 11));
      { const q = s.queue[0]; v.waits = speed > 0 && q?.phase === 'walk' && !!q.wait && moved < dt * 0.25; } const st = this.anim(s, lot, moved); if (walking && !v.waits) st.stance = 'walk'; else if (v.waits && st.stance === 'walk') st.stance = 'stand'; v.stance = st.stance; v.model.root.position.set(v.pos.x + v.off.x, 0, v.pos.z + v.off.y); v.model.root.visible = !(s.stage === 'ujszulott' && this.held.has(s.id)); v.model.root.rotation.y = v.rot; v.model.update(speed === 0 ? 0.0001 : dt * Math.min(1.6, 0.8 + speed * 0.2), st);
      // szív
      const top = v.model.headTop(this.tmp), c = MOOD_HEX[moodColor(st.mood)], hm = v.heart.material as THREE.MeshPhysicalMaterial; hm.color.set(c); hm.emissive.set(c); const D = this.stage.camera.position.distanceTo(v.pos), z = Math.max(0.75, Math.min(3, D / 11)) * (s.id === this.selected ? 1.18 : 1);
      v.heart.position.set(top.x, top.y + 0.13 * z + 0.08 + Math.sin(this.time * 2 + v.pos.x) * 0.02, top.z); v.heart.rotation.y = this.stage.yaw + Math.sin(this.time * 1.3 + v.pos.z) * 0.45; v.heart.scale.setScalar(z); v.heartProxy.position.copy(v.heart.position); v.heartProxy.scale.setScalar(z);
      const low = (Object.keys(NEED_INFO) as (keyof typeof NEED_INFO)[]).reduce((m, n) => (s.needs[n] < s.needs[m] ? n : m), 'ehseg' as keyof typeof NEED_INFO); v.icon.visible = s.needs[low] < 22; if (v.icon.visible) { const im = v.icon.material; const tx = needIcon(low); if (im.map !== tx) { im.map = tx; im.needsUpdate = true; } const cs = Math.cos(this.stage.yaw), sn = Math.sin(this.stage.yaw); v.icon.position.set(v.heart.position.x + cs * 0.17 * z, v.heart.position.y + 0.03, v.heart.position.z - sn * 0.17 * z); v.icon.scale.setScalar(0.15 * z); }
      const H = v.model.height; v.proxy.position.set(v.model.root.position.x, st.stance === 'lie' ? st.surface + 0.15 : H * 0.5 + (st.stance === 'sit' ? -0.1 : 0), v.model.root.position.z); v.proxy.scale.setScalar(H / 1.7); v.proxy.rotation.set(st.stance === 'lie' ? Math.PI / 2 : 0, 0, 0); if (st.stance === 'lie') v.proxy.rotation.set(Math.PI / 2, 0, -v.rot);
      if (s.id === this.selected) { this.ring.visible = st.stance !== 'lie'; this.ring.position.set(v.model.root.position.x, 0.035, v.model.root.position.z); this.ring.scale.setScalar(1 + Math.sin(this.time * 3) * 0.04); }
    }
    if (!this.selected || !vis.has(this.selected)) this.ring.visible = false;
    for (const [id, v] of this.map) if (!vis.has(id)) { this.shower(v, false); v.model.dispose(); this.root.remove(v.heart, v.icon, v.proxy, v.heartProxy); this.map.delete(id); }
  }
  /** Hulló vízcseppek zuhanyzáskor. */
  private shower(v: V, on: boolean) {
    if (!on) { if (v.spray) { this.root.remove(v.spray); v.spray.geometry.dispose(); v.spray = undefined; } return; }
    const N = 90; if (!v.spray) { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(N * 6), 3)); v.spray = new THREE.LineSegments(g, WATER); v.spray.frustumCulled = false; this.root.add(v.spray); }
    const p = v.spray.geometry.attributes.position as THREE.BufferAttribute, top = Math.max(2.02, v.model.height + 0.2); for (let i = 0; i < N; i++) { const a = i * 2.399, r = 0.21 * Math.sqrt(i / N), f = (this.time * (1.5 + (i % 7) * 0.09) + i * 0.137) % 1, y = top - f * top, s = 0.5 + f * 0.75, x = v.pos.x + Math.cos(a) * r * s, z = v.pos.z + Math.sin(a) * r * s; p.setXYZ(i * 2, x, y, z); p.setXYZ(i * 2 + 1, x, Math.max(0.05, y - 0.09), z); } p.needsUpdate = true;
  }
  /** Ki mit mond éppen. */
  says = new Map<string, string>(); private held = new Set<string>();
  /** Ölelésnél, csóknál összehúzódnak; egyébként aki áll vagy jár, nem lóghat bele a másikba. */
  private spread(dt: number) {
    this.held.clear(); const P = this.engine.present.filter(s => s.stage !== 'ujszulott'), want = new Map<string, [number, number]>(), hug = new Set<string>();
    for (const s of P) { const q = s.queue[0], so = q && SOCIAL[q.actionId]; if (!so || q.phase !== 'do' || !q.targetSimId) continue; const a = this.map.get(s.id), b = this.map.get(q.targetSimId); if (so.anim === 'ringat') this.held.add(q.targetSimId); if (!a || !b || (so.anim !== 'olel' && so.anim !== 'csok')) continue; const t = this.engine.st.sims[q.targetSimId]; hug.add(s.id); hug.add(t.id); if (t.seat || s.seat) continue; const dx = b.pos.x - a.pos.x, dz = b.pos.z - a.pos.z, d = Math.hypot(dx, dz) || 1, k = (d - 0.44) / 2 / d; want.set(s.id, [dx * k, dz * k]); want.set(t.id, [-dx * k, -dz * k]); }
    for (let i = 0; i < P.length; i++) for (let j = i + 1; j < P.length; j++) { const s = P[i], t = P[j], a = this.map.get(s.id), b = this.map.get(t.id); if (!a || !b || s.seat || t.seat || hug.has(s.id) || hug.has(t.id)) continue; let dx = b.pos.x - a.pos.x, dz = b.pos.z - a.pos.z, d = Math.hypot(dx, dz); if (d >= 0.58) continue; if (d < 0.02) { dx = Math.sin(i * 2.4 + 1); dz = Math.cos(i * 2.4 + 1); d = 1; } const k = Math.min(0.29, (0.58 - Math.hypot(b.pos.x - a.pos.x, b.pos.z - a.pos.z)) / 2) / d, A = want.get(s.id) ?? [0, 0], B = want.get(t.id) ?? [0, 0]; want.set(s.id, [A[0] - dx * k, A[1] - dz * k]); want.set(t.id, [B[0] + dx * k, B[1] + dz * k]); }
    for (const [id, v] of this.map) { const w = want.get(id) ?? [0, 0], k = 1 - Math.exp(-dt * 7); v.off.x += (w[0] - v.off.x) * k; v.off.y += (w[1] - v.off.y) * k; }
  }
  /** Hová kerüljön a szövegbuborék. */
  bubbleAt(id: string): THREE.Vector3 | null { const v = this.map.get(id); return v ? this.tmp.copy(v.heart.position).setY(v.heart.position.y + 0.12 * v.heart.scale.x) : null; }
  get pickables() { return [...this.map.values()].flatMap(v => [v.proxy, v.heartProxy]); }
  people() { return [...this.map.values()].filter(v => !v.waits).filter(v => v.stance === 'walk' || v.stance === 'stand').map(v => ({ x: v.pos.x, z: v.pos.z })); }
}
