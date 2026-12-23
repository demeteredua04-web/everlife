import { churchWear } from './churchwear';
import type { Chat, GameState, Lot, NeedKey, PlacedObject, QueuedAction, Sim } from '../core/types';
import { NEEDS } from '../core/types';
import { absMinute, advance, clock, isWeekend, weekday } from '../core/time';
import { clamp, fmt, pick } from '../core/util';
import { ACTION, SOCIAL, type ActionDef, type SocialDef } from '../data/actions';
import { CAREER, SCHOOL } from '../data/careers';
import { ASPIRATIONS, NEED_INFO, SKILLS, STAGE_INFO, TRAIT } from '../data/life';
import { kindOf, OBJ, type ObjDef, type Slot } from '../data/objects';
import { lines } from '../data/talk';
import { cells, center, facingTable, climbAt, findRooms, gateX, idx, inLot, LEVEL_H, levelOf, levels, lotValue, rows, stride, toWorld } from '../world/lot';
import { Nav, type Cell } from '../world/nav';
import { CHURCH } from '../world/churches';
import { inherit, newPriest, newSim } from './create';
import * as R from './rules';

export type NoteKind = 'info' | 'jo' | 'rossz' | 'penz' | 'csalad';
export interface GameEvent { text: string; kind: NoteKind; simId?: string }
export const isPriest = (s: Sim) => s.id.startsWith('atya_');
import * as H from './home';
import { TOGETHER } from '../data/actions';
import { cookTime, RECIPE } from '../data/recipes';
export const MAX_FAMILY = 10, MAX_QUEUE = 6, WALK_SPEED = 1.5;

const SILENT = new Set(['wc', 'zuhanyzas', 'furdes', 'liturgia', 'mise', 'ima', 'terdeles', 'telefon', 'fogmosas', 'uszas', 'alvas', 'szundi', 'gyertyagyujtas', 'ikoncsok', 'varakozik']);
/** Amihez elég a szó. */
export const verbal = (d: SocialDef) => d.anim === 'beszel' && !d.babyOnly;
/** Amit egy kicsit távolabbról csinálnak. */
const AFAR = new Set(['nezegetes', 'melegedes', 'zenehallgatas', 'pihenes']);
const CLOSE = new Set(['olel', 'csok', 'puszi', 'osszebuj', 'tancol', 'integet']);
const LITURGY = [['Az Atyának, és a Fiúnak, és a Szentléleknek nevében.', 'Ámen.'], ['Békesség mindnyájatoknak!', 'És a te lelkednek.'], ['Imádkozzunk békességben!', 'Uram, irgalmazz!'], ['Imádkozzunk a betegekért és az úton levőkért!', 'Uram, irgalmazz!'], ['Emeljük fel szívünket!', 'Felemeltük az Úrhoz.'], ['Adjunk hálát az Úrnak!', 'Méltó és igazságos.'], ['Szeressétek egymást!', 'Ámen.'], ['Imádkozzunk a családjainkért!', 'Uram, irgalmazz!'], ['Az Úr áldása legyen veletek!', 'Ámen.'], ['Menjetek békével!', 'Istennek legyen hála!']];

export class Engine {
  nav: Nav; rooms: { ids: Int16Array; count: number };
  onEvent: (e: GameEvent) => void = () => {};
  onBaby: (s: Sim) => void = () => {};
  onChange: () => void = () => {};
  onChurch: (a: Sim, b: Sim) => void = () => {};
  onTravel: () => void = () => {};
  onMail: () => void = () => {};
  chats: Chat[] = []; private chatQ: Chat[] = []; private chatT = 0; private lightT = 0;
  private hourMark = -1; private qid = 1;
  /** Aktuális mosdóhasználók: szoba → karakter. */
  /** épp reggelre ugrunk */ skipping = false; private leaveSoon = false; private bath = new Set<number>(); private claim = new Map<number, string>(); private waiting = new Map<string, number>();
  constructor(public st: GameState) { this.nav = new Nav(this.lot); this.rooms = findRooms(this.lot); this.findBaths(); }

  /** Ahol épp vannak: otthon, vagy templomlátogatáskor a templom. */
  get lot(): Lot { return (this.st.outing && this.st.lots[this.st.outing.lotId]) || this.homeLot; }
  get homeLot(): Lot { return this.st.lots[this.house.lotId]; }
  get house() { return this.st.households[this.st.householdId]; }
  get members(): Sim[] { return this.house.memberIds.map(i => this.st.sims[i]); }
  get visitors(): Sim[] { return this.st.visitors.map(v => this.st.sims[v.simId]); }
  get present(): Sim[] { return [...this.members, ...this.visitors].filter(s => s.location === 'home'); }
  get now() { return absMinute(this.st.time); }
  isMember(s: Sim) { return this.house.memberIds.includes(s.id); }
  note(text: string, kind: NoteKind = 'info', simId?: string) { this.onEvent({ text, kind, simId }); }

  /** Építés vagy bútorozás után: új útvonalak, új szobák, senki ne ragadjon be. */
  refreshLot() {
    this.nav = new Nav(this.lot); this.rooms = findRooms(this.lot); this.findBaths();
    for (const s of [...this.members, ...this.visitors]) {
      s.path = [];
      if (s.seat && (!this.lot.objects[s.seat.objectId] || s.queue[0]?.phase === 'do')) {
        const o = this.lot.objects[s.seat.objectId];
        if (o) { const sl = this.slotPos(s.seat.objectId, s.seat.slot, s.queue[0]?.actionId === 'szundi'); if (sl) { s.position.x = sl.x; s.position.z = sl.z; s.position.rotY = sl.rot; } }
        else s.seat = null;
      }
      s.queue = s.queue.filter(q => !q.targetObjectId || this.lot.objects[q.targetObjectId]);
      if (s.queue[0]) { if (!s.seat && s.queue[0].phase === 'do' && !s.queue[0].targetSimId) s.queue[0].phase = 'walk'; } else s.asleep = false;
      if (!s.seat) this.unstick(s);
    }
    // ha az emeletről eltűnt a lépcső, senki ne rekedjen fönn
    if (levels(this.lot) > 1) { const R = this.nav.reach(this.gate()); for (const s of this.present) { const z = Math.floor(s.position.z); if (levelOf(this.lot, z) && !s.seat && !R[idx(this.lot, Math.floor(s.position.x), z)]) { const [a, b] = this.spot(...this.gate(), s); s.position = { x: a + 0.5, z: b + 0.5, rotY: 0 }; s.queue = []; } } }
  }
  unstick(s: Sim) {
    if (s.position.z >= rows(this.lot) || levelOf(this.lot, s.position.z) * stride(this.lot) + this.lot.size.d < s.position.z) { const [a, b] = this.gate(); s.position.x = a + 0.5; s.position.z = b + 0.5; } delete s.position.h;
    const cx = Math.floor(s.position.x), cz = Math.floor(s.position.z);
    if (!this.nav.free(cx, cz)) { const [x, z] = this.nav.nearestFree(cx, cz); s.position.x = x + 0.5; s.position.z = z + 0.5; }
  }
  gate(): Cell { return this.nav.nearestFree(gateX(this.lot), this.lot.size.d - 1); }

  // ---- hely másoknak: senki ne álljon a másikba ----
  /** Áll-e (vagy oda tart-e megállni) valaki más ezen a mezőn. */
  held(x: number, z: number, s?: Sim): boolean {
    return this.present.some(o => { if (o === s || o.seat || o.stage === 'ujszulott') return false; const e = o.path[o.path.length - 1]; return e ? e[0] === x && e[1] === z : Math.floor(o.position.x) === x && Math.floor(o.position.z) === z; });
  }
  /** A legközelebbi szabad mező, ahol senki sem áll; lehetőleg ugyanabban a szobában. */
  spot(x: number, z: number, s?: Sim): Cell {
    const room = inLot(this.lot, x, z) ? this.rooms.ids[idx(this.lot, x, z)] : 0; let best: Cell | null = null, bd = 1e9;
    for (let i = -6; i <= 6; i++) for (let j = -6; j <= 6; j++) { const a = x + i, b = z + j; if (!this.nav.free(a, b) || this.held(a, b, s)) continue; const d = Math.hypot(i, j) + (this.rooms.ids[idx(this.lot, a, b)] === room ? 0 : 5); if (d < bd) { bd = d; best = [a, b]; } }
    return best ?? this.nav.nearestFree(x, z);
  }
  // ---- mosdó: egyszerre csak egy ember ----
  private findBaths() {
    this.bath.clear(); this.claim.clear(); const home = new Set<number>();
    for (const o of Object.values(this.lot.objects)) { const c = center(o), r = this.roomAt(c.x, c.z), k = kindOf(o.defId); if (r <= 0) continue; if (['wc', 'zuhany', 'kad'].includes(k)) this.bath.add(r); else if (k.endsWith('agy') || ['tuzhely', 'huto', 'kanape'].includes(k)) home.add(r); }
    for (const r of home) this.bath.delete(r); // egylégterű lakásnál nem zárjuk le az egészet
  }
  isBath(x: number, z: number) { const r = this.roomAt(x, z); return r > 0 && this.bath.has(r); }
  /** Ki van épp ebben a mosdóban (vagy lép be éppen). */
  bathUser(room: number, s?: Sim): Sim | null {
    for (const o of this.present) if (o !== s && o.stage !== 'ujszulott' && this.roomAt(o.position.x, o.position.z) === room) return o;
    const c = this.claim.get(room); if (!c || c === s?.id) return null; const o = this.st.sims[c];
    if (o?.location === 'home' && o.path[0] && this.roomAt(o.path[0][0], o.path[0][1]) === room) return o; this.claim.delete(room); return null;
  }

  // ================= fő lépés =================
  step(dt: number) {
    const st = this.st, prevMin = st.time.minute;
    const days = advance(st.time, dt);
    const hour = Math.floor(st.time.minute / 60);
    if (hour !== this.hourMark) { this.hourMark = hour; this.hourly(hour); }
    if (days) this.midnight(); if (this.leaveSoon || (this.st.outing && this.members.some(m => m.location === 'home' && Math.min(m.needs.energia, m.needs.ehseg, m.needs.mosdo) < 6))) { this.leaveSoon = false; if (this.st.outing) { this.note('Ideje volt hazamenni.', 'info'); this.goHome(); } }
    void prevMin; this.stepChats(dt); if ((this.lightT += dt) > 0.4) { this.lightT = 0; this.autoLights(); }
    for (const s of this.members) this.stepSim(s, dt);
    for (const v of [...st.visitors]) {
      const s = st.sims[v.simId];
      for (const n of NEEDS) s.needs[n] = Math.max(s.needs[n], 45);
      this.stepSim(s, dt);
      if (!this.st.outing && this.now > v.leaveAt && !s.queue.some(q => q.actionId === 'hazamegy')) { this.clearQueue(s); s.queue.push(this.mk('hazamegy', false)); }
    }
  }

