// Lets the drawing code of the browser game run in Node: canvases and images exist but stay empty.
const nothing = () => {};
const ctx = canvas => new Proxy({ canvas }, { get: (o, k) => k in o ? o[k] : k === 'getImageData' ? (_x, _y, w, h) => ({ data: new Uint8ClampedArray(w * h * 4), width: w, height: h }) : k === 'createImageData' ? (w, h) => ({ data: new Uint8ClampedArray(w * h * 4), width: w, height: h }) : k === 'measureText' ? () => ({ width: 10 }) : /^create.*(Gradient|Pattern)$/.test(String(k)) ? () => ({ addColorStop: nothing, setTransform: nothing }) : nothing, set: (o, k, v) => { o[k] = v; return true; } });
const element = () => { const e = { width: 1, height: 1, style: {}, addEventListener: nothing, removeEventListener: nothing, setAttribute: nothing, toDataURL: () => 'data:,' }; const c = ctx(e); e.getContext = () => c; return e; };
globalThis.document ??= { createElement: element, createElementNS: element, addEventListener: nothing, querySelector: () => null };
globalThis.Image ??= class { set src(_v) {} };
globalThis.window ??= globalThis; globalThis.requestAnimationFrame ??= nothing;

/** mulberry32, the same numbers as Js.Rng in C#. */
export function rng(seed) { let a = seed >>> 0; return () => { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }
/** Seeds Math.random for the game's own code only: three.js also draws numbers for the ids of its objects, which has nothing to do with behaviour. */
const ids = rng(424242); export function seed(n) { const r = rng(n); Error.stackTraceLimit = 3; Math.random = () => /generateUUID/.test(new Error().stack) ? ids() : r(); return Math.random; }
