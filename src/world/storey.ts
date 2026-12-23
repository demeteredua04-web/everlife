import type { Lot } from '../core/types';
import { OBJ } from '../data/objects';
import { blocksWay } from './nav';
import { canPlace, findRooms, idx, levels, MAX_LEVELS, setLevels, stride, wallKey, WALL_COST, WINDOW_COST, FLOOR_COST } from './lot';

/** Új emelet a legfelső szint szobái fölé: padló, külső falak, az alattuk lévő ablakok folytatása. Csak a tervet adja vissza. */
export function storeyPlan(l: Lot) {
  const n = levels(l) - 1, S = stride(l), R = findRooms(l), room = (x: number, z: number) => x >= 0 && z >= 0 && x < l.size.w && z < l.size.d && R.ids[idx(l, x, z + n * S)] > 0, tiles: [number, number][] = [], walls: { k: string; from: string; out: 'A' | 'B' }[] = [];
  for (let z = 0; z < l.size.d; z++) for (let x = 0; x < l.size.w; x++) { if (!room(x, z)) continue; tiles.push([x, z + (n + 1) * S]); for (const [o, a, b, q, r, out] of [['h', x, z, x, z - 1, 'A'], ['h', x, z + 1, x, z + 1, 'B'], ['v', x, z, x - 1, z, 'A'], ['v', x + 1, z, x + 1, z, 'B']] as ['h' | 'v', number, number, number, number, 'A' | 'B'][]) if (!room(q, r)) walls.push({ k: wallKey(o, a, b + (n + 1) * S), from: wallKey(o, a, b + n * S), out }); }
  const cost = tiles.length * FLOOR_COST + walls.reduce((s, w) => s + (l.walls[w.from]?.kind === 'ablak' ? WINDOW_COST : WALL_COST), 0); return { tiles, walls, cost };
}
export function addStorey(l: Lot, empty: boolean, floor = { pattern: 'parketta', color: '#c99f70' }, inner = { pattern: 'sima', color: '#f3e6d2' }): boolean {
  if (levels(l) >= MAX_LEVELS) return false; const p = empty ? null : storeyPlan(l); setLevels(l, levels(l) + 1); if (!p) return true;
  for (const [x, z] of p.tiles) l.tiles[idx(l, x, z)] = { ...floor };
  for (const { k, from, out } of p.walls) { const w = l.walls[from], face = w ? (out === 'A' ? { p: w.patternA, c: w.colorA } : { p: w.patternB, c: w.colorB }) : { p: 'sima', c: '#efe4d2' }, win = w?.kind === 'ablak'; l.walls[k] = { kind: win ? 'ablak' : 'fal', variant: win ? w!.variant : 'alap', ...(win && w!.color ? { color: w!.color } : {}), ...(win && w!.color2 ? { color2: w!.color2 } : {}), patternA: out === 'A' ? face.p : inner.pattern, colorA: out === 'A' ? face.c : inner.color, patternB: out === 'B' ? face.p : inner.pattern, colorB: out === 'B' ? face.c : inner.color }; }
  return true;
}
/** A legfelső szint lebontása mindennel, ami rajta van, és az oda vezető lépcsővel. */
export function dropStorey(l: Lot): string[] {
  const n = levels(l) - 1; if (n < 1) return []; const z0 = n * stride(l), gone: string[] = []; for (const k of Object.keys(l.walls)) if (+k.split(',')[1] >= z0) delete l.walls[k];
  for (const o of Object.values(l.objects)) if (o.z >= z0 - 0.5 || (OBJ[o.defId].stairs && o.z >= z0 - stride(l))) gone.push(o.id); setLevels(l, n); return gone;
}
/** Jó hely a lépcsőnek az adott szinten: ahol elfér és nem állja el az utat. */
export function stairSpot(l: Lot, n: number, defId = 'lepcso') {
  const S = stride(l), R = findRooms(l), found: { x: number; z: number; rot: number; s: number }[] = [];
  for (let z = n * S; z < n * S + l.size.d; z++) for (let x = 0; x < l.size.w; x++) for (let rot = 0; rot < 4; rot++) { if (!(R.ids[idx(l, x, z)] > 0) || !canPlace(l, defId, x, z, rot).ok) continue; let s = 0; const w = rot % 2 ? 3 : 1, d = rot % 2 ? 1 : 3; for (let i = 0; i < w; i++) s += (l.walls[wallKey('h', x + i, z)] ? 1 : 0) + (l.walls[wallKey('h', x + i, z + d)] ? 1 : 0); for (let i = 0; i < d; i++) s += (l.walls[wallKey('v', x, z + i)] ? 1 : 0) + (l.walls[wallKey('v', x + w, z + i)] ? 1 : 0); found.push({ x, z, rot, s }); }
  found.sort((a, b) => b.s - a.s); for (const f of found.slice(0, 60)) if (!blocksWay(l, { id: 'uj', defId, ...f, colors: [], state: {} })) return { x: f.x, z: f.z, rot: f.rot }; return null;
}
