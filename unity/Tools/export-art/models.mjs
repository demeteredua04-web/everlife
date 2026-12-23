// Writes Assets/Everlife/Models/**.glb and art.json. Run with the browser game's folder as current directory:
//   node unity/Tools/export-art/models.mjs
// Textures come from the browser (textures.page.js); run that first, their sizes are read from the PNG files.
import { existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { createHash } from 'node:crypto';
import { open } from './load.mjs';
import { pack } from './glb.mjs';
import { lookOf } from './looks.mjs';
import { TEXTURES } from './textures.mjs';

const assets = join(dirname(fileURLToPath(import.meta.url)), '../../Assets/Everlife'), out = join(assets, 'Models');
const g = await open(), { OBJECTS, OBJ } = await g.load('/src/data/objects.ts'), { RECIPES } = await g.load('/src/data/recipes.ts'), F = await g.load('/src/render/food.ts'), { churchShell } = await g.load('/src/render/church.ts'), MAT = await g.load('/src/render/materials.ts');
const { MeshoptEncoder: E } = await import(pathToFileURL(g.req.resolve('meshoptimizer')).href); await E.ready; const reorder = ix => E.reorderMesh(ix, true, false);

const looks = {}, models = {}, byHash = new Map();
const ORDER = ['fa', 'szovet', 'matt', 'level', 'fenyes', 'fem', 'feny', 'kepernyo', 'viz', 'uveg'];
/** One name per different look; the same picture with another roughness gets a number. */
function register(name, look) { const s = JSON.stringify(look); for (let i = 1; ; i++) { const n = i > 1 ? name + '_' + i : name; if (!looks[n]) looks[n] = look; if (JSON.stringify(looks[n]) === s) return n; } }
for (const k of ORDER) { const q = lookOf(MAT.material(k, '#ffffff')); register(q.name, q.look); }

function add(key, group, { keep = () => true, shadow = true, clamp } = {}) {
  const parts = new Map();
  for (const m of group.children) {
    const q = lookOf(m.material); if (!keep(q)) continue; const name = register(q.name, q.look), L = looks[name], f = q.color && g.formula(q.color);
    const paint = !q.color ? {} : f ? { slot: f.slot, ...(f.shade.length ? { shade: f.shade } : {}) } : { color: q.color };
    const a = m.geometry.index ? m.geometry.toNonIndexed().attributes : m.geometry.attributes; let uv = a.uv.array; const map = m.material.map;
    if (map && (map.repeat.x !== 1 || map.offset.x)) { uv = Float64Array.from(uv, (v, i) => (i % 2 ? v * map.repeat.y + map.offset.y : v * map.repeat.x + map.offset.x)); } // the cropped icons
    const p = parts.get(name) ?? parts.set(name, { look: name, uv: !!(L.texture || L.bump), paints: [] }).get(name); p.paints.push({ pos: a.position.array, nor: a.normal.array, uv, paint });
  }
  const rank = l => (ORDER.includes(l) ? ORDER.indexOf(l) : 5.5), list = [...parts.values()].sort((a, b) => rank(a.look) - rank(b.look)), r = pack(list, reorder), hash = createHash('sha1').update(r.glb).digest('hex') + JSON.stringify(list.map(p => p.paints.map(q => q.paint)));
  if (byHash.has(hash)) return byHash.get(hash); byHash.set(hash, key); if (models[key]) throw new Error('twice: ' + key);
  const file = key + '.glb'; mkdirSync(dirname(join(out, file)), { recursive: true }); writeFileSync(join(out, file), r.glb);
  models[key] = { file, bytes: r.glb.length, tris: r.tris, verts: r.verts, box: r.box.map(v => +v.toFixed(4)), ...(shadow ? {} : { noShadow: true }), parts: list.map((p, i) => ({ look: p.look, paints: p.paints.map((q, j) => ({ ...q.paint, verts: r.counts[i][j][0], tris: r.counts[i][j][1] })).filter(q => q.tris) })).filter(p => p.paints.length) };
  stat.dropped += r.dropped; return key;
}
const stat = { dropped: 0 };
for (const d of ['furniture', 'food', 'church']) rmSync(join(out, d), { recursive: true, force: true });

// ---- furniture ----
const objects = {}, slots = (id, fix = {}) => OBJ[id].colors.map((_, i) => fix[i] ?? g.slot(i)), build = (defId, colors, state = {}) => g.furniture({ defId, colors, state });
const DABS = ['#6d8fb0', '#e09a4a', '#8aa58c', '#c9745a', '#e6c34a', '#8a62a8', '#dd8fa8'], TRIM = '#e2b553', GOLD = '#c79a3e';
/** Colours that switch the shape or the picture of an object: [slot, colour, name]. */
const SWITCH = { piller: [[3, TRIM, 'ikonos']], piller_t: [[3, TRIM, 'ikonos']], horosz: [[0, GOLD, 'ort']], mellekoltar: [[1, '#28507a', 'szuzanya'], [1, '#5b3a22', 'erzsebet']] };
/** Old saves may have fewer colours: which slot to use instead. */
const MISSING = { piller: { 3: 1 }, piller_t: { 3: 1 }, viragagyas: { 1: 0 } };
for (const id of [...OBJECTS.map(o => o.id), 'oszlop_t', 'piller_t']) {
  if (id === 'etel') continue; const base = id.replace(/_t$/, ''), at = 'furniture/' + id, o = (objects[id] = { slots: OBJ[base].colors.length });
  if (id === 'agyas') { o.model = add(at, build(id, slots(id), { stage: 0 })); o.steps = [0, 25, 50, 75, 100].map(n => add(`${at}_${n}`, build(id, slots(id), { stage: 1, growth: n }))); }
  else if (id === 'gyertyatarto') { o.steps = Array.from({ length: 13 }, (_, n) => add(`${at}_${7 + n}`, build(id, slots(id), { art: n }))); o.model = o.steps[0]; }
  else if (id === 'postalada') { o.model = add(at, build(id, slots(id), { art: 0 })); o.steps = [o.model, add(at + '_jelzes', build(id, slots(id), { art: 1 }))]; }
  else if (id === 'festoallvany') o.model = add(at, build(id, slots(id), { art: 1 }), { keep: q => !(q.name === 'matt' && DABS.includes(q.color)) }); // the painting itself is Art.Painting
  else { o.model = add(at, build(id, slots(base))); if (SWITCH[id]) o.switches = SWITCH[id].map(([slot, color, name]) => ({ slot, color, model: add(`${at}_${name}`, build(id, slots(base, { [slot]: color }))) })); }
  if (MISSING[id]) o.missing = MISSING[id];
}
// ---- food ----
const foods = {}, MOULD = '#8f9a78', notBad = q => q.color !== MOULD;
for (const r of RECIPES) {
  const steps = []; for (let n = 1; n <= 14; n++) steps.push(add(`food/${r.id}_${n}`, build('etel', [], { food: r.id, portions: n }), { keep: notBad }));
  while (steps.length > 1 && steps.at(-1) === steps.at(-2)) steps.pop();
  const k = new g.Kit(); F.plateFood(k, r.id); foods[r.id] = { steps, plate: add(`food/${r.id}_falat`, k.build()), mould: add(r.shape === 'leves' ? 'food/romlott_leves' : 'food/romlott', build('etel', [], { food: r.id, portions: 4, bad: true }), { keep: q => !notBad(q) }) };
}
// ---- churches ----
const churches = {}; for (const id of ['templom_kat', 'templom_ort']) { const s = churchShell(id); churches[id] = { outer: add(`church/${id}_kulso`, s.outer), inner: add(`church/${id}_belso`, s.inner, { shadow: false }), floor: add(`church/${id}_padlo`, s.floor, { shadow: false }) }; }

// ---- floors, walls, roofs ----
const surfaces = {}, all = { floors: MAT.FLOORS, walls: MAT.WALLS, roofs: MAT.ROOFS };
for (const l of Object.values(all)) for (const s of l) { const f = MAT.surfaceMaterial(s.id, '#ffffff', true), w = MAT.surfaceMaterial(s.id, '#ffffff', false); surfaces[s.id] = { texture: 'surface/' + s.id, floorRough: f.roughness, wallRough: w.roughness }; }
for (const s of MAT.ROOFS) { const m = MAT.roofMaterial(s.id, '#ffffff'); Object.assign(surfaces[s.id], { roofRough: m.roughness, roofMetal: m.metalness }); }
const textures = {}; for (const t of TEXTURES) { const f = t.name + '.png', p = join(assets, 'Textures', f); if (!existsSync(p)) { console.log('missing texture', f); continue; } const b = readFileSync(p); textures[t.name] = { file: f, w: b.readUInt32BE(16), h: b.readUInt32BE(20), ...(t.tint ? { tint: true } : {}), ...(t.srgb ? { srgb: true } : {}), ...(t.repeat ? { repeat: true } : {}), ...(t.height ? { height: true, normal: t.name + '_normal.png' } : {}), ...(t.metres ? { metres: t.metres } : {}) }; }
for (const l of [...Object.values(looks), ...Object.values(surfaces)]) for (const t of [l.texture, l.bump]) if (t && !textures[t]) console.log('no picture for', t);

const line = o => '{\n' + Object.entries(o).map(([k, v]) => JSON.stringify(k) + ':' + JSON.stringify(v)).join(',\n') + '\n}';
const json = '{\n' + Object.entries({ looks, surfaces, textures, objects, foods, churches, models }).map(([k, v]) => `"${k}":${line(v)}`).join(',\n') + ',\n' + Object.entries(all).map(([k, v]) => `"${k}":${JSON.stringify(v)}`).join(',\n') + '\n}\n';
writeFileSync(join(out, 'art.json'), json);
const M = Object.values(models), sum = f => M.reduce((n, m) => n + f(m), 0);
console.log(`${M.length} files, ${(sum(m => m.bytes) / 1048576).toFixed(1)} MB, ${sum(m => m.tris)} triangles (${stat.dropped} of zero size left out), ${sum(m => m.verts)} vertices, ${sum(m => m.parts.length)} nodes, ${sum(m => m.parts.reduce((n, p) => n + p.paints.length, 0))} paints; art.json ${(json.length / 1024).toFixed(0)} KB, ${Object.keys(looks).length} looks`);
for (const d of ['furniture', 'food', 'church']) { const q = M.filter(m => m.file.startsWith(d)); console.log(d, q.length, 'files', (q.reduce((n, m) => n + m.bytes, 0) / 1048576).toFixed(2), 'MB', q.reduce((n, m) => n + m.tris, 0), 'triangles'); }
await g.close(); process.exit(0);
