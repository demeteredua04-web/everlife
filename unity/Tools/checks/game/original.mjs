// Starts the browser game (game.ts + ui) in Node with a stubbed renderer. The camera, the build mode, the engine and
// the whole interface are the original code; only drawing (figures, pictures, WebGL) is replaced.
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { readFileSync } from 'node:fs';
import { install } from './dom.mjs';
const sub = (code, a, b, all = false) => { if (!code.includes(a)) throw new Error('stub: not found: ' + a.slice(0, 60)); return all ? code.split(a).join(b) : code.replace(a, () => b); };
const EDITS = {
  'render/stage.ts': c => { c = sub(c, "new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true, powerPreference: 'high-performance' })", 'globalThis.__renderer(canvas)'); c = sub(c, 'const pm = new THREE.PMREMGenerator(this.renderer); this.scene.environment = pm.fromScene(new RoomEnvironment(), 0.04).texture;', ''); return sub(c, 'pm.dispose();', ''); },
  'render/thumbs.ts': () => `export function useRenderer(){} export const foodThumb = id => 'etel:' + id, churchThumb = id => 'templom:' + id, objectThumb = (id, c) => 'butor:' + id, portrait = s => 'arckep:' + s.id, openingThumb = (k, v, a, b) => 'nyilas:' + [k, v, a, b].join(':');`,
  'render/materials.ts': c => c.replace(/export function surfaceThumb\(p: string, color: string\) \{[^\n]*\n/, "export function surfaceThumb(p: string, color: string) { return 'felulet:' + p + ':' + color; }\n"),
  'render/simview.ts': () => `export class SimView { constructor(s, e) { this.stage = s; this.engine = e; this.map = new Map(); this.says = new Map(); this.chairs = new Map(); this.selected = null; this.view = 0; this.outside = false; this.smallTex = false; } get pickables() { return []; } people() { return []; } dispose() {}
    spot(s) { const l = this.engine.lot, S = l.size.d + 1, n = (l.levels ?? 1) > 1 ? Math.max(0, Math.min(l.levels - 1, Math.floor((s.position.z + 0.0001) / S))) : 0; return { x: s.position.x, y: n * 2.9 + (s.position.h ?? 0), z: s.position.z - n * S }; }
    update() { this.says.clear(); for (const l of this.engine.speech()) this.says.set(l.simId, l.text); this.map.clear(); for (const s of this.engine.present) { const v = this; this.map.set(s.id, { get pos() { return v.spot(s); } }); } }
    bubbleAt(id) { const s = this.engine.st.sims[id]; if (!s || s.location !== 'home') return null; const p = this.spot(s); return globalThis.__v3(p.x, p.y + 1.95001, p.z); } }`,
  'render/furniture.ts': c => c, 'render/studio.ts': c => { c = sub(c, 'this.model = createCharacter(2048);', 'this.model = globalThis.__figure();'); return sub(c, 'pick(id: string) { this.sculpt.part = id; this.glowT = id ? 1.6 : 0; this.showPart(); this.onPart(); }', 'pick(id: string) { this.sculpt.part = id; this.onPart(); }'); },
  'render/church.ts': () => `import * as THREE from 'three'; export function churchShell() { return { outer: new THREE.Group(), inner: new THREE.Group(), floor: new THREE.Group() }; }`,
  'ui/dom.ts': c => { c = sub(c, "s.className = 'ic';", "s.className = 'ic'; s.dataset.icon = n;"); return sub(c, 'if (!soundOn.v) return;', 'if (!soundOn.v) return; globalThis.__sound?.(kind);'); },
  // the C# side does not rename things in new saves (Save.cs says why), so the original must not do it here either
  'core/save.ts': c => { c = sub(c, 'CLOTH[RENAMED[i.id] ?? i.id] ? RENAMED[i.id] ?? i.id', 'from >= 6 && CLOTH[i.id] ? i.id : CLOTH[RENAMED[i.id] ?? i.id] ? RENAMED[i.id] ?? i.id'); return sub(c, 'a.hair.style = RENAMED[a.hair.style] ?? a.hair.style;', 'if (!(from >= 6 && HAIR[a.hair.style])) a.hair.style = RENAMED[a.hair.style] ?? a.hair.style;'); },
  'game.ts': c => sub(c, 'private loop = ', 'loop = '),
};
export async function openGame(o = {}) {
  const win = install(o), root = process.cwd(), req = createRequire(join(root, 'package.json')), { createServer } = await import(pathToFileURL(join(dirname(req.resolve('vite/package.json')), 'dist/node/index.js')).href);
  const THREE = await import(pathToFileURL(join(root, 'node_modules/three/build/three.module.js')).href);
  let now = 1000; Object.defineProperty(performance, 'now', { value: () => now, configurable: true, writable: true }); win.pass = ms => { now += ms; };
  globalThis.__v3 = (x, y, z) => new THREE.Vector3(x, y, z); globalThis.__figure = () => ({ root: new THREE.Group(), height: 1.7, setAppearance() {}, update() {} });
  globalThis.__renderer = canvas => ({ domElement: canvas, shadowMap: {}, setPixelRatio(r) { this.ratio = r; }, getPixelRatio() { return 1; }, setSize(w, h) { this.size = [w, h]; }, render(s, c) { c.updateMatrixWorld(); } });
  const plugin = { name: 'stubs', enforce: 'pre', transform(code, id) { const p = id.split('?')[0].replace(/\\/g, '/'); for (const k in EDITS) if (p.endsWith('/src/' + k)) return { code: EDITS[k](code), map: null }; } };
  const s = await createServer({ root, server: { middlewareMode: true, hmr: false, watch: null }, appType: 'custom', logLevel: 'error', configFile: false, plugins: [plugin] });
  const real = globalThis.fetch; globalThis.fetch = async (u, q) => (typeof u === 'string' && u.startsWith('/') ? new Response(readFileSync(join(root, u.split('?')[0]))) : real(u, q));
  return { win, THREE, load: p => s.ssrLoadModule(p), close: () => s.close() };
}
/** The same repeatable random numbers as Js.Rng. */
export const rng = seed => { let a = seed >>> 0; return () => { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; };