  private stepSim(s: Sim, dt: number) {
    R.decayNeeds(s, s.location === 'home' ? dt : dt * 0.55);
    if (s.location === 'work' || s.location === 'school') { for (const n of ['ehseg', 'mosdo', 'tarsasag'] as NeedKey[]) s.needs[n] = Math.max(s.needs[n], 42); s.needs.szorakozas = Math.max(s.needs.szorakozas, 25); this.checkReturn(s); return; }
    if (s.location === 'away') { for (const n of NEEDS) s.needs[n] = Math.max(s.needs[n], 55); if (s.stage !== 'ujszulott' && this.isMember(s)) { const d = this.dutyStart(s), mark = this.st.time.day * 10 + (d === 'munkaba' ? 1 : 2); if (d && s.stats.lastDuty !== mark && !(d === 'munkaba' && s.stats.skipWork === this.st.time.day)) { s.stats.lastDuty = mark; this.depart(s, d); } } return; }
    if (s.stage === 'ujszulott') { this.stepBaby(s, dt); return; }
    this.checkDuty(s);
    const q = s.queue[0];
    if (!q) { s.asleep = false; s.idle += dt; /* ágyból, kádból felkel, csak ülőhelyen marad ott */ if (s.seat) { const o = this.lot.objects[s.seat.objectId]; if (!o || !OBJ[o.defId].seat) this.leaveSeat(s); } if (this.makeRoom(s)) return; if (this.chatOf(s.id)) s.idle = Math.min(s.idle, 0.5); if (s.needs.energia <= 0.5 && this.isMember(s)) this.collapse(s); else if (s.idle > 1.5) { s.idle = 0; this.autonomy(s); } }
    else if (q.phase === 'walk') this.walk(s, q, dt);
    else this.perform(s, q, dt);
    this.emergencies(s);
  }

  /** Tétlenül ne álljon másban, és ne foglalja a mosdót, ha várnak rá. */
  private makeRoom(s: Sim): boolean {
    if (s.stage === 'ujszulott') return false; const br = this.roomAt(s.position.x, s.position.z), wanted = this.bath.has(br) && [...this.waiting.entries()].some(([id, r]) => r === br && id !== s.id); if (s.seat) { if (!wanted) return false; this.leaveSeat(s); }
    const x = Math.floor(s.position.x), z = Math.floor(s.position.z), room = this.roomAt(s.position.x, s.position.z);
    if (wanted) {
      let best: Cell | null = null, bd = 1e9; const l = this.lot;
      for (let i = -8; i <= 8; i++) for (let j = -8; j <= 8; j++) { const a = x + i, b = z + j, d = Math.hypot(i, j); if (d < bd && d > 1.5 && this.nav.free(a, b) && !this.held(a, b, s) && !this.bath.has(this.rooms.ids[idx(l, a, b)])) { const p = this.nav.path([x, z], [[a, b]]); if (p) { bd = d; best = [a, b]; } } }
      if (best) { s.queue.push(this.mk('odamegy', true, { cell: best })); return true; }
    }
    if (this.present.some(o => o !== s && !o.seat && !o.path.length && o.stage !== 'ujszulott' && (o.queue.length > 0 || o.id < s.id) && Math.floor(o.position.x) === x && Math.floor(o.position.z) === z)) { s.queue.push(this.mk('odamegy', true, { cell: this.spot(x, z, s) })); return true; }
    return false;
  }
  private collapse(s: Sim) {
    this.leaveSeat(s); s.queue.unshift({ ...this.mk('foldon_alvas', true), phase: 'do' }); this.note(`${s.firstName} a kimerültségtől a földön aludt el.`, 'rossz', s.id);
  }
  private emergencies(s: Sim) {
    if (!this.isMember(s)) return;
    if (s.needs.mosdo <= 0.05 && s.queue[0]?.actionId !== 'wc') { s.needs.mosdo = 70; s.needs.higienia = Math.min(s.needs.higienia, 8); R.addMoodlet(s, this.now, 'baleset', -14, 4, 'Nem ért ki időben a mosdóba'); this.note(`${s.firstName} nem ért ki időben a mosdóba…`, 'rossz', s.id); }
    const q = s.queue[0];
    if (s.needs.energia <= 0.05 && !s.asleep && q && q.actionId !== 'foldon_alvas' && !(ACTION[q.actionId]?.gains?.energia && ACTION[q.actionId].base === 'lie')) { this.clearQueue(s); this.collapse(s); }
  }

  // ---- újszülött ----
  private stepBaby(s: Sim, dt: number) {
    if (s.asleep) { s.needs.energia = clamp(s.needs.energia + (14 * dt) / 60, 0, 100); if (s.needs.energia > 96 || (s.needs.ehseg < 15 && s.needs.energia > 40)) s.asleep = false; }
    else if (s.needs.energia < 45) s.asleep = true;
    // ha nincs otthon nagyobb, a bébiszitter gondoskodik róla
    if (!this.members.some(m => m.location === 'home' && R.canCare(m))) for (const n of NEEDS) s.needs[n] = Math.max(s.needs[n], 40);
    for (const n of NEEDS) s.needs[n] = Math.max(s.needs[n], 3);
    if (!s.seat || !this.lot.objects[s.seat.objectId]) this.placeBaby(s);
  }
  placeBaby(s: Sim) {
    const used = new Set(this.members.filter(m => m !== s && m.seat).map(m => m.seat!.objectId));
    const crib = Object.values(this.lot.objects).find(o => o.defId === 'kisagy' && !used.has(o.id));
    if (crib) { const c = center(crib); s.seat = { objectId: crib.id, slot: 0, from: [crib.x, crib.z] }; s.position = { x: c.x, z: c.z, rotY: (crib.rot * Math.PI) / 2 }; }
    else { s.seat = null; this.unstick(s); }
  }

  // ---- kötelességek ----
  private dutyStart(s: Sim): 'munkaba' | 'iskolaba' | null {
    const { minute, day } = this.st.time, wd = weekday(day);
    if (s.career) { const c = CAREER[s.career.careerId]; if (c.days.includes(wd) && minute >= c.start * 60 - 15 && minute < c.start * 60 + 90) return 'munkaba'; }
    if (s.school && s.stage in SCHOOL && !isWeekend(day)) { const c = SCHOOL[s.stage as keyof typeof SCHOOL]; if (minute >= c.start * 60 - 20 && minute < c.start * 60 + 90) return 'iskolaba'; }
    return null;
  }
  private checkDuty(s: Sim) {
    if (!this.isMember(s) || this.st.time.speed === undefined) return;
    const d = this.dutyStart(s); if (!d) return;
    const mark = this.st.time.day * 10 + (d === 'munkaba' ? 1 : 2);
    if (s.stats.lastDuty === mark || (d === 'munkaba' && s.stats.skipWork === this.st.time.day)) return;
    s.stats.lastDuty = mark; this.clearQueue(s); s.queue.push(this.mk(d, false));
  }
  private checkReturn(s: Sim) {
    const { minute, day } = this.st.time; const dayStart = s.stats.leftDay ?? day;
    const end = s.location === 'work' && s.career ? CAREER[s.career.careerId].end : SCHOOL[s.stage as keyof typeof SCHOOL]?.end ?? 14;
    if ((day - dayStart) * 1440 + minute < end * 60) return;
    const wasWork = s.location === 'work'; const [gx, gz] = this.spot(...this.gate());
    s.location = 'home'; s.position = { x: gx + 0.5, z: gz + 0.5, rotY: Math.PI }; s.path = []; s.queue = []; s.seat = null; s.asleep = false;
    if (this.st.outing) s.location = 'away';
    if (wasWork && s.career) {
      const c = s.career, def = CAREER[c.careerId], start = s.stats.leftAt ?? def.start * 60;
      const hours = clamp(end - Math.max(def.start, start / 60), 0, end - def.start);
      const got = R.earn(this.st, R.wagePerHour(c.careerId, c.level) * hours);
      const res = R.workDay(s, s.stats.leftMood ?? 50); R.addXp(s, def.skill, 25); s.stats.kereset = (s.stats.kereset ?? 0) + got;
      this.note(`${s.firstName} hazaért a munkából: +${fmt(got)} krajcár.`, 'penz', s.id);
      if (res === 'elolepes') { const b = R.earn(this.st, R.wagePerHour(c.careerId, c.level) * 6); R.addMoodlet(s, this.now, 'elolepes', 20, 24, 'Előléptették'); this.note(`Előléptetés! ${s.firstName} új beosztása: ${def.titles[c.level - 1]}. Jutalom: ${fmt(b)} krajcár.`, 'jo', s.id); }
    } else if (s.school) {
      const sc = s.school; sc.performance = clamp(sc.performance + ((s.stats.leftMood ?? 50) - 45) * 0.25 + (sc.homework ? 7 : -8), 0, 100); sc.homework = s.stage === 'ovodas';
      const g = clamp(Math.round(1 + sc.performance / 22), 1, 5), old = sc.grade; sc.grade = g; s.stats.jegy = g; R.addXp(s, 'logika', 30); s.needs.tarsasag = Math.max(s.needs.tarsasag, 70);
      if (s.stage !== 'ovodas' && g > old) { const b = R.earn(this.st, 25 * g); R.addMoodlet(s, this.now, 'jojegy', 10, 12, 'Jobb jegyet kapott'); this.note(`${s.firstName} javított: ${g}-es átlag! Ösztöndíj: ${fmt(b)} krajcár.`, 'jo', s.id); }
      else this.note(`${s.firstName} hazaért: ${SCHOOL[s.stage as keyof typeof SCHOOL].name}${s.stage === 'ovodas' ? '' : `, átlag: ${g}`}.`, 'info', s.id);
    }
    this.aspirations(s);
  }

