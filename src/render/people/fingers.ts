/** Az ujjak helye a kézen: ezekre kerülnek a gyűrűk. A pontok sorszáma minden alaknál ugyanaz, ezért egyszer kell megkeresni. */
import { arr } from './data';
import type { Shape } from './shape';
export interface Finger { all: number[]; tip: number; root: number[] }
const memo: Record<string, Finger[]> = {};
/** Mutató-, középső, gyűrűs- és kisujj. */
export function fingers(S: Shape, side: 'L' | 'R'): Finger[] {
  if (memo[side]) return memo[side]; const h = S.J['hand' + side], f = S.J['fing' + side], l = Math.hypot(f[0] - h[0], f[1] - h[1], f[2] - h[2]), u = [0, 1, 2].map(k => (f[k] - h[k]) / l), si = arr<Uint8Array>('si'), rv = arr<Uint16Array>('b.rv'), ix = arr<Uint16Array>('b.idx'), bone = side === 'L' ? 9 : 12;
  const T = (i: number) => (S.P[i * 3] - h[0]) * u[0] + (S.P[i * 3 + 1] - h[1]) * u[1] + (S.P[i * 3 + 2] - h[2]) * u[2]; let best: Finger[] = [], small: Finger | null = null; const z = (g: Finger) => g.all.reduce((s, i) => s + S.P[i * 3 + 2], 0) / g.all.length;
  for (let c = 0.75; c < 1.2 && best.length < 4; c += 0.03) { const par = new Map<number, number>(), find = (a: number): number => { let p = par.get(a)!; while (p !== par.get(p)) p = par.get(p)!; par.set(a, p); return p; }; for (let i = 0; i < 13380; i++) if (si[i * 4] === bone && T(i) > l * c) par.set(i, i); for (let i = 0; i < ix.length; i += 3) { const t = [rv[ix[i]], rv[ix[i + 1]], rv[ix[i + 2]]]; for (const [a, b] of [[0, 1], [1, 2]]) if (par.has(t[a]) && par.has(t[b])) par.set(find(t[a]), find(t[b])); }
    const G = new Map<number, number[]>(); for (const i of par.keys()) { const r = find(i); (G.get(r) ?? G.set(r, []).get(r)!).push(i); } const L = [...G.values()].filter(g => g.length > 150).map(all => { const s = [...all].sort((a, b) => T(a) - T(b)); return { all, tip: s[s.length - 1], root: s.slice(0, 10) }; }); if (!small && L.length >= 2) small = L.sort((a, b) => z(a) - z(b))[0]; if (small && L.length >= 3) { const M = L.filter(g => !g.all.includes(small!.tip)); if (M.length >= 3) best = [...M.sort((a, b) => z(b) - z(a)).slice(0, 3), small]; } }
  return (memo[side] = best);
}
/** Gyűrű közepe, iránya, sugara az adott ujjon, és hogy melyik testpontok mozgatják. */
export function ringAt(S: Shape, side: 'L' | 'R', n: number, t = 0.3) {
  const F = fingers(S, side)[n]; if (!F) return null; const P = (i: number) => [S.P[i * 3], S.P[i * 3 + 1], S.P[i * 3 + 2]], a = [0, 0, 0], b = P(F.tip); for (const i of F.root) P(i).forEach((x, k) => (a[k] += x / F.root.length)); const L = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]); let d = b.map((x, k) => (x - a[k]) / L); let c = a, near: number[] = [], r = 0;
  for (let it = 0; it < 4; it++) { near = F.all.filter(i => { const q = P(i); return Math.abs(d[0] * (q[0] - a[0]) + d[1] * (q[1] - a[1]) + d[2] * (q[2] - a[2]) - t * L) < 0.09 * L; }); const lo = [9, 9, 9], hi = [-9, -9, -9]; for (const i of near) P(i).forEach((x, k) => { lo[k] = Math.min(lo[k], x); hi[k] = Math.max(hi[k], x); }); c = lo.map((x, k) => (x + hi[k]) / 2); if (it) break; const e = b.map((x, k) => x - c[k]), m = Math.hypot(e[0], e[1], e[2]); d = e.map(x => x / m); }
  const rs = near.map(i => { const q = P(i).map((x, k) => x - c[k]), s = q[0] * d[0] + q[1] * d[1] + q[2] * d[2]; return Math.hypot(q[0] - s * d[0], q[1] - s * d[1], q[2] - s * d[2]); }).sort((x, y) => x - y); r = rs[Math.floor(rs.length * 0.8)] ?? 0.009; return { c, d, r, near };
}
