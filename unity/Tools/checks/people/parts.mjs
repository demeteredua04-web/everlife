// Numbers of the original for shape, regions, fingers and clothes. Run in the browser game's folder: node <this> <output file>
import '../motion/env.mjs'; import { open } from '../ts.mjs'; import { people, writer } from './lib.mjs';
const ts = await open(), D = await ts.load('/src/render/people/data.ts'); await D.loadPeople(); const { arr, META } = D;
const S = await ts.load('/src/render/people/shape.ts'), R = await ts.load('/src/render/people/regions.ts'), F = await ts.load('/src/render/people/fingers.ts'), C = await ts.load('/src/render/people/clothes.ts'), L = await ts.load('/src/data/looks.ts');
const w = writer(process.argv[2]), P = await people(ts); w.s('people', JSON.stringify(P.map(p => ({ ...p, a: p.a }))));
for (const r of R.REGIONS) w.f('region/' + r.id, R.regionWeights(r.id)); w.s('regionOf', Array.from({ length: 13380 }, (_, v) => R.regionOf(v)).join());
const rv = arr('b.rv'), idx = arr('b.idx'), pieces = [...Object.values(META.extra), ...Object.values(META.hair ?? {}), ...Object.values(META.garments).flatMap(g => Object.values(g).flat())];
{ const p = P.find(p => p.name === 'alap-female-ifjuFelnott'), s = S.shape(p.a, p.stage, 0); F.fingers(s, 'L'); F.fingers(s, 'R'); } // the original keeps the fingers of the first body it sees
P.forEach((p, n) => {
  const rec = S.recipe(p.a, p.stage, p.preg), s = S.shape(p.a, p.stage, p.preg), k = p.name + '/', rk = rec instanceof Map ? [...rec] : Object.entries(rec);
  w.s(k + 'recipe', rk.map(x => x[0]).join()); w.d(k + 'recipeW', rk.map(x => x[1])); w.f(k + 'P', s.P); w.d(k + 'J', [...Object.keys(META.joints), 'hips'].flatMap(j => s.J[j])); w.d(k + 'size', [s.height, s.ground, s.head, s.unit]);
  w.f(k + 'N', S.expand(S.normals(s.P, idx, rv), rv)); for (const side of ['L', 'R']) for (let f = 0; f < 4; f++) { const q = F.ringAt(s, side, f); w.d(k + 'ring' + side + f, q ? [...q.c, ...q.d, q.r] : []); w.i(k + 'near' + side + f, q ? q.near : []); }
  const e = S.expression([['x_smile', 0.8], ['x_slit', 0.3], ['x_part', 0.12]], s.head / 0.235); w.f(k + 'expr', e); const q = pieces[n % pieces.length]; w.f(k + 'eye', S.fit(META.extra.szem, s.P)); w.f(k + 'fog', S.fitDelta(META.extra.fog, e));
  if (n % 14 === 3) for (const q of pieces) w.f(k + 'fit/' + q.k, S.fit(q, s.P)); else w.f(k + 'fit/' + q.k, S.fit(q, s.P));
});
for (const q of pieces) w.h('nearWear/' + q.k, C.nearWear(q)); w.h('nearTight', C.nearTight());
const n6 = v => (v ?? 0).toFixed(6), slot = id => L.CLOTH[id]?.slot ?? '';
const show = o => ['wears', 'tights', 'trims'].map(g => g + ':' + o[g].map(x => [x.id, x.ref?.k ?? '', x.colors.join('+'), n6(x.rank), n6(x.puff), x.tex ?? '', x.pat ?? '', n6(x.sheer), x.order ?? '', +!!x.shoe, +!!x.trim, x.sew ? [x.sew.fab, n6(x.sew.ease), n6(x.sew.puffer), n6(x.sew.wrinkle), x.sew.cut.band ?? ''].join('/') : ''].join('|')).join(';')).join('\n') + '\nskirts:' + o.skirts.map(x => [x.id, x.colors.join('+'), n6(x.rank), x.pat ?? ''].join('|')).join(';') + '\nextras:' + o.extras.map(x => [x.id, x.colors.join('+'), x.pat ?? '', x.kinds.join('+')].join('|')).join(';');
const base = { female: P.find(p => p.name === 'alap-female-felnott').a, male: P.find(p => p.name === 'alap-male-felnott').a }, cases = [], fines = new Set(), masks = new Set();
for (const f of ['female', 'male']) {
  const one = c => ({ id: c.id, colors: c.colors }), alone = L.CLOTHES.map(c => ({ items: [one(c)] })), by = s => L.CLOTHES.filter(c => c.slot === s), full = []; const T = by('felso'), B = by('also'), E = by('egybe'), K = by('kabat'), Z = by('cipo'), O = by('zokni');
  for (let i = 0; i < Math.max(T.length, B.length, K.length, Z.length) * 2; i++) { const x = l => one(l[(i * 7 + 3) % l.length]); full.push({ items: [...(i % 3 ? [x(T), one(B[(i * 5) % B.length])] : [x(E)]), ...(i % 2 ? [x(K)] : []), one(Z[i % Z.length]), one(O[i % O.length])].map((q, j) => (j === 0 && i % 4 === 0 ? { ...q, pat: 'mintas' } : q)) }); }
  for (const st of ['felnott', 'kamasz']) for (const o of [{ items: [] }, ...alone, ...full]) cases.push({ body: f, stage: st, o });
}
P.forEach(p => { for (const k in p.a.outfits) cases.push({ body: p.a.baseBody, stage: p.stage, o: p.a.outfits[k], who: p.name }); }); w.s('cases', JSON.stringify(cases));
cases.forEach((c, i) => {
  const f = c.body === 'female', d = C.dress(c.who ? P.find(p => p.name === c.who).a : base[c.body], c.o, c.stage, slot, '#d9a98a'), layers = [...d.wears, ...d.tights], k = `case${i}/`; w.s(k + 'dress', show(d));
  layers.forEach((x, j) => { w.h(k + j + '/cover', C.coverOf(x, f)); w.h(k + j + '/inside', C.inside(x, f)); const m = C.maskFor(x, layers, f); w.h(k + j + '/hide', m.hide); w.h(k + j + '/tuck', m.tuck); w.h(k + j + '/inner', m.inner); });
  for (const x of [...d.tights, ...d.trims]) { const id = x.id + '|' + f; if (fines.has(id)) continue; fines.add(id); const q = C.fineTight(x, f); w.i(k + 'fine/' + x.id, [q.n0, q.n]); w.h(k + 'fine/' + x.id + '/idx', q.idx); w.h(k + 'fine/' + x.id + '/pos', q.pos); w.h(k + 'fine/' + x.id + '/uv', q.uv); w.h(k + 'fine/' + x.id + '/pa', q.pa); w.h(k + 'fine/' + x.id + '/pb', q.pb); w.h(k + 'fine/' + x.id + '/si', q.si); w.h(k + 'fine/' + x.id + '/sw', q.sw); w.h(k + 'fine/' + x.id + '/near', q.near); w.f(k + 'fine/' + x.id + '/cut', q.cut); }
});
console.log(w.done() + ' records, ' + P.length + ' people, ' + cases.length + ' outfits, ' + fines.size + ' tight pieces'); await ts.close();
