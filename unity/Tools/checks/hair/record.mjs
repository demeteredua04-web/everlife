// Streams hair, moustaches and jewellery made by the original game to standard output; Check.cs reads them and compares.
// Usage (current directory = the browser game): node record.mjs <hair|jewel> <quick|full> [shard] [shards] | check.exe <data.json> <people.bin>
// Each message: uint32 length, JSON header, then the arrays listed in header.a as [name, type, count].
import { open } from '../ts.mjs';
const [what = 'hair', size = 'quick', sh = '0', shs = '1'] = process.argv.slice(2), full = size === 'full', shard = +sh, shards = +shs;
const ts = await open(), D = await ts.load('/src/render/people/data.ts'), { shape, fit, expand, normals } = await ts.load('/src/render/people/shape.ts'), H = await ts.load('/src/render/people/hair.ts'), L = await ts.load('/src/data/looks.ts'), { defaultAppearance } = await ts.load('/src/sim/create.ts'), { rng } = await ts.load('/src/core/util.ts');
await D.loadPeople();
const T = { Float32Array: 'f', Uint32Array: 'u', Uint16Array: 'w', Uint8Array: 'b' };
async function send(h, arrays = {}) {
  h.a = Object.entries(arrays).map(([k, v]) => [k, T[v.constructor.name], v.length]); const j = Buffer.from(JSON.stringify(h)), n = Buffer.alloc(4); n.writeUInt32LE(j.length);
  const all = Buffer.concat([n, j, ...Object.values(arrays).map(v => Buffer.from(v.buffer, v.byteOffset, v.byteLength))]); if (!process.stdout.write(all)) await new Promise(r => process.stdout.once('drain', r));
}
const mesh = g => { const o = {}, q = g.attributes; for (const [k, n] of [['position', 'P'], ['normal', 'N'], ['uv', 'UV'], ['color', 'color'], ['skinIndex', 'si'], ['skinWeight', 'sw']]) if (q[k]) o[n] = q[k].array; if (g.index) o.I = g.index.array; return o; };
const R = rng(99), copy = x => JSON.parse(JSON.stringify(x));

// ---- bodies ----
const stages = ['ovodas', 'kisiskolas', 'kamasz', 'ifjuFelnott', 'felnott', 'idos'], bodies = [];
for (const b of ['female', 'male']) for (const s of stages) bodies.push({ id: `${b}-${s}`, a: defaultAppearance(b), s });
for (const b of ['female', 'male']) for (const [n, m, h] of [['vastag', { fat: 1, faceWidth: 1, jaw: 1, cheekFat: 1, neckW: 1, shoulders: 1 }, 1.06], ['vekony', { fat: -1, faceWidth: -1, forehead: 1, chinLen: 1, neckW: -1, shoulders: -1 }, 0.94]]) { const a = defaultAppearance(b); a.morphs = { ...a.morphs, ...m }; a.height = h; bodies.push({ id: `${b}-${n}`, a, s: 'felnott' }); }
for (const x of bodies) { const S = (x.S = shape(x.a, x.s)); await send({ t: 'shape', id: x.id, J: S.J, height: S.height, ground: S.ground, head: S.head, unit: S.unit }, { P: S.P }); }
const by = Object.fromEntries(bodies.map(x => [x.id, x]));

