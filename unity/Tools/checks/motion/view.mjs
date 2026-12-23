// Plays stories of the engine check with the original engine, the original SimView and real figures, and writes down what every person looks like in every frame.
// Usage (in ..): node <this file> <output folder> [story,story]     Uses Tools/checks/engine/{lib,play,scenarios}.mjs.
import { rng } from './env.mjs'; import { open } from '../ts.mjs'; import { setup } from '../engine/lib.mjs'; import { Run } from '../engine/play.mjs'; import { SCENARIOS } from '../engine/scenarios.mjs'; import { openSync, writeSync, closeSync, writeFileSync, mkdirSync } from 'node:fs'; import { join } from 'node:path';
/** story: [frames at most, frames per engine step] */
export const STORIES = { 'actions-0': [1e9, 3], 'actions-1': [1e9, 3], 'actions-2': [1e9, 3], 'actions-3': [1e9, 3], 'socials-0': [1e9, 3], 'socials-1': [1e9, 4], 'church-kat': [27000, 3], 'church-ort': [27000, 3], 'storeys-csaladi-3': [24000, 3], babies: [24000, 3], cooking: [24000, 3], 'coming-and-going': [20000, 3], 'life-csaladi-big': [20000, 3], 'player-kezdo': [20000, 3], birthdays: [16000, 3] };
const [out, names] = process.argv.slice(2); mkdirSync(out, { recursive: true });
const M = await setup(), ts = await open(), { HumanCharacter } = await ts.load('/src/render/character.ts'), { loadPeople } = await ts.load('/src/render/people/data.ts'), { SimView } = await ts.load('/src/render/simview.ts'), THREE = await ts.load('three'); await loadPeople();
const chance = Math.random, RATE = [0, 1, 4, 12], ids = rng(99); Error.stackTraceLimit = 3; class Stop extends Error {}
HumanCharacter.prototype.drape = () => new THREE.BufferGeometry(); // compared in poses.mjs
const update = HumanCharacter.prototype.update; HumanCharacter.prototype.update = function (dt, s) { this.got = [dt, s]; update.call(this, dt, s); };
class Out { constructor(n) { this.f = openSync(n, 'w'); this.b = new Float64Array(1 << 17); this.n = 0; } put(...v) { for (const x of v) { if (this.n === this.b.length) this.flush(); this.b[this.n++] = +x; } } flush() { if (this.n) writeSync(this.f, Buffer.from(this.b.buffer, 0, this.n * 8)); this.n = 0; } close() { this.flush(); closeSync(this.f); } }
const v3 = new THREE.Vector3();
class ViewRun extends Run {
  check() {} // no snapshots
  open(st) {
    super.open(st); if (this.view) throw new Error('a second game'); const [max, sub] = STORIES[this.name]; Object.assign(this, { max: +process.env.MAXF || max, sub, frames: 0, ops: [], bodies: [], strings: [], index: new Map(), Q: rng(this.seed * 17 + 3), speed: 2, out: new Out(join(out, this.name + '.bin')), poses: new Set() });
    const r = rng(this.seed * 13 + 1); this.vr = () => /generateUUID/.test(new Error().stack) ? ids() : (this.vc++, r()); this.vc = 0; const keep = Math.random; Math.random = this.vr; this.cam = new THREE.PerspectiveCamera(38, 1.6, 0.1, 200); this.cam.position.set(12, 9, 26); this.stage = { scene: new THREE.Scene(), camera: this.cam, yaw: 0.4 }; this.view = new SimView(this.stage, this.e); Math.random = keep;
  }
  s(x) { if (x === undefined || x === null) return -1; let i = this.index.get(x); if (i === undefined) { this.index.set(x, i = this.strings.length); this.strings.push(x); } return i; }
  op(o) { if (o.op === 'ask') return; if (o.op === 'code') throw new Stop(); this.ops.push([this.frames, JSON.parse(JSON.stringify(o))]); return this.act(o); }
  step(dt) {
    // a hungry newborn falls asleep and wakes up in turns in every single step (stepBaby) and gets a new body each time: too slow for the long stories
    if (this.name.startsWith('socials')) for (const s of this.members) if (s.stage === 'ujszulott' && s.needs.ehseg < 30) this.set(['sims', s.id, 'needs', 'ehseg'], 90);
    for (let i = 0; i < this.sub; i++) { if (this.frames >= this.max) throw new Stop(); this.e.step(dt / this.sub); this.frame(dt / this.sub); } this.n++; if (this.Q() < 0.0015) for (let i = 0; i < 12; i++) this.frame(0);
  }
  frame(de) {
    const { Q, view, stage, cam, out, e } = this, x = Q(); if (x < 0.002) this.speed = [1, 2, 2, 3, 6][Math.floor(Q() * 5)]; else if (x < 0.008) view.selected = Q() < 0.2 ? null : e.present[Math.floor(Q() * e.present.length)]?.id ?? null; else if (x < 0.01) view.outside = Q() < 0.4; else if (x < 0.013) view.view = Math.floor(Q() * M.lot.levels(e.lot)); else if (x < 0.03) { cam.position.set(Q() * 24, 1 + Q() * 14, 4 + Q() * 28); cam.fov = 30 + Q() * 30; stage.yaw = Q() * 6 - 3; }
    const speed = de ? this.speed : 0, dt = de ? (de / (RATE[speed] ?? 8)) * (0.6 + Q() * 0.8) : 0.016, keep = Math.random, c0 = this.vc; Math.random = this.vr; try { view.update(dt, speed); } finally { Math.random = keep; }
    out.put(de, dt, speed, view.view, view.outside, this.s(view.selected), ...cam.position.toArray(), stage.yaw, cam.fov, this.vc - c0, M.calls(), view.map.size);
    for (const [id, v] of view.map) {
      const m = v.model, sim = e.st.sims[id], here = v.model.got; if (m.key !== m.wasKey) { m.wasKey = m.key; const S = m.sh; this.bodies.push({ frame: this.frames, sim: id, J: S.J, height: S.height, head: S.head, ab: m.ab, stage: sim.stage, girth: { ...m.girth } }); }
      const [d, s] = here, T = s.touch, A = s.mate, a = A?.aim; this.poses.add(s.pose + '/' + s.stance + (T ? '+touch' : '') + (A ? '+mate' : '')); out.put(this.s(id), sim.position.x, sim.position.z, sim.position.rotY, sim.position.h ?? 0);
      out.put(d, this.s(s.stance), this.s(s.pose), s.surface, s.asleep, s.mood, s.talking, s.walked, this.s(s.blanket), !!s.crying, !!s.still, !!s.table, !!s.run, this.s(s.talk), !!T, ...(T ?? [0, 0, 0]), !!s.pot, this.s(s.food), s.look !== undefined, s.look ?? 0, !!A, A?.d ?? 0, A?.back ?? 0, A?.sh ?? 0, A?.side ?? 0, !!a, ...(a ?? [0, 0, 0]), A?.drop !== undefined, A?.drop ?? 0);
      const R = m.root, h = v.heart, I = v.icon, P = v.proxy, q = P.quaternion, icon = I.visible ? NEEDS.find(n => ICON.get(n) === I.material.map) : null; let fine = -1; R.traverse(o => { if (o.userData.fine && fine < 0) fine = +o.visible; }); R.updateMatrixWorld(true);
      out.put(...R.position.toArray(), R.rotation.y, ...v.pos.toArray(), !!v.waits, this.s(v.stance), ...h.position.toArray(), h.rotation.y, h.scale.x, this.s('#' + h.material.color.getHexString()), h.visible, R.visible, this.s(icon), ...(icon ? [...I.position.toArray(), I.scale.x] : [0, 0, 0, 0]), ...P.position.toArray(), P.scale.x, q.x, q.y, q.z, q.w, fine);
      const sp = v.spray?.geometry.attributes.position.array; out.put(!!sp, ...(sp ? [v.spray.position.y, ...sp.slice(0, 6), ...sp.slice(-6)] : new Array(13).fill(0))); const b = view.bubbleAt(id); out.put(!!b, ...(b ? b.toArray() : [0, 0, 0])); out.put(this.s(view.says.get(id))); for (const k of ['handL', 'handR', 'footL', 'footR']) out.put(...m.bones[k].getWorldPosition(v3).toArray());
    }
    const ring = view.ring; out.put(ring.visible, ...ring.position.toArray(), ring.scale.x, view.chairs.size); for (const [id, [a, b]] of view.chairs) out.put(this.s(id), a, b); const ppl = view.people(); out.put(ppl.length); for (const p of ppl) out.put(p.x, p.z); this.frames++;
  }
}
// which picture belongs to which need: ask the original for one sign each
const NEEDS = ['ehseg', 'energia', 'higienia', 'mosdo', 'szorakozas', 'tarsasag'], ICON = new Map(); { const Tex = THREE.CanvasTexture; void Tex; }
const { needIcons } = await icons(); for (const [k, t] of needIcons) ICON.set(k, t);
/** The original keeps the pictures in a private table: a person with one low need at a time shows them all. */
async function icons() {
  const st = M.create.newGame('Próba', [M.create.newSim('female', 'felnott', 'X')], M.houses.HOUSES[0].make(), 100), s = Object.values(st.sims)[0], e = new M.engine.Engine(st), w = new SimView({ scene: new THREE.Scene(), camera: new THREE.PerspectiveCamera(), yaw: 0 }, e), needIcons = [];
  for (const n of NEEDS) { for (const k of NEEDS) s.needs[k] = k === n ? 5 : 80; w.update(0.016, 1); needIcons.push([n, w.map.get(s.id).icon.material.map]); } return { needIcons };
}
for (const name of names ? names.split(',') : Object.keys(STORIES)) {
  const { seed, f } = SCENARIOS[name], t = performance.now(); Math.random = chance; M.seed(seed * 7919); let r; try { f(M, st => (r = new ViewRun(M, name, seed, st, {}))); } catch (x) { if (!(x instanceof Stop)) throw x; } r.out.close();
  writeFileSync(join(out, name + '.json'), JSON.stringify({ name, seed, uid0: r.uid0, start: r.start, frames: r.frames, ops: r.ops, bodies: r.bodies, strings: r.strings, poses: [...r.poses] })); console.log(`${name}: ${r.frames} frames, ${r.ops.length} orders, ${r.bodies.length} bodies, ${r.poses.size} situations, ${((performance.now() - t) / 1000).toFixed(0)} s`);
}
await M.close(); await ts.close(); process.exit(0);
