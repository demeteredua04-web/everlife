// Results of the original for sewn clothes, trims, headwear and vestments.
// Run in the browser game's folder: node <this> <output folder> [index of the test person | "list" | "cut"]
import '../motion/env.mjs'; import { open } from '../ts.mjs'; import { writer } from '../people/lib.mjs'; import { mkdirSync } from 'node:fs'; import { join } from 'node:path';
const out = process.argv[2], what = process.argv[3] ?? 'list'; mkdirSync(out, { recursive: true });
const m = (o, h = 1) => ({ morphs: o, height: h });
/** body, life stage, pregnancy, sliders */
const PEOPLE = [
  ['female', 'ifjuFelnott', 0, m({})], ['male', 'ifjuFelnott', 0, m({})], ['female', 'felnott', 0, m({ fat: 1, belly: 1, chest: 1, hips: 1, butt: 1 }, 0.95)], ['male', 'felnott', 0, m({ fat: 1, belly: 1, waist: 1 }, 1.05)],
  ['female', 'felnott', 0, m({ fat: -1, chest: -1, hips: -1, shoulders: -1, legs: -1 }, 1.06)], ['male', 'ifjuFelnott', 0, m({ muscle: 1, shoulders: 1, arms: 1, neckW: 1, fat: -0.5 }, 1.08)], ['female', 'ifjuFelnott', 0.85, m({})], ['female', 'idos', 0, m({ fat: 0.5 })], ['male', 'idos', 0, m({ belly: 0.6, neckW: -1 })],
  ['female', 'kamasz', 0, m({})], ['male', 'kamasz', 0, m({ fat: 0.6 })], ['female', 'kisiskolas', 0, m({})], ['male', 'kisiskolas', 0, m({ fat: 0.7 })], ['female', 'ovodas', 0, m({})], ['male', 'ovodas', 0, m({})], ['female', 'ujszulott', 0, m({})],
];
if (what === 'list') { console.log(PEOPLE.length); process.exit(0); }
const ts = await open(), D = await ts.load('/src/render/people/data.ts'); await D.loadPeople(); const { arr } = D, THREE = await import(new URL('file:///' + join(process.cwd(), 'node_modules/three/build/three.module.js').replaceAll('\\', '/')));
const { shape, normals, expand } = await ts.load('/src/render/people/shape.ts'), S = await ts.load('/src/render/people/sewn.ts'), T = await ts.load('/src/render/people/trims.ts'), V = await ts.load('/src/render/people/vestment.ts'), H = await ts.load('/src/render/people/hair.ts'), C = await ts.load('/src/render/people/clothes.ts');
const W = await ts.load('/src/data/wardrobe.ts'), L = await ts.load('/src/data/looks.ts'), { defaultAppearance } = await ts.load('/src/sim/create.ts'), { rng } = await ts.load('/src/core/util.ts');
const lin = h => { const c = new THREE.Color(h); return [c.r, c.g, c.b]; }, si = arr('si');

/** Every sewn piece, with the collar and hood pieces dress() makes from the first one. */
const pieces = f => {
  const l = []; for (const [id, sew] of [...Object.entries(W.SEWING), ...Object.entries(W.UNDER).map(([k, p]) => ['u_' + k, { parts: [p] }])]) {
    sew.parts.forEach((p, i) => { if (!W.isSkirt(p)) l.push({ id: id + '#' + i, p, own: id }); }); const b = sew.parts[0];
    for (const e of sew.extra ?? []) if (e === 'kihajto' || e === 'kapucni') l.push({ id: id + '#' + e, own: id, trim: true, p: { ...b, cut: { neck: b.cut.neck, open: b.cut.open, openTop: b.cut.openTop, openLow: b.cut.openLow, band: e }, fab: id === 'baranygalleros' ? 'barany' : b.fab, ease: (b.ease ?? 0.004) + (e === 'kapucni' ? 0.016 : 0.0045), puffer: 0, rib: 0, cuff: 0, wrinkle: e === 'kapucni' ? 0.004 : 0, rank: b.rank + 0.3 } });
  }
  return l.map(x => ({ ...x, F: null, f, get fine() { return this.F ??= C.fineTight({ id: x.id, cut: S.cutFn(x.p.cut), sew: x.p }, f); } }));
};

