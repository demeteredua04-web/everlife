// Records what the original HumanCharacter does: (1) every pose in every situation, frame by frame without smoothing,
// (2) long random sequences with smoothing, changing activities, clothes and frame times, (3) one blanket per sleeper.
// Usage (in ..): node <this file> <output folder>
import { rng, seed } from './env.mjs'; import { open } from '../ts.mjs'; import { openSync, writeSync, closeSync, writeFileSync, mkdirSync } from 'node:fs'; import { join } from 'node:path';
const out = process.argv[2]; mkdirSync(out, { recursive: true }); const ts = await open(); const { HumanCharacter, BONES } = await ts.load('/src/render/character.ts'), { loadPeople, META } = await ts.load('/src/render/people/data.ts'), { newSim } = await ts.load('/src/sim/create.ts'), { SimView } = await ts.load('/src/render/simview.ts'), { SKIRTS } = await ts.load('/src/render/people/clothes.ts'), THREE = await ts.load('three'); await loadPeople();
seed(1); const V = a => a && { x: a[0], y: a[1], z: a[2] }, wire = s => ({ ...s, touch: V(s.touch), mate: s.mate && { ...s.mate, aim: V(s.mate.aim) } });
class Out { constructor(n) { this.f = openSync(join(out, n), 'w'); this.b = new Float64Array(1 << 17); this.n = 0; } put(...v) { for (const x of v) { if (this.n === this.b.length) this.flush(); this.b[this.n++] = x; } } flush() { if (this.n) writeSync(this.f, Buffer.from(this.b.buffer, 0, this.n * 8)); this.n = 0; } close() { this.flush(); closeSync(this.f); } }

// ---- bodies ----
const bodies = [], points = []; const STAGES = ['ovodas', 'kisiskolas', 'kamasz', 'ifjuFelnott', 'felnott', 'idos'];
function describe(m, sim, fit, preg) { const S = m.sh, items = sim.appearance.outfits[fit].items; bodies.push({ stage: sim.stage, sex: sim.appearance.baseBody, J: S.J, height: S.height, head: S.head, ab: m.ab, legY: m.legY, girth: m.girth, skirt: items.some(i => SKIRTS.has(i.id)), rig: m.rig.body, preg, grips: ['L', 'R'].flatMap(s => { const g = m.rig.grip(s); return [...g.p.toArray(), ...g.q.toArray()]; }) }); points.push(S.P.slice(0, 13380 * 3)); return bodies.length - 1; }
const people = []; for (const st of [...STAGES, 'ujszulott']) for (const g of ['female', 'male']) { const sim = newSim(g, st, 'X'), m = new HumanCharacter(1024), preg = g === 'female' && st === 'ifjuFelnott'; const fit = st === 'idos' ? 'unnepi' : 'hetkoznapi'; m.setAppearance(sim.appearance, st, fit, preg); people.push({ m, sim, body: describe(m, sim, fit, preg) }); }

// ---- one frame of the original ----
const v = new THREE.Vector3(), props = [];
function frame(o, m) {
  for (const b of BONES) { const r = m.bones[b].quaternion; o.put(r.x, r.y, r.z, r.w); } o.put(...m.hip.toArray(), ...m.inner.quaternion.toArray(), ...m.inner.position.toArray()); const e = m.eyes[0].quaternion; o.put(e.x, e.y, e.z, e.w); const f = m.morphs[0].morphTargetInfluences; for (let i = 0; i < 6; i++) o.put(f[i]);
  m.root.updateMatrixWorld(true); for (const b of ['handL', 'handR', 'footL', 'footR', 'head']) o.put(...m.bones[b].getWorldPosition(v).toArray()); o.put(...m.headTop(v).toArray(), ...m.holders.munka.position.toArray()); let k = props.indexOf(m.propPose); if (k < 0) k = props.push(m.propPose) - 1; o.put(k);
}

