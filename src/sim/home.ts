import type { Dish, Mail, PlacedObject, QueuedAction, Sim } from '../core/types';
import { fmt, pick } from '../core/util';
import { ACTION } from '../data/actions';
import { kindOf, OBJ } from '../data/objects';
import { cookCost, KEEP_COLD, KEEP_OUT, portionsOf, RECIPE, RECIPES, recipesFor, type Recipe, type Size } from '../data/recipes';
import { TOPS } from '../data/surfaces';
import { center, lotValue, topSpot } from '../world/lot';
import type { Engine } from './engine';
import * as R from './rules';

// ================= étel =================
export const dishes = (e: Engine) => Object.values(e.lot.objects).filter(o => o.defId === 'etel');
export const fridgeOf = (e: Engine): Dish[] => (e.house.fridge ??= []);
export const hasFridge = (e: Engine) => Object.values(e.homeLot.objects).some(o => kindOf(o.defId) === 'huto');
export const leftovers = (e: Engine) => fridgeOf(e).reduce((n, d) => n + (d.bad ? 0 : d.portions), 0);
/** Kitesz egy tálat a legközelebbi asztalra vagy pultra. */
export function serve(e: Engine, s: Sim, d: Dish): PlacedObject | null {
  const room = e.roomAt(s.position.x, s.position.z), hosts = Object.values(e.lot.objects).filter(o => TOPS[o.defId] && (OBJ[o.defId].table || OBJ[o.defId].cat === 'Konyha')).map(o => { const c = center(o); return { o, d: Math.hypot(c.x - s.position.x, c.z - s.position.z) + (OBJ[o.defId].table && OBJ[o.defId].h > 0.6 ? 0 : 14) + (e.roomAt(c.x, c.z) === room ? 0 : 3) }; }).filter(q => q.d < 40).sort((a, b) => a.d - b.d);
  const f = topSpot(e.lot, 'etel', hosts.map(q => q.o)); if (!f) return null; const id = 'etel' + e.st.nextId++; const o: PlacedObject = { id, defId: 'etel', x: f.x, z: f.z, rot: 0, on: f.on, y: f.y, colors: [], state: { food: d.food, portions: d.portions, quality: d.quality, born: d.born } };
  e.lot.objects[id] = o; e.onChange(); return o;
}
export function store(e: Engine, d: Dish) { const f = fridgeOf(e), same = f.find(x => x.food === d.food && !x.bad && Math.abs(x.born - d.born) < 720); if (same) { same.portions += d.portions; same.quality = Math.min(same.quality, d.quality); } else f.push({ ...d }); }
export function takeDish(e: Engine, o: PlacedObject) { const n = (o.state.portions = (o.state.portions ?? 1) - 1); if (n <= 0) { delete e.lot.objects[o.id]; e.house.dishes = Math.min(30, e.house.dishes + 1); } e.onChange(); }
/** Elkészült az étel. */
export function cooked(e: Engine, s: Sim, q: QueuedAction, eat: (food: number, quality: number, recipe: string) => void) {
  const x = RECIPE[q.recipe ?? ''] ?? RECIPE.zoldsegleves, n = Math.max(1, q.portions ?? portionsOf('csalad', e.members.length)), h = e.house, lvl = s.skills.fozes.level, veg = h.veggies > 0 ? 1 : 0; if (veg) h.veggies--;
  const quality = Math.max(0, Math.min(12, Math.round(x.good * 0.6 + lvl - x.lvl * 0.5 + veg * 2 + Math.random() * 1.5))); s.stats.fozott = (s.stats.fozott ?? 0) + 1;
  h.dishes = Math.min(30, h.dishes + 1); const d: Dish = { food: x.id, portions: n, quality, born: e.now };
  if (n === 1) { e.note(`Elkészült: ${x.name.toLowerCase()}.`, 'jo', s.id); return eat(x.food, quality, x.id); }
  const o = serve(e, s, d); if (!o) { d.portions--; if (hasFridge(e)) { store(e, d); e.note(`Kész: ${x.name.toLowerCase()}. Nincs hely az asztalon, ezért ${d.portions} adag a hűtőbe került.`, 'jo', s.id); } else e.note(`Kész: ${x.name.toLowerCase()}, de nincs asztal, ahová tálalni lehetne.`, 'rossz', s.id); return eat(x.food, quality, x.id); }
  e.note(`Kész az étel: ${x.name.toLowerCase()}, ${n} adag az asztalon. Jó étvágyat!`, 'jo', s.id); s.queue.unshift(e.mk('szed', q.auto, { targetObjectId: o.id })); callAll(e, s, o, 82);
}
/** Mindenkit az asztalhoz hív, aki ráér és éhes. */
export function callAll(e: Engine, s: Sim, o: PlacedObject, below: number) {
  let left = (o.state.portions ?? 0) - 1; for (const p of e.present.filter(p => p !== s && p.stage !== 'ujszulott' && !p.asleep && p.needs.ehseg < below && e.available(p, ACTION.szed, o).ok && !p.queue.some(q => ['szed', 'eves'].includes(q.actionId))).sort((a, b) => a.needs.ehseg - b.needs.ehseg)) { if (left-- <= 0) break; if (p.queue[0] && !p.queue[0].auto) p.queue.push(e.mk('szed', true, { targetObjectId: o.id })); else { p.queue = [e.mk('szed', true, { targetObjectId: o.id })]; p.path = []; } }
}
/** Mit főzzön, ha magától dönt. */
export function ownChoice(e: Engine, s: Sim, action: string): { recipe: string; portions: number } | null {
  const n = e.members.filter(m => m.stage !== 'ujszulott' && m.location === 'home').length, p = portionsOf(n > 1 ? 'csalad' : 'egy', e.members.length), all = recipesFor(action).filter(x => x.lvl <= s.skills.fozes.level && x.id !== 'csokitorta' && cookCost(x, p) <= e.st.money * 0.5), fav = all.filter(x => e.members.some(m => m.favorites.food === x.fav)); if (!all.length) return null;
  return { recipe: pick(fav.length && Math.random() < 0.45 ? fav : all).id, portions: p };
}
/** Óránként: megromlik, ami sokáig kint áll. */
export function spoil(e: Engine) {
  let ch = false; for (const o of Object.values(e.homeLot.objects)) if (o.defId === 'etel' && !o.state.bad && e.now - (o.state.born ?? 0) > KEEP_OUT * (RECIPE[o.state.food ?? '']?.cold ? 1.5 : 1)) { o.state.bad = true; ch = true; e.note(`Megromlott az asztalon hagyott étel: ${(RECIPE[o.state.food ?? '']?.name ?? '').toLowerCase()}. A maradékot a hűtőbe érdemes tenni.`, 'rossz'); }
  for (const d of fridgeOf(e)) if (!d.bad && e.now - d.born > KEEP_COLD) { d.bad = true; e.note(`Megromlott a hűtőben: ${RECIPE[d.food]?.name.toLowerCase()}.`, 'rossz'); } if (ch) e.onChange();
}
export const costOf = (q: QueuedAction, base = 0) => { const x: Recipe | undefined = RECIPE[q.recipe ?? '']; return x && ['fozes', 'grillezes'].includes(q.actionId) ? cookCost(x, q.portions ?? 1) : base; };
export const sizePortions = (e: Engine, z: Size) => portionsOf(z, e.members.length);

