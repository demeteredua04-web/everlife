/** Az arc és a test külön formálható részei: melyik pont melyikhez tartozik, és mekkora erővel. Így egy rész formálása a többit nem mozdítja. */
import { clamp } from '../../core/util';
import { arr, META } from './data';
import { fit } from './shape';

export interface Region { id: string; name: string; face: boolean; /** legnagyobb elmozdulás, 0,1 mm-ben */ lim: number }
const R = (id: string, name: string, face: boolean, lim: number): Region => ({ id, name, face, lim });
/** Elöl a fontosabbak: ezek területéből a hátrébb állók kimaradnak. */
export const REGIONS: Region[] = [
  R('szem', 'Szemhéj', true, 22), R('szemoldok', 'Szemöldök', true, 48), R('felsoajak', 'Felső ajak', true, 38), R('alsoajak', 'Alsó ajak', true, 42), R('orrhegy', 'Orrhegy, orrcimpa', true, 75), R('orrnyereg', 'Orrnyereg', true, 60), R('ful', 'Fül', true, 95), R('all', 'Áll', true, 100), R('allkapocs', 'Állkapocs', true, 95), R('arc', 'Arccsont, orca', true, 80), R('homlok', 'Homlok, halánték', true, 60), R('koponya', 'Fejforma', true, 90),
  R('nyak', 'Nyak', false, 150), R('vall', 'Váll', false, 190), R('mellkas', 'Mellkas', false, 240), R('hasresz', 'Has, derék', false, 240), R('csipo', 'Csípő, fenék', false, 240), R('felkar', 'Felkar', false, 170), R('alkar', 'Alkar', false, 130), R('kez', 'Kézfej', false, 50), R('comb', 'Comb', false, 220), R('vadli', 'Lábszár', false, 160), R('labfej', 'Lábfej', false, 60)];
