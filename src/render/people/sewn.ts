/** Saját szabású ruhák: a test felszínéből és szabásvonalakból épülnek, így minden alakra jól állnak. A darabok leírása: src/data/wardrobe.ts */
import * as THREE from 'three';
import { clamp, lerp } from '../../core/util';
import type { Cut, SewnPart } from '../../data/wardrobe';
import type { Fine } from './clothes';
import type { Shape } from './shape';

const sm = (a: number, b: number, t: number) => { const k = clamp((t - a) / (b - a)); return k * k * (3 - 2 * k); };
type V = [number, number, number];
const SH: V = [1.68, 5.25, 0.15], EL: V = [3.13, 3.49, 0.13], WR: V = [4.31, 2.45, 1.76];
/** Hol van a pont a kar mentén (0 váll, 1 könyök, 2 csukló), és milyen messze a kar tengelyétől. */
export function armAt(x: number, y: number, z: number): [t: number, d: number] {
  const a = Math.abs(x); let bt = 0, bd = 99; for (const [k, p, q] of [[0, SH, EL], [1, EL, WR]] as [number, V, V][]) { const dx = q[0] - p[0], dy = q[1] - p[1], dz = q[2] - p[2], L = dx * dx + dy * dy + dz * dz; let t = ((a - p[0]) * dx + (y - p[1]) * dy + (z - p[2]) * dz) / L; t = k ? Math.max(0, Math.min(1.5, t)) : clamp(t); const d = Math.hypot(a - p[0] - dx * t, y - p[1] - dy * t, z - p[2] - dz * t); if (d < bd) { bd = d; bt = k + t; } } return [bt, bd];
}
const isArm = (a: number, y: number, d: number) => a > 1.62 + 0.16 * sm(4.9, 3.4, y) && d < 0.95 && y > 0.9;
/** Szabásvonalak az alaptest rajzán (deciméter): pozitív, ahol van anyag. */
export function cutFn(c: Cut): (x: number, y: number, z: number) => number {
  return (x, y, z) => {
    const a = Math.abs(x); let v = 9;
    if (c.top !== undefined) v = Math.min(v, c.top - y);
    if (c.hem !== undefined) v = Math.min(v, y - (c.hem + (c.curve ?? 0) * sm(0.2, 1.7, a)));
    if (c.leg !== undefined && y < 0.6) v = Math.min(v, y - (c.leg + (c.legSide ?? 0) * sm(0.25, 1.85, a)));
    if (c.sleeve !== undefined) { const [t, d] = armAt(x, y, z); if (isArm(a, y, d)) v = c.sleeve < 0.02 ? Math.min(v, 1.62 - a) : Math.min(v, (c.sleeve - t) * 2.28); }
    if (c.side !== undefined) v = Math.min(v, y < 3.2 ? 2.35 - a : c.side - 0.3 * sm(3.4, 5.2, y) - a);
    const f = z > 0.12, n = c.neck; if (n) {
      if (n === 'garbo') v = Math.min(v, 6.28 + (f ? 0.02 : 0.2) - y); else if (n === 'kerek') v = Math.min(v, 5.42 + 0.34 * sm(0.45, -0.35, z) + 0.8 * sm(0.3, 0.85, a) + 4 * sm(0.9, 1.25, a) - y);
      else if (n === 'bo') v = Math.min(v, 5.1 + 0.5 * sm(0.3, -0.35, z) + 1.0 * sm(0.5, 1.15, a) + 4 * sm(1.1, 1.4, a) - y); else if (n === 'hajo') v = Math.min(v, 5.36 + 0.2 * sm(0.3, -0.3, z) + 0.16 * sm(0.2, 1.2, a) + 4 * sm(1.12, 1.35, a) - y);
      else if (n === 'v') v = Math.min(v, (f ? 4.35 + 1.42 * Math.min(1, a / 0.82) : 5.5) + 4 * sm(0.82, 1.2, a) - y); else if (n === 'negyzet') v = Math.min(v, Math.max(4.52 + 0.06 * Math.cos(a * 2) - y, Math.min(a - 0.92, 1.0)) + (f ? 0 : 0.35));
      else if (n === 'pant') v = Math.min(v, Math.max((f ? 4.42 : 3.85) + 0.18 * sm(0.35, 0.9, a) - 0.12 * sm(1.1, 1.6, a) - y, 0.085 - Math.abs(a - 0.98))); else if (n === 'szelespant') v = Math.min(v, Math.max((f ? 4.42 : 4.2) + 0.1 * sm(0.4, 0.9, a) - y, 0.24 - Math.abs(a - 0.98)));
      else if (n === 'valltalan') v = Math.min(v, 4.52 - 0.14 * sm(1, 2.4, a) - y); else if (n === 'nyakpant') v = Math.min(v, Math.max((f ? 3.95 : 3.4) - y, f || y > 5.3 ? 0.62 - 0.32 * sm(4.1, 5.5, y) - Math.abs(a - (0.72 - 0.42 * sm(4.4, 5.6, y))) : -1, 0) || (f ? 3.95 : 3.4) - y, y > 5.98 ? 5.98 - y : 9);
      else if (n === 'magasnyak') v = Math.min(v, 5.95 - y);
    }
    if (c.open !== undefined && z > 0.05 && y < 6.6) v = Math.min(v, a - (c.open + (c.openTop ?? 0) * sm(3.4, 5.7, y) + (c.openLow ?? 0) * sm(2.6, -1, y)));
    if (c.band) { const w = c.band === 'gallér' ? (n === 'v' && f ? 1.15 * sm(4.75, 5.05, y) : f ? 0.72 : 0.62) : c.band === 'kihajto' ? (f ? 0.95 * sm(2.3, 4.3, y) * (1 - 0.35 * sm(4.4, 4.6, y) * (1 - sm(4.6, 4.85, y))) + 0.05 : 0.7) : (f ? 0.75 : 1.25); v = Math.min(v, w - v); if (y < (c.band === 'kihajto' ? 2.35 : 4.2)) v = -1; }
    if (c.shoe) { const top = y < -5 ? 9 : -9; v = c.shoe === 'mokaszin' ? Math.min(-7.25 - y, Math.max(-7.55 - y - 0.1 * sm(0.2, 0.9, z), (z - 0.75) * 1.1)) : c.shoe === 'hegyes' ? Math.max(-8.0 - y, (z - 1.25) * 1.1, Math.min(0.055 - Math.abs(y + 7.72 + 0.12 * z), 0.35 - z)) : c.shoe === 'pantos' ? Math.max(-7.92 - y + 0.2 * sm(0, -0.5, z), (z - 1.2) * 1.1, 0.09 - Math.abs(z - 0.72)) : c.shoe === 'szandal' ? Math.max(0.17 - Math.abs(z - 1.4), Math.min(0.07 - Math.abs(y + 7.45), 1.2 - z), Math.min(0.06 - Math.abs(z - 0.45 - (y + 8) * 0.2), 9)) : c.shoe === 'papucs' ? z - 0.45 : -6.35 - y; v = Math.min(v, top); if (c.shoe === 'papucs') v = Math.min(v, -7.2 - y); }
    return v;
  };
}
// ---- a test keresztmetszetei ----
const AN = 40, YN = 56;
export interface Body { y0: number; dy: number; cz: Float32Array; R: Float32Array; L: Float32Array }
/** Törzs és lábak közös körvonala magasságonként; L-ben a láb is benne van. */
export function sections(S: Shape, si: Uint8Array): Body {
  const J = S.J, y0 = J.footL[1] - 0.02 * S.unit, top = J.neck[1] + 0.05, dy = (top - y0) / (YN - 1), P = S.P, cz = new Float32Array(YN), R = new Float32Array(YN * AN), L = new Float32Array(YN * AN), mn = new Float32Array(YN).fill(9), mx = new Float32Array(YN).fill(-9), cat = (i: number) => { const b = si[i * 4]; return b < 7 && b !== 4 ? 1 : b >= 13 ? 2 : 0; };
  for (let i = 0; i < 13380; i++) { const c = cat(i); if (!c) continue; const j = Math.round((P[i * 3 + 1] - y0) / dy); if (j < 0 || j >= YN) continue; const z = P[i * 3 + 2]; if (z < mn[j]) mn[j] = z; if (z > mx[j]) mx[j] = z; } for (let j = 0; j < YN; j++) cz[j] = mx[j] > -9 ? (mn[j] + mx[j]) / 2 : j ? cz[j - 1] : J.hips[2]; for (let k = 0; k < 6; k++) for (let j = 1; j < YN - 1; j++) cz[j] = (cz[j - 1] + cz[j] * 2 + cz[j + 1]) / 4;
  for (let i = 0; i < 13380; i++) { const c = cat(i); if (!c) continue; const f = (P[i * 3 + 1] - y0) / dy, x = P[i * 3]; for (const j of [Math.floor(f), Math.ceil(f)]) { if (j < 0 || j >= YN) continue; const z = P[i * 3 + 2] - cz[j], r = Math.hypot(x, z), a = ((Math.atan2(x, z) / (Math.PI * 2) + 1) % 1) * AN; for (const k of [Math.floor(a), Math.floor(a) + 1]) { const q = j * AN + (k % AN); if (c === 1 || f * dy + y0 > J.thighL[1] - 0.1 * S.unit) R[q] = Math.max(R[q], r); L[q] = Math.max(L[q], r); } } }
  for (const T of [R, L]) for (let j = 0; j < YN; j++) for (let k = 0; k < AN; k++) if (!T[j * AN + k]) { let s = 0, n = 0; for (let e = 1; e < 6 && !n; e++) for (const q of [k - e, k + e]) { const u = T[j * AN + ((q + AN) % AN)]; if (u) { s += u; n++; } } T[j * AN + k] = n ? s / n : j ? T[(j - 1) * AN + k] : 0.08; }
  return { y0, dy, cz, R, L };
}
const at = (T: Float32Array, B: Body, a: number, y: number) => { const f = clamp((y - B.y0) / B.dy, 0, YN - 1.001), j = f | 0, v = f - j, g = ((a / (Math.PI * 2) + 2) % 1) * AN, k = g | 0, u = g - k, k1 = k % AN, k2 = (k + 1) % AN; return lerp(lerp(T[j * AN + k1], T[j * AN + k2], u), lerp(T[(j + 1) * AN + k1], T[(j + 1) * AN + k2], u), v); };
export const zAt = (B: Body, y: number) => { const f = clamp((y - B.y0) / B.dy, 0, YN - 1.001), j = f | 0; return lerp(B.cz[j], B.cz[j + 1], f - j); };
export const bodyAt = (B: Body, a: number, y: number) => at(B.R, B, a, y);
/** Ahogyan az anyag a legszélesebb pontról lefelé esik. */
function hang(T: Float32Array, B: Body, from: number, drop: number) { const H = T.slice(), j1 = Math.min(YN - 1, Math.round((from - B.y0) / B.dy)); for (let j = j1 - 1; j >= 0; j--) for (let k = 0; k < AN; k++) H[j * AN + k] = Math.max(H[j * AN + k], H[(j + 1) * AN + k] - drop * B.dy); for (let r = 0; r < 3; r++) { const o = H.slice(); for (let j = 0; j < YN; j++) for (let k = 0; k < AN; k++) { const q = j * AN + k; H[q] = Math.max(T[q], (o[q] * 2 + o[j * AN + ((k + 1) % AN)] + o[j * AN + ((k + AN - 1) % AN)]) / 4); } } return H; }
const norm = (x: number, y: number, z: number): V => { const l = Math.hypot(x, y, z) || 1; return [x / l, y / l, z / l]; }, X3 = (a: V, b: V): V => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
export interface Sewn { p: Float32Array; aF: Float32Array; rib: Float32Array; alt?: Float32Array }
const wn = (x: number, y: number) => Math.sin(x * 3.1 + Math.sin(y * 2.3 + x) * 1.6) * 0.5 + Math.sin(y * 4.7 + Math.sin(x * 5.1) * 1.2) * 0.5;
/** A testhez simuló háló kitágítása a szabásnak megfelelően. */
export function sew(part: SewnPart, F: Fine, p: Float32Array, n: Float32Array, S: Shape, B: Body): Sewn {
  const J = S.J as unknown as Record<string, V>, U = S.height / 1.72, N = F.n, aF = new Float32Array(N * 4), alt = new Float32Array(N * 4), rib = new Float32Array(N), c = part.cut, e0 = (part.ease ?? 0.004) * U, loose = part.loose ?? 0, H = hang(B.R, B, J.chest[1] + 0.14 * U, part.drop ?? 0.32), sl = part.sleeve ?? [e0 / U, e0 / U, e0 / U], lg = part.leg, cuff = part.rib ?? 0, puff = part.puffer ?? 0;
  const seg = (s: string, a: string, b: string, d: string) => { const p0 = J[a + s], p1 = J[b + s], p2 = J[d + s]; return [p0, p1, p2] as V[]; }, frame = (d: V, s: number): [V, V] => { const f: V = Math.abs(d[2]) > 0.95 ? [0, 1, 0] : [0, 0, 1], u = norm(...X3(d, f)), w = norm(...X3(u, d)); return [[u[0] * s, u[1] * s, u[2] * s], w]; };
  const limb = { armL: seg('L', 'arm', 'fore', 'hand'), armR: seg('R', 'arm', 'fore', 'hand'), legL: seg('L', 'thigh', 'shin', 'foot'), legR: seg('R', 'thigh', 'shin', 'foot') }, len = (a: V, b: V) => Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]);
  /** Legközelebbi pont a végtag tengelyén. */
  const on = (L: V[], x: number, y: number, z: number, out: boolean) => { let r: { t: number; c: V; d: V; s: number } | null = null, bd = 9; let acc = 0; for (let k = 0; k < 2; k++) { const a = L[k], b = L[k + 1], l = len(a, b), d: V = [(b[0] - a[0]) / l, (b[1] - a[1]) / l, (b[2] - a[2]) / l], q = (x - a[0]) * d[0] + (y - a[1]) * d[1] + (z - a[2]) * d[2], g = k ? Math.max(0, out ? q : Math.min(l, q)) : Math.max(out ? -9 : 0, Math.min(l, q)), C: V = [a[0] + d[0] * g, a[1] + d[1] * g, a[2] + d[2] * g], D = Math.hypot(x - C[0], y - C[1], z - C[2]); if (D < bd - 1e-5) { bd = D; r = { t: k + g / l, c: C, d, s: acc + g }; } acc += l; } return r!; };
  if (c.shoe) { const g0 = Math.min(...[0, 1].map(() => 0)), lo = g0; for (let i = 0; i < N; i++) { const a = i * 3, L = p[a] >= 0, f = J[L ? 'footL' : 'footR']; const z = p[a + 2] - f[2], top = c.shoe === 'belelt' ? sm(-7.0, -6.35, F.pos[a + 1]) : 0; let e = e0 * (1 + 0.12 * top); for (let d = 0; d < 3; d++) p[a + d] += n[a + d] * e; const toe = sm(0.1 * U, 0.215 * U, z); if (c.shoe === 'hegyes') { const mid = f[0] + (L ? 1 : -1) * 0.03 * U * 0; p[a] = lerp(p[a], mid + (p[a] - mid) * 0.35 + (L ? 0.012 : -0.012) * U, toe * 0.8); p[a + 2] += toe * 0.028 * U; } if (p[a + 1] < lo + 0.002) p[a + 1] = lo + 0.002; aF[i * 4] = n[a]; aF[i * 4 + 1] = n[a + 2]; aF[i * 4 + 2] = p[a + 1] / U + z; aF[i * 4 + 3] = 1; } return { p, aF, rib }; }
  for (let i = 0; i < N; i++) {
    const a = i * 3, x = p[a], y = p[a + 1], z = p[a + 2], bx = F.pos[a], by = F.pos[a + 1]; let wa = 0, wl = 0; for (let k = 0; k < 4; k++) { const b = F.si[i * 4 + k], w = F.sw[i * 4 + k] / 255; if (b >= 7 && b <= 12) wa += w; else if (b >= 13) wl += w; }
    const L = x >= 0, sg = L ? 1 : -1; let dx = 0, dy = 0, dz = 0, F4: number[] = [], A4: number[] = []; const wt = Math.max(0, 1 - wa - wl);
    { // törzs
      const cz = zAt(B, y), ox = x, oz = z - cz, r = Math.hypot(ox, oz) || 1e-4, ang = Math.atan2(ox, oz), up = sm(4.75, 5.3, by), rb = cuff && c.hem !== undefined ? sm(c.hem + cuff, c.hem + cuff * 0.5, by) : 0; let e = e0 * (1 - rb * (part.ribTight ?? 0.7)); if (c.neck === 'garbo') e = lerp(e, 0.004 * U + (by > 5.55 ? 0.0055 * U * Math.max(0, Math.sin((by - 5.55) * 4.6)) : 0), sm(5.2, 5.7, by));
      const hg = at(H, B, ang, y), tr = r + e + Math.max(0, hg - r) * loose * (1 - rb * 0.6) + (part.waist ? -Math.max(0, hg - r) * loose * part.waist * Math.exp(-(((by - 1.7) / 0.7) ** 2)) : 0) + (part.flare ?? 0) * U * sm(1.9, c.hem ?? 0, by) ** 1.3; const fold = part.wrinkle ? part.wrinkle * U * wn(ang * 2.2, by * 0.9) * (1 - up) : 0, q = puff ? puff * U * Math.abs(Math.sin((by - (c.hem ?? 0)) * Math.PI / 0.92)) ** 0.6 : 0, rr = tr + fold + q - r, k = 1 - up;
      dx += wt * ((ox / r) * rr * k + n[a] * (e + q) * up); dy += wt * n[a + 1] * (e + q) * up; dz += wt * ((oz / r) * rr * k + n[a + 2] * (e + q) * up); F4 = [ox / r, oz / r, y, 0]; A4 = F4; rib[i] = Math.max(rib[i], rb * wt);
    }
    if (wa > 0.01) { const o = on(L ? limb.armL : limb.armR, x, y, z, true), vx = x - o.c[0], vy = y - o.c[1], vz = z - o.c[2], r = Math.hypot(vx, vy, vz) || 1e-4, t = o.t, end = c.sleeve ?? 2, rb = part.cuff ? sm(end - part.cuff, end - part.cuff * 0.6, t) : 0, prof = t < 1 ? lerp(sl[0], sl[1], sm(0, 1, t)) : lerp(sl[1], sl[2], sm(1, 1.75, t)), e = lerp(prof, 0.003, rb) * U + (part.wrinkle ?? 0) * U * wn(t * 5, Math.atan2(vx, vz) * 1.5) * sm(0.3, 0.8, t) * (1 - rb) + (puff ? puff * U * Math.abs(Math.sin(t * 7.2)) ** 0.6 * (1 - rb) : 0) - (t > 1.6 && loose ? 0 : 0); const near = sm(-0.05, 0.3, t); dx += wa * lerp(n[a] * e, (vx / r) * e, near); dy += wa * (lerp(n[a + 1] * e, (vy / r) * e, near) - (part.droop ?? 0) * U * sm(0.4, end, t) * (vy < 0 ? 1 : 0.15)); dz += wa * lerp(n[a + 2] * e, (vz / r) * e, near);
      { const [u, w] = frame(o.d, sg), q4 = [(vx * u[0] + vy * u[1] + vz * u[2]) / r, (vx * w[0] + vy * w[1] + vz * w[2]) / r, o.s, 2]; if (wa > 0.5) F4 = q4; else A4 = q4; } rib[i] = Math.max(rib[i], rb * wa); }
    if (wl > 0.01) { const o = on(L ? limb.legL : limb.legR, x, y, z, true), vx = x - o.c[0], vz = z - o.c[2], r = Math.hypot(vx, vz) || 1e-4, t = o.t, k = sm(0.02, 0.4, t); let R = r + e0 * 0.8; if (lg) { const T = (t < 1 ? lerp(lg[0], lg[1], sm(0.15, 1, t)) : lerp(lg[1], lg[2], sm(1, 1.95, t))) * U; R = Math.max(R, lerp(R, T, k * (0.86 + 0.14 * sm(-0.6, 0.6, (vx * sg) / r)))); } const cre = part.crease && t > 0.12 ? part.crease * U * (Math.exp(-(((Math.atan2(vx, vz)) / 0.16) ** 2)) + Math.exp(-(((Math.abs(Math.atan2(vx, vz)) - Math.PI) / 0.16) ** 2))) : 0, rb = part.legCuff ? sm(part.legCuff + 0.05, part.legCuff, by) : 0; const fold = lg ? (part.wrinkle ?? 0.0022) * U * wn(Math.atan2(vx, vz) * 1.7, t * 5) * k : 0, q = puff ? puff * 0.8 * U * Math.abs(Math.sin(t * 8)) ** 0.6 : 0; let e = R + cre + fold + q - r; if (rb) e = lerp(e, 0.004 * U, rb); let nx = x + (vx / r) * e; if (L ? nx < 0.0015 : nx > -0.0015) nx = sg * 0.0015; dx += wl * (nx - x); dz += wl * (vz / r) * e; if (part.long && t > 1.6) dy -= wl * part.long * U * sm(1.6, 1.95, t);
      if (c.leg !== undefined) { const q4 = [(vx * sg) / r, vz / r, y, 1]; if (wl > 0.5) F4 = q4; else A4 = q4; } rib[i] = Math.max(rib[i], rb * wl); }
    p[a] += dx; p[a + 1] += dy; p[a + 2] += dz; const f = i * 4; aF[f] = F4[0]; aF[f + 1] = F4[1]; aF[f + 2] = F4[2] / U; aF[f + 3] = F4[3]; for (let k = 0; k < 4; k++) alt[f + k] = A4[k] / (k === 2 ? U : 1); void bx;
  }
  return { p, aF, rib, alt };
}
/** A testrészek határán lévő háromszögek egységes mintahelyet kapnak: a pontok ott megkettőződnek. */
export function unseam(g: THREE.BufferGeometry, alt: Float32Array) {
  const F = g.attributes.aF.array, ix = g.index!.array as Uint32Array, n = F.length / 4, dup = new Map<number, number>(), src: number[] = [], out = Uint32Array.from(ix), fv: number[] = [];
  for (let i = 0; i < ix.length; i += 3) { const t = [ix[i], ix[i + 1], ix[i + 2]], w = t.map(v => F[v * 4 + 3]); if (w[0] === w[1] && w[1] === w[2]) continue; const m = w[0] === w[1] || w[0] === w[2] ? w[0] : w[1]; t.forEach((v, k) => { if (w[k] === m || alt[v * 4 + 3] !== m) return; let d = dup.get(v); if (d === undefined) { d = n + src.length; dup.set(v, d); src.push(v); fv.push(alt[v * 4], alt[v * 4 + 1], alt[v * 4 + 2], m); } out[i + k] = d; }); }
  if (!src.length) return; for (const k of Object.keys(g.attributes)) { const a = g.attributes[k] as THREE.BufferAttribute, s = a.itemSize, C = a.array.constructor as new (n: number) => Float32Array, b = new C((n + src.length) * s); b.set(a.array as Float32Array); src.forEach((v, i) => { for (let d = 0; d < s; d++) b[(n + i) * s + d] = k === 'aF' ? fv[i * 4 + d] : a.array[v * s + d]; }); g.setAttribute(k, new THREE.BufferAttribute(b, s, a.normalized)); } g.setIndex(new THREE.BufferAttribute(out, 1));
}
/** Összetartozó pontok az illesztéseknél, hogy a felület árnyékolása ott is folyamatos legyen. */
const welds = new WeakMap<Fine, Int32Array>();
export function smoothNormals(F: Fine, p: Float32Array, idx: ArrayLike<number>): Float32Array { let W = welds.get(F); if (!W) { W = new Int32Array(F.n); const m = new Map<string, number>(); for (let i = 0; i < F.n; i++) { const k = [0, 1, 2].map(d => Math.round(F.pos[i * 3 + d] * 2000)).join(); const v = m.get(k); if (v === undefined) { m.set(k, i); W[i] = i; } else W[i] = v; } welds.set(F, W); }
  const o = new Float32Array(F.n * 3); for (let i = 0; i < idx.length; i += 3) { const a = idx[i], b = idx[i + 1], c = idx[i + 2], ux = p[b * 3] - p[a * 3], uy = p[b * 3 + 1] - p[a * 3 + 1], uz = p[b * 3 + 2] - p[a * 3 + 2], vx = p[c * 3] - p[a * 3], vy = p[c * 3 + 1] - p[a * 3 + 1], vz = p[c * 3 + 2] - p[a * 3 + 2], x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx; for (const q of [a, b, c]) { const w = W[q] * 3; o[w] += x; o[w + 1] += y; o[w + 2] += z; } }
  for (let i = 0; i < F.n; i++) { const w = W[i] * 3, l = Math.hypot(o[w], o[w + 1], o[w + 2]) || 1; if (W[i] === i) { o[w] /= l; o[w + 1] /= l; o[w + 2] /= l; } else for (let d = 0; d < 3; d++) o[i * 3 + d] = o[w + d]; } return o; }
