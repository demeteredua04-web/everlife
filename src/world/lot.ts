import type { Lot, PlacedObject, Wall } from '../core/types';
import { OBJ, type ObjDef } from '../data/objects';
import { DOOR, WINDOW } from '../data/openings';
import { SIZE } from '../data/sizes';
import { TOPS } from '../data/surfaces';

export const WALL_H = 2.7, WALL_T = 0.07;
/** Egy emelet magassága: fal és födém. */
export const LEVEL_H = 2.9, MAX_LEVELS = 3;
export const wallKey = (o: 'h' | 'v', x: number, z: number) => `${o}:${x},${z}`;
export function parseWall(k: string): { o: 'h' | 'v'; x: number; z: number } { const [o, r] = k.split(':'); const [x, z] = r.split(','); return { o: o as 'h' | 'v', x: +x, z: +z }; }
export const WALL_COST = 40, DOOR_COST = 120, WINDOW_COST = 90, FLOOR_COST = 8, PAINT_COST = 5;
export const OUTER_WALL = { color: '#efe4d2', pattern: 'sima' };

export function emptyLot(id: string, name: string, w: number, d: number): Lot {
  return { id, name, size: { w, d }, value: 0, tiles: new Array(w * d).fill(null), walls: {}, objects: {} };
}
// ---- szintek ----
export const levels = (l: Lot) => l.levels ?? 1;
export const stride = (l: Lot) => l.size.d + 1;
/** Az összes sor száma, az emeletekkel együtt. */
export const rows = (l: Lot) => (levels(l) > 1 ? levels(l) * stride(l) - 1 : l.size.d);
export const levelOf = (l: Lot, z: number) => (levels(l) > 1 ? Math.max(0, Math.min(levels(l) - 1, Math.floor((z + 0.0001) / stride(l)))) : 0);
/** A terv szerinti z-ből a látható magasság és z. */
export const lift = (l: Lot, z: number) => { const n = levelOf(l, z); return { y: n * LEVEL_H, z: z - n * stride(l), n }; };
/** Szintek számának állítása; a tárolt mezők a helyükön maradnak. */
export function setLevels(l: Lot, n: number) { l.levels = n; const k = rows(l) * l.size.w; while (l.tiles.length < k) l.tiles.push(null); l.tiles.length = k; }

export const inLot = (l: Lot, x: number, z: number) => x >= 0 && z >= 0 && x < l.size.w && z < rows(l) && (levels(l) === 1 || z % stride(l) !== l.size.d);
export const idx = (l: Lot, x: number, z: number) => z * l.size.w + x;
export const DIRS: [number, number][] = [[0, 1], [1, 0], [0, -1], [-1, 0]];

/** A két szomszédos cella közti él kulcsa. dir a DIRS indexe. */
export function edgeKey(x: number, z: number, dir: number): string {
  return dir === 0 ? wallKey('h', x, z + 1) : dir === 1 ? wallKey('v', x + 1, z) : dir === 2 ? wallKey('h', x, z) : wallKey('v', x, z);
}
/** A fal cella felőli oldala: 'A' az északi/nyugati, 'B' a déli/keleti cella felé néz. */
export const edgeSide = (dir: number): 'A' | 'B' => (dir === 0 || dir === 1 ? 'A' : 'B');
export const wallAt = (l: Lot, x: number, z: number, dir: number): Wall | undefined => l.walls[edgeKey(x, z, dir)];
export const blocksWalk = (w?: Wall) => !!w && w.kind !== 'ajto';

