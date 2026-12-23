// Records everything that has no running time: helpers, lots, walking, placing, storeys, making people, old saves.
// Usage (current directory = the browser game): node static.mjs <output folder>
import { setup, put, clone } from './lib.mjs';
const out = process.argv[2], M = await setup(), { util: U, lot: L, objects: O, nav: N, storey: S } = M, R = U.rng(4242);
const int = n => Math.floor(R() * n), any = l => l[int(l.length)], near = (v, k = 1000) => Math.round(v * k) / k;
const whys = [], why = r => { const s = r.ok ? '' : r.why ?? '?'; let i = whys.indexOf(s); if (i < 0) i = whys.push(s) - 1; return i; };

// ---------------- helpers ----------------
{
  const hypot = [], fixed = [], fmt = [], mix = [], hash = [], sort = [], rng = [], trig = [], round = [], clock = [];
  for (let i = 0; i < 20000; i++) { const x = i % 3 ? (R() - 0.5) * 30 : int(13) - 6, z = i % 5 ? (R() - 0.5) * 30 : int(13) - 6; hypot.push([x, z, Math.hypot(x, z)]); }
  for (let i = 0; i < 20000; i++) { const d = 1 + (i % 3), v = i % 7 === 0 ? (int(4001) - 2000) / 2000 : (R() - 0.5) * 2; fixed.push([v, d, +v.toFixed(d)]); }
  for (let i = 0; i < 2000; i++) { const v = (R() - 0.3) * 10 ** (1 + (i % 7)); fmt.push([v, U.fmt(v)]); round.push([v, Math.round(v)]); } for (let i = -9; i < 10; i++) round.push([i + 0.5, Math.round(i + 0.5)]); round.push([0.49999999999999994, Math.round(0.49999999999999994)]);
  const hex = () => '#' + int(0x1000000).toString(16).padStart(6, '0');
  for (let i = 0; i < 3000; i++) { const a = hex(), b = hex(), t = R(), k = R() * 2 - 1; mix.push([a, b, t, U.mixHex(a, b, t), k, U.shade(a, k)]); }
  for (const s of ['', 'a', 'telek', 'árvíztűrő tükörfúrógép', 's1abc|s2', 'ß→😀']) hash.push([s, U.hashStr(s)]);
  for (const s of [0, 1, 7, 123456, 4294967295]) { const r = U.rng(s); rng.push([s, Array.from({ length: 200 }, r)]); }
  for (let n = 0; n < 130; n++) { const s = 1000 + n, r = U.rng(s); let c = 0; const a = Array.from({ length: n % 70 }, (_, i) => i).sort(() => (c++, r() - 0.5)); sort.push([s, n % 70, 'random', a, c]); }
  for (let n = 0; n < 60; n++) { const k = Array.from({ length: 2 + n * 3 }, () => int(6)), a = k.map((_, i) => i).sort((x, y) => k[x] - k[y]); sort.push([0, k.length, k, a, 0]); }
  for (let i = 0; i < 4000; i++) { const a = (R() - 0.5) * 12, b = (R() - 0.5) * 12, p = R(); trig.push([a, b, p, Math.sin(a), Math.cos(a), Math.atan2(a, b), Math.pow(p, 2.2), Math.pow(1.25, i % 10)]); }
  for (let i = 0; i < 300; i++) { const m = R() * 1440, d = 1 + int(40); clock.push([m, M.time.clock(m), d, M.time.weekday(d), M.time.isWeekend(d)]); }
  put(`${out}/helpers.json`, { hypot, fixed, fmt, round, mix, hash, sort, rng, trig, clock });
}

