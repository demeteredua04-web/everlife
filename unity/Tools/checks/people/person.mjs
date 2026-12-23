// Complete people and held props as the original builds them. Run in the browser game's folder: node <this> <output file> <part>/<parts>
// Everything at once would be 1.5 GB, so run-person.sh asks for one part at a time.
// Every array is stored once (many people share them); a record "case/part/name" holds the name of the stored array.
import '../motion/env.mjs'; import { createHash } from 'node:crypto'; import { open } from '../ts.mjs'; import { people, writer } from './lib.mjs';
const names = new Map(), set0 = Map.prototype.set; Map.prototype.set = function (k, v) { if (v?.isMaterial && typeof k === 'string') set0.call(names, v, k); return set0.call(this, k, v); };
const ts = await open(), D = await ts.load('/src/render/people/data.ts'); await D.loadPeople(); const { META } = D;
const L = await ts.load('/src/data/looks.ts'), T = await ts.load('/src/core/types.ts'), H = await ts.load('/src/render/character.ts'), F = await ts.load('/src/render/people/fingers.ts'), S = await ts.load('/src/render/people/shape.ts'), W = await ts.load('/src/data/wardrobe.ts'), V = await ts.load('/src/render/people/vestment.ts'), RC = await ts.load('/src/data/recipes.ts');
const w = writer(process.argv[2]), P = await people(ts), clone = o => JSON.parse(JSON.stringify(o)), by = n => P.find(p => p.name === n);
{ const s = S.shape({ baseBody: 'female', presets: {}, morphs: {}, skin: { wrinkles: 0 }, height: 1 }, 'felnott', 0); F.fingers(s, 'L'); F.fingers(s, 'R'); } // the original keeps the fingers of the first body it sees; Warm in Person.cs asks this same plain adult first
const PAT = ['sima', 'pottyos', 'csikos', 'hajszal', 'kockas', 'skot', 'viragos', 'aprovirag', 'cseresznye', 'csillagos', 'oldalcsik', 'halszalka'];
/** The C# name of a material, from the key under which the original caches it ("?" = not cached by a key). */
const nameOf = m => {
  const k = names.get(m); if (k === undefined) return '?'; const q = k.split('|');
  if (q.length === 5 && /^(true|false)$/.test(q[2])) return ['festett', q[0] || '-', q[1], q[2] === 'true' ? 1 : 0, q[3], q[4] === 'true' ? 1 : 0].join('|');
  if (q.length === 6) return ['szovet', q[0], PAT[q[1]], q[2], (q[3] === 'true' ? 't' : '') + (q[4] === 'true' ? 'r' : '') || '-', (+(q[5] || 0.35)).toFixed(2)].join('|');
  if (k === 'fog') return k; if (META.extra['szemuveg_' + k.slice(2)] && k.startsWith('sz')) return 'szemuveg|' + META.extra['szemuveg_' + k.slice(2)].tex; if (/^szem#/.test(k)) return 'szem|' + k.slice(4); if (/^#\w{6}$/.test(k)) return 'pilla|' + k;
  const t = /^(#\w{6})([a-z]+)(-\d+)$/.exec(k); if (t) return 'trim|' + t.slice(1).join('|'); return '=' + k;
};
const store = new Set(), ids = new WeakMap(); const put = (key, a) => { let id = ids.get(a); if (!id) { id = 'x/' + createHash('sha1').update(new Uint8Array(a.buffer, a.byteOffset, a.byteLength)).digest('hex').slice(0, 20) + a.constructor.name[0]; ids.set(a, id); } if (!store.has(id)) { store.add(id); (a instanceof Float32Array ? w.f : w.i)(id, a); } w.s(key, id); };
const ATTR = { position: 'P', normal: 'N', uv: 'UV', skinIndex: 'si', skinWeight: 'sw' };
const mesh = (k, g) => { const l = []; for (const n in g.attributes) { const a = g.attributes[n], q = ATTR[n] ?? n; l.push(q); let v = a.array; if (n === 'skinWeight' && a.normalized) { v = Float32Array.from(a.array, x => x / 255); } put(k + q, v); } if (g.index) { l.push('I'); put(k + 'I', g.index.array); } (g.morphAttributes.position ?? []).forEach((m, i) => { l.push('m' + i); put(k + 'm' + i, m.array); }); w.s(k + 'has', l.sort().join()); };
// ---- the list of cases ----
const cases = [], one = c => ({ id: c.id, colors: c.colors }), add = (name, a, stage, items, more = {}) => { const q = clone(a); if (items) q.outfits = { hetkoznapi: { items } }; cases.push({ name, a: q, stage, outfit: items ? 'hetkoznapi' : more.outfit, preg: !!more.preg, tex: more.tex ?? 1024 }); };
P.forEach((p, n) => { const k = Object.keys(p.a.outfits); for (const i of new Set([0, n % k.length, (n * 3 + 1) % k.length])) add(p.name + '-' + k[i], p.a, p.stage, null, { outfit: k[i], preg: p.preg > 0, tex: n % 5 === 0 ? 2048 : 1024 }); });
const slots = s => L.CLOTHES.filter(c => c.slot === s), Tp = slots('felso'), B = slots('also'), E = slots('egybe'), K = slots('kabat'), Z = slots('cipo'), O = slots('zokni'), base = { female: by('alap-female-felnott').a, male: by('alap-male-felnott').a }, kid = { female: by('alap-female-kisiskolas').a, male: by('alap-male-kisiskolas').a };
for (const b of ['female', 'male']) {
  add(b + '-semmi', base[b], 'felnott', []); add(b + '-semmi-gyerek', kid[b], 'kisiskolas', []);
  for (const c of L.CLOTHES) add(b + '-' + c.id, base[b], 'felnott', [one(c)]);
  L.CLOTHES.forEach((c, i) => { if (c.slot !== 'fej' && c.slot !== 'zokni') { const pats = PAT.slice(1); add(b + '-minta-' + c.id, base[b], ['felnott', 'kamasz', 'idos'][i % 3], [{ ...one(c), pat: i % 2 ? 'mintas' : pats[i % pats.length] }]); } });
  for (let i = 0; i < Math.max(Tp.length, B.length, K.length, Z.length); i++) { const x = l => one(l[(i * 7 + 3) % l.length]); add(b + '-tobb' + i, base[b], i % 4 === 3 ? 'kamasz' : 'felnott', [...(i % 3 ? [x(Tp), one(B[(i * 5) % B.length])] : [x(E)]), ...(i % 2 ? [x(K)] : []), one(Z[i % Z.length]), one(O[i % O.length])]); }
  const own = Object.values(base[b].outfits)[0].items;
  for (const [id] of L.BEARDS) for (const v of [undefined, Object.keys(V.VESTMENTS)[1]]) { const a = clone(base[b]); a.facialHair.style = id; if (v) a.vest = v; add(`${b}-szakall-${id}${v ? '-ruhan' : ''}`, a, 'felnott', own); }
  for (const v of Object.keys(V.VESTMENTS)) { const a = clone(base[b]); a.vest = v; a.facialHair.style = 'nincs'; add(`${b}-papi-${v}`, a, 'felnott', own); } { const a = clone(base[b]); a.stole = '#7a1f2b'; add(b + '-stola', a, 'felnott', own); }
  L.JEWELS.forEach(([id], i) => { const a = clone(base[b]); a.jewel = { style: id, color: i % 2 ? '#d9b45a' : '#c9ccd0', ear: L.EARS[i % L.EARS.length][0], wrist: L.WRISTS[i % L.WRISTS.length][0], ring: L.RINGS[i % L.RINGS.length][0] }; add(`${b}-ekszer-${id}`, a, i % 2 ? 'felnott' : 'idos', own); });
  for (const [id] of L.GLASSES) { const a = clone(base[b]); a.glasses.style = id; add(`${b}-szemuveg-${id}`, a, 'kamasz', own); } for (const pr of L.PART.brows.presets) { const a = clone(base[b]); a.presets.brows = pr.id; a.morphs.browThick = 0.4; a.morphs.browArch = -0.7; a.morphs.browLen = 0.9; add(`${b}-szemoldok-${pr.id}`, a, 'ifjuFelnott', own); }
}
if (process.argv[3] === 'cases') { w.s('cases', JSON.stringify(cases)); w.s('base', JSON.stringify(base)); w.done(); console.log(cases.length + ' people listed'); process.exit(0); } // for the clothing test alone
const [part, parts] = (process.argv[3] ?? '0/1').split('/').map(Number), all = cases.length, mine = cases.slice(Math.floor(part * all / parts), Math.floor((part + 1) * all / parts)); w.s('cases', JSON.stringify(mine)); w.s('base', JSON.stringify(base)); let tris = 0;
for (const c of mine) {
  const h = new H.HumanCharacter(c.tex); h.setAppearance(clone(c.a), c.stage, c.outfit, c.preg); const l = h.grp.children.filter(m => m.isSkinnedMesh), k = c.name + '/';
  w.d(k + 'size', [h.height, h.scale, h.ab, h.girth.front, h.girth.back, h.girth.sh, h.girth.my, h.girth.mz, h.legY]); w.s(k + 'parts', l.map(m => nameOf(m.material) + (m.castShadow ? '+' : '-') + (m.userData.fine ? 'f' : '')).join('\n'));
  l.forEach((m, i) => { mesh(k + i + '/', m.geometry); tris += (m.geometry.index ? m.geometry.index.count : m.geometry.attributes.position.count) / 3; });
}
// ---- held things ----
const props = []; if (part === 0) { const h = new H.HumanCharacter(1024); h.setAppearance(clone(base.male), 'felnott', 'hetkoznapi', false); const src = (await import('node:fs')).readFileSync('src/core/types.ts', 'utf8'), poses = /type Pose = ([^;]+);/.exec(src)[1].split('|').map(x => x.trim().slice(1, -1)); if (poses.length < 40) throw new Error('poses');
  const show = (pose, table, pot, food) => { h.setProp('', false); h.setProp(pose, table, pot, food); const k = `prop${props.length}/`, holder = o => Object.entries(h.holders).find(([, g]) => g === o)[0]; props.push({ pose, table, pot, food, n: h.propList.length }); h.propList.forEach((g, i) => { const l = []; const hold = g.parent; hold.updateMatrixWorld(true); const inv = hold.matrixWorld.clone().invert(); g.traverse(m => { if (m.isMesh) { const q = m.geometry.clone().applyMatrix4(inv.clone().multiply(m.matrixWorld)); mesh(k + i + '/' + l.length + '/', q); l.push(names.get(m.material).replace(/^(\w+?)(#.*)$/, '$1|$2')); } }); w.s(k + i, holder(hold) + '\n' + l.join('\n')); }); };
  for (const p of poses) { show(p, false, false, ''); show(p, true, true, ''); } for (const r of RC.RECIPES) show('eszik', r.id.length % 2 === 0, false, r.id); show('eszik', true, false, 'nincsilyen'); } w.s('props', JSON.stringify(props));
console.log(`original, part ${part + 1} of ${parts}: ${w.done()} records, ${mine.length} of ${all} people, ${props.length} held things, mean triangles ${Math.round(tris / mine.length)}`); await ts.close();
