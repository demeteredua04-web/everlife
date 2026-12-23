import { describe, expect, it } from 'vitest';
import { migrate } from '../src/core/save';
import { ACTION } from '../src/data/actions';
import { OBJ } from '../src/data/objects';
import { cookTime, RECIPE, RECIPES } from '../src/data/recipes';
import { newGame, newSim } from '../src/sim/create';
import { Engine } from '../src/sim/engine';
import * as H from '../src/sim/home';
import { HOUSES } from '../src/world/houses';
import { canPlace, center, rectOf, settle, toWorld, topsOf } from '../src/world/lot';
import { blocksWay } from '../src/world/nav';

function game(h: number, stages: any[]) {
  const sims = stages.map((s, i) => newSim(i % 2 ? 'male' : 'female', s, 'Teszt')); sims.forEach((s, i) => { s.id = 's' + i; s.freeWill = false; });
  const st = newGame('Teszt', sims, HOUSES[h].make(), 5000); st.settings.visitors = false; st.settings.aging = false; const e = new Engine(st);
  sims.forEach((s, i) => { const g = e.gate(); s.position = { x: g[0] + 0.5 - i, z: g[1] + 0.5, rotY: 0 }; }); return { e, st, sims };
}
const run = (e: Engine, min: number, f?: () => void) => { for (let t = 0; t < min; t += 0.25) { e.step(0.25); f?.(); } };
const find = (e: Engine, id: string) => Object.values(e.lot.objects).find(o => o.defId === id)!;