if (what === 'hair') {
  if (shard === 0) for (const x of bodies) { // the surface of the head
    const M = new H.HeadMap(x.S), pr = []; for (let i = 0; i < 400; i++) { const th = R() * 3, az = (R() - 0.4) * 14, off = R() * 0.02, p = [(R() - 0.5) * 0.5, M.c[1] + (R() - 0.7) * 0.7, M.c[2] + (R() - 0.5) * 0.5], d = M.dist(p); pr.push([th, az, off, M.rad(th, az), M.hairline(az), ...M.at(th, az, off), ...p, d.d, ...d.n]); }
    await send({ t: 'head', shape: x.id, sig: M.sig(), c: M.c, k: M.k, top: M.top, pr });
  }
  const X = D.META.extra, colors = ['#1c1613', '#8f6539', '#ead7ad', '#5c7fb5'];
  if (shard === 0) for (const x of bodies) if (!/ovodas|kisiskolas/.test(x.id)) for (const c of colors) { const Q = fit(X.szakall_bajusz, x.S.P); await send({ t: 'moustache', shape: x.id, color: c }, { Q, ...mesh(H.moustache(x.S, Q, c)) }); }
  const styles = L.HAIRS.map(h => h.id), modes = ['egyszinu', 'melir', 'ombre'], LV = [[0, 0], [-1, -1], [1, 1], [-1, 1], [1, -1]], bangs = L.BANGS.map(b => b[0]), strands = L.STRANDS.map(b => b[0]), cases = []; let n = 0;
  const add = (style, shape, [length, volume], mode, b, s, detail) => cases.push({ shape, detail, hair: { style, color: colors[n % 4], color2: colors[(n + 1 + (n % 3)) % 4], mode, length, volume, bangs: b, bangLen: [0, -1, 1, 0.4][n++ % 4], strands: s, strandLen: [0, 1, -1][n % 3] } });
  for (const st of styles) {
    for (const d of [1, 0.68, 0.35]) add(st, 'female-felnott', [0, 0], 'egyszinu', 'nincs', 'nincs', d);
    // every style on every body, all length/volume corners, both levels of detail; the colour mode goes round
    for (const x of bodies) for (const lv of LV) for (const d of [1, 0.68]) { if (!full && !(lv[0] === 0 || x.id === 'female-felnott')) { n++; continue; } if (!full && (n % 5)) { n++; continue; } add(st, x.id, lv, modes[n % 3], 'nincs', 'nincs', d); }
    // every colour mode on both adults
    for (const b of ['female', 'male']) for (const m of modes) add(st, b + '-felnott', [0.3, 0.2], m, 'nincs', 'nincs', 1);
    // every fringe with every stray lock; body, length and mode go round
    for (const b of bangs) for (const s of strands) { if (!full && (n % 7)) { n++; continue; } add(st, bodies[n % bodies.length].id, LV[n % 5], modes[n % 3], b, s, n % 2 ? 1 : 0.68); }
  }
  for (const st of ['selyem', 'dusgondor', 'afro', 'gondorteto', 'lofarok', 'fonat']) for (const d of [0.15, 0.35]) add(st, 'female-felnott', [0, 0], 'melir', 'fuggony', 'hullamos', d);
  for (let i = shard; i < cases.length; i += shards) { const c = cases[i], a = { ...by[c.shape].a, hair: c.hair }, S = by[c.shape].S, t0 = performance.now(), g = H.buildHair(a, S, c.detail), ms = performance.now() - t0; await send({ t: 'hair', ...c, ms, none: !g }, g ? mesh(g) : {}); }
}
if (what === 'jewel') {
  const W = await ts.load('/src/render/people/jewel.ts'), F = await ts.load('/src/render/people/fingers.ts'), THREE = await ts.load('three'), rv = D.arr('b.rv'), ix = D.arr('b.idx'), si = D.arr('si'), si4 = new Uint8Array(rv.length * 4); for (let i = 0; i < rv.length; i++) for (let k = 0; k < 4; k++) si4[i * 4 + k] = si[rv[i] * 4 + k];
  const mat = m => ({ color: '#' + m.color.getHexString(), rough: m.roughness, metal: m.metalness, coat: m.clearcoat ?? 0, sheen: m.sheen ?? 0, flat: !!m.flatShading, units: m.polygonOffset ? m.polygonOffsetUnits : 0, vc: !!m.vertexColors, two: m.side === 2 });
  for (const x of bodies) {
    const S = x.S, U = S.height / 1.72, nor = normals(S.P, ix, rv), q = S.P.slice(); for (let i = 0; i < q.length; i++) q[i] += nor[i] * 0.012 * U;
    const geo = P => { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(expand(P, rv), 3)); g.setAttribute('skinIndex', new THREE.BufferAttribute(si4, 4)); g.setIndex(new THREE.BufferAttribute(Uint32Array.from(ix), 1)); return g; }, body = geo(S.P), coat = geo(q);
    await send({ t: 'geos', shape: x.id }, { si: si4, I: Uint32Array.from(ix), P0: body.attributes.position.array, P1: coat.attributes.position.array });
    for (const [n, geos] of [[1, [body]], [2, [body, coat]]]) for (const [y0, y1, soft] of [[-0.34, 0.05, 1], [-0.95, 0.05, 4], [-0.5, 0.05, 2], [-0.7, 0.05, 0]]) { const ny = S.J.neck[1], f = W.front(geos, ny + y0 * U, ny + y1 * U, U, soft), pr = []; for (let i = 0; i < 600; i++) { const px = (R() - 0.5) * 0.5 * U, py = ny + (y0 - 0.05 + R() * (y1 - y0 + 0.1)) * U; pr.push([px, py, f(px, py)]); } await send({ t: 'front', shape: x.id, n, y0: ny + y0 * U, y1: ny + y1 * U, U, soft, pr }); }
    const out = async (kind, h, l) => { await send({ t: 'jewels', kind, shape: x.id, ...h, count: l.length }); for (const p of l) await send({ t: 'part', m: mat(p.m), near: p.near ?? null }, mesh(p.g)); };
    const all = []; for (const [s] of L.JEWELS) all.push([s, 'nincs', 'nincs', null]); for (const [e] of L.EARS) all.push(['nincs', e, 'nincs', null]); for (const [w] of L.WRISTS) all.push(['nincs', 'nincs', w, null]); all.push(['nincs', 'nincs', 'nincs', '#6b1f2a'], ['nagykereszt', 'lelogo', 'oraslanc', '#f2efe6']);
    for (const [style, ear, wrist, stole] of all) for (const n of [1, 2]) { const t0 = performance.now(), l = W.jewel(style, '#d9b45a', n === 1 ? [body] : [body, coat], S.J, U, 2, 0, stole ?? undefined, S, { ear, wrist }, si); await out('jewel', { style, ear, wrist, stole, n, U, color: '#d9b45a', ms: performance.now() - t0 }, l); }
    for (const [r] of L.RINGS) { const spots = {}; for (const s of ['L', 'R']) for (let n = 0; n < 4; n++) for (const t of [0.27, 0.3]) spots[s + n + t] = F.ringAt(S, s, n, t); await out('ring', { style: r, color: '#c9ccd2', spots }, W.rings(r, '#c9ccd2', S)); }
  }
}
await send({ t: 'end' }); await ts.close(); process.exitCode = 0;