  // ================= sor =================
  mk(actionId: string, auto: boolean, t: Partial<QueuedAction> = {}): QueuedAction { return { id: 'q' + this.qid++ + '_' + this.st.nextId++, actionId, phase: 'walk', progress: 0, auto, ...t }; }
  /** Játékos utasítása: az önálló cselekvéseket félbeszakítja. */
  command(s: Sim, actionId: string, t: Partial<QueuedAction> = {}): boolean {
    if (s.location !== 'home' || s.stage === 'ujszulott') return false;
    const so = SOCIAL[actionId], other = t.targetSimId ? this.st.sims[t.targetSimId] : null;
    // egymás mellett ülve is összebújhatnak
    if (so?.anim === 'osszebuj' && other && s.seat && other.seat?.objectId === s.seat.objectId && !other.asleep && !s.asleep) { s.queue = [{ ...this.mk(actionId, false, { targetSimId: other.id }), phase: 'do', bad: this.refuses(s, other, so) }]; other.queue = [{ ...this.mk('varakozik', true, { targetSimId: s.id }), phase: 'do' }]; return true; }
    if (so && other && verbal(so) && this.hears(s, other, 5.5) && this.canTalk(s)) { if (!this.canTalk(other)) { this.note(`${other.firstName} most nem tud beszélgetni.`, 'info', other.id); return false; } this.say(s, other, so, false); return true; }
    while (s.queue[0]?.auto) this.cancel(s, s.queue[0].id);
    s.queue = s.queue.filter(q => !q.auto);
    if (s.queue.length >= MAX_QUEUE) { this.note('A teendők listája megtelt (legfeljebb 6).', 'info'); return false; }
    s.queue.push(this.mk(actionId, false, t)); return true;
  }
  cancel(s: Sim, qId: string) {
    const i = s.queue.findIndex(q => q.id === qId); if (i < 0) return;
    if (i === 0) { s.path = []; s.asleep = false; } s.queue.splice(i, 1);
  }
  clearQueue(s: Sim) { s.queue = []; s.path = []; s.asleep = false; }
  leaveSeat(s: Sim) {
    if (!s.seat) return; const f = s.seat.from; s.seat = null;
    const [x, z] = this.nav.free(f[0], f[1]) && !this.held(f[0], f[1], s) ? f : this.spot(f[0], f[1], s); s.position.x = x + 0.5; s.position.z = z + 0.5;
  }
  slotPos(objId: string, slot: number, lie = false) {
    const o = this.lot.objects[objId]; if (!o) return null; const def = OBJ[o.defId]; const sl: Slot | undefined = lie && def.lie ? def.lie : def.slots?.[slot]; if (!sl) return null;
    const p = toWorld(o, sl.x, sl.z); return { ...p, y: sl.y, rot: ((o.rot + sl.rot) * Math.PI) / 2 };
  }
  private taken(objId: string, except: Sim) { return this.present.filter(s => s !== except && (s.seat?.objectId === objId || s.queue[0]?.targetObjectId === objId)); }
  freeSlot(o: PlacedObject, s: Sim, whole = false): number {
    const n = OBJ[o.defId].slots?.length ?? 1, t = this.present.filter(x => x !== s && x.seat?.objectId === o.id);
    if (whole) return t.length ? -1 : 0;
    if (t.some(x => x.queue[0]?.actionId === 'szundi' && OBJ[o.defId].lie)) return -1;
    for (let i = 0; i < n; i++) if (!t.some(x => x.seat!.slot === i)) return i;
    return -1;
  }
  /** Ha a tárgynál nincs több hely, egy másik ugyanilyet ad a közelben. */
  spare(o: PlacedObject, s: Sim): string { const n = OBJ[o.defId].slots?.length; if (!n || this.freeSlot(o, s) >= 0 && this.taken(o.id, s).length < n) return o.id; const c = center(o); return Object.values(this.lot.objects).filter(x => kindOf(x.defId) === kindOf(o.defId) && this.freeSlot(x, s) >= 0).sort((a, b) => Math.hypot(center(a).x - c.x, center(a).z - c.z) - Math.hypot(center(b).x - c.x, center(b).z - c.z))[0]?.id ?? o.id; }
  private findSeat(s: Sim, near: { x: number; z: number }, maxD: number, atTable = false): PlacedObject | null {
    let best: PlacedObject | null = null, bd = 1e9;
    const tables = atTable ? Object.values(this.lot.objects).filter(o => OBJ[o.defId].table) : [];
    const room = this.roomAt(near.x, near.z);
    for (const o of Object.values(this.lot.objects)) {
      if (!OBJ[o.defId].seat || this.freeSlot(o, s) < 0 || this.taken(o.id, s).length >= (OBJ[o.defId].slots?.length ?? 1)) continue;
      const c = center(o); let d = Math.hypot(c.x - near.x, c.z - near.z) + Math.abs(levelOf(this.lot, c.z) - levelOf(this.lot, near.z)) * 6;
      if (this.roomAt(c.x, c.z) !== room && !atTable) continue;
      if (atTable) d += tables.length && facingTable(this.lot, c.x, c.z, (o.rot * Math.PI) / 2, 0.85) ? 0 : 6;
      if (d < bd && d <= maxD) { bd = d; best = o; }
    }
    return best;
  }
  roomAt(x: number, z: number) { const a = Math.floor(x), b = Math.floor(z); return inLot(this.lot, a, b) ? this.rooms.ids[idx(this.lot, a, b)] : 0; }

  // ================= séta =================
  private goals(s: Sim, q: QueuedAction): Cell[] {
    if (q.actionId === 'odamegy' && q.cell && this.held(q.cell[0], q.cell[1], s)) q.cell = this.spot(q.cell[0], q.cell[1], s);
    return this.goals0(s, q);
  }
  private goals0(s: Sim, q: QueuedAction): Cell[] {
    if (q.cell) return [q.cell];
    if (['munkaba', 'iskolaba', 'hazamegy'].includes(q.actionId)) return [this.gate()];
    if (q.targetSimId) {
      const t = this.st.sims[q.targetSimId];
      if (t.seat && this.lot.objects[t.seat.objectId]) return this.nav.approach({ ...this.lot.objects[t.seat.objectId], defId: this.lot.objects[t.seat.objectId].defId });
      const x = Math.floor(t.position.x), z = Math.floor(t.position.z), g: Cell[] = [];
      for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (this.nav.canStep(x, z, dx, dz)) g.push([x + dx, z + dz]);
      return g.length ? g : [this.nav.nearestFree(x, z)];
    }
    if (q.targetObjectId) return this.nav.approach(this.lot.objects[q.targetObjectId]);
    return [[Math.floor(s.position.x), Math.floor(s.position.z)]];
  }
  /** Várakozás: foglalt mosdóra vagy elfoglalt helyre. */
  private wait(s: Sim, q: QueuedAction, dt: number, why: string, room = 0) {
    if (room) this.waiting.set(s.id, room); if (!q.wait && !q.auto) this.note(why, 'info', s.id); q.wait = (q.wait ?? 0) + dt;
    if (q.wait > (q.auto ? 25 : 120)) { this.waiting.delete(s.id); this.cancel(s, q.id); s.stats.blockedUntil = this.now + 4; }
  }
  private walk(s: Sim, q: QueuedAction, dt: number) {
    s.asleep = false; this.waiting.delete(s.id);
    if (q.targetObjectId && !this.lot.objects[q.targetObjectId]) return this.cancel(s, q.id);
    if (q.targetSimId) { const t = this.st.sims[q.targetSimId]; if (!t || t.location !== 'home') { this.cancel(s, q.id); return; } }
    if (q.targetSimId) { const t = this.st.sims[q.targetSimId], so = SOCIAL[q.actionId]; if (so && verbal(so) && this.hears(s, t, 2.7)) { s.queue = s.queue.filter(x => x !== q); s.path = []; if (this.canTalk(t)) this.say(s, t, so, q.auto); else if (!q.auto) this.note(`${t.firstName} most nem tud beszélgetni.`, 'info', t.id); return; } }
    if (q.fine !== undefined && !s.seat) return this.closeIn(s, q, dt);
    // már ott ül, ahol kell
    if (s.seat && q.targetObjectId === s.seat.objectId) { s.path = []; return this.arrive(s, q); }
    if (!s.path.length) {
      const from = s.seat ? s.seat.from : ([Math.floor(s.position.x), Math.floor(s.position.z)] as Cell);
      const all = this.goals(s, q), leaving = ['munkaba', 'iskolaba', 'hazamegy'].includes(q.actionId), goals = leaving ? all : all.filter(g => !this.held(g[0], g[1], s));
      if (!goals.length && all.length) { // áll ott valaki: ha csak nézelődik, arrébb megy, különben kivárjuk
        const by = this.present.find(o => o !== s && !o.seat && all.some(g => Math.floor(o.position.x) === g[0] && Math.floor(o.position.z) === g[1]));
        if (by && !by.queue.length) by.queue.push(this.mk('odamegy', true, { cell: this.spot(Math.floor(by.position.x), Math.floor(by.position.z), by) }));
        const near = Math.hypot(all[0][0] + 0.5 - s.position.x, all[0][1] + 0.5 - s.position.z);
        if (near < 2.6) return this.wait(s, q, dt, `${by?.firstName ?? 'Valaki'} épp ott áll, ${s.firstName} megvárja.`);
        goals.push(this.spot(all[0][0], all[0][1], s)); s.path = this.nav.path(from, goals) ?? []; this.leaveSeat(s); if (!s.path.length) return this.wait(s, q, dt, `${s.firstName} várakozik.`); q.tries = (q.tries ?? 0) + 1; if (q.tries > 8) this.cancel(s, q.id); return;
      }
      if (goals.some(g => g[0] === from[0] && g[1] === from[1])) {
        this.leaveSeat(s);
        const tx = from[0] + 0.5, tz = from[1] + 0.5, d = Math.hypot(tx - s.position.x, tz - s.position.z);
        if (d > 0.08) { const k = Math.min(1, (WALK_SPEED * dt) / d); s.position.x += (tx - s.position.x) * k; s.position.z += (tz - s.position.z) * k; if (k < 1) return; }
        return this.closeIn(s, q, dt);
      }
      const start = this.nav.free(from[0], from[1]) ? from : this.nav.nearestFree(from[0], from[1]);
      const p = this.nav.path(start, goals);
      if (!p) {
        if (leaving) { this.leaveSeat(s); return this.arrive(s, q); }
        if (!q.auto) this.note(`${s.firstName} nem fér oda.`, 'rossz', s.id);
        this.cancel(s, q.id); s.stats.blockedUntil = this.now + 20; return;
      }
      this.leaveSeat(s); s.path = p;
    }
    let left = WALK_SPEED * dt * (s.stage === 'idos' ? 0.75 : s.stage === 'ovodas' ? 0.8 : 1);
    while (left > 0 && s.path.length) {
      const [cx, cz] = s.path[0], room = this.roomAt(cx, cz);
      if (this.bath.has(room) && this.roomAt(s.position.x, s.position.z) !== room) {
        const u = this.bathUser(room, s); if (u) return this.wait(s, q, dt, `Foglalt a mosdó: ${s.firstName} megvárja, amíg ${u.firstName} végez.`, room);
        this.claim.set(room, s.id);
      }
      const L = levels(this.lot) > 1 ? levelOf(this.lot, cz) - levelOf(this.lot, s.position.z) : 0, P = s.position; if (L < 0) { P.z -= stride(this.lot); P.h = LEVEL_H; } else if (L > 0) P.h ??= 0;
      const dx = cx + 0.5 - P.x, dz = cz + 0.5 - (L > 0 ? stride(this.lot) : 0) - P.z, d = Math.hypot(dx, dz) * (P.h === undefined ? 1 : 1.6) ;
      if (d > 1e-4) s.position.rotY = Math.atan2(dx, dz);
      if (d <= left) { s.position.x = cx + 0.5; s.position.z = cz + 0.5; s.path.shift(); left -= d; if (L > 0 || climbAt(this.lot, P.x, P.z) === null) delete P.h; } else { s.position.x += (dx / d) * left; s.position.z += (dz / d) * left; left = 0; if (P.h !== undefined) { const c = climbAt(this.lot, P.x, P.z); if (c === null && L <= 0) delete P.h; else P.h = c ?? P.h; } }
    }
    if (!s.path.length) { const g = this.goals(s, q), x = Math.floor(s.position.x), z = Math.floor(s.position.z); if (g.length && !g.some(c => c[0] === x && c[1] === z) && !q.targetSimId) return; this.closeIn(s, q, 0); }
  }
  /** Az utolsó lépés: pontosan a tárgy elé áll, nem a mező közepére. */
  private closeIn(s: Sim, q: QueuedAction, dt: number) {
    if (q.fine === undefined) { const o = q.targetObjectId ? this.lot.objects[q.targetObjectId] : null, a = ACTION[q.actionId], d = o && OBJ[o.defId]; q.fine = o && d && a && !a.base && !a.seatNear && !q.cell && !d.slots && (d.layer ?? 'normal') === 'normal' && !AFAR.has(a.id) && kindOf(o.defId) !== 'tv' ? this.nav.stand(o, s.position.x, s.position.z) : null; }
    const f = q.fine; if (f) { const dx = f.x - s.position.x, dz = f.z - s.position.z, d = Math.hypot(dx, dz); if (d > 0.02) { const k = Math.min(1, (WALK_SPEED * 0.8 * dt) / d); if (d > 0.2) s.position.rotY = Math.atan2(dx, dz); s.position.x += dx * k; s.position.z += dz * k; if (k < 1) return; } }
    this.arrive(s, q);
  }
  private face(s: Sim, x: number, z: number) { if (Math.hypot(x - s.position.x, z - s.position.z) > 0.05) s.position.rotY = Math.atan2(x - s.position.x, z - s.position.z); }

