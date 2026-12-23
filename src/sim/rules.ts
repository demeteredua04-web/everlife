/** Tiszta szabályok: igények, hangulat, képességek, pénz, öregedés, kapcsolatok. */
import type { GameState, LifeStage, Lot, NeedKey, Relationship, Settings, Sim } from '../core/types';
import { NEEDS, STAGES } from '../core/types';
import { absMinute } from '../core/time';
import { clamp } from '../core/util';
import { NEED_INFO, TRAIT } from '../data/life';
import { CAREER } from '../data/careers';
import { fixStage } from './create';

export const isAdult = (s: Sim) => s.stage === 'ifjuFelnott' || s.stage === 'felnott' || s.stage === 'idos';
export const canCare = (s: Sim) => isAdult(s) || s.stage === 'kamasz';

// ---- igények ----
const STAGE_DECAY: Record<LifeStage, Partial<Record<NeedKey, number>>> = {
  ujszulott: { ehseg: 2.2, mosdo: 1.4, energia: 2, higienia: 0.6, szorakozas: 1, tarsasag: 1.6 }, ovodas: { ehseg: 1.1, energia: 1.15 }, kisiskolas: {}, kamasz: { ehseg: 1.15 }, ifjuFelnott: {}, felnott: {}, idos: { energia: 1.1, mosdo: 1.1 },
};
export function decayPerHour(s: Sim, n: NeedKey): number {
  let d = NEED_INFO[n].decay * (STAGE_DECAY[s.stage][n] ?? 1);
  for (const t of s.traits) d *= TRAIT[t]?.decay?.[n] ?? 1;
  if (s.pregnancy && (n === 'mosdo' || n === 'ehseg')) d *= 1.25;
  if (s.asleep) d *= n === 'energia' ? 0 : n === 'mosdo' ? 0.35 : n === 'ehseg' ? 0.5 : 0.25;
  return d;
}
export function decayNeeds(s: Sim, dtMin: number) { for (const n of NEEDS) s.needs[n] = clamp(s.needs[n] - (decayPerHour(s, n) * dtMin) / 60, 0, 100); }

// ---- hangulat ----
export function needMoodlets(s: Sim): { reason: string; value: number }[] {
  const r: { reason: string; value: number }[] = [];
  for (const n of NEEDS) { const v = s.needs[n]; if (v < 12) r.push({ reason: NEED_INFO[n].low + ' (nagyon)', value: -16 }); else if (v < 30) r.push({ reason: NEED_INFO[n].low, value: -7 }); }
  return r;
}
export function moodReasons(s: Sim, now: number) {
  const r = needMoodlets(s);
  for (const t of s.traits) if (TRAIT[t]?.mood) r.push({ reason: `${TRAIT[t].name} természet`, value: TRAIT[t].mood! });
  for (const m of s.moodlets) if (m.expiresAtMinute > now) r.push({ reason: m.reason, value: m.value });
  return r.sort((a, b) => Math.abs(b.value) - Math.abs(a.value));
}
export function mood(s: Sim, now: number): number {
  let w = 0, t = 0; for (const n of NEEDS) { t += s.needs[n] * NEED_INFO[n].weight; w += NEED_INFO[n].weight; }
  let m = t / w; for (const x of moodReasons(s, now)) m += x.value;
  // ha valamelyik szükséglet vészesen alacsony, más öröm ezt nem fedheti el
  const low = Math.min(...NEEDS.map(n => s.needs[n])); if (low < 15) m = Math.min(m, 36 + low * 1.8);
  return clamp(m, 0, 100);
}
export type MoodColor = 'zold' | 'sarga' | 'narancs' | 'piros';
export const moodColor = (m: number): MoodColor => (m >= 62 ? 'zold' : m >= 42 ? 'sarga' : m >= 22 ? 'narancs' : 'piros');
export const MOOD_HEX: Record<MoodColor, string> = { zold: '#58b368', sarga: '#ecc443', narancs: '#ee8a3c', piros: '#d8433b' };
export const MOOD_NAME: Record<MoodColor, string> = { zold: 'Jókedvű', sarga: 'Elvan', narancs: 'Feszült', piros: 'Rosszkedvű' };
export function addMoodlet(s: Sim, now: number, id: string, value: number, hours: number, reason: string) {
  s.moodlets = s.moodlets.filter(m => m.id !== id && m.expiresAtMinute > now);
  s.moodlets.push({ id, value, expiresAtMinute: now + hours * 60, reason });
}

// ---- képességek ----
export const xpForLevel = (lvl: number) => 100 + lvl * 80;
/** Visszaadja, hány szintet lépett. */
export function addXp(s: Sim, skill: string, xp: number): number {
  const k = (s.skills[skill] ??= { level: 0, xp: 0 }); if (k.level >= 10) return 0;
  let m = s.favorites.hobby === skill ? 1.25 : 1; for (const t of s.traits) m *= TRAIT[t]?.skill?.[skill] ?? 1;
  if (s.stage === 'kisiskolas' || s.stage === 'ovodas') m *= 0.8;
  k.xp += xp * m; let up = 0;
  while (k.level < 10 && k.xp >= xpForLevel(k.level)) { k.xp -= xpForLevel(k.level); k.level++; up++; }
  return up;
}