// ---- bútorok helye ----
type Put = { defId: string; x: number; z: number; rot: number; y?: number; on?: string };
/** Forgatás után elfoglalt méret */
export const dims = (def: ObjDef, rot: number) => (rot % 2 ? { w: def.d, d: def.w } : { w: def.w, d: def.d });
export const center = (o: Put) => { const { w, d } = dims(OBJ[o.defId], o.rot); return { x: o.x + w / 2, z: o.z + d / 2 }; };
/** Helyi pont (x jobbra, z előre) átszámítása világ-koordinátára. */
export function toWorld(o: Put, lx: number, lz: number) {
  const c = center(o), a = (o.rot * Math.PI) / 2, s = Math.sin(a), k = Math.cos(a);
  return { x: c.x + lx * k + lz * s, z: c.z - lx * s + lz * k };
}
export function toLocal(o: Put, x: number, z: number) { const c = center(o), a = (o.rot * Math.PI) / 2, s = Math.sin(a), k = Math.cos(a), dx = x - c.x, dz = z - c.z; return { x: dx * k - dz * s, z: dx * s + dz * k }; }
export interface Rect { x0: number; z0: number; x1: number; z1: number; y0: number; y1: number }
/** Ahol a földön (vagy a falon) ténylegesen helyet foglal; a fák lombja alatt el lehet férni. */
const FOOT: Record<string, [number, number]> = { fa: [0.34, 0.34], fenyo: [0.34, 0.34], napernyosasztal: [0.44, 0.44], allokereszt: [0.33, 0.3], bokor: [0.44, 0.4], sovenyes: [0.5, 0.24], medence: [1.42, 1.9], lepcso: [0.47, 1.49], lepcsomodern: [0.47, 1.49], lepcsoszonyeges: [0.47, 1.49] };
export const sizeOf = (id: string): [number, number, number, number, number, number] => { const s = SIZE[id] ?? [-0.4, 0, -0.4, 0.4, 0.8, 0.4], f = FOOT[id]; return f ? [-f[0], s[1], -f[1], f[0], s[4], f[1]] : s; };
export function rectOf(o: Put): Rect {
  const s = sizeOf(o.defId), a = toWorld(o, s[0], s[2]), b = toWorld(o, s[3], s[5]), y = o.y ?? 0;
  return { x0: Math.min(a.x, b.x), x1: Math.max(a.x, b.x), z0: Math.min(a.z, b.z), z1: Math.max(a.z, b.z), y0: s[1] + y, y1: s[4] + y };
}
const hit = (a: Rect, b: Rect, e = 0.03) => a.x0 + e < b.x1 - e && b.x0 + e < a.x1 - e && a.z0 + e < b.z1 - e && b.z0 + e < a.z1 - e && a.y0 + e < b.y1 - e && b.y0 + e < a.y1 - e;
/** Mezők, amelyekbe a tárgy érezhetően belelóg. */
export function cells(o: Put): [number, number][] {
  const q = rectOf(o), e = 0.1, r: [number, number][] = []; for (let x = Math.floor(q.x0 + e); x <= Math.floor(q.x1 - e); x++) for (let z = Math.floor(q.z0 + e); z <= Math.floor(q.z1 - e); z++) r.push([x, z]);
  if (!r.length) { const c = center(o); r.push([Math.floor(c.x), Math.floor(c.z)]); } return r;
}
export const isBlocking = (def: ObjDef) => (def.layer ?? 'normal') === 'normal';
/** Tényleg útban van-e a járóknak. */
export const solid = (o: PlacedObject) => !o.on && isBlocking(OBJ[o.defId]) && !OBJ[o.defId].stairs;

/** Összefüggő, falakkal zárt területek. 0 = kint, 1.. = szobák. */
export function findRooms(l: Lot): { ids: Int16Array; count: number } {
  const { w, d } = l.size, D = rows(l), ids = new Int16Array(w * D).fill(-1), S = stride(l), many = levels(l) > 1; let count = 0;
  const flood = (sx: number, sz: number, id: number) => {
    const st = [[sx, sz]]; ids[idx(l, sx, sz)] = id;
    while (st.length) {
      const [x, z] = st.pop()!;
      for (let k = 0; k < 4; k++) {
        const nx = x + DIRS[k][0], nz = z + DIRS[k][1];
        if (!inLot(l, nx, nz) || ids[idx(l, nx, nz)] !== -1 || wallAt(l, x, z, k)) continue;
        ids[idx(l, nx, nz)] = id; st.push([nx, nz]);
      }
    }
  };
  const border = (x: number, z: number) => { const q = many ? z % S : z; return x === 0 || q === 0 || x === w - 1 || q === d - 1; };
  for (let z = 0; z < D; z++) for (let x = 0; x < w; x++) if (inLot(l, x, z) && border(x, z) && ids[idx(l, x, z)] === -1) {
    // a szélen lévő, de teljesen falazott cella is szoba
    let open = false;
    for (let k = 0; k < 4; k++) if (!inLot(l, x + DIRS[k][0], z + DIRS[k][1]) && !wallAt(l, x, z, k)) open = true;
    if (open) flood(x, z, 0);
  }
  for (let z = 0; z < D; z++) for (let x = 0; x < w; x++) if (!inLot(l, x, z)) ids[idx(l, x, z)] = 0; else if (ids[idx(l, x, z)] === -1) flood(x, z, ++count);
  return { ids, count };
}

