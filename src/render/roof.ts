import * as THREE from 'three';
import type { Lot, Roof, Wall } from '../core/types';
import { kindOf } from '../data/objects';
import { center, idx, inLot, levelOf, levels, stride, wallKey, WALL_T } from '../world/lot';
import { material, roofMaterial, surfaceMaterial } from './materials';

const NONE: Roof = { kind: 'nincs', pattern: 'cserep', color: '#a5583f', pitch: 0.6 };
/** Amíg nem választ mást, nyeregtető van a házon. */
export const roofOf = (l: Lot): Roof => l.roof ?? { ...NONE, kind: 'nyereg' };
/** Szoba van-e a mezőn, illetve fedi-e felülről az emelet. */
const covered = (l: Lot, ids: Int16Array, x: number, z: number) => { const Z = z + stride(l); return levelOf(l, z) + 1 < levels(l) && inLot(l, x, Z) && (!!l.tiles[idx(l, x, Z)] || ids[idx(l, x, Z)] > 0); };
/** Tető egy szint fölé: tetszőleges alaprajzra, fél méteres eresszel. A szint terv szerinti helyén, a fal tetejétől számított magassággal. */
export function buildRoof(l: Lot, ids: Int16Array, n: number, base: number): THREE.Group {
  base += 0.075; // a fal teteje ne szúrja át a héjazatot
  const out = new THREE.Group(), R = roofOf(l); if (R.kind === 'nincs') return out;
  const { w, d } = l.size, z0 = n * stride(l), W = 2 * w + 4, D = 2 * d + 4, at = (i: number, j: number) => j * W + i;
  const foot = new Uint8Array(W * D), up = new Uint8Array(W * D), reg = new Uint8Array(W * D), comp = new Int16Array(W * D); let any = false;
  for (let z = 0; z < d; z++) for (let x = 0; x < w; x++) { const cv = covered(l, ids, x, z0 + z), f = !cv && ids[idx(l, x, z0 + z)] > 0; for (let a = 0; a < 2; a++) for (let b = 0; b < 2; b++) { const k = at(2 * x + 2 + a, 2 * z + 2 + b); if (cv) up[k] = 1; if (f) foot[k] = 1; } any ||= f; }
  if (!any) return out;
  for (let j = 1; j < D - 1; j++) for (let i = 1; i < W - 1; i++) if (!up[at(i, j)]) for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) if (foot[at(i + a, j + b)]) reg[at(i, j)] = 1;
  // összefüggő részek, mindegyiknek saját gerincirány
  const boxes: { i0: number; i1: number; j0: number; j1: number; alongX: boolean }[] = [];
  for (let s = 0; s < W * D; s++) { if (!reg[s] || comp[s]) continue; const b = { i0: 1e9, i1: -1, j0: 1e9, j1: -1, alongX: true }, st = [s]; comp[s] = boxes.length + 1; while (st.length) { const k = st.pop()!, i = k % W, j = (k / W) | 0; b.i0 = Math.min(b.i0, i); b.i1 = Math.max(b.i1, i + 1); b.j0 = Math.min(b.j0, j); b.j1 = Math.max(b.j1, j + 1); for (const q of [k - 1, k + 1, k - W, k + W]) if (reg[q] && !comp[q]) { comp[q] = boxes.length + 1; st.push(q); } } b.alongX = b.i1 - b.i0 >= b.j1 - b.j0 !== !!R.turn; boxes.push(b); }
  const rim: [number, number][] = []; if (R.kind === 'kontyolt') for (let j = 0; j < D; j++) for (let i = 0; i < W; i++) if (!reg[at(i, j)] && !up[at(i, j)]) { let near = false; for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) if (i + a >= 0 && j + b >= 0 && i + a < W && j + b < D && reg[at(i + a, j + b)]) near = true; if (near) rim.push([i, j]); }
  const memo = new Map<number, number>(), hip = (i: number, j: number) => { const k = j * (W + 1) + i; let m = memo.get(k); if (m === undefined) { m = 1e9; for (const [a, b] of rim) m = Math.min(m, Math.max(a - i, i - a - 1, b - j, j - b - 1, 0)); if (m > 1e8) m = 1; memo.set(k, m); } return m; };
  /** Magasság az (i,j) félmező (a,b) sarkánál. */
  const H = (i: number, j: number, a: number, b: number): number => {
    if (R.kind === 'lapos') return 0.16; const B = boxes[comp[at(i, j)] - 1]; if (R.kind === 'kontyolt') return R.pitch * (hip(i + a, j + b) - 1) * 0.5;
    const v = B.alongX ? j + b : i + a; if (R.kind === 'felnyereg') return R.pitch * 0.55 * (v - (B.alongX ? B.j0 : B.i0) - 1) * 0.5;
    const c = (t: number) => (B.alongX ? at(i, t) : at(t, j)); let lo = B.alongX ? j : i, hi = lo; while (reg[c(lo - 1)]) lo--; while (reg[c(hi + 1)]) hi++; const L = up[c(lo - 1)] ? 1e9 : v - lo, G = up[c(hi + 1)] ? 1e9 : hi + 1 - v, m = Math.min(L, G); return R.pitch * ((m > 1e8 ? 2 : m) - 1) * 0.5;
  };
  const P = new Map<THREE.Material, { p: number[]; u: number[] }>(), tri = (m: THREE.Material, q: number[][], uv: number[][]) => { let e = P.get(m); if (!e) P.set(m, (e = { p: [], u: [] })); q.forEach((v, i) => { e!.p.push(...v); e!.u.push(...uv[i]); }); };
  const tile = roofMaterial(R.kind === 'lapos' && ['cserep', 'hodfarku', 'nad', 'zsindely', 'pala'].includes(R.pattern) ? 'lemez' : R.pattern, R.color), trim = material('matt', '#efe6d4'), X = (i: number) => i / 2 - 1, Z = (j: number) => z0 + j / 2 - 1;
  const face = (q: number[][]) => { // a minta mindig a lejtés mentén fut
    const a = new THREE.Vector3(...q[0]), n0 = new THREE.Vector3(...q[1]).sub(a).cross(new THREE.Vector3(...q[2]).sub(a)).normalize(); if (n0.y < 0) { q.reverse(); n0.negate(); } const hz = Math.hypot(n0.x, n0.z), side = Math.abs(n0.x) > Math.abs(n0.z); tri(tile, q, q.map(v => (hz < 0.02 ? [v[0] / 2, v[2] / 2] : [(side ? v[2] : v[0]) / 2, v[1] / hz / 2])));
  };
  const wallMat = (i: number, j: number, di: number, dj: number): THREE.Material => { // a homlokzat anyaga folytatódik az oromfalon
    const x = Math.floor((i - 2) / 2), z = z0 + Math.floor((j - 2) / 2), w0: Wall | undefined = di ? l.walls[wallKey('v', di > 0 ? x + 1 : x, z)] : l.walls[wallKey('h', x, dj > 0 ? z + 1 : z)]; if (!w0) return trim; const b = di > 0 || dj > 0; return surfaceMaterial(b ? w0.patternB : w0.patternA, b ? w0.colorB : w0.colorA, false);
  };
  const upright = (m: THREE.Material, ax: number, az: number, bx: number, bz: number, y0a: number, y0b: number, y1a: number, y1b: number) => { const s = Math.abs(ax - bx) > Math.abs(az - bz), u = (x: number, z: number) => (s ? x : z) / 2, A = [ax, y0a, az], B = [bx, y0b, bz], C = [bx, y1b, bz], E = [ax, y1a, az], t = [A, B, C, E].map(v => [u(v[0], v[2]), v[1] / 2]); tri(m, [A, B, C], [t[0], t[1], t[2]]); tri(m, [A, C, E], [t[0], t[2], t[3]]); };
  const T = WALL_T - 0.004, th = R.kind === 'lapos' ? 0.24 : 0.13;
  for (let j = 1; j < D - 1; j++) for (let i = 1; i < W - 1; i++) {
    if (!reg[at(i, j)]) continue; const h = [H(i, j, 0, 0), H(i, j, 1, 0), H(i, j, 1, 1), H(i, j, 0, 1)].map(v => v + base), c = [[X(i), h[0], Z(j)], [X(i + 1), h[1], Z(j)], [X(i + 1), h[2], Z(j + 1)], [X(i), h[3], Z(j + 1)]];
    if (Math.abs(h[0] - h[2]) >= Math.abs(h[1] - h[3])) { face([c[0], c[1], c[2]]); face([c[0], c[2], c[3]]); } else { face([c[0], c[1], c[3]]); face([c[1], c[2], c[3]]); }
    for (const [di, dj, a, b] of [[-1, 0, 0, 3], [1, 0, 1, 2], [0, -1, 0, 1], [0, 1, 3, 2]]) {
      const k = at(i + di, j + dj); if (!reg[k]) { upright(trim, c[a][0], c[a][2], c[b][0], c[b][2], h[a] - th, h[b] - th, h[a] + 0.012, h[b] + 0.012); }
      else if (di + dj > 0) { const o = [H(i + di, j + dj, 0, 0), H(i + di, j + dj, 1, 0), H(i + di, j + dj, 1, 1), H(i + di, j + dj, 0, 1)].map(v => v + base), p = di ? 0 : 0, q = di ? 3 : 1; if (Math.abs(o[p] - h[a]) + Math.abs(o[q] - h[b]) > 0.02) upright(foot[at(i, j)] ? wallMat(i, j, di, dj) : trim, c[a][0], c[a][2], c[b][0], c[b][2], Math.min(o[p], h[a]), Math.min(o[q], h[b]), Math.max(o[p], h[a]), Math.max(o[q], h[b])); }
      const open = !up[k] || !l.walls[wallKey(di ? 'v' : 'h', Math.floor((i - 2) / 2) + (di > 0 ? 1 : 0), z0 + stride(l) + Math.floor((j - 2) / 2) + (dj > 0 ? 1 : 0))]; if (foot[at(i, j)] && !foot[k] && open && (h[a] > base - 0.07 || h[b] > base - 0.07)) { const ox = di * T, oz = dj * T, C = (q: number) => H(i + di, j + dj, q === 1 || q === 2 ? 1 : 0, q > 1 ? 1 : 0) + base, dn = (v: number, q: number) => (reg[k] ? Math.min(v, v + (C(q) - v) * T * 2 - 0.004) : v), ya = dn(h[a], a), yb = dn(h[b], b); upright(wallMat(i, j, di, dj), c[a][0] + ox, c[a][2] + oz, c[b][0] + ox, c[b][2] + oz, base - 0.09, base - 0.09, Math.max(base - 0.09, ya), Math.max(base - 0.09, yb)); }
    }
  }
  for (const [m, e] of P) { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(e.p, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(e.u, 2)); g.computeVertexNormals(); let mt = m; if (m !== tile) { mt = m.clone(); mt.side = THREE.DoubleSide; } const q = new THREE.Mesh(g, mt); q.castShadow = q.receiveShadow = true; out.add(q); }
  // kémény minden kandalló fölött
  for (const o of Object.values(l.objects)) { if (kindOf(o.defId) !== 'kandallo') continue; const c = center(o), x = Math.floor(c.x), z = Math.floor(c.z) + (n - levelOf(l, c.z)) * stride(l); if (levelOf(l, c.z) > n || !inLot(l, x, z)) continue; const i = Math.floor(c.x * 2) + 2, j = Math.floor((c.z - levelOf(l, c.z) * stride(l)) * 2) + 2; if (!foot[at(i, j)]) continue; const y = base + H(i, j, 0.5, 0.5), px = Math.max(0.4, Math.min(w - 0.4, c.x)), pz = z0 + j / 2 - 0.75; const add = (sx: number, sy: number, sz: number, py: number, m: THREE.Material) => { const b = new THREE.Mesh(new THREE.BoxGeometry(sx, sy, sz), m); b.position.set(px, py, pz); b.castShadow = b.receiveShadow = true; out.add(b); }; const top = Math.max(y + 0.9, base + 1.5); add(0.56, top - base + 0.2, 0.56, (top + base) / 2 - 0.1, surfaceMaterial('tegla', '#b0664a', false)); add(0.68, 0.1, 0.68, top, material('matt', '#d9cfbf')); add(0.3, 0.2, 0.3, top + 0.12, material('matt', '#a5583f')); }
  return out;
}
