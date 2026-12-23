// Loads the browser game's drawing code in Node with colour choices kept symbolic.
// Run with the browser game's folder as current directory. Nothing in that folder is changed: the few lines
// below are patched in memory only, and each patch fails loudly if the source line it expects is gone.
//
// Symbolic colours: slot(i) is a made-up colour that stands for "whatever the player picked for colour i".
// shade() of such a colour returns a new made-up colour and remembers how it was made, so after an object is
// built, formula(hex) tells exactly which slot a material follows and with which shade() steps. No guessing.
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { pathToFileURL } from 'node:url';

const swap = (code, id, from, to) => { if (!code.includes(from)) throw new Error(`${id}: expected source text is gone: ${from.slice(0, 80)}`); return code.replace(from, () => to); };
const PATCH = {
  '/core/util.ts': c => swap(c, 'util', 'export const shade = (h: string, k: number) => (', 'export const shade = (h: string, k: number): string => (globalThis as any).__art?.shade(h, k) ?? ('),
  // names for textures and kinds, so a finished material can be recognised
  '/render/materials.ts': c => swap(swap(c, 'materials', 'texCache.set(key, t); return t;', 't.name = key; texCache.set(key, t); return t;'), 'materials', 'mats.set(k, m); return m;\n}\nexport const lin', 'm.userData.kind = kind; m.userData.color = color; mats.set(k, m); return m;\n}\nexport const lin'),
  '/render/icons.ts': c => swap(c, 'icons', 'cache.set(k, t); return t; };', 't.name = k; cache.set(k, t); return t; };'),
  // the original keeps the first curtain colour for ever; here every colour gets its own
  '/render/furniture8.ts': c => swap(swap(c, 'furniture8', '(cu ??= (() =>', '(cu = (() =>'), 'furniture8', 'const t = new THREE.CanvasTexture(cv);', "const t = new THREE.CanvasTexture(cv); t.name = 'fuggony:' + col;"),
};
/** symbolic = false loads the same code with ordinary colours (for checking). */
export async function open(symbolic = true) {
  const anything = new Proxy(function () {}, { get: (_, k) => (k === Symbol.toPrimitive ? () => 0 : anything), set: () => true, apply: () => anything });
  globalThis.document = { createElement: () => ({ width: 0, height: 0, getContext: () => anything, style: {} }), createElementNS: () => ({ style: {} }) };
  const root = process.cwd(), req = createRequire(join(root, 'package.json'));
  const vite = await import(pathToFileURL(join(dirname(req.resolve('vite/package.json')), 'dist/node/index.js')).href), used = new Set();
  const plugin = { name: 'art', enforce: 'pre', transform(code, id) { const f = Object.keys(PATCH).find(k => id.split('?')[0].endsWith('/src' + k)); if (!f) return null; used.add(f); return PATCH[f](code.replace(/\r\n/g, '\n')); } };
  const s = await vite.createServer({ root, plugins: [plugin], server: { middlewareMode: true, hmr: false, ws: false, watch: null }, appType: 'custom', logLevel: 'error', configFile: false });
  const made = new Map(), byWay = new Map(); let n = 0;
  const token = (from, k) => { const way = from + '|' + k; let t = byWay.get(way); if (!t) { if (n > 0xffff) throw new Error('out of made-up colours'); t = '#0b' + (n++).toString(16).padStart(4, '0'); byWay.set(way, t); made.set(t, { from, k }); } return t; };
  globalThis.__art = symbolic ? { shade: (h, k) => (made.has(h) ? (k === 0 ? h : token(h, k)) : undefined) } : undefined;
  const slot = i => token('slot', i);
  const formula = hex => { const ks = []; let m = made.get(hex); if (!m) return null; while (m.from !== 'slot') { ks.unshift(m.k); m = made.get(m.from); } return { slot: m.k, shade: ks }; };
  const load = p => s.ssrLoadModule(p), render = await load('/src/render/furniture.ts'); await load('/src/render/church.ts');
  if (used.size !== Object.keys(PATCH).length) throw new Error('not every patch was used: ' + [...used]);
  return { load, furniture: render.furniture, Kit: render.Kit, slot, formula, req, close: () => s.close() };
}
