import type { Lot, PlacedObject, Wall } from '../core/types';
import { OBJ, type ObjDef } from '../data/objects';

export const WALL_H = 2.7;
export const wallKey = (o: 'h' | 'v', x: number, z: number) => `${o}:${x},${z}`;
export function parseWall(k: string): { o: 'h' | 'v'; x: number; z: number } { const [o, r] = k.split(':'); const [x, z] = r.split(','); return { o: o as 'h' | 'v', x: +x, z: +z }; }
export const WALL_COST = 40, DOOR_COST = 120, WINDOW_COST = 90, FLOOR_COST = 8, PAINT_COST = 5;
export const OUTER_WALL = { color: '#efe4d2', pattern: 'sima' };

export function emptyLot(id: string, name: string, w: number, d: number): Lot {
  return { id, name, size: { w, d }, value: 0, tiles: new Array(w * d).fill(null), walls: {}, objects: {} };
}
export const inLot = (l: Lot, x: number, z: number) => x >= 0 && z >= 0 && x < l.size.w && z < l.size.d;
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

/** Forgatás után elfoglalt méret */
export const dims = (def: ObjDef, rot: number) => (rot % 2 ? { w: def.d, d: def.w } : { w: def.w, d: def.d });
export function cells(o: { defId: string; x: number; z: number; rot: number }): [number, number][] {
  const { w, d } = dims(OBJ[o.defId], o.rot); const r: [number, number][] = [];
  for (let i = 0; i < w; i++) for (let j = 0; j < d; j++) r.push([o.x + i, o.z + j]);
  return r;
}
export const center = (o: { defId: string; x: number; z: number; rot: number }) => { const { w, d } = dims(OBJ[o.defId], o.rot); return { x: o.x + w / 2, z: o.z + d / 2 }; };
/** Helyi pont (x jobbra, z előre) átszámítása világ-koordinátára. */
export function toWorld(o: PlacedObject, lx: number, lz: number) {
  const c = center(o), a = (o.rot * Math.PI) / 2, s = Math.sin(a), k = Math.cos(a);
  return { x: c.x + lx * k + lz * s, z: c.z - lx * s + lz * k };
}
export const isBlocking = (def: ObjDef) => (def.layer ?? 'normal') === 'normal';

/** Összefüggő, falakkal zárt területek. 0 = kint, 1.. = szobák. */
export function findRooms(l: Lot): { ids: Int16Array; count: number } {
  const { w, d } = l.size, ids = new Int16Array(w * d).fill(-1);
  let count = 0;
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
  const border = (x: number, z: number) => x === 0 || z === 0 || x === w - 1 || z === d - 1;
  for (let z = 0; z < d; z++) for (let x = 0; x < w; x++) if (border(x, z) && ids[idx(l, x, z)] === -1) {
    // a szélen lévő, de teljesen falazott cella is szoba
    let open = false;
    for (let k = 0; k < 4; k++) if (!inLot(l, x + DIRS[k][0], z + DIRS[k][1]) && !wallAt(l, x, z, k)) open = true;
    if (open) flood(x, z, 0);
  }
  for (let z = 0; z < d; z++) for (let x = 0; x < w; x++) if (ids[idx(l, x, z)] === -1) flood(x, z, ++count);
  return { ids, count };
}

export function canPlace(l: Lot, defId: string, x: number, z: number, rot: number, ignore?: string): { ok: boolean; why?: string } {
  const def = OBJ[defId], cs = cells({ defId, x, z, rot }), layer = def.layer ?? 'normal';
  for (const [cx, cz] of cs) if (!inLot(l, cx, cz)) return { ok: false, why: 'Ez már a telken kívül van.' };
  const set = new Set(cs.map(c => c.join()));
  for (const o of Object.values(l.objects)) {
    if (o.id === ignore || (OBJ[o.defId].layer ?? 'normal') !== layer) continue;
    if (layer === 'wall') { if (o.x === x && o.z === z && o.rot === rot) return { ok: false, why: 'Ezen a falon már van valami.' }; continue; }
    if (cells(o).some(c => set.has(c.join()))) return { ok: false, why: 'Itt már áll valami.' };
  }
  if (layer === 'wall') {
    const w = wallAt(l, x, z, (rot + 2) % 4);
    return w && w.kind === 'fal' ? { ok: true } : { ok: false, why: 'Ez falra való: tedd közvetlenül egy fal mellé.' };
  }
  for (const [cx, cz] of cs) for (let k = 0; k < 4; k++) {
    const w = wallAt(l, cx, cz, k); if (!w) continue;
    if (layer !== 'ceiling' && set.has([cx + DIRS[k][0], cz + DIRS[k][1]].join())) return { ok: false, why: 'Fal van útban.' };
    if (layer === 'normal' && w.kind === 'ajto') return { ok: false, why: 'Az ajtó elé nem tehetsz bútort.' };
  }
  return { ok: true };
}

/** A legközelebbi szabad hely egy új bútornak; kerti holmi kint, a többi lehetőleg bent. */
export function freeSpot(l: Lot, defId: string, x: number, z: number, reach = 9): { x: number; z: number; rot: number } | null {
  const rooms = findRooms(l).ids, def = OBJ[defId], rots = def.layer === 'wall' ? [0, 1, 2, 3] : [0]; let best: { x: number; z: number; rot: number } | null = null, bd = 1e9;
  for (let dz = -reach; dz <= reach; dz++) for (let dx = -reach; dx <= reach; dx++) for (const rot of rots) {
    const X = x + dx, Z = z + dz; if (!inLot(l, X, Z)) continue; const d = Math.hypot(dx, dz) + ((rooms[idx(l, X, Z)] === 0) === !!def.outdoor ? 0 : 50);
    if (d < bd && canPlace(l, defId, X, Z, rot).ok) { bd = d; best = { x: X, z: Z, rot }; }
  }
  return best;
}

/** A bútorok és a falak együttes értéke. */
export function lotValue(l: Lot): number {
  let v = l.value;
  for (const o of Object.values(l.objects)) v += OBJ[o.defId].price;
  for (const w of Object.values(l.walls)) v += w.kind === 'fal' ? WALL_COST : w.kind === 'ajto' ? DOOR_COST : WINDOW_COST;
  return v;
}