/** Falon lévő tárgy fala: melyik irány, hol a fal síkja, és meddig ér rajta. */
export function wallSpan(o: Put) { const k = (o.rot + 2) % 4, c = center(o), h = k % 2 === 0, r = rectOf(o), cx = Math.floor(c.x), cz = Math.floor(c.z), line = k === 0 ? cz + 1 : k === 1 ? cx + 1 : k === 2 ? cz : cx; return { h, line, u0: h ? r.x0 : r.z0, u1: h ? r.x1 : r.z1, y0: r.y0, y1: r.y1, key: (i: number) => wallKey(h ? 'h' : 'v', h ? i : line, h ? line : i), k }; }
export const opening = (w: Wall) => (w.kind === 'ajto' ? DOOR[w.variant] ?? DOOR.fa : WINDOW[w.variant] ?? WINDOW.alap);
/** Tárgy, amelynek helye éppen a nyílás előtt van. */
const OVER: Record<string, 'ablak' | 'ajto'> = { fuggony: 'ablak', sotetito: 'ablak', csipkefuggony: 'ablak', virszekreny: 'ablak' };

/** Lépcső alsó és felső fellépője, és a nyílás a fölötte lévő szinten. */
export function stairPlan(l: Lot, o: Put) { const d = OBJ[o.defId].d / 2, a = toWorld(o, 0, d + 0.5), b = toWorld(o, 0, -d - 0.5), S = stride(l), r = rectOf(o); return { low: [Math.floor(a.x), Math.floor(a.z)] as [number, number], high: [Math.floor(b.x), Math.floor(b.z) + S] as [number, number], hole: { ...r, z0: r.z0 + S, z1: r.z1 + S, y0: 0, y1: 9 } }; }
export const stairsOf = (l: Lot) => Object.values(l.objects).filter(o => OBJ[o.defId].stairs);
/** Lépcsőnyílások egy szinten. */
export const holesOn = (l: Lot, n: number) => stairsOf(l).filter(o => levelOf(l, center(o).z) === n - 1).map(o => stairPlan(l, o).hole);
/** A lépcső adott pontján a járó ember magassága a szintje fölött; null, ha nincs ott lépcső. */
export function climbAt(l: Lot, x: number, z: number): number | null { for (const o of stairsOf(l)) { const q = toLocal(o, x, z), d = OBJ[o.defId].d / 2; if (Math.abs(q.x) < 0.52 && q.z < d + 0.02 && q.z > -d - 0.6) return Math.max(0, Math.min(1, (d - q.z) / (2 * d))) * LEVEL_H; } return null; }

export interface Why { ok: boolean; why?: string }
const no = (why: string): Why => ({ ok: false, why });
/** Lapok a gazdatárgyon, világ-koordinátában. */
export const topsOf = (o: Put) => (TOPS[o.defId] ?? []).map(t => { const a = toWorld(o, t[1], t[2]), b = toWorld(o, t[3], t[4]); return { y: t[0] + (o.y ?? 0), x0: Math.min(a.x, b.x), x1: Math.max(a.x, b.x), z0: Math.min(a.z, b.z), z1: Math.max(a.z, b.z) }; });