/** Kész háló anyaghoz: szín, szegély, testrész-adatok, csontok. */
export class Mesher {
  p: number[] = []; n: number[] = []; f: number[] = []; rib: number[] = []; cut: number[] = []; si: number[] = []; sw: number[] = []; ix: number[] = [];
  v(p: V, n: V, f: number[], cut: number, bones: [number, number][], rib = 0) { this.p.push(...p); this.n.push(...n); this.f.push(...f); this.cut.push(cut); this.rib.push(rib); const b = [...bones].sort((a, c) => c[1] - a[1]).slice(0, 4), t = b.reduce((s, q) => s + q[1], 0) || 1; for (let k = 0; k < 4; k++) { this.si.push(b[k]?.[0] ?? 0); this.sw.push(b[k] ? b[k][1] / t : 0); } return this.p.length / 3 - 1; }
  grid(R: number, C: number, at: number, wrap = true) { for (let i = 0; i < R - 1; i++) for (let j = 0; j < C - (wrap ? 0 : 1); j++) { const a = at + i * C + j, b = at + i * C + ((j + 1) % C), c = a + C, d = b + C; this.ix.push(a, c, b, b, c, d); } }
  done(c0: number[], c1: number[], c2 = c1, normals = true) { const g = new THREE.BufferGeometry(), N = this.p.length / 3, t = new Float32Array(N * 3), w = new Float32Array(N * 3), c = new Float32Array(N * 4); for (let i = 0; i < N; i++) { t.set(c0, i * 3); w.set(c1, i * 3); c[i * 4] = this.cut[i]; c.set(c2, i * 4 + 1); } g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('aTint', new THREE.BufferAttribute(t, 3)); g.setAttribute('aTwo', new THREE.BufferAttribute(w, 3)); g.setAttribute('aCut', new THREE.BufferAttribute(c, 4)); g.setAttribute('aF', new THREE.Float32BufferAttribute(this.f, 4)); g.setAttribute('aRib', new THREE.Float32BufferAttribute(this.rib, 1)); g.setAttribute('skinIndex', new THREE.Uint16BufferAttribute(this.si, 4)); g.setAttribute('skinWeight', new THREE.Float32BufferAttribute(this.sw, 4)); g.setIndex(this.ix); if (normals) g.computeVertexNormals(); return g; }
}
export interface Skirt { top: number; hem: number; flare: number; folds?: number; depth?: number; tight?: number; tiers?: number; slit?: number; open?: number; ease?: number; band?: boolean; sharp?: boolean; from?: number; mermaid?: number }
const HIP = 0, THL = 13, SHL = 14, THR = 16, SHR = 17;
/** Szoknyarész gyűrűkből: a derékról a csípőn át esik, redőkkel. Magasságok a testmagasság arányában (1 = derék … 0 = talp). */
export function skirt(o: Skirt, S: Shape, B: Body, c0: number[], c1: number[], c2: number[]): THREE.BufferGeometry {
  const J = S.J as unknown as Record<string, V>, U = S.height / 1.72, M = new Mesher(), foot = J.footL[1] - 0.075 * U, waist = J.spine[1] + 0.045 * U, yy = (k: number) => foot + (waist - foot) * k, y1 = yy(o.top), y0 = yy(o.hem), R = 34, C = (o.folds ?? 0) > 22 ? 168 : 112, hip = J.thighL[1], H = hang(B.L, B, hip + 0.1 * U, o.tight ? 0.3 : 0), op = o.open ?? 0, th = J.thighL[1], kn = J.shinL[1];
  for (let i = 0; i < R; i++) {
    const t = i / (R - 1), y = lerp(y1, y0, t), d = Math.max(0, (hip + 0.06 * U - y) / U), cz = zAt(B, Math.max(y, hip - 0.12 * U)), tier = o.tiers ? Math.floor(t * o.tiers * 0.999) : 0, tl = o.tiers ? t * o.tiers - tier : t;
    for (let j = 0; j < C; j++) {
      const f = j / C, a = (op ? op + f * (Math.PI * 2 - 2 * op) * (C / (C - 1)) : f * Math.PI * 2), ca = Math.cos(a), sa = Math.sin(a); let r = at(H, B, a, y) + (o.ease ?? 0.006) * U; if (o.tight) { const s = Math.min(1, d * 4); r = lerp(r, Math.max(r * 0.985, Math.hypot(sa * 0.165, ca * 0.12) * U), s * 0.75); }
      const below = sm(0, 0.5, d + 0.1 * t); r += o.flare * U * d + (o.tiers ? 0.03 * U * tier + 0.022 * U * tl : 0) + (o.mermaid ? o.mermaid * U * sm(0.72, 1, t) ** 1.4 : 0);
      if (o.folds) { const ph = a * o.folds + Math.sin(a * 3) * (o.sharp ? 0 : 0.9), w = o.sharp ? Math.abs(((ph / Math.PI) % 2 + 2) % 2 - 1) * 2 - 1 : Math.sin(ph); r += (o.depth ?? 0.012) * U * w * (o.sharp ? sm(0, 0.18, t) : o.tiers ? 0.35 + tl : below); }
      let x = sa * r, z = cz + ca * r; const sl = o.slit && t > 1 - o.slit ? Math.max(0, 0.13 * (t - 1 + o.slit) / o.slit - Math.abs(Math.atan2(Math.sin(a - 0.62), Math.cos(a - 0.62)))) : 0;
      const s = clamp(x / (0.11 * U) * 0.5 + 0.5), wh = 1 - sm(th + 0.07 * U, th - 0.24 * U, y) * 0.94, ws = sm(kn + 0.06 * U, kn - 0.16 * U, y) * (o.tight ? 0.75 : 0.42), wl = 1 - wh;
      M.v([x, y, z], [sa, 0, ca], [sa, ca, y / U, 0], sl > 0 ? -1 : Math.min(0.05, ((1 - t) * (y1 - y0)) / U * 0.2 + 0.0002, op ? 0.0002 + Math.min(j, C - 1 - j) * 0.001 : 1), [[HIP, wh], [THL, wl * s * (1 - ws)], [SHL, wl * s * ws], [THR, wl * (1 - s) * (1 - ws)], [SHR, wl * (1 - s) * ws]]);
    }
  }
  M.grid(R, C, 0, !op); return fixWrap(M.done(c0, c1, c2), R, C, !op);
}
function fixWrap(g: THREE.BufferGeometry, R: number, C: number, wrap: boolean) { void R; void C; void wrap; return g; }
/** Öv, derékpánt csattal. */
export function belt(S: Shape, B: Body, y: number, h: number, off: number, c: number[], metal: number[] | null, geo?: (a: number) => number): THREE.BufferGeometry[] {
  const U = S.height / 1.72, M = new Mesher(), C = 72, J = S.J as unknown as Record<string, V>, yy = y; const rr = (a: number, dy: number) => Math.max(at(B.R, B, a, yy + dy), geo?.(a) ?? 0) + off * U; for (let i = 0; i < 4; i++) for (let j = 0; j < C; j++) { const a = (j / C) * Math.PI * 2, dy = (i / 3 - 0.5) * h * U, r = rr(a, 0) - (i === 0 || i === 3 ? 0.002 * U : 0); M.v([Math.sin(a) * r, yy + dy, zAt(B, yy) + Math.cos(a) * r], [Math.sin(a), 0, Math.cos(a)], [Math.sin(a), Math.cos(a), yy / U, 0], 1, [[HIP, sm(J.spine[1] + 0.09 * U, J.spine[1] - 0.02 * U, yy)], [1, sm(J.spine[1] - 0.05 * U, J.spine[1] + 0.06 * U, yy)]]); } M.grid(4, C, 0); const o = [M.done(c, c)]; if (metal) { const K = new Mesher(), z = zAt(B, yy) + rr(0, 0) + 0.002 * U, w = h * U * 0.72, q: V[] = []; for (const [k, s] of [[1, 1], [0.66, 1]] as number[][]) for (let i = 0; i < 24; i++) { const a = (i / 24) * 6.2832, c4 = Math.sign(Math.cos(a)) * Math.abs(Math.cos(a)) ** 0.45, s4 = Math.sign(Math.sin(a)) * Math.abs(Math.sin(a)) ** 0.45; q.push([c4 * w * k * s, yy + s4 * w * 0.82 * k, z]); } for (const v of q) K.v(v, [0, 0, 1], [0, 1, 0, 0], 1, [[HIP, 0.7], [1, 0.3]]); for (let i = 0; i < 24; i++) { const a = i, b = (i + 1) % 24; K.ix.push(a, b, a + 24, b, b + 24, a + 24); } o.push(K.done(metal, metal)); } return o;
}

