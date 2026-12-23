// Shared by the exporters of the people check: a simple file of named arrays, and the list of test people.
import { openSync, writeSync, closeSync } from 'node:fs';
/** File: repeated [name length u32][name][type char: f d i s h][element count u32][data]. h = hash and count only (exact comparison). */
export function writer(path) {
  const fd = openSync(path, 'w'); let n = 0;
  const put = (name, t, count, bytes) => { const nm = Buffer.from(name, 'utf8'), hd = Buffer.alloc(4 + nm.length + 5); hd.writeUInt32LE(nm.length, 0); nm.copy(hd, 4); hd.write(t, 4 + nm.length, 'latin1'); hd.writeUInt32LE(count, 5 + nm.length); writeSync(fd, hd); if (bytes.length) writeSync(fd, bytes); n++; };
  const raw = a => new Uint8Array(a.buffer, a.byteOffset, a.byteLength);
  const hash = a => { let h = 2166136261; const b = raw(a); for (let i = 0; i < b.length; i++) h = Math.imul(h ^ b[i], 16777619); return h >>> 0; };
  return {
    f: (k, a) => put(k, 'f', a.length, raw(a instanceof Float32Array ? a : Float32Array.from(a))), d: (k, a) => put(k, 'd', a.length, raw(Float64Array.from(a))), i: (k, a) => put(k, 'i', a.length, raw(Int32Array.from(a))),
    s: (k, s) => { const b = Buffer.from(s, 'utf8'); put(k, 's', b.length, b); }, h: (k, a) => put(k, 'h', 2, raw(Uint32Array.from([hash(a), a.length]))), done: () => { closeSync(fd); return n; }
  };
}
/** 14 default people (every stage, both bodies) and 48 random ones, some shaped by hand, some pregnant. */
export async function people(ts) {
  const { rng } = await ts.load('/src/core/util.ts'), { STAGES } = await ts.load('/src/core/types.ts'), C = await ts.load('/src/sim/create.ts'), { REGIONS } = await ts.load('/src/render/people/regions.ts'); const out = [];
  for (const b of ['female', 'male']) for (const s of STAGES) out.push({ name: `alap-${b}-${s}`, a: C.defaultAppearance(b), stage: s, preg: 0 });
  for (let i = 0; i < 48; i++) {
    const b = i % 2 ? 'male' : 'female', r = rng(1000 + i), a = C.randomAppearance(b, r), stage = STAGES[(i >> 1) % 7];
    if (i % 3 === 0) a.sculpt = Array.from({ length: 6 }, (_, k) => ({ v: Math.floor(r() * 13380), r: Math.round((0.02 + r() * 0.1) * 1000) / 1000, m: r() < 0.7 ? 1 : 0, d: [r() * 60 - 30, r() * 60 - 30, r() * 60 - 30], z: k % 3 === 2 ? undefined : REGIONS[Math.floor(r() * REGIONS.length)].id }));
    if (i % 4 === 1) for (const k of ['fat', 'muscle', 'belly', 'chest', 'hips', 'forearm', 'calf']) a.morphs[k] = Math.round((r() * 2 - 1) * 100) / 100;
    out.push({ name: `v${i}`, a, stage, preg: b === 'female' && (stage === 'felnott' || stage === 'ifjuFelnott') && i % 4 === 0 ? 0.85 : 0 });
  }
  return out;
}