export function canPlace(l: Lot, defId: string, x: number, z: number, rot: number, ignore?: string, at: { on?: string; y?: number } = {}): Why {
  const def = OBJ[defId], me: Put = { defId, x, z, rot, ...at }, r = rectOf(me), layer = def.layer ?? 'normal', c = center(me), cx = Math.floor(c.x), cz = Math.floor(c.z), n = lift(l, c.z).n, z0 = n * stride(l);
  if (r.x0 < -0.06 || r.z0 < z0 - 0.06 || r.x1 > l.size.w + 0.06 || r.z1 > z0 + l.size.d + 0.06 || !inLot(l, cx, cz)) return no('Ez már a telken kívül van.');
  if (n > 0 && layer !== 'wall') for (const [a, b] of cells(me)) if (!inLot(l, a, b) || !l.tiles[idx(l, a, b)]) return no('Itt az emeleten nincs padló.');
  if (def.outdoor && n > 0 && ['fa', 'fenyo', 'medence', 'agyas', 'szokokut', 'postalada'].includes(def.like ?? def.id)) return no('Ez csak a kertbe való.');
  if (def.stairs) {
    if (n + 1 >= levels(l)) return no('Lépcső csak ott kell, ahol van fölötte emelet. Előbb adj a házhoz emeletet.');
    const p = stairPlan(l, me), T = (a: number, b: number) => inLot(l, a, b) && !!l.tiles[idx(l, a, b)], H = p.hole; if (!inLot(l, ...p.low) || levelOf(l, p.low[1]) !== n) return no('A lépcső aljánál hely kell a fellépéshez.');
    if (levelOf(l, p.high[1]) !== n + 1 || !T(...p.high)) return no('A lépcső teteje nem ér padlóhoz az emeleten.'); for (let a = Math.floor(H.x0 + 0.1); a <= Math.floor(H.x1 - 0.1); a++) for (let b = Math.floor(H.z0 + 0.1); b <= Math.floor(H.z1 - 0.1); b++) if (!T(a, b)) return no('Az emelet itt nem ér a lépcső fölé.');
    const f = rot % 4, up = f, dn = (f + 2) % 4; void up; if (blocksWalk(wallAt(l, p.low[0], p.low[1], dn)) || wallAt(l, p.high[0], p.high[1], f)) return no('Fal van a lépcső végénél.');
    const S = stride(l), hx0 = Math.min(H.x0, p.high[0] + 0.2), hx1 = Math.max(H.x1, p.high[0] + 0.8), hz0 = Math.min(H.z0, p.high[1] + 0.2), hz1 = Math.max(H.z1, p.high[1] + 0.8); void S; if (crossesWall(l, H, 0.06)) return no('Az emeleten fal van a lépcső fölött.');
    for (const o of Object.values(l.objects)) { if (o.id === ignore || o.on) continue; const od = OBJ[o.defId]; if (od.layer === 'ceiling') { if (levelOf(l, center(o).z) === n && hit({ ...r, y0: 0, y1: 9 }, { ...rectOf(o), y0: 0, y1: 9 })) return no('Lámpa van a lépcső útjában.'); continue; } if (levelOf(l, center(o).z) === n + 1 && od.layer !== 'wall' && hit({ x0: hx0, x1: hx1, z0: hz0, z1: hz1, y0: 0, y1: 9 }, { ...rectOf(o), y0: 0, y1: 9 })) return no('Az emeleten bútor van a lépcső fölött.'); }
  }
  if (!at.on && layer !== 'wall') { for (const H of holesOn(l, n)) if (hit({ ...r, y0: 0, y1: 1 }, { ...H, y0: 0, y1: 1 })) return no('Itt van a lépcső nyílása.'); if (layer === 'ceiling') for (const o of stairsOf(l)) if (o.id !== ignore && hit({ ...r, y0: 0, y1: 1 }, { ...rectOf(o), y0: 0, y1: 1 })) return no('Itt a lépcső megy föl.'); }
  if (at.on) {
    const h = l.objects[at.on]; if (!h) return no('Ide nem lehet tenni.'); const t = topsOf(h).find(q => Math.abs(q.y - (at.y ?? 0)) < 0.02 && c.x > q.x0 - 0.02 && c.x < q.x1 + 0.02 && c.z > q.z0 - 0.02 && c.z < q.z1 + 0.02);
    if (!t) return no('Itt nem fér el, lelógna.'); if (r.x0 < t.x0 - 0.05 || r.x1 > t.x1 + 0.05 || r.z0 < t.z0 - 0.05 || r.z1 > t.z1 + 0.05) return no('Itt nem fér el, lelógna.');
    const up = topsOf(h).map(q => q.y).filter(y => y > t.y + 0.05).sort((a, b) => a - b)[0]; if (up && r.y1 > up - 0.02) return no('Ehhez a polchoz túl magas.');
    for (const o of Object.values(l.objects)) if (o.id !== ignore && o.on === at.on && hit(r, rectOf(o), 0.004)) return no('Itt már van valami.');
    return { ok: true };
  }
  for (const o of Object.values(l.objects)) {
    if (o.id === ignore || o.on) continue; const od = OBJ[o.defId], ol = od.layer ?? 'normal';
    if ((layer === 'floor') !== (ol === 'floor') || (layer === 'ceiling') !== (ol === 'ceiling')) continue;
    const q = rectOf(o); if (!hit(r, q)) continue;
    // a szék betolható az asztal alá, amíg a közepe kint marad
    if ((def.seat && od.table) || (def.table && od.seat)) { const ch = def.seat ? me : o, t = def.seat ? q : r, m = center(ch); if (OBJ[ch.defId].w <= 1 && (m.x < t.x0 - 0.02 || m.x > t.x1 + 0.02 || m.z < t.z0 - 0.02 || m.z > t.z1 + 0.02)) continue; }
    return no(layer === 'wall' && ol === 'wall' ? 'Ezen a falon már van valami.' : `Itt már áll valami (${od.name}).`);
  }
  if (layer === 'wall') {
    const s = wallSpan(me), over = OVER[defId];
    for (let i = Math.floor(s.u0 + 0.05); i <= Math.floor(s.u1 - 0.05); i++) {
      const w = l.walls[s.key(i)]; if (!w) return no('Ez falra való: tedd egy falhoz.');
      if (w.kind !== 'fal' && over !== w.kind) { const D = opening(w), a = Math.max(s.u0, i + D.g), b = Math.min(s.u1, i + 1 - D.g); if (b - a > 0.03 && s.y0 < D.y1 - 0.02 && s.y1 > D.y0 + 0.02) return no(w.kind === 'ajto' ? 'Itt ajtó van. Csak fölé fér.' : 'Itt ablak van.'); }
    }
    for (let i = Math.floor(s.u0 + 0.08) + 1; i <= Math.floor(s.u1 - 0.08); i++) { const f = s.k === 0 || s.k === 1 ? s.line - 1 : s.line; if (l.walls[s.h ? wallKey('v', i, f) : wallKey('h', f, i)]) return no('Fal van útban.'); }
    return s.y1 > (l.wallH ?? WALL_H) + 0.02 || s.y0 < -0.01 ? no('Itt nem fér el a falon.') : { ok: true };
  }
  if (layer === 'ceiling') return { ok: true };
  if (crossesWall(l, r, 0.06)) return no('Fal van útban.');
  if (layer === 'normal' && r.y0 < 1.9) for (const [k, u] of doorsNear(l, r)) { void k; if (hit({ ...r, y0: 0, y1: 1 }, { ...u, y0: 0, y1: 1 })) return no('Az ajtó elé nem tehetsz bútort.'); }
  return { ok: true };
}
/** Átmegy-e falon. */
export function crossesWall(l: Lot, r: Rect, e: number) {
  for (let i = Math.floor(r.x0); i <= Math.floor(r.x1); i++) for (let z = Math.ceil(r.z0 + e); z < r.z1 - e; z++) if (l.walls[wallKey('h', i, z)] && Math.min(r.x1 - e, i + 1) > Math.max(r.x0 + e, i)) return true;
  for (let j = Math.floor(r.z0); j <= Math.floor(r.z1); j++) for (let x = Math.ceil(r.x0 + e); x < r.x1 - e; x++) if (l.walls[wallKey('v', x, j)] && Math.min(r.z1 - e, j + 1) > Math.max(r.z0 + e, j)) return true;
  return false;
}
/** Az ajtók előtti szabadon tartandó hely. */
function doorsNear(l: Lot, r: Rect): [string, { x0: number; z0: number; x1: number; z1: number }][] {
  const out: [string, { x0: number; z0: number; x1: number; z1: number }][] = [], D = 0.7;
  for (let i = Math.floor(r.x0) - 1; i <= Math.floor(r.x1) + 1; i++) for (let j = Math.floor(r.z0) - 1; j <= Math.floor(r.z1) + 1; j++) for (const o of ['h', 'v'] as const) { const k = wallKey(o, i, j); if (l.walls[k]?.kind !== 'ajto') continue; out.push([k, o === 'h' ? { x0: i + 0.1, x1: i + 0.9, z0: j - D, z1: j + D } : { x0: i - D, x1: i + D, z0: j + 0.1, z1: j + 0.9 }]); }
  return out;
}
/** Ajtó kerülhet-e ide: van-e előtte és mögötte hely. */
export function doorFree(l: Lot, key: string) { const { o, x, z } = parseWall(key), D = 0.7, u = o === 'h' ? { x0: x + 0.1, x1: x + 0.9, z0: z - D, z1: z + D } : { x0: x - D, x1: x + D, z0: z + 0.1, z1: z + 0.9 }; return !Object.values(l.objects).some(q => (solid(q) || OBJ[q.defId].stairs) && hit({ ...rectOf(q), y0: 0, y1: 1 }, { ...u, y0: 0, y1: 1 })); }
/** Van-e valami a falnak ezen a szakaszán (a nyílás helyén). */
export function wallBusy(l: Lot, key: string, D: { g: number; y0: number; y1: number }, kind: 'ablak' | 'ajto') { const p = parseWall(key), base = p.o === 'h' ? p.x : p.z; return Object.values(l.objects).some(q => { if (OBJ[q.defId].layer !== 'wall' || OVER[q.defId] === kind) return false; const s = wallSpan(q); return s.h === (p.o === 'h') && s.line === (p.o === 'h' ? p.z : p.x) && Math.min(s.u1, base + 1 - D.g) - Math.max(s.u0, base + D.g) > 0.03 && s.y0 < D.y1 && s.y1 > D.y0; }); }
/** A falra szerelt tárgyak ezen a falon. */
export const hungOn = (l: Lot, key: string) => { const p = parseWall(key); return Object.values(l.objects).filter(q => { if (OBJ[q.defId].layer !== 'wall') return false; const s = wallSpan(q), b = p.o === 'h' ? p.x : p.z; return s.h === (p.o === 'h') && s.line === (p.o === 'h' ? p.z : p.x) && s.u0 < b + 0.95 && s.u1 > b + 0.05; }); };
export const cellFree = (l: Lot, x: number, z: number) => !Object.values(l.objects).some(q => solid(q) && cells(q).some(c => c[0] === x && c[1] === z));

