import * as THREE from 'three';
import type { GameState, Lot, PlacedObject, Roof, Sim, TileSurface, Wall } from './core/types';
import { absMinute } from './core/time';
import { uid } from './core/util';
import * as saves from './core/save';
import { OBJ } from './data/objects';
import { furniture } from './render/furniture';
import { LotView, type WallMode } from './render/lotview';
import { SimView } from './render/simview';
import { Stage } from './render/stage';
import { useRenderer } from './render/thumbs';
import { Studio } from './render/studio';
import { Engine } from './sim/engine';
import { DOOR, WINDOW } from './data/openings';
import { sellPrice } from './sim/rules';
import { beep, soundOn } from './ui/dom';
import { canPlace, center, crossesWall, dims, doorFree, DOOR_COST, findRooms, FLOOR_COST, freeSpot, hungOn, idx, inLot, levelOf, levels, LEVEL_H, lift, lotValue, MAX_LEVELS, OUTER_WALL, PAINT_COST, parseWall, rectOf, settle, sizeOf, stride, toLocal, topSpot, topsOf, toWorld, WALL_COST, WALL_H, wallBusy, wallKey, WINDOW_COST } from './world/lot';
import { blocksWay } from './world/nav';
import { addStorey, dropStorey, stairSpot, storeyPlan } from './world/storey';
import { roofOf } from './render/roof';
import { TOPS } from './data/surfaces';

export type Mode = 'elet' | 'epites' | 'vasarlas' | 'csalad' | 'beallitas';
export type BuildTool = 'fal' | 'szoba' | 'ajto' | 'ablak' | 'bontas' | 'padlo' | 'falfestes' | 'pipetta' | 'teto' | 'szint' | null;
/** Amit a pipetta talált: egy színt, és hogy miről vette. */
export interface Sample { color: string; all: string[]; from: 'fal' | 'padlo' | 'ajto' | 'ablak' | 'butor'; pattern?: string; variant?: string; objectId?: string }
export interface Side { k: string; s: 'A' | 'B' }
interface Ghost { defId: string; x: number; z: number; rot: number; colors: string[]; moving: string | null; on?: string; y?: number; ok: boolean; why?: string; g: THREE.Group; prev?: { x: number; z: number; rot: number } }
/** Húzás fajtái: kamera mozgatása/forgatása, rajzolás, lerakandó bútor húzása, meglévő bútor felvétele és áttolása. */
type Gest = 'mozgat' | 'forgat' | 'rajzol' | 'butor' | 'felvesz' | 'atrak' | 'forma';
interface Snap { tiles: Lot['tiles']; walls: Lot['walls']; objects: Lot['objects']; money: number; levels?: number; roof?: Lot['roof'] }

/** Játékperc másodpercenként: szünet, normál, gyors, nagyon gyors. */
export const RATE = [0, 1, 4, 12];
export class Game {
  stage: Stage; studio: Studio; inStudio = false; engine: Engine | null = null; lotView: LotView | null = null; sims: SimView | null = null; slot = ''; mode: Mode = 'elet'; selected: string | null = null; following = false; paused = false;
  tool: BuildTool = null; brush = { floor: { pattern: 'parketta', color: '#c99f70' } as TileSurface, wall: { pattern: 'sima', color: '#f3e6d2' }, room: true, ajto: { variant: 'fa', color: DOOR.fa.color, color2: DOOR.fa.color2 }, ablak: { variant: 'alap', color: WINDOW.alap.color, color2: WINDOW.alap.color2 } }; /** Pipettával kimásolt színek, a legújabb elöl. */ clip: string[] = []; /** Ha van, a következő koppintás színt vesz fel. */ sampler: ((s: Sample) => void) | null = null; ghost: Ghost | null = null; boost = false; /** Kijelölt bútor: megfogva rögtön húzható. */ picked: string | null = null; /** Képernyőgombokkal adott kameramozgás. */ cam = { x: 0, y: 0, rot: 0, tilt: 0, zoom: 0 }; private edge: { x: number; y: number; draw: boolean } | null = null;
  undoS: Snap[] = []; redoS: Snap[] = []; private overlay = new THREE.Group(); private drag: { x: number; z: number } | null = null; private last = performance.now(); private hud = 0; private saveT = 0; private keys = new Set<string>(); wallMode: WallMode = 'kivagott';
  // eseménykezelők a felület felé
  onHud = () => {}; onTapSim = (_: Sim, _heart: boolean) => {}; onFrame = () => {}; onTapObject = (_o: PlacedObject, _x: number, _y: number) => {}; onTapGround = (_x: number, _z: number, _px: number, _py: number) => {}; onChange = () => {}; onGhost = () => {}; onMsg = (_: string) => {}; onEvent = (_: { text: string; kind: string; simId?: string }) => {}; onKey = (_: string) => {};
  constructor(canvas: HTMLCanvasElement) { this.stage = new Stage(canvas); useRenderer(this.stage.renderer); this.studio = new Studio(this.stage); this.stage.scene.add(this.overlay); this.input(canvas); addEventListener('resize', () => this.stage.resize()); new ResizeObserver(() => this.stage.resize()).observe(canvas); requestAnimationFrame(this.loop); const s = () => { if (document.hidden) void this.save(); }; document.addEventListener('visibilitychange', s); addEventListener('pagehide', () => void this.save()); }
  get st(): GameState { return this.engine!.st; } get lot(): Lot { return this.engine!.lot; }