export const REGION = Object.fromEntries(REGIONS.map(r => [r.id, r])) as Record<string, Region>;
const BODY = 13380, sm = (a: number, b: number, t: number) => { const k = clamp((t - a) / (b - a)); return k * k * (3 - 2 * k); };
const MID = 0.5172; let W: Float32Array[] | null = null, best: Uint8Array | null = null;
/** Az ajkak körvonala a bőrképen, a szájzugtól a közepéig: [magasság, távolság a középvonaltól]. */
export const LIP_TOP: [number, number][] = [[0.9088, 0.0196], [0.9018, 0.0152], [0.8992, 0.0127], [0.8972, 0.0102], [0.8965, 0.0074], [0.8961, 0.0046], [0.8964, 0.0028], [0.8976, 0]];
export const LIP_LOW: [number, number][] = [[0.9088, 0.0196], [0.9162, 0.0174], [0.9205, 0.0144], [0.9235, 0.0096], [0.9246, 0.0044], [0.9248, 0]];
const curve = (l: [number, number][], v: number) => { for (let i = 0; i < l.length - 1; i++) if (v <= l[i][1] && v >= l[i + 1][1]) return l[i][0] + ((l[i + 1][0] - l[i][0]) * (l[i][1] - v)) / (l[i][1] - l[i + 1][1]); return NaN; };
/** Hányadik csont melyik testrész. */
const BONE = ['csipo', 'hasresz', 'mellkas', 'nyak', '', 'vall', 'vall', 'felkar', 'alkar', 'kez', 'felkar', 'alkar', 'kez', 'comb', 'vadli', 'labfej', 'comb', 'vadli', 'labfej'];
function build() {
  if (W) return W; const N = META.N, B = arr('base'), si = arr<Uint8Array>('si'), sw = arr<Uint8Array>('sw'), rv = arr<Uint16Array>('b.rv'), uv = arr('b.uv'), U = new Float32Array(BODY).fill(-1), V = new Float32Array(BODY); for (let i = 0; i < rv.length; i++) if (rv[i] < BODY && U[rv[i]] < 0) { U[rv[i]] = uv[i * 2] / 8192; V[rv[i]] = Math.abs(1 - uv[i * 2 + 1] / 8192 - MID); }
  const out = REGIONS.map(() => new Float32Array(N)), id = Object.fromEntries(REGIONS.map((r, i) => [r.id, i])), raw = new Float32Array(REGIONS.length);
  const bp = fit(META.extra.szemoldok1, Float32Array.from(B)), brow: number[][] = []; for (let i = 0; i < bp.length; i += 3) brow.push([bp[i], bp[i + 1], bp[i + 2]]);
  for (let v = 0; v < BODY; v++) {
    raw.fill(0); const x = Math.abs(B[v * 3]) / 1000, y = B[v * 3 + 1] / 1000, z = B[v * 3 + 2] / 1000; let head = 0; for (let k = 0; k < 4; k++) { const w = sw[v * 4 + k] / 255; if (!w) continue; const b = si[v * 4 + k]; if (b === 4) head += w; else raw[id[BONE[b]]] += w; }
    if (head > 0.02) {
      const u = U[v], d = V[v], F = (k: string, w: number) => { raw[id[k]] = Math.max(0, w) * head; }, ear = x > 0.72 && y > 6.62 && y < 7.85 && z < 0.35 && z > -0.75;
      if (ear) F('ful', sm(0.7, 0.8, x)); else if (z < 0.1 || y > 8.05) F('koponya', 1);
      else {
        F('szem', 1 - sm(0.85, 1.25, Math.hypot((u - 0.8385) / 0.0098, (d - 0.0362) / 0.0225))); let bd = 1e9; if (y > 7.1) for (const q of brow) { const e = (q[0] - B[v * 3]) ** 2 + (q[1] - B[v * 3 + 1]) ** 2 + (q[2] - B[v * 3 + 2]) ** 2; if (e < bd) bd = e; } F('szemoldok', 1 - sm(45, 130, Math.sqrt(bd)));
        const t = curve(LIP_TOP, d), l = curve(LIP_LOW, d); if (!Number.isNaN(t)) { F('felsoajak', sm(t - 0.0024, t + 0.0004, u) * (1 - sm(0.9088, 0.9102, u))); F('alsoajak', (1 - sm(l - 0.0004, l + 0.0024, u)) * sm(0.908, 0.9094, u)); }
        F('orrhegy', sm(0.868, 0.878, u) * (1 - sm(0.8925, 0.8965, u)) * (1 - sm(0.0185, 0.0245, d))); F('orrnyereg', sm(0.832, 0.842, u) * (1 - sm(0.868, 0.878, u)) * (1 - sm(0.0095, 0.0165, d)));
        F('homlok', 1 - sm(0.818, 0.834, u)); F('all', sm(0.922, 0.931, u) * (1 - sm(0.028, 0.042, d))); F('allkapocs', sm(0.9, 0.915, u + (d - 0.05) * 0.28) * sm(0.024, 0.042, d)); F('arc', sm(0.832, 0.85, u)); F('koponya', sm(0.25, 0.05, z) + 0.001);
      }
    }
    let rest = 1; for (let r = 0; r < raw.length; r++) { const w = r < 12 ? Math.min(1, raw[r]) * rest : raw[r]; if (r < 12) rest *= 1 - Math.min(1, raw[r]); out[r][v] = w; }
  }
  // a segédfelület (ruhák, szemöldök tartópontjai) a hozzá legközelebbi testponttal mozog
  const G = 260, grid = new Map<number, number[]>(), key = (a: number, b: number, c: number) => (a + 90) * 40000 + (b + 90) * 200 + c + 90; for (let v = 0; v < BODY; v++) { const k = key(Math.floor(B[v * 3] / G), Math.floor(B[v * 3 + 1] / G), Math.floor(B[v * 3 + 2] / G)), l = grid.get(k); l ? l.push(v) : grid.set(k, [v]); }
  for (let v = BODY; v < N; v++) { const c = [0, 1, 2].map(d => Math.floor(B[v * 3 + d] / G)); let b = -1, bd = 1e12; for (let r = 1; r < 6 && b < 0; r++) for (let i = -r; i <= r; i++) for (let j = -r; j <= r; j++) for (let k = -r; k <= r; k++) for (const q of grid.get(key(c[0] + i, c[1] + j, c[2] + k)) ?? []) { const e = (B[q * 3] - B[v * 3]) ** 2 + (B[q * 3 + 1] - B[v * 3 + 1]) ** 2 + (B[q * 3 + 2] - B[v * 3 + 2]) ** 2; if (e < bd) { bd = e; b = q; } } if (b >= 0) for (const o of out) o[v] = o[b]; }
  best = new Uint8Array(BODY); for (let v = 0; v < BODY; v++) { let m = 0; out.forEach((o, i) => { if (o[v] > m) { m = o[v]; best![v] = i; } }); } return (W = out);
}
export const regionWeights = (id: string) => build()[REGIONS.findIndex(r => r.id === id)];
export function regionOf(v: number): string { build(); return REGIONS[best![v]].id; }