  private arrive(s: Sim, q: QueuedAction) {
    if (q.actionId === 'odamegy') { s.queue.shift(); return; }
    if (q.actionId === 'munkaba' || q.actionId === 'iskolaba') return this.depart(s, q.actionId);
    if (q.actionId === 'hazamegy') { s.location = 'away'; s.queue = []; this.st.visitors = this.st.visitors.filter(v => v.simId !== s.id); this.note(`${s.firstName} hazament.`, 'info'); this.onChange(); return; }
    if (q.targetSimId) {
      const t = this.st.sims[q.targetSimId], d = Math.hypot(t.position.x - s.position.x, t.position.z - s.position.z);
      if (d > 1.75 || this.roomAt(t.position.x, t.position.z) !== this.roomAt(s.position.x, s.position.z)) { if (t.seat && CLOSE.has(SOCIAL[q.actionId].anim) && this.standUp(t)) return; q.tries = (q.tries ?? 0) + 1; if (q.tries > 5) this.cancel(s, q.id); return; }
      const so = SOCIAL[q.actionId];
      if (t.asleep && !so.babyOnly) { this.note(`${t.firstName} alszik, most ne zavarjuk.`, 'info', t.id); return this.cancel(s, q.id); }
      if (t.seat && CLOSE.has(so.anim)) { if (!this.standUp(t)) { this.note(`${t.firstName} épp mással van elfoglalva.`, 'info', t.id); this.cancel(s, q.id); } return; }
      this.face(s, t.position.x, t.position.z);
      q.seed ??= Math.floor(Math.random() * 1000);
      if (!so.babyOnly && t.stage !== 'ujszulott') {
        const tq = t.queue[0];
        if (!tq || (tq.auto && (tq.phase === 'walk' || !t.seat))) { t.path = []; this.settle(t); t.queue = [this.mk('varakozik', true, { targetSimId: s.id }), ...t.queue.filter(x => !x.auto)]; t.queue[0].phase = 'do'; this.face(t, s.position.x, s.position.z); }
        else if (tq.phase === 'walk') { q.tries = (q.tries ?? 0) + 1; if (q.tries > 6) this.cancel(s, q.id); return; }
      }
      q.bad = this.refuses(s, t, so);
      q.phase = 'do'; return;
    }
    const def = ACTION[q.actionId], o = q.targetObjectId ? this.lot.objects[q.targetObjectId] : null;
    if (o) {
      const od = OBJ[o.defId], from: Cell = s.seat ? s.seat.from : [Math.floor(s.position.x), Math.floor(s.position.z)];
      if (def.base) {
        if (!s.seat || s.seat.objectId !== o.id) {
          const lie = def.id === 'szundi' && !!od.lie, slot = this.freeSlot(o, s, lie);
          if (slot < 0) { if (!q.auto) this.note(`Ez most foglalt (${od.name}).`, 'info', s.id); return this.cancel(s, q.id); }
          s.seat = { objectId: o.id, slot, from };
        }
        const p = this.slotPos(o.id, s.seat.slot, def.id === 'szundi'); if (!p) { s.seat = null; return this.cancel(s, q.id); } s.position = { x: p.x, z: p.z, rotY: p.rot };
      } else if (q.actionId === 'eves' && od.seat) {
        if (!s.seat) { const slot = this.freeSlot(o, s); if (slot >= 0) s.seat = { objectId: o.id, slot, from }; }
        if (s.seat) { const p = this.slotPos(o.id, s.seat.slot)!; s.position = { x: p.x, z: p.z, rotY: p.rot }; }
      } else if (def.seatNear) {
        // leül egy közeli helyre, ha van
        if (od.seat && s.seat) { /* már ül */ }
        else {
          const c = center(o), seat = this.findSeat(s, c, 7);
          if (seat) {
            const g = this.nav.approach(seat), p = this.nav.path(from, g), at = g.some(x => x[0] === from[0] && x[1] === from[1]) ? from : p?.[p.length - 1];
            if (at && !q.cell) { q.cell = at; q.food = 0; (q as QueuedAction & { seatId?: string }).seatId = seat.id; s.path = p ?? []; if (s.path.length) return; }
          }
          const sid = (q as QueuedAction & { seatId?: string }).seatId, so = sid ? this.lot.objects[sid] : null;
          if (so && !s.seat) { const slot = this.freeSlot(so, s); if (slot >= 0) { s.seat = { objectId: so.id, slot, from }; const p = this.slotPos(so.id, slot)!; s.position = { x: p.x, z: p.z, rotY: p.rot }; } }
          if (!s.seat) this.face(s, c.x, c.z);
        }
      } else { const c = center(o); this.face(s, c.x, c.z); if (od.use === 'front') s.position.rotY = ((o.rot + 2) % 4) * (Math.PI / 2); }
    }
    q.phase = 'do'; this.begin(s, q, def);
  }
  private settle(s: Sim) { if (s.seat) return; }

  /** Indulás pillanata: költségek, feltételek. */
  private begin(s: Sim, q: QueuedAction, def: ActionDef) {
    if (def.special === 'fozes' && !q.recipe) { const c = H.ownChoice(this, s, q.actionId); if (c) { q.recipe = c.recipe; q.portions = c.portions; } } if (def.special === 'fozes' && q.recipe) q.dur = cookTime(RECIPE[q.recipe], q.portions ?? 1);
    const cost = H.costOf(q, def.cost); if (cost && this.isMember(s)) {
      if (this.st.money < cost && (def.special === 'fozes' || def.income || def.id === 'festes')) { this.note('Nincs elég krajcár a hozzávalókra.', 'rossz', s.id); return this.cancel(s, q.id); }
      this.st.money -= Math.min(this.st.money, cost);
    }
    if (def.anim === 'fekszik') s.asleep = true;
  }
  private depart(s: Sim, what: 'munkaba' | 'iskolaba') {
    s.queue = []; s.path = []; s.seat = null; s.asleep = false; s.stats.leftDay = this.st.time.day; s.stats.leftAt = this.st.time.minute; s.stats.leftMood = R.mood(s, this.now);
    s.location = what === 'munkaba' ? 'work' : 'school'; if (this.st.outing && !this.members.some(m => m.location === 'home')) this.leaveSoon = true;
  }

  // ================= végrehajtás =================
  private perform(s: Sim, q: QueuedAction, dt: number) {
    q.progress += dt;
    if (q.targetSimId && SOCIAL[q.actionId]) return this.performSocial(s, q, dt, SOCIAL[q.actionId]);
    const def = ACTION[q.actionId], dur = q.dur ?? def.dur;
    if (TOGETHER.has(q.actionId) && !s.asleep) this.together(s, q, dt);
    if (def.gains) for (const n of NEEDS) if (def.gains[n]) s.needs[n] = clamp(s.needs[n] + (def.gains[n]! * dt) / 60, 0, 100);
    if (def.anim === 'fekszik' && !s.asleep) s.asleep = true;
    if (q.actionId === 'eves') s.needs.ehseg = clamp(s.needs.ehseg + ((q.food ?? 40) * dt) / dur, 0, 100);
    if (def.skill && def.xp) { const up = R.addXp(s, def.skill, (def.xp * dt) / 60); if (up) this.levelUp(s, def.skill); }
    const full = def.until && s.needs[def.until] >= 99.5 && q.progress > 10;
    const needStop = q.auto && q.progress > 8 && !def.until && q.actionId !== 'eves' && Math.min(s.needs.mosdo, s.needs.ehseg, s.needs.energia) < 9;
    if (this.skipping && s.asleep) for (const n of ['mosdo', 'ehseg'] as NeedKey[]) s.needs[n] = Math.max(s.needs[n], 24);
    const wake = q.actionId === 'alvas' && q.auto && (s.needs.mosdo < 6 || s.needs.ehseg < 6);
    if (q.progress >= dur || full || wake) this.finish(s, q, def); else if (needStop) this.cancel(s, q.id);
  }
  /** Ha többen csinálják ugyanazt egymás mellett, közelebb kerülnek egymáshoz. */
  private together(s: Sim, q: QueuedAction, dt: number) {
    const o = q.targetObjectId ? this.lot.objects[q.targetObjectId] : null; if (!o) return; const c = center(o), l = this.present.filter(x => { const p = x.queue[0]; if (x === s || p?.phase !== 'do' || p.actionId !== q.actionId || !p.targetObjectId) return false; if (p.targetObjectId === q.targetObjectId) return true; const t = this.lot.objects[p.targetObjectId]; if (!t) return false; const d = center(t); return Math.hypot(d.x - c.x, d.z - c.z) < 5 && this.roomAt(c.x, c.z) === this.roomAt(d.x, d.z); }); if (!l.length) return;
    s.needs.tarsasag = clamp(s.needs.tarsasag + (26 * dt) / 60, 0, 100); s.needs.szorakozas = clamp(s.needs.szorakozas + (8 * dt) / 60, 0, 100); for (const x of l) if (s.id < x.id) R.changeRel(this.st, s.id, x.id, (7 * dt) / 60); if (q.progress > 8) R.addMoodlet(s, this.now, 'kozosprogram', 7, 6, 'Jól érezte magát a többiekkel');
  }
  private levelUp(s: Sim, skill: string) { this.note(`${s.firstName} fejlődött: ${SKILLS[skill]} ${s.skills[skill].level}. szint.`, 'jo', s.id); R.addMoodlet(s, this.now, 'fejlodes', 6, 5, 'Új dolgot tanult'); this.aspirations(s); }