  load(st: GameState, slot: string) {
    this.unload(); this.eye = this.arriving = false; this.stage.setEye(null); this.slot = slot; this.engine = new Engine(st); this.applySettings(); this.stage.frame(this.lot.size.w, this.lot.size.d); this.lotView = new LotView(this.stage, this.lot); this.sims = new SimView(this.stage, this.engine); this.level = 0; this.outside = false; this.lotView.setWallMode(this.wallMode); this.sims.smallTex = st.settings.quality === 'alacsony'; this.applyGrass();
    this.engine.onTravel = () => this.travel(); this.engine.onEvent = e => this.onEvent(e); this.engine.onLights = () => this.lotView?.syncObjects(); this.engine.onMail = () => this.onMail(); this.engine.onChange = () => { this.lotView?.syncObjects(); this.onChange(); }; this.select(this.engine.members.find(m => m.stage !== 'ujszulott')?.id ?? null); this.undoS = []; this.redoS = []; this.mode = 'elet'; this.inStudio = false; this.saveT = 0; this.stage.setTime(st.time.minute / 60); if (this.lotView.church) this.setEye();
  }
  /** Másik helyszín (templom vagy otthon): új telek kerül a képre. */
  private travel() { this.cancelGhost(); if (this.eye) { this.eye = false; this.stage.setEye(null); } this.level = 0; this.outside = false; if (this.sims) { this.sims.view = 0; this.sims.outside = false; } this.lotView?.dispose(); this.lotView = new LotView(this.stage, this.lot); this.lotView.setWallMode(this.wallMode); this.lotView.density = -1; this.applyGrass(); this.undoS = []; this.redoS = []; this.stage.frame(this.lot.size.w, this.lot.size.d); this.boost = false; this.arriving = false; if (this.lotView.church) { this.setLevel(0, true, false); this.stage.facade(); this.arriving = true; } else this.onLevel(); const s = this.selected && this.st.sims[this.selected]; if (!s || s.location !== 'home') this.select(this.engine!.present.find(m => this.engine!.isMember(m))?.id ?? this.selected); void this.save(); }
  unload() { this.cancelGhost(); this.lotView?.dispose(); this.sims?.dispose(); this.engine = null; this.lotView = null; this.sims = null; this.overlay.clear(); }
  applySettings() { const s = this.st.settings; this.stage.setQuality(s.quality); soundOn.v = s.sound; document.documentElement.style.setProperty('--ts', String(s.textScale)); this.applyGrass(); }
  private applyGrass() { const d = { alacsony: 0.25, kozepes: 1, magas: 2 }[this.st.settings.quality]; if (this.lotView && this.lotView.density !== d) { this.lotView.density = d; this.lotView.refreshGrass(); } }
  async save() { if (!this.engine || !this.slot) return false; this.saveT = 0; return saves.save(this.slot, this.st); }
  select(id: string | null) { this.selected = id; if (this.sims) this.sims.selected = id; this.onHud(); }
  setMode(m: Mode) { this.mode = m; if (m === 'vasarlas' && this.outside) this.setLevel(this.level, false); this.picked = null; this.setTool(null); this.cancelGhost(); this.drag = null; this.lotView?.setShowCeiling(m === 'vasarlas'); void this.save(); }
  setTool(t: BuildTool) { this.tool = t; if (t === 'teto') this.setLevel(this.levels - 1, true); else if (t && this.outside) this.setLevel(this.level, false); this.sampler = null; if (t === 'pipetta') this.sampler = s => { const b = this.brush; if (s.from === 'padlo') { b.floor = { pattern: s.pattern!, color: s.color }; this.setTool('padlo'); } else if (s.from === 'ajto' || s.from === 'ablak') { b[s.from] = { variant: s.variant!, color: s.all[0], color2: s.all[1] }; this.setTool(s.from); } else { b.wall = { pattern: s.pattern ?? b.wall.pattern, color: s.color }; this.setTool('falfestes'); } this.onMsg(s.from === 'butor' ? 'Szín kimásolva: most falra festheted, vagy a Padlónál, Ajtónál is ott van a színek elején.' : 'Kimásolva! Koppints oda, ahová ugyanilyet szeretnél. Előtte még módosíthatod.'); this.onChange(); }; this.picked = null; this.overlay.clear(); this.drag = null; }
  setWalls(m: WallMode) { this.wallMode = m; this.lotView?.setWallMode(m); }
  onMail: () => void = () => {};
  /** Melyik szintet nézzük és építjük. */
  level = 0;
  /** A képernyő pontja a nézett szint padlóján (vagy y magasságban fölötte), a terv szerinti helyen. */
  gnd(px: number, py: number, y = 0) { const g = this.stage.ground(px, py, y + this.level * LEVEL_H); return g && { x: g.x, z: g.z + this.level * stride(this.lot) }; }
  /** Kívülről, tetővel együtt látszik-e az egész ház. */
  outside = false;
  get levels() { return this.engine ? levels(this.lot) : 1; }
  /** Melyik szintet mutassuk; kívülről az egész ház látszik. */
  setLevel(n: number, outside = false, move = true) { const eye = this.eye; if (eye) { this.eye = false; this.stage.setEye(null); this.lotView!.eye = false; this.level = -1; } n = Math.max(0, Math.min(this.levels - 1, n)); if (n === this.level && outside === this.outside && this.lotView?.view === n && this.lotView.outside === outside) return; const was = this.outside; this.level = n; this.outside = outside; if (this.ghost && !this.ghost.moving) this.cancelGhost(); this.overlay.clear(); this.drag = null; this.lotView?.setView(n, outside); if (this.sims) { this.sims.view = n; this.sims.outside = outside; } if (outside && this.inChurch) { if (move) this.stage.facade(); } else if (outside) { if (move && !was) this.stage.wide((this.levels - 1) * LEVEL_H); } else if (move) { if (was || eye) this.stage.frame(this.lot.size.w, this.lot.size.d); this.stage.toLevel(n * LEVEL_H); } this.onLevel(); }
  /** Templomban: szemmagasságból, a boltozattal együtt. */
  eye = false; private arriving = false;
  get inChurch() { return !!this.lotView?.church; }
  setEye() {
    if (!this.lotView?.church || this.eye) return; this.eye = true; this.outside = false; this.level = 0; const orth = this.lot.id === 'templom_ort', s = this.selected && this.st.sims[this.selected]; void s; this.stage.setEye({ x0: 8.7, x1: 23.3, z0: orth ? 13 : 8.8, z1: 35.2, posts: [[11, 14], [21, 14], [11, 24], [21, 24]] }, 16, 31.5, 0, -0.1);
    this.lotView.setView(0, false, true); if (this.sims) { this.sims.view = 0; this.sims.outside = false; } this.onLevel();
  }
  onLevel: () => void = () => {};
  /** Odaáll a kamera valakihez, a saját szintjén. */
  lookAt(s: Sim) { if (s.location !== 'home') return; const q = lift(this.lot, s.position.z); if (!this.outside) this.setLevel(q.n, false, false); this.stage.focus(s.position.x, 0.9 + q.y, q.z); }
  addLevel(empty: boolean) {
    if (this.levels >= MAX_LEVELS) { this.onMsg('Ennél magasabb ház már nem lehet.'); return; } const p = empty ? null : storeyPlan(this.lot); if (p && !p.tiles.length) { this.onMsg('Előbb építs legalább egy szobát a legfelső szinten, arra kerül az emelet.'); return; }
    this.cancelGhost(); this.begin(); if (!this.pay(p?.cost ?? 0)) { this.undoS.pop(); return; } addStorey(this.lot, empty, this.brush.floor); let stairs = false; const n = this.levels - 2; if (!empty) { const f = stairSpot(this.lot, n); if (f && this.pay(OBJ.lepcso.price)) { const id = uid('o'); this.lot.objects[id] = { id, defId: 'lepcso', ...f, colors: [...OBJ.lepcso.colors], state: {} }; stairs = true; } } beep('lerak'); this.changed(true); this.setLevel(n + 1); this.onMsg(empty ? 'Kész az üres szint. Rajzolj szobát, és tegyél be lépcsőt a Vásárlás Lépcső részéből.' : stairs ? 'Kész az emelet, lépcsőt is tettem hozzá. Bármelyik részét átalakíthatod.' : 'Kész az emelet. Lépcsőnek nem találtam elég helyet: a Vásárlás Lépcső részéből tegyél be egyet az alatta lévő szinten.');
  }
  dropLevel() { if (this.levels < 2) return; this.cancelGhost(); this.begin(); const v0 = lotValue(this.lot), gone = dropStorey(this.lot); for (const id of gone) { const o = this.lot.objects[id]; if (o) { delete this.lot.objects[id]; } } if (!this.st.settings.freeBuild) this.st.money += sellPrice(v0 - lotValue(this.lot)); beep('lerak'); if (this.level >= this.levels) this.setLevel(this.levels - 1, this.outside); this.changed(true); this.onLevel(); }
  setRoof(r: Partial<Roof>) { this.begin(); this.lot.roof = { ...roofOf(this.lot), ...r }; this.lotView!.makeRoof(); void this.save(); }
  private get z0() { return this.level * stride(this.lot); }
  /** Állítva tartott telefonnál áll a játék. */
  upright = false;
  get frozen() { return this.paused || this.upright || this.mode === 'epites' || this.mode === 'vasarlas' || this.inStudio; }