if (what === 'cut') {
  // cutting lines: random points for every garment and for made-up combinations of all options; and the refined meshes
  const w = writer(join(out, 'cut.bin')), r = rng(5), cuts = pieces(true).map(p => p.p.cut), P = []; for (let i = 0; i < 3000; i++) P.push((r() - 0.5) * 9, r() * 16.6 - 8.3, (r() - 0.5) * 4); const one = (o, k) => { if (r() < k) return +o.toFixed(3); };
  for (const neck of [undefined, 'garbo', 'magasnyak', 'kerek', 'bo', 'hajo', 'v', 'negyzet', 'pant', 'szelespant', 'valltalan', 'nyakpant']) for (const band of [undefined, 'gallér', 'kihajto', 'kapucni']) cuts.push({ neck, band, hem: one(r() * 3 - 1, 0.5), top: one(5 + r(), 0.3), curve: one(r(), 0.4), sleeve: one(r() * 2, 0.6), side: one(1.2 + r(), 0.5), open: one(r() * 0.5, 0.5), openTop: one(r() * 0.5, 0.5), openLow: one(r() * 0.5, 0.5), leg: one(-r() * 7, 0.3), legSide: one(r(), 0.5) });
  for (const shoe of ['mokaszin', 'hegyes', 'szandal', 'papucs', 'belelt', 'pantos']) cuts.push({ shoe });
  w.d('points', P); w.s('cuts', JSON.stringify(cuts)); cuts.forEach((c, i) => { const f = S.cutFn(c), v = []; for (let k = 0; k < P.length; k += 3) v.push(f(P[k], P[k + 1], P[k + 2])); w.d('cut/' + i, v); }); { const v = []; for (let k = 0; k < P.length; k += 3) v.push(...S.armAt(P[k], P[k + 1], P[k + 2])); w.d('arm', v); } w.done();
  { // the refined meshes come from the base body, which both sexes share
    const w = writer(join(out, 'fine.bin')), l = pieces(true); w.s('ids', l.map(x => x.id).join()); w.s('parts', JSON.stringify(l.map(x => x.p))); w.s('own', l.map(x => x.own).join()); for (const x of l) { const F = x.fine, k = x.id + '/'; w.i(k + 'n', [F.n0, F.n]); w.i(k + 'pa', F.pa); w.i(k + 'pb', F.pb); w.i(k + 'idx', F.idx); w.f(k + 'cut', F.cut); w.f(k + 'pos', F.pos); w.f(k + 'uv', F.uv); w.i(k + 'si', F.si); w.i(k + 'sw', F.sw); } console.log(l.length + ' sewn pieces, ' + w.done() + ' records'); }
  await ts.close(); process.exit(0);
}

const [body, stage, preg, look] = PEOPLE[+what], f = body === 'female', a = { ...defaultAppearance(body), ...look }, Q = shape(a, stage, preg), B = S.sections(Q, si), U = Q.height / 1.72, J = Q.J, w = writer(join(out, 'person.bin'));
w.s('info', JSON.stringify({ body, stage, preg, ...look })); w.f('P', Q.P); w.s('Jn', Object.keys(J).join()); w.d('J', Object.values(J).flat()); w.d('size', [Q.height, Q.ground, Q.head, Q.unit]); w.f('B/cz', B.cz); w.f('B/R', B.R); w.f('B/L', B.L); w.d('B/s', [B.y0, B.dy]);
const mesh = (k, g) => { const A = g.attributes; w.f(k + '/P', A.position.array); if (A.normal) w.f(k + '/N', A.normal.array); if (A.uv) w.f(k + '/UV', A.uv.array); if (g.index) w.i(k + '/I', g.index.array); for (const n of ['aTint', 'aTwo', 'aCut', 'aF', 'aRib', 'skinIndex', 'skinWeight']) if (A[n]) { const x = A[n], o = new Float32Array(x.array.length); for (let i = 0; i < o.length; i++) o[i] = x.normalized ? x.array[i] / 255 : x.array[i]; w.f(k + '/' + n, o); } };
const count = {}, did = k => (count[k] = (count[k] ?? 0) + 1), c0 = lin('#c9745a'), c1 = lin('#2f6f7e'), c2 = lin('#e6c34a');

// body, as the trims see it
const rv = arr('b.rv'), body0 = new THREE.BufferGeometry(); { const s4 = new Uint8Array(rv.length * 4), w4 = new Uint8Array(rv.length * 4), sw = arr('sw'); rv.forEach((v, i) => { for (let k = 0; k < 4; k++) { s4[i * 4 + k] = si[v * 4 + k]; w4[i * 4 + k] = sw[v * 4 + k]; } }); body0.setAttribute('position', new THREE.BufferAttribute(expand(Q.P, rv), 3)); body0.setAttribute('skinIndex', new THREE.BufferAttribute(s4, 4)); body0.setAttribute('skinWeight', new THREE.BufferAttribute(w4, 4, true)); body0.setIndex(new THREE.BufferAttribute(arr('b.idx'), 1)); } mesh('body', body0);

