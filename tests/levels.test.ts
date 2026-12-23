import { describe, expect, it, vi } from 'vitest';
vi.mock('../src/render/materials', () => { const m = () => ({ clone() { return {}; } }); return { material: m, surfaceMaterial: m, roofMaterial: m }; });
import { OBJ } from '../src/data/objects';
import { HOUSES } from '../src/world/houses';
import { canPlace, center, climbAt, findRooms, idx, levelOf, levels, LEVEL_H, stride, wallKey } from '../src/world/lot';
import { gateOf, Nav, stairEnds, usable } from '../src/world/nav';
import { addStorey, dropStorey, stairSpot, storeyPlan } from '../src/world/storey';
import { buildRoof } from '../src/render/roof';
import { Engine } from '../src/sim/engine';
import { newGame, newSim } from '../src/sim/create';
import type { Lot, PlacedObject } from '../src/core/types';

const put = (l: Lot, id: string, defId: string, x: number, z: number, rot = 0): PlacedObject => (l.objects[id] = { id, defId, x, z, rot, colors: [...OBJ[defId].colors], state: {} });
const two = (k = 0) => { const l = HOUSES[k].make(); addStorey(l, false); const s = stairSpot(l, 0); if (s) put(l, 'lepcso1', 'lepcso', s.x, s.z, s.rot); return { l, s }; };

describe('emelet', () => {
  it('minden kész házra kerülhet emelet, és oda lépcső', () => {
    HOUSES.forEach((h, k) => { const { l, s } = two(k); expect(levels(l), h.id).toBe(2); expect(s, h.id).toBeTruthy(); expect(findRooms(l).ids.slice(stride(l) * l.size.w).some(v => v > 0)).toBe(true); });
  });
  it('a lépcsőn föl lehet jutni, nélküle nem', () => {
    const { l } = two(); const o = l.objects.lepcso1, e = stairEnds(l, o), nav = new Nav(l), R = nav.reach(gateOf(l, nav)); expect(R[idx(l, ...e.high)]).toBe(1);
    delete l.objects.lepcso1; const n2 = new Nav(l); expect(n2.reach(gateOf(l, n2))[idx(l, ...e.high)]).toBe(0);
  });
  it('a kész házban továbbra is minden elérhető', () => { for (const k of [0, 1, 2]) { const before = usable(HOUSES[k].make()), after = usable(two(k).l); for (const id of before) expect(after.has(id), id).toBe(true); } });
  it('lépcső csak emelet alá, bútor csak padlóra, nyílás fölé semmi', () => {
    const plain = HOUSES[0].make(); expect(canPlace(plain, 'lepcso', 7, 8, 0).ok).toBe(false);
    const { l } = two(), S = stride(l), h = stairEnds(l, l.objects.lepcso1).hole[1]; expect(canPlace(l, 'szek', 0, S, 0).why).toContain('padló'); expect(canPlace(l, 'szek', h[0], h[1], 0).ok).toBe(false);
  });
  it('a magasság a lépcsőn folyamatosan nő', () => { const { l } = two(), o = l.objects.lepcso1, c = center(o); expect(climbAt(l, c.x, c.z)).toBeCloseTo(LEVEL_H / 2, 1); expect(climbAt(l, -5, -5)).toBeNull(); });
  it('bontáskor a szint és a lépcső is eltűnik', () => { const { l } = two(); put(l, 'fenn', 'szek', 6, stride(l) + 6); const g = dropStorey(l); expect(g).toContain('fenn'); expect(g).toContain('lepcso1'); expect(levels(l)).toBe(1); expect(Object.keys(l.walls).every(k => +k.split(',')[1] <= l.size.d)).toBe(true); });
  it('valaki fölmegy, majd lejön', () => {
    const lot = two().l, s = newSim('female', 'felnott'), st = newGame('Próba', [s], lot, 1000), e = new Engine(st), me = st.sims[s.id]; st.settings.freeWill = false; const S = stride(e.lot), high = stairEnds(e.lot, e.lot.objects.lepcso1).high, low = e.gate();
    e.command(me, 'odamegy', { cell: high }); let top = 0, jump = 0, py = 0, pz = me.position.z; for (let i = 0; i < 900 && (me.queue.length || i < 5); i++) { e.step(0.1); const n = levelOf(e.lot, me.position.z), y = n * LEVEL_H + (me.position.h ?? 0), z = me.position.z - n * S; jump = Math.max(jump, Math.abs(y - py), Math.abs(z - pz)); py = y; pz = z; top = Math.max(top, y); } expect(levelOf(e.lot, me.position.z)).toBe(1); expect(top).toBeCloseTo(LEVEL_H, 1); expect(jump).toBeLessThan(0.9);
    e.command(me, 'odamegy', { cell: low }); for (let i = 0; i < 900 && (me.queue.length || i < 5); i++) e.step(0.1); expect(levelOf(e.lot, me.position.z)).toBe(0); expect(me.position.h).toBeUndefined();
  });
});
describe('tető', () => {
  it('minden formája a ház fölé kerül, és a falak tetejénél nem kezdődik mélyebben az eresznél', () => {
    for (const kind of ['nyereg', 'kontyolt', 'felnyereg', 'lapos'] as const) for (const turn of [false, true]) { const { l } = two(2); l.roof = { kind, pattern: 'cserep', color: '#a5583f', pitch: 0.6, turn }; const n = 1, g = buildRoof(l, findRooms(l).ids, n, 2.7); let lo = 9, hi = -9, c = 0; g.traverse(o => { const p = (o as any).geometry?.attributes.position; if (p) for (let i = 0; i < p.count; i++) { const y = p.getY(i) + o.position.y; expect(Number.isFinite(y)).toBe(true); lo = Math.min(lo, y); hi = Math.max(hi, y); c++; } }); expect(c, kind).toBeGreaterThan(100); expect(lo, kind).toBeGreaterThan(1.9); expect(hi, kind).toBeLessThan(9); }
    const l = HOUSES[0].make(); l.roof = { kind: 'nincs', pattern: 'cserep', color: '#a5583f', pitch: 0.6 }; expect(buildRoof(l, findRooms(l).ids, 0, 2.7).children.length).toBe(0); expect(storeyPlan(l).cost).toBeGreaterThan(0); void wallKey;
  });
});
