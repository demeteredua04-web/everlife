import { describe, expect, it } from 'vitest';
import { advance, clock, isWeekend, realToGame, weekday } from '../src/core/time';
import { rng } from '../src/core/util';
import { finalMorph } from '../src/data/looks';
import { defaultSettings } from '../src/data/life';
import { inherit, newGame, newSim, randomAppearance } from '../src/sim/create';
import * as R from '../src/sim/rules';
import { HOUSES } from '../src/world/houses';

const sim = (stage: any = 'felnott', body: any = 'female') => { const s = newSim(body, stage, 'Teszt', rng(5)); s.traits = []; s.favorites.hobby = 'zene'; return s; };

describe('idő', () => {
  it('1× sebességen egy valós másodperc egy játékperc', () => { expect(realToGame(60, 1)).toBe(60); expect(realToGame(10, 3)).toBe(30); expect(realToGame(10, 0)).toBe(0); });
  it('éjfélkor új nap kezdődik', () => { const t = { minute: 1439, day: 1, speed: 1 as const }; expect(advance(t, 2)).toBe(1); expect(t.day).toBe(2); expect(t.minute).toBeCloseTo(1); });
  it('hétvége és óra', () => { expect(weekday(1)).toBe(0); expect(isWeekend(6)).toBe(true); expect(isWeekend(8)).toBe(false); expect(clock(545)).toBe('09:05'); });
});
describe('igények és hangulat', () => {
  it('óránként a megadott mértékben csökkennek', () => { const s = sim(); s.needs.ehseg = 80; s.needs.mosdo = 80; R.decayNeeds(s, 60); expect(s.needs.ehseg).toBeCloseTo(76); expect(s.needs.mosdo).toBeCloseTo(74); });
  it('nem mennek 0 alá', () => { const s = sim(); R.decayNeeds(s, 60 * 200); expect(Math.min(...Object.values(s.needs))).toBe(0); });
  it('alvás közben az energia nem csökken', () => { const s = sim(); s.asleep = true; const e = s.needs.energia; R.decayNeeds(s, 60); expect(s.needs.energia).toBe(e); });
  it('jellemvonás módosítja', () => { const s = sim(); s.traits = ['felenk']; expect(R.decayPerHour(s, 'tarsasag')).toBeCloseTo(1.5); });
  it('a szív színe a hangulatot követi', () => { const s = sim(); for (const k in s.needs) (s.needs as any)[k] = 95; expect(R.moodColor(R.mood(s, 0))).toBe('zold'); for (const k in s.needs) (s.needs as any)[k] = 5; expect(R.moodColor(R.mood(s, 0))).toBe('piros'); });
  it('a hangulatok lejárnak', () => { const s = sim(); R.addMoodlet(s, 0, 'x', 10, 1, 'Teszt'); expect(R.moodReasons(s, 30).some(m => m.reason === 'Teszt')).toBe(true); expect(R.moodReasons(s, 61).some(m => m.reason === 'Teszt')).toBe(false); });
});
describe('pénz', () => {
  const st = newGame('T', [sim()], HOUSES[0].make(), 1000);
  it('a szorzó a bevételre hat', () => { for (const m of [1, 2, 5, 10] as const) { st.money = 0; st.settings.moneyMult = m; expect(R.earn(st, 100)).toBe(100 * m); expect(st.money).toBe(100 * m); } });
  it('szintenként 25%-kal nő az órabér', () => expect(R.wagePerHour('iroda', 2)).toBeCloseTo(31.25));
  it('eladás 80%, számla 1%', () => { expect(R.sellPrice(500)).toBe(400); expect(R.weeklyBill(20000)).toBe(200); });
  it('jó hangulattal idővel előléptetés jár', () => { const s = sim(); s.career = { careerId: 'iroda', level: 1, performance: 25, workFromHome: false }; let up = false; for (let i = 0; i < 6; i++) up ||= R.workDay(s, 80) === 'elolepes'; expect(up).toBe(true); expect(s.career.level).toBeGreaterThan(1); });
});
describe('képességek', () => {
  it('szintet lép és 10-nél megáll', () => { const s = sim(); expect(R.addXp(s, 'fozes', 100)).toBe(1); R.addXp(s, 'fozes', 1e6); expect(s.skills.fozes.level).toBe(10); });
});
describe('öregedés', () => {
  it('egy újszülött végigéli az összes szakaszt', () => { const s = sim('ujszulott'), set = defaultSettings(); const seen = [s.stage]; for (let d = 0; d < 60; d++) if (R.ageOneDay(s, set) === 'novekedes') seen.push(s.stage); expect(seen).toEqual(['ujszulott', 'ovodas', 'kisiskolas', 'kamasz', 'ifjuFelnott', 'felnott', 'idos']); });
  it('a hossz állítható, az öregedés kikapcsolható', () => { const s = sim('ovodas'), set = defaultSettings(); set.stageDays.ovodas = 1; expect(R.ageOneDay(s, set)).toBe('novekedes'); set.aging = false; for (let i = 0; i < 90; i++) expect(R.ageOneDay(s, set)).toBe(null); });
  it('végtelen idős vagy búcsú', () => { const s = sim('idos'), set = defaultSettings(); set.stageDays.idos = 1; expect(R.ageOneDay(s, set)).toBe(null); set.endOfLife = 'bucsu'; expect(R.ageOneDay(s, set)).toBe('bucsu'); });
  it('a gyerek vonásai a szülők közé esnek', () => {
    const a = randomAppearance('female', rng(1)), b = randomAppearance('male', rng(2)), fa = finalMorph(a), fb = finalMorph(b);
    for (let i = 0; i < 20; i++) { const c = finalMorph(inherit(a, b, 'female', rng(i))); for (const k of ['jaw', 'noseWidth', 'eyeSize', 'lipTop']) { expect(c(k)).toBeGreaterThanOrEqual(Math.min(fa(k), fb(k)) - 0.1); expect(c(k)).toBeLessThanOrEqual(Math.max(fa(k), fb(k)) + 0.1); } }
  });
});
describe('kapcsolatok', () => {
  it('romantika csak felnőttek között, vérrokonok nélkül', () => {
    const a = sim('felnott'), b = sim('ifjuFelnott', 'male'), k = sim('kamasz'), c = sim('ifjuFelnott'); b.id = 'b'; k.id = 'k'; a.id = 'a'; c.id = 'c'; c.parentIds = ['a'];
    const st = newGame('T', [a, b, k, c], HOUSES[0].make(), 0);
    expect(R.canRomance(st, 'a', 'b')).toBe(true); expect(R.canRomance(st, 'a', 'k')).toBe(false); expect(R.canRomance(st, 'a', 'c')).toBe(false); expect(R.kinship(st, 'c', 'a')).toBe('Szülő');
  });
});
it('vészesen alacsony szükségletnél a szív nem maradhat zöld', () => { const s = newSim('female', 'felnott'); for (const k in s.needs) (s.needs as any)[k] = 100; s.needs.energia = 1; expect(['narancs', 'piros']).toContain(R.moodColor(R.mood(s, 0))); });