/** Cipőtalp a lábfej körvonalából. */
export function sole(S: Shape, si: Uint8Array, h: number, point: boolean, c: number[], platform = 0): THREE.BufferGeometry { const J = S.J as unknown as Record<string, V>, U = S.height / 1.72, M = new Mesher(), P = S.P, C = 40; void platform;
  for (const [s, bone] of [['L', 15], ['R', 18]] as [string, number][]) { const f = J['foot' + s], sg = s === 'L' ? 1 : -1, y1 = 0.028 * U, R = new Float32Array(C); let zc = 0, xc = 0, k = 0; for (let i = 0; i < 13380; i++) { if (P[i * 3 + 1] > y1 || P[i * 3] * sg < 0 || si[i * 4] < 13) continue; zc += P[i * 3 + 2]; xc += P[i * 3]; k++; } zc /= k; xc /= k; void f;
    for (let i = 0; i < 13380; i++) { if (P[i * 3 + 1] > y1 || P[i * 3] * sg < 0 || si[i * 4] < 13) continue; const x = P[i * 3] - xc, z = P[i * 3 + 2] - zc, a = Math.round((Math.atan2(x, z) / 6.28318 + 1) * C) % C; R[a] = Math.max(R[a], Math.hypot(x, z)); } for (let r = 0; r < 2; r++) { const o = R.slice(); for (let q = 0; q < C; q++) R[q] = Math.max(o[q] || 0, 0) ? (o[(q + 1) % C] + o[q] * 2 + o[(q + C - 1) % C]) / 4 : (o[(q + 1) % C] + o[(q + C - 1) % C]) / 2; }
    const at = M.p.length / 3, rows: [number, number][] = [[0, 0.9], [0, 0.98], [h * 0.3, 1.03], [h, 1.03], [h, 0.8]]; for (const [y, w] of rows) for (let q = 0; q < C; q++) { const a = (q / C) * 6.28318, r = (R[q] + 0.005 * U) * w; let x = Math.sin(a) * r, z = Math.cos(a) * r; if (point) { const t = sm(0.045 * U, 0.125 * U, z); x = lerp(x, x * 0.35 + sg * 0.004 * U, t * 0.8); z += t * 0.03 * U; } M.v([xc + x, y * U + 0.0005, zc + z], [Math.sin(a), 0, Math.cos(a)], [Math.sin(a), Math.cos(a), y, 1], 1, [[bone, 1]]); } M.grid(rows.length, C, at); const c0 = M.v([xc, 0.0005, zc], [0, -1, 0], [0, 1, 0, 1], 1, [[bone, 1]]); for (let q = 0; q < C; q++) M.ix.push(at + q, c0, at + ((q + 1) % C)); }
  return M.done(c, c); }