  private finish(s: Sim, q: QueuedAction, def: ActionDef) {
    s.asleep = false; s.queue.shift(); s.path = [];
    const o = q.targetObjectId ? this.lot.objects[q.targetObjectId] : undefined, h = this.house, now = this.now, member = this.isMember(s);
    if (def.mood) R.addMoodlet(s, now, def.mood.id, def.mood.value, def.mood.hours, def.mood.reason);
    if (def.skill && s.favorites.hobby === def.skill) R.addMoodlet(s, now, 'kedvenc', 7, 5, 'A kedvenc hobbijával foglalkozott');
    if (def.income && member) {
      const lvl = s.skills[def.skill!].level; const got = R.earn(this.st, (def.income.base + def.income.perLevel * lvl) * (0.85 + Math.random() * 0.3));
      s.stats.hobbi = (s.stats.hobbi ?? 0) + got; this.note(`${def.income.what}: +${fmt(got)} krajcár.`, 'penz', s.id);
    }
    const eat = (food: number, quality: number, recipe?: string) => {
      const seat = this.findSeat(s, s.position, 14, true);
      s.queue.unshift(this.mk('eves', q.auto, { food, quality, recipe, targetObjectId: seat?.id }));
    };
    switch (def.special) {
      case 'nasi': eat(38, 0); break;
      case 'gyorsetel': eat(52, 1); break;
      case 'szendvics': eat(46 + s.skills.fozes.level * 2, 2); break;
      case 'fozes': H.cooked(this, s, q, eat); break;
      case 'szed': if (o && !o.state.bad && (o.state.portions ?? 0) > 0) { const x = RECIPE[o.state.food ?? '']; H.takeDish(this, o); eat(x?.food ?? 70, o.state.quality ?? 3, x?.id); } break;
      case 'hivas': if (o) H.callAll(this, s, o, 96); break;
      case 'elrak': if (o) { H.store(this, { food: o.state.food!, portions: o.state.portions ?? 1, quality: o.state.quality ?? 3, born: o.state.born ?? now }); delete this.lot.objects[o.id]; h.dishes = Math.min(30, h.dishes + 1); this.note(`${s.firstName} eltette a maradékot a hűtőbe.`, 'info', s.id); this.onChange(); } break;
      case 'kidob': if (o) { delete this.lot.objects[o.id]; h.dishes = Math.min(30, h.dishes + 1); this.onChange(); } break;
      case 'foetel': {
        const f = H.fridgeOf(this); h.fridge = f.filter(d => !d.bad); const d = h.fridge.find(x => x.food === q.recipe) ?? h.fridge[0]; if (!d) { eat(38, 0); break; } if (--d.portions <= 0) h.fridge = h.fridge.filter(x => x !== d);
        const x = RECIPE[d.food], heat = x?.cold ? null : Object.values(this.lot.objects).filter(t => ['mikro', 'tuzhely'].includes(kindOf(t.defId))).sort((a, b) => (kindOf(a.defId) === 'mikro' ? 0 : 1) - (kindOf(b.defId) === 'mikro' ? 0 : 1))[0];
        if (heat) s.queue.unshift(this.mk('melegit', q.auto, { targetObjectId: heat.id, recipe: d.food, food: x?.food ?? 70, quality: Math.max(0, d.quality - 1), dur: kindOf(heat.defId) === 'mikro' ? 5 : 12 })); else eat(x?.food ?? 70, x?.cold ? d.quality : Math.max(0, d.quality - 4), d.food); break;
      }
      case 'melegit': eat(q.food ?? 70, q.quality ?? 2, q.recipe); break;
      case 'posta': { const l = H.waitingMail(this); for (const m of l) m.read = true; H.flag(this); if (l.some(m => m.kind === 'level' || m.kind === 'kepeslap')) R.addMoodlet(s, now, 'level', 6, 8, 'Kedves levelet kapott'); if (l.some(m => m.kind === 'ajandek')) R.addMoodlet(s, now, 'ajandek', 8, 8, 'Ajándékot kapott'); if (!q.auto) this.onMail(); else if (l.length) this.note(`${s.firstName} behozta a postát (${l.length} darab). A postaládánál elolvasható.`, 'info', s.id); break; }
      case 'eves': {
        h.dishes = Math.min(30, h.dishes + 1); const ql = q.quality ?? 0;
        if (ql >= 9) R.addMoodlet(s, now, 'etel', 14, 8, 'Fenséges ételt evett'); else if (ql >= 5) R.addMoodlet(s, now, 'etel', 9, 7, 'Finomat evett'); else if (ql >= 2) R.addMoodlet(s, now, 'etel', 4, 5, 'Jóllakott'); if (q.recipe && RECIPE[q.recipe]?.fav === s.favorites.food) R.addMoodlet(s, now, 'kedvencetel', 9, 8, 'A kedvenc ételét ette');
        if (!s.seat) R.addMoodlet(s, now, 'allva', -3, 3, 'Állva kellett ennie');
        if (s.seat) { const near = this.present.find(x => x !== s && x.queue[0]?.actionId === 'eves' && x.queue[0].phase === 'do' && Math.hypot(x.position.x - s.position.x, x.position.z - s.position.z) < 3); if (near) { R.changeRel(this.st, s.id, near.id, 3); s.needs.tarsasag = clamp(s.needs.tarsasag + 15, 0, 100); R.addMoodlet(s, now, 'kozoseb', 6, 6, 'Együtt evett valakivel'); } }
        break;
      }
      case 'gyertya': if (o) { o.state.art = (o.state.art ?? 0) + 1; this.onChange(); } break;
      case 'mosogatas': h.dishes = 0; R.addMoodlet(s, now, 'rend', 4, 5, 'Rendet rakott a konyhában'); break;
      case 'kapcsolas': if (o) { o.state.off = !o.state.off; this.onChange(); } break;
      case 'hazi': if (s.school) { s.school.homework = true; R.addMoodlet(s, now, 'hazi', 5, 6, 'Kész a házi feladat'); } break;
      case 'ultetes': if (o) { o.state.stage = 1; o.state.growth = 0; o.state.water = 60; this.onChange(); } break;
      case 'ontozes': if (o) { o.state.water = 100; } break;
      case 'betakaritas': if (o && (o.state.growth ?? 0) >= 100) {
        const lvl = s.skills.kerteszkedes.level, n = 4 + lvl; o.state.stage = 0; o.state.growth = 0; h.veggies += 2; s.stats.termes = (s.stats.termes ?? 0) + 1;
        const got = R.earn(this.st, n * (9 + lvl * 2)); this.note(`Betakarítás: ${n} kosár zöldség, a felesleg ára +${fmt(got)} krajcár. Kettő a konyhába került.`, 'penz', s.id); this.onChange();
      } break;
      case 'festmeny': s.stats.festmeny = (s.stats.festmeny ?? 0) + 1; if (o) { o.state.art = (o.state.art ?? 0) + 1; this.onChange(); } break;
    }
    if (!s.queue.length || s.queue[0].targetObjectId !== s.seat?.objectId) { /* felkel, amikor indul */ }
    this.aspirations(s);
  }