/** Igazítás: a bútor a falnál és a szomszédjánál magától szépen odasimul, falba nem lóghat. */
export function settle(l: Lot, me: Put, ignore?: string, free = false): { x: number; z: number } {
  const def = OBJ[me.defId], M = free ? 0.02 : 0.16; let { x, z } = me; const G = WALL_T + 0.012;
  for (let pass = 0; pass < 2; pass++) {
    let r = rectOf({ ...me, x, z }), c = center({ ...me, x, z });
    for (const ax of ['x', 'z'] as const) {
      let best = 0, bd = 9; const lo = ax === 'x' ? r.x0 : r.z0, hi = ax === 'x' ? r.x1 : r.z1, mid = ax === 'x' ? c.x : c.z, a0 = ax === 'x' ? r.z0 : r.x0, a1 = ax === 'x' ? r.z1 : r.x1;
      const walls = (line: number) => { for (let i = Math.floor(a0 + 0.08); i <= Math.floor(a1 - 0.08); i++) if (l.walls[ax === 'x' ? wallKey('v', line, i) : wallKey('h', i, line)]) return true; return false; };
      for (let L = Math.floor(lo) - 1; L <= Math.ceil(hi) + 1; L++) { if (!walls(L)) continue; const d = mid >= L ? L + G - lo : L - G - hi, deep = mid >= L ? lo < L + G : hi > L - G; if (Math.abs(d) < bd && (deep ? Math.abs(d) < 0.5 : Math.abs(d) < M)) { bd = Math.abs(d); best = d; } }
      if (!best && !free && (def.layer ?? 'normal') === 'normal') for (const o of Object.values(l.objects)) { if (o.id === ignore || o.on || !isBlocking(OBJ[o.defId])) continue; const q = rectOf(o), b0 = ax === 'x' ? q.z0 : q.x0, b1 = ax === 'x' ? q.z1 : q.x1; if (b1 < a0 + 0.05 || b0 > a1 - 0.05) continue; const e0 = ax === 'x' ? q.x0 : q.z0, e1 = ax === 'x' ? q.x1 : q.z1; for (const d of [e1 - lo, e0 - hi]) if (Math.abs(d) < Math.min(bd, 0.1)) { bd = Math.abs(d); best = d; } }
      if (ax === 'x') x += best; else z += best; r = rectOf({ ...me, x, z }); c = center({ ...me, x, z });
    }
  }
  return { x, z };
}

