import type { GameState } from './types';
export const DAY = 1440;
export const WEEKDAYS = ['Hétfő', 'Kedd', 'Szerda', 'Csütörtök', 'Péntek', 'Szombat', 'Vasárnap'];
export const absMinute = (t: GameState['time']) => (t.day - 1) * DAY + t.minute;
/** 0 = hétfő … 6 = vasárnap */
export const weekday = (day: number) => (((day - 1) % 7) + 7) % 7;
export const isWeekend = (day: number) => weekday(day) >= 5;
export function clock(minute: number) { const m = Math.floor(minute); return String(Math.floor(m / 60)).padStart(2, '0') + ':' + String(m % 60).padStart(2, '0'); }
/** Előrelépteti az órát; visszaadja, hány új nap kezdődött. 1× sebességen 1 játékperc = 1 valós másodperc. */
export function advance(t: GameState['time'], dtMin: number): number {
  t.minute += dtMin; let n = 0;
  while (t.minute >= DAY) { t.minute -= DAY; t.day++; n++; }
  return n;
}
/** Valós másodpercből játékperc. */
export const realToGame = (sec: number, speed: number) => sec * speed;
