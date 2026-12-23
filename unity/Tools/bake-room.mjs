// The browser game lights everything softly from a small invisible room (three.js RoomEnvironment). This turns its picture into what Unity needs:
//   node Tools/bake-room.mjs room.json Assets/Everlife/Resources/Env/room.bytes
// room.json: { N, faces: 6 x N*N*3 linear values as read from a THREE.CubeCamera, seen: brightness of a white surface in six directions (only for checking) }
// Result: 27 floats (polynomial of the soft light, see Unity/RoomLight.cs), then a cubemap with 7 levels, 64 to 1 pixels, half floats RGBA, blurred for Unity's roughness steps.
import fs from 'node:fs'; const [, , from, to] = process.argv, { N, faces, seen } = JSON.parse(fs.readFileSync(from, 'utf8'));
const cams = [[[1, 0, 0], [0, 1, 0]], [[-1, 0, 0], [0, 1, 0]], [[0, 1, 0], [0, 0, -1]], [[0, -1, 0], [0, 0, 1]], [[0, 0, 1], [0, 1, 0]], [[0, 0, -1], [0, 1, 0]]], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const S = N * N * 6, D = new Float32Array(S * 3), W = new Float32Array(S), C = new Float32Array(S * 3); let n = 0; // in Unity's axes: x is mirrored
faces.forEach((p, f) => { const [F, U] = cams[f], R = cross(F, U); for (let j = 0; j < N; j++) for (let i = 0; i < N; i++, n++) { const x = (i + 0.5) / N * 2 - 1, y = (j + 0.5) / N * 2 - 1, l = Math.hypot(1, x, y), d = [0, 1, 2].map(k => (F[k] - x * R[k] - y * U[k]) / l); D.set([-d[0], d[1], d[2]], n * 3); W[n] = 1 / (l * l * l); C.set(p.slice((j * N + i) * 3, (j * N + i) * 3 + 3), n * 3); } });
// ---- soft light: spherical harmonics up to the second order, folded with the cosine, written as c0 + cx x + cy y + cz z + cxy xy + cyz yz + czz z² + cxz xz + cxx (x²-y²)
const Y = (x, y, z) => [0.282095, 0.488603 * x, 0.488603 * y, 0.488603 * z, 1.092548 * x * y, 1.092548 * y * z, 0.315392 * (3 * z * z - 1), 1.092548 * x * z, 0.546274 * (x * x - y * y)], A = [1, 2 / 3, 2 / 3, 2 / 3, 1 / 4, 1 / 4, 1 / 4, 1 / 4, 1 / 4];
const L = Array.from({ length: 9 }, () => [0, 0, 0]); let sum = 0; for (let i = 0; i < S; i++) sum += W[i]; for (let i = 0; i < S; i++) { const y = Y(D[i * 3], D[i * 3 + 1], D[i * 3 + 2]), w = W[i] * 4 * Math.PI / sum; for (let k = 0; k < 9; k++) for (let c = 0; c < 3; c++) L[k][c] += C[i * 3 + c] * y[k] * w; }
const K = [0.282095, 0.488603, 0.488603, 0.488603, 1.092548, 1.092548, 0.315392 * 3, 1.092548, 0.546274], poly = L.map((l, k) => l.map(v => v * A[k] * K[k])); poly[0] = poly[0].map((v, c) => v - L[6][c] * A[6] * 0.315392);
const soft = d => { const [x, y, z] = d, t = [1, x, y, z, x * y, y * z, z * z, x * z, x * x - y * y]; return poly.reduce((s, p, k) => s + p[0] * t[k], 0); };
const exact = d => { let s = 0, w = 0; for (let i = 0; i < S; i++) { const c = d[0] * D[i * 3] + d[1] * D[i * 3 + 1] + d[2] * D[i * 3 + 2]; if (c > 0) { s += C[i * 3] * c * W[i]; w += c * W[i]; } } return s / w; };
for (const [k, d] of Object.entries({ px: [-1, 0, 0], nx: [1, 0, 0], py: [0, 1, 0], ny: [0, -1, 0], pz: [0, 0, 1], nz: [0, 0, -1] })) console.log(k, 'browser', seen[k][0], 'exact', exact(d).toFixed(3), 'used', soft(d).toFixed(3));
// ---- reflections
const half = v => { if (v <= 0) return 0; v = Math.min(v, 65504); let e = Math.floor(Math.log2(v)); if (e < -14) return Math.round(v * 2 ** 24); let m = Math.round((v / 2 ** e - 1) * 1024); if (m === 1024) { m = 0; e++; } return ((e + 15) << 10) | m; };
const dirs = [(u, v) => [1, -v, -u], (u, v) => [-1, -v, u], (u, v) => [u, 1, v], (u, v) => [u, -1, -v], (u, v) => [u, -v, 1], (u, v) => [-u, -v, -1]], out = [];
for (let f = 0; f < 6; f++) for (let m = 0; m < 7; m++) {
  const Z = 64 >> m, r = (1.7 - Math.sqrt(Math.max(0, 2.89 - 2.8 * m / 6))) / 1.4, a2 = Math.max(0.03, r * r) ** 2;
  for (let j = 0; j < Z; j++) for (let i = 0; i < Z; i++) {
    let d = dirs[f]((i + 0.5) / Z * 2 - 1, (j + 0.5) / Z * 2 - 1); const l = Math.hypot(...d); d = d.map(v => v / l); const s = [0, 0, 0]; let w = 0;
    for (let q = 0; q < S; q++) { const c = d[0] * D[q * 3] + d[1] * D[q * 3 + 1] + d[2] * D[q * 3 + 2]; if (c <= 0) continue; const h2 = (1 + c) / 2, t = h2 * (a2 - 1) + 1, k = c * W[q] * a2 / (t * t); if (k < 1e-7) continue; w += k; s[0] += C[q * 3] * k; s[1] += C[q * 3 + 1] * k; s[2] += C[q * 3 + 2] * k; }
    for (let c = 0; c < 3; c++) out.push(half(s[c] / w)); out.push(half(1));
  }
}
const b = Buffer.alloc(27 * 4 + out.length * 2); poly.flat().forEach((v, i) => b.writeFloatLE(v, i * 4)); out.forEach((v, i) => b.writeUInt16LE(v, 27 * 4 + i * 2)); fs.writeFileSync(to, b); console.log(b.length + ' bytes');
