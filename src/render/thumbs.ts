import * as THREE from 'three';
import type { Lot, Sim } from '../core/types';
import { OBJ } from '../data/objects';
import { createCharacter } from './character';
import { whenIdle } from './people/data';
import { furniture } from './furniture';
import { churchShell } from './church';
import { wallPiece } from './lotview';

/** Kisképek: a játék saját rajzolóját kérjük kölcsön egy sarokra, így nem kell minden képet kétszer a memóriában tartani. */
let R: THREE.WebGLRenderer; const S = 176, cache = new Map<string, string>(), out = document.createElement('canvas'); out.width = out.height = S;
export function useRenderer(r: THREE.WebGLRenderer) { R = r; }
function shoot(o: THREE.Object3D, cam: THREE.Camera) {
  const s = new THREE.Scene(); s.add(o, new THREE.HemisphereLight('#ffffff', '#b8a890', 2.1)); const d = new THREE.DirectionalLight('#fff1dd', 2.4); d.position.set(3, 5, 4); s.add(d);
  const q = S / R.getPixelRatio(), ex = R.toneMappingExposure, col = R.getClearColor(new THREE.Color()), al = R.getClearAlpha(), v = R.getViewport(new THREE.Vector4());
  R.toneMappingExposure = 0.95; R.setClearColor('#000000', 0); R.setViewport(0, 0, q, q); R.setScissor(0, 0, q, q); R.setScissorTest(true); R.render(s, cam); R.setScissorTest(false); R.setViewport(v); R.toneMappingExposure = ex; R.setClearColor(col, al);
  const g = out.getContext('2d')!, c = R.domElement; g.clearRect(0, 0, S, S); g.drawImage(c, 0, c.height - S, S, S, 0, 0, S, S); s.remove(o); return out.toDataURL('image/png');
}
/** Tálalt étel képe a főzés menüjébe. */
export function foodThumb(id: string): string { const k = 'etel:' + id; let u = cache.get(k); if (u) return u; const g = furniture({ defId: 'etel', colors: [], state: { food: id, portions: 4 } }), b = new THREE.Box3().setFromObject(g), c = b.getCenter(new THREE.Vector3()), r = b.getSize(new THREE.Vector3()).length() / 2, cam = new THREE.PerspectiveCamera(28, 1, 0.02, 20), D = (r / Math.sin((14 * Math.PI) / 180)) * 0.68; cam.position.set(c.x + D * 0.2, c.y + D * 0.75, c.z + D * 0.63); cam.lookAt(c); u = shoot(g, cam); cache.set(k, u); return u; }
/** A templomok képe elölről. */
export function churchThumb(id: string): string { const k = 'templom:' + id; let u = cache.get(k); if (u) return u; const g = churchShell(id).outer, cam = new THREE.PerspectiveCamera(26, 1, 1, 200); cam.position.set(42, 15, 84); cam.lookAt(16, 11.5, 24); u = shoot(g, cam); g.traverse(o => (o as THREE.Mesh).geometry?.dispose()); cache.set(k, u); return u; }
export function objectThumb(id: string, colors = OBJ[id].colors): string {
  const k = id + colors; let u = cache.get(k); if (u) return u; const g = furniture({ defId: id, colors, state: { stage: 1, growth: 100 } }), b = new THREE.Box3().setFromObject(g), c = b.getCenter(new THREE.Vector3()), r = b.getSize(new THREE.Vector3()).length() / 2, cam = new THREE.PerspectiveCamera(28, 1, 0.1, 100), D = r / Math.sin((14 * Math.PI) / 180) * 0.97; const flat = OBJ[id].layer === 'floor'; cam.position.set(c.x + D * 0.42, c.y + D * (flat ? 0.8 : 0.42), c.z + D * (flat ? 0.45 : 0.8)); cam.lookAt(c); u = shoot(g, cam); cache.set(k, u); return u;
}
const pc = new Map<string, { key: string; url: string }>();
/** Arckép. A bőr, haj és ruha képe pár pillanatig töltődik: addig egy előzetes látszik, utána ugyanarról a figuráról készül a végleges. */
export function portrait(s: Sim): string {
  const { outfits, ...rest } = s.appearance, key = JSON.stringify([rest, outfits.hetkoznapi, s.stage]), e = pc.get(s.id); if (e?.key === key) return e.url;
  const c = createCharacter(512); c.setAppearance(s.appearance, s.stage, 'hetkoznapi', false);
  const take = () => { c.update(0.01, { stance: 'stand', pose: 'all', surface: 0, asleep: false, mood: 85, talking: false, walked: 0 }); c.root.position.y = 0; c.root.updateMatrixWorld(true); const t = c.headTop(new THREE.Vector3()), kid = s.stage === 'ujszulott' ? 0.6 : 1, cam = new THREE.PerspectiveCamera(24, 1, 0.05, 20); cam.position.set(t.x + 0.2 * kid, t.y - 0.07, t.z + 0.98 * kid); cam.lookAt(t.x, t.y - 0.135 * kid, t.z); return shoot(c.root, cam) + '#' + s.id; };
  const old = e?.url ?? take(); pc.set(s.id, { key, url: old });
  void whenIdle().then(() => { if (pc.get(s.id)?.key === key) { const url = take(); pc.set(s.id, { key, url }); document.querySelectorAll('img').forEach(i => { if (i.src === old) i.src = url; }); } c.dispose(); });
  return old;
}
/** Ajtó, ablak kisképe: egy darabka fal a játék saját falrajzolójával. */
export function openingThumb(kind: 'ajto' | 'ablak', variant: string, color: string, color2: string): string {
  const k = 'ny' + kind + variant + color + color2; let u = cache.get(k); if (u) return u;
  const wall = { colorA: '#a9bfae', colorB: '#a9bfae', patternA: 'sima', patternB: 'sima' }, lot = { id: 'x', name: '', size: { w: 3, d: 3 }, tiles: Array(9).fill(null), walls: { 'h:1,1': { kind, variant, color, color2, ...wall }, 'h:0,1': { kind: 'fal', variant: 'alap', ...wall }, 'h:2,1': { kind: 'fal', variant: 'alap', ...wall } }, objects: {} } as unknown as Lot;
  const g = wallPiece(lot), cam = new THREE.PerspectiveCamera(26, 1, 0.1, 50); const W = kind === 'ablak'; cam.position.set(2.3, W ? 1.75 : 1.5, W ? 4.6 : 6.2); cam.lookAt(1.5, W ? 1.42 : 1.12, 1); u = shoot(g, cam); g.traverse(o => (o as THREE.Mesh).geometry?.dispose()); cache.set(k, u); return u;
}