// sewn pieces
const own = {}, tr = arr('t.rv'), n0 = normals(Q.P, arr('t.idx'), tr), ids = [];
for (const x of pieces(f)) {
  const F = x.fine, p = new Float32Array(F.n * 3), n = new Float32Array(F.n * 3); p.set(expand(Q.P, tr)); n.set(expand(n0, tr)); for (let q = 0; q < F.pa.length; q++) { const a = F.pa[q] * 3, b = F.pb[q] * 3, o = (F.n0 + q) * 3; for (let d = 0; d < 3; d++) { p[o + d] = (p[a + d] + p[b + d]) / 2; n[o + d] = (n[a + d] + n[b + d]) / 2; } }
  const r = S.sew(x.p, F, p, n, Q, B), k = 'sew/' + x.id, sn = S.smoothNormals(F, p, F.idx); ids.push(x.id); w.f(k + '/P', p); w.f(k + '/N', sn); w.f(k + '/aF', r.aF); w.f(k + '/aRib', r.rib); if (r.alt) w.f(k + '/alt', r.alt);
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(p, 3)); g.setAttribute('normal', new THREE.BufferAttribute(sn, 3)); g.setAttribute('aF', new THREE.BufferAttribute(r.aF, 4)); g.setAttribute('uv', new THREE.BufferAttribute(F.uv, 2)); g.setAttribute('skinIndex', new THREE.BufferAttribute(F.si, 4)); g.setAttribute('skinWeight', new THREE.BufferAttribute(F.sw, 4, true)); g.setIndex(new THREE.BufferAttribute(F.idx, 1)); (own[x.own] ??= []).push(g); if (x.trim) own[x.own].trim = true;
  if (r.alt) { const h = g.clone(); S.unseam(h, r.alt); mesh('unseam/' + x.id, h); did('unseam'); } did('sew');
}
w.s('sew', ids.join());

// skirts: all in the wardrobe and made-up ones
const skirts = Object.entries(W.SEWING).flatMap(([id, s]) => s.parts.map((p, i) => [id + '#' + i, p, id])).filter(x => W.isSkirt(x[1])), sk = (id, o) => skirts.push(['x' + id, { kind: 'szoknya', fab: 'pamut', top: 1, hem: 0.4, flare: 0.1, ...o }]);
sk(1, { folds: 23, depth: 0.01, sharp: true }); sk(2, { tiers: 4 }); sk(3, { slit: 0.6, tight: 1, open: 0.2 }); sk(4, { folds: 9, open: 0.4, ease: 0 }); sk(5, { mermaid: 0.2, folds: 5, tiers: 2 }); sk(6, { top: 1.1, hem: 0.02, flare: 0.3, folds: 30 }); sk(7, { tight: 1, folds: 12, sharp: true, depth: 0.02 });
w.s('skirts', JSON.stringify(skirts.map(x => [x[0], x[1]]))); for (const [id, p, o] of skirts) { const g = S.skirt(p, Q, B, c0, c1, c2); mesh('skirt/' + id, g); if (o) (own[o] ??= []).push(g); did('skirt'); }

// belts, soles
const belts = [[J.spine[1] + 0.03 * U, 0.024, 0.0035, 1, 0], [J.spine[1], 0.05, 0.01, 0, 1], [J.chest[1], 0.034, 0.004, 1, 1], [J.hips[1], 0.03, 0.002, 0, 0]]; w.d('belts', belts.flat()); belts.forEach(([y, h, off, mt, geo], i) => { S.belt(Q, B, y, h, off, c0, mt ? c2 : null, geo ? a => 0.16 + 0.02 * Math.sin(a * 3) : undefined).forEach((g, j) => mesh(`belt/${i}/${j}`, g)); did('belt'); });
const soles = [...Object.values(W.SEWING).filter(s => s.parts[0].cut?.shoe).map(s => [s.parts[0].sole ?? 0.01, +(s.parts[0].cut.shoe === 'hegyes')]), [0.01, 0], [0.03, 1]]; w.d('soles', soles.flat()); soles.forEach(([h, p], i) => { mesh('sole/' + i, S.sole(Q, si, h, !!p, c0)); did('sole'); });

