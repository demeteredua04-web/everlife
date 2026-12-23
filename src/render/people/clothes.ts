/** Mely ruhához milyen darabok tartoznak, és melyik réteg van felül. A „testre simuló” ruhák a test segédfelületéből készülnek, sima vágással. */
import type { Appearance, Outfit } from '../../core/types';
import { clamp } from '../../core/util';
import { isYoung, YOUNG } from '../../data/looks';
import { isSkirt, SEWING, UNDER, type SewnPart, type SkirtPart } from '../../data/wardrobe';
import { cutFn } from './sewn';
import { arr, has, META, type PieceRef } from './data';
import { fit } from './shape';

/** rank: a nagyobb van kívül */
interface Layer { id: string; colors: string[]; rank: number }
export interface Wear extends Layer { ref: PieceRef; order: number; puff: number; shoe: boolean }
export interface Tight extends Layer { cut: (x: number, y: number, z: number) => number; puff: number; tex: string | null; sew?: SewnPart; pat?: string; sheer?: number; trim?: boolean }
export interface SkirtWear extends Layer { part: SkirtPart; pat?: string }
const sm = (a: number, b: number, t: number) => { const k = clamp((t - a) / (b - a)); return k * k * (3 - 2 * k); };
// a helyek az alaptest rajzán értendők, deciméterben (y: talp -8,3 … fejtető 8,4)
const leg = (rise: number) => (x: number, y: number) => y - (-0.95 + rise * sm(0.25, 1.75, Math.abs(x)));
const sock = (top: number) => () => ({ cut: (_x: number, y: number) => top - y, puff: 0.0016, tex: 'pulover_x0' });
const side = (a: number, y: number, w: number) => (y < 3.1 ? 2.35 - a : w - 0.3 * sm(3.4, 5.2, y) - a);
const T: Record<string, (f: boolean) => Omit<Tight, 'id' | 'colors' | 'rank'>> = {
  alul: () => ({ cut: (x, y) => Math.min(leg(0.55)(x, y), 0.95 - y), puff: 0.0012, tex: null }),
  mellresz: () => ({ cut: (x, y, z) => { const a = Math.abs(x); return Math.min(y - 2.3, (z > 0.1 ? 4.42 : 4.0) + 0.25 * sm(0.4, 1.1, a) - y, side(a, y, 1.7)); }, puff: 0.0012, tex: null }),
  furdoruha: f => f ? { cut: (x, y, z) => { const a = Math.abs(x), neck = z > 0.1 ? 4.35 + 1.4 * sm(0.5, 0.95, a) : 3.6 + 2.2 * sm(0.45, 0.95, a); return Math.min(leg(0.8)(x, y), neck - y, side(a, y, 1.5)); }, puff: 0.0025, tex: null } : { cut: (x, y) => Math.min(y + 2.35, 1.35 - y), puff: 0.006, tex: null },
  triko: () => ({ cut: (x, y, z) => { const a = Math.abs(x), neck = z > 0.1 ? 4.5 + 1.5 * Math.min(1.1, a / 1.02) ** 2.2 : 4.95 + 1.0 * Math.min(1.1, a / 1.02) ** 2.2; return Math.min(y - 0.1, neck - y, side(a, y, 1.62)); }, puff: 0.004, tex: 'betortpolo_x0' }),
  testhezallo: () => ({ cut: (x, y, z) => { const a = Math.abs(x), neck = (5.45 + 0.3 * sm(0.45, -0.35, z)) + 0.8 * sm(0.3, 0.85, a) - y; return Math.min(a > 2.3 && y > -1 ? 9 : y - 0.05, neck + 4 * sm(0.9, 1.25, a), 5.35 - a); }, puff: 0.0018, tex: 'betortpolo_x0' }),
  bokazokni: sock(-7.05), zokni: sock(-6.1), terdzokni: sock(-3.75),
  derek: () => ({ cut: (x, y) => Math.min(y - 0.05, 2.6 - y, 2.2 - Math.abs(x)), puff: 0.0008, tex: 'betortpolo_x0' }),
  harisnya: () => ({ cut: (_x, y) => 0.95 - y, puff: 0.0014, tex: null }),
};
const RANK: Record<string, number> = { also: 4, egybe: 5, felso: 6, cipo: 3 };
/** Nadrágba, szoknyába tűrt felsők. */
const TUCK = new Set(['betortpolo', 'testhezallo', 'triko', 'pantosfelso', 'korset']);
/** Magas szárú lábbelik: a szűk nadrág ezekbe bújik. */
const COAT = new Set(['zako', 'ketsoros', 'szmoking', 'kabat']);
const BOOTS = new Set(['csizma', 'gumicsizma', 'bokacsizma', 'bakancs']), WIDE = new Set(['buggyos', 'szovet', 'melegito', 'pizsama']);
const cuts = new Map<string, (x: number, y: number, z: number) => number>();
export const SKIRTS = new Set([...Object.keys(SEWING).filter(k => SEWING[k].parts.some(isSkirt)), 'szoknya', 'fodros', 'lepcsos', 'ceruza', 'hosszuszoknya', 'lepcsoshosszu', 'ruha', 'fodrosruha', 'miniruha', 'lepcsosruha', 'pantosruha', 'midiruha', 'egyszeruruha', 'valltalan', 'tunika', 'estelyi', 'kontos', 'kosztum']);
export function dress(a: Appearance, o0: Outfit, stage: string, slotOf: (id: string) => string, skin = '#d9a98a'): { wears: Wear[]; tights: Tight[]; skirts: SkirtWear[]; trims: Tight[]; extras: { id: string; colors: string[]; pat?: string; kinds: string[] }[] } {
  const skirts: SkirtWear[] = [], trims: Tight[] = [], extras: { id: string; colors: string[]; pat?: string; kinds: string[] }[] = [];
  const T2 = (id: string, p: SewnPart, colors: string[], pat?: string, trim = false): Tight => { let c = cuts.get(id); if (!c) cuts.set(id, (c = cutFn(p.cut))); return { id, colors, rank: p.rank, cut: c, puff: 0, tex: null, sew: p, pat, trim }; };
  const o = isYoung(stage) ? { items: o0.items.map(i => (YOUNG[i.id] ? { ...i, id: YOUNG[i.id] } : i)) } : o0, f = a.baseBody === 'female', wears: Wear[] = [], tights: Tight[] = [], wide = o.items.some(i => WIDE.has(i.id) || (slotOf(i.id) !== 'cipo' && SEWING[i.id]?.parts.some(p => !isSkirt(p) && p.leg && p.cut.leg! < -6))), long = o.items.some(i => i.id === 'hosszuszoknya' || i.id === 'lepcsoshosszu');
  const main = o.items.find(i => ['egybe', 'felso'].includes(slotOf(i.id)))?.colors[0] ?? '#e9e4dc', low = o.items.find(i => ['also', 'egybe'].includes(slotOf(i.id)))?.colors[0] ?? main;
  const low0 = o.items.some(i => slotOf(i.id) === 'also' && SEWING[i.id]?.parts.some(isSkirt));
  for (const { id, colors, pat } of o.items) {
    const s = slotOf(id), sew = SEWING[id]; if (sew) {
      sew.parts.forEach((p, i) => { const cs = p.col ? [colors[p.col] ?? colors[0], colors[0]] : [colors[0], colors[1] ?? colors[0]]; if (isSkirt(p)) { skirts.push({ id: id + '#' + i, colors: cs, rank: p.rank ?? 4, part: p, pat }); return; } const q = low0 && s === 'felso' && p.rank > 5 && (p.cut.hem ?? 9) < 0.3 && (p.ease ?? 0) < 0.01 ? { ...p, rank: 2.2 } : p; tights.push(T2(id + '#' + i, q, cs, p.col ? undefined : pat)); });
      const b = sew.parts[0] as SewnPart; const over = s === 'also' && o.items.some(i => { const q = SEWING[i.id]?.parts[0] as SewnPart | undefined; return slotOf(i.id) === 'felso' && (q ? q.rank > 4 && (q.cut.hem ?? 0) < 1.5 : !TUCK.has(i.id)); }); const ex: string[] = [...(sew.extra ?? [])]; if (s === 'also' && sew.parts.some(isSkirt) && !ex.includes('ov')) ex.push('derekpant'); if (ex.length) { extras.push({ id, colors, pat, kinds: over ? ex.filter(e => e === 'zsebek') : ex }); for (const e of ex) if (e === 'kihajto' || e === 'kapucni') { const p: SewnPart = { ...b, cut: { neck: b.cut.neck, open: b.cut.open, openTop: b.cut.openTop, openLow: b.cut.openLow, band: e }, fab: id === 'baranygalleros' ? 'barany' : b.fab, ease: (b.ease ?? 0.004) + (e === 'kapucni' ? 0.016 : 0.0045), puffer: 0, rib: 0, cuff: 0, wrinkle: e === 'kapucni' ? 0.004 : 0, rank: b.rank + 0.3 }; trims.push(T2(id + '#' + e, p, (e === 'kihajto' && (id === 'baranybunda' || id === 'baranygalleros')) ? [colors[1] ?? colors[0]] : colors, pat, true)); } }
      continue;
    }
    if (id === 'borharisnya' || id === 'finomharisnya') { tights.push({ id, colors: [id === 'borharisnya' ? skin : colors[0]], rank: 1, ...T.harisnya(f), sheer: id === 'borharisnya' ? 0.3 : 0.42 }); continue; } if (T[id]) { tights.push({ id, colors, rank: s === 'zokni' ? 1 : TUCK.has(id) ? 2 : 5, ...T[id](f) }); continue; }
    const g = META.garments[id]; if (!g) continue; const v = g.x ?? (f ? g.f : g.m), tk = TUCK.has(id) || (long && s === 'felso' && !COAT.has(id)), boot = BOOTS.has(id) && !wide;
    v.forEach((ref, i) => wears.push({ id, ref, colors: v.length > 1 ? [colors[Math.min(i, colors.length - 1)]] : colors, order: tk ? 0 : v.length > 1 ? 2 - i : boot ? 2 : s === 'felso' || s === 'egybe' ? 2 : 1, rank: boot ? 4.5 : tk ? 2 : (RANK[s] ?? 4) + (v.length > 1 ? 0.2 - i * 0.1 : 0), puff: s === 'cipo' ? (boot ? 0.002 : 0) : tk ? 0.0015 : s === 'felso' ? 0.004 : v.length > 1 ? 0.004 * (1 - i) + 0.001 : 0.0015, shoe: s === 'cipo' }));
  }
  // a rövid, betűrt felsők alatt a derék is takarva van
  const sh = o.items.find(i => i.id === 'betortpolo' || i.id === 'pantosfelso'); if (sh) tights.push({ id: 'derek', colors: [sh.colors[0]], rank: 1.5, ...T.derek(f) });
  // ruha nélkül: a választott alsónemű
  if (!o0.items.length) { const u = a.under, y = isYoung(stage), t = y ? 'triko' : u?.top ?? 'triko', l = y ? 'short' : u?.bottom ?? 'short', c = u?.colors ?? ['#f1ece2', '#f1ece2']; tights.push(T2('u_' + l, UNDER[l] ?? UNDER.short, [c[1] ?? c[0]])); if (f || y) tights.push(T2('u_' + t, UNDER[t] ?? UNDER.triko, [c[0]])); return { wears, tights, skirts, trims, extras }; }
  // alsóréteg: mindig rajta van, így semmilyen kivágás alatt nem látszik meztelen test
  if (!o.items.some(i => i.id === 'furdoruha')) { tights.push({ id: 'alul', colors: [low], rank: 0, ...T.alul(f) }); if (f) tights.push({ id: 'mellresz', colors: [main], rank: 0, ...T.mellresz(f) }); }
  return { wears, tights, skirts, trims, extras };
}