// ================= posta =================
export const mailbox = (e: Engine) => Object.values(e.homeLot.objects).find(o => kindOf(o.defId) === 'postalada');
export const waitingMail = (e: Engine) => (e.st.mail ?? []).filter(m => !m.read);
export function putMail(e: Engine, m: Omit<Mail, 'id' | 'day' | 'read'>) { const l = (e.st.mail ??= []); l.unshift({ ...m, id: 'm' + e.st.nextId++, day: e.st.time.day, read: false }); while (l.length > 40) { const i = l.map(x => x.read && (x.kind !== 'szamla' || !!x.done)).lastIndexOf(true); l.splice(i < 0 ? l.length - 1 : i, 1); } flag(e); }
/** A postaláda zászlója jelzi, ha van benne valami. */
export function flag(e: Engine) { const b = mailbox(e), n = waitingMail(e).length; if (b && (b.state.art ?? 0) !== (n ? 1 : 0)) { b.state.art = n ? 1 : 0; e.onChange(); } }
const LETTERS: [string, string][] = [
  ['Köszönet', 'Köszönöm a múltkori kedvességeteket! Nagyon jól éreztem magam nálatok. Remélem, hamarosan újra találkozunk.'],
  ['Hogy vagytok?', 'Rég beszéltünk, gondoltam, írok pár sort. Nálunk minden rendben, a kert idén különösen szép. Írjatok ti is!'],
  ['Egy jó recept', 'Kipróbáltam egy új süteményt, és ti jutottatok eszembe róla. Ha átjöttök, megkínállak benneteket.'],
  ['Meghívás beszélgetésre', 'Szívesen átmennék hozzátok egy kávéra. Hívjatok fel, ha ráértek!'],
  ['Szívből gratulálok', 'Hallottam, milyen szépen gyarapodik a család. Sok boldogságot kívánok mindannyiótoknak!'],
];
const CARDS: [string, string][] = [['Üdvözlet a Balatonról', 'Napsütés, lángos, meleg víz. Gondolunk rátok!'], ['Üdvözlet a hegyekből', 'Gyönyörű a kilátás, tegnap őzeket láttunk. Hamarosan jövünk!'], ['Üdvözlet a tengerpartról', 'Kagylót is gyűjtöttünk nektek. Puszi mindenkinek!'], ['Áldott ünnepeket', 'Békés, örömteli napokat kívánunk az egész családnak!']];
/** Reggel kilenckor jön a postás. */
export function postman(e: Engine) {
  if (!mailbox(e)) return; const folk = Object.values(e.st.sims).filter(s => !e.isMember(s) && s.stage !== 'ujszulott' && !s.id.startsWith('atya_') && !e.st.memorial.some(m => m.name === `${s.lastName} ${s.firstName}`));
  const known = folk.filter(s => e.members.some(m => R.rel(e.st, m.id, s.id).friendship > 15)), who = known.length ? pick(known) : folk.length ? pick(folk) : null, from = who ? `${who.lastName} ${who.firstName}` : 'Egy régi ismerős', q = Math.random(); let came = false;
  if (R.isBillDay(e.st.time.day) && e.st.settings.bills) { const all = R.weeklyBill(lotValue(e.homeLot)); if (all > 0) { const a = Math.round(all * 0.6); putMail(e, { kind: 'szamla', from: 'Városi Művek', title: 'Áram- és fűtésszámla', text: 'Kérjük, a számlát négy napon belül fizesse be. Ha elfelejtik, a határidő után magától levonjuk, kis pótdíjjal.', amount: a, due: e.st.time.day + 4 }); putMail(e, { kind: 'szamla', from: 'Forrás Vízmű', title: 'Vízszámla', text: 'Az elmúlt heti vízfogyasztás díja.', amount: all - a, due: e.st.time.day + 4 }); came = true; } }
  if (q < 0.3) { const [title, text] = pick(LETTERS); putMail(e, { kind: 'level', from, title, text }); came = true; } else if (q < 0.42) { const [title, text] = pick(CARDS); putMail(e, { kind: 'kepeslap', from, title, text }); came = true; } else if (q < 0.5) { const n = 20 + Math.floor(Math.random() * 9) * 10; putMail(e, { kind: 'ajandek', from, title: 'Egy kis meglepetés', text: 'Fogadjátok szeretettel! Vegyetek belőle valami finomat.', amount: n }); came = true; }
  if (came) e.note('Megjött a posta! Nézzétek meg a postaládát.', 'info');
}
export function payBill(e: Engine, m: Mail): boolean { if (m.done || !m.amount || e.st.money < m.amount) return false; e.st.money -= m.amount; m.done = true; e.onChange(); return true; }
export function takeGift(e: Engine, m: Mail) { if (m.done || !m.amount) return; R.earn(e.st, m.amount); m.done = true; e.onChange(); }
/** Éjfélkor a lejárt számlákat pótdíjjal levonják. */
export function overdue(e: Engine) { for (const m of e.st.mail ?? []) if (m.kind === 'szamla' && !m.done && (m.due ?? 0) < e.st.time.day) { const n = Math.min(e.st.money, Math.round((m.amount ?? 0) * 1.1)); e.st.money -= n; m.done = true; m.read = true; e.note(`Lejárt számla (${m.title.toLowerCase()}), pótdíjjal levonva: −${fmt(n)} krajcár.`, 'rossz'); } flag(e); }
export { RECIPES };
