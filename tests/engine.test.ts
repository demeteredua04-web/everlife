import { describe, expect, it } from 'vitest';
import { newGame, newSim } from '../src/sim/create';
import { Engine } from '../src/sim/engine';
import * as R from '../src/sim/rules';
import { HOUSES } from '../src/world/houses';

function game(h: number, stages: any[]) {
  const sims = stages.map((s, i) => newSim(i % 2 ? 'male' : 'female', s, 'Teszt')); sims.forEach((s, i) => { s.id = 's' + i; });
  const st = newGame('Teszt', sims, HOUSES[h].make(), 5000); st.settings.visitors = false; st.settings.aging = false; const e = new Engine(st); sims.forEach(s => { const g = e.gate(); s.position = { x: g[0] + 0.5, z: g[1] + 0.5, rotY: 0 }; }); return { e, st, sims };
}
const run = (e: Engine, min: number, dt = 0.25, f?: () => void) => { for (let t = 0; t < min; t += dt) { e.step(dt); f?.(); } };

describe('szabad akarat', () => {
  for (const [i, stages] of [[0, ['felnott']], [1, ['felnott', 'ifjuFelnott', 'kisiskolas']], [2, ['felnott', 'felnott', 'kamasz', 'ovodas', 'idos', 'ujszulott']]] as [number, string[]][])
    it(`3 napig ellátják magukat: ${HOUSES[i].name}`, () => {
      const { e, sims } = game(i, stages); let low = 0, n = 0; const ev: string[] = []; e.onEvent = x => ev.push(x.text);
      run(e, 3 * 1440, 0.25, () => { for (const s of sims) { n++; if (Math.min(s.needs.ehseg, s.needs.energia, s.needs.mosdo) < 8) low++; } });
      const acc = ev.filter(t => t.includes('földön') || t.includes('nem ért ki'));
      console.log(HOUSES[i].name, 'kritikus idő', (100 * low / n).toFixed(1) + '%', acc.length, 'baj;', sims.map(s => Object.values(s.needs).map(Math.round).join('/')).join(' | '));
      expect(low / n).toBeLessThan(0.05); expect(acc.length).toBeLessThanOrEqual(1);
    }, 60000);
});
describe('munka, társas élet, utasítások', () => {
  it('dolgozni megy, hazaér és pénzt hoz', () => { const { e, st, sims } = game(0, ['felnott']); e.setCareer(sims[0], 'iroda'); sims[0].stats.lastDuty = 0; const m = st.money; run(e, 200); expect(sims[0].location).toBe('work'); run(e, 480); expect(sims[0].location).toBe('home'); expect(st.money).toBeGreaterThan(m + 250); });
  it('a gyerek iskolába megy', () => { const { e, sims } = game(1, ['felnott', 'kisiskolas']); run(e, 90); expect(sims[1].location).toBe('school'); });
  it('festésből pénz lesz', () => { const { e, st, sims } = game(0, ['felnott']); st.settings.freeWill = false; const o = Object.values(e.lot.objects).find(o => o.defId === 'festoallvany')!; const m = st.money; e.command(sims[0], 'festes', { targetObjectId: o.id }); run(e, 140); expect(st.money).toBeGreaterThan(m); expect(sims[0].stats.festmeny).toBe(1); });
  it('beszélgetéstől nő a barátság', () => { const { e, st, sims } = game(0, ['felnott', 'felnott']); st.settings.freeWill = false; for (let i = 0; i < 4; i++) { e.command(sims[0], 'beszelgetes', { targetSimId: 's1' }); run(e, 40); } expect(R.rel(st, 's0', 's1').friendship).toBeGreaterThan(8); });
  it('gyerekvállalás: megszületik, a gyerek a családhoz tartozik', () => { const { e, sims } = game(1, ['ifjuFelnott', 'ifjuFelnott']); sims[0].pregnancy = { daysLeft: 1, otherParentId: 's1' }; run(e, 1440); expect(e.members.length).toBe(3); expect(e.members[2].parentIds).toEqual(['s0', 's1']); expect(e.members[2].stage).toBe('ujszulott'); });
  it('az újszülött nem öregszik a születése éjszakáján', () => { const { e, sims } = game(1, ['ifjuFelnott', 'ifjuFelnott']); e.st.settings.stageDays.ujszulott = 1; sims[0].pregnancy = { daysLeft: 1, otherParentId: 's1' }; let stage = ''; e.onBaby = b => { stage = b.id; }; for (let i = 0; !stage && i < 9000; i++) e.step(0.25); expect(e.st.sims[stage].stage).toBe('ujszulott'); });
  it('legfeljebb 10 fő', () => { const { e, sims } = game(2, Array(10).fill('felnott')); sims[0].pregnancy = { daysLeft: 1, otherParentId: 's1' }; e.birth(sims[0]); expect(e.members.length).toBe(10); });
  it('az állapot JSON-ná alakítható és folytatható', () => { const { e, st } = game(0, ['felnott']); run(e, 60); const e2 = new Engine(JSON.parse(JSON.stringify(st))); run(e2, 300); expect(e2.st.time.minute).toBeGreaterThan(800); });
});