// ---- rétegek egymáshoz igazítása ----
const N = 13380; let nb: number[][] | null = null;
function neighbours() { if (nb) return nb; const rv = arr<Uint16Array>('b.rv'), ix = arr<Uint16Array>('b.idx'), s: Set<number>[] = Array.from({ length: N }, () => new Set()); for (let i = 0; i < ix.length; i += 3) { const t = [rv[ix[i]], rv[ix[i + 1]], rv[ix[i + 2]]]; for (const a of t) for (const b of t) if (a !== b) s[a].add(b); } return (nb = s.map(x => [...x])); }
const grow = (d: Uint8Array) => { const o = d.slice(), n = neighbours(); for (let i = 0; i < N; i++) if (d[i]) for (const j of n[i]) o[j] = 1; return o; };
const shrink = (d: Uint8Array) => { const o = d.slice(), n = neighbours(); for (let i = 0; i < N; i++) if (d[i]) for (const j of n[i]) if (!d[j]) { o[i] = 0; break; } return o; };
const near = new Map<string, Int32Array>(); let grid: Map<number, number[]> | null = null; const G = 300, gk = (x: number, y: number, z: number) => (x + 64) * 65536 + (y + 64) * 256 + z + 64;
/** Minden ruhaponthoz a hozzá legközelebbi testpont (az alaptesten). */
function nearest(key: string, pts: () => ArrayLike<number>): Int32Array {
  let r = near.get(key); if (r) return r; const B = arr('base'); if (!grid) { grid = new Map(); for (let i = 0; i < N; i++) { const k = gk(Math.floor(B[i * 3] / G), Math.floor(B[i * 3 + 1] / G), Math.floor(B[i * 3 + 2] / G)); const l = grid.get(k); l ? l.push(i) : grid.set(k, [i]); } }
  const p = pts(); r = new Int32Array(p.length / 3).fill(-1); for (let i = 0; i < r.length; i++) { const x = p[i * 3], y = p[i * 3 + 1], z = p[i * 3 + 2], cx = Math.floor(x / G), cy = Math.floor(y / G), cz = Math.floor(z / G); let bd = 700 * 700; for (let R = 0; R <= 3; R++) { if (bd <= ((R - 1) * G) ** 2 && R > 0) break; for (let a = -R; a <= R; a++) for (let b = -R; b <= R; b++) for (let c = -R; c <= R; c++) { if (Math.max(Math.abs(a), Math.abs(b), Math.abs(c)) !== R) continue; const l = grid.get(gk(cx + a, cy + b, cz + c)); if (l) for (const v of l) { const d = (B[v * 3] - x) ** 2 + (B[v * 3 + 1] - y) ** 2 + (B[v * 3 + 2] - z) ** 2; if (d < bd) { bd = d; r[i] = v; } } } } }
  near.set(key, r); return r;
}
export const nearWear = (ref: PieceRef) => nearest(ref.k, () => fit(ref, Float32Array.from(arr('base'))));
export const nearTight = () => nearest('t', () => { const B = arr('base'), r = arr<Uint16Array>('t.rv'), o = new Float32Array(r.length * 3); for (let i = 0; i < r.length; i++) for (let d = 0; d < 3; d++) o[i * 3 + d] = B[r[i] * 3 + d]; return o; });
/** A darab által eltakart testpontok. */
const covers = new Map<string, Uint8Array>();
export function coverOf(w: Wear | Tight, f: boolean): Uint8Array {
  const k = 'ref' in w ? w.ref.k : 't.' + w.id + f; let d = covers.get(k); if (d) return d; d = new Uint8Array(N);
  if ('ref' in w) { let top = 99; if (w.shoe && has(w.ref.k + '.p') && w.colors.length < 2) { const p = arr<Uint8Array>(w.ref.k + '.p'), n = nearWear(w.ref), B = arr('base'); top = -99; for (let i = 0; i < p.length; i++) if (!p[i] && n[i] >= 0) top = Math.max(top, B[n[i] * 3 + 1] / 1000); top -= 0.2; } for (const v of arr<Uint16Array>(w.ref.k + '.d')) if (v < N && arr('base')[v * 3 + 1] / 1000 < top) d[v] = 1; } else { const B = arr('base'); for (let v = 0; v < N; v++) if (w.cut(B[v * 3] / 1000, B[v * 3 + 1] / 1000, B[v * 3 + 2] / 1000) > 0.16) d[v] = 1; }
  if (!('ref' in w) && w.sheer) d.fill(0);
  covers.set(k, d); return d;
}
/** A testre simuló ruhák szegélyénél sűrűbb háló, hogy a vágás íves és sima legyen. pa, pb: melyik két pont felezője az új pont. */
export interface Fine { pa: Uint16Array; pb: Uint16Array; idx: Uint32Array; cut: Float32Array; pos: Float32Array; n0: number; n: number; uv: Float32Array; si: Uint8Array; sw: Uint8Array; near: Int32Array }
const fines = new Map<string, Fine>();
export function fineTight(w: Tight, f: boolean): Fine {
  const key = w.id + f; let F = fines.get(key); if (F) return F; const B = arr('base'), rv = arr<Uint16Array>('t.rv'), ix = arr<Uint16Array>('t.idx'), u0 = arr('t.uv'), s0 = arr<Uint8Array>('si'), w0 = arr<Uint8Array>('sw'), n0 = rv.length, nt = nearTight(); const pos: number[] = [], uv: number[] = [], si: number[] = [], sw: number[] = [], cut: number[] = [], pa: number[] = [], pb: number[] = [], nr: number[] = [];
  const val = (i: number) => w.cut(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]); for (let i = 0; i < n0; i++) { const v = rv[i]; pos.push(B[v * 3] / 1000, B[v * 3 + 1] / 1000, B[v * 3 + 2] / 1000); uv.push(u0[i * 2] / 8192, u0[i * 2 + 1] / 8192); for (let k = 0; k < 4; k++) { si.push(s0[v * 4 + k]); sw.push(w0[v * 4 + k]); } nr.push(nt[i]); cut.push(val(i)); }
  let T: number[] = []; const mid = new Map<number, number>(); for (let i = 0; i < ix.length; i++) T.push(ix[i]); const out: number[] = [];
  for (let lv = 0; lv < 3; lv++) {
    const M = (a: number, b: number) => { const k = Math.min(a, b) * 65536 + Math.max(a, b); let m = mid.get(k); if (m !== undefined) return m; m = pos.length / 3; for (let d = 0; d < 3; d++) pos.push((pos[a * 3 + d] + pos[b * 3 + d]) / 2); for (let d = 0; d < 2; d++) uv.push((uv[a * 2 + d] + uv[b * 2 + d]) / 2); const q = new Map<number, number>(); for (const v of [a, b]) for (let j = 0; j < 4; j++) if (sw[v * 4 + j]) q.set(si[v * 4 + j], (q.get(si[v * 4 + j]) ?? 0) + sw[v * 4 + j] / 2); const l = [...q].sort((x, y) => y[1] - x[1]).slice(0, 4), t = l.reduce((x, y) => x + y[1], 0) || 1; const W4 = [0, 1, 2, 3].map(j => (l[j] ? Math.round((l[j][1] / t) * 255) : 0)); W4[0] += 255 - W4[0] - W4[1] - W4[2] - W4[3]; for (let j = 0; j < 4; j++) { si.push(l[j]?.[0] ?? 0); sw.push(W4[j]); } pa.push(a); pb.push(b); nr.push(nr[a]); cut.push(val(m)); mid.set(k, m); return m; };
    const next: number[] = []; for (let i = 0; i < T.length; i += 3) { const [a, b, c] = [T[i], T[i + 1], T[i + 2]], lo = Math.min(cut[a], cut[b], cut[c]), hi = Math.max(cut[a], cut[b], cut[c]), e = Math.hypot(pos[a * 3] - pos[b * 3], pos[a * 3 + 1] - pos[b * 3 + 1], pos[a * 3 + 2] - pos[b * 3 + 2]); if (hi < -0.35) continue; if (lo > 0.12 || hi < -0.2 || e < 0.05 || pos.length > 180000) { if (hi > 0) out.push(a, b, c); continue; } const ab = M(a, b), bc = M(b, c), ca = M(c, a); next.push(a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca); } T = next;
  } for (let i = 0; i < T.length; i += 3) if (Math.max(cut[T[i]], cut[T[i + 1]], cut[T[i + 2]]) > 0) out.push(T[i], T[i + 1], T[i + 2]);
  // a sűrűbb és ritkább rész közös élei összeérnek, nem marad rés
  if (w.sew) for (let r = 0, ch = true; ch && r < 6; r++) { ch = false; const o2: number[] = [], g = (a: number, b: number) => mid.get(Math.min(a, b) * 65536 + Math.max(a, b)) ?? -1; for (let i = 0; i < out.length; i += 3) { let a = out[i], b = out[i + 1], c = out[i + 2], ab = g(a, b), bc = g(b, c), ca = g(c, a); const n = +(ab >= 0) + +(bc >= 0) + +(ca >= 0); if (!n) { o2.push(a, b, c); continue; } ch = true; if (n === 3) { o2.push(a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca); continue; } while (n === 1 ? ab < 0 : ca >= 0) { [a, b, c] = [b, c, a]; [ab, bc, ca] = [bc, ca, ab]; } if (n === 1) o2.push(a, ab, c, ab, b, c); else o2.push(ab, b, bc, a, ab, bc, a, bc, c); } out.length = 0; for (const v of o2) out.push(v); }
  F = { pa: Uint16Array.from(pa), pb: Uint16Array.from(pb), idx: Uint32Array.from(out), cut: Float32Array.from(cut), pos: Float32Array.from(pos), n0, n: pos.length / 3, uv: Float32Array.from(uv), si: Uint8Array.from(si), sw: Uint8Array.from(sw), near: Int32Array.from(nr) }; fines.set(key, F); return F;
}
/** A szegélytől beljebb eső, biztosan takart testrész. */
const insides = new Map<string, Uint8Array>();
export const inside = (w: Wear | Tight, f: boolean) => { const k = ('ref' in w ? w.ref.k : w.id) + f; let d = insides.get(k); if (!d) insides.set(k, (d = shrink(coverOf(w, f)))); return d; };
/** A darab teljes kiterjedése a szegéllyel együtt. */
const looses = new Map<string, Uint8Array>();
function loose(w: Wear | Tight, f: boolean) { const k = ('ref' in w ? w.ref.k : w.id) + f; let d = looses.get(k); if (d) return d; if ('ref' in w) d = grow(coverOf(w, f)); else { const B = arr('base'); d = new Uint8Array(N); for (let v = 0; v < N; v++) if (w.cut(B[v * 3] / 1000, B[v * 3 + 1] / 1000, B[v * 3 + 2] / 1000) > -0.12) d[v] = 1; } looses.set(k, d); return d; }
export interface Mask { hide: Uint8Array; tuck: Uint8Array; inner: Uint8Array }
const masks = new Map<string, Mask>();
/** Az adott réteg fölött lévők takarása: ami mélyen alattuk van, elmarad, a szegélynél pedig a testhez simul. */
export function maskFor(w: Wear | Tight, all: (Wear | Tight)[], f: boolean): Mask {
  const name = (x: Wear | Tight) => ('ref' in x ? x.ref.k : x.id + f) + x.rank, up = all.filter(x => x.rank > w.rank), dn = all.filter(x => x.rank < w.rank), key = name(w) + '>' + up.map(name).join() + '<' + dn.map(name).join(); let m = masks.get(key); if (m) return m;
  const join = (l: (Wear | Tight)[]) => { const d = new Uint8Array(N); for (const x of l) { if (!('ref' in x) && (x.sheer || x.trim)) continue; const c = loose(x, f); for (let i = 0; i < N; i++) if (c[i]) d[i] = 1; } return d; }; const u = join(up), h = new Uint8Array(N); for (const x of up) { const c = shrink(coverOf(x, f)); for (let i = 0; i < N; i++) if (c[i]) h[i] = 1; }
  const tk = grow(u); for (let i = 0; i < N; i++) if (u[i]) tk[i] = 2; m = { hide: h, tuck: tk, inner: join(dn) }; masks.set(key, m); return m;
}
export const hasPart = (ref: PieceRef) => has(ref.k + '.p');
