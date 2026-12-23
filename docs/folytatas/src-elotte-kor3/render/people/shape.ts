/** Testforma: célformák összegzése, ruhák ráillesztése, normálisok. A mértékegység méter. */
import type { Appearance, LifeStage } from '../../core/types';
import { clamp } from '../../core/util';
import { finalMorph } from '../../data/looks';
import { arr, has, META, type PieceRef } from './data';

const AGE: Record<LifeStage, [number, number, number, number, number]> = { // csecsemő, gyerek, fiatal, idős súlya, méretarány
  ujszulott: [1, 0, 0, 0, 0.74], ovodas: [0.5, 0.5, 0, 0, 0.98], kisiskolas: [0.14, 0.86, 0, 0, 0.98], kamasz: [0, 0.38, 0.62, 0, 1], ifjuFelnott: [0, 0, 1, 0, 1], felnott: [0, 0, 0.86, 0.14, 1], idos: [0, 0, 0.3, 0.7, 1] };
const AN = ['baby', 'child', 'young', 'old'];
export interface Shape { P: Float32Array; J: Record<string, [number, number, number]>; height: number; ground: number; head: number; /** egy célforma-egység méterben */ unit: number }
/** Mely célformák milyen erővel. */
export function recipe(a: Appearance, stage: LifeStage, preg: number): Map<string, number> {
  const m = finalMorph(a), belly = m('belly'), g = a.baseBody, [b, c, y, o] = AGE[stage], W = [b, c, y, o], R = new Map<string, number>(), add = (k: string, w: number) => { if (Math.abs(w) > 0.004) R.set(k, (R.get(k) ?? 0) + w); };
  const af = clamp(m('afro'), 0, 1), as = clamp(m('azsia'), 0, 1), s = Math.max(1, af + as), rw: [string, number][] = [['african', af / s], ['asian', as / s], ['caucasian', Math.max(0, 1 - (af + as) / s * Math.min(1, af + as))]]; const rs = rw.reduce((q, x) => q + x[1], 0);
  const fat = clamp(m('fat') * 0.85 + (stage === 'felnott' ? 0.08 : stage === 'idos' ? 0.1 : 0) + (g === 'female' ? -0.26 : -0.16), -1, 1), mus = clamp(m('muscle') * 0.9 + (g === 'male' ? -0.08 : 0.04), -1, 1), ex = Math.max(1, Math.abs(fat) + Math.abs(mus));
  AN.forEach((n, i) => { const w = W[i]; if (!w) return; for (const [r, q] of rw) add(`${r}_${g}_${n}`, (w * q) / rs); const F = Math.abs(fat) / ex, M = Math.abs(mus) / ex; add(`${g}_${n}_average_${fat > 0 ? 'max' : 'min'}`, w * F); add(`${g}_${n}_${mus > 0 ? 'max' : 'min'}_average`, w * M); add(`${g}_${n}_average_average`, w * Math.max(0, 1 - F - M)); });
  const adult = y + o, kid = 1 - adult, pm = (k: string, v: number, lim = 1.2) => { v = clamp(v, -lim, lim); if (v > 0) add(k + '+', v); else if (has('T.' + k + '-')) add(k + '-', -v); };
  if (y) add(`ideal_${g}+`, y * (g === 'female' ? 0.6 : 0.4)); if (g === 'female') { const v = m('chest') * 0.8 + 0.06; for (const [n, w] of [['child', c * 0.5 * adult], ['young', y], ['old', o]] as [string, number][]) if (w) pm('cup_' + n, v * w); } else pm('chestM', (m('chest') + Math.max(0, m('muscle')) * 0.3) * adult);
  const f = 0.6 + 0.4 * adult; // a gyerekarcon finomabb eltérések
  // a kész alaptípusok csak fél erővel hatnak, a csúszkák teljesen
  for (const k in GAIN) { const own = a.morphs[k] ?? 0, v = own + (m(k) - own) * 0.45; if (v) pm(k, v * GAIN[k][v > 0 ? 0 : 1] * f, 6); }
  pm('eyeSize', (g === 'female' ? 0.5 : 0.18) * f); pm('mouthCurve', 0.15); pm('eyeOpen', 0.3 * f); pm('browY', 0.3 * f); pm('browTilt', 0.32 * f); for (const k of ['hRound', 'hSquare', 'hOval', 'hRect', 'hTri', 'hInv', 'hDiamond', 'earPoint']) { const v = clamp(m(k), 0, 1) * f; if (v) add(k + '+', v); }
  if (g === 'female' && y) { pm('jaw', -0.55 * y); pm('chin', -0.35 * y); pm('faceWidth', -0.22 * y); pm('noseWidth', -0.12 * y); pm('noseLen', -0.12 * y); pm('browY', 0.2 * y); pm('neckW', -0.25 * y); pm('cheek', 0.15 * y); pm('lipTop', 0.15 * y); pm('lipBottom', 0.12 * y); } pm('headAge', a.skin.wrinkles * 0.35 * adult);
  const bf = 0.35 + 0.65 * adult; pm('shoulders', (g === 'male' ? -0.05 : -0.6) * adult); pm('waist', (g === 'female' ? -0.3 : -0.12) * adult); pm('arms', (g === 'female' ? -0.25 : -0.2) * adult);
  for (const k in BODY) { const v = m(k); if (v) pm(k, v * BODY[k][v > 0 ? 0 : 1] * bf, 3); } if (belly) pm('belly', belly > 0 ? -belly * 0.8 * bf : -belly * 1.5 * bf, 3); if (preg) add('pregnant+', preg); add('curl', 1 - kid * 0.45);
  // egérrel formált részek
  a.sculpt?.forEach(q => { const k = `${q.v}|${q.r}|${q.m ? 1 : 0}`; q.d.forEach((w, i) => w && R.set('S' + i + '|' + k, (R.get('S' + i + '|' + k) ?? 0) + w * (0.45 + 0.55 * adult))); });
  return R;
}
/** A csúszkák ereje pozitív és negatív irányban: a két végállás jól láthatóan más. */
const GAIN: Record<string, [number, number]> = { faceWidth: [0.75, 0.75], cheek: [1.1, 1.8], cheekFat: [1.1, 1.2], jaw: [0.9, 1.3], chin: [1, 1.6], chinLen: [0.7, 1.1], chinOut: [0.9, 1.1], forehead: [0.4, 0.6], doubleChin: [1, 0.6], eyeDist: [1.2, 1.4], eyeTilt: [2, 2], eyeOpen: [1.7, 2], eyeY: [0.9, 1.7], eyeFold: [2.6, 1], epicanthus: [1.6, 0.8], eyeBag: [1.4, 1.2], eyeSize: [1.7, 1.5], noseLen: [1.7, 1.2], noseWidth: [2.4, 1.7], noseTip: [4, 2.6], noseBridge: [1.9, 2.2], noseTurn: [2, 0.75], noseOut: [1.2, 0.9], nostril: [2.1, 2.2], noseCurve: [1.6, 1.8], mouthWidth: [1.4, 1.3], lipTop: [1.6, 1.3], lipBottom: [1.1, 1.2], mouthY: [0.9, 0.7], mouthCurve: [1.3, 1.5], cupid: [2, 2], earSize: [1, 0.9], earOut: [1.1, 1], earLobe: [1.2, 1.1], browTilt: [1, 0.9], browY: [1, 0.8] };
/** A has célformája fordított: a „plusz” a feszes has. */
const BODY: Record<string, [number, number]> = { shoulders: [1.2, 1.5], waist: [0.9, 0.7], hips: [0.8, 0.6], butt: [1, 0.9], neckW: [0.9, 0.9], arms: [1.1, 1.2], legs: [1, 1.1] };
/** Az egérrel megfogott pont környezete: mely csúcsok, milyen erővel mozdulnak. A szemgolyó és a fogak nem mennek vele. */
const zones = new Map<string, { i: Uint16Array; w: Float32Array; mi: Float32Array }>(); let rigid: Uint8Array | null = null;
function zone(key: string) {
  let z = zones.get(key); if (z) return z; const [v, r, mir] = key.split('|').map(Number), B = arr('base'), R = r * 1000, c = [B[v * 3], B[v * 3 + 1], B[v * 3 + 2]];
  if (!rigid) { rigid = new Uint8Array(META.N); for (const k of ['szem', 'fog']) for (const q of arr<Uint16Array>(META.extra[k].k + '.r')) if (q >= 13380) rigid[q] = 1; for (const k of ['eyeL', 'eyeR', 'head', 'headTop', 'neck']) for (const q of META.joints[k]) if (q >= 13380) rigid[q] = 1; }
  const I: number[] = [], W: number[] = [], MI: number[] = [], fall = (d: number) => (d >= 1 ? 0 : (1 - d * d) ** 2);
  for (let i = 0; i < META.N; i++) { if (rigid[i]) continue; const x = B[i * 3], y = (B[i * 3 + 1] - c[1]) / R, zz = (B[i * 3 + 2] - c[2]) / R; if (Math.abs(y) > 1 || Math.abs(zz) > 1) continue; const a = fall(Math.hypot((x - c[0]) / R, y, zz)), b = mir ? fall(Math.hypot((x + c[0]) / R, y, zz)) : 0; if (a + b < 0.002) continue; const n = Math.max(1, a + b); I.push(i); W.push(a / n); MI.push(b / n); }
  z = { i: Uint16Array.from(I), w: Float32Array.from(W), mi: Float32Array.from(MI) }; zones.set(key, z); return z;
}
export function shape(a: Appearance, stage: LifeStage, preg = 0): Shape {
  const N = META.N, base = arr('base'), P = new Float32Array(N * 3), R = recipe(a, stage, preg); for (let i = 0; i < N * 3; i++) P[i] = base[i];
  for (const [k, w] of R) { if (k[0] === 'S') { const d = +k[1], z = zone(k.slice(3)); for (let j = 0; j < z.i.length; j++) P[z.i[j] * 3 + d] += w * (z.w[j] + z.mi[j] * (d ? 1 : -1)); continue; } if (!has('T.' + k)) continue; const T = arr('T.' + k); if (has('Ti.' + k)) { const I = arr<Uint16Array>('Ti.' + k); for (let i = 0; i < I.length; i++) { const v = I[i] * 3, j = i * 3; P[v] += T[j] * w; P[v + 1] += T[j + 1] * w; P[v + 2] += T[j + 2] * w; } } else for (let i = 0; i < N * 3; i++) P[i] += T[i] * w; }
  const s = 0.0001 * AGE[stage][4] * a.height; let lo = 1e9; for (let i = 0; i < N * 3; i++) P[i] *= s; for (let i = 1; i < 13380 * 3; i += 3) if (P[i] < lo) lo = P[i]; let hi = -1e9; for (let i = 1; i < 13380 * 3; i += 3) { if (P[i] > hi) hi = P[i]; } for (let i = 1; i < N * 3; i += 3) P[i] -= lo;
  const J: Shape['J'] = {}; for (const k in META.joints) { const l = META.joints[k], q: [number, number, number] = [0, 0, 0]; for (const v of l) for (let d = 0; d < 3; d++) q[d] += P[v * 3 + d] / l.length; J[k] = q; } J.hips = [0, 1, 2].map(d => (J.thighL[d] + J.thighR[d]) / 2) as [number, number, number]; return { P, J, unit: s * (0.45 + 0.55 * (AGE[stage][2] + AGE[stage][3])), height: hi - lo, ground: 0, head: hi - lo - J.head[1] };
}
/** Egy ruhadarab, haj stb. ráillesztése a testre. */
export function fit(p: PieceRef, P: Float32Array): Float32Array {
  const r = arr<Uint16Array>(p.k + '.r'), w = arr(p.k + '.w'), o = arr(p.k + '.o'), n = r.length / 3, out = new Float32Array(n * 3), S = p.sc.map((s, d) => (s ? Math.abs(P[s[0] * 3 + d] - P[s[1] * 3 + d]) / s[2] : 0.1) / 1000);
  for (let i = 0; i < n; i++) { const j = i * 3, a = r[j] * 3, b = r[j + 1] * 3, c = r[j + 2] * 3, x = w[j] / 1024, y = w[j + 1] / 1024, z = w[j + 2] / 1024; for (let d = 0; d < 3; d++) out[j + d] = P[a + d] * x + P[b + d] * y + P[c + d] * z + o[j + d] * S[d]; } return out;
}
export function fitDelta(p: PieceRef, D: Float32Array): Float32Array { const r = arr<Uint16Array>(p.k + '.r'), w = arr(p.k + '.w'), n = r.length / 3, out = new Float32Array(n * 3); for (let i = 0; i < n * 3; i += 3) for (let k = 0; k < 3; k++) { const v = r[i + k] * 3, x = w[i + k] / 1024; out[i] += D[v] * x; out[i + 1] += D[v + 1] * x; out[i + 2] += D[v + 2] * x; } return out; }
export function normals(P: Float32Array, idx: ArrayLike<number>, rv: ArrayLike<number>): Float32Array { const N = new Float32Array(P.length); for (let i = 0; i < idx.length; i += 3) { const a = rv[idx[i]] * 3, b = rv[idx[i + 1]] * 3, c = rv[idx[i + 2]] * 3, x1 = P[b] - P[a], y1 = P[b + 1] - P[a + 1], z1 = P[b + 2] - P[a + 2], x2 = P[c] - P[a], y2 = P[c + 1] - P[a + 1], z2 = P[c + 2] - P[a + 2], nx = y1 * z2 - z1 * y2, ny = z1 * x2 - x1 * z2, nz = x1 * y2 - y1 * x2; for (const v of [a, b, c]) { N[v] += nx; N[v + 1] += ny; N[v + 2] += nz; } } for (let i = 0; i < N.length; i += 3) { const l = Math.hypot(N[i], N[i + 1], N[i + 2]) || 1; N[i] /= l; N[i + 1] /= l; N[i + 2] /= l; } return N; }
export const expand = (P: Float32Array, rv: ArrayLike<number>) => { const o = new Float32Array(rv.length * 3); for (let i = 0; i < rv.length; i++) { const v = rv[i] * 3; o[i * 3] = P[v]; o[i * 3 + 1] = P[v + 1]; o[i * 3 + 2] = P[v + 2]; } return o; };
/** Arcmimika célformái (eltérések méterben). */
export function expression(mix: [string, number][], scale: number): Float32Array { const D = new Float32Array(META.N * 3); for (const [k, w] of mix) { const I = arr<Uint16Array>('Ti.' + k), T = arr('T.' + k); for (let i = 0; i < I.length; i++) for (let d = 0; d < 3; d++) D[I[i] * 3 + d] += T[i * 3 + d] * w * scale * 0.0001; } return D; }
