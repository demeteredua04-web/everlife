import type { Lot, PlacedObject } from '../core/types';
import { OBJ } from '../data/objects';
import { blocksWalk, cells, DIRS, idx, inLot, isBlocking, wallAt } from './lot';

export type Cell = [number, number];
/** Járhatósági térkép: falak az éleken, bútorok a cellákon. */
export class Nav {
  blocked: Uint8Array;
  constructor(public lot: Lot) {
    this.blocked = new Uint8Array(lot.size.w * lot.size.d);
    for (const o of Object.values(lot.objects)) if (isBlocking(OBJ[o.defId])) for (const [x, z] of cells(o)) if (inLot(lot, x, z)) this.blocked[idx(lot, x, z)] = 1;
  }
  free(x: number, z: number) { return inLot(this.lot, x, z) && !this.blocked[idx(this.lot, x, z)]; }
  /** Egy lépés (8 irány) falak és bútorok figyelembevételével. */
  canStep(x: number, z: number, dx: number, dz: number): boolean {
    if (!this.free(x + dx, z + dz)) return false;
    const l = this.lot;
    if (dx && dz) {
      const kx = dx > 0 ? 1 : 3, kz = dz > 0 ? 0 : 2;
      // sarkot nem vágunk le: mindkét kerülőútnak szabadnak kell lennie, ajtón csak egyenesen
      return this.free(x + dx, z) && this.free(x, z + dz) && !wallAt(l, x, z, kx) && !wallAt(l, x, z, kz) && !wallAt(l, x + dx, z, kz) && !wallAt(l, x, z + dz, kx);
    }
    const k = DIRS.findIndex(d => d[0] === dx && d[1] === dz);
    return !blocksWalk(wallAt(l, x, z, k));
  }
  /** A* 8 irányban a legközelebbi célcelláig. A kezdőcellát nem tartalmazza az eredmény. */
  path(from: Cell, goals: Cell[]): Cell[] | null {
    const { w, d } = this.lot.size, n = w * d;
    const gs = goals.filter(g => this.free(g[0], g[1]));
    if (!gs.length || !inLot(this.lot, from[0], from[1])) return null;
    const goal = new Uint8Array(n); gs.forEach(g => (goal[idx(this.lot, g[0], g[1])] = 1));
    const H = (x: number, z: number) => { let m = 1e9; for (const g of gs) { const a = Math.abs(g[0] - x), b = Math.abs(g[1] - z); m = Math.min(m, Math.max(a, b) + 0.4142 * Math.min(a, b)); } return m; };
    const g = new Float32Array(n).fill(1e9), prev = new Int32Array(n).fill(-1), closed = new Uint8Array(n);
    const s = idx(this.lot, from[0], from[1]); g[s] = 0;
    const open: [number, number][] = [[H(from[0], from[1]), s]];
    while (open.length) {
      let bi = 0; for (let i = 1; i < open.length; i++) if (open[i][0] < open[bi][0]) bi = i;
      const [, c] = open[bi]; open[bi] = open[open.length - 1]; open.pop();
      if (closed[c]) continue; closed[c] = 1;
      const cx = c % w, cz = (c / w) | 0;
      if (goal[c]) { const r: Cell[] = []; let k = c; while (k !== s) { r.push([k % w, (k / w) | 0]); k = prev[k]; } return r.reverse(); }
      for (let dx = -1; dx <= 1; dx++) for (let dz = -1; dz <= 1; dz++) {
        if ((!dx && !dz) || !this.canStep(cx, cz, dx, dz)) continue;
        const m = idx(this.lot, cx + dx, cz + dz), ng = g[c] + (dx && dz ? 1.4142 : 1);
        if (ng < g[m] - 1e-4) { g[m] = ng; prev[m] = c; open.push([ng + H(cx + dx, cz + dz), m]); }
      }
    }
    return null;
  }
  nearestFree(x: number, z: number): Cell {
    for (let r = 0; r < Math.max(this.lot.size.w, this.lot.size.d); r++) for (let i = -r; i <= r; i++) for (let j = -r; j <= r; j++)
      if (Math.max(Math.abs(i), Math.abs(j)) === r && this.free(x + i, z + j)) return [x + i, z + j];
    return [Math.max(0, x), Math.max(0, z)];
  }
  /** Honnan használható a tárgy. */
  approach(o: PlacedObject): Cell[] {
    const def = OBJ[o.defId], cs = cells(o), set = new Set(cs.map(c => c.join())), out: Cell[] = [];
    if (!isBlocking(def)) { const own = cs.filter(c => this.free(c[0], c[1])); return own.length ? own : this.around(cs); }
    for (const [x, z] of cs) for (let k = 0; k < 4; k++) {
      if (def.use === 'front' && k !== o.rot) continue;
      const nx = x + DIRS[k][0], nz = z + DIRS[k][1];
      if (set.has([nx, nz].join()) || !this.free(nx, nz) || wallAt(this.lot, x, z, k)) continue;
      out.push([nx, nz]);
    }
    return out.length || def.use === 'front' ? out : this.around(cs);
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