// ---- (1) every pose ----
const PER = { all: 30, hasznal: 10, foz: 2.6, vag: 1.3, eszik: 4.4, iszik: 5.6, gepel: 4, ir: 5, zongora: 9, fest: 11.4, gitar: 3.6, beszel: 18.4, hallgat: 3.7, nevet: 3.4, olel: 7, csok: 5.7, puszi: 3.4, puszitkap: 5.2, osszebuj: 7.9, integet: 0.9, olvas: 9, ringat: 3.7, mosakszik: 1.26, mosogat: 9, fogmos: 7, zuhany: 17, telefon: 18.4, kertesz: 7, as: 2.6, jatszik: 4.2, suly: 3, torna: 36, tancol: 21, fut: 0.73, ima: 10.5, terdel: 3, keresztvet: 6.5, gyertya: 8, ikon: 7, aldas: 7, pap: 12.6, kad: 20, uszik: 5, ul: 20, fekszik: 5 };
const base = { stance: 'stand', pose: 'all', surface: 0, asleep: false, mood: 60, talking: false, walked: 0 }, W = { hasznal: [0.05, 1.05, 0.52], foz: [0.02, 0.99, 0.45], vag: [-0.03, 0.93, 0.46], eszik: [0, 0.77, 0.42], gepel: [0, 0.78, 0.46], ir: [0, 0.77, 0.4], zongora: [0.02, 0.75, 0.44], mosakszik: [0, 0.89, 0.5], mosogat: [0.04, 0.855, 0.48], fogmos: [0, 0.89, 0.5], fest: [0, 1.22, 0.5], gyertya: [0, 0.99, 0.6], kertesz: [0.1, 0.05, 0.55], as: [-0.1, 0.21, 0.52], jatszik: [0, 0.74, 0.41] };
const cases = [], PO = new Out('poses.bin'); let total = 0;
function record(who, state, per, extra = {}) {
  const { m, body } = who, K = cases.length, r = rng(K * 7919 + 5), n = extra.n ?? 64; seed(K + 1000); m.act = ''; m.first = true; m.eyes.forEach(e => e.rotation.set(0, 0, 0)); m.look.set(0, 0); m.cur.lie = m.cur.surf = 0; m.blanket = null; m.bkey = 'x';
  cases.push({ body, state: wire(state), n }); const own = r() * 97, t0 = r() * 100; m.seed = own;
  for (let i = 0; i < n; i++) { const t = t0 + ((i + r() * 0.5) * 2 * per) / n, ph = extra.phase ? (i * 4 * Math.PI) / n + r() * 0.1 : r() * 50, bl = -0.2 + ((i * 7) % 20) * 0.02; m.t = t - 1; m.phase = ph; m.blink = bl + 1; m.first = true; m.bkey = ''; m.morphs[0].morphTargetInfluences.fill(0); PO.put(t - 1, own, ph, bl + 1); const nb = state.blanket; m.update(1, nb ? { ...state, blanket: null } : state); frame(PO, m); total++; }
}
let turn = 0; const some = (n = 3) => { const l = []; for (let i = 0; i < n; i++) { const st = (turn + i * 2) % 6; l.push(people[st * 2], people[st * 2 + 1]); } turn++; return l; };
for (const pose of Object.keys(PER)) {
  const S = [{}, { surface: 0.1, mood: 20, talking: true }, { look: 0.8, talk: 'mond' }, { stance: 'sit', surface: 0.45 }, { stance: 'sit', surface: 0.45, table: true, look: -0.9, talk: 'hallgat', mood: 80 }, { stance: 'sit', surface: 0.78 }, { stance: 'tub', surface: 0.12 }, { stance: 'walk' }, { stance: 'lie', surface: 0.47 }, { stance: 'swim', surface: 1.2 }];
  if (W[pose]) S.push({ touch: W[pose], pot: pose === 'foz' }, { touch: W[pose].map((x, i) => x + [0.1, -0.12, 0.09][i]), look: 1.9 }, { stance: 'sit', surface: 0.45, touch: W[pose], food: 'leves' });
  if (['ima', 'olvas', 'ir', 'gepel', 'eszik', 'zongora', 'jatszik'].includes(pose)) S.push({ stance: 'sit', surface: 0.62, look: 0.3 });
  for (const s of S) for (const p of some()) record(p, { ...base, ...s, pose }, PER[pose], { phase: s.stance === 'walk' });
}
for (const s of [{ still: true }, { still: true, mood: 20 }, { mood: 10 }, { stance: 'walk', run: true }, { stance: 'walk', run: true, look: 2.4 }, { stance: 'walk', look: -0.7, talk: 'mond' }, { asleep: true, stance: 'lie', surface: 0.02 }, { crying: true }, { talk: 'mond', look: 0.2 }, { talk: 'hallgat', look: -2 }]) for (const p of people.slice(0, 12)) record(p, { ...base, ...s }, 15, { phase: s.stance === 'walk' });
for (const p of people.slice(12)) for (const s of [{ surface: 0.47, asleep: true }, { surface: 0.03 }, { surface: 0.47, crying: true }, { surface: 0.47, look: 1 }]) record(p, { ...base, stance: 'lie', pose: 'fekszik', ...s }, 10);
const single = cases.length;
// couples: the real distances from SimView, for all pairs of bodies
const couple = SimView.prototype.couple; for (let i = 0; i < 12; i++) for (let j = 0; j < 12; j++) for (const [kind, seated] of [['olel', 0], ['csok', 0], ['puszi', 0], ['osszebuj', 0], ['osszebuj', 1]]) {
  if (kind === 'csok' && (i < 6 || j < 6)) continue; const a = { model: people[i].m }, b = { model: people[j].m }; couple(a, b, kind, j % 2 ? 0.5 : -0.5, 0.1, !!seated, { position: { rotY: 0 } }, 0.62);
  for (const [x, p] of [[a, people[i]], [b, people[j]]]) record(p, { ...base, ...(seated ? { stance: 'sit', surface: 0.45 } : {}), pose: x.mate.pose, mate: x.mate.m }, PER[x.mate.pose], { n: 60 });
}
PO.close(); console.log(`${cases.length} cases (${cases.length - single} of couples), ${total} moments`);