// ---------------- lots ----------------
const ids = O.OBJECTS.map(o => o.id), usual = ids.filter(i => !O.OBJ[i].hidden), small = ids.filter(i => O.OBJ[i].small);
const add = (l, id, p) => { const k = 'x' + Object.keys(l.objects).length + '_' + int(1e6).toString(36); l.objects[k] = { id: k, defId: id, colors: [...O.OBJ[id].colors], state: {}, ...p }; return k; };
/** The same as the "add a floor" button. */
export function storey(l) { S.addStorey(l, false); const n = L.levels(l) - 2, f = S.stairSpot(l, n); if (f) add(l, 'lepcso', f); return !!f; }
function furnish(l, n, tries) { // furniture on one level, anywhere it fits
  for (let i = 0; i < tries; i++) { const id = any(usual), d = O.OBJ[id]; if (d.stairs) continue; if (d.small && R() < 0.7) { const f = L.topSpot(l, id, Object.values(l.objects).filter(o => L.levelOf(l, L.center(o).z) === n)); if (f) { add(l, id, f); continue; } }
    const x = int(l.size.w), z = n * L.stride(l) + int(l.size.d), rot = int(4), p = R() < 0.5 ? { x, z } : L.settle(l, { defId: id, x: x + near(R()), z: z + near(R()), rot }); if (L.canPlace(l, id, p.x, p.z, rot).ok && !N.blocksWay(l, { id: 'uj', defId: id, ...p, rot, colors: [], state: {} })) add(l, id, { ...p, rot }); }
}
const lots = {};
for (const h of M.houses.HOUSES) { lots[h.id] = h.make(); const a = h.make(); storey(a); furnish(a, 1, 60); lots[h.id + '_2'] = a; const b = clone(a); storey(b); furnish(b, 2, 60); furnish(b, 0, 30); lots[h.id + '_3'] = b; }
for (const c of M.churches.CHURCHES) lots[c.id] = c.make();
{ const b = new M.houses.Builder('telek', 'Próba', 26, 26); b.room(4, 4, 8, 8, ['parketta', '#c99f70'], ['sima', '#f3e6d2']).room(12, 4, 6, 8, ['parketta', '#c99f70'], ['sima', '#f3e6d2']).room(4, 12, 14, 6, ['csempe', '#c99f70'], ['sima', '#f3e6d2']).room(0, 22, 4, 4, ['csempe', '#c99f70'], ['sima', '#f3e6d2']); b.door('h', 8, 18).door('v', 12, 8).door('h', 9, 12).door('h', 14, 12, 'uveges').door('h', 1, 22).win('h', 5, 4, 14, 4).win('v', 4, 9, 18, 14); furnish(b.lot, 0, 400); lots.proba = b.lot; lots.ures = L.emptyLot('telek', 'Üres', 20, 20); }

