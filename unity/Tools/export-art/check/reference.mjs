// Writes what the ORIGINAL code shows (ordinary colours, no tricks) to <out folder>, for Program.cs to compare with.
// Run with the browser game's folder as current directory:  node unity/Tools/export-art/check/reference.mjs <out folder>
//  cases.txt : one line per case, tab separated: model-or-object, colours, state, then for every material its values and triangles
//  geo.bin   : for every case with the default colours the triangles of every material, as 32-bit floats
import { mkdirSync, openSync, writeSync, closeSync } from 'node:fs';
import { join } from 'node:path';
import { open } from '../load.mjs';
import { byKey } from '../textures.mjs';
const out = process.argv[2]; mkdirSync(out, { recursive: true });
const g = await open(false), { OBJECTS, OBJ } = await g.load('/src/data/objects.ts'), { RECIPES } = await g.load('/src/data/recipes.ts'), F = await g.load('/src/render/food.ts'), { churchShell } = await g.load('/src/render/church.ts'), MAT = await g.load('/src/render/materials.ts');
let seed = 20261223; const rnd = () => (seed = (Math.imul(seed, 1103515245) + 12345) & 0x7fffffff) / 0x7fffffff, col = () => '#' + Math.floor(rnd() * 0x1000000).toString(16).padStart(6, '0');
const txt = openSync(join(out, 'cases.txt'), 'w'), bin = openSync(join(out, 'geo.bin'), 'w'); let cases = 0, mats = 0;
const hex = c => '#' + c.getHexString();
function values(m) { // base colour, texture, tint, emission, glow, rough, metal, opacity, two-sided, writes depth, bump, bump scale
  const t = m.map ? byKey(m.map.name) : null, b = m.bumpMap ? byKey(m.bumpMap.name).name : '', dark = m.emissive.getHex() === 0 || m.emissiveIntensity === 0; // the domes have a white glow of strength 0
  return [hex(m.color), t?.name ?? '', t?.tint ?? '', dark ? '' : m.emissiveMap ? (m.emissiveMap === m.map && hex(m.emissive) === '#ffffff' ? 'texture' : 'OTHER') : hex(m.emissive), dark ? 0 : m.emissiveIntensity, m.roughness, m.metalness, m.transparent ? m.opacity : 1, m.side === 2 ? 1 : 0, m.depthWrite ? 1 : 0, b, b ? m.bumpScale : 0].join('|');
}
function put(what, id, colors, state, group, geo) {
  const row = [what, id, colors.join(','), JSON.stringify(state)], chunks = [];
  for (const m of group.children) {
    const a = (m.geometry.index ? m.geometry.toNonIndexed() : m.geometry).attributes, n = a.position.count; mats++;
    row.push(values(m.material) + '|' + n / 3 + '|' + (m.castShadow ? 1 : 0)); if (!geo) continue;
    const f = new Float32Array(n * 8), mp = m.material.map, r = mp?.repeat ?? { x: 1, y: 1 }, o = mp?.offset ?? { x: 0, y: 0 }; for (let i = 0; i < n; i++) { f.set(a.position.array.subarray(i * 3, i * 3 + 3), i * 8); f.set(a.normal.array.subarray(i * 3, i * 3 + 3), i * 8 + 3); f[i * 8 + 6] = a.uv.array[i * 2] * r.x + o.x; f[i * 8 + 7] = a.uv.array[i * 2 + 1] * r.y + o.y; } chunks.push(Buffer.from(f.buffer));
  }
  row.splice(4, 0, geo ? '1' : '0'); writeSync(txt, row.join('\t') + '\n'); for (const c of chunks) writeSync(bin, c); cases++;
}
// ---- every object: its default colours (with triangles) and three random sets; every state that changes the model ----
const STATES = { agyas: [0, 24, 25, 60, 99.9, 100].flatMap(growth => [{ stage: 0, growth }, { stage: 2, growth }]), gyertyatarto: Array.from({ length: 15 }, (_, art) => ({ art })), postalada: [{ art: 0 }, { art: 1 }], festoallvany: [1, 2, 3, 7, 40].map(art => ({ art })) };
const SPECIAL = { piller: [[3, '#e2b553']], piller_t: [[3, '#e2b553']], horosz: [[0, '#c79a3e']], mellekoltar: [[1, '#28507a'], [1, '#5b3a22']] };
for (const id of [...OBJECTS.map(o => o.id), 'oszlop_t', 'piller_t']) {
  if (id === 'etel') continue; const def = OBJ[id.replace(/_t$/, '')].colors, sets = [def, ...[0, 1, 2].map(() => def.map(col))]; for (const [i, c] of SPECIAL[id] ?? []) for (const r of [def, def.map(col)]) sets.push(r.map((v, k) => (k === i ? c : v)));
  if (id === 'piller' || id === 'piller_t') sets.push(def.slice(0, 3), def.slice(0, 3).map(col)); if (id === 'viragagyas') sets.push(def.slice(0, 1), [col()]);
  for (const s of STATES[id] ?? [{}]) sets.forEach((c, i) => { const special = SPECIAL[id] || id === 'viragagyas'; put('obj', id, c, s, g.furniture({ defId: id, colors: c, state: s }), i === 0 || special); });
}
for (const r of RECIPES) { for (let n = 1; n <= 14; n++) for (const bad of [false, true]) put('obj', 'etel', [], { food: r.id, portions: n, bad }, g.furniture({ defId: 'etel', colors: [], state: { food: r.id, portions: n, bad } }), n < 13); const k = new g.Kit(); F.plateFood(k, r.id); put('plate', r.id, [], {}, k.build(), true); }
put('obj', 'etel', [], {}, g.furniture({ defId: 'etel', colors: [], state: {} }), true);
for (const id of ['templom_kat', 'templom_ort']) { const s = churchShell(id); for (const p of ['outer', 'inner', 'floor']) put('church', id + ':' + p, [], {}, s[p], true); }
// ---- floors, walls, roofs ----
const one = m => ({ children: [{ geometry: { attributes: { position: { count: 0 } } }, material: m }] });
for (const [what, list] of [['floor', MAT.FLOORS], ['wall', MAT.WALLS], ['roof', MAT.ROOFS]]) for (const s of list) for (const c of [s.color, col(), col()]) put(what, s.id, [c], {}, one(what === 'roof' ? MAT.roofMaterial(s.id, c) : MAT.surfaceMaterial(s.id, c, what === 'floor')), false);
closeSync(txt); closeSync(bin); console.log(cases, 'cases', mats, 'materials'); await g.close(); process.exit(0);