  private loop = () => {
    requestAnimationFrame(this.loop); const n = performance.now(), real = Math.min(1.5, (n - this.last) / 1000), dt = Math.min(0.1, real); this.last = n;
    if (this.inStudio) { this.studio.update(dt); this.studio.render(); return; }
    if (this.engine && this.lotView && this.sims) {
      const e = this.engine; if (this.boost && (!e.anyAsleep || (e.st.time.minute > 360 && e.st.time.minute < 720))) { this.boost = false; this.onHud(); } e.skipping = this.boost;
      // a játékidő a valódi idővel jár, akkor is, ha a gép kevés képet rajzol
      const speed = this.frozen ? 0 : this.boost ? 6 : e.st.time.speed, rate = this.frozen ? 0 : this.boost ? 110 : RATE[e.st.time.speed]; let left = Math.min(150, real * rate); while (left > 0) { const s = Math.min(0.25, left); e.step(s); left -= s; }
      if (this.arriving) { const s = this.selected && e.st.sims[this.selected]; if (!this.outside || !s) this.arriving = false; else if (s.position.z < 35.4) { this.arriving = false; this.setEye(); } }
      this.watchSpeed(dt); this.cameraKeys(dt); if (this.following && this.selected && this.mode === 'elet') { const v = this.sims.map.get(this.selected); if (v) { const n = levelOf(this.lot, this.st.sims[this.selected].position.z); if (!this.outside && n !== this.level) this.setLevel(n); this.stage.follow(v.pos.x, v.pos.z); } }
      this.stage.setTime(e.st.time.minute / 60); this.sims.update(dt, speed); this.lotView.nudge(this.sims.chairs); this.lotView.update(dt, this.sims.people()); if ((this.hud += dt) > 0.25) { this.hud = 0; this.onHud(); } if ((this.saveT += dt) > 60) void this.save();
    }
    this.stage.update(dt); this.stage.render(); this.onFrame();
  };
  /** Ha a gép vagy telefon nem bírja, magától egyszerűbb képre vált. */
  private fpsN = 0; private fpsT = 0;
  private watchSpeed(dt: number) { if (document.hidden) return; this.fpsN++; if ((this.fpsT += dt) < 6) return; const fps = this.fpsN / this.fpsT; this.fpsN = this.fpsT = 0; const s = this.st.settings; if (fps < 21 && s.quality !== 'alacsony') { s.quality = s.quality === 'magas' ? 'kozepes' : 'alacsony'; this.applySettings(); this.onMsg('Egyszerűbb képre váltottam, hogy ne akadozzon. A Beállításokban visszaállíthatod.'); } }
  private cameraKeys(dt: number) { const k = this.keys, s = dt * 620; if (k.has('w')) this.stage.pan(0, s); if (k.has('s')) this.stage.pan(0, -s); if (k.has('a')) this.stage.pan(s, 0); if (k.has('d')) this.stage.pan(-s, 0); if (k.has('q')) this.stage.rotate(dt * 280, 0); if (k.has('e')) this.stage.rotate(-dt * 280, 0); if (['w', 'a', 's', 'd'].some(x => k.has(x))) this.following = false;
    const c = this.cam; if (c.x || c.y) this.stage.pan(-c.x * dt * 780, -c.y * dt * 780); if (c.rot) this.stage.rotate(-c.rot * dt * 280, 0); if (c.zoom || k.has('+') || k.has('-')) this.stage.zoom(Math.exp((c.zoom || (k.has('+') ? -1 : 1)) * dt * 1.5));
    // rajzolás vagy húzás közben a képernyő szélénél magától gördül a kép
    const E = this.edge; if (E) { const m = 46, r = this.stage.canvas.getBoundingClientRect(), bot = r.height - this.stage.lift, lf = this.stage.side ? 84 : 0, rt = r.width - Math.max(0, this.stage.side + lf), ex = E.x < m + lf ? -1 : E.x > rt - m ? 1 : 0, ey = E.y < m + 50 ? -1 : E.y > bot - m ? 1 : 0; if (ex || ey) { this.stage.pan(-ex * dt * 420, -ey * dt * 420); E.draw ? this.moveDraw(E.x, E.y) : this.ghost && this.ghostTo(E.x, E.y); } } }