  // ================= társas =================
  socialAllowed(a: Sim, b: Sim, d: SocialDef): { ok: boolean; why?: string } {
    const kid = (x: Sim) => ['ovodas', 'kisiskolas'].includes(x.stage); if (!d.babyOnly && b.stage !== 'ujszulott') { if (d.grown && (kid(a) || kid(b))) return { ok: false }; if (d.kidOnly && !['kisiskolas', 'kamasz'].includes(b.stage)) return { ok: false }; if (d.priestOnly && !isPriest(b)) return { ok: false }; if ((isPriest(a) || isPriest(b)) && (d.romantic || d.partnerOnly || ['koltozz', 'templom'].includes(d.special ?? '') || d.group === 'Vitás')) return { ok: false }; if (d.special === 'templom' && this.st.outing) return { ok: false }; }
    if (d.babyOnly) return b.stage === 'ujszulott' && R.canCare(a) ? { ok: true } : { ok: false };
    if (b.stage === 'ujszulott') return { ok: false };
    if (d.familyOnly && !(this.isMember(a) && this.isMember(b) && !R.isAdult(b))) return { ok: false };
    if (d.id === 'kozos_jatek' && R.isAdult(a) && R.isAdult(b)) return { ok: false };
    if (d.romantic && !R.canRomance(this.st, a.id, b.id)) return { ok: false };
    if (d.partnerOnly && a.partnerId !== b.id) return { ok: false };
    if (d.notPartner && a.partnerId === b.id) return { ok: false };
    if (d.special === 'koltozz' && (this.isMember(b) || !this.isMember(a))) return { ok: false };
    const r = R.rel(this.st, a.id, b.id);
    if (d.minF && r.friendship < d.minF) return { ok: false, why: `${d.minF} barátság kell` };
    if (d.minR && r.romance < d.minR) return { ok: false, why: `${d.minR} vonzalom kell` };
    if (d.special === 'par' && (a.partnerId || b.partnerId)) return { ok: false, why: 'Valamelyiküknek már van párja' };
    if (d.special === 'koltozz' && this.house.memberIds.length >= MAX_FAMILY) return { ok: false, why: 'Betelt a ház (10 fő)' };
    if (d.special === 'gyerek') {
      if (this.house.memberIds.length >= MAX_FAMILY) return { ok: false, why: 'Betelt a ház (10 fő)' };
      if (a.pregnancy || b.pregnancy) return { ok: false, why: 'Már úton van a baba' };
      if (!R.canBiologicalChild(a, b)) return { ok: false, why: 'Az örökbefogadás a Család menüben érhető el' };
      if (!this.isMember(a) || !this.isMember(b)) return { ok: false, why: 'Előbb költözzetek össze' };
    }
    return { ok: true };
  }
  private performSocial(s: Sim, q: QueuedAction, dt: number, d: SocialDef) {
    const t = this.st.sims[q.targetSimId!]; if (!t || t.location !== 'home') return this.cancel(s, q.id);
    if (Math.hypot(t.position.x - s.position.x, t.position.z - s.position.z) > 2.2) { q.phase = 'walk'; q.progress = 0; q.tries = (q.tries ?? 0) + 1; if (q.tries > 5) this.cancel(s, q.id); return; }
    if (!s.seat) this.face(s, t.position.x, t.position.z);
    const w = t.queue[0]; if (w?.actionId === 'varakozik') { w.progress = 0; if (!t.seat) this.face(t, s.position.x, s.position.z); }
    const k = dt / d.dur;
    for (const x of [s, t]) { x.needs.tarsasag = clamp(x.needs.tarsasag + d.social * k, 0, 100); if (d.fun) x.needs.szorakozas = clamp(x.needs.szorakozas + d.fun * k, 0, 100); }
    if (d.id === 'etetes') t.needs.ehseg = clamp(t.needs.ehseg + 95 * k, 0, 100);
    if (d.id === 'pelenkazas') { t.needs.mosdo = clamp(t.needs.mosdo + 100 * k, 0, 100); t.needs.higienia = clamp(t.needs.higienia + 100 * k, 0, 100); }
    if (d.id === 'ringatas') t.needs.energia = clamp(t.needs.energia + 12 * k, 0, 100);
    if (q.progress < d.dur) return;
    s.queue.shift(); if (w?.actionId === 'varakozik') t.queue.shift(); this.socialDone(s, t, d, !!q.bad);
  }
  private socialDone(s: Sim, t: Sim, d: SocialDef, bad: boolean) {
    let m = 1; for (const tr of s.traits) m *= (TRAIT[tr]?.social ?? 1); m *= 1 + s.skills.karizma.level * 0.05;
    let rm = 1; for (const tr of [...s.traits, ...t.traits]) rm *= TRAIT[tr]?.romance ?? 1;
    if (d.likes?.some(l => t.traits.includes(l) || t.favorites.hobby === l)) m *= 1.4;
    if (bad) { R.changeRel(this.st, s.id, t.id, -2, d.romantic ? -2 : 0); this.note(`${t.firstName} most nem volt vevő erre.`, 'info', t.id); }
    else R.changeRel(this.st, s.id, t.id, d.friend > 0 ? d.friend * m : d.friend, (d.romance ?? 0) * ((d.romance ?? 0) > 0 ? rm : 1));
    if (d.mood && !bad) { R.addMoodlet(t, this.now, d.mood.id, d.mood.value, d.mood.hours, d.mood.reason); if (['oleles', 'csok', 'vita', 't_puszi', 't_szeretlek', 't_hit', 't_ima', 't_bocsanat'].includes(d.id) || d.priestOnly) R.addMoodlet(s, this.now, d.mood.id, d.mood.value, d.mood.hours, ['vita', 't_hit', 't_ima'].includes(d.id) ? d.mood.reason : d.priestOnly ? d.mood.reason : `${d.label.replace(/[!?„”]/g, '')}: ${t.firstName}`); }
    if (R.addXp(s, 'karizma', d.dur * 1.2)) this.levelUp(s, 'karizma');
    if (d.special && !bad) this.socialSpecial(s, t, d.special);
    this.aspirations(s);
  }
  /** Mit mond épp: kinek a feje fölött melyik mondat látszik. */
  speech(): { simId: string; text: string }[] {
    const out: { simId: string; text: string }[] = [];
    for (const s of this.present) { const q = s.queue[0]; if (!q || q.phase !== 'do' || !q.targetSimId || !SOCIAL[q.actionId]?.talks) continue; const t = this.st.sims[q.targetSimId], l = lines(q.actionId, q.seed ?? 0, t.firstName, q.bad); if (!l.length) continue; const i = Math.min(l.length - 1, Math.floor((q.progress / SOCIAL[q.actionId].dur) * l.length)); out.push({ simId: i % 2 ? t.id : s.id, text: i % 2 ? l[i] : l[i] }); }
    for (const c of this.chats) { const a = this.st.sims[c.a], b = this.st.sims[c.b]; if (!a || !b || c.wait > 0) continue; const l = lines(c.id, c.seed, b.firstName, c.bad); if (!l.length) continue; const i = Math.min(l.length - 1, Math.floor((c.p / SOCIAL[c.id].dur) * l.length)); out.push({ simId: i % 2 ? b.id : a.id, text: l[i] }); }
    const pr = this.present.find(s => s.queue[0]?.actionId === 'liturgia' && s.queue[0].phase === 'do');
    if (pr) { const i = Math.floor(pr.queue[0].progress / 5), L = LITURGY[Math.min(LITURGY.length - 1, i)]; if (pr.queue[0].progress % 5 < 3.4) out.push({ simId: pr.id, text: L[0] }); else for (const s of this.present) if (s.queue[0]?.actionId === 'mise' && s.queue[0].phase === 'do') out.push({ simId: s.id, text: L[1] }); }
    return out;
  }
  // ================= beszélgetés közben is =================
  chatOf(id: string) { return this.chats.find(c => c.a === id || c.b === id); }
  /** Akivel épp beszél. */
  partner(id: string): Sim | null { const c = this.chatOf(id); return c ? this.st.sims[c.a === id ? c.b : c.a] ?? null : null; }
  /** Falon át nem lehet beszélgetni: egy szobában (vagy mindketten kint), egymás közelében. */
  hears(a: Sim, b: Sim, d = 5.5) { return a.location === 'home' && b.location === 'home' && this.roomAt(a.position.x, a.position.z) === this.roomAt(b.position.x, b.position.z) && Math.hypot(a.position.x - b.position.x, a.position.z - b.position.z) <= d; }
  canTalk(s: Sim) { const q = s.queue[0]; return !s.asleep && s.stage !== 'ujszulott' && s.location === 'home' && !(q?.phase === 'do' && SILENT.has(q.actionId)); }
  private refuses(s: Sim, t: Sim, so: SocialDef) { return !so.babyOnly && so.friend > 0 && (!so.special || so.special === 'templom') && so.group !== 'Hit' && Math.random() < clamp(0.2 - R.mood(t, this.now) / 400 - R.rel(this.st, s.id, t.id).friendship / 300 + (so.romantic ? 0.05 : 0), 0.02, 0.3); }
  private standUp(t: Sim): boolean { if (t.asleep || (t.queue[0] && !t.queue[0].auto)) return false; t.queue = t.queue.filter(x => !x.auto); this.leaveSeat(t); return true; }
  private say(s: Sim, t: Sim, d: SocialDef, auto: boolean) {
    const c: Chat = { a: s.id, b: t.id, id: d.id, p: 0, seed: Math.floor(Math.random() * 1000), bad: this.refuses(s, t, d), auto, wait: 0 };
    if (this.chatOf(s.id) || this.chatOf(t.id)) { if (auto) return; // a játékos kérése előbbre való, mint a maguktól kezdett csevegés
      for (const x of this.chats.filter(x => x.auto && [x.a, x.b].some(i => i === s.id || i === t.id))) this.chats.splice(this.chats.indexOf(x), 1);
      if (this.chatOf(s.id) || this.chatOf(t.id)) { if (this.chatQ.length < 8) this.chatQ.push(c); return; } }
    this.chats.push(c);
  }
  private stepChats(dt: number) {
    for (const c of [...this.chats]) {
      const a = this.st.sims[c.a], b = this.st.sims[c.b], d = SOCIAL[c.id], end = () => { this.chats = this.chats.filter(x => x !== c); };
      if (!a || !b || !d || !this.canTalk(a) || !this.canTalk(b)) { end(); continue; }
      const l = Math.hypot(a.position.x - b.position.x, a.position.z - b.position.z), near = this.hears(a, b, 6.5);
      if ((!near || l > 2.6) && !a.queue.length && !a.seat && a.idle < 90) { const s = this.spot(Math.floor(b.position.x), Math.floor(b.position.z), a); if (Math.hypot(s[0] + 0.5 - a.position.x, s[1] + 0.5 - a.position.z) > 0.8) a.queue.push(this.mk('odamegy', true, { cell: s })); }
      if (!near) { if ((c.wait += dt) > 14) end(); continue; }
      c.wait = 0; c.p += dt; const k = dt / d.dur;
      for (const x of [a, b]) { x.needs.tarsasag = clamp(x.needs.tarsasag + d.social * k, 0, 100); if (d.fun) x.needs.szorakozas = clamp(x.needs.szorakozas + d.fun * k, 0, 100); if (!x.seat && !x.queue.length) { const o = x === a ? b : a; this.face(x, o.position.x, o.position.z); } }
      if (c.p >= d.dur) { end(); this.socialDone(a, b, d, c.bad); }
    }
    if (this.chatQ.length) { const i = this.chatQ.findIndex(c => !this.chatOf(c.a) && !this.chatOf(c.b)); if (i >= 0) this.chats.push(...this.chatQ.splice(i, 1)); }
    // evés, ülés, főzés, séta közben maguktól is szóba elegyednek
    if ((this.chatT += dt) < 4) return; this.chatT = 0; if (!this.st.settings.freeWill) return;
    for (const s of this.present) { const q = s.queue[0]; if (!q || !s.freeWill || isPriest(s) || this.chatOf(s.id) || !this.canTalk(s) || Math.random() > (q.actionId === 'eves' ? 0.6 : 0.3)) continue;
      const o = this.present.filter(t => t !== s && !isPriest(t) && !this.chatOf(t.id) && this.canTalk(t) && this.hears(s, t, 4)); if (!o.length) continue; const t = pick(o), l = Object.values(SOCIAL).filter(d => verbal(d) && (d.auto ?? -1) >= 0 && !d.special && this.socialAllowed(s, t, d).ok && (!this.st.outing || d.group === 'Hit' || d.group === 'Beszélgetés')); if (l.length) this.say(s, t, pick(l), true); }
  }
  /** Önműködő lámpák: ha van ébren valaki a szobában, égnek; ha mindenki kiment, elalszanak. */
  private autoLights() {
    let ch = false; for (const o of Object.values(this.lot.objects)) { if (!o.state.auto || !OBJ[o.defId]?.light) continue; const c = center(o), r = this.roomAt(c.x, c.z), on = this.present.some(s => !s.asleep && this.roomAt(s.position.x, s.position.z) === r && (r > 0 || Math.hypot(s.position.x - c.x, s.position.z - c.z) < 6)); if (!!o.state.off === on) { o.state.off = !on; ch = true; } }
    if (ch) this.onLights();
  }
  onLights: () => void = () => {};
  private socialSpecial(s: Sim, t: Sim, sp: string) {
    if (sp === 'templom') this.onChurch(s, t);
    if (sp === 'par') { s.partnerId = t.id; t.partnerId = s.id; for (const x of [s, t]) R.addMoodlet(x, this.now, 'szerelem', 20, 48, 'Szerelmes'); this.note(`${s.firstName} és ${t.firstName} egy pár lett!`, 'csalad', s.id); }
    if (sp === 'szakitas') { s.partnerId = t.partnerId = null; for (const x of [s, t]) R.addMoodlet(x, this.now, 'szakitas', -18, 36, 'Szakítás után van'); this.note(`${s.firstName} és ${t.firstName} szakított.`, 'rossz', s.id); }
    if (sp === 'koltozz') { this.st.visitors = this.st.visitors.filter(v => v.simId !== t.id); this.house.memberIds.push(t.id); this.clearQueue(t); this.note(`${t.firstName} beköltözött!`, 'csalad', t.id); this.onChange(); }
    if (sp === 'gyerek') {
      const mum = s.appearance.baseBody === 'female' ? s : t, dad = mum === s ? t : s;
      if (Math.random() < 0.75) { mum.pregnancy = { daysLeft: this.st.settings.pregnancyDays, otherParentId: dad.id }; R.addMoodlet(mum, this.now, 'babavaras', 15, 48, 'Babát vár'); R.addMoodlet(dad, this.now, 'babavaras', 15, 48, 'Babát várnak'); this.note(`${mum.firstName} babát vár! ${this.st.settings.pregnancyDays} nap múlva érkezik.`, 'csalad', mum.id); }
      else this.note('Most nem jött össze a baba, próbáljátok újra később.', 'info', s.id);
    }
  }

  birth(mum: Sim) {
    const dad = this.st.sims[mum.pregnancy!.otherParentId] ?? mum; mum.pregnancy = null;
    if (this.house.memberIds.length >= MAX_FAMILY) return;
    const body = Math.random() < 0.5 ? 'female' : 'male', b = newSim(body, 'ujszulott', mum.lastName);
    b.appearance = inherit(mum.appearance, dad.appearance, body); b.parentIds = [...new Set([mum.id, dad.id])];
    this.addMember(b, mum); R.addMoodlet(mum, this.now, 'baba', 20, 48, 'Megszületett a gyermeke'); if (dad !== mum) R.addMoodlet(dad, this.now, 'baba', 20, 48, 'Megszületett a gyermeke');
    this.note(`Megszületett ${b.firstName}! Gratulálunk a családnak.`, 'csalad', b.id); this.onBaby(b);
  }
  addMember(b: Sim, near?: Sim) {
    this.st.sims[b.id] = b; if (!this.house.memberIds.includes(b.id)) this.house.memberIds.push(b.id); b.location = 'home';
    const p = near?.position ?? { x: this.gate()[0] + 0.5, z: this.gate()[1] + 0.5 }; const [x, z] = this.spot(Math.floor(p.x), Math.floor(p.z), b);
    b.position = { x: x + 0.5, z: z + 0.5, rotY: 0 };
    for (const m of this.members) if (m !== b) R.changeRel(this.st, m.id, b.id, R.rel(this.st, m.id, b.id).friendship ? 0 : b.parentIds.includes(m.id) ? 60 : 35);
    if (b.stage === 'ujszulott') this.placeBaby(b); this.onChange();
  }
  removeMember(id: string) {
    const s = this.st.sims[id]; this.house.memberIds = this.house.memberIds.filter(x => x !== id); this.clearQueue(s); s.seat = null; s.location = 'away'; this.onChange();
  }
  invite(id?: string): Sim | null {
    if (this.st.visitors.length >= 3) return null;
    if (this.st.outing) return null; const c = Object.values(this.st.sims).filter(s => !this.isMember(s) && !isPriest(s) && s.location === 'away' && s.stage !== 'ujszulott' && !this.st.memorial.some(m => m.name === `${s.lastName} ${s.firstName}`));
    const s = id ? this.st.sims[id] : c.length ? pick(c) : null; if (!s || this.isMember(s) || s.location !== 'away') return null;
    const [x, z] = this.spot(...this.gate()); s.location = 'home'; s.position = { x: x + 0.5, z: z + 0.5, rotY: Math.PI }; this.clearQueue(s); s.seat = null; s.needs.energia = 90;
    this.st.visitors.push({ simId: s.id, leaveAt: this.now + 300 });
    this.note(`${s.lastName} ${s.firstName} átjött látogatóba.`, 'info', s.id); this.onChange(); return s;
  }

