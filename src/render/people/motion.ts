/**
 * Mozdulatok. Egy mozdulat a törzs hajlásából és abból áll, HOVÁ érjen a kéz és a láb;
 * a könyök, a térd, a csukló és a váll helyzetét a gép ebből számolja ki.
 */
import * as THREE from 'three';
import type { Pose } from '../../core/types';
import { lerp, smooth } from '../../core/util';
import type { AnimState, Bone } from '../character';

export type V3 = [number, number, number];
/** cs = csípőhöz mérve (testméret szerint), mell = mellkashoz, fej = szájhoz, fold = méterben a padlótól. Az x mindig a test közepétől kifelé nő. */
export type Space = 'cs' | 'mell' | 'fej' | 'fold';
export interface Hand { p: V3; s?: Space; /** ujjak iránya */ f: V3; /** hüvelykujj iránya */ t: V3; /** ujjak zártsága 0–1 */ g?: number; /** merre álljon a könyök */ e?: V3; /** átmenet egy másik helyzetbe */ to?: Hand; k?: number }
export interface Foot { p: V3; /** lábfej dőlése (+ = sarok fent) */ a: number; yaw?: number }
export type Rot = [number, number, number];
export type PoseMap = Partial<Record<Bone, Rot>>;
export interface Motion { r: PoseMap; y?: number; dx?: number; dz?: number; L?: Hand; R?: Hand; FL?: Foot; FR?: Foot; /** gyors, pontos követés kell */ tight?: boolean }
/** Akivel épp ölelkezik vagy csókolózik: távolság, a másik háta és válla, hová érjen a száj. */
export interface Mate { d: number; back: number; sh: number; side: 1 | -1; aim?: V3; /** ennyivel kell lejjebb hajolnia */ drop?: number }
export interface Body { ab: number; /** boka magassága */ ank: number; legL: number; thigh: number; U: number; hipX: number }