// ---- (2) sequences ----
const SO = new Out('runs.bin'), runs = []; let frames = 0; const poses = Object.keys(PER);
for (let k = 0; k < 28; k++) {
  const p = people[k % 14], sim = structuredClone(p.sim), r = rng(500 + k), pick = l => l[Math.floor(r() * l.length)]; seed(9000 + k); const m = new HumanCharacter(1024); const steps = []; let body = -1; const fits = ['hetkoznapi', 'munka', 'alvas', 'furdo', 'unnepi'];
  for (let j = 0; j < 90; j++) {
    const keep = Math.random; if (j % 30 === 0) { const f = pick(fits), preg = sim.appearance.baseBody === 'female' && j === 60 && sim.stage === 'felnott'; const was = m.key; m.setAppearance(sim.appearance, sim.stage, f, preg); if (m.key !== was) body = describe(m, sim, f, preg); } if (Math.random !== keep) throw 1;
    const stance = p.sim.stage === 'ujszulott' ? 'lie' : pick(['stand', 'stand', 'stand', 'walk', 'walk', 'sit', 'sit', 'lie', 'tub', 'swim']), pose = pick(poses), speed = 0.3 + r() * 2.6; const s = { ...base, stance, pose, surface: stance === 'sit' ? pick([0.45, 0.4, 0.75]) : stance === 'lie' ? 0.5 : stance === 'stand' ? pick([0, 0, 0.1]) : 0.2, mood: r() * 100, talking: r() < 0.4, asleep: stance === 'lie' && r() < 0.7, crying: r() < 0.1, still: r() < 0.05, table: r() < 0.5, run: stance === 'walk' && speed > 1.9 };
    if (r() < 0.3) s.talk = pick(['mond', 'hallgat']); if (r() < 0.35) s.look = r() * 5 - 2.5; if (r() < 0.4 && W[pose]) s.touch = W[pose]; if (stance === 'lie' && r() < 0.7) s.blanket = '#88aacc';
    if (stance === 'stand' && ['olel', 'csok', 'puszi', 'puszitkap', 'osszebuj'].includes(pose)) { const kind = pose === 'puszitkap' ? 'puszi' : pose, a = { model: m }, b = { model: pick(people.slice(0, 12)).m }; couple(pose === 'puszitkap' ? b : a, pose === 'puszitkap' ? a : b, kind, 0.5, 0.1, false, { position: { rotY: 0 } }, 0.6); s.mate = a.mate.m; }
    const n = 5 + Math.floor(r() * 90); steps.push({ body, state: wire(s), n, speed }); m.drape = () => new THREE.BufferGeometry(); for (let i = 0; i < n; i++) { const dt = r() < 0.1 ? 0.0001 : 0.002 + r() * r() * 0.15; s.walked = stance === 'walk' ? speed * dt : 0; m.update(dt, s); SO.put(dt, s.walked, m.t, m.phase, m.blanket ? 1 : 0, m.blanket ? m.blanket.position.y : 0); frame(SO, m); frames++; }
  }
  runs.push({ rng: 9000 + k, baby: p.sim.stage === 'ujszulott', steps });
}
SO.close(); console.log(`${runs.length} sequences, ${frames} frames`);