  // ================= templomlátogatás =================
  /** Elindulnak a templomba. Akik nem mennek, otthon maradnak, és ellátják magukat. */
  goOut(churchId: string, ids: string[]): boolean {
    const def = CHURCH[churchId], who = ids.map(i => this.st.sims[i]).filter(s => s && s.location === 'home' && s.stage !== 'ujszulott'); if (!def || !who.length || this.st.outing) return false;
    for (const s of who) { const y = churchWear(s); if (y) { this.note(`${s.firstName} így nem léphet be a templomba: ${y}. A „Kinézet” lapon, a Templom ruháknál lehet átöltözni.`, 'rossz'); return false; } }
    for (const s of this.present) { this.leaveSeat(s); this.clearQueue(s); s.idle = 0; }
    for (const v of this.visitors) if (!who.includes(v)) v.location = 'away';
    this.st.visitors = this.st.visitors.filter(v => who.some(w => w.id === v.simId)).map(v => ({ ...v, leaveAt: 1e12 }));
    for (const m of this.members) if (m.location === 'home' && !who.includes(m)) m.location = 'away';
    this.st.lots[def.id] = def.make(); this.st.outing = { lotId: def.id, simIds: who.map(s => s.id) }; this.waiting.clear(); this.refreshLot();
    const put = (s: Sim, x: number, z: number) => { const [a, b] = this.spot(x, z, s); s.position = { x: a + 0.5, z: b + 0.5, rotY: Math.PI }; s.seat = null; s.path = []; s.location = 'home'; };
    for (const s of who) s.position = { x: -9, z: -9, rotY: 0 }; for (const s of who) put(s, 15 + (who.indexOf(s) % 2), 40 + (who.indexOf(s) >> 1));
    const pr = (this.st.sims['atya_' + def.id] ??= newPriest('atya_' + def.id, def.id === 'templom_ort')); put(pr, def.priest[0], def.priest[1] ); this.st.visitors.push({ simId: pr.id, leaveAt: 1e12 });
    const folk = Object.values(this.st.sims).filter(s => !this.isMember(s) && !isPriest(s) && s.location === 'away' && s.stage !== 'ujszulott' && !this.st.memorial.some(m => m.name === `${s.lastName} ${s.firstName}`)).sort(() => Math.random() - 0.5).slice(0, 5);
    folk.forEach((s, i) => { this.clearQueue(s); s.needs.energia = 90; put(s, 15 + (i % 2), 24 + i); this.st.visitors.push({ simId: s.id, leaveAt: 1e12 }); });
    for (const s of who) s.queue.push(this.mk('odamegy', true, { cell: this.spot(15 + (who.indexOf(s) % 2), 33 - (who.indexOf(s) >> 1), s) }));
    this.note(`Megérkeztetek: ${def.name}.`, 'csalad'); this.onTravel(); this.onChange(); return true;
  }
  goHome() {
    const o = this.st.outing; if (!o) return; const was = [...this.present]; for (const s of was) { this.clearQueue(s); s.seat = null; }
    for (const v of this.visitors) v.location = 'away'; this.st.visitors = []; this.st.outing = null; delete this.st.lots[o.lotId]; this.waiting.clear(); this.nav = new Nav(this.lot); this.rooms = findRooms(this.lot); this.findBaths();
    for (const m of this.members) if (m.location === 'away') { m.location = 'home'; this.unstick(m); }
    const back = was.filter(s => this.isMember(s)); for (const s of back) s.position = { x: -9, z: -9, rotY: 0 }; for (const s of back) { const [x, z] = this.spot(...this.gate(), s); s.position = { x: x + 0.5, z: z + 0.5, rotY: Math.PI }; }
    this.refreshLot(); this.note('Hazaértetek a templomból.', 'info'); this.onTravel(); this.onChange();
  }
  /** Az istentisztelet kezdetén a hívek a padokba ülnek. */
  private gather() {
    const pads = Object.values(this.lot.objects).filter(o => o.defId === 'templompad').sort((a, b) => a.z - b.z || a.x - b.x);
    for (const v of this.visitors) { if (isPriest(v) || v.queue[0]?.actionId === 'mise') continue; if (v.queue[0]?.targetSimId && this.isMember(this.st.sims[v.queue[0].targetSimId])) continue; const o = pads.find(p => this.taken(p.id, v).length < 2); if (!o) continue; this.clearQueue(v); v.queue.push(this.mk('mise', true, { targetObjectId: o.id })); }
  }
  /** Az atya teendői: ha van, aki részt venne az istentiszteleten, elkezdi. */
  private priestDay(s: Sim): boolean {
    const o = this.st.outing, def = o && CHURCH[o.lotId]; if (!def) return false; const t = Object.values(this.lot.objects).find(x => x.defId === def.at);
    const waits = this.members.some(p => p.location === 'home' && p.queue[0]?.actionId === 'mise' && p.queue[0].progress < 12), sunday = weekday(this.st.time.day) === 6 && this.st.time.minute < 720;
    if (t && (waits || sunday || Math.random() < 0.12) && this.now - (s.stats.last_liturgia ?? -999) > 8) { s.stats.last_liturgia = this.now; s.queue.push(this.mk('liturgia', true, { targetObjectId: t.id, cell: def.priest })); if (waits) this.note(`${def.service} kezdődik.`, 'info', s.id); this.gather(); return true; }
    return false;
  }

  /** Egy mozdulathoz oda kell állni a másikhoz; beszélni elég egy szobában lenni. */
  // ================= óránként, naponta =================
  private hourly(hour: number) {
    if (this.st.outing && hour === 22) { this.note('Késő van, hazaindultatok.', 'info'); this.goHome(); }
    const lot = this.lot; H.spoil(this); if (hour === 9) H.postman(this);
    for (const o of Object.values(this.homeLot.objects)) if (o.defId === 'agyas' && o.state.stage) {
      const g0 = o.state.growth ?? 0; o.state.water = Math.max(0, (o.state.water ?? 0) - 3.2);
      if (o.state.water > 0) o.state.growth = Math.min(100, g0 + 2.4);
      if (Math.floor(g0 / 25) !== Math.floor((o.state.growth ?? 0) / 25)) this.onChange();
      if (g0 < 100 && o.state.growth! >= 100) this.note('Beérett a termés az ágyásban!', 'jo');
    }
    for (const s of this.members) if (s.location === 'home' && s.stage !== 'ujszulott') {
      const room = this.roomAt(s.position.x, s.position.z);
      if (room > 0) {
        let b = 0; for (const o of Object.values(lot.objects)) { const c = center(o); if (this.roomAt(c.x, c.z) === room) b += OBJ[o.defId].beauty; }
        if (b >= 22) R.addMoodlet(s, this.now, 'szepszoba', 5, 2, 'Szép szobában van');
      } else if (hour >= 9 && hour <= 18) R.addMoodlet(s, this.now, 'levego', 3, 2, 'Jót tesz a friss levegő');
      if (this.house.dishes > 9) R.addMoodlet(s, this.now, 'koszosedeny', -5, 2, 'Halomban áll a mosatlan');
    }
    if (this.st.settings.visitors && hour === 16 && !this.st.visitors.length && Math.random() < 0.3 && this.members.some(m => m.location === 'home')) this.invite();
  }
  private midnight() {
    const st = this.st, aging = [...this.members]; // a ma éjjel született baba még nem öregszik
    H.overdue(this); if (weekday(st.time.day) === 0 && st.settings.bills && !H.mailbox(this)) { const b = R.weeklyBill(lotValue(this.homeLot)); st.money = Math.max(0, st.money - b); this.note(`Heti számlák: −${fmt(b)} krajcár.`, 'penz'); }
    for (const s of this.members) {
      if (s.pregnancy && --s.pregnancy.daysLeft <= 0) this.birth(s);
      if (s.stage === 'idos' && !s.career) { const p = R.earn(st, 45); void p; }
    }
    for (const s of aging) {
      const r = R.ageOneDay(s, st.settings);
      if (r === 'novekedes') this.birthday(s);
      if (r === 'bucsu') this.farewell(s);
    }
  }
  birthday(s: Sim) {
    this.leaveSeat(s); this.clearQueue(s); this.unstick(s); R.addMoodlet(s, this.now, 'szulinap', 15, 24, 'Születésnapja volt');
    this.note(`Boldog születésnapot! ${s.firstName} mostantól ${STAGE_INFO[s.stage].name.toLowerCase()}.`, 'csalad', s.id); this.onChange();
    for (const p of s.parentIds) if (this.st.sims[p]) this.aspirations(this.st.sims[p]);
  }
  private farewell(s: Sim) {
    const others = this.members.filter(m => m !== s); if (!others.some(R.canCare)) return;
    this.st.memorial.push({ name: `${s.lastName} ${s.firstName}`, day: this.st.time.day }); if (s.partnerId && this.st.sims[s.partnerId]) this.st.sims[s.partnerId].partnerId = null;
    this.removeMember(s.id); for (const o of others) R.addMoodlet(o, this.now, 'gyasz', -15, 48, `Hiányzik neki ${s.firstName}`);
    this.note(`${s.firstName} hosszú, szép élet után elbúcsúzott. Az emlékét a család őrzi.`, 'csalad');
  }

  aspirationProgress(s: Sim): number {
    switch (s.aspiration) {
      case 'mesterszakacs': return s.skills.fozes.level; case 'atleta': return s.skills.sport.level; case 'kodmester': return s.skills.programozas.level;
      case 'gazdagsag': return this.st.money; case 'karrier': return s.career?.level ?? 0; case 'muvesz': return s.stats.festmeny ?? 0; case 'zoldujj': return s.stats.termes ?? 0;
      case 'nagycsalad': return Object.values(this.st.sims).filter(x => x.parentIds.includes(s.id)).length;
      case 'baratsag': return Object.entries(this.st.relationships).filter(([k, r]) => k.split('|').includes(s.id) && r.friendship >= 60).length;
    } return 0;
  }
  aspirations(s: Sim) {
    if (s.aspirationDone || !this.isMember(s)) return; const a = ASPIRATIONS.find(x => x.id === s.aspiration); if (!a || this.aspirationProgress(s) < a.target) return;
    s.aspirationDone = true; const b = R.earn(this.st, a.reward); R.addMoodlet(s, this.now, 'eletcel', 25, 72, 'Elérte az életcélját'); this.note(`${s.firstName} elérte az életcélját: ${a.name}! Jutalom: ${fmt(b)} krajcár.`, 'jo', s.id);
  }