// small parts: as each garment has them, and every kind on every slot
const ex = [];
for (const [id, s] of Object.entries(W.SEWING)) { const kinds = [...(s.extra ?? [])], slot = L.CLOTH[id].slot; if (slot === 'also' && s.parts.some(W.isSkirt) && !kinds.includes('ov')) kinds.push('derekpant'); if (kinds.length) ex.push({ id, own: id, kinds, colors: L.CLOTH[id].colors, slot, open: s.parts[0].cut?.open ?? 0, hem: s.parts[0].cut?.hem ?? 1 }); }
for (const [slot, own] of [['felso', 'noi_ing'], ['egybe', 'ingruha'], ['also', 'chino'], ['kabat', 'ballonkabat']]) for (const kind of ['ov', 'gombok', 'cipzar', 'gallér', 'masni', 'derekpant', 'megkoto', 'zsinor', 'zsebek', 'nyakmasni', 'nyakkendo', 'csokor']) for (const [open, hem] of [[0, 0.2], [0.3, -0.5]]) ex.push({ id: 'proba', own, kinds: [kind], colors: open ? ['#a5382e'] : ['#a5382e', '#5b6144'], slot, open, hem });
w.s('extras', JSON.stringify(ex)); ex.forEach((e, i) => { const geos = [body0, ...own[e.own]], l = T.extras(e.kinds, e.colors, e.id, geos, Q, B, e.slot, e.open, e.hem); w.s(`extra/${i}/list`, JSON.stringify(l.map(p => [p.c, p.kind, p.cloth ?? '']))); l.forEach((p, j) => mesh(`extra/${i}/${j}`, p.g)); did('extras'); });

if (stage !== 'ujszulott') {
  const HM = new H.HeadMap(Q), probe = []; for (let i = 0; i < 40; i++) for (let j = 0; j < 40; j++) probe.push(...HM.at(i * 0.07, j * 0.17, 0.01)); for (let j = 0; j < 60; j++) probe.push(HM.hairline(j * 0.11), HM.dist([J.neck[0] + Math.sin(j) * 0.2, J.neck[1] + (j - 30) * 0.008, J.neck[2] + Math.cos(j) * 0.2]).d); w.d('head', [...HM.c, HM.k, HM.top]); w.d('probe', probe);
  // headwear over nothing, a jumper, a coat with its hood, a dress
  const worn = { semmi: [], bo_pulover: own.bo_pulover, sidzseki: own.sidzseki, hosszu_kabat: own.hosszu_kabat, ingruha: own.ingruha }; w.s('wornOf', Object.keys(worn).join());
  const hats = [...T.HEADWEAR]; w.s('hats', hats.join()); w.s('flathair', [...T.FLATHAIR].join()); for (const id of hats) for (const k in worn) { const l = T.headwear(id, Q, HM, [body0, ...worn[k]], c0, c1); w.s(`hat/${id}/${k}/list`, JSON.stringify(l.map(h => [h.fab, +!!h.rib]))); l.forEach((h, j) => mesh(`hat/${id}/${k}/${j}`, h.g)); did('headwear'); }
  mesh('hairbow', T.hairBow(Q, HM)); did('hairbow'); const hair = H.buildHair(a, Q, 0.68, HM); w.f('hair', hair.attributes.position.array); for (const id of [...hats, 'fejkendo,kotott_sapka']) { const g = new THREE.BufferGeometry(); g.setAttribute('position', hair.attributes.position.clone()); T.flatten(g, HM, Q, id.split(',')); w.f('flat/' + id, g.attributes.position.array); did('flatten'); }
  // vestments over every priest's garment, over an ordinary one and over nothing
  const vs = Object.keys(V.VESTMENTS); w.s('vests', vs.join()); w.s('vestDef', JSON.stringify(V.VESTMENTS)); for (const id of vs) for (const k of ['alba', 'sticharion', 'reverenda', 'semmi']) { const l = V.vestment(id, [body0, ...(own[k] ?? [])], Q, HM); l.forEach((q, j) => mesh(`vest/${id}/${k}/${j}`, q.g)); w.i(`vest/${id}/${k}/n`, [l.length]); did('vestment'); }
}
// bows of all sizes, with and without a surface
const bows = [[0, 1.2, 0.1, 0.03, 0.12, 0], [0.03, 1.1, 0.12, 0.034, 5, 1], [0, 1.3, 0.1, 0.017, 1.7, 1], [-0.1, 1, 0, 0.1, 3, 0]]; w.d('bows', bows.flat()); bows.forEach((b, i) => { mesh('bow/' + i, T.torso(T.bow(b[0], b[1], b[2], b[3], b[4], b[5] ? (x, y) => 0.11 + x * 0.3 - y * 0.02 : undefined), Q)); did('bow'); });
w.done(); console.log(JSON.stringify(count)); await ts.close();