  // ================= bemenet =================
  /** Mit csináljon a most kezdődő húzás. A kamera mindig mozgatható: szerszámmal a kézben is. */
  private gesture(e: PointerEvent): Gest {
    if (this.inStudio) return e.button === 0 && this.studio.grabAt(e.clientX, e.clientY) ? 'forma' : 'forgat'; if (e.button === 1 || (this.sampler && e.button === 0)) return 'mozgat'; if (e.button === 2 || e.ctrlKey || e.shiftKey || e.altKey) return 'forgat'; if (this.keys.has(' ')) return 'mozgat'; if (this.ghost) return this.onGhostAt(e.clientX, e.clientY, e.pointerType === 'mouse' ? 0.15 : 0.7) ? 'butor' : 'mozgat';
    if (this.picked && this.mode === 'vasarlas' && this.pickObject(e.clientX, e.clientY)?.o.id === this.picked) return 'felvesz';
    if (this.mode === 'epites' && (this.tool === 'fal' || this.tool === 'szoba' || this.tool === 'padlo')) { const g = this.stage.ground(e.clientX, e.clientY, this.level * LEVEL_H); if (g && g.x > -0.6 && g.z > -0.6 && g.x < this.lot.size.w + 0.6 && g.z < this.lot.size.d + 0.6 && this.startDraw(e.clientX, e.clientY)) return 'rajzol'; }
    return 'mozgat';
  }
  private onGhostAt(px: number, py: number, pad: number) { const G = this.ghost!, r = rectOf(G); for (const y of [r.y0 + 0.05, (r.y0 + r.y1) / 2, r.y1]) { const g = this.gnd(px, py, y); if (g && g.x > r.x0 - pad && g.x < r.x1 + pad && g.z > r.z0 - pad && g.z < r.z1 + pad) return true; } return false; }
  private input(c: HTMLCanvasElement) {
    const P = new Map<number, { x: number; y: number; sx: number; sy: number; b: number; t: string }>(); let moved = false, multi = false, dist = 0, ang = 0, mid = { x: 0, y: 0 }, act: Gest = 'mozgat'; const cs = () => this.engine?.st.settings.camSpeed ?? 1;
    c.addEventListener('contextmenu', e => e.preventDefault());
    c.addEventListener('pointerdown', e => {
      (document.activeElement as HTMLElement)?.blur?.(); try { c.setPointerCapture(e.pointerId); } catch { /* szintetikus esemény */ } P.set(e.pointerId, { x: e.clientX, y: e.clientY, sx: e.clientX, sy: e.clientY, b: e.button, t: e.pointerType });
      if (P.size === 1) { moved = false; multi = false; act = this.engine || this.inStudio ? this.gesture(e) : 'mozgat'; if (this.eye && !this.inStudio && act === 'mozgat' && e.button !== 1) act = 'forgat'; } else { multi = true; if (act === 'forma') this.studio.drop(); if (act === 'rajzol') { this.drag = null; this.overlay.clear(); } this.edge = null; const [a, b] = [...P.values()]; dist = Math.hypot(a.x - b.x, a.y - b.y); ang = Math.atan2(b.y - a.y, b.x - a.x); mid = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 }; }
    });
    c.addEventListener('pointermove', e => {
      const p = P.get(e.pointerId); if (!p) { if (this.inStudio && e.pointerType === 'mouse') c.style.cursor = this.studio.hover(e.clientX, e.clientY) ? 'grab' : ''; if (e.pointerType === 'mouse' && !this.inStudio && this.engine) { c.style.cursor = this.sampler ? 'crosshair' : ''; if (this.sampler) return; if (this.ghost) this.ghostTo(e.clientX, e.clientY); else if (this.mode === 'epites' && this.tool) this.moveDraw(e.clientX, e.clientY, true); } return; }
      const dx = e.clientX - p.x, dy = e.clientY - p.y; p.x = e.clientX; p.y = e.clientY; const far = Math.hypot(p.x - p.sx, p.y - p.sy) > (p.t === 'mouse' ? 5 : 9); if (far && !moved && !multi) { moved = true; if (act === 'felvesz') { const o = this.lot.objects[this.picked!]; act = 'mozgat'; if (o) { this.startGhost(o.defId, [...o.colors], o); act = 'atrak'; } } } if (!moved && !multi) return;
      if (multi && P.size >= 2) { const [a, b] = [...P.values()], d = Math.hypot(a.x - b.x, a.y - b.y), an = Math.atan2(b.y - a.y, b.x - a.x), m = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 }; if (dist > 0) { const f = dist / Math.max(20, d); this.inStudio ? this.studio.zoom(f) : this.stage.zoom(f); } let da = an - ang; if (da > Math.PI) da -= Math.PI * 2; if (da < -Math.PI) da += Math.PI * 2; if (!this.inStudio) { if (d > 60) this.stage.turn(da); this.stage.pan((m.x - mid.x) * cs(), (m.y - mid.y) * cs()); this.following = false; } dist = d; ang = an; mid = m; return; }
      if (multi) return; if (this.inStudio) { if (act === 'forma') this.studio.dragTo(p.x, p.y, p.x - p.sx, p.y - p.sy); else this.studio.rotate(dx, dy); return; }
      if (act === 'rajzol') { this.moveDraw(p.x, p.y); this.edge = { x: p.x, y: p.y, draw: true }; } else if (act === 'butor' || act === 'atrak') { this.ghostTo(p.x, p.y); this.edge = { x: p.x, y: p.y, draw: false }; } else if (act === 'forgat') this.stage.rotate(dx * cs(), dy * cs()); else { this.stage.pan(dx * cs(), dy * cs()); this.following = false; }
    });
    const up = (e: PointerEvent) => {
      const p = P.get(e.pointerId); if (!p) return; P.delete(e.pointerId); this.edge = null; if (multi) { if (!P.size) multi = false; return; } if (this.inStudio) { if (act === 'forma') this.studio.drop(); return; } const ok = e.type === 'pointerup';
      if (act === 'rajzol') { if (ok) this.endDraw(p.x, p.y, moved); else { this.drag = null; this.overlay.clear(); } return; } if (act === 'atrak') { if (moved && this.ghost) { if (ok && this.ghost.ok) { const id = this.ghost.moving; if (this.placeGhost() && id) this.onTapObject(this.lot.objects[id], p.x, p.y); } else this.onMsg('Ide nem fér. Húzd máshová, vagy nyomd meg a Mégse gombot.'); } return; }
      if (!moved && ok && p.b === 0) this.tap(p.x, p.y, p.t);
    };
    c.addEventListener('pointerup', up); c.addEventListener('pointercancel', up); c.addEventListener('pointerleave', () => { if (!P.size) this.overlay.clear(); this.studio.leave(); });
    // érintőtáblán két ujjal csúsztatva mozog, csippentve nagyít; egérgörgővel nagyít
    let pad = false, padT = 0; c.addEventListener('wheel', e => {
      e.preventDefault(); const now = performance.now(), wd = Math.abs((e as unknown as { wheelDeltaY?: number }).wheelDeltaY ?? 0); if (now - padT > 250) pad = false; if (!e.ctrlKey && e.deltaMode === 0 && (e.deltaX !== 0 || (Math.abs(e.deltaY) < 40 && wd % 120 !== 0))) pad = true; padT = now;
      if (this.inStudio) { this.studio.zoom(Math.exp(Math.max(-60, Math.min(60, e.deltaY)) * (e.ctrlKey ? 0.01 : 0.0022))); return; }
      if (e.ctrlKey) this.stage.zoom(Math.exp(Math.max(-40, Math.min(40, e.deltaY)) * 0.011)); else if (e.shiftKey && !this.eye) this.stage.rotate((e.deltaX || e.deltaY) * 0.6, 0); else if (pad) { this.stage.pan(-e.deltaX * cs(), -e.deltaY * cs()); this.following = false; } else this.stage.zoom(Math.exp(Math.max(-60, Math.min(60, e.deltaY)) * 0.0022));
    }, { passive: false });
    addEventListener('keydown', e => { if (/INPUT|TEXTAREA|SELECT/.test((e.target as HTMLElement).tagName) && (e.target as HTMLInputElement).type !== 'range') return; const k = e.key.toLowerCase(); if ((e.ctrlKey || e.metaKey) && (k === 'z' || k === 'y')) { e.preventDefault(); k === 'y' || e.shiftKey ? this.redo() : this.undo(); return; } if (e.ctrlKey || e.metaKey) return; this.keys.add(k); if (k === ' ' && !(e.target as HTMLElement).closest?.('button')) e.preventDefault(); if (this.ghost && (k === 'r' || k === '.')) this.rotateGhost(1); if (this.ghost && k === ',') this.rotateGhost(-1); this.onKey(k); });
    addEventListener('keyup', e => this.keys.delete(e.key.toLowerCase())); addEventListener('blur', () => this.keys.clear());
  }
  private tap(px: number, py: number, type: string) {
    if (!this.engine || !this.sims || !this.lotView) return; if (this.sampler) { this.takeSample(px, py); return; } if (this.ghost) { this.ghostTo(px, py); if (type === 'mouse') this.placeGhost(); return; }
    if (this.outside && this.inChurch) { this.arriving = false; this.setEye(); return; }
    if (this.mode === 'elet' || this.mode === 'csalad') { const s = this.stage.pick(px, py, this.sims.pickables)[0]; const o = this.pickObject(px, py); if (s && (!o || s.distance < o.d + 0.6 || s.object.userData.heart)) { beep('tap'); this.onTapSim(this.st.sims[s.object.userData.simId], !!s.object.userData.heart); return; } if (o) { beep('tap'); this.onTapObject(o.o, px, py); return; } const g = this.gnd(px, py); if (g) this.onTapGround(g.x, g.z, px, py); return; }
    if (this.mode === 'epites' && this.tool) { this.moveDraw(px, py); this.endDraw(px, py, false); return; }
    if (this.mode === 'vasarlas' || this.mode === 'epites') { const o = this.pickObject(px, py); this.picked = o?.o.id ?? null; if (o) { beep('tap'); this.onTapObject(o.o, px, py); } else this.onTapGround(-1, -1, px, py); return; }
  }
  private pickObject(px: number, py: number) { let hits = this.stage.pick(px, py, this.lotView!.pickable).filter(h => h.object.userData.objectId); if (this.outside || this.eye) { const w = this.stage.pick(px, py, this.lotView!.shell)[0]; if (w) while (hits.length && hits[hits.length - 1].distance > w.distance + 0.05) hits.pop(); } // a szőnyeg és a lámpa ne takarja el a bútort
    const pr = (h: THREE.Intersection) => { const l = OBJ[this.lot.objects[h.object.userData.objectId].defId].layer; return h.distance + (l === 'floor' ? 3 : l === 'ceiling' ? 1.5 : 0); }; hits.sort((a, b) => pr(a) - pr(b)); return hits[0] ? { o: this.lot.objects[hits[0].object.userData.objectId], d: hits[0].distance } : null; }

  // ================= visszavonás =================
  private snap(): Snap { return JSON.parse(JSON.stringify({ tiles: this.lot.tiles, walls: this.lot.walls, objects: this.lot.objects, money: this.st.money, levels: this.lot.levels, roof: this.lot.roof })); }
  begin() { this.undoS.push(this.snap()); if (this.undoS.length > 60) this.undoS.shift(); this.redoS = []; }
  private restore(s: Snap) { const l = this.lot; l.tiles = s.tiles; l.walls = s.walls; l.objects = s.objects; l.levels = s.levels; l.roof = s.roof; this.st.money = s.money; if (this.level >= this.levels) this.setLevel(this.levels - 1, this.outside); this.changed(true); this.onLevel(); }
  undo() { if (!this.undoS.length || (this.mode !== 'epites' && this.mode !== 'vasarlas')) return; this.cancelGhost(); this.redoS.push(this.snap()); this.restore(this.undoS.pop()!); beep('tap'); }
  redo() { if (!this.redoS.length || (this.mode !== 'epites' && this.mode !== 'vasarlas')) return; this.undoS.push(this.snap()); this.restore(this.redoS.pop()!); beep('tap'); }
  changed(full: boolean) { this.engine!.refreshLot(); full ? this.lotView!.rebuild() : this.lotView!.syncObjects(); this.onChange(); this.onHud(); }
  private pay(cost: number): boolean { if (this.st.settings.freeBuild || cost <= 0) return true; if (this.st.money < cost) { this.onMsg(`Nincs elég krajcár (${cost} kell).`); beep('rossz'); return false; } this.st.money -= cost; return true; }

  // ================= pipetta =================
  private rayHits(px: number, py: number, list: THREE.Object3D[]) { return this.stage.pick(px, py, list).find(h => { const m = (h.object as THREE.Mesh).material as THREE.MeshStandardMaterial; return m && !Array.isArray(m) && m.visible && m.color && h.object.visible && !m.transparent; }); }
  sampleAt(px: number, py: number): Sample | null {
    const o = this.rayHits(px, py, this.lotView!.pickable), w = this.wallAt(px, py, true), g = this.stage.ground(px, py, this.level * LEVEL_H), gd = g ? this.stage.camera.position.distanceTo(new THREE.Vector3(g.x, this.level * LEVEL_H, g.z)) : 1e9;
    if (o && o.distance < (w?.d ?? 1e9) && o.distance < gd + 0.05) { let q: THREE.Object3D | null = o.object; while (q && !q.userData.objectId) q = q.parent; const ob = q && this.lot.objects[q.userData.objectId]; if (ob) { const c = ((o.object as THREE.Mesh).material as THREE.MeshStandardMaterial).color, near = [...ob.colors].sort((a, b) => dist(a, c) - dist(b, c))[0]; return { color: near ?? '#' + c.getHexString(), all: [...ob.colors], from: 'butor', objectId: ob.id }; } }
    if (w && w.d < gd + 0.3) { const W = this.lot.walls[w.k], open = W.kind !== 'fal' && this.openingHit(w); if (open) { const D = (W.kind === 'ajto' ? DOOR[W.variant] ?? DOOR.fa : WINDOW[W.variant] ?? WINDOW.alap), c = W.color ?? D.color, c2 = W.color2 ?? D.color2; return { color: c, all: [c, c2], from: W.kind as 'ajto' | 'ablak', variant: D.id }; } const c = w.s === 'A' ? W.colorA : W.colorB; return { color: c, all: [c], from: 'fal', pattern: w.s === 'A' ? W.patternA : W.patternB }; }
    const c = this.cell(px, py), t = c && this.lot.tiles[idx(this.lot, c.x, c.z)]; return t ? { color: t.color, all: [t.color], from: 'padlo', pattern: t.pattern } : null;
  }
  /** A nyílászáróra kattintott-e, vagy a mellette lévő falra. */
  private openingHit(h: { k: string; u: number; y: number }) { const W = this.lot.walls[h.k], D = W.kind === 'ajto' ? DOOR[W.variant] ?? DOOR.fa : WINDOW[W.variant] ?? WINDOW.alap; return h.u > D.g - 0.03 && h.u < 1.03 - D.g && h.y > D.y0 - 0.05 && h.y < D.y1 + 0.05; }
  addClip(c: string[]) { this.clip = [...new Set([...c.map(x => x.toLowerCase()), ...this.clip])].slice(0, 8); }
  private takeSample(px: number, py: number) { const s = this.sampleAt(px, py); if (!s) { this.onMsg('Itt nincs mit másolni. Koppints falra, padlóra, ajtóra, ablakra vagy bútorra.'); return; } beep('tap'); this.addClip(s.from === 'butor' ? [s.color, ...s.all] : s.all); const f = this.sampler; this.sampler = null; f?.(s); this.onHud(); }

  // ================= építés =================
  /** Melyik falat és melyik oldalát látja a felhasználó ezen a ponton: a sugár az álló falak dobozait metszi. */
  wallAt(px: number, py: number, strict = false): { k: string; s: 'A' | 'B'; u: number; y: number; d: number } | null {
    const r = this.stage.rayAt(px, py), O = r.origin, D = r.direction, T = 0.08; let best: { k: string; s: 'A' | 'B'; u: number; y: number; d: number } | null = null;
    for (const k in this.lot.walls) {
      const { o, x, z } = parseWall(k); if (levelOf(this.lot, z) !== this.level) continue; const H = this.lotView!.shownHeight(k), h = o === 'h', B0 = this.level * LEVEL_H, Z = z - this.z0, lo = h ? [x, B0, Z - T] : [x - T, B0, Z], hi = h ? [x + 1, B0 + H, Z + T] : [x + T, B0 + H, Z + 1], oo = [O.x, O.y, O.z], dd = [D.x, D.y, D.z]; let t0 = 0, t1 = 1e9; for (let i = 0; i < 3; i++) { const a = (lo[i] - oo[i]) / dd[i], b = (hi[i] - oo[i]) / dd[i]; t0 = Math.max(t0, Math.min(a, b)); t1 = Math.min(t1, Math.max(a, b)); }
      if (t0 > t1 || (best && best.d <= t0)) continue; const p = [oo[0] + dd[0] * t0, oo[1] + dd[1] * t0, oo[2] + dd[2] * t0], n = h ? p[2] - Z : p[0] - x; best = { k, s: n > 0 ? 'B' : 'A', u: h ? p[0] - x : p[2] - Z, y: p[1] - B0, d: t0 };
    }
    if (best || strict) return best;
    // a fal tövére koppintott: a padló felőli oldal
    const k = this.edgeNear(px, py), g = this.gnd(px, py); if (!k || !g) return null; const { o, x, z } = parseWall(k); return { k, s: (o === 'h' ? g.z > z : g.x > x) ? 'B' : 'A', u: 0.5, y: 0, d: 0 };
  }
  /** A kifestendő oldalak: egy fal, vagy az egész szoba (kívül az egész homlokzat). */
  private paintSides(h: Side): Side[] {
    if (!this.brush.room) return [h]; const l = this.lot, R = findRooms(l), id = (x: number, z: number) => (inLot(l, x, z) ? Math.max(0, R.ids[idx(l, x, z)]) : 0), of = (k: string, s: 'A' | 'B') => { const { o, x, z } = parseWall(k); return s === 'B' ? id(x, z) : o === 'h' ? id(x, z - 1) : id(x - 1, z); }, me = of(h.k, h.s), out: Side[] = [];
    for (const k in l.walls) for (const s of ['A', 'B'] as const) if (of(k, s) === me && (me > 0 || of(k, s === 'A' ? 'B' : 'A') > 0 || k === h.k)) out.push({ k, s }); return out;
  }
  private showSides(l: Side[], color: string) { this.show([], [], color); const m = new THREE.MeshBasicMaterial({ color, transparent: true, opacity: 0.55, depthTest: false }), rim = new THREE.MeshBasicMaterial({ color: '#2f9e6e', transparent: true, opacity: 0.95, depthTest: false }); for (const { k, s } of l) { const { o, x, z } = parseWall(k), H = this.lotView!.shownHeight(k), n = s === 'B' ? 0.1 : -0.1, h = o === 'h'; for (const [mat, y0, y1, th] of [[m, 0, H, 0.03], [rim, 0, 0.05, 0.09], [rim, H - 0.05, H, 0.09]] as [THREE.Material, number, number, number][]) { const b = new THREE.Mesh(new THREE.BoxGeometry(h ? 1 : th, y1 - y0, h ? th : 1), mat); b.position.set(h ? x + 0.5 : x + n, (y0 + y1) / 2 + this.level * LEVEL_H, (h ? z + n : z + 0.5) - this.z0); b.renderOrder = 5; this.overlay.add(b); } } }
  private edgeNear(px: number, py: number): string | null {
    const hit = this.wallAt(px, py, true); if (hit) return hit.k;
    // előbb álló falat keres, aztán a legközelebbi élt a talajon
    const g = this.gnd(px, py, 0.1); if (!g) return null; const W = this.lot.walls; let best: string | null = null, bd = 1e9; const near = (y: number, lim: number) => { const q = this.gnd(px, py, y); if (!q) return; for (const k in W) { const { o, x, z } = parseWall(k); if (levelOf(this.lot, z) !== this.level) continue; const dx = o === 'h' ? Math.max(0, x - q.x, q.x - x - 1) : Math.abs(q.x - x), dz = o === 'h' ? Math.abs(q.z - z) : Math.max(0, z - q.z, q.z - z - 1), d = Math.hypot(dx, dz) + y * 0.02; if (d < lim && d < bd) { bd = d; best = k; } } }; near(0.1, 0.42); near(0.35, 0.4); if (this.wallMode !== 'le') { for (const y of [0.9, 1.5, 2.1]) near(y, 0.2); } return best;
  }
  private corner(px: number, py: number) { const g = this.gnd(px, py); return g ? { x: Math.max(0, Math.min(this.lot.size.w, Math.round(g.x))), z: this.z0 + Math.max(0, Math.min(this.lot.size.d, Math.round(g.z - this.z0))) } : null; }
  private cell(px: number, py: number) { const g = this.gnd(px, py); if (!g) return null; const x = Math.floor(g.x), z = Math.floor(g.z); return inLot(this.lot, x, z) && levelOf(this.lot, z) === this.level ? { x, z } : null; }
  private startDraw(px: number, py: number) { if (!this.engine || this.mode !== 'epites' || !this.tool || this.inStudio) return false; if (this.tool === 'fal' || this.tool === 'szoba') this.drag = this.corner(px, py); else if (this.tool === 'padlo') this.drag = this.cell(px, py); this.moveDraw(px, py); return true; }
  private wallLine(a: { x: number; z: number }, b: { x: number; z: number }): string[] { const r: string[] = []; if (Math.abs(b.x - a.x) >= Math.abs(b.z - a.z)) for (let x = Math.min(a.x, b.x); x < Math.max(a.x, b.x); x++) r.push(wallKey('h', x, a.z)); else for (let z = Math.min(a.z, b.z); z < Math.max(a.z, b.z); z++) r.push(wallKey('v', a.x, z)); return r; }
  private roomWalls(a: { x: number; z: number }, b: { x: number; z: number }): string[] { const x0 = Math.min(a.x, b.x), x1 = Math.max(a.x, b.x), z0 = Math.min(a.z, b.z), z1 = Math.max(a.z, b.z), r: string[] = []; if (x0 === x1 || z0 === z1) return r; for (let x = x0; x < x1; x++) r.push(wallKey('h', x, z0), wallKey('h', x, z1)); for (let z = z0; z < z1; z++) r.push(wallKey('v', x0, z), wallKey('v', x1, z)); return r; }
  /** Fal nem mehet át bútoron. */
  private wallFree(k: string) { const t: Lot = { ...this.lot, walls: { [k]: {} as Wall } }; return !Object.values(this.lot.objects).some(ob => { const l = OBJ[ob.defId].layer; return !ob.on && l !== 'wall' && l !== 'ceiling' && crossesWall(t, rectOf(ob), 0.06); }); }
  private show(edges: string[], tiles: { x: number; z: number }[], color: string) { this.overlay.traverse(o => (o as THREE.Mesh).geometry?.dispose()); this.overlay.clear(); const m = new THREE.MeshBasicMaterial({ color, transparent: true, opacity: 0.6, depthTest: false }); for (const k of edges) { const { o, x, z } = parseWall(k), b = new THREE.Mesh(new THREE.BoxGeometry(o === 'h' ? 1 : 0.18, 0.7, o === 'h' ? 0.18 : 1), m); b.position.set(o === 'h' ? x + 0.5 : x, 0.36 + this.level * LEVEL_H, (o === 'h' ? z : z + 0.5) - this.z0); b.renderOrder = 5; this.overlay.add(b); } for (const t of tiles) { const b = new THREE.Mesh(new THREE.PlaneGeometry(0.96, 0.96).rotateX(-Math.PI / 2), m); b.position.set(t.x + 0.5, 0.05 + this.level * LEVEL_H, t.z + 0.5 - this.z0); b.renderOrder = 5; this.overlay.add(b); } }
  private floorCells(a: { x: number; z: number }, b: { x: number; z: number }) { const r: { x: number; z: number }[] = []; for (let x = Math.min(a.x, b.x); x <= Math.max(a.x, b.x); x++) for (let z = Math.min(a.z, b.z); z <= Math.max(a.z, b.z); z++) r.push({ x, z }); return r; }
  private roomCells(c: { x: number; z: number }) { const R = findRooms(this.lot), id = R.ids[idx(this.lot, c.x, c.z)]; if (id <= 0) return null; const r: { x: number; z: number }[] = []; for (let z = this.z0; z < this.z0 + this.lot.size.d; z++) for (let x = 0; x < this.lot.size.w; x++) if (R.ids[idx(this.lot, x, z)] === id) r.push({ x, z }); return r; }
  private moveDraw(px: number, py: number, hover = false) {
    const t = this.tool; if (t === 'pipetta' || t === 'teto' || t === 'szint') return; if (hover && t !== 'ajto' && t !== 'ablak' && t !== 'bontas' && t !== 'falfestes') { const c = t === 'padlo' ? this.cell(px, py) : this.corner(px, py); this.show([], [], '#fff'); if (c) { const m = new THREE.Mesh(t === 'padlo' ? new THREE.PlaneGeometry(0.96, 0.96).rotateX(-Math.PI / 2) : new THREE.CylinderGeometry(0.13, 0.13, 0.5, 14), new THREE.MeshBasicMaterial({ color: t === 'padlo' ? this.brush.floor.color : '#3fae7f', transparent: true, opacity: 0.75, depthTest: false })); m.position.set(c.x + (t === 'padlo' ? 0.5 : 0), (t === 'padlo' ? 0.06 : 0.25) + this.level * LEVEL_H, c.z + (t === 'padlo' ? 0.5 : 0) - this.z0); m.renderOrder = 6; this.overlay.add(m); } return; } if (t === 'fal' || t === 'szoba') { const c = this.corner(px, py); if (!c) return; if (!this.drag) this.drag = c; const e = t === 'fal' ? this.wallLine(this.drag, c) : this.roomWalls(this.drag, c); this.show(e, [], e.every(k => this.wallFree(k)) ? '#3fae7f' : '#d8433b'); if (!e.length) this.show([], [], '#fff'); return; }
    if (t === 'padlo') { const c = this.cell(px, py); if (!c) return; if (!this.drag) this.drag = c; const rc = this.brush.room ? this.roomCells(c) : null; this.show([], rc ?? this.floorCells(this.drag, c), this.brush.floor.color); return; }
    if (t === 'falfestes') { const h = this.wallAt(px, py); h ? this.showSides(this.paintSides(h), this.brush.wall.color) : this.show([], [], '#fff'); return; }
    const k = this.edgeNear(px, py); this.show(k ? [k] : [], [], t === 'bontas' ? '#d8433b' : '#3fae7f');
  }
  private endDraw(px: number, py: number, moved: boolean) {
    const t = this.tool, l = this.lot, W = l.walls; if (t === 'teto' || t === 'szint') return; this.overlay.clear(); const d = this.drag; this.drag = null;
    if (t === 'fal' || t === 'szoba') {
      const c = this.corner(px, py); if (!c || !d) return; const all = t === 'fal' ? this.wallLine(d, c) : this.roomWalls(d, c), e = all.filter(k => !W[k]); if (!all.length) { if (!moved) this.onMsg(t === 'fal' ? 'Húzd az ujjad vagy az egeret a fal egyik végétől a másikig.' : 'Húzz egy téglalapot a szoba két sarka között.'); return; } if (!all.every(k => this.wallFree(k))) { this.onMsg('Bútor van útban, előbb told arrébb.'); beep('rossz'); return; } if (!e.length) return;
      const cost = e.length * WALL_COST; this.begin(); if (!this.pay(cost)) { this.undoS.pop(); return; } for (const k of e) W[k] = { kind: 'fal', variant: 'alap', colorA: OUTER_WALL.color, colorB: OUTER_WALL.color, patternA: OUTER_WALL.pattern, patternB: OUTER_WALL.pattern };
      if (t === 'szoba') for (let x = Math.min(d.x, c.x); x < Math.max(d.x, c.x); x++) for (let z = Math.min(d.z, c.z); z < Math.max(d.z, c.z); z++) l.tiles[idx(l, x, z)] ??= { ...this.brush.floor }; beep('lerak'); this.changed(true); return;
    }
    if (t === 'padlo') { const c = this.cell(px, py); if (!c || !d) return; const rc = this.brush.room ? this.roomCells(c) : null; if (this.brush.room && !rc && !moved) this.onMsg('Ez nem zárt szoba, ezért csak ezt a mezőt festettem.'); const cs = (rc ?? this.floorCells(d, c)).filter(q => { const o = l.tiles[idx(l, q.x, q.z)]; return !o || o.pattern !== this.brush.floor.pattern || o.color !== this.brush.floor.color; }); if (!cs.length) return; this.begin(); if (!this.pay(cs.length * FLOOR_COST)) { this.undoS.pop(); return; } for (const q of cs) l.tiles[idx(l, q.x, q.z)] = { ...this.brush.floor }; beep('lerak'); this.changed(true); return; }
    const k = this.edgeNear(px, py);
    if (t === 'bontas') { if (k) { this.begin(); const w = W[k]; const hung = hungOn(l, k); for (const o of hung) this.take(o); delete W[k]; earn2(this, w.kind === 'fal' ? WALL_COST : w.kind === 'ajto' ? DOOR_COST : WINDOW_COST); beep('lerak'); this.changed(true); } else { const c = this.cell(px, py); if (c && l.tiles[idx(l, c.x, c.z)]) { this.begin(); l.tiles[idx(l, c.x, c.z)] = null; beep('lerak'); this.changed(true); } } return; }
    if (!k) { this.onMsg('Koppints egy falra.'); return; } const w = W[k];
    if (t === 'ajto' || t === 'ablak') {
      const br = this.brush[t], D = t === 'ajto' ? DOOR : WINDOW; if (w.kind === t) { const cur = D[w.variant] ?? (t === 'ajto' ? DOOR.fa : WINDOW.alap); this.begin(); if (cur.id === br.variant && (w.color ?? cur.color) === br.color && (w.color2 ?? cur.color2) === br.color2) { w.kind = 'fal'; w.variant = 'alap'; delete w.color; delete w.color2; } else { w.variant = br.variant; w.color = br.color; w.color2 = br.color2; } beep('lerak'); this.changed(true); return; } if (wallBusy(l, k, D[br.variant] ?? (t === 'ajto' ? DOOR.fa : WINDOW.alap), t)) { this.onMsg('Előbb vedd le a falról, ami rajta van.'); return; }
      if (t === 'ajto' && !doorFree(l, k)) { this.onMsg('Bútor áll a fal előtt, oda nem nyílna az ajtó.'); beep('rossz'); return; }
      this.begin(); if (!this.pay(t === 'ajto' ? DOOR_COST : WINDOW_COST)) { this.undoS.pop(); return; } w.kind = t; w.variant = br.variant; w.color = br.color; w.color2 = br.color2; beep('lerak'); this.changed(true); return;
    }
    if (t === 'falfestes') {
      const hit = this.wallAt(px, py); if (!hit) return; const paint: [Wall, 'A' | 'B'][] = this.paintSides(hit).map(q => [W[q.k], q.s]);
      const need = paint.filter(([w2, s]) => (s === 'A' ? w2.colorA !== this.brush.wall.color || w2.patternA !== this.brush.wall.pattern : w2.colorB !== this.brush.wall.color || w2.patternB !== this.brush.wall.pattern)); if (!need.length) return; this.begin(); if (!this.pay(need.length * PAINT_COST)) { this.undoS.pop(); return; } for (const [w2, s] of need) if (s === 'A') { w2.colorA = this.brush.wall.color; w2.patternA = this.brush.wall.pattern; } else { w2.colorB = this.brush.wall.color; w2.patternB = this.brush.wall.pattern; } beep('lerak'); this.changed(true);
    }
  }

  // ================= vásárlás =================
  startGhost(defId: string, colors = [...OBJ[defId].colors], from?: PlacedObject) {
    if (this.outside) this.setLevel(from ? levelOf(this.lot, from.z) : this.level, false); if (OBJ[defId].stairs && !from && this.level >= this.levels - 1) { if (this.levels < 2) { this.onMsg('Lépcsőhöz előbb emelet kell: Építés, Szintek, Emelet hozzáadása.'); return; } this.setLevel(this.levels - 2); }
    this.cancelGhost(); const t = this.stage.target, tz = t.z + this.z0, f = from ? null : OBJ[defId].small ? this.nearTop(defId, t.x, tz) ?? freeSpot(this.lot, defId, Math.floor(t.x), Math.floor(tz)) : freeSpot(this.lot, defId, Math.floor(t.x), Math.floor(tz)), a = f as { on?: string; y?: number } | null; this.ghost = { defId, colors, x: from?.x ?? f?.x ?? Math.floor(t.x), z: from?.z ?? f?.z ?? Math.floor(tz), rot: from?.rot ?? f?.rot ?? 0, on: from ? from.on : a?.on, y: from ? from.y : a?.y, moving: from?.id ?? null, ok: false, g: new THREE.Group() }; if (from) this.lotView!.hidden = new Set([from.id, ...this.kids(from.id).map(k => k.id)]); this.stage.scene.add(this.ghost.g); this.ghostModel(); this.lotView!.syncObjects(); this.updateGhost(); this.onGhost();
  }
  /** Ami a tárgyon áll. */
  private kids(id: string) { return Object.values(this.lot.objects).filter(o => o.on === id); }
  /** Szabad hely egy apróságnak a legközelebbi asztalon, polcon. */
  private nearTop(defId: string, x: number, z: number) {
    return topSpot(this.lot, defId, Object.values(this.lot.objects).filter(o => TOPS[o.defId] && levelOf(this.lot, o.z) === this.level).map(o => ({ o, d: Math.hypot(center(o).x - x, center(o).z - z) })).sort((a, b) => a.d - b.d).slice(0, 12).map(q => q.o));
  }
  private ghostModel() {
    const G = this.ghost!; G.g.clear(); const m = furniture({ defId: G.defId, colors: G.colors, state: G.moving ? this.lot.objects[G.moving]?.state : {} }); G.g.add(m); const s = sizeOf(G.defId), w = s[3] - s[0], d = s[5] - s[2];
    if (G.moving) { const h = this.lot.objects[G.moving]; if (h) for (const k of this.kids(h.id)) { const g = furniture(k), c = center(k), q = toLocal(h, c.x, c.z); g.position.set(q.x, (k.y ?? 0) - (h.y ?? 0), q.z); g.rotation.y = ((k.rot - h.rot) * Math.PI) / 2; G.g.add(g); } }
    const wall = OBJ[G.defId].layer === 'wall', pl = new THREE.Mesh(new THREE.PlaneGeometry(w + 0.04, (wall ? s[4] - s[1] : d) + 0.04), new THREE.MeshBasicMaterial({ transparent: true, opacity: 0.5, depthTest: false, side: THREE.DoubleSide })); if (wall) pl.position.set((s[0] + s[3]) / 2, (s[1] + s[4]) / 2, s[2] - 0.01); else { pl.rotation.x = -Math.PI / 2; pl.position.set((s[0] + s[3]) / 2, 0.02, (s[2] + s[5]) / 2); } pl.renderOrder = 4; pl.name = 'jel'; G.g.add(pl);
    if (!wall && !OBJ[G.defId].small) { const fr = new THREE.Mesh(new THREE.ConeGeometry(0.12, 0.24, 3).rotateX(Math.PI / 2), pl.material as THREE.Material); fr.position.set((s[0] + s[3]) / 2, 0.06, s[5] + 0.18); fr.renderOrder = 4; G.g.add(fr); }
  }
  private ghostTo(px: number, py: number) {
    const G = this.ghost!, d = OBJ[G.defId], step = (v: number) => Math.round(v * 20) / 20; let { x, z, rot } = G, on: string | undefined, y: number | undefined;
    if (d.layer === 'wall') {
      const h = this.wallAt(px, py); if (!h) return; const p = parseWall(h.k), hz = p.o === 'h', B = h.s === 'B'; rot = hz ? (B ? 0 : 2) : B ? 1 : 3; const q = dims(d, rot), c = step((hz ? p.x : p.z) + h.u), s = sizeOf(G.defId);
      if (hz) { x = c - q.w / 2; z = B ? p.z : p.z - q.d; } else { z = c - q.d / 2; x = B ? p.x : p.x - q.w; }
      if (s[4] - s[1] < 1.3 && s[1] > 0.25 && h.y > 0.9) { const dy = h.y - (s[1] + s[4]) / 2, top = this.lot.wallH ?? WALL_H; if (Math.abs(dy) > 0.12) y = step(Math.max(0.05 - s[1], Math.min(top - 0.03 - s[4], dy))); }
    } else {
      if (d.small) { let by = -1; for (const o of Object.values(this.lot.objects)) if (TOPS[o.defId] && o.id !== G.moving && levelOf(this.lot, o.z) === this.level) for (const t of topsOf(o)) { if (t.y <= by) continue; const g = this.gnd(px, py, t.y); if (!g || g.x < t.x0 || g.x > t.x1 || g.z < t.z0 || g.z > t.z1) continue; by = t.y; const r = rectOf({ defId: G.defId, x: 0, z: 0, rot }), fit = (v: number, a: number, b: number, lo: number, hi: number) => (b - a < hi - lo ? (a + b - lo - hi) / 2 : Math.max(a - lo, Math.min(b - hi, v))), q = dims(d, rot); on = o.id; y = t.y; x = fit(g.x - q.w / 2, t.x0, t.x1, r.x0, r.x1); z = fit(g.z - q.d / 2, t.z0, t.z1, r.z0, r.z1); } }
      if (!on) { const g = this.gnd(px, py); if (!g) return; const q = dims(d, rot); ({ x, z } = this.tidy(step(g.x - q.w / 2), step(g.z - q.d / 2), rot)); }
    }
    if (x === G.x && z === G.z && rot === G.rot && y === G.y && on === G.on) return; Object.assign(G, { x, z, rot, on, y }); this.updateGhost(); this.onGhost();
  }
  /** Telken belül tartja, és odasimítja a falhoz, szomszédhoz. */
  private tidy(x: number, z: number, rot: number) { const G = this.ghost!, a = { defId: G.defId, x, z, rot }, l = this.lot, big = (OBJ[G.defId].layer ?? 'normal') !== 'ceiling', p = big ? settle(l, a, G.moving ?? undefined) : { x, z }, r = rectOf({ ...a, ...p }); return { x: p.x + Math.max(0, -r.x0) - Math.max(0, r.x1 - l.size.w), z: p.z + Math.max(0, this.z0 - r.z0) - Math.max(0, r.z1 - this.z0 - l.size.d) }; }
  private updateGhost() { const G = this.ghost!; let r = canPlace(this.lot, G.defId, G.x, G.z, G.rot, G.moving ?? undefined, { on: G.on, y: G.y }); if (r.ok) { const why = blocksWay(this.lot, { id: G.moving ?? 'uj', defId: G.defId, x: G.x, z: G.z, rot: G.rot, on: G.on, colors: [], state: {} }); if (why) r = { ok: false, why }; } G.ok = r.ok; G.why = r.why; const c = center(G); G.g.position.set(c.x, 0.015 + (G.y ?? 0) + this.level * LEVEL_H, c.z - this.z0); G.g.rotation.y = (G.rot * Math.PI) / 2; ((G.g.getObjectByName('jel') as THREE.Mesh).material as THREE.MeshBasicMaterial).color.set(G.ok ? '#3fae7f' : '#d8433b'); }
  rotateGhost(d = 1) { const G = this.ghost; if (!G) return; if (OBJ[G.defId].layer === 'wall') { this.onMsg('Ez falra való: húzd arra a falra, ahová tennéd, feljebb vagy lejjebb is.'); return; } const c = center(G); G.rot = (G.rot + d + 4) % 4; const q = dims(OBJ[G.defId], G.rot), x = c.x - q.w / 2, z = c.z - q.d / 2; Object.assign(G, G.on ? { x, z } : this.tidy(x, z, G.rot)); this.updateGhost(); this.onGhost(); beep('tap'); }
  recolorGhost(i: number, c: string) { const G = this.ghost; if (!G) return; G.colors[i] = c; this.ghostModel(); this.updateGhost(); }
  placeGhost(): boolean {
    const G = this.ghost; if (!G) return false; if (!G.ok) { this.onMsg(G.why ?? 'Ide nem fér.'); beep('rossz'); return false; } this.begin();
    if (G.moving) { const o = this.lot.objects[G.moving], was = { ...o }, ks = this.kids(o.id); o.x = G.x; o.z = G.z; o.rot = G.rot; o.on = G.on; o.y = G.y; o.colors = [...G.colors]; for (const k of ks) { const c = center(k), q = toLocal(was, c.x, c.z), p = toWorld(o, q.x, q.z); k.rot = (k.rot + o.rot - was.rot + 4) % 4; const e = dims(OBJ[k.defId], k.rot); k.x = p.x - e.w / 2; k.z = p.z - e.d / 2; k.y = (k.y ?? 0) + (o.y ?? 0) - (was.y ?? 0); } this.endGhost(); beep('lerak'); this.changed(false); this.lotView!.refreshGrass(); return true; }
    if (!this.pay(OBJ[G.defId].price)) { this.undoS.pop(); return false; } const id = uid('o'); this.lot.objects[id] = { id, defId: G.defId, x: G.x, z: G.z, rot: G.rot, colors: [...G.colors], state: {}, ...(G.on ? { on: G.on } : {}), ...(G.y ? { y: G.y } : {}) }; beep('lerak'); const def = G.defId, col = [...G.colors], rot = G.rot, x = G.x, z = G.z, on = G.on, y = G.y; this.endGhost(); this.changed(false); this.lotView!.refreshGrass();
    // ugyanabból rögtön lehet még egyet tenni
    this.startGhost(def, col); this.ghost!.rot = rot; this.ghost!.x = x; this.ghost!.z = z; this.ghost!.on = on; this.ghost!.y = y; this.updateGhost(); this.onGhost(); return true;
  }
  private endGhost() { if (!this.ghost) return; this.stage.scene.remove(this.ghost.g); this.ghost = null; if (this.lotView) this.lotView.hidden = new Set(); this.onGhost(); }
  cancelGhost() { if (this.ghost) { this.endGhost(); this.lotView?.syncObjects(); } }
  /** Elvesz egy tárgyat azzal együtt, ami rajta áll; visszaadja az árát. */
  private take(o: PlacedObject): number { let v = sellPrice(OBJ[o.defId].price); for (const k of this.kids(o.id)) v += this.take(k); delete this.lot.objects[o.id]; if (!this.st.settings.freeBuild) this.st.money += sellPrice(OBJ[o.defId].price); return v; }
  sell(o: PlacedObject) { this.begin(); const v = this.take(o); beep('penz'); this.changed(false); this.lotView!.refreshGrass(); this.onMsg(`Eladva: +${v} krajcár.`); }
  recolor(o: PlacedObject, i: number, c: string) { o.colors[i] = c; this.lotView!.syncObjects(); }
  get clock() { return absMinute(this.st.time); }
}
const dist = (h: string, c: THREE.Color) => { const q = new THREE.Color(h); return Math.hypot(q.r - c.r, q.g - c.g, q.b - c.b); };
/** Bontáskor a 80% jár vissza. */
function earn2(g: Game, price: number) { if (!g.st.settings.freeBuild) g.st.money += sellPrice(price); }