function lotRecord(name, l) {
  const rows = L.rows(l), w = l.size.w, all = Object.values(l.objects), n = new N.Nav(l), rooms = L.findRooms(l), cell = () => [int(w), int(rows)], r = { name, lot: clone(l) };
  Object.assign(r, { rows, levels: L.levels(l), value: L.lotValue(l), gateX: L.gateX(l), gate: N.gateOf(l, n), rooms: [...rooms.ids].join(','), count: rooms.count, blocked: [...n.blocked].join('') });
  r.levelOf = Array.from({ length: 60 }, () => { const z = near(R() * (rows + 4) - 2); return [z, L.levelOf(l, z)]; });
  const pos = () => { const k = int(4), z = R() * (rows + 1) - 0.5, x = R() * (w + 1) - 0.5; return k < 2 ? [int(w), int(rows)] : k === 2 ? [near(x, 2), near(z, 2)] : [near(x), near(z)]; };
  r.place = []; for (let i = 0; i < 6000; i++) { const id = i < ids.length ? ids[i] : any(ids), [x, z] = pos(), rot = int(4); r.place.push([id, x, z, rot, why(L.canPlace(l, id, x, z, rot))]); }
  r.placeOn = []; const hosts = all.filter(o => L.topsOf(o).length); if (hosts.length) for (let i = 0; i < 1500; i++) { const h = any(hosts), t = any(L.topsOf(h)), id = R() < 0.8 ? any(small) : any(ids), q = L.dims(O.OBJ[id], 0), x = near(t.x0 + (t.x1 - t.x0) * (R() * 1.2 - 0.1) - q.w / 2), z = near(t.z0 + (t.z1 - t.z0) * (R() * 1.2 - 0.1) - q.d / 2), rot = int(4), y = R() < 0.9 ? t.y : t.y + 0.03; r.placeOn.push([id, x, z, rot, h.id, y, why(L.canPlace(l, id, x, z, rot, undefined, { on: h.id, y }))]); }
  r.move = []; for (const o of all) for (let i = 0; i < 6; i++) { const x = o.x + (int(9) - 4) / 4, z = o.z + (int(9) - 4) / 4, rot = R() < 0.6 ? o.rot : int(4); r.move.push([o.id, x, z, rot, why(L.canPlace(l, o.defId, x, z, rot, o.id, { on: o.on, y: o.y }))]); }
  r.rect = all.map(o => { const q = L.rectOf(o), c = L.center(o); return [o.id, q.x0, q.x1, q.y0, q.y1, q.z0, q.z1, c.x, c.z, L.cells(o)]; });
  r.tops = hosts.map(o => [o.id, L.topsOf(o).map(t => [t.y, t.x0, t.x1, t.z0, t.z1])]);
  r.settle = []; for (let i = 0; i < 1500; i++) { const id = any(ids), [x, z] = pos(), rot = int(4), free = R() < 0.2, p = L.settle(l, { defId: id, x, z, rot }, undefined, free); r.settle.push([id, x, z, rot, free, p.x, p.z]); }
  for (const o of all) { const x = o.x + near(R() * 0.4 - 0.2), z = o.z + near(R() * 0.4 - 0.2), p = L.settle(l, { ...o, x, z }, o.id); r.settle.push([o.defId, x, z, o.rot, false, p.x, p.z, o.id, o.on ?? null, o.y ?? 0]); }
  r.freeSpot = ids.map(id => { const [x, z] = cell(), k = R() < 0.3 ? 4 : 9, f = L.freeSpot(l, id, x, z, k); return [id, x, z, k, f && [f.x, f.z, f.rot]]; });
  r.topSpot = small.map(id => { const hs = all.filter(() => R() < 0.7), f = L.topSpot(l, id, hs); return [id, hs.map(h => h.id), f && [f.x, f.z, f.on, f.y]]; });
  r.between = []; for (let i = 0; i < 3000; i++) { const a = [near(R() * w), near(R() * rows)], b = [near(a[0] + (R() - 0.5) * 5), near(a[1] + (R() - 0.5) * 5)]; r.between.push([...a, ...b, L.wallBetween(l, ...a, ...b)]); }
  r.facing = []; for (let i = 0; i < 1500; i++) { const o = any(all.length ? all : [null]); if (!o) break; const c = L.center(o), x = near(c.x + (R() - 0.5) * 3), z = near(c.z + (R() - 0.5) * 3), a = R() < 0.5 ? int(4) * Math.PI / 2 : R() * 7, far = R() < 0.5 ? 0.85 : 1.15, f = L.facingTable(l, x, z, a, far); r.facing.push([x, z, a, far, f && f.edge]); }
  r.climb = []; const st = L.stairsOf(l); for (let i = 0; i < 600 && st.length; i++) { const c = L.center(any(st)), x = near(c.x + (R() - 0.5) * 5), z = near(c.z + (R() - 0.5) * 5); r.climb.push([x, z, L.climbAt(l, x, z)]); }
  r.stairs = st.map(o => { const p = L.stairPlan(l, o), e = N.stairEnds(l, o); return [o.id, p.low, p.high, [p.hole.x0, p.hole.x1, p.hole.z0, p.hole.z1], e.low, e.high, e.hole]; }); r.holes = [0, 1, 2].map(k => L.holesOn(l, k).map(h => [h.x0, h.x1, h.z0, h.z1]));
  r.cellFree = Array.from({ length: w * rows }, (_, i) => +L.cellFree(l, i % w, (i / w) | 0)).join('');
  const D = [M.openings.DOOR.fa, M.openings.WINDOW.alap, ...M.openings.DOORS.slice(0, 4), ...M.openings.WINDOWS.slice(0, 6)]; r.walls = Object.keys(l.walls).map(k => { const d = any(D), kind = M.openings.DOOR[d.id] ? 'ajto' : 'ablak'; return [k, L.doorFree(l, k), d.id, kind, L.wallBusy(l, k, d, kind), L.hungOn(l, k).map(o => o.id)]; });
  // walking
  r.step = Array.from({ length: w * rows }, (_, i) => { let b = 0, j = 0; for (let dx = -1; dx <= 1; dx++) for (let dz = -1; dz <= 1; dz++) if (dx || dz) b |= +n.canStep(i % w, (i / w) | 0, dx, dz) << j++; return b; });
  r.nearest = []; for (let z = -2; z < rows + 2; z++) for (let x = -2; x < w + 2; x++) r.nearest.push([x, z, ...n.nearestFree(x, z)]);
  r.reach = [...n.reach(r.gate)].join(''); r.usable = [...N.usable(l)]; r.approach = all.map(o => [o.id, n.approach(o)]);
  r.stand = []; for (const o of all) { const c = L.center(o), from = [...n.approach(o).map(a => [a[0] + 0.5, a[1] + 0.5]), ...Array.from({ length: 4 }, () => [near(c.x + (R() - 0.5) * 4), near(c.z + (R() - 0.5) * 4)])]; for (const [x, z] of from) { const gap = R() < 0.8 ? 0.36 : 0.5, p = n.stand(o, x, z, gap); r.stand.push([o.id, x, z, gap, p && [p.x, p.z]]); } }
  r.clear = []; for (let i = 0; i < 3000; i++) { const x = int(w), z = int(rows), a = [near(x + R()), near(z + R())], b = [near(a[0] + (R() - 0.5) * 3), near(a[1] + (R() - 0.5) * 3)]; r.clear.push([...a, ...b, n.clear(...a, ...b)]); }
  r.paths = []; for (let i = 0; i < 500; i++) { const a = R() < 0.9 ? n.nearestFree(...cell()) : cell(), g = R() < 0.4 && all.length ? n.approach(any(all)) : Array.from({ length: 1 + int(3) }, cell); r.paths.push([a, g, n.path(a, g)]); }
  r.blocks = []; for (let i = 0, k = 0; i < 900 && k < 90; i++) { const id = any(usual), [x, z] = cell(), rot = int(4); if (!L.canPlace(l, id, x, z, rot).ok) continue; k++; r.blocks.push([id, x, z, rot, N.blocksWay(l, { id: 'uj', defId: id, x, z, rot, colors: [], state: {} })]); }
  for (const o of all.slice(0, 40)) { const x = o.x + int(3) - 1, z = o.z + int(3) - 1; r.blocks.push([o.defId, x, z, o.rot, N.blocksWay(l, { ...o, x, z }), o.id]); } // moving something that is already there
  // storeys
  const plan = S.storeyPlan(l); r.plan = { tiles: plan.tiles, walls: plan.walls.map(q => [q.k, q.from, q.out]), cost: plan.cost }; r.stairSpot = Array.from({ length: L.levels(l) }, (_, k) => S.stairSpot(l, k)); { const c = clone(l); const ok = S.addStorey(c, false); r.added = { ok, lot: c, spot: S.stairSpot(c, L.levels(c) - 2) }; const e = clone(l); S.addStorey(e, true); r.addedEmpty = [e.levels, e.tiles.length, Object.keys(e.walls).length]; }
  { const c = clone(l), gone = S.dropStorey(c); r.dropped = { gone, lot: c }; } return r;
}
for (const [k, l] of Object.entries(lots)) { put(`${out}/lot_${k}.json`, lotRecord(k, l)); console.log('lot', k, Object.keys(l.objects).length, 'objects'); }
put(`${out}/whys.json`, whys);

