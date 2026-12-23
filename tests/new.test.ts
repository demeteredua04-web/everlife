import { describe, expect, it } from 'vitest';
import { migrate } from '../src/core/save';
import { ACTION, SOCIAL } from '../src/data/actions';
import { OBJ, OBJECTS } from '../src/data/objects';
import { DOORS, WINDOWS } from '../src/data/openings';
import { lines, TALK } from '../src/data/talk';
import { newGame, newSim } from '../src/sim/create';
import { Engine } from '../src/sim/engine';
import { FLOORS, WALLS } from '../src/render/materials';
import { CHURCHES } from '../src/world/churches';
import { HOUSES } from '../src/world/houses';
import { findRooms, idx } from '../src/world/lot';

function game(h: number, stages: any[]) {
  const sims = stages.map((s, i) => newSim(i % 2 ? 'male' : 'female', s, 'Teszt')); sims.forEach((s, i) => { s.id = 's' + i; });
  const st = newGame('Teszt', sims, HOUSES[h].make(), 5000); st.settings.visitors = false; st.settings.aging = false; const e = new Engine(st);
  sims.forEach((s, i) => { const g = e.gate(); s.position = { x: g[0] + 0.5 - i, z: g[1] + 0.5, rotY: 0 }; }); return { e, st, sims };
}
const run = (e: Engine, min: number, f?: () => void) => { for (let t = 0; t < min; t += 0.25) { e.step(0.25); f?.(); } };

describe('hit', () => {
  it('nincs jóga és semmi ezoterikus', () => { const all = JSON.stringify([ACTION, SOCIAL, OBJECTS]).toLowerCase(); for (const w of ['jóga', 'joga"', 'medit', 'horoszk', 'csakra', 'karma', 'jóslás', 'varázs']) expect(all.includes(w), w).toBe(false); });
  it('vannak szent ikonok és keresztek', () => { const n = OBJECTS.map(o => o.id); expect(n.filter(x => x.startsWith('ikon_')).length).toBeGreaterThanOrEqual(4); expect(n.some(x => /kereszt|feszulet/.test(x))).toBe(true); });
  for (const c of CHURCHES) it(`elmehetnek ide: ${c.name}, és haza is érnek`, () => {
    const { e, sims, st } = game(1, ['felnott', 'felnott', 'kisiskolas']); const home = e.lot.id; expect(e.goOut(c.id, ['s0', 's1'])).toBe(true);
    expect(e.lot.id).toBe(c.id); expect(sims[2].location).toBe('away'); const pew = Object.values(e.lot.objects).find(o => o.defId === 'templompad')!; e.command(sims[0], 'mise', { targetObjectId: pew.id });
    let sat = false; run(e, 60, () => { if (sims[0].queue[0]?.actionId === 'mise' && sims[0].queue[0].phase === 'do') sat = true; }); expect(sat).toBe(true);
    const re = new Engine(migrate(JSON.parse(JSON.stringify(st)))); run(re, 10); expect(re.lot.id).toBe(c.id);
    e.goHome(); expect(e.lot.id).toBe(home); expect(sims[0].location + sims[1].location).toBe('homehome'); expect(sims[2].location).not.toBe('away'); expect(e.visitors.length).toBe(0); run(e, 60);
  });
});
describe('beszélgetés', () => {
  it('sok téma, mindnek van mondata, név a helyén', () => { expect(TALK.length).toBeGreaterThan(30); for (const t of TALK) for (let i = 0; i < t.talks.length; i++) for (const bad of [false, true]) { const l = lines(t.id, i, 'Anna', bad); expect(l.length, t.id).toBeGreaterThan(0); for (const x of l) { expect(x.trim().length, t.id).toBeGreaterThan(0); expect(x.includes('{'), t.id).toBe(false); } } });
  it('időjárás, vicc és csók is van', () => { const s = JSON.stringify(TALK).toLowerCase(); for (const w of ['időjárás', 'vicc', 'csók']) expect(s.includes(w), w).toBe(true); });
});
describe('építés', () => {
  it('többféle ajtó, ablak, fal és padló', () => { expect(DOORS.length).toBeGreaterThanOrEqual(6); expect(WINDOWS.length).toBeGreaterThanOrEqual(8); for (const L of [FLOORS, WALLS]) { expect(new Set(L.map(x => x.id)).size).toBe(L.length); for (const g of ['Fa', 'Csempe']) expect(L.filter(x => x.group === g).length, g).toBeGreaterThanOrEqual(4); } });
});
describe('udvariasság', () => {
  it('foglalt mosdóba nem mennek be', () => {
    const { e, sims, st } = game(1, ['felnott', 'felnott']); st.settings.freeWill = false; const O = Object.values(e.lot.objects), wc = O.find(o => o.defId === 'wc')!, sink = O.find(o => o.defId === 'mosdo')!, r = findRooms(e.lot), room = r.ids[idx(e.lot, wc.x, wc.z)];
    e.command(sims[0], 'wc', { targetObjectId: wc.id }); run(e, 1); e.command(sims[1], 'fogmosas', { targetObjectId: sink.id }); let both = 0, waited = false, done = false; const at = (s: any) => r.ids[idx(e.lot, Math.floor(s.position.x), Math.floor(s.position.z))] === room;
    run(e, 90, () => { const a = sims[0].queue[0]; if (a?.actionId === 'wc' && a.phase === 'do' && at(sims[0]) && at(sims[1])) both++; if (sims[1].queue[0]?.wait) waited = true; if (sims[1].queue[0]?.actionId === 'fogmosas' && sims[1].queue[0].phase === 'do') done = true; });
    expect(both).toBe(0); expect(waited).toBe(true); expect(done).toBe(true);
  });
  it('a vendégek nem állnak egymásba', () => {
    const { e } = game(1, ['felnott', 'felnott']); for (let i = 0; i < 3; i++) e.invite(); expect(e.present.length).toBe(5); let bad = 0, n = 0;
    run(e, 400, () => { const P = e.present.filter(s => !s.seat && !s.path.length); for (let i = 0; i < P.length; i++) for (let j = i + 1; j < P.length; j++) { n++; if (Math.hypot(P[i].position.x - P[j].position.x, P[i].position.z - P[j].position.z) < 0.4) bad++; } });
    expect(bad / Math.max(1, n)).toBeLessThan(0.02); // pillanatnyi: rögtön odébb lépnek, a képen pedig a rajzoló is széttolja őket
  });
});
it('régi mentésből a megszűnt tárgy és teendő kimarad', () => {
  const { st, e } = game(0, ['felnott']); e.lot.objects.regi = { id: 'regi', defId: 'jogaszonyeg', x: 1, z: 1, rot: 0, colors: [], state: {} }; st.sims.s0.queue = [e.mk('joga', true)]; (st as any).saveVersion = 2;
  const m = migrate(JSON.parse(JSON.stringify(st))); expect(Object.values(m.lots).some(l => l.objects.regi)).toBe(false); expect(m.sims.s0.queue.length).toBe(0); for (const l of Object.values(m.lots)) for (const o of Object.values(l.objects)) expect(OBJ[o.defId]).toBeTruthy();
});