// ---- pénz ----
export function earn(st: GameState, base: number): number { const v = Math.round(base * st.settings.moneyMult); st.money += v; return v; }
export const wagePerHour = (careerId: string, level: number) => CAREER[careerId].wage * Math.pow(1.25, level - 1);
export const shiftHours = (careerId: string) => CAREER[careerId].end - CAREER[careerId].start;
export const isBillDay = (day: number) => (day - 1) % 7 === 0 && day > 1;
export const weeklyBill = (value: number) => Math.round(value * 0.01);
export const sellPrice = (price: number) => Math.round(price * 0.8);
/** Munkanap eredménye: teljesítmény-változás; true = előléptetés. */
export function workDay(s: Sim, moodValue: number): 'elolepes' | 'marad' {
  const c = s.career!; const def = CAREER[c.careerId];
  let k = 1; for (const t of s.traits) k *= TRAIT[t]?.work ?? 1;
  const skill = s.skills[def.skill]?.level ?? 0;
  const gain = ((moodValue - 35) * 0.45 + (skill - (c.level - 1)) * 5 + 14) * k;
  c.performance = clamp(c.performance + clamp(gain, -15, 50), 0, 100);
  if (c.performance >= 100 && c.level < def.titles.length) { c.level++; c.performance = 10; return 'elolepes'; }
  return 'marad';
}

// ---- öregedés ----
export const nextStage = (st: LifeStage): LifeStage | null => STAGES[STAGES.indexOf(st) + 1] ?? null;
/** Egy nap eltelt. 'novekedes' = új életszakasz, 'bucsu' = életút vége. */
export function ageOneDay(s: Sim, set: Settings): 'novekedes' | 'bucsu' | null {
  if (!set.aging || !s.agingEnabled) return null;
  s.daysInStage++;
  if (s.daysInStage < set.stageDays[s.stage]) return null;
  if (s.stage === 'idos') return set.endOfLife === 'bucsu' ? 'bucsu' : null;
  growUp(s); return 'novekedes';
}
export function growUp(s: Sim) { const n = nextStage(s.stage); if (!n) return; setStage(s, n); }
export function setStage(s: Sim, stage: LifeStage) {
  const was = s.stage; s.stage = stage; s.daysInStage = 0; fixStage(s);
  if (s.career && !CAREER[s.career.careerId].stages.includes(stage)) s.career = null;
  if (was === 'ujszulott') { s.asleep = false; s.queue = []; s.seat = null; }
}

// ---- kapcsolatok ----
export const relKey = (a: string, b: string) => (a < b ? `${a}|${b}` : `${b}|${a}`);
export const rel = (st: GameState, a: string, b: string): Relationship => st.relationships[relKey(a, b)] ?? { friendship: 0, romance: 0 };
export function changeRel(st: GameState, a: string, b: string, f: number, r = 0) {
  const x = (st.relationships[relKey(a, b)] ??= { friendship: 0, romance: 0 });
  x.friendship = clamp(x.friendship + f, -100, 100); x.romance = clamp(x.romance + r, 0, 100); return x;
}
/** Kije "b" az "a"-nak? */
export function kinship(st: GameState, a: string, b: string): string | null {
  const A = st.sims[a], B = st.sims[b]; if (!A || !B) return null;
  if (A.partnerId === b) return 'Pár';
  if (A.parentIds.includes(b)) return 'Szülő';
  if (B.parentIds.includes(a)) return 'Gyermek';
  if (A.parentIds.some(p => B.parentIds.includes(p))) return 'Testvér';
  if (A.parentIds.some(p => st.sims[p]?.parentIds.includes(b))) return 'Nagyszülő';
  if (B.parentIds.some(p => st.sims[p]?.parentIds.includes(a))) return 'Unoka';
  return null;
}
export const bloodRelated = (st: GameState, a: string, b: string) => { const k = kinship(st, a, b); return !!k && k !== 'Pár'; };
export function canRomance(st: GameState, a: string, b: string) { return isAdult(st.sims[a]) && isAdult(st.sims[b]) && !bloodRelated(st, a, b) && a !== b; }
export const canBiologicalChild = (a: Sim, b: Sim) => a.appearance.baseBody !== b.appearance.baseBody && [a, b].every(x => x.stage === 'ifjuFelnott' || x.stage === 'felnott');

export function avgBeauty(l: Lot, beautyOf: (id: string) => number) { return Object.values(l.objects).reduce((a, o) => a + beautyOf(o.defId), 0); }
export const now = (st: GameState) => absMinute(st.time);
