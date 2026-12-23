import { describe, expect, it } from 'vitest';
import { migrate } from '../src/core/save';
import { OBJ } from '../src/data/objects';
import { CLOTH, CLOTHES } from '../src/data/looks';
import { HOUSES } from '../src/world/houses';
import { CHURCHES } from '../src/world/churches';
import { findRooms, idx } from '../src/world/lot';
import { newGame, newPriest, newSim, SAVE_VERSION } from '../src/sim/create';
import { Engine } from '../src/sim/engine';

describe('templomok', () => {
  for (const c of CHURCHES) it(`${c.name}: tágas, van oltára, padja, és a kaputól el lehet jutni a szentélyig`, () => {
    const l = c.make(), O = Object.values(l.objects); expect([l.size.w, l.size.d]).toEqual([32, 48]); for (const o of O) expect(OBJ[o.defId], o.defId).toBeTruthy();
    expect(O.filter(o => o.defId === 'templompad').length).toBeGreaterThanOrEqual(6); expect(O.some(o => o.defId === c.at)).toBe(true); const r = findRooms(l); expect(r.ids[idx(l, c.priest[0], c.priest[1])]).toBeGreaterThan(0);
    const s = newSim('male', 'felnott', 'Teszt'); s.id = 's0'; const st = newGame('Teszt', [s], HOUSES[1].make(), 5000); st.settings.freeWill = false; const e = new Engine(st); expect(e.goOut(c.id, ['s0'])).toBe(true);
    for (let t = 0; t < 3; t += 0.25) e.step(0.25); e.clearQueue(s); e.command(s, 'odamegy', { cell: [c.priest[0], c.priest[1] + 4] }); for (let t = 0; t < 60; t += 0.25) e.step(0.25); expect(Math.hypot(s.position.x - c.priest[0], s.position.z - c.priest[1] - 4)).toBeLessThan(2);
  });
  it('az ortodox templomban háromajtós ikonosztáz áll', () => { const l = CHURCHES.find(c => c.id === 'templom_ort')!.make(); expect(Object.values(l.objects).some(o => o.defId === 'nagyikonosztaz')).toBe(true); });
  it('a papok liturgikus ruhában vannak, az ortodox pap szakállas', () => {
    const o = newPriest('a', true).appearance, k = newPriest('b', false).appearance; expect(o.vest).toBe('felon_arany'); expect(o.facialHair.style).toBe('hosszuszakall'); expect(k.vest).toBe('romai_bordo'); expect(k.outfits.templom.items.some(i => i.id === 'alba')).toBe(true);
  });
  it('papi ruha nem választható a szerkesztőben', () => { for (const id of ['alba', 'sticharion', 'reverenda']) expect((CLOTH[id] as { pap?: boolean }).pap, id).toBe(true); expect(CLOTHES.filter(c => !(c as { pap?: boolean }).pap).length).toBeGreaterThan(60); });
  it('régi, templomban abbahagyott mentésből a család hazakerül', () => {
    const s = newSim('male', 'felnott', 'Teszt'); s.id = 's0'; const st = newGame('Teszt', [s], HOUSES[1].make(), 5000), e = new Engine(st); expect(e.goOut('templom_kat', ['s0'])).toBe(true);
    const old = JSON.parse(JSON.stringify(st)); old.saveVersion = 5; const m = migrate(old); expect(m.saveVersion).toBe(SAVE_VERSION); const e2 = new Engine(m); expect(e2.lot.id).not.toBe('templom_kat'); for (let t = 0; t < 30; t += 0.25) e2.step(0.25); expect(e2.members[0].location).toBe('home');
  });
});