// ---------------- people ----------------
{
  const C = M.create, seeds = [], STAGES = ['ujszulott', 'ovodas', 'kisiskolas', 'kamasz', 'ifjuFelnott', 'felnott', 'idos'];
  for (let i = 1; i <= 150; i++) {
    const uid0 = M.uids(); M.seed(i * 977); const body = i % 2 ? 'female' : 'male', other = i % 3 ? 'male' : 'female', a = C.newSim(body, STAGES[i % 7]), b = C.newSim(other, STAGES[(i * 3) % 7], 'Teszt'), k = i % 5 ? 'female' : 'male', soft = i % 4 === 0;
    const child = C.inherit(a.appearance, b.appearance, k), part = clone(a.appearance), parts = M.looks.PARTS.map(p => p.id); for (const p of parts) C.randomPart(part, p, undefined, soft); const look = C.randomAppearance(k); const own = U.rng(i), look2 = C.randomAppearance(k, own), outfits = C.randomOutfits(body, own), next = own();
    const orth = i % 2 === 0, priest = C.newPriest('atya_' + i, orth), wear = [a, b, priest].map(s => M.wear.churchWear(s)); seeds.push({ i, uid0, body, other, k, soft, orth, a, b, child, part: { presets: part.presets, morphs: part.morphs }, look, look2, outfits, next, priest, wear, calls: M.calls() });
  }
  const games = []; for (let i = 0; i < 12; i++) { const uid0 = M.uids(); M.seed(5000 + i); const sims = Array.from({ length: 1 + (i % 8) }, (_, j) => C.newSim(j % 2 ? 'male' : 'female', STAGES[(i + j) % 7], 'Próba')); const st = C.newGame('Próba', sims, M.houses.HOUSES[i % 3].make(), 1000 * i); games.push({ i, uid0, n: sims.length, st: clone(st), calls: M.calls() }); }
  const wear = []; for (let i = 0; i < 4000; i++) { const items = Array.from({ length: 1 + int(5) }, () => ({ id: any(M.looks.CLOTHES).id, colors: [] })); wear.push([items.map(x => x.id), M.wear.churchWear({ appearance: { outfits: { templom: { items } } } })]); } wear.push([null, M.wear.churchWear({ appearance: { outfits: {} } })]);
  const lines = []; for (const id of [...Object.keys(M.actions.SOCIAL), 'nincs']) for (let s = 0; s < 40; s++) lines.push([id, s * 25 + (s % 7), s % 3 === 0, M.talk.lines(id, s * 25 + (s % 7), 'Ábel', s % 3 === 0)]);
  const food = []; for (const x of M.recipes.RECIPES) for (let n = 1; n <= 18; n++) food.push([x.id, n, M.recipes.cookTime(x, n), M.recipes.cookCost(x, n)]);
  const portions = []; for (const z of ['egy', 'csalad', 'buli']) for (let f = 0; f < 12; f++) portions.push([z, f, M.recipes.portionsOf(z, f)]);
  put(`${out}/people.json`, { seeds, games, wear, lines, food, portions, by: ['fozes', 'grillezes'].map(a => [a, M.recipes.recipesFor(a).map(x => x.id)]), kinds: ids.map(i => [i, O.kindOf(i)]) });
}
await M.close(); console.log('static recorded');
