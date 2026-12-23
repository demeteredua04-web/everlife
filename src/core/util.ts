export const clamp = (v: number, a = 0, b = 1) => (v < a ? a : v > b ? b : v);
export const lerp = (a: number, b: number, t: number) => a + (b - a) * t;
export const smooth = (a: number, b: number, v: number) => { const t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); };
export const pick = <T>(a: readonly T[], r: () => number = Math.random): T => a[Math.floor(r() * a.length)];
export const uid = (() => { let n = 0; return (p = 'x') => p + Date.now().toString(36) + (n++).toString(36) + Math.floor(Math.random() * 1296).toString(36); })();
/** Ismételhető véletlen (mulberry32). */
export function rng(seed: number) {
  let a = seed >>> 0;
  return () => { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}
export function hashStr(s: string) { let h = 2166136261; for (let i = 0; i < s.length; i++) h = Math.imul(h ^ s.charCodeAt(i), 16777619); return h >>> 0; }
export function hexToRgb(h: string): [number, number, number] { const n = parseInt(h.slice(1), 16); return [(n >> 16) & 255, (n >> 8) & 255, n & 255]; }
export function rgbToHex(r: number, g: number, b: number) { const c = (v: number) => Math.round(clamp(v, 0, 255)).toString(16).padStart(2, '0'); return '#' + c(r) + c(g) + c(b); }
export function mixHex(a: string, b: string, t: number) { const x = hexToRgb(a), y = hexToRgb(b); return rgbToHex(lerp(x[0], y[0], t), lerp(x[1], y[1], t), lerp(x[2], y[2], t)); }
export const shade = (h: string, k: number) => (k < 0 ? mixHex(h, '#000000', -k) : mixHex(h, '#ffffff', k));
export const fmt = (n: number) => Math.round(n).toLocaleString('hu-HU');