const S = Math.sin, C = Math.cos, TAU = Math.PI * 2;
const mix = (a: V3, b: V3, k: number): V3 => [lerp(a[0], b[0], k), lerp(a[1], b[1], k), lerp(a[2], b[2], k)];
const rnd = (n: number) => { const x = S(n * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };
/** 0→1→0 domb az [a,b] felfutással és [c,d] lefutással. */
const hill = (u: number, a: number, b: number, c: number, d: number) => smooth(a, b, u) * (1 - smooth(c, d, u));
const cyc = (t: number, per: number) => { const x = t / per; return x - Math.floor(x); };
/** Körbeérő sima görbe a megadott pontokon át. */
function loop(u: number, K: [number, number][]) {
  u -= Math.floor(u); const n = K.length, at = (i: number): [number, number] => { const q = Math.floor(i / n), k = K[i - q * n]; return [k[0] + q, k[1]]; }; let i = n - 1; for (let j = 0; j < n; j++) if (u >= K[j][0]) i = j; if (u < K[0][0]) i = -1;
  const [a, b, c, d] = [at(i - 1), at(i), at(i + 1), at(i + 2)], h = c[0] - b[0], x = (u - b[0]) / h, m1 = ((c[1] - a[1]) / (c[0] - a[0])) * h, m2 = ((d[1] - b[1]) / (d[0] - b[0])) * h, x2 = x * x, x3 = x2 * x; return (2 * x3 - 3 * x2 + 1) * b[1] + (x3 - 2 * x2 + x) * m1 + (3 * x2 - 2 * x3) * c[1] + (x3 - x2) * m2;
}
// járás: egy láb útja egy teljes lépéspár alatt (0 = sarok földet ér, 0,6 = elrugaszkodás)
const WZ: [number, number][] = [[0, 0.3], [0.15, 0.108], [0.3, -0.085], [0.45, -0.277], [0.6, -0.45], [0.72, -0.27], [0.86, 0.14], [0.95, 0.31]];
const WY: [number, number][] = [[0, 0.018], [0.08, 0], [0.3, 0], [0.42, 0.012], [0.6, 0.115], [0.72, 0.135], [0.84, 0.06], [0.94, 0.045]];
const WA: [number, number][] = [[0, -0.3], [0.08, 0], [0.32, 0], [0.46, 0.22], [0.6, 0.85], [0.72, 0.75], [0.85, 0.05], [0.94, -0.28]];
const RZ: [number, number][] = [[0, 0.2], [0.17, -0.12], [0.34, -0.46], [0.5, -0.42], [0.68, 0.05], [0.85, 0.36], [0.94, 0.3]];
const RY: [number, number][] = [[0, 0.01], [0.15, 0], [0.34, 0.12], [0.5, 0.42], [0.66, 0.36], [0.85, 0.14], [0.94, 0.05]];
const RA: [number, number][] = [[0, -0.1], [0.12, 0], [0.34, 0.9], [0.5, 1.35], [0.68, 0.7], [0.85, -0.05], [0.94, -0.15]];

function gait(ph: number, B: Body, run: boolean): Motion {
  const u = ph / TAU, uL = u, uR = u + 0.5, Z = run ? RZ : WZ, Y = run ? RY : WY, A = run ? RA : WA, x = run ? 0.05 : 0.062, foot = (q: number): Foot => ({ p: [x, loop(q, Y), loop(q, Z)], a: loop(q, A), yaw: run ? 0.03 : 0.09 });
  const sw = C(ph + 0.12), lat = S(ph - 0.1), b = C(ph * 2), arm = (s: number): [Rot, Rot] => { const a = sw * s; return run ? [[a * 0.62 - 0.1, 0, B.ab + 0.06], [-1.55 - a * 0.28, 0, 0]] : [[a * 0.36 + 0.02, 0, B.ab + 0.015], [-0.24 + Math.min(0, a) * 0.32, 0, 0]]; };
  const [aL, fL] = arm(1), [aR, fR] = arm(-1); return { tight: true, y: run ? -0.055 - b * 0.035 : -0.026 - b * 0.016, dx: (run ? 0.008 : 0.02) * lat, FL: foot(uL), FR: foot(uR), r: { hips: [run ? 0.1 : 0.02, -sw * (run ? 0.12 : 0.1), -lat * 0.035], spine: [run ? 0.08 : 0.015, sw * 0.08, lat * 0.03], chest: [0, sw * (run ? 0.14 : 0.1), 0], neck: [run ? -0.06 : 0, -sw * 0.05, 0], head: [run ? -0.08 : 0.01, -sw * 0.03, 0], armL: aL, foreL: fL, armR: [aR[0], 0, -aR[2]], foreR: fR } };
}
const palmDown = (p: V3, s: Space, g = 0.2, f: V3 = [-0.12, -0.12, 1]): Hand => ({ p, s, f, t: [-1, 0.05, 0], g });

/** Nyugalmi testhelyzet. */
export function base(s: AnimState, t: number, ph: number, seed: number, B: Body): Motion {
  const br = S(t * 1.5 + seed), T = t + seed * 7;
  if (s.still && s.stance === 'stand') return { r: { armL: [0.03, 0, B.ab], armR: [0.03, 0, -B.ab], foreL: [-0.17, 0, 0], foreR: [-0.17, 0, 0], thighL: [0, 0.05, 0.02], thighR: [0, -0.05, -0.02] } };
  switch (s.stance) {
    case 'walk': return gait(ph, B, !!s.run);
    case 'sit': { const hy = s.surface / B.U + 0.095, dang = hy - B.legL / B.U * 0.485 > B.ank / B.U + 0.2, ft = (d: number): Foot => ({ p: [0.1, dang ? Math.max(0, hy - B.legL / B.U * 0.5 - B.ank / B.U) : 0, B.thigh / B.U * (dang ? 1 : 0.97) + (dang ? 0 : d)], a: dang ? 0.25 : 0, yaw: 0.14 }); return { r: { hips: [-0.08, 0, 0], spine: [0.07 + br * 0.01, 0, 0], chest: [0.06, S(T * 0.4) * 0.03, 0], neck: [0.03, 0, 0], head: [0.01, S(T * 0.33) * 0.16, 0] }, FL: ft(0.04), FR: ft(-0.02), L: palmDown([0.1, 0.1, 0.27], 'cs', 0.25, [-0.3, -0.25, 0.9]), R: palmDown([0.1, 0.1, 0.25], 'cs', 0.25, [-0.3, -0.25, 0.9]) }; }
    case 'tub': { const L = B.legL / B.U, z = Math.min(L * 0.93, 1.12 / B.U), ft = (d: number): Foot => ({ p: [0.085, d, z - d * 1.6], a: -0.75, yaw: 0.05 }); return { FL: ft(-0.01 + 0.012 * S(T * 0.4)), FR: ft(0.05), r: { hips: [-0.42, 0, 0], spine: [0.1, 0, 0], chest: [0.1 + br * 0.012, 0, 0], armL: [-0.25, 0, 0.5], armR: [-0.25, 0, -0.5], foreL: [-0.75, 0, 0], foreR: [-0.75, 0, 0], head: [0.24, S(T * 0.3) * 0.1, 0] } }; }
    // alvás: hanyatt, a karok a test mellett, nyugodtan
    case 'lie': { const k = seed % 2 > 1 ? 1 : -1; return { r: { chest: [br * 0.014, 0, 0], armL: [0.05, 0, B.ab + 0.07], armR: [0.05, 0, -B.ab - 0.07], foreL: [-0.14, 0, 0], foreR: [-0.14, 0, 0], thighL: [-0.02, 0.12, 0.07], thighR: [-0.02, -0.12, -0.07], shinL: [0.05, 0, 0], shinR: [0.05, 0, 0], footL: [0.5, 0, 0], footR: [0.5, 0, 0], neck: [0.1, 0, 0], head: [0.06, k * 0.3, 0] } }; }
    // gyorsúszás: karkörzés, törzsforgatás, lábtempó, oldalra vett levegő
    case 'swim': { const w = T * 2.7, kick = (o: number) => S(w * 3 + o), arm = (o: number): [Rot, Rot] => { const a = w + o, rec = Math.max(0, S(a)); return [[-Math.PI + a, 0, 0.1 + rec * 0.45], [-0.15 - rec * 1.15 - Math.max(0, -S(a)) * 0.55, 0, 0]]; }; const [aL, fL] = arm(0), [aR, fR] = arm(Math.PI), roll = S(w) * 0.42, air = smooth(0.5, 1, S(w * 0.5 + 0.6)); return { tight: true, r: { hips: [1.5, roll, 0], spine: [-0.06, 0, 0], armL: aL, foreL: fL, armR: [aR[0], 0, -aR[2]], foreR: fR, thighL: [kick(0) * 0.24 - 0.02, 0, 0.03], thighR: [-kick(0) * 0.24 - 0.02, 0, -0.03], shinL: [0.14 + Math.max(0, kick(-0.9)) * 0.35, 0, 0], shinR: [0.14 + Math.max(0, -kick(-0.9)) * 0.35, 0, 0], footL: [0.75, 0, 0], footR: [0.75, 0, 0], neck: [-0.22, air * 0.55, 0], head: [-0.18, air * 0.6, 0] } }; }
  }
  // állás: lélegzés, lassú súlyáthelyezés, néha összekulcsolt kéz
  const low = s.mood < 30 ? 0.12 : 0, w = smooth(-0.35, 0.35, S(T * 0.21)) * 2 - 1, idle = Math.floor(T / 11), m = rnd(idle + 3), fx = Math.max(0.09, B.hipX / B.U - 0.005), M: Motion = { y: -0.008 + br * 0.001, dx: w * 0.015, FL: { p: [fx, 0, w > 0 ? 0 : 0.035], a: 0, yaw: 0.16 }, FR: { p: [fx, 0, w > 0 ? 0.035 : 0], a: 0, yaw: 0.16 }, r: { hips: [0, w * 0.04, -w * 0.035], spine: [br * 0.01 + low, 0, w * 0.03], chest: [low, -w * 0.03, w * 0.012], neck: [low, 0, 0], head: [low, S(t * 0.37 + seed * 3) * 0.2, 0], armL: [0.03 + br * 0.008, 0, B.ab + 0.01], armR: [0.03 + br * 0.008, 0, -B.ab - 0.01], foreL: [-0.2, 0, 0], foreR: [-0.24, 0, 0] } };
  if (s.pose === 'all' && m > 0.62 && s.surface < 0.3) { M.L = { p: [-0.015, 0.05, 0.185], f: [-0.85, -0.45, 0.1], t: [0, 0.2, 1], g: 0.45 }; M.R = { p: [-0.01, 0.075, 0.215], f: [-0.85, -0.45, 0.1], t: [0, 0.3, 1], g: 0.45 }; } return M;
}

/** Adott cselekvés: mi változik a nyugalmi helyzethez képest. sit: ülve; table: asztalnál ül. */
export function act(p: Pose, t: number, seed: number, sit: boolean, table: boolean, B: Body, m?: Mate, W?: V3): Partial<Motion> {
  const w0 = W ?? [0, 0, 0];
  const T = t + seed * 3, desk = 0.79;
  const crouch = (d: number): Partial<Motion> => ({ y: -d, dz: -d * 0.42, FL: { p: [0.12, 0, 0.1], a: 0, yaw: 0.2 }, FR: { p: [0.12, d > 0.25 ? 0.03 : 0, -0.14], a: d > 0.25 ? 0.6 : 0, yaw: 0.2 } });
  switch (p) {
    // W: az a pont, amelyet meg kell érinteni (a figura terében, méterben)
    case 'hasznal': { const [x, y, z] = W ?? [-0.04, 1.16, 0.5], a = S(T * 1.3), b = S(T * 1.9); return { r: { chest: [0.1, 0, 0], head: [clampA(1.45 * B.U - y, 0.3), S(T * 0.9) * 0.08, 0] }, R: { p: [-x + a * 0.05, y + b * 0.045, z - 0.045 + hill(cyc(T, 2.4), 0.2, 0.35, 0.5, 0.7) * 0.02], s: 'fold', f: [-0.1, 0.15, 1], t: [-0.6, 0.8, 0], g: 0.35 + b * 0.15 }, L: palmDown([0.19, Math.min(y, 0.93) + 0.02, z - 0.13], 'fold', 0.25) }; }
    // főzés: a kanál a fazék aljáig ér, a másik kéz a fülét tartja
    case 'foz': { const w = T * 2.4, [x, y, z] = W ?? [-0.05, 0.99, 0.42]; return { r: { spine: [0.05, 0, 0], chest: [0.09, S(w) * 0.02, 0], neck: [0.12, 0, 0], head: [0.26, S(T * 0.5) * 0.06, 0] }, R: { p: [-x + 0.03 + C(w) * 0.022, y + 0.18, z - 0.035 + S(w) * 0.022], s: 'fold', f: [-0.62, -0.3, 0.72], t: [0.16 - C(w) * 0.11, 1, -0.16 - S(w) * 0.11], g: 1, e: [0.8, -1, -0.3] }, L: palmDown([x + 0.135, y + 0.035, z], 'fold', 0.7, [-0.5, -0.1, 0.85]) }; }
    case 'vag': { const [x, y, z] = W ?? [0, 0.93, 0.42], k = Math.abs(S(T * 5)); return { r: { spine: [0.07, 0, 0], chest: [0.1, 0, 0], neck: [0.12, 0, 0], head: [0.3, 0.04, 0] }, R: { p: [-x + 0.05, y + 0.055 + k * 0.03, z - 0.05], s: 'fold', f: [-0.45, -0.5, 0.75], t: [0.1, 0.12 - k * 0.12, 1], g: 1, e: [0.8, -1, -0.3] }, L: { p: [x + 0.075, y + 0.06, z + 0.01], s: 'fold', f: [-0.6, -0.55, 0.55], t: [-0.4, 0.4, 0.8], g: 0.5 } }; }
    // evés: a tányér az asztalon, a villa hegye a tányérba, majd a szájhoz ér
    case 'eszik': { const u = cyc(T, 4.4), k = hill(u, 0.2, 0.4, 0.5, 0.7), dip = hill(u, 0, 0.08, 0.12, 0.2); const up: Hand = { p: [0.115, -0.095, 0.1], s: 'fej', f: [-0.78, 0.5, -0.38], t: [0.25, 0.85, 0.35], g: 0.8 }, f: V3 = [-0.62, -0.62, 0.48], low: Hand = W ? { p: [-w0[0] + 0.095 + S(T * 1.1) * 0.012, w0[1] + 0.115 - dip * 0.018, w0[2] - 0.075], s: 'fold', f, t: [0.1, 0.6, 0.8], g: 0.8, to: up, k } : { p: [0.075, 0.33 - dip * 0.02, 0.3], f: [-0.8, -0.45, 0.35], t: [0.1, 0.75, 0.6], g: 0.8, to: up, k }; return { r: { spine: [0.06 + k * 0.03, 0, 0], chest: [0.08 + k * 0.06, 0, 0], neck: [0.06, 0, 0], head: [lerp(0.24, 0.08, k), 0, 0] }, R: low, L: W ? palmDown([w0[0] + 0.17, w0[1] + 0.02, w0[2] - 0.06], 'fold', 0.25, [-0.65, -0.05, 0.75]) : { p: [0.03, 0.235, 0.31], f: [-0.55, 0.05, 0.85], t: [0.85, 0.05, 0.5], g: 0.3 } }; }
    case 'iszik': { const u = cyc(T, 5.6), k = hill(u, 0.12, 0.3, 0.55, 0.74), tip = hill(u, 0.26, 0.42, 0.5, 0.6); return { r: { chest: [0.02 - tip * 0.03, 0, 0], head: [0.06 - tip * 0.24, 0, 0] }, R: { p: [0.1, 0.31, 0.27], f: [-0.72, 0, 0.7], t: [0, 1, 0], g: 0.75, to: { p: [0.03, -0.052 + tip * 0.012, 0.085], s: 'fej', f: [-0.93, 0.05, 0.36], t: [0.05, 1 - tip * 0.25, -0.2 - tip * 0.6], g: 0.75 }, k } }; }
    case 'gepel': { const ky = W ? w0[1] + 0.03 : desk + 0.025, kz = W ? w0[2] - 0.055 : 0.4, hand = (o: number): Hand => palmDown([0.1 + S(T * 1.7 + o) * 0.015, ky + Math.max(0, S(T * 13 + o)) * 0.006, kz + S(T * 2.3 + o) * 0.012], 'fold', 0.35 + S(T * 15 + o) * 0.12); return { r: { spine: [0.06, 0, 0], chest: [0.06, 0, 0], head: [0.06 + S(T * 0.8) * 0.02, S(T * 0.5) * 0.05, 0] }, L: hand(0), R: hand(2.1) }; }
    case 'ir': return { r: { spine: [0.14, 0, 0], chest: [0.14, 0, 0], neck: [0.1, 0, 0], head: [0.28, -0.08, 0.05] }, R: { p: [0.09 - cyc(T, 5) * 0.09 + S(T * 9) * 0.004, (W ? w0[1] : desk) + 0.03, (W ? w0[2] - 0.02 : 0.36) + S(T * 11) * 0.006], s: 'fold', f: [-0.45, -0.35, 0.8], t: [-0.55, 0.75, 0.2], g: 0.7 }, L: palmDown([0.12, W ? w0[1] + 0.02 : desk, W ? w0[2] - 0.05 : 0.33], 'fold', 0.15, [-0.75, -0.05, 0.6]) };
    case 'zongora': { const ky = (W ? w0[1] : 0.748) + 0.034, kz = (W ? w0[2] : 0.46) - 0.07, hand = (o: number): Hand => palmDown([0.18 + S(T * 0.7 + o) * 0.09 + S(T * 1.9 + o) * 0.02, ky + Math.max(0, S(T * 6.5 + o)) * 0.014, kz], 'fold', 0.42 + S(T * 9 + o) * 0.16, [-0.05, -0.12, 1]); return { r: { hips: [-0.04, 0, 0], spine: [0.06 + S(T * 0.9) * 0.025, 0, S(T * 0.6) * 0.03], chest: [0.05, S(T * 0.8) * 0.04, 0], head: [0.15 + S(T * 1.8) * 0.03, S(T * 0.7) * 0.1, S(T * 0.6) * 0.05] }, L: hand(0), R: hand(2.4) }; }
    case 'fest': { const a = S(T * 1.7), b = S(T * 0.55), dip = hill(cyc(T, 9), 0.8, 0.87, 0.92, 0.99); return { r: { chest: [0.04, -b * 0.05, 0], head: [0.04 + dip * 0.2, S(T * 0.4) * 0.07 + dip * 0.2, S(T * 0.3) * 0.08] }, R: { p: [0.06 + b * 0.1 + a * 0.03, 0.42 + S(T * 0.8) * 0.09 + S(T * 3.4) * 0.018, 0.43], f: [-0.35, -0.1, 0.95], t: [-0.15, 1, 0.15], g: 0.8, to: { p: [-0.05, 0.3, 0.34], f: [-0.8, -0.35, 0.5], t: [0, 0.8, 0.5], g: 0.8 }, k: dip }, L: { p: [0.1, 0.2, 0.27], f: [-0.5, 0.05, 0.85], t: [0.85, 0.1, 0.5], g: 0.55 } }; }
    case 'gitar': { const st = S(T * 7.5), fr = Math.floor(T / 1.8), n = rnd(fr) * 0.16; return { r: { hips: [0, 0, S(T * 1.9) * 0.015], spine: [0.03, 0, 0], chest: [0.03, 0, S(T * 1.9) * 0.02], neck: [0.08, 0, 0], head: [0.16 + S(T * 3.8) * 0.03, 0.22, S(T * 1.9) * 0.05] }, L: { p: [0.3 + n, 0.045 + n * 0.45, 0.165], s: 'mell', f: [-0.35, 0.5, 0.8], t: [-0.3, 0.8, -0.5], g: 0.72, e: [0.5, -1, -0.1] }, R: { p: [0.0, -0.05 + st * 0.05, 0.255], s: 'mell', f: [-0.86, -0.5, -0.05], t: [-0.4, 0.8, 0.35], g: 0.5, e: [1, -0.15, -0.3] } }; }
    case 'beszel': return talk(T, sit, B);
    case 'hallgat': { const nod = hill(cyc(T, 3.7), 0.5, 0.58, 0.62, 0.72) + hill(cyc(T, 3.7), 0.7, 0.76, 0.8, 0.9) * 0.7; return { r: { chest: [0.02, 0, 0], neck: [nod * 0.05, 0, 0], head: [0.02 + nod * 0.12, S(T * 0.6) * 0.04, S(T * 0.45) * 0.07] } }; }
    case 'nevet': { const q = S(T * 10) * hill(cyc(T, 3.4), 0, 0.1, 0.65, 0.85); return { r: { spine: [-0.03 + q * 0.02, 0, 0], chest: [-0.05 + q * 0.035, 0, 0], neck: [-0.06, 0, 0], head: [-0.14 + q * 0.03, 0, 0.07 + S(T * 1.1) * 0.05] }, R: { p: [-0.01, -0.13 + q * 0.008, 0.155], s: 'mell', f: [-0.95, 0.12, 0], t: [0, 1, 0.1], g: 0.25 } }; }
    // ölelés: mellkas mellkashoz ér, egymás válla fölé hajolnak, a karok a másik hátát fogják
    case 'olel': { const q = m ?? NOMATE, w = S(T * 0.9) * 0.025, pat = Math.max(0, S(T * 5)) * hill(cyc(T, 7), 0.5, 0.55, 0.75, 0.8) * 0.03, up = Math.min(1.62 * B.U, q.sh * 0.93), lo = Math.min(1.25 * B.U, q.sh * 0.76); return { dx: -0.035 + w * 0.6, dz: 0.012, FL: { p: [0.1, 0, -0.07], a: 0, yaw: 0.2 }, FR: { p: [0.1, 0, -0.11], a: 0, yaw: 0.2 }, r: { hips: [0.05, 0, 0.02 + w], spine: [0.03, 0, 0.09], chest: [0.05, 0, 0.09], neck: [0.06, 0.1, 0.03], head: [0.1, 0.25, -0.05] }, L: { p: [0.02, up, q.d + q.back * 0.72 + pat], s: 'fold', f: [-0.92, -0.25, -0.35], t: [-0.3, 0.95, 0], g: 0.1, e: [1, -0.1, 0.1] }, R: { p: [0.0, lo + S(T * 0.8) * 0.02, q.d + q.back * 0.7], s: 'fold', f: [-0.94, 0.12, -0.35], t: [0.12, 1, 0], g: 0.1, e: [1, -0.8, 0] } }; }
    // csók: a szájak érnek össze, a fejek ellentétesen dőlnek
    case 'csok': { const q = m ?? NOMATE, D = q.drop ?? 0, up = Math.min(1.5 * B.U, q.sh * 0.98), w = S(T * 1.1) * 0.03; return { FL: { p: [0.1, 0, -0.05], a: 0, yaw: 0.2 }, FR: { p: [0.09, 0, -0.13], a: 0.12, yaw: 0.15 }, r: { hips: [0.02 + D * 0.4, 0, 0], spine: [0.02 + Math.min(0.24, D * 1.6), 0, 0.03], chest: [0.03 + Math.min(0.16, D), 0, 0.03], neck: [Math.max(-0.22, Math.min(0.3, D * 2)), 0, 0.09], head: [-0.06 + Math.max(-0.2, Math.min(0.24, D * 1.8)) + w, 0.04, 0.19 + w] }, ...(D > 0.005 ? { L: { p: [0.03, q.sh * 0.76, q.d + q.back * 0.72], s: 'fold', f: [-0.95, 0.12, -0.32], t: [0.12, 1, 0], g: 0.12, e: [1, -0.7, 0] }, R: { p: [0.05, q.sh * 0.85, q.d + q.back * 0.72], s: 'fold', f: [-0.92, 0.3, -0.32], t: [0.3, 0.95, 0], g: 0.12, e: [1, -0.6, 0] } } : { L: { p: [0.05, up + 0.02, q.d + q.back * 0.5], s: 'fold', f: [-0.8, 0.1, 0.35], t: [-0.2, 0.75, -0.6], g: 0.2, e: [1, -0.15, 0] }, R: { p: [0.1, up - 0.03, q.d + q.back * 0.3], s: 'fold', f: [-0.6, 0.3, 0.7], t: [-0.35, 0.8, -0.45], g: 0.15, e: [1, -0.3, 0] } }) }; }
    // puszi: rövid, az arcra; aki kapja, odafordítja az arcát
    case 'puszi': { const q = m ?? NOMATE, D = q.drop ?? 0, k = hill(cyc(T, 3.4), 0.12, 0.3, 0.6, 0.78); return { FL: { p: [0.1, 0, 0.02], a: 0, yaw: 0.2 }, FR: { p: [0.1, 0, -0.1], a: 0.15 * k, yaw: 0.2 }, r: { hips: [0.02 + D * 0.4 * k, 0, 0], spine: [0.02 + Math.min(0.24, D * 1.6) * k, 0, 0], chest: [0.05 + Math.min(0.16, D) * k, 0, 0], neck: [Math.min(0.3, D * 2) * k, 0, 0.05 * k], head: [0.02, 0.05, 0.1 * k] }, R: { p: [0.17, q.sh * 0.86, q.d - 0.03], s: 'fold', f: [-0.25, 0.3, 0.9], t: [-0.7, 0.7, 0], g: 0.25, e: [1, -0.7, 0] } }; }
    case 'puszitkap': { const D = m?.drop ?? 0; return { r: { hips: [Math.min(0.2, D * 0.5), 0, 0], spine: [0.02 + Math.min(0.35, D), 0, 0], chest: [Math.min(0.2, D * 0.6), 0.05, 0], neck: [0.02, 0.3, 0], head: [0.02 + S(T * 1.2) * 0.02, 0.42, -0.05] } }; }
    // összebújás: egymás mellett, átkarolva, egymás kezét fogva
    case 'osszebuj': { const q = m ?? NOMATE, s = q.side, w = S(T * 0.8) * 0.02, H = sit ? 0.62 : 0.93 * B.U, in_: Hand = { p: [q.d + 0.07, q.sh * (s > 0 ? 0.9 : 0.74), -q.back * 0.92], s: 'fold', f: [0.96, -0.1, 0.25], t: [0.1, 1, 0], g: 0.18, e: [0.6, -0.8, -0.9] }, out: Hand = { p: [-q.d / 2, H + w * 0.3, 0.24], s: 'fold', f: [-0.75, -0.1, 0.55], t: [-0.15, 0.9, 0.4], g: 0.5, e: [0.9, -1, -0.1] }; return { r: { hips: [0, 0, 0], spine: [0.02, 0, -s * (0.05 + w)], chest: [0.02, s * 0.08, -s * 0.07], neck: [0.03, s * 0.08, -s * 0.12], head: [0.08, s * 0.14, -s * (0.2 + w)] }, L: s > 0 ? in_ : out, R: s > 0 ? out : in_ }; }
    case 'integet': { const q = S(T * 7); return { r: { chest: [0.02, 0, -0.03], head: [0.0, 0, 0.07] }, R: { p: [0.3 + q * 0.07, 0.74, 0.16], f: [q * 0.42 - 0.05, 1, 0.05], t: [-1, q * 0.4, 0], g: 0, e: [0.7, -1, 0] } }; }
    case 'olvas': { const k = hill(cyc(T, 9), 0.86, 0.91, 0.94, 0.99); const h: Hand = { p: [0.135, -0.13, 0.3], s: 'mell', f: [-0.3, 0.3, 0.9], t: [0.75, 0.65, -0.1], g: 0.5 }; return { r: { spine: [0.03, 0, 0], chest: [0.03, 0, 0], neck: [0.1, 0, 0], head: [0.24, S(T * 0.9) * 0.05 + k * 0.05, 0] }, L: h, R: { ...h, to: { p: [-0.02, -0.02, 0.33], s: 'mell', f: [-0.8, 0.2, 0.6], t: [0, 1, 0], g: 0.4 }, k } }; }
    case 'ringat': { const w = S(T * 1.7); return { r: { hips: [0, w * 0.1, w * 0.02], chest: [-0.02, w * 0.05, 0], neck: [0.12, 0.08, 0], head: [0.24, 0.24, 0.06] }, L: { p: [-0.02, -0.12, 0.25], s: 'mell', f: [-1, 0.05, 0.2], t: [0.1, 0.35, 1], g: 0.3, e: [1, -0.8, 0] }, R: { p: [-0.07, -0.17, 0.27], s: 'mell', f: [-1, 0.1, 0.15], t: [0.1, 0.35, 1], g: 0.3, e: [1, -0.8, 0] } }; }
    case 'mosakszik': { const a = S(T * 5) * 0.028, [x, y, z] = W ?? [0, 1.0, 0.45]; return { r: { spine: [0.12, 0, 0], chest: [0.14, 0, 0], head: [0.28, 0, 0] }, L: { p: [x + 0.018, y + a * 0.3, z - 0.02 + a], s: 'fold', f: [-0.25, -0.3, 0.9], t: [-0.15, 1, 0.3], g: 0.25 }, R: { p: [-x + 0.02, y - a * 0.3, z - 0.02 - a], s: 'fold', f: [-0.25, -0.3, 0.9], t: [-0.15, 1, 0.3], g: 0.25 } }; }
    // mosogatás: a tányér alja a vízben, a szivacs a tányér lapján köröz
    case 'mosogat': { const w = T * 4.4, [x, y, z] = W ?? [0, 0.87, 0.46], rinse = hill(cyc(T, 9), 0.7, 0.78, 0.9, 0.98), Y0 = y + 0.075 + rinse * 0.07; return { r: { spine: [0.13, 0, 0], chest: [0.15, 0, 0], neck: [0.08, 0, 0], head: [0.28, 0.04, 0] }, L: { p: [x + 0.1, Y0, z - 0.05], s: 'fold', f: [-0.72, -0.05, 0.69], t: [0.05, 1, 0.1], g: 0.55, e: [0.9, -0.8, -0.2] }, R: { p: [-x + 0.005 + C(w) * 0.03 * (1 - rinse), Y0 + 0.055 + S(w) * 0.03 * (1 - rinse), z - 0.045 - C(w) * 0.02], s: 'fold', f: [-0.72, 0.1, 0.55], t: [0.1, 1, 0.1], g: 0.25, e: [0.9, -0.8, -0.2] } }; }
    case 'fogmos': { const a = S(T * 15) * 0.014; return { r: { spine: [0.08, 0, 0], chest: [0.1, 0, 0], head: [0.08, 0.05, 0] }, R: { p: [0.125 + a, -0.03, 0.075], s: 'fej', f: [-0.93, 0.12, -0.2], t: [0.1, 0.95, 0.3], g: 0.85, e: [1, -0.6, 0.1] }, L: palmDown([0.2, W ? w0[1] - 0.07 : 0.83, W ? w0[2] - 0.12 : 0.36], 'fold', 0.25) }; }
    case 'zuhany': { const u = cyc(T, 17), body = hill(u, 0.55, 0.58, 0.88, 0.92), sw = hill(u, 0.72, 0.745, 0.96, 1), w = T * 4.2, hair = (o: number): Hand => ({ p: [0.075 + S(w * 0.5 + o) * 0.012, 0.18 + S(w + o) * 0.03, -0.075 + C(w + o) * 0.045], s: 'fej', f: [-0.45, 0.85, -0.25], t: [0.1, 0.3, -0.95], g: 0.35 + S(w * 2 + o) * 0.15, e: [1, -0.35, 0.35] }), rub: Hand = { p: [-0.19, -0.02 + S(w) * 0.09, 0.09], s: 'mell', f: [-0.95, 0.1, -0.35], t: [0, 1, 0.1], g: 0.3, e: [0.5, -1, 0.6] }, rest: Hand = { p: [0.2, -0.02, 0.1], f: [0, -1, 0.15], t: [0, 0.1, 1], g: 0.1 }; return { r: { chest: [0.02, 0, 0], neck: [0.02, 0, 0], head: [lerp(0.1 + S(w * 0.5) * 0.03, -0.06, body), 0, 0] }, L: { ...hair(0), to: { ...rest, to: rub, k: sw } as Hand, k: body }, R: { ...hair(2.2), to: { ...rub, to: rest, k: sw } as Hand, k: body } }; }
    case 'telefon': { const g = talk(T, sit, B); return { r: { ...g.r, head: [0.03, S(T * 0.5) * 0.1, -0.1] }, L: g.L, R: { p: [0.098, 0.045, -0.055], s: 'fej', f: [-0.12, 0.85, -0.5], t: [0.05, -0.5, -0.85], g: 0.6, e: [0.7, -1, 0.15] } }; }
    // öntözés: a kanna csőre az ágyás fölött
    case 'kertesz': { const w = S(T * 0.9), [x, y, z] = W ?? [0, 0.25, 0.6], gx = -x + 0.06 + w * 0.12, gz = Math.max(0.3, z - 0.24); return { ...crouch(0.05), r: { spine: [0.2, 0, 0], chest: [0.16, w * 0.1, 0], head: [0.26, 0, 0] }, R: { p: [gx, Math.max(0.62 * B.U, y + 0.46), gz], s: 'fold', f: [-0.15, -0.5, 0.85], t: [-0.1, 0.55, 0.85], g: 1 }, L: { p: [0.17, -0.02, 0.2], f: [-0.2, -0.75, 0.6], t: [-0.6, 0.4, 0.6], g: 0.2 } }; }
    // ásás: fél térden, a kisásó lapja belemegy a földbe, majd kiemeli
    case 'as': { const u = cyc(T, 2.6), k = hill(u, 0.04, 0.26, 0.38, 0.6), lift = hill(u, 0.4, 0.6, 0.72, 0.95), [x, y, z] = W ?? [0, 0.21, 0.5], tip = 0.185; const t: V3 = [-0.05, -0.8 + lift * 0.85, 0.6 + lift * 0.3], l = Math.hypot(...t); return { y: -(B.legL / B.U) * 0.42, dz: -0.06, FL: { p: [0.13, 0, 0.22], a: 0, yaw: 0.25 }, FR: { p: [0.1, 0, -0.32], a: 1.25, yaw: 0.1 }, r: { hips: [0.12, 0, 0], spine: [0.26, 0, 0], chest: [0.24, 0.06, 0], neck: [0.02, 0, 0], head: [0.16, 0, 0] }, R: { p: [-x + 0.05, y + (0.8 / l) * tip + 0.03 - k * 0.055 + lift * 0.02, z - (0.6 / l) * tip - 0.05 + k * 0.03], s: 'fold', f: [-0.5, -0.45 - lift * 0.3, 0.6], t, g: 1, e: [0.8, -0.6, -0.5] }, L: palmDown([x + 0.15, y + 0.035, z - 0.08], 'fold', 0.3, [-0.2, -0.35, 0.9]) }; }
    case 'jatszik': { const u = cyc(T, 4.2), k = hill(u, 0.15, 0.35, 0.55, 0.8), y = W ? w0[1] + 0.05 : sit ? desk + 0.05 : 0.42, jz = W ? w0[2] - 0.08 : 0.38; return { ...(sit ? {} : crouch(0.38)), r: { spine: [sit ? 0.1 : 0.2, 0, 0], chest: [sit ? 0.1 : 0.18, -k * 0.08, 0], head: [0.18, S(T * 0.7) * 0.14, 0] }, R: { p: [0.14 - k * 0.16, y + Math.sin(k * Math.PI) * 0.09, jz + k * 0.1], s: 'fold', f: [-0.35, -0.55, 0.8], t: [-0.8, 0.4, 0.3], g: 0.5 }, L: palmDown([0.15, y - (sit ? 0.03 : 0), 0.34], 'fold', 0.3, [-0.6, -0.15, 0.75]) }; }
    case 'suly': { const h = (o: number): Hand => { const k = (S(T * 2.1 + o) + 1) / 2, a = 0.12 + smooth(0, 1, k) * 2.35; return { p: [0.2 - k * 0.02, 0.17 - C(a) * 0.32, 0.03 + S(a) * 0.32], f: [0, -C(a), S(a)], t: [1, 0, 0], g: 1, e: [0.25, -1, -0.5] }; }; return { r: { chest: [-0.03, 0, 0], head: [0, 0, 0] }, L: h(0), R: h(Math.PI) }; }
    case 'torna': return gym(T, B);
    case 'tancol': { const w = T * 4.6, a = S(w), b = S(w / 2), lift = (o: number) => Math.max(0, S(w / 2 + o)) ** 2, v = Math.floor(T / 7) % 3; return { y: -0.045 + Math.abs(a) * 0.022, dx: b * 0.05, FL: { p: [0.15 - lift(0) * 0.03, lift(0) * 0.07, 0.03], a: lift(0) * 0.45, yaw: 0.25 }, FR: { p: [0.15 - lift(Math.PI) * 0.03, lift(Math.PI) * 0.07, 0.03], a: lift(Math.PI) * 0.45, yaw: 0.25 }, r: { hips: [0, b * 0.25, -b * 0.08], spine: [0, -b * 0.16, b * 0.09], chest: [0.02, -b * 0.14, b * 0.04], head: [0.03 + a * 0.05, b * 0.12, a * 0.05] }, L: v === 2 ? { p: [0.26 + a * 0.04, 0.72 + a * 0.05, 0.12], f: [-0.1, 1, 0.1], t: [-0.4, 0, -0.8], g: 0.2 } : { p: [0.22 + b * 0.05, 0.26 + a * 0.06, 0.26 + b * 0.06], f: [-0.45, 0.35, 0.85], t: [-0.2, 1, -0.1], g: 0.6 }, R: { p: [0.22 - b * 0.05, 0.26 - a * 0.06, 0.26 - b * 0.06], f: [-0.45, 0.35, 0.85], t: [-0.2, 1, -0.1], g: 0.6 } }; }
    case 'fut': return gait(T * 8.6, B, true);
    // hit
    case 'ima': return { r: { chest: [0.03, 0, 0], neck: [0.12, 0, 0], head: [0.26 + S(T * 0.6) * 0.015, 0, 0] }, L: PRAY, R: PRAY };
    case 'terdel': return { ...knees(B), r: { chest: [0.05, 0, 0], neck: [0.12, 0, 0], head: [0.28, 0, 0] }, L: PRAY, R: PRAY };
    case 'keresztvet': { const u = cyc(T, 6.5), P: Hand[] = [{ p: [-0.005, 0.105, 0.075], s: 'fej', f: [-0.6, 0.62, -0.5], t: [0.55, 0.75, 0.2], g: 0.55 }, { p: [-0.01, -0.2, 0.17], s: 'mell', f: [-0.85, -0.1, -0.35], t: [0, 0.9, 0.2], g: 0.55 }, { p: [0.12, 0.05, 0.13], s: 'mell', f: [-0.6, 0.45, -0.6], t: [0.5, 0.8, 0.2], g: 0.55, e: [1, -0.8, 0] }, { p: [-0.14, 0.05, 0.13], s: 'mell', f: [-0.9, 0.2, -0.35], t: [0.1, 1, 0.1], g: 0.55 }], n = Math.min(3, Math.floor(u * 6)), k = smooth(0.1, 0.8, u * 6 - n); const h: Hand = u < 0.667 ? { ...(n ? P[n - 1] : PRAY), to: P[n], k } : { ...P[3], to: PRAY, k: smooth(0.667, 0.78, u) }; return { r: { neck: [0.06, 0, 0], head: [0.1 + smooth(0.6, 0.8, u) * hill(u, 0.6, 0.78, 0.92, 1) * 0.2, 0, 0] }, R: h, L: { p: [0, -0.08, 0.17], s: 'mell', f: [-0.9, 0.35, 0], t: [0, 1, 0.1], g: 0.15 } }; }
    case 'gyertya': { const u = cyc(T, 8), k = hill(u, 0.1, 0.3, 0.75, 0.95); return { r: { spine: [k * 0.06, 0, 0], chest: [0.04 + k * 0.08, 0, 0], neck: [0.05, 0, 0], head: [0.12, 0, 0] }, R: { p: [0.05, 0.27, 0.27], f: [-0.7, 0.1, 0.7], t: [0, 1, 0.1], g: 0.8, to: { p: [-0.01, 1.06, 0.5], s: 'fold', f: [-0.4, 0, 0.9], t: [0, 1, 0.25], g: 0.8 }, k }, L: { p: [0, -0.06, 0.17], s: 'mell', f: [-0.9, 0.35, 0], t: [0, 1, 0.1], g: 0.15 } }; }
    case 'ikon': { const u = cyc(T, 7), k = hill(u, 0.15, 0.4, 0.6, 0.85); return { r: { hips: [k * 0.22, 0, 0], spine: [k * 0.3, 0, 0], chest: [0.03 + k * 0.26, 0, 0], neck: [0.05, 0, 0], head: [0.12 + k * 0.05, 0, 0] }, dz: -k * 0.05, L: PRAY, R: PRAY }; }
    case 'aldas': { const u = cyc(T, 7), a = hill(u, 0.1, 0.2, 0.3, 0.4), b = hill(u, 0.4, 0.5, 0.6, 0.7) - hill(u, 0.6, 0.68, 0.75, 0.85); return { r: { chest: [0.02, 0, 0], head: [0.06, 0, 0] }, R: { p: [0.1 + b * 0.09, 0.55 - a * 0.14, 0.42], f: [-0.1, 0.95, 0.3], t: [-1, 0, 0.1], g: 0.3 }, L: { p: [0.0, -0.05, 0.18], s: 'mell', f: [-0.9, 0.3, 0], t: [0, 1, 0.1], g: 0.15 } }; }
    case 'pap': return { r: { chest: [0, 0, 0], head: [0.06, S(T * 0.5) * 0.08, 0] }, L: { p: [0.26, 0.42 + S(T * 0.7) * 0.02, 0.28], f: [0.05, 0.75, 0.65], t: [-0.4, 0.4, -0.8], g: 0.12 }, R: { p: [0.26, 0.42 + S(T * 0.7) * 0.02, 0.28], f: [0.05, 0.75, 0.65], t: [-0.4, 0.4, -0.8], g: 0.12 } };
    default: return {};
  }
}
const clampA = (v: number, m: number) => Math.max(-m, Math.min(m, v * 0.5));
const NOMATE: Mate = { d: 0.3, back: 0.12, sh: 1.36, side: 1 };
const PRAY: Hand = { p: [0.027, 0.07, 0.215], s: 'mell', f: [-0.05, 0.9, 0.35], t: [0, 0.36, -0.93], g: -0.25, e: [0.75, -1, -0.1] };
const knees = (B: Body): Partial<Motion> => ({ y: -(B.legL / B.U) * 0.485, dz: 0, FL: { p: [0.1, 0.0, -0.4], a: 1.35 }, FR: { p: [0.1, 0.0, -0.4], a: 1.35 } });

/** Beszéd közbeni kézmozdulatok, véletlen sorrendben. */
function talk(T: number, sit: boolean, B: Body): Partial<Motion> & { r: PoseMap } {
  const per = 2.3, i = Math.floor(T / per), beat = S(T * 5.2) * 0.02, dy = sit ? 0.02 : 0, G = (h: number, o: number): Hand | undefined => { switch (Math.floor(h * 7)) {
    case 0: return { p: [0.19 + o * 0.02, 0.27 + dy + beat, 0.31], f: [0.12, 0.22, 1], t: [0.95, 0.35, 0], g: 0.18 };
    case 1: return { p: [0.1, 0.32 + dy + beat * 1.6, 0.32], f: [-0.25, 0.2, 0.95], t: [-0.1, 1, -0.15], g: 0.2 };
    case 2: return { p: [0.02, 0, 0.145], s: 'mell', f: [-0.92, 0.32, 0], t: [0, 1, 0.1], g: 0.15 };
    case 3: return { p: [0.25, 0.33 + dy + beat, 0.25], f: [0.35, 0.4, 0.85], t: [0.6, 0.75, -0.2], g: 0.15 };
    case 4: return { p: [0.12, 0.44 + dy + beat, 0.29], f: [-0.2, 0.75, 0.6], t: [-0.55, 0.5, -0.6], g: 0.5 };
    default: return undefined; } };
  const h = rnd(i), two = rnd(i + 0.5) > 0.6, R = G(h, 0), L = two ? G(h, 1) : G(rnd(i + 40) * 0.9 + 0.3, 1); void B;
  return { r: { spine: [0.02, 0, 0], chest: [0.03 + beat * 0.5, S(T * 0.7) * 0.05, 0], neck: [0, 0, 0], head: [S(T * 2.6) * 0.035 + 0.02, S(T * 0.9) * 0.08, S(T * 1.2) * 0.05] }, ...(R ? { R } : {}), ...(L ? { L } : {}) };
}
/** Reggeli torna: karemelés, guggolás, oldalhajlítás, lábujjérintés. */
function gym(T: number, B: Body): Partial<Motion> {
  const n = Math.floor(T / 9) % 4, k = (1 - C(T * 2.1)) / 2, wide: Partial<Motion> = { FL: { p: [0.17, 0, 0], a: 0, yaw: 0.2 }, FR: { p: [0.17, 0, 0], a: 0, yaw: 0.2 }, y: -0.02 };
  if (n === 0) return { ...wide, r: { head: [-0.08 * k, 0, 0], armL: [0, 0, B.ab + k * 2.75], armR: [0, 0, -B.ab - k * 2.75], foreL: [-0.08, 0, 0], foreR: [-0.08, 0, 0] } };
  if (n === 1) return { ...wide, y: -0.02 - k * 0.36, dz: -k * 0.13, r: { hips: [k * 0.35, 0, 0], spine: [k * 0.18, 0, 0], head: [-k * 0.3, 0, 0], armL: [-1.5 * k, 0, B.ab * (1 - k)], armR: [-1.5 * k, 0, -B.ab * (1 - k)], foreL: [-0.08, 0, 0], foreR: [-0.08, 0, 0] } };
  if (n === 2) { const q = S(T * 1.05); return { ...wide, dx: -q * 0.03, r: { hips: [0, 0, 0], spine: [0, 0, -q * 0.26], chest: [0, 0, -q * 0.24], head: [0, 0, -q * 0.1], armL: q < 0 ? [0, 0, B.ab + -q * 2.8] : [0, 0, B.ab], armR: q > 0 ? [0, 0, -B.ab - q * 2.8] : [0, 0, -B.ab], foreL: [-0.2, 0, 0], foreR: [-0.2, 0, 0] } }; }
  return { ...wide, dz: -k * 0.12, r: { hips: [k * 0.95, 0, 0], spine: [k * 0.5, 0, 0], chest: [k * 0.35, 0, 0], head: [k * 0.2, 0, 0], armL: [-2.9 + k * 1.3, 0, 0.12], armR: [-2.9 + k * 1.3, 0, -0.12], foreL: [-0.06, 0, 0], foreR: [-0.06, 0, 0] } };
}

// ---- a test kiszámítása ----
const PAR: Record<Bone, Bone | null> = { hips: null, spine: 'hips', chest: 'spine', neck: 'chest', head: 'neck', clavL: 'chest', clavR: 'chest', armL: 'clavL', foreL: 'armL', handL: 'foreL', armR: 'clavR', foreR: 'armR', handR: 'foreR', thighL: 'hips', shinL: 'thighL', footL: 'shinL', thighR: 'hips', shinR: 'thighR', footR: 'shinR' };
const ORDER: Bone[] = ['hips', 'spine', 'chest', 'neck', 'head', 'clavL', 'clavR', 'armL', 'foreL', 'handL', 'armR', 'foreR', 'handR', 'thighL', 'shinL', 'footL', 'thighR', 'shinR', 'footR'];
type Q = THREE.Quaternion; const v3 = (a: ArrayLike<number>) => new THREE.Vector3(a[0], a[1], a[2]), EU = new THREE.Euler(), M4 = new THREE.Matrix4();
const basis = (x: THREE.Vector3, y: THREE.Vector3): Q => { const z = x.clone().cross(y); return new THREE.Quaternion().setFromRotationMatrix(M4.makeBasis(x, y, z)); };
const ortho = (v: THREE.Vector3, n: THREE.Vector3) => v.addScaledVector(n, -v.dot(n)).normalize();
/** ujj- és hüvelykirányból a kéz állása: y = hüvelyk, z = ujjak */
const handBasis = (f: THREE.Vector3, t: THREE.Vector3): Q => { const z = f.clone().normalize(), y = ortho(t.clone(), z), x = y.clone().cross(z); return new THREE.Quaternion().setFromRotationMatrix(M4.makeBasis(x, y, z)); };

export class Rig {
  private off = {} as Record<Bone, THREE.Vector3>; private W = {} as Record<Bone, Q>; private G = {} as Record<Bone, Q>; private P = {} as Record<Bone, THREE.Vector3>; local = {} as Record<Bone, Q>;
  private mouth: THREE.Vector3; private hand0 = {} as Record<'L' | 'R', Q>; private gripOff = {} as Record<'L' | 'R', THREE.Vector3>; private legs0 = {} as Record<'L' | 'R', { th: Q; sh: Q }>; body: Body; private hipY: number;
  /** J: csontpontok; align: hogyan áll a csont egyenes, lógó végtagnál */
  constructor(J: Record<string, V3>, private align: Record<Bone, Q>, private U: number, headScale: number, ab: number, legY: number) {
    for (const b of ORDER) { const p = PAR[b]; this.off[b] = p ? v3(J[b]).sub(v3(J[p])) : new THREE.Vector3(); this.W[b] = new THREE.Quaternion(); this.G[b] = new THREE.Quaternion(); this.P[b] = new THREE.Vector3(); this.local[b] = new THREE.Quaternion(); }
    this.mouth = v3(J.eyeL).add(v3(J.eyeR)).multiplyScalar(0.5).sub(v3(J.head)).add(new THREE.Vector3(0, -0.066 * headScale, 0.022 * headScale)); this.hipY = legY;
    for (const s of ['L', 'R'] as const) {
      const a = align[`hand${s}`], w = v3(J['hand' + s]), t0 = v3(J['idx' + s]).sub(v3(J['pin' + s])).applyQuaternion(a), f0 = new THREE.Vector3(0, -1, 0); const B0 = handBasis(f0, t0); this.hand0[s] = B0.clone().invert(); const n0 = new THREE.Vector3(s === 'R' ? 1 : -1, 0, 0).applyQuaternion(B0); this.gripOff[s] = v3(J['idx' + s]).add(v3(J['pin' + s])).multiplyScalar(0.5).sub(w).applyQuaternion(a).multiplyScalar(0.95).addScaledVector(n0, 0.026 * U);
      const rest = (b: Bone, c: Bone) => { const d = this.off[c].clone().applyQuaternion(align[b]).normalize().negate(); return basis(ortho(new THREE.Vector3(1, 0, 0), d), d).invert(); }; this.legs0[s] = { th: rest(`thigh${s}`, `shin${s}`), sh: rest(`shin${s}`, `foot${s}`) };
    }
    const th = this.off.shinL.length(), sh = this.off.footL.length(); this.body = { ab, ank: J.footL[1], legL: th + sh, thigh: th, U, hipX: Math.abs(J.thighL[0]) };
  }
  /** A fogás középpontja és állása a kézcsonthoz képest (ide kerülnek a kézben tartott tárgyak). */
  grip(s: 'L' | 'R') { const inv = this.align[`hand${s}`].clone().invert(); return { p: this.gripOff[s].clone().applyQuaternion(inv), q: inv.multiply(this.hand0[s].clone().invert()) }; }
  private put(b: Bone) { const p = PAR[b]; this.W[b].copy(this.G[b]).multiply(this.align[b]); if (p) this.P[b].copy(this.off[b]).applyQuaternion(this.W[p]).add(this.P[p]); }
  private place(h: Hand, sg: number, hip: THREE.Vector3): { p: THREE.Vector3; q: Q; e: THREE.Vector3; g: number } {
    const U = this.U, p = new THREE.Vector3(h.p[0] * sg, h.p[1], h.p[2]), f = new THREE.Vector3(h.f[0] * sg, h.f[1], h.f[2]), t = new THREE.Vector3(h.t[0] * sg, h.t[1], h.t[2]), e = h.e ? new THREE.Vector3(h.e[0] * sg, h.e[1], h.e[2]) : new THREE.Vector3(0.45 * sg, -1, -0.35), s = h.s ?? 'cs'; let q = handBasis(f, t); if (s === 'fold') p.y -= this.lift;
    if (s === 'cs') p.multiplyScalar(U).add(new THREE.Vector3(0, hip.y, hip.z)); else if (s === 'mell' || s === 'fej') { const b = s === 'mell' ? 'chest' : 'head'; p.multiplyScalar(U).applyQuaternion(this.G[b]).add(s === 'mell' ? new THREE.Vector3(0, 0.04 * U, 0.02 * U).applyQuaternion(this.W.chest).add(this.P.chest) : this.mouth.clone().applyQuaternion(this.W.head).add(this.P.head)); q = this.G[b].clone().multiply(q); }
    let g = h.g ?? 0; if (h.to && h.k) { const o = this.place(h.to, sg, hip); p.lerp(o.p, h.k); q.slerp(o.q, h.k); e.lerp(o.e, h.k); g = lerp(g, o.g, h.k); } return { p, q, e, g };
  }
  /** a száj helye a figura terében, az utolsó számítás szerint */
  mouthAt() { return this.mouth.clone().applyQuaternion(this.W.head).add(this.P.head); }
  g = { L: 0, R: 0 }; /** a talaj szintje a figura alatt (pl. zuhanytálca) */ lift = 0;
  /** Kiszámolja minden csont helyi elfordulását; a csípő helyét adja vissza. */
  solve(M: Motion, hipY: number, hipsQ?: Q): THREE.Vector3 {
    const U = this.U, G = this.G, hip = new THREE.Vector3((M.dx ?? 0) * U, hipY, (M.dz ?? 0) * U); this.P.hips.copy(hip); this.g.L = M.L ? 0 : 0.05; this.g.R = M.R ? 0 : 0.05;
    for (const b of ORDER) { const r = M.r[b], p = PAR[b]; this.local[b].setFromEuler(r ? EU.set(r[0], r[1], r[2], b.startsWith('arm') ? 'ZXY' : 'XYZ') : EU.set(0, 0, 0)); if (b === 'hips' && hipsQ) this.local[b].copy(hipsQ); if (p) G[b].copy(G[p]).multiply(this.local[b]); else G[b].copy(this.local[b]); this.put(b); }
    for (const s of ['L', 'R'] as const) { const sg = s === 'L' ? 1 : -1; const h = M[s]; if (h) this.arm(s, sg, h, hip); const f = M[s === 'L' ? 'FL' : 'FR']; if (f) this.leg(s, sg, f); }
    return hip;
  }
  private rel(b: Bone) { this.local[b].copy(G0.copy(this.G[PAR[b]!]).invert()).multiply(this.G[b]); }
  private bend(from: THREE.Vector3, to: THREE.Vector3, a: number, b: number, pole: THREE.Vector3) { const d = to.clone().sub(from), l = d.length(), D = Math.min((a + b) * 0.997, Math.max(Math.abs(a - b) * 1.05 + 0.02, l)); d.divideScalar(l || 1); const n = ortho(pole.clone(), d), c = Math.max(-1, Math.min(1, (a * a + D * D - b * b) / (2 * a * D))), sn = Math.sqrt(1 - c * c), mid = d.clone().multiplyScalar(a * c).addScaledVector(n, a * sn), end = d.clone().multiplyScalar(D); return { d, n, u: mid.clone().normalize(), v: end.sub(mid).normalize() }; }
  private arm(s: 'L' | 'R', sg: number, h: Hand, hip: THREE.Vector3) {
    const G = this.G, cl = `clav${s}` as Bone, a = `arm${s}` as Bone, f = `fore${s}` as Bone, w = `hand${s}` as Bone, o = this.place(h, sg, hip); this.g[s] = o.g; const wrist = o.p.clone().sub(this.gripOff[s].clone().applyQuaternion(o.q.clone().multiply(this.hand0[s])));
    // a váll is mozdul, ha magasra vagy messzire nyúl
    const d0 = wrist.clone().sub(this.P[a]).applyQuaternion(G0.copy(G.chest).invert()), up = smooth(-0.05, 0.5, d0.y / this.U) * 0.42, fw = smooth(0.3, 0.55, d0.z / this.U) * 0.2; this.local[cl].setFromEuler(EU.set(0, -fw * sg, up * sg, 'XYZ')); G[cl].copy(G.chest).multiply(this.local[cl]); this.put(cl); this.put(a);
    const L1 = this.off[f].length(), L2 = this.off[w].length(), B = this.bend(this.P[a], wrist, L1, L2, o.e), x = B.d.clone().cross(B.n).normalize(); G[a].copy(basis(x, B.u.clone().negate())); G[f].copy(basis(x, B.v.clone().negate()));
    G[w].copy(o.q).multiply(this.hand0[s]); const r = G[f].clone().invert().multiply(G[w]); if (r.w < 0) r.set(-r.x, -r.y, -r.z, -r.w); let tw = 2 * Math.atan2(r.y, r.w); if (tw > Math.PI) tw -= TAU; if (tw < -Math.PI) tw += TAU; const tl = Math.max(-1.9, Math.min(1.9, tw)); const swing = r.clone().multiply(new THREE.Quaternion().setFromAxisAngle(Y, -tw)), ang = 2 * Math.acos(Math.min(1, Math.abs(swing.w))); if (ang > 1.35) swing.slerp(ID, 1 - 1.35 / ang);
    // a csukló elfordulását nagyrészt az alkar végzi, mint a valóságban
    G[a].multiply(new THREE.Quaternion().setFromAxisAngle(Y, tl * 0.12)); G[w].copy(G[f]).multiply(swing).multiply(new THREE.Quaternion().setFromAxisAngle(Y, tl)); G[f].multiply(new THREE.Quaternion().setFromAxisAngle(Y, tl * 0.62)); this.rel(a); this.rel(f); this.rel(w);
  }
  private leg(s: 'L' | 'R', sg: number, F: Foot) {
    const G = this.G, t = `thigh${s}` as Bone, k = `shin${s}` as Bone, f = `foot${s}` as Bone, U = this.U, yaw = (F.yaw ?? 0) * sg, R = this.legs0[s]; const ank = new THREE.Vector3(F.p[0] * sg * U, this.body.ank + F.p[1] * U, F.p[2] * U); // a lábujj körül gördül
    const B = this.bend(this.P[t], ank, this.off[k].length(), this.off[f].length(), new THREE.Vector3(S(yaw) * 1.2, 0.12, 1)), x = B.n.clone().cross(B.d).normalize(); G[t].copy(basis(x, B.u.clone().negate())).multiply(R.th); G[k].copy(basis(x, B.v.clone().negate())).multiply(R.sh); G[f].setFromEuler(EU.set(F.a, yaw, 0, 'YXZ')); this.rel(t); this.rel(k); this.rel(f);
  }
}
const G0 = new THREE.Quaternion(), ID = new THREE.Quaternion(), Y = new THREE.Vector3(0, 1, 0);