// ---- (3) blankets ----
const sleep = []; const BO = new Out('blanket.bin'); for (const [i, f] of [[8, 'alvas'], [7, 'alvas'], [2, 'alvas'], [12, 'hetkoznapi']]) {
  seed(i + 77); const { sim } = people[i], m = new HumanCharacter(1024); m.setAppearance(sim.appearance, sim.stage, f, false); const body = describe(m, sim, f, false); const s = { ...base, stance: 'lie', surface: 0.5, asleep: true }; m.update(0.016, s); const meshes = []; m.root.updateMatrixWorld(true);
  m.root.traverse(o => { if (!o.isSkinnedMesh || !o.visible) return; const g = o.geometry, P = g.attributes.position, si = g.attributes.skinIndex, sw = g.attributes.skinWeight, ix = g.index; if (!ix) return; const t = new THREE.Vector3(), mo = []; const inf = o.morphTargetInfluences ?? []; for (let a = 0; a < P.count; a++) { t.fromBufferAttribute(P, a); inf.forEach((w, k) => { if (w) { const D = g.morphAttributes.position[k]; t.x += D.getX(a) * w; t.y += D.getY(a) * w; t.z += D.getZ(a) * w; } }); mo.push(t.x, t.y, t.z); } meshes.push({ n: P.count, i: ix.count }); BO.put(...mo); for (let a = 0; a < P.count; a++) BO.put(si.getX(a), si.getY(a), si.getZ(a), si.getW(a), sw.getX(a), sw.getY(a), sw.getZ(a), sw.getW(a)); for (let a = 0; a < ix.count; a++) BO.put(ix.getX(a)); });
  m.posed = null; const g = m.drape(0.485); const P = g.attributes.position, N = g.attributes.normal; sleep.push({ body, rng: i + 77, meshes, verts: P.count, tris: g.index.count / 3 }); BO.put(...P.array, ...N.array, ...g.attributes.uv.array, ...g.index.array); }
BO.close(); console.log(sleep.length + ' blankets');
const all = new Float32Array(points.length * 13380 * 3); points.forEach((p, i) => all.set(p, i * 13380 * 3)); writeFileSync(join(out, 'points.bin'), Buffer.from(all.buffer)); writeFileSync(join(out, 'cases.json'), JSON.stringify({ bodies, cases, runs, sleep, props })); console.log(bodies.length + ' bodies'); await ts.close(); process.exit(0);