  // ================= szabad akarat =================
  /** Egy tárgy cselekvése elérhető-e ennek a karakternek. */
  available(s: Sim, a: ActionDef, o: PlacedObject): { ok: boolean; why?: string } {
    if (!a.stages.includes(s.stage)) return { ok: false, why: 'Ehhez más életkor kell' };
    if (a.minSkill && s.skills[a.skill!].level < a.minSkill) return { ok: false, why: `${SKILLS[a.skill!]} ${a.minSkill}. szint kell` };
    if (a.id === 'foetel' && !H.leftovers(this)) return { ok: false, why: 'Nincs maradék, főzni kell' };
    if ((a.id === 'szed' || a.id === 'elrak' || a.id === 'hivas') && o.state.bad) return { ok: false, why: 'Megromlott, ki kell dobni' };
    if (a.id === 'elrak' && !H.hasFridge(this)) return { ok: false, why: 'Nincs hűtő' };
    if (a.id === 'mosogatas' && this.house.dishes <= 0) return { ok: false, why: 'Minden edény tiszta' };
    if (a.id === 'ultetes' && o.state.stage) return { ok: false, why: 'Már van benne növény' };
    if (a.id === 'ontozes' && !o.state.stage) return { ok: false, why: 'Előbb ültetni kell' };
    if (a.id === 'betakaritas' && (o.state.growth ?? 0) < 100) return { ok: false, why: o.state.stage ? `Még nő (${Math.floor(o.state.growth ?? 0)}%)` : 'Nincs benne növény' };
    if (a.id === 'hazifeladat' && (!s.school || s.school.homework)) return { ok: false, why: 'Nincs házi feladat' };
    if (a.id === 'mise' && !this.st.outing) return { ok: false, why: 'Ehhez templomba kell menni' };
    if (a.id === 'alvas' && s.needs.energia > 92) return { ok: false, why: 'Most nem álmos' };
    return { ok: true };
  }
  private autonomy(s: Sim) {
    const member = this.isMember(s);
    if (member && (!this.st.settings.freeWill || !s.freeWill)) return;
    if ((s.stats.blockedUntil ?? 0) > this.now) return; if (isPriest(s) && this.priestDay(s)) return;
    const { minute } = this.st.time, night = minute >= 21.5 * 60 || minute < 6 * 60, sc: { v: number; q: QueuedAction }[] = [];
    const urgency = (n: NeedKey) => { const d = 100 - s.needs[n]; return Math.pow(d / 100, 2.2) * 2.4 * NEED_INFO[n].weight; };
    const minNeed = Math.min(...NEEDS.map(n => s.needs[n]));
    const near = Object.values(this.lot.objects);
    for (const o of isPriest(s) && this.st.outing ? [] : near) {
      const od: ObjDef = OBJ[o.defId];
      if (this.taken(o.id, s).length >= (od.id === 'etel' ? (o.state.portions ?? 1) : od.id === 'tarsasjatek' ? 4 : od.slots?.length ?? 1)) continue;
      const c = center(o), dist = Math.hypot(c.x - s.position.x, c.z - s.position.z), oroom = this.roomAt(c.x, c.z), busy = this.bath.has(oroom) && !!this.bathUser(oroom, s);
      for (const id of od.actions) {
        const a = ACTION[id]; if (a.auto === undefined && id !== 'mosogatas') continue;
        if (!member && ['alvas', 'szundi', 'zuhanyzas', 'furdes', 'fozes', 'ultetes', 'betakaritas', 'grillezes', 'hazifeladat'].includes(id)) continue;
        if (!this.available(s, a, o).ok) continue;
        if (a.cost && this.st.money < a.cost && id !== 'nasi') continue;
        let v = a.auto ?? -4; const g = { ...a.gains }, hours = a.dur / 60;
        for (const n of NEEDS) { const amt = (a.advert?.[n] ?? 0) + (g[n] ?? 0) * hours; if (amt > 0) v += Math.min(amt, 100 - s.needs[n]) * urgency(n); else v += amt * 0.06; }
        if (id === 'alvas') { if (night) v += s.needs.energia < 82 ? 38 : 0; else if (s.needs.energia > 28) continue; }
        else if (night && s.needs.energia < 60 && minNeed > 20) v -= 25;
        if (id === 'mosogatas') { if (this.house.dishes < 5) continue; v += this.house.dishes * 0.9 + 4; }
        if (id === 'ontozes') { if ((o.state.water ?? 0) > 45) continue; v += 12; }
        if (id === 'betakaritas') v += 18;
        if (id === 'ultetes') { if (!s.traits.includes('termeszet') && s.favorites.hobby !== 'kerteszkedes') continue; v += 6; }
        if (id === 'hazifeladat') v += minNeed > 25 ? 22 : 0;
        if (id === 'fozes' || id === 'grillezes') { if (H.dishes(this).some(d => !d.state.bad)) continue; const n = this.members.length; v += H.leftovers(this) >= n ? -20 : n > 1 ? 6 : 0; }
        if (id === 'foetel' && H.dishes(this).some(d => !d.state.bad)) v -= 12;
        if (id === 'szed') { if (s.needs.ehseg > 72) continue; v += 12; }
        if (id === 'elrak') { if (!member || this.now - (o.state.born ?? 0) < 110 || this.present.some(p => p.queue.some(x => x.actionId === 'szed'))) continue; v += 24; }
        if (id === 'kidob') { if (!member || !o.state.bad) continue; v += 28; }
        if (id === 'posta') { if (!member || !H.waitingMail(this).length) continue; v += 14; }
        if (TOGETHER.has(id) && this.present.some(p => p !== s && p.queue[0]?.phase === 'do' && p.queue[0].actionId === id && p.queue[0].targetObjectId === o.id)) v += 6;
        if (id === 'wc' && s.needs.mosdo > 65) continue;
        if (a.skill && a.skill === s.favorites.hobby) v += 9;
        for (const t of s.traits) if (TRAIT[t]?.likes?.includes(id)) v += 7;
        if ((od.outdoor || this.roomAt(c.x, c.z) === 0) && night) v -= 14;
        if (s.stats['last_' + id] && this.now - s.stats['last_' + id] < 240 && !['wc', 'nasi', 'foetel', 'szed', 'elrak', 'kidob', 'posta', 'alvas'].includes(id)) v -= 9;
        if (busy) { if (s.needs.mosdo > 25 || id !== 'wc') continue; v -= 8; }
        if (this.st.outing && od.cat === 'Hit') v += id === 'mise' && this.present.some(p => p.queue[0]?.actionId === 'liturgia') ? 24 : 11;
        v -= dist * 0.35; v += Math.random() * 5;
        sc.push({ v, q: this.mk(id, true, { targetObjectId: o.id }) });
      }
    }
    const asleepHour = night && s.needs.energia < 75;
    for (const t of this.present) if (t !== s) {
      const dist = Math.hypot(t.position.x - s.position.x, t.position.z - s.position.z);
      if (t.stage === 'ujszulott') {
        if (!R.canCare(s) || !member) continue;
        if (this.present.some(x => x !== s && x.queue.some(q => q.targetSimId === t.id))) continue;
        const cry = (id: string, need: NeedKey) => { if (t.needs[need] < 45) sc.push({ v: 26 + (50 - t.needs[need]) * 1.1 - dist * 0.3, q: this.mk(id, true, { targetSimId: t.id }) }); };
        cry('etetes', 'ehseg'); cry('pelenkazas', 'mosdo'); if (!t.asleep) { cry('ringatas', 'tarsasag'); cry('jatek_babaval', 'szorakozas'); } continue;
      }
      if (this.isBath(t.position.x, t.position.z) || t.asleep || asleepHour || t.queue[0]?.actionId === 'zuhanyzas' || t.queue[0]?.actionId === 'wc' || t.queue[0]?.actionId === 'furdes') continue;
      for (const d of Object.values(SOCIAL)) {
        const romantic = s.partnerId === t.id && ['flort', 'csok', 't_puszi', 't_szeretlek', 't_kezfogas', 'bok'].includes(d.id) && !this.st.outing;
        if (d.auto === undefined && !romantic) continue; if (!this.socialAllowed(s, t, d).ok) continue;
        let v = (d.auto ?? 0) + Math.min(d.social, 100 - s.needs.tarsasag) * urgency('tarsasag') + (d.fun ? Math.min(d.fun, 100 - s.needs.szorakozas) * urgency('szorakozas') : 0) - dist * 0.35 + Math.random() * 6;
        if (!member) v += 6; if (d.likes?.some(l => s.traits.includes(l) || s.favorites.hobby === l)) v += 4; for (const tr of s.traits) if (TRAIT[tr]?.likes?.includes(d.id)) v += 4; if (s.stats['last_' + d.id] && this.now - s.stats['last_' + d.id] < 300) v -= 7; if (this.st.outing) v += d.group === 'Hit' ? 4 : d.group === 'Vicces' || d.group === 'Vitás' ? -30 : -7;
        sc.push({ v, q: this.mk(d.id, true, { targetSimId: t.id }) });
      }
    }
    sc.sort((a, b) => b.v - a.v);
    // a legjobbak közül az első elérhetőt választja
    for (const c of sc.slice(0, 6)) {
      if (c.v < 3) break;
      const from = s.seat ? s.seat.from : ([Math.floor(s.position.x), Math.floor(s.position.z)] as Cell), g = this.goals(s, c.q);
      if (g.some(x => x[0] === from[0] && x[1] === from[1]) || this.nav.path(this.nav.free(...from) ? from : this.nav.nearestFree(...from), g)) { s.stats['last_' + c.q.actionId] = this.now; s.queue.push(c.q); return; }
    }
    if (Math.random() < 0.25 && !s.seat) { const x = Math.floor(s.position.x) + Math.floor(Math.random() * 7) - 3, z = Math.floor(s.position.z) + Math.floor(Math.random() * 7) - 3; if (this.nav.free(x, z) && !this.held(x, z, s) && !this.isBath(x + 0.5, z + 0.5)) s.queue.push(this.mk('odamegy', true, { cell: [x, z] })); }
  }

  // ---- munka ----
  setCareer(s: Sim, id: string | null) {
    s.career = id ? { careerId: id, level: 1, performance: 25, workFromHome: false } : null;
    // jó tanulók magasabbról indulnak
    if (id && s.stage === 'ifjuFelnott' && (s.stats.jegy ?? 0) >= 4 && s.career) s.career.level = 2;
    s.stats.lastDuty = this.st.time.day * 10 + 1; // aznap már nem kell bemennie
  }
  describe(s: Sim): string {
    if (s.location === 'work') return s.career ? `Dolgozik (${clock(CAREER[s.career.careerId].end * 60 % 1440)}-ig)` : 'Dolgozik';
    if (s.location === 'school') return `${s.stage === 'ovodas' ? 'Óvodában' : 'Iskolában'} van`;
    if (s.location === 'away') return this.isMember(s) ? 'Otthon maradt' : 'Nincs itt';
    if (s.stage === 'ujszulott') return s.asleep ? 'Békésen alszik' : Math.min(s.needs.ehseg, s.needs.mosdo, s.needs.tarsasag) < 35 ? 'Sír, szüksége van valakire' : 'Nézelődik';
    const q = s.queue[0]; if (!q) { const p = this.partner(s.id); return p ? `Beszélget (${p.firstName})` : 'Ráér'; } if (this.waiting.has(s.id)) return 'A mosdóra vár';
    const a = ACTION[q.actionId] ?? SOCIAL[q.actionId], t = q.targetSimId ? ` (${this.st.sims[q.targetSimId].firstName})` : '';
    if (q.recipe && RECIPE[q.recipe] && q.phase === 'do' && ['fozes', 'grillezes', 'eves', 'melegit'].includes(q.actionId)) return `${a.verb}: ${RECIPE[q.recipe].name.toLowerCase()}`; return q.phase === 'walk' && !['odamegy', 'munkaba', 'iskolaba', 'hazamegy'].includes(q.actionId) ? `Odamegy: ${a.label.toLowerCase()}${t}` : a.verb + (q.actionId === 'varakozik' ? '' : t);
  }
  get anyAsleep() { return this.members.some(m => m.location === 'home' && m.stage !== 'ujszulott' && m.asleep); }
  get allAsleep() { const h = this.members.filter(m => m.location === 'home' && m.stage !== 'ujszulott'); return h.length > 0 && h.every(m => m.asleep) && this.members.every(m => m.location === 'home'); }
  /** Családtagok, akik cellát foglalnak: építésnél hasznos. */
  occupied(o: { defId: string; x: number; z: number; rot: number }) { const cs = cells(o); return this.present.some(s => !s.seat && cs.some(c => c[0] === Math.floor(s.position.x) && c[1] === Math.floor(s.position.z))); }
}
