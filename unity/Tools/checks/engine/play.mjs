// Runs the original engine and writes down everything that happens, so the C# engine can replay and compare it.
import { clone } from './lib.mjs';

const truthy = v => (v && typeof v === 'object' ? Object.values(v).some(truthy) : !!v);
export class Run {
  /** trace: [from, to] = write the whole state after every single step in this range. */
  constructor(M, name, seed, st, o = {}) {
    this.M = M; this.name = name; this.every = o.every ?? 30; this.trace = o.trace; this.line = []; this.events = []; this.n = 0; this.did = {}; this.cb = { change: 0, lights: 0, travel: 0, mail: 0, baby: 0, church: 0 };
    this.start = JSON.stringify(st); this.seed = seed; this.uid0 = M.uids(); M.seed(seed); this.P = M.util.rng(seed * 31 + 7); this.open(JSON.parse(this.start)); this.next = this.e.now + this.every; this.day = this.e.st.time.day; this.check(true);
  }
  open(st) { const e = this.e = new this.M.engine.Engine(st), c = this.cb; e.onEvent = v => this.events.push([this.n, v.text, v.kind, v.simId ?? null]); e.onBaby = () => c.baby++; e.onChange = () => c.change++; e.onLights = () => c.lights++; e.onTravel = () => c.travel++; e.onMail = () => c.mail++; e.onChurch = () => c.church++; }
  get st() { return this.e.st; } get members() { return this.e.members; } get lot() { return this.e.lot; }
  int(n) { return Math.floor(this.P() * n); } any(l) { return l[this.int(l.length)]; }
  // ---- time ----
  step(dt) {
    const c0 = this.M.calls(); this.e.step(dt); this.n++; for (const s of this.e.present) { const q = s.queue[0]; if (q?.phase === 'do') this.did[q.actionId] = 1; } for (const x of this.e.chats) this.did[x.id] = 1; const c = this.M.calls() - c0, l = this.line[this.line.length - 1];
    if (l && l[0] === 's' && l[1] === dt) l[2].push(c); else this.line.push(['s', dt, [c]]);
    const t = this.trace; if (t && this.n >= t[0] && this.n <= t[1]) { this.check(false, true); return; }
    if (this.st.time.day !== this.day) { this.day = this.st.time.day; this.check(true); this.next = this.e.now + this.every; } else if (this.e.now >= this.next) { this.check(false); this.next = this.e.now + this.every; }
  }
  min(m, dt = 0.25) { const end = this.e.now + m - 1e-9; while (this.e.now < end) this.step(dt); }
  /** Until these people have nothing to do and nobody talks. */
  idle(ids, max, dt = 0.25) { const end = this.e.now + max; do this.step(dt); while (this.e.now < end && (this.e.chats.length || ids.some(i => this.st.sims[i].queue.length))); }
  // ---- snapshot ----
  check(full, note) {
    const e = this.e, st = e.st, sims = {}, s0 = s => { const c = clone(s); if (!full) delete c.appearance; c.queue.forEach((q, i) => (q.fineSet = s.queue[i].fine !== undefined)); return c; };
    for (const s of Object.values(st.sims)) if (full || e.isMember(s) || s.location !== 'away') sims[s.id] = s0(s);
    const lots = {}; for (const [k, l] of Object.entries(st.lots)) { const ob = {}; for (const o of Object.values(l.objects)) if (truthy(o.state)) ob[o.id] = clone(o.state); lots[k] = { order: Object.keys(l.objects).join(' '), state: ob, levels: l.levels ?? 0 }; if (full) { lots[k].objects = clone(l.objects); lots[k].walls = Object.keys(l.walls).length; } }
    const doing = {}; for (const s of Object.values(st.sims)) if (sims[s.id]) doing[s.id] = e.describe(s);
    this.line.push(['c', { time: { minute: st.time.minute, day: st.time.day }, money: st.money, nextId: st.nextId, calls: this.M.calls(), order: Object.keys(st.sims).join(' '), house: clone(e.house), sims, rel: clone(st.relationships), visitors: clone(st.visitors), memorial: clone(st.memorial), mail: clone(st.mail ?? []), outing: clone(st.outing ?? null), lots, chats: clone(e.chats), say: clone(e.speech()), doing, cb: { ...this.cb }, asleep: [e.anyAsleep, e.allAsleep], ...(full ? { settings: clone(st.settings) } : {}) }]);
  }
  // ---- the player ----
  op(o) { this.line.push(['o', o]); const r = this.act(o); o.r = r === undefined ? null : clone(r); return r; }
  act(o) {
    const { M, e, st } = this, L = M.lot, s = o.s ? st.sims[o.s] : null, l = e.lot;
    switch (o.op) {
      case 'cmd': return e.command(s, o.a, o.t ? clone(o.t) : undefined);
      case 'cancel': return e.cancel(s, o.q);
      case 'clear': return e.clearQueue(s);
      case 'goOut': return e.goOut(o.c, o.ids);
      case 'goHome': return e.goHome();
      case 'invite': return e.invite(o.id ?? undefined)?.id ?? null;
      case 'speed': st.time.speed = o.v; return;
      case 'career': return e.setCareer(s, o.c);
      case 'grow': M.rules.growUp(s); return e.birthday(s);
      case 'birth': return e.birth(s);
      case 'add': return e.addMember(clone(o.sim), s ?? undefined);
      case 'remove': return e.removeMember(o.s);
      case 'pay': { const m = (st.mail ?? []).find(x => x.id === o.id); return M.home.payBill(e, m); }
      case 'gift': { const m = (st.mail ?? []).find(x => x.id === o.id); return M.home.takeGift(e, m); }
      case 'set': { let x = st; for (const k of o.path.slice(0, -1)) x = x[k]; x[o.path[o.path.length - 1]] = clone(o.v); if (o.path[0] === 'time') this.next = Math.min(this.next, e.now + this.every); return; }
      case 'refresh': return e.refreshLot();
      case 'put': l.objects[o.o.id] = clone(o.o); return e.refreshLot();
      case 'take': delete l.objects[o.id]; return e.refreshLot();
      case 'move': Object.assign(l.objects[o.id], { x: o.x, z: o.z, rot: o.rot }); return e.refreshLot();
      case 'wall': if (o.w) l.walls[o.k] = clone(o.w); else delete l.walls[o.k]; return e.refreshLot();
      case 'storey': { M.storey.addStorey(l, !!o.empty); let ok = false; if (!o.empty) { const f = M.storey.stairSpot(l, L.levels(l) - 2); if (f) { l.objects[o.id] = { id: o.id, defId: 'lepcso', ...f, colors: [...M.objects.OBJ.lepcso.colors], state: {} }; ok = true; } } e.refreshLot(); return ok; }
      case 'drop': { const g = M.storey.dropStorey(l); for (const i of g) delete l.objects[i]; e.refreshLot(); return g; }
      case 'skip': e.skipping = o.v; return;
      case 'code': { const c = M.save.toCode(st); this.open(M.save.fromCode(c)); return; }
      case 'ask': return this.ask();
    }
    throw new Error(o.op);
  }
  /** Everything the menus ask from the engine, for everyone and everything here. */
  ask() {
    const { M, e } = this, av = [], so = [], sp = [], all = Object.values(e.lot.objects), W = r => (r.ok ? '' : r.why ?? '?');
    for (const s of e.present) { if (s.stage === 'ujszulott') continue; const seen = new Set(); for (const o of all) { sp.push(e.spare(o, s) === o.id ? '' : e.spare(o, s), e.freeSlot(o, s), e.freeSlot(o, s, true)); for (const a of M.objects.OBJ[o.defId].actions) { const k = a + o.defId; if (!truthy(o.state)) { if (seen.has(k)) continue; seen.add(k); } av.push(s.id + ' ' + a + ' ' + o.id + ' ' + W(e.available(s, M.actions.ACTION[a], o))); } } }
    for (const a of e.present) for (const b of e.present) if (a !== b) so.push(a.id + ' ' + b.id + ' ' + Object.values(M.actions.SOCIAL).map(d => W(e.socialAllowed(a, b, d))).join(','));
    return { av, so, sp: sp.join(','), prog: Object.values(this.st.sims).map(s => e.aspirationProgress(s)), occ: all.map(o => +e.occupied(o)).join(''), bath: e.present.map(s => e.isBath(s.position.x, s.position.z)), slots: all.map(o => [e.slotPos(o.id, 0), e.slotPos(o.id, 1), e.slotPos(o.id, 0, true)]) };
  }
  cmd(s, a, t) { return this.op({ op: 'cmd', s: s.id ?? s, a, ...(t ? { t } : {}) }); }
  set(path, v) { return this.op({ op: 'set', path, v }); }
  needs(s, v) { for (const n of ['ehseg', 'energia', 'higienia', 'mosdo', 'szorakozas', 'tarsasag']) this.set(['sims', s.id, 'needs', n], typeof v === 'number' ? v : v[n] ?? 70); }
  /** A restless player: gives random orders, possible and impossible ones. */
  monkey(o = {}) {
    const { M, e, st } = this, x = this.P(), O = M.objects.OBJ, who = e.members.filter(m => m.location === 'home' && m.stage !== 'ujszulott'); if (!who.length) return; const s = this.any(who), all = Object.values(e.lot.objects), here = e.present;
    if (x < 0.42 && all.length) { const ob = this.any(all), a = this.any(O[ob.defId].actions); if (!a) return; if (this.P() < 0.8 && !e.available(s, M.actions.ACTION[a], ob).ok) return; const t = { targetObjectId: ob.id }; if (['fozes', 'grillezes'].includes(a) && this.P() < 0.8) Object.assign(t, this.dish(s, a)); if (a === 'foetel' && this.P() < 0.5) t.recipe = this.any(e.house.fridge ?? [{ food: 'gulyas' }])?.food; this.cmd(s, a, t); }
    else if (x < 0.7) { const b = this.any(here); if (b === s) return; const l = Object.values(M.actions.SOCIAL).filter(d => this.P() < 0.05 || e.socialAllowed(s, b, d).ok); if (l.length) this.cmd(s, this.any(l).id, { targetSimId: b.id }); }
    else if (x < 0.78) { if (s.queue.length) this.op({ op: 'cancel', s: s.id, q: this.any(s.queue).id }); }
    else if (x < 0.86) { const l = e.lot, c = [this.int(l.size.w), this.int(M.lot.rows(l))]; if (e.nav.free(...c)) this.cmd(s, 'odamegy', { cell: c }); }
    else if (x < 0.89) this.set(['sims', s.id, 'needs', this.any(['ehseg', 'energia', 'higienia', 'mosdo', 'szorakozas', 'tarsasag'])], this.int(100) + 0.5);
    else if (x < 0.91) this.op({ op: 'invite' });
    else if (x < 0.95 && !st.outing && this.P() < (o.build ?? 1)) this.build();
    else if (x < 0.97) this.op({ op: 'ask' });
    else if (x < 0.985) { const m = this.any(st.mail ?? []); if (m) this.op({ op: m.kind === 'szamla' ? 'pay' : 'gift', id: m.id }); }
    else this.op({ op: 'clear', s: s.id });
  }
  dish(s, a) { const { M, e } = this, l = M.recipes.recipesFor(a).filter(r => r.lvl <= s.skills.fozes.level || this.P() < 0.1); return { recipe: this.any(l).id, portions: M.recipes.portionsOf(this.any(['egy', 'csalad', 'csalad', 'buli']), e.members.length) }; }
  build() {
    const { M, e } = this, L = M.lot, O = M.objects, l = e.lot, all = Object.values(l.objects), x = this.P();
    if (x < 0.5) { const id = this.any(O.OBJECTS).id, d = O.OBJ[id], z = this.int(L.rows(l)), k = 'uj' + this.n + '_' + this.int(1000); const f = d.small ? L.topSpot(l, id, all) : L.freeSpot(l, id, this.int(l.size.w), z, 4); if (f) this.op({ op: 'put', o: { id: k, defId: id, colors: [...d.colors], state: d.light && this.P() < 0.7 ? { auto: true } : {}, ...f } }); }
    else if (x < 0.75 && all.length > 10) { const o = this.any(all); if (!all.some(q => q.on === o.id) && !O.OBJ[o.defId].stairs) this.op({ op: 'take', id: o.id }); }
    else { const o = this.any(all); if (o.on || all.some(q => q.on === o.id)) return; const p = L.settle(l, { ...o, x: o.x + (this.P() - 0.5) * 3, z: o.z + (this.P() - 0.5) * 3 }, o.id), rot = this.P() < 0.7 ? o.rot : this.int(4); if (L.canPlace(l, o.defId, p.x, p.z, rot, o.id).ok) this.op({ op: 'move', id: o.id, ...p, rot }); }
  }
  /** Lets time pass with a restless player at work. */
  live(m, dt = 0.25, gap = 12, o = {}) { const end = this.e.now + m; while (this.e.now < end - 1e-9) { if (gap && this.P() < dt / gap) this.monkey(o); this.step(typeof dt === 'function' ? dt() : dt); } }
  done() { this.check(true); return { name: this.name, seed: this.seed, uid0: this.uid0, start: this.start, line: this.line, events: this.events, steps: this.n, did: Object.keys(this.did).join(' ') }; }
}
