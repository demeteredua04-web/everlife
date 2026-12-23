// Packs one model into a small .glb: vertices welded, 16-bit positions and normals (KHR_mesh_quantization), no images.
//
// parts: [{ look, uv: keep texture coordinates?, paints: [{ pos, nor, uv }] }]   (plain triangle lists, as three.js made them)
// One node per part, named after its look. Inside a node the paints follow each other, both in the vertices and in the
// triangles, and never share a vertex: the returned counts are enough to colour or to split a node.
// Texture coordinates are the original ones (v upwards, as in three.js and Unity), NOT the glTF way (v downwards), because our own
// reader (Geometry/Glb.cs) takes them as they are. An ordinary glTF viewer shows the pictures upside down.
const SNORM = 32767;

export function pack(parts, reorder) {
  // one cube around the whole model, so every node uses the same grid and touching parts stay touching
  const lo = [Infinity, Infinity, Infinity], hi = [-Infinity, -Infinity, -Infinity];
  for (const p of parts) for (const q of p.paints) for (let i = 0; i < q.pos.length; i++) { const a = i % 3, v = q.pos[i]; if (v < lo[a]) lo[a] = v; if (v > hi[a]) hi[a] = v; }
  const mid = lo.map((v, a) => (v + hi[a]) / 2), size = Math.max(...lo.map((v, a) => hi[a] - v)) / 2 || 1;
  const chunks = [], views = [], accessors = [], nodes = [], meshes = []; let at = 0, tris = 0, verts = 0, dropped = 0;
  const view = (buf, target, stride) => { const v = { buffer: 0, byteOffset: at, byteLength: buf.byteLength, target }; if (stride) v.byteStride = stride; views.push(v); chunks.push(Buffer.from(buf.buffer, buf.byteOffset, buf.byteLength)); at += buf.byteLength; while (at % 4) { chunks.push(Buffer.alloc(1)); at++; } return views.length - 1; };
  const counts = [];
  for (const part of parts) {
    let short = part.uv; if (part.uv) for (const q of part.paints) for (let i = 0; i < q.uv.length && short; i++) if (q.uv[i] < 0 || q.uv[i] > 1) short = false;
    const done = [], cnt = []; let nv = 0, ni = 0;
    for (const q of part.paints) {
      const n = q.pos.length / 3, map = new Map(), ix = [], P = [], N = [], T = [];
      for (let i = 0; i < n; i++) {
        const p = [0, 1, 2].map(a => Math.round(((q.pos[i * 3 + a] - mid[a]) / size) * SNORM)); let l = Math.hypot(q.nor[i * 3], q.nor[i * 3 + 1], q.nor[i * 3 + 2]) || 1;
        const m = [0, 1, 2].map(a => Math.round((q.nor[i * 3 + a] / l) * SNORM)), t = part.uv ? (short ? [Math.round(q.uv[i * 2] * 65535), Math.round(q.uv[i * 2 + 1] * 65535)] : [Math.fround(q.uv[i * 2]), Math.fround(q.uv[i * 2 + 1])]) : [];
        const k = p.join() + ';' + m.join() + ';' + t.join(); let v = map.get(k); if (v === undefined) { map.set(k, (v = map.size)); P.push(...p); N.push(...m); T.push(...t); } ix.push(v);
      }
      let tri = []; for (let i = 0; i < n; i += 3) { const [a, b, c] = [ix[i], ix[i + 1], ix[i + 2]], same = (u, v) => P[u * 3] === P[v * 3] && P[u * 3 + 1] === P[v * 3 + 1] && P[u * 3 + 2] === P[v * 3 + 2]; if (same(a, b) || same(b, c) || same(a, c)) dropped++; else tri.push(a, b, c); }
      if (!tri.length) { cnt.push([0, 0]); done.push(null); continue; }
      tri = new Uint32Array(tri); const [remap, unique] = reorder(tri); done.push({ P, N, T, tri, remap, unique }); cnt.push([unique, tri.length / 3]); nv += unique; ni += tri.length;
    }
    counts.push(cnt); if (!nv) continue; // nothing visible
    const stride = 16 + (part.uv ? (short ? 4 : 8) : 0), vb = Buffer.alloc(nv * stride), wide = nv > 65535, ib = wide ? new Uint32Array(ni) : new Uint16Array(ni), min = [1e9, 1e9, 1e9], max = [-1e9, -1e9, -1e9]; let v0 = 0, i0 = 0;
    for (const d of done) {
      if (!d) continue;
      d.remap.forEach((to, from) => { if (to === 0xffffffff) return; const o = (v0 + to) * stride; for (let a = 0; a < 3; a++) { const p = d.P[from * 3 + a]; vb.writeInt16LE(p, o + a * 2); vb.writeInt16LE(d.N[from * 3 + a], o + 8 + a * 2); if (p < min[a]) min[a] = p; if (p > max[a]) max[a] = p; } if (part.uv) for (let a = 0; a < 2; a++) short ? vb.writeUInt16LE(d.T[from * 2 + a], o + 16 + a * 2) : vb.writeFloatLE(d.T[from * 2 + a], o + 16 + a * 4); });
      d.tri.forEach(v => (ib[i0++] = v0 + v)); v0 += d.unique; // reorderMesh has already renumbered d.tri
    }
    const V = view(vb, 34962, stride), I = view(ib, 34963), attributes = { POSITION: accessors.push({ bufferView: V, byteOffset: 0, componentType: 5122, normalized: true, count: nv, type: 'VEC3', min, max }) - 1, NORMAL: accessors.push({ bufferView: V, byteOffset: 8, componentType: 5122, normalized: true, count: nv, type: 'VEC3' }) - 1 };
    if (part.uv) attributes.TEXCOORD_0 = accessors.push({ bufferView: V, byteOffset: 16, componentType: short ? 5123 : 5126, ...(short ? { normalized: true } : {}), count: nv, type: 'VEC2' }) - 1;
    const indices = accessors.push({ bufferView: I, componentType: wide ? 5125 : 5123, count: ni, type: 'SCALAR' }) - 1, m = meshes.push({ name: part.look, primitives: [{ attributes, indices, material: meshes.length }] }) - 1;
    nodes.push({ name: part.look, mesh: m }); tris += ni / 3; verts += nv;
  }
  const root = nodes.push({ name: 'model', translation: mid, scale: [size, size, size], children: nodes.map((_, i) => i) }) - 1;
  const json = { asset: { version: '2.0', generator: 'Everlife Tools/export-art', extras: { uv: 'v up' } }, extensionsUsed: ['KHR_mesh_quantization'], extensionsRequired: ['KHR_mesh_quantization'], scene: 0, scenes: [{ nodes: [root] }], nodes, meshes, materials: meshes.map(m => ({ name: m.name })), accessors, bufferViews: views, buffers: [{ byteLength: at }] };
  let j = Buffer.from(JSON.stringify(json)); j = Buffer.concat([j, Buffer.alloc((4 - (j.length % 4)) % 4, 0x20)]);
  const bin = Buffer.concat(chunks), head = Buffer.alloc(20), bh = Buffer.alloc(8); head.write('glTF'); head.writeUInt32LE(2, 4); head.writeUInt32LE(28 + j.length + bin.length, 8); head.writeUInt32LE(j.length, 12); head.write('JSON', 16); bh.writeUInt32LE(bin.length); bh.write('BIN\0', 4);
  return { glb: Buffer.concat([head, j, bh, bin]), counts, tris, verts, dropped, box: [...lo, ...hi], mid, size };
}
