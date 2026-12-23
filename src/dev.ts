// Csak fejlesztéskor töltődik be: gyors kipróbálás a böngésző konzoljából. A kész játékba nem kerül.
import { OBJ, kindOf } from './data/objects';
import { DIRS } from './world/lot';
export function devTools(w: any) {
  const wait = (n: number) => new Promise(r => setTimeout(r, n));
  w.T = (s: string) => { const b = [...document.querySelectorAll('button')].filter(b => b.offsetParent).find(b => (b.innerText + (b.getAttribute('aria-label') ?? '')).includes(s)); b?.click(); return !!b; };
  w.GO = async () => { w.T('Folytat'); await wait(4500); document.querySelectorAll('.modal').forEach(m => m.remove()); w.HUD(0); w.game.st.time.speed = 0; w.game.st.settings.freeWill = false; };
  w.TRI = () => [...w.game.sims.map.values()].map((v: any) => { let n = 0, h = 0; v.model.root.traverse((o: any) => { if (o.isMesh) n += (o.geometry.index?.count ?? 0) / 3; if (o.geometry?.userData?.tri) h = o.geometry.userData.tri; }); return [n, h]; });
  w.HUD = (v: number) => { (document.querySelector('.hud') as HTMLElement).style.opacity = String(v); };
  w.RUN = (n = 60) => { for (let i = 0; i < n; i++) w.game.sims.update(0.04, 1); w.game.lotView.nudge(w.game.sims.chairs); };
  w.CAM = (x: number, y: number, z: number, d: number, yaw: number, pitch = 0.3) => { const s = w.game.stage; s.focus(x, y, z, d); s.g.yaw = yaw; s.g.pitch = pitch; s.snap(); };
  const reset = (s: any) => { s.seat = null; s.path = []; s.asleep = false; s.queue = []; };
  w.CH = async (id: string) => { const e = w.game.engine; if (e.st.outing) e.goHome(); await wait(300); for (const m of e.members) m.appearance.outfit = 'templom'; const ok = e.goOut(id, e.members.map((m: any) => m.id)); await wait(1500); return ok; };
  w.PAP = (yaw = 0, d = 3, pose = '', y = 1) => { const g = w.game, s = g.engine.present.find((x: any) => x.id.startsWith('atya_')), v = g.sims.map.get(s.id); s.queue = pose ? [{ ...g.engine.mk('liturgia', true, {}), phase: 'do', progress: +pose }] : []; w.RUN(60); const p = v.model.root.position; if (g.eye || g.outside) g.setLevel(0); g.lotView.setWallMode('le'); w.CAM(p.x, y, p.z, d, v.model.root.rotation.y + yaw, 0.12); return s.position; };
  w.PAIR = (id: string, yaw = 0, flip = false, dist = 2.4, y = 1.2) => { const e = w.game.engine; let [a, b] = e.members; if (flip) [a, b] = [b, a]; reset(a); reset(b); e.chats = []; const x = 10, z = 17.5; a.position = { x: x - 0.5, z, rotY: Math.PI / 2 }; b.position = { x: x + 0.5, z, rotY: -Math.PI / 2 }; a.queue = [{ ...e.mk(id, false, { targetSimId: b.id }), phase: 'do', seed: 1 }]; b.queue = [{ ...e.mk('varakozik', true, { targetSimId: a.id }), phase: 'do' }]; w.RUN(90); w.CAM(x, y, z, dist, yaw, 0.25); };
  /** Valaki elvégez valamit egy adott fajta bútornál; ha nincs ilyen, kitesz egyet a kertbe. */
  w.DO = (act: string, kind: string, o: { who?: number; yaw?: number; d?: number; y?: number; pitch?: number } = {}) => {
    const g = w.game, e = g.engine, s = e.members[o.who ?? 0]; reset(s); let ob: any = Object.values(g.lot.objects).find((x: any) => kindOf(x.defId) === kind || x.defId === kind);
    if (!ob) { const d = OBJ[kind]; ob = { id: 'dev' + kind, defId: kind, x: 9, z: 16, rot: 0, colors: [...d.colors], state: { stage: 1, growth: 60 } }; g.lot.objects[ob.id] = ob; g.changed(true); }
    const D = DIRS[ob.rot], c = { x: ob.x + (ob.rot % 2 ? OBJ[ob.defId].d : OBJ[ob.defId].w) / 2, z: ob.z + (ob.rot % 2 ? OBJ[ob.defId].w : OBJ[ob.defId].d) / 2 }, half = OBJ[ob.defId].d / 2 + 0.5; const q = { ...e.mk(act, false, { targetObjectId: ob.id }), phase: 'do' };
    if (OBJ[ob.defId].slots) { const p = e.slotPos(ob.id, 0); s.seat = { objectId: ob.id, slot: 0, from: [Math.floor(c.x + D[0] * half), Math.floor(c.z + D[1] * half)] }; s.position = { x: p.x, z: p.z, rotY: p.rot }; } else s.position = { x: c.x + D[0] * half, z: c.z + D[1] * half, rotY: ((ob.rot + 2) % 4) * (Math.PI / 2) };
    s.queue = [q]; g.sims.map.delete('x'); w.RUN(100); const v = g.sims.map.get(s.id).model.root.position; w.CAM(v.x, o.y ?? 1.05, v.z, o.d ?? 2.6, s.position.rotY + Math.PI + (o.yaw ?? 1.2), o.pitch ?? 0.35); return [ob.defId, ob.x, ob.z, ob.rot];
  };
}