/** Szabad hely egy apróságnak a felsorolt bútorok lapján. */
export function topSpot(l: Lot, defId: string, hosts: PlacedObject[]): { x: number; z: number; rot: number; on: string; y: number } | null {
  const q = dims(OBJ[defId], 0); for (const o of hosts) for (const t of topsOf(o)) for (let i = 0; i < 9; i++) for (let j = 0; j < 3; j++) { const X = t.x0 + ((t.x1 - t.x0) * (((i * 5 + 4) % 9) + 0.5)) / 9 - q.w / 2, Z = t.z0 + ((t.z1 - t.z0) * (((j + 1) % 3) + 0.5)) / 3 - q.d / 2; if (canPlace(l, defId, X, Z, 0, undefined, { on: o.id, y: t.y }).ok) return { x: X, z: Z, rot: 0, on: o.id, y: t.y }; } return null;
}
/** A legközelebbi szabad hely egy új bútornak; kerti holmi kint, a többi lehetőleg bent. */
export function freeSpot(l: Lot, defId: string, x: number, z: number, reach = 9): { x: number; z: number; rot: number } | null {
  const rooms = findRooms(l).ids, def = OBJ[defId], wall = def.layer === 'wall', rots = wall ? [0, 1, 2, 3] : [0], lv = levelOf(l, z), tiny = Math.max(def.w, def.d) < 1; let best: { x: number; z: number; rot: number } | null = null, bd = 1e9;
  for (let dz = -reach; dz <= reach; dz++) for (let dx = -reach; dx <= reach; dx++) for (const rot of rots) {
    const X = x + dx, Z = z + dz; if (!inLot(l, X, Z) || levelOf(l, Z) !== lv) continue; const d = Math.hypot(dx, dz) + ((rooms[idx(l, X, Z)] === 0) === !!def.outdoor ? 0 : 50); if (d >= bd) continue;
    const q = dims(def, rot), P = tiny ? { x: X + 0.5 - q.w / 2, z: Z + 0.5 - q.d / 2 } : { x: X, z: Z }; if (wall && !wallAt(l, X, Z, (rot + 2) % 4)) continue;
    if (canPlace(l, defId, P.x, P.z, rot).ok) { bd = d; best = { ...P, rot }; }
  }
  return best;
}
/** Az asztal, amely felé valaki néz: milyen messze van a széle. */
export function facingTable(l: Lot, x: number, z: number, rotY: number, far = 1.15): { edge: number; y: number; id: string } | null {
  const n = Math.sin(rotY), c = Math.cos(rotY); let best: { edge: number; y: number; id: string } | null = null;
  for (const o of Object.values(l.objects)) { const d = OBJ[o.defId]; if (!d.table || d.h < 0.6) continue; const r = rectOf(o); if (Math.abs((r.x0 + r.x1) / 2 - x) + Math.abs((r.z0 + r.z1) / 2 - z) > 4) continue; for (let t = -0.1; t < far; t += 0.02) { const a = x + n * t, b = z + c * t; if (a > r.x0 && a < r.x1 && b > r.z0 && b < r.z1) { if (!best || t < best.edge) best = { edge: t, y: 0.77, id: o.id }; break; } } }
  return best;
}
/** Fal van-e két pont között (az ajtó nem számít falnak). */
export function wallBetween(l: Lot, ax: number, az: number, bx: number, bz: number) {
  const L = Math.hypot(bx - ax, bz - az), n = Math.max(1, Math.ceil(L / 0.05)); let x = Math.floor(ax), z = Math.floor(az);
  for (let i = 1; i <= n; i++) { const X = Math.floor(ax + ((bx - ax) * i) / n), Z = Math.floor(az + ((bz - az) * i) / n); if (X === x && Z === z) continue; if (X !== x && blocksWalk(l.walls[wallKey('v', Math.max(x, X), z)])) return true; if (Z !== z && blocksWalk(l.walls[wallKey('h', X, Math.max(z, Z))])) return true; x = X; z = Z; }
  return false;
}

/** A bútorok és a falak együttes értéke. */
export function lotValue(l: Lot): number {
  let v = l.value;
  for (const o of Object.values(l.objects)) v += OBJ[o.defId].price;
  for (const w of Object.values(l.walls)) v += w.kind === 'fal' ? WALL_COST : w.kind === 'ajto' ? DOOR_COST : WINDOW_COST;
  return v;
}

/** A kapu helye a telek elején: a templomoknál középen. */
export const gateX = (l: Lot) => Math.floor(l.size.w * (l.wallH ? 0.5 : 0.4));