describe('ételek', () => {
  it('sokféle recept, mind rendben', () => { expect(RECIPES.length).toBeGreaterThan(25); expect(new Set(RECIPES.map(r => r.id)).size).toBe(RECIPES.length); for (const r of RECIPES) { expect(r.food).toBeGreaterThan(30); expect(cookTime(r, 12)).toBeGreaterThan(cookTime(r, 1)); } expect(OBJ.etel.hidden).toBe(true); });
  it('családi adag az asztalra kerül, mindenki eszik belőle, a maradék hűtőbe tehető és melegítik', () => {
    const { e, sims } = game(0, ['felnott', 'felnott', 'kisiskolas']); e.st.time.day = 6; e.house.fridge = []; for (const s of sims) s.needs.ehseg = 40;
    e.command(sims[0], 'fozes', { targetObjectId: find(e, 'tuzhely').id, recipe: 'husleves', portions: 4 }); const money = e.st.money; let served = 0, ate = new Set<string>();
    run(e, 260, () => { served = Math.max(served, H.dishes(e)[0]?.state.portions ?? 0); for (const s of sims) if (s.queue[0]?.actionId === 'eves' && s.queue[0].phase === 'do') ate.add(s.id); });
    expect(served).toBe(4); expect([...ate].sort()).toEqual(['s0', 's1', 's2']); expect(e.st.money).toBeLessThan(money); const d = H.dishes(e)[0]; expect(d.state.portions).toBe(1); expect(e.lot.objects[d.on!]).toBeTruthy();
    e.command(sims[1], 'elrak', { targetObjectId: d.id }); run(e, 40); expect(H.dishes(e).length).toBe(0); expect(H.leftovers(e)).toBe(1);
    sims[1].needs.ehseg = 20; e.command(sims[1], 'foetel', { targetObjectId: find(e, 'huto').id, recipe: 'husleves' }); let heat = false; run(e, 80, () => { if (sims[1].queue[0]?.actionId === 'melegit' && sims[1].queue[0].phase === 'do') heat = true; }); expect(heat).toBe(true); expect(H.leftovers(e)).toBe(0); expect(sims[1].needs.ehseg).toBeGreaterThan(60);
  });
  it('egy adagból nem marad', () => { const { e, sims } = game(0, ['felnott']); e.house.fridge = []; e.command(sims[0], 'fozes', { targetObjectId: find(e, 'tuzhely').id, recipe: 'tojasrantotta', portions: 1 }); run(e, 120); expect(H.dishes(e).length + H.leftovers(e)).toBe(0); expect(sims[0].stats.fozott).toBe(1); });
  it('ami kint marad, megromlik', () => { const { e, sims } = game(0, ['felnott']); H.serve(e, sims[0], { food: 'porkolt', portions: 3, quality: 5, born: e.now }); sims[0].needs.energia = 100; run(e, 10 * 60); const d = H.dishes(e)[0]; expect(d.state.bad).toBe(true); expect(e.available(sims[0], ACTION.szed, d).ok).toBe(false); expect(e.available(sims[0], ACTION.kidob, d).ok).toBe(true); });
  it('régi mentés adagjai a hűtőbe kerülnek', () => { const { st } = game(0, ['felnott']); const o = JSON.parse(JSON.stringify(st)); o.saveVersion = 4; const h = o.households.csalad; delete h.fridge; h.meals = 5; h.mealQuality = 6; const m = migrate(o); expect(m.households.csalad.fridge![0].portions).toBe(5); expect(RECIPE[m.households.csalad.fridge![0].food]).toBeTruthy(); });
});
describe('posta', () => {
  it('a számla befizethető, a lejártat levonják', () => {
    const { e, sims } = game(0, ['felnott']); expect(H.mailbox(e)).toBeTruthy(); H.putMail(e, { kind: 'szamla', from: 'x', title: 'Vízszámla', text: '', amount: 100, due: 1 }); H.putMail(e, { kind: 'szamla', from: 'x', title: 'Áram', text: '', amount: 50, due: 9 }); expect(H.mailbox(e)!.state.art).toBe(1);
    let open = 0; e.onMail = () => open++; e.command(sims[0], 'posta', { targetObjectId: H.mailbox(e)!.id }); run(e, 40); expect(open).toBe(1); expect(H.waitingMail(e).length).toBe(0); expect(H.mailbox(e)!.state.art).toBe(0);
    const m0 = e.st.money; expect(H.payBill(e, e.st.mail!.find(m => m.amount === 50)!)).toBe(true); expect(e.st.money).toBe(m0 - 50); e.st.time.day = 2; H.overdue(e); expect(e.st.money).toBe(m0 - 160);
  });
});
describe('közös program', () => {
  it('tévézés közben közelebb kerülnek egymáshoz', () => { const { e, sims, st } = game(1, ['felnott', 'felnott']); sims[1].lastName = 'Más'; const tv = find(e, 'tv'); const f0 = st.relationships['s0|s1']?.friendship ?? 0; for (const s of sims) e.command(s, 'tevezes', { targetObjectId: e.spare(tv, s) }); run(e, 90); expect(st.relationships['s0|s1'].friendship).toBeGreaterThan(f0 + 2); expect(sims[0].moodlets.some(m => m.id === 'kozosprogram')).toBe(true); });
});
describe('szabad lerakás', () => {
  const lot = () => HOUSES[0].make();
  it('tört helyre is tehető, falba nem lóg', () => { const l = lot(), p = settle(l, { defId: 'szobanoveny', x: 5.02, z: 9.37, rot: 0 }), r = rectOf({ defId: 'szobanoveny', ...p, rot: 0 }); expect(r.x0).toBeGreaterThanOrEqual(5.07); expect(canPlace(l, 'kertiszek', 2.35, 17.65, 1).ok).toBe(true); expect(canPlace(l, 'komod', 4.5, 7, 0).ok).toBe(false); });
  it('ajtó elé és járatba nem enged', () => { const l = lot(); expect(canPlace(l, 'komod', 7, 12.05, 0).ok).toBe(false); const o = { id: 'x', defId: 'kanape', x: 11.2, z: 9.3, rot: 0, colors: [], state: {} }; void o; const w = { id: 'y', defId: 'gardrob', x: 11.4, z: 7.1, rot: 0, colors: [], state: {} }; expect(canPlace(l, 'gardrob', w.x, w.z, 0).ok && !blocksWay(l, w)).toBe(false); });
  it('asztalra tett tárgy ott marad és nem lóg le', () => { const l = lot(), a = Object.values(l.objects).find(o => o.defId === 'asztal')!, t = topsOf(a)[0], c = center(a); expect(canPlace(l, 'tarsasjatek', c.x - 0.5, c.z - 0.5, 0, undefined, { on: a.id, y: t.y }).ok).toBe(true); expect(canPlace(l, 'tarsasjatek', t.x1 - 0.6, c.z - 0.5, 0, undefined, { on: a.id, y: t.y }).ok).toBe(false); expect(toWorld(a, 0, 0).x).toBeCloseTo(c.x); });
});
