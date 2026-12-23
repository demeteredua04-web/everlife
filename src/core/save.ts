import type { Appearance, GameState } from './types';
import { defaultSettings } from '../data/life';
import { CLOTH, GLASSES, HAIR, OLD_BANGS, PARTS, PATTERNED, RENAMED } from '../data/looks';
import { ACTION, SOCIAL } from '../data/actions';
import { freeSpot } from '../world/lot';
import { absMinute } from './time';
import { OBJ } from '../data/objects';
import { newPriest, randomOutfits, SAVE_VERSION } from '../sim/create';

export interface SaveSlot { slot: string; name: string; day: number; members: number; money: number; time: number; state: GameState }
export const MAX_SLOTS = 5;
const PREFIX = 'everlife:'; let db: IDBDatabase | null = null;
export let storageOk = true;
function open(): Promise<IDBDatabase | null> {
  if (db) return Promise.resolve(db);
  return new Promise(res => { try { const r = indexedDB.open('everlife', 1); r.onupgradeneeded = () => r.result.createObjectStore('saves', { keyPath: 'slot' }); r.onsuccess = () => res((db = r.result)); r.onerror = () => res(null); r.onblocked = () => res(null); setTimeout(() => res(db), 2500); } catch { res(null); } });
}
export function pack(slot: string, st: GameState): SaveSlot { const h = st.households[st.householdId]; st.lastRealTime = Date.now(); return { slot, name: h.name, day: st.time.day, members: h.memberIds.length, money: st.money, time: st.lastRealTime, state: st }; }
/** Két helyre ment: azonnal a localStorage-ba, és IndexedDB-be is. */
export async function save(slot: string, st: GameState): Promise<boolean> {
  const json = JSON.stringify(pack(slot, st)); let ok = false;
  try { localStorage.setItem(PREFIX + slot, json); ok = true; } catch { /* betelt vagy tiltott */ }
  const d = await open(); if (d) ok = (await new Promise<boolean>(res => { try { const t = d.transaction('saves', 'readwrite'); t.objectStore('saves').put(JSON.parse(json)); t.oncomplete = () => res(true); t.onerror = t.onabort = () => res(false); } catch { res(false); } })) || ok;
  storageOk = ok; return ok;
}
export async function list(): Promise<SaveSlot[]> {
  const m = new Map<string, SaveSlot>(); const take = (s: SaveSlot) => { const o = m.get(s.slot); if (!o || s.time > o.time) m.set(s.slot, s); };
  try { for (let i = 0; i < localStorage.length; i++) { const k = localStorage.key(i)!; if (k.startsWith(PREFIX)) try { take(JSON.parse(localStorage.getItem(k)!)); } catch { /* sérült */ } } } catch { /* tiltott */ }
  const d = await open(); if (d) await new Promise<void>(res => { try { const r = d.transaction('saves').objectStore('saves').getAll(); r.onsuccess = () => { (r.result as SaveSlot[]).forEach(take); res(); }; r.onerror = () => res(); } catch { res(); } });
  return [...m.values()].sort((a, b) => b.time - a.time);
}
export async function remove(slot: string) { try { localStorage.removeItem(PREFIX + slot); } catch { /* nincs */ } const d = await open(); if (d) await new Promise<void>(res => { const t = d.transaction('saves', 'readwrite'); t.objectStore('saves').delete(slot); t.oncomplete = () => res(); t.onerror = () => res(); }); }
/** Régebbi mentésben szereplő, azóta megváltozott haj- és ruhanevek. */
export function fixLooks(a: Appearance, from = SAVE_VERSION) {
  if (from < 3) {
    // a csúszkák azóta erősebbek, a hasé pedig megfordult: így marad ugyanolyan az arc és a test
    for (const P of PARTS) if (P.id !== 'body') for (const [k] of P.sliders) if (a.morphs[k] && !['afro', 'azsia', 'earPoint', 'browThick', 'browArch'].includes(k)) a.morphs[k] = +(a.morphs[k] * 0.5).toFixed(3);
    if (a.morphs.belly) a.morphs.belly = -a.morphs.belly;
    if (OLD_BANGS.has(a.hair.style)) a.hair.bangs = 'egyenes';
    for (const o of Object.values(a.outfits)) { const sh = o.items.find(i => CLOTH[RENAMED[i.id] ?? i.id]?.slot === 'cipo' && i.colors.length > 1 && i.id !== 'masnis'); if (sh && !o.items.some(i => CLOTH[i.id]?.slot === 'zokni')) o.items.push({ id: 'bokazokni', colors: [sh.colors[1]] }); }
  }
  delete a.morphs.afro; delete a.morphs.azsia;
  a.hair.style = RENAMED[a.hair.style] ?? a.hair.style; if (!HAIR[a.hair.style]) a.hair.style = 'klasszikus'; if (!GLASSES.some(g => g[0] === a.glasses.style)) a.glasses.style = 'nincs';
  for (const o of Object.values(a.outfits)) o.items = o.items.map(i => { const id = CLOTH[RENAMED[i.id] ?? i.id] ? RENAMED[i.id] ?? i.id : 'polo', d = CLOTH[id]; const pat = i.pat ?? (from < 4 && PATTERNED.has(id) ? 'mintas' : undefined); return { id, colors: d.colors.map((c, k) => i.colors[k] ?? c), ...(pat ? { pat } : {}) }; });
  if (!a.outfits.templom) a.outfits.templom = randomOutfits(a.baseBody).templom;
}
export function migrate(st: GameState): GameState {
  if (!st || !st.sims || !st.households || !st.lots || !st.time) throw new Error('Ez nem Everlife-mentés.');
  const d = defaultSettings(); st.settings = { ...d, ...st.settings, stageDays: { ...d.stageDays, ...st.settings?.stageDays } }; const from = st.saveVersion ?? 1; st.visitors ??= []; st.memorial ??= []; for (const s of [...Object.values(st.sims), ...(st.memorial as unknown as Partial<GameState['sims'][string]>[])]) if (s?.appearance) fixLooks(s.appearance, from);
  // ami már nincs a játékban (tárgy, cselekvés), az csendben kimarad
  for (const l of Object.values(st.lots)) for (const [k, o] of Object.entries(l.objects)) if (!OBJ[o.defId]) delete l.objects[k];
  for (const s of Object.values(st.sims)) { s.queue = (s.queue ?? []).filter(q => ACTION[q.actionId] || SOCIAL[q.actionId]); if (s.seat && !Object.values(st.lots).some(l => l.objects[s.seat!.objectId])) s.seat = null; }
  if (from < 5) {
    for (const h of Object.values(st.households)) { h.fridge ??= h.meals ? [{ food: 'gulyas', portions: h.meals, quality: h.mealQuality ?? 3, born: absMinute(st.time) }] : []; delete h.meals; delete h.mealQuality; }
    const l = st.lots[st.households[st.householdId]?.lotId]; if (l && !Object.values(l.objects).some(o => o.defId === 'postalada')) { const f = freeSpot(l, 'postalada', Math.floor(l.size.w * 0.4) + 1, l.size.d - 1, 6); if (f) l.objects.posta1 = { id: 'posta1', defId: 'postalada', ...f, colors: [...OBJ.postalada.colors], state: {} }; }
  }
  if (from < 6) { // új templomok, új papi ruhák: aki épp ott volt, otthon folytatja
    for (const s of Object.values(st.sims)) if (s.id.startsWith('atya_')) { s.appearance = newPriest(s.id, s.id === 'atya_templom_ort').appearance; s.location = 'away'; }
    if (st.outing) { const h = st.households[st.householdId], l = st.lots[h.lotId]; delete st.lots[st.outing.lotId]; st.outing = null; for (const v of st.visitors) if (st.sims[v.simId]) st.sims[v.simId].location = 'away'; st.visitors = []; h.memberIds.forEach((id, i) => { const s = st.sims[id]; if (!s) return; if (s.location === 'away') s.location = 'home'; s.queue = []; s.seat = null; s.path = []; s.position = { x: Math.floor(l.size.w * 0.4) + 0.5 + (i % 3), z: l.size.d - 1.5 - Math.floor(i / 3), rotY: Math.PI }; }); }
  }
  st.saveVersion = SAVE_VERSION; return st;
}
export function toCode(st: GameState): string { const b = new TextEncoder().encode(JSON.stringify(st)); let s = ''; for (let i = 0; i < b.length; i += 8192) s += String.fromCharCode(...b.subarray(i, i + 8192)); return 'EVERLIFE1:' + btoa(s); }
export function fromCode(code: string): GameState { const c = code.trim(); if (!c.startsWith('EVERLIFE1:')) throw new Error('Ez nem Everlife-kód.'); const s = atob(c.slice(10).replace(/\s/g, '')); return migrate(JSON.parse(new TextDecoder().decode(Uint8Array.from(s, x => x.charCodeAt(0))))); }
