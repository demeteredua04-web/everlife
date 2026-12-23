import * as THREE from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';

/** Nyakban hordott kereszt és papi stóla: a ruha felszínéhez simul, a mellkassal együtt mozog. */
type Surf = (x: number, y: number) => number;
/** Magasságtérkép a test és a ruhák elejéről: háromszögenként kirajzolva, aztán elsimítva. */
function front(geos: THREE.BufferGeometry[], y0: number, y1: number, U: number, soft: number): Surf {
  const W = 0.2 * U, NX = 57, NY = Math.round(((y1 - y0) / U) * 150) + 2, sx = (NX - 1) / (2 * W), sy = (NY - 1) / (y1 - y0); let g = new Float32Array(NX * NY).fill(-1);
  for (const q of geos) {
    const p = q.attributes.position.array, ix = q.index!; for (let i = 0; i < ix.count; i += 3) {
      const a = ix.getX(i) * 3, b = ix.getX(i + 1) * 3, c = ix.getX(i + 2) * 3; if (p[a + 2] < -0.05 * U) continue; const ax = (p[a] + W) * sx, ay = (p[a + 1] - y0) * sy, bx = (p[b] + W) * sx, by = (p[b + 1] - y0) * sy, cx = (p[c] + W) * sx, cy = (p[c + 1] - y0) * sy, D = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy); if (Math.abs(D) < 1e-9) continue;
      const x0 = Math.max(0, Math.ceil(Math.min(ax, bx, cx))), x1 = Math.min(NX - 1, Math.floor(Math.max(ax, bx, cx))), z0 = Math.max(0, Math.ceil(Math.min(ay, by, cy))), z1 = Math.min(NY - 1, Math.floor(Math.max(ay, by, cy)));
      for (let y = z0; y <= z1; y++) for (let x = x0; x <= x1; x++) { const u = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / D, v = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / D; if (u < -0.001 || v < -0.001 || u + v > 1.001) continue; const z = u * p[a + 2] + v * p[b + 2] + (1 - u - v) * p[c + 2], k = y * NX + x; if (z > g[k]) g[k] = z; }
    }
  }
  const near = (k: number, f: (v: number, w: number) => void) => { const x = k % NX, y = (k / NX) | 0; for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) if (x + i >= 0 && x + i < NX && y + j >= 0 && y + j < NY) f(g[k + i + j * NX], i || j ? 1 : 2); };
  const step = (f: (k: number) => number) => { const n = new Float32Array(g.length); for (let k = 0; k < n.length; k++) n[k] = f(k); g = n; };
  for (let t = 0; t < 30; t++) step(k => { if (g[k] > -0.5) return g[k]; let m = -1; near(k, v => (m = Math.max(m, v))); return m; });
  for (let t = 0; t < soft; t++) step(k => { let m = -1; near(k, v => (m = Math.max(m, v))); return m; }); for (let t = 0; t < soft * 2; t++) step(k => { let s = 0, n = 0; near(k, (v, w) => { s += v * w; n += w; }); return s / n; });
  return (x, y) => { const a = Math.max(0, Math.min(NX - 1.001, (x + W) * sx)), b = Math.max(0, Math.min(NY - 1.001, (y - y0) * sy)), i = a | 0, j = b | 0, u = a - i, v = b - j, k = j * NX + i; return (g[k] * (1 - u) + g[k + 1] * u) * (1 - v) + (g[k + NX] * (1 - u) + g[k + NX + 1] * u) * v; };
}
const skin = (g: THREE.BufferGeometry, bone: (y: number) => number) => { const n = g.attributes.position.count, si = new Uint8Array(n * 4), sw = new Uint8Array(n * 4); for (let i = 0; i < n; i++) { si[i * 4] = bone(g.attributes.position.getY(i)); sw[i * 4] = 255; } g.setAttribute('skinIndex', new THREE.BufferAttribute(si, 4)); g.setAttribute('skinWeight', new THREE.BufferAttribute(sw, 4, true)); return g; };
const flat = (g: THREE.BufferGeometry) => { const q = g.index ? g.toNonIndexed() : g; return q; };
export function jewel(style: string, color: string, geos: THREE.BufferGeometry[], J: Record<string, number[]>, U: number, chest: number, hips: number, stole?: string): { g: THREE.BufferGeometry; m: THREE.Material }[] {
  const out: { g: THREE.BufferGeometry; m: THREE.Material }[] = [], ny = J.neck[1], S = front(geos, ny - 0.34 * U, ny + 0.05 * U, U, 1), V = stole ? front(geos, ny - 0.95 * U, ny + 0.05 * U, U, 4) : S;
  if (style !== 'nincs') {
    const big = style === 'nagykereszt', drop = (big ? 0.2 : 0.115) * U, h = (big ? 0.085 : 0.034) * U, cy = ny - drop, L: THREE.BufferGeometry[] = [], pts: THREE.Vector3[] = [], n = 14, wide = 0.066 * U;
    for (let i = -n; i <= n; i++) { const t = i / n, a = Math.abs(t), x = Math.sign(t) * wide * Math.pow(a, 0.8), y = cy + h * 0.5 + (ny + 0.012 * U - cy - h * 0.5) * a ** 1.25; pts.push(new THREE.Vector3(x, y, a > 0.93 ? Math.min(S(x, y), J.neck[2] + 0.02 * U) : S(x, y) + 0.0025 * U)); }
    L.push(flat(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), 60, (big ? 0.0022 : 0.0013) * U, 5)));
    const z = S(0, cy) + 0.004 * U, tilt = Math.atan2(S(0, cy - h * 0.4) - S(0, cy + h * 0.4), h * 0.8), box = (w: number, hh: number, y: number, r = 0) => { const b = new THREE.BoxGeometry(w, hh, h * 0.11); b.rotateZ(r); b.translate(0, y, 0); L.push(flat(b)); }; const k = L.length, w = h * 0.17;
    box(w, h, 0); box(h * 0.62, w, h * 0.16); if (style === 'ortodox') { box(h * 0.32, w * 0.8, h * 0.36); box(h * 0.38, w * 0.8, -h * 0.24, -0.35); } for (let i = k; i < L.length; i++) { L[i].rotateX(-tilt); L[i].translate(0, cy, z); }
    for (const g of L) for (const a of Object.keys(g.attributes)) if (!['position', 'normal', 'uv'].includes(a)) g.deleteAttribute(a);
    out.push({ g: skin(mergeGeometries(L)!, () => chest), m: new THREE.MeshStandardMaterial({ color, roughness: 0.3, metalness: 0.7, polygonOffset: true, polygonOffsetFactor: 0, polygonOffsetUnits: -1000 }) });
  }
  if (stole) {
    const pos: number[] = [], nor: number[] = [], col: number[] = [], C = new THREE.Color(stole), G = new THREE.Color('#d9b45a'), top = ny - 0.012 * U, bot = ny - 0.9 * U, R = 56, w0 = 0.042 * U;
    for (const s of [-1, 1]) for (let j = 0; j < R; j++) { const row = (t: number) => { const y = top + (bot - top) * t, cx = s * (0.092 - 0.03 * Math.min(1, t * 4)) * U; let z = 0; for (const o of [-1, 0, 1]) z = Math.max(z, V(cx + o * w0, y)); return { y, cx, z: z + 0.004 * U }; }, a = row(j / R), b = row((j + 1) / R), gold = j > R - 4 || (j > R - 16 && j < R - 13);
      for (const [u0, u1, k] of [[-1, -0.8, 1], [-0.8, 0.8, 0], [0.8, 1, 1]] as number[][]) { const q = [[a, u0], [b, u0], [b, u1], [a, u0], [b, u1], [a, u1]] as [typeof a, number][]; for (const [p, u] of q) { pos.push(p.cx + u * w0, p.y, p.z); nor.push(u * 0.25, 0, 1); const c = k || gold ? G : C; col.push(c.r, c.g, c.b); } } }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3)); out.push({ g: skin(g, y => (y > J.hips[1] + 0.1 * U ? chest : hips)), m: new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.6, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: 0, polygonOffsetUnits: -850 }) });
  }
  return out;
}
