/** Térbeli szempillák: a szemhéj pereméből nőnek ki, a pislogással együtt mozognak. */
import * as THREE from 'three';
import type { Appearance } from '../../core/types';
import { clamp, lerp, rng } from '../../core/util';
import { arr, META } from './data';
import { fit, fitDelta } from './shape';

const UP: [number, number][] = [[0.07, 0.56], [0.13, 0.56], [0.18, 0.58], [0.26, 0.6], [0.33, 0.6], [0.41, 0.59], [0.47, 0.57], [0.52, 0.54], [0.57, 0.5], [0.6, 0.48]];
const LOW: [number, number][] = [[0.44, 0.16], [0.48, 0.15], [0.52, 0.13], [0.58, 0.11], [0.65, 0.1], [0.72, 0.11], [0.79, 0.13], [0.84, 0.15], [0.87, 0.18]];
let rim: { up: number[][]; low: number[][] } | null = null;
/** A szemhéj peremének pontjai (belső szemzugtól kifelé), bal és jobb szemen. */
function rims() {
  if (rim) return rim; const p = META.extra.pilla1, f = fit(p, Float32Array.from(arr('base'))), rv = arr<Uint16Array>(p.k + '.rv'), uv = arr(p.k + '.uv');
  const find = (u: number, v: number) => { let b = 0, bd = 1e9; for (let i = 0; i < rv.length; i++) { if (f[rv[i] * 3] < 0) continue; const d = (uv[i * 2] / 8192 - u) ** 2 + (uv[i * 2 + 1] / 8192 - v) ** 2; if (d < bd) { bd = d; b = rv[i]; } } return b; };
  const mir = (v: number) => { let b = 0, bd = 1e9; for (let i = 0; i < f.length / 3; i++) { const d = (f[i * 3] + f[v * 3]) ** 2 + (f[i * 3 + 1] - f[v * 3 + 1]) ** 2 + (f[i * 3 + 2] - f[v * 3 + 2]) ** 2; if (d < bd) { bd = d; b = i; } } return b; };
  const mk = (l: [number, number][]) => { const a = l.map(q => find(q[0], q[1])); return [a, a.map(mir)]; }; return (rim = { up: mk(UP), low: mk(LOW) });
}
/** A szemhéj széle a bőrképen (belső szemzugtól kifelé): így a kihúzás pontosan a szemhéjra kerül. [vízszintes, függőleges] */
let lid: { up: [number, number][]; low: [number, number][] } | null = null;
export function lidLine() {
  if (lid) return lid; const p = META.extra.pilla1, f = fit(p, Float32Array.from(arr('base'))), B = arr('base'), rv = arr<Uint16Array>('b.rv'), uv = arr('b.uv'), { up, low } = rims(), U = new Map<number, number>(); for (let i = 0; i < rv.length; i++) if (rv[i] < 13380 && !U.has(rv[i])) U.set(rv[i], i);
  const at = (q: number): [number, number] => { const l: [number, number][] = []; for (let v = 0; v < 13380; v++) { const d = (B[v * 3] - f[q * 3]) ** 2 + (B[v * 3 + 1] - f[q * 3 + 1]) ** 2 + (B[v * 3 + 2] - f[q * 3 + 2]) ** 2; if (d < 40000) l.push([d, v]); } l.sort((a, b) => a[0] - b[0]); let s = 0, x = 0, y = 0; for (const [d, v] of l.slice(0, 3)) { const w = 1 / (d + 4), i = U.get(v)!; s += w; x += (w * uv[i * 2]) / 8192; y += w * (1 - uv[i * 2 + 1] / 8192); } return [x / s, Math.abs(y / s - 0.5172)]; };
  const ord = (l: [number, number][]) => { const o = [...l].sort((a, b) => a[1] - b[1]); return o.map((q, i): [number, number] => (i && i < o.length - 1 ? [(o[i - 1][0] + q[0] * 2 + o[i + 1][0]) / 4, q[1]] : q)); }; return (lid = { up: ord(up[0].map(at)), low: ord(low[0].map(at)) });
}
interface Style { n: number; len: number; w: number; fan: number; out: number; group: number; low: number }
const STYLES: Record<string, Style> = { termeszetes: { n: 24, len: 0.0068, w: 0.00062, fan: 1, out: 0.25, group: 0, low: 0.6 }, dus: { n: 38, len: 0.0082, w: 0.00085, fan: 1, out: 0.3, group: 0.2, low: 0.9 }, hosszu: { n: 27, len: 0.0112, w: 0.0006, fan: 1.1, out: 0.35, group: 0, low: 0.8 }, cicas: { n: 30, len: 0.0085, w: 0.00072, fan: 1.6, out: 1.15, group: 0.2, low: 0.4 }, babas: { n: 30, len: 0.0098, w: 0.0008, fan: 1, out: 0.15, group: 1, low: 1.3 } };
export const LASH_IDS = Object.keys(STYLES);
export function lashes(a: Appearance, P: Float32Array, E: Float32Array[], k: number, child: boolean): THREE.BufferGeometry | null {
  const f = a.baseBody === 'female', M = a.makeup, id = M.lash ?? 'termeszetes'; if (id === 'nincs') return null; const st = STYLES[id] ?? STYLES.termeszetes, L = st.len * (f ? 1.15 : id === 'termeszetes' ? 0.68 : 1.1) * (child ? 0.8 : 1) * (1 + clamp(M.lashLen ?? 0, -1, 1) * 0.5) * k, thick = st.w * (f ? 1.4 : 0.9) * k;
  const ref = META.extra.pilla1, p = fit(ref, P), D = E.map(e => fitDelta(ref, e)), R = rng(7), { up, low } = rims(); const pos: number[] = [], nor: number[] = [], ix: number[] = [], mo: number[][] = E.map(() => []);
  const at = (A: ArrayLike<number>, l: number[], u: number) => { const x = clamp(u) * (l.length - 1), i = Math.min(l.length - 2, Math.floor(x)), t = x - i; return [0, 1, 2].map(d => lerp(A[l[i] * 3 + d], A[l[i + 1] * 3 + d], t)); };
  const push = (q: number[], del: number[][], n: number[]) => { pos.push(...q); nor.push(...n); del.forEach((d, i) => mo[i].push(...d)); return pos.length / 3 - 1; };
  for (const side of [0, 1]) {
    const s = side ? -1 : 1;
    for (const lowr of [false, true]) {
      const l = lowr ? low[side] : up[side], n = lowr ? Math.round(st.n * 0.6) : st.n, len0 = lowr ? L * 0.42 * st.low : L; if (lowr && !f && id === 'termeszetes') continue;
      // sötét vonal a tövüknél
      if (!lowr) { let pr: number[] | null = null; for (let i = 0; i <= 18; i++) { const u = i / 18, q = at(p, l, u), d = D.map(x => at(x, l, u)), h = thick * lerp(0.5, f ? 2.1 : 1.1, Math.sin(Math.min(1, u * 1.15) * Math.PI * 0.6)), a0 = push([q[0], q[1] - h * 0.3, q[2] + 0.0004 * k], d, [0, 0, 1]), a1 = push([q[0], q[1] + h * 0.7, q[2] + 0.0004 * k], d, [0, 0, 1]); if (pr) ix.push(pr[0], a0, pr[1], pr[1], a0, a1); pr = [a0, a1]; } }
      for (let i = 0; i < n; i++) {
        let u = (i + 0.5 + (R() - 0.5) * 0.5) / n; if (st.group) { const g = st.group === 1 ? 7 : 10, c = (Math.floor(u * g) + 0.5) / g; u = lerp(u, c, 0.35 * st.group); } u = lerp(0.1, 1, u); const q = at(p, l, u), d = D.map(x => at(x, l, u)), len = len0 * (0.55 + 0.45 * Math.sin(Math.min(1, u * 1.1) * Math.PI * 0.62) + st.out * 0.5 * Math.max(0, u - 0.5)) * (0.85 + R() * 0.3);
        const fx = s * ((u - 0.42) * 1.25 * st.fan + (R() - 0.5) * 0.16), v = lowr ? -1 : 1, tilt = st.group ? (Math.abs(((u * 10) % 1) - 0.5) - 0.25) * 0.5 : 0; const seg = 4; let pr: number[] | null = null;
        for (let j = 0; j <= seg; j++) { const t = j / seg, w = thick * 0.5 * (1 - t * 0.92), y = v * len * (0.22 * t + 0.62 * t * t), z = len * (0.62 * t - 0.2 * t * t) * (lowr ? 0.7 : 1), x = len * fx * (0.75 * t + 0.2 * t * t) + tilt * len * t * 0.4, c = [q[0] + x, q[1] + y, q[2] + z + 0.0003 * k], dd = d.map((e, m) => (m === 0 ? [e[0], e[1] - (lowr ? 0 : y * 1.7), e[2] + (lowr ? 0 : len * 0.12 * t)] : e)); const a0 = push([c[0] - w, c[1], c[2]], dd, [0, 0.3, 1]), a1 = push([c[0] + w, c[1], c[2]], dd, [0, 0.3, 1]); if (pr) ix.push(pr[0], pr[1], a0, pr[1], a1, a0); pr = [a0, a1]; }
      }
    }
  }
  const g = new THREE.BufferGeometry(), n = pos.length / 3, si = new Uint8Array(n * 4), sw = new Uint8Array(n * 4); for (let i = 0; i < n; i++) { si[i * 4] = 4; sw[i * 4] = 255; }
  g.setAttribute('position', new THREE.BufferAttribute(Float32Array.from(pos), 3)); g.setAttribute('normal', new THREE.BufferAttribute(Float32Array.from(nor), 3)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(n * 2), 2)); g.setAttribute('skinIndex', new THREE.BufferAttribute(si, 4)); g.setAttribute('skinWeight', new THREE.BufferAttribute(sw, 4, true)); g.setIndex(ix); g.morphAttributes.position = mo.map(m => new THREE.BufferAttribute(Float32Array.from(m), 3)); g.morphTargetsRelative = true; return g;
}
const mats = new Map<string, THREE.Material>();
export function lashMat(color: string) { let m = mats.get(color); if (!m) { m = new THREE.MeshStandardMaterial({ color, roughness: 0.7, side: THREE.DoubleSide, envMapIntensity: 0.2 }); mats.set(color, m); } return m; }
