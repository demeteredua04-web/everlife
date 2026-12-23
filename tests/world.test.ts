import { describe, expect, it } from 'vitest';
import type { Wall } from '../src/core/types';
import { OBJ, OBJECTS } from '../src/data/objects';
import { ACTION } from '../src/data/actions';
import { HOUSES } from '../src/world/houses';
import { canPlace, emptyLot, findRooms, idx, wallKey } from '../src/world/lot';
import { Nav } from '../src/world/nav';

const W = (kind: Wall['kind'] = 'fal'): Wall => ({ kind, variant: '', colorA: '#fff', colorB: '#fff', patternA: 'sima', patternB: 'sima' });
describe('útkeresés', () => {
  it('megkerüli a falat', () => { const l = emptyLot('t', 't', 8, 8); for (let z = 0; z < 7; z++) l.walls[wallKey('v', 4, z)] = W(); const p = new Nav(l).path([2, 2], [[6, 2]])!; expect(p.some(c => c[1] === 7)).toBe(true); });
  it('ablakon nem, ajtón átmegy', () => {
    const l = emptyLot('t', 't', 8, 8); for (let z = 0; z < 8; z++) l.walls[wallKey('v', 4, z)] = W('ablak'); expect(new Nav(l).path([2, 2], [[6, 2]])).toBe(null);
    l.walls[wallKey('v', 4, 5)] = W('ajto'); const p = new Nav(l).path([2, 2], [[6, 2]])!; const i = p.findIndex(c => c[0] === 4); expect(p[i][1]).toBe(5); expect(p[i - 1][1]).toBe(5);
  });
  it('bútort kikerül, sarkot nem vág le', () => { const l = emptyLot('t', 't', 6, 6); l.objects.a = { id: 'a', defId: 'szek', x: 2, z: 2, rot: 0, colors: [], state: {} }; const n = new Nav(l), p = n.path([1, 2], [[3, 2]])!; expect(p.some(c => c[0] === 2 && c[1] === 2)).toBe(false); expect(n.canStep(1, 2, 1, 1)).toBe(false); });
});
describe('szobák és lerakás', () => {
  it('felismeri a zárt szobát', () => { const l = emptyLot('t', 't', 8, 8); for (let i = 2; i < 5; i++) { l.walls[wallKey('h', i, 2)] = W(); l.walls[wallKey('h', i, 5)] = W(i === 3 ? 'ajto' : 'fal'); l.walls[wallKey('v', 2, i)] = W(); l.walls[wallKey('v', 5, i)] = W(); } const r = findRooms(l); expect(r.count).toBe(1); expect(r.ids[idx(l, 3, 3)]).toBe(1); expect(r.ids[idx(l, 0, 0)]).toBe(0); });
  it('érvénytelen helyre nem tehető bútor', () => { const l = emptyLot('t', 't', 6, 6); expect(canPlace(l, 'franciaagy', 5, 0, 0).ok).toBe(false); expect(canPlace(l, 'tukor', 2, 2, 0).ok).toBe(false); l.walls[wallKey('v', 3, 2)] = W(); expect(canPlace(l, 'asztal', 2, 2, 0).ok).toBe(false); expect(canPlace(l, 'asztal', 3, 2, 0).ok).toBe(true); });
});
describe('katalógus', () => {
  it('legalább 30 bútor, mind használható', () => { expect(OBJECTS.length).toBeGreaterThanOrEqual(30); expect(new Set(OBJECTS.map(o => o.id)).size).toBe(OBJECTS.length); for (const o of OBJECTS) { expect(o.actions.length).toBeGreaterThan(0); for (const a of o.actions) expect(ACTION[a], a).toBeTruthy(); } });
});
describe('kész házak', () => {
  for (const h of HOUSES) it(h.name + ': minden szabályosan áll és elérhető', () => {
    const l = h.make(), nav = new Nav(l), gate: [number, number] = nav.nearestFree(Math.floor(l.size.w * 0.4), l.size.d - 1), bad: string[] = [];
    for (const o of Object.values(l.objects)) {
      const r = canPlace(l, o.defId, o.x, o.z, o.rot, o.id); if (!r.ok) bad.push(`${o.defId} ${o.x},${o.z}: ${r.why}`);
      const g = nav.approach(o); if (!g.length || !nav.path(gate, g) && !g.some(c => c[0] === gate[0] && c[1] === gate[1])) if (OBJ[o.defId].cat !== 'Kert') bad.push(`${o.defId} ${o.x},${o.z} nem érhető el`);
    }
    expect(bad).toEqual([]); expect(findRooms(l).count).toBeGreaterThanOrEqual(3);
  });
});
