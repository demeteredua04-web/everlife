import type { Lot, PlacedObject } from '../core/types';
import { OBJ } from '../data/objects';
import { blocksWalk, cells, center, DIRS, gateX, idx, inLot, isBlocking, levelOf, levels, rectOf, rows, sizeOf, solid, stride, toLocal, toWorld, wallAt, wallBetween, type Rect } from './lot';

export type Cell = [number, number];
/** Mennyire kell egy mező közepének szabadnak lennie, és milyen széles a járó ember. */
const CORE = 0.24, BODY = 0.17;
/** Lépcső alja és teteje: a kettő között lehet szintet váltani. */
export function stairEnds(l: Lot, o: PlacedObject): { low: Cell; high: Cell; hole: Cell[] } { const d = OBJ[o.defId].d / 2, a = toWorld(o, 0, d + 0.5), b = toWorld(o, 0, -d - 0.5), S = stride(l), hole: Cell[] = []; for (let i = 0; i < OBJ[o.defId].d; i++) { const p = toWorld(o, 0, -d + 0.5 + i); hole.push([Math.floor(p.x), Math.floor(p.z) + S]); } return { low: [Math.floor(a.x), Math.floor(a.z)], high: [Math.floor(b.x), Math.floor(b.z) + S], hole }; }
/** Járhatósági térkép: falak az éleken, bútorok a valódi méretükkel. */
export class Nav {
  blocked: Uint8Array; private near = new Map<number, Rect[]>(); private links = new Map<number, number>(); private D: number;
  constructor(public lot: Lot, skip?: string) {
    const W = lot.size.w, D = (this.D = rows(lot)); this.blocked = new Uint8Array(W * D);
    if (levels(lot) > 1) for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) if (!inLot(lot, x, z) || (levelOf(lot, z) > 0 && !lot.tiles[idx(lot, x, z)])) this.blocked[idx(lot, x, z)] = 1;
    for (const o of Object.values(lot.objects)) {
      if (o.id === skip) continue;
      if (OBJ[o.defId].stairs) { const e = stairEnds(lot, o); for (const [x, z] of [...cells(o), ...e.hole]) if (inLot(lot, x, z)) this.blocked[idx(lot, x, z)] = 1; if (inLot(lot, ...e.low) && inLot(lot, ...e.high)) { this.links.set(idx(lot, ...e.low), idx(lot, ...e.high)); this.links.set(idx(lot, ...e.high), idx(lot, ...e.low)); } continue; }
      if (!solid(o)) continue; const r = rectOf(o); if (r.y1 < 0.06) continue;
      for (let z = Math.floor(r.z0 - 0.6); z <= Math.floor(r.z1 + 0.6); z++) for (let x = Math.floor(r.x0 - 0.6); x <= Math.floor(r.x1 + 0.6); x++) {
        if (!inLot(lot, x, z)) continue; const i = idx(lot, x, z); (this.near.get(i) ?? this.near.set(i, []).get(i)!).push(r);
        if (r.x0 < x + 0.5 + CORE && r.x1 > x + 0.5 - CORE && r.z0 < z + 0.5 + CORE && r.z1 > z + 0.5 - CORE) this.blocked[i] = 1;
      }
    }
  }
  free(x: number, z: number) { return inLot(this.lot, x, z) && !this.blocked[idx(this.lot, x, z)]; }
  /** Elfér-e egy ember két pont között egyenesen. */
  clear(ax: number, az: number, bx: number, bz: number, b = BODY): boolean {
    const seen = [...(this.near.get(idx(this.lot, Math.floor(ax), Math.floor(az))) ?? []), ...(this.near.get(idx(this.lot, Math.floor(bx), Math.floor(bz))) ?? [])], dx = bx - ax, dz = bz - az;
    for (const r of seen) { let t0 = 0, t1 = 1; for (const [p, d, lo, hi] of [[ax, dx, r.x0 - b, r.x1 + b], [az, dz, r.z0 - b, r.z1 + b]]) { if (Math.abs(d) < 1e-6) { if (p <= lo || p >= hi) t0 = 2; continue; } const u = (lo - p) / d, v = (hi - p) / d; t0 = Math.max(t0, Math.min(u, v)); t1 = Math.min(t1, Math.max(u, v)); } if (t0 < t1 - 1e-6) return false; }
    return !wallBetween(this.lot, ax, az, bx, bz);
  }
  /** Egy lépés (8 irány) falak és bútorok figyelembevételével. */
  canStep(x: number, z: number, dx: number, dz: number): boolean {
    if (!this.free(x + dx, z + dz)) return false;
    const l = this.lot;
    if (dx && dz) {
      const kx = dx > 0 ? 1 : 3, kz = dz > 0 ? 0 : 2;
      // sarkot nem vágunk le: mindkét kerülőútnak szabadnak kell lennie, ajtón csak egyenesen
      if (!this.free(x + dx, z) || !this.free(x, z + dz) || wallAt(l, x, z, kx) || wallAt(l, x, z, kz) || wallAt(l, x + dx, z, kz) || wallAt(l, x, z + dz, kx)) return false;
    } else if (blocksWalk(wallAt(l, x, z, DIRS.findIndex(d => d[0] === dx && d[1] === dz)))) return false;
    return !this.near.has(idx(l, x, z)) || this.squeeze(x + 0.5, z + 0.5, x + dx + 0.5, z + dz + 0.5);
  }
  private squeeze(ax: number, az: number, bx: number, bz: number) { // a rossz helyről (bútor széléről) ki szabad lépni
    const inside = (this.near.get(idx(this.lot, Math.floor(ax), Math.floor(az))) ?? []).some(r => ax > r.x0 - BODY && ax < r.x1 + BODY && az > r.z0 - BODY && az < r.z1 + BODY); return inside || this.clear(ax, az, bx, bz);
  }
  /** Ahová egy lépéssel el lehet jutni, a lépcsővel együtt. */
  private next(c: number): [number, number][] {
    const w = this.lot.size.w, x = c % w, z = (c / w) | 0, r: [number, number][] = [];
    for (let dx = -1; dx <= 1; dx++) for (let dz = -1; dz <= 1; dz++) if ((dx || dz) && this.canStep(x, z, dx, dz)) r.push([idx(this.lot, x + dx, z + dz), dx && dz ? 1.4142 : 1]);
    const L = this.links.get(c); if (L !== undefined && !this.blocked[L]) r.push([L, 4]); return r;
  }
  /** Minden mező, ahová innen el lehet jutni. */
  reach(from: Cell): Uint8Array { const seen = new Uint8Array(this.blocked.length), st = [idx(this.lot, ...from)]; seen[st[0]] = 1; while (st.length) for (const [n] of this.next(st.pop()!)) if (!seen[n]) { seen[n] = 1; st.push(n); } return seen; }
  /** A* 8 irányban a legközelebbi célcelláig. A kezdőcellát nem tartalmazza az eredmény. */
  path(from: Cell, goals: Cell[]): Cell[] | null {
    const { w } = this.lot.size, n = w * this.D, gs = goals.filter(g => this.free(g[0], g[1]));
    if (!gs.length || !inLot(this.lot, from[0], from[1])) return null;
    const goal = new Uint8Array(n); gs.forEach(g => (goal[idx(this.lot, g[0], g[1])] = 1)); const flat = !this.links.size;
    const H = (x: number, z: number) => { if (!flat) return 0; let m = 1e9; for (const g of gs) { const a = Math.abs(g[0] - x), b = Math.abs(g[1] - z); m = Math.min(m, Math.max(a, b) + 0.4142 * Math.min(a, b)); } return m; };
    const g = new Float32Array(n).fill(1e9), prev = new Int32Array(n).fill(-1), closed = new Uint8Array(n);
    const s = idx(this.lot, from[0], from[1]); g[s] = 0;
    const open: [number, number][] = [[H(from[0], from[1]), s]];
    while (open.length) {
      let bi = 0; for (let i = 1; i < open.length; i++) if (open[i][0] < open[bi][0]) bi = i;
      const [, c] = open[bi]; open[bi] = open[open.length - 1]; open.pop();
      if (closed[c]) continue; closed[c] = 1;
      if (goal[c]) { const r: Cell[] = []; let k = c; while (k !== s) { r.push([k % w, (k / w) | 0]); k = prev[k]; } return r.reverse(); }
      for (const [m, cost] of this.next(c)) { const ng = g[c] + cost; if (ng < g[m] - 1e-4) { g[m] = ng; prev[m] = c; open.push([ng + H(m % w, (m / w) | 0), m]); } }
    }
    return null;
  }
  nearestFree(x: number, z: number): Cell {
    const S = stride(this.lot), lv = levelOf(this.lot, z), many = levels(this.lot) > 1;
    for (let r = 0; r < Math.max(this.lot.size.w, S); r++) { let best: Cell | null = null, bd = 1e9; for (let i = -r; i <= r; i++) for (let j = -r; j <= r; j++) if (Math.max(Math.abs(i), Math.abs(j)) === r && this.free(x + i, z + j) && (!many || levelOf(this.lot, z + j) === lv)) { const d = Math.hypot(i, j) + (r && wallBetween(this.lot, x + 0.5, z + 0.5, x + i + 0.5, z + j + 0.5) ? 1.5 : 0); if (d < bd) { bd = d; best = [x + i, z + j]; } } if (best) return best; }
    return [Math.max(0, x), Math.max(0, z)];
  }
  /** Honnan használható a tárgy. */
  approach(o: PlacedObject): Cell[] {
    const def = OBJ[o.defId], host = o.on ? this.lot.objects[o.on] : null; if (host) return this.approach(host); if (def.stairs) { const e = stairEnds(this.lot, o); return this.free(...e.low) && this.free(...e.high) ? [e.low, e.high] : []; }
    const r = rectOf(o), c = center(o), s = sizeOf(o.defId), hw = (s[3] - s[0]) / 2, mx = (s[0] + s[3]) / 2, front = def.use === 'front' || def.layer === 'wall', out: [Cell, number][] = [];
    if (def.layer === 'floor' || def.layer === 'ceiling') { const own = cells(o).filter(q => this.free(q[0], q[1])); if (own.length) return own; }
    for (let z = Math.floor(r.z0 - 1.4); z <= Math.floor(r.z1 + 1.4); z++) for (let x = Math.floor(r.x0 - 1.4); x <= Math.floor(r.x1 + 1.4); x++) {
      if (!this.free(x, z)) continue; const px = x + 0.5, pz = z + 0.5, nx = Math.max(r.x0, Math.min(r.x1, px)), nz = Math.max(r.z0, Math.min(r.z1, pz)); let d = Math.hypot(px - nx, pz - nz); if (d > 1.42) continue;
      if (front) { const q = toLocal(o, px, pz); if (q.z < s[5] - 0.05) continue; const side = Math.abs(q.x - mx) - hw; if (side > 0.55) continue; d += Math.max(0, side) * 0.8; }
      if (wallBetween(this.lot, px, pz, nx + (c.x - nx) * 0.02, nz + (c.z - nz) * 0.02)) continue; out.push([[x, z], d]);
    }
    if (!out.length) return front && isBlocking(def) ? [] : this.around(cells(o));
    const m = Math.min(...out.map(q => q[1])); return out.filter(q => q[1] <= Math.max(1.02, m + 0.12)).map(q => q[0]);
  }
  /** Pontosan hol álljon, aki a tárgyat használja. */
  stand(o: PlacedObject, x: number, z: number, gap = 0.36): { x: number; z: number } | null {
    if (o.on && this.lot.objects[o.on]) o = this.lot.objects[o.on]; const def = OBJ[o.defId], s = sizeOf(o.defId), q = toLocal(o, x, z), cl = (v: number, a: number, b: number) => (a > b ? (a + b) / 2 : Math.max(a, Math.min(b, v))); let p: { x: number; z: number };
    if (def.use === 'front') p = toWorld(o, def.w <= 1.2 ? (s[0] + s[3]) / 2 : cl(q.x, s[0] + 0.3, s[3] - 0.3), s[5] + gap);
    else { const e = [q.x - s[3], s[0] - q.x, q.z - s[5], s[2] - q.z], k = e.indexOf(Math.max(...e)); p = k < 2 ? toWorld(o, k ? s[0] - gap : s[3] + gap, cl(q.z, s[2] + 0.12, s[5] - 0.12)) : toWorld(o, cl(q.x, s[0] + 0.12, s[3] - 0.12), k === 2 ? s[5] + gap : s[2] - gap); }
    if (Math.hypot(p.x - x, p.z - z) > 1.25 || !inLot(this.lot, Math.floor(p.x), Math.floor(p.z)) || !this.clear(x, z, p.x, p.z, 0.12)) return null; return p;
  }
  /** Körbebútorozott tárgyhoz: a legközelebbi szabad cella ugyanabban a szobában. */
  private around(cs: Cell[]): Cell[] {
    let ring = cs; const seen = new Set(cs.map(c => c.join()));
    for (let i = 0; i < 3; i++) {
      const next: Cell[] = [];
      for (const [x, z] of ring) for (let k = 0; k < 4; k++) { const c: Cell = [x + DIRS[k][0], z + DIRS[k][1]]; if (seen.has(c.join()) || !inLot(this.lot, c[0], c[1]) || wallAt(this.lot, x, z, k)) continue; seen.add(c.join()); next.push(c); }
      const f = next.filter(c => this.free(c[0], c[1])); if (f.length) return f; ring = next;
    }
    return [];
  }
}
export const gateOf = (l: Lot, nav: Nav): Cell => nav.nearestFree(gateX(l), l.size.d - 1);
/** Minden használható tárgy, ami a kapu felől megközelíthető. */
export function usable(l: Lot, skip?: string): Set<string> { const nav = new Nav(l, skip), R = nav.reach(gateOf(l, nav)), s = new Set<string>(); for (const o of Object.values(l.objects)) if (o.id !== skip && nav.approach(o).some(c => R[idx(l, ...c)])) s.add(o.id); return s; }
/** Elállná-e valaminek az útját, ha ide kerülne. */
export function blocksWay(l: Lot, o: PlacedObject): string | null {
  if (o.on || !isBlocking(OBJ[o.defId])) return null; const before = usable(l, o.id), t: Lot = { ...l, objects: { ...l.objects, [o.id]: o } }, after = usable(t);
  for (const id of before) if (!after.has(id)) return `Elállná az utat ehhez: ${OBJ[l.objects[id].defId].name}.`;
  return after.has(o.id) || OBJ[o.defId].outdoor ? null : 'Itt nem lehetne odaférni hozzá.';
}
