/** Az emberek alapadatai: test, célformák, ruhák, hajak, képek (MakeHuman CC0 anyagokból, lásd tools/bake-people.mjs). */
import * as THREE from 'three';
import { unzlibSync } from 'three/examples/jsm/libs/fflate.module.js';
import binUrl from '../../assets/people/people.bin?url';
import INFO from '../../assets/people/info.json';

const urls = import.meta.glob('../../assets/people/*.webp', { eager: true, query: '?url', import: 'default' }) as Record<string, string>;
const texUrl: Record<string, string> = {}; for (const k in urls) texUrl[k.replace(/^.*\/|\.webp$/g, '')] = urls[k];
type Arr = Uint8Array | Uint16Array | Int16Array;
export interface PieceRef { k: string; sc: ([number, number, number] | null)[]; tex: string }
interface Meta { arr: Record<string, [number, number, 'b' | 'u' | 'i', number]>; garments: Record<string, Record<string, PieceRef[]>>; hair: Record<string, PieceRef>; extra: Record<string, PieceRef>; targets: string[]; joints: Record<string, number[]>; N: number }
let raw: Uint8Array, head = 0; export let META: Meta; const cache = new Map<string, Arr>();
export let ready = false; let loading: Promise<void> | null = null;
export function loadPeople(): Promise<void> {
  return (loading ??= (async () => {
    let b: Uint8Array; if (binUrl.startsWith('data:')) { const s = atob(binUrl.slice(binUrl.indexOf(',') + 1)); b = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) b[i] = s.charCodeAt(i); } else b = new Uint8Array(await (await fetch(binUrl)).arrayBuffer());
    raw = unzlibSync(b.subarray(4), { out: new Uint8Array(new DataView(b.buffer, b.byteOffset).getUint32(0, true)) }) as Uint8Array; const n = new DataView(raw.buffer, raw.byteOffset).getUint32(0, true); META = JSON.parse(new TextDecoder().decode(raw.subarray(4, 4 + n))); head = 4 + n; ready = true;
  })());
}
export const has = (k: string) => k in META.arr;
export function arr<T extends Arr = Int16Array>(k: string): T {
  let a = cache.get(k); if (a) return a as T; const m = META.arr[k]; if (!m) throw new Error('hiányzó adat: ' + k); const [o, n, t, st] = m; if (t === 'b') a = raw.slice(head + o, head + o + n); else { const u = t === 'u' ? new Uint16Array(n) : new Int16Array(n); for (let i = 0; i < n; i++) u[i] = (raw[head + o + i] | (raw[head + o + n + i] << 8)) + (i >= st ? u[i - st] : 0); a = u; } cache.set(k, a); return a as T;
}

// ---- képek ----
const imgs = new Map<string, Promise<HTMLImageElement>>(); let pending = 0; const waiters: (() => void)[] = [];
export const image = (n: string) => { let p = imgs.get(n); if (!p) { p = new Promise((ok, no) => { const i = new Image(); i.onload = () => ok(i); i.onerror = () => { console.warn('kép hiányzik', n); no(new Error(n)); }; i.src = texUrl[n]; }); imgs.set(n, p); } return p; };
/** Számolja a folyamatban lévő képbetöltéseket, hogy az arcképek csak készen készüljenek el. */
export function track<T>(p: Promise<T>): Promise<T> { pending++; const d = () => { if (--pending === 0) for (const w of waiters.splice(0)) w(); }; p.then(d, d); return p; }
export const idle = () => pending === 0; export const whenIdle = () => new Promise<void>(r => (pending ? waiters.push(r) : r()));
export const texInfo = (n: string) => (INFO as Record<string, { a?: number; c?: number; mean?: number[] }>)[n] ?? {};
const texs = new Map<string, THREE.Texture>();
/** Szürkeárnyalatos (átszínezhető) kép; az átlátszóság a zöld csatornában van. */
export function greyTex(n: string): THREE.Texture {
  let t = texs.get(n); if (t) return t; const inf = texInfo(n), ch = inf.a ? 2 : 1, tex = new THREE.DataTexture(new Uint8Array(inf.a ? [150, 0] : [200]), 1, 1, inf.a ? THREE.RGFormat : THREE.RedFormat); tex.wrapS = tex.wrapT = THREE.RepeatWrapping; tex.magFilter = THREE.LinearFilter; tex.minFilter = THREE.LinearMipmapLinearFilter; tex.generateMipmaps = true; tex.anisotropy = 4; tex.unpackAlignment = 1; tex.needsUpdate = true; texs.set(n, t = tex);
  void track(image(n).then(i => { const W = i.width, h = i.height, w = inf.a ? W / 2 : W, c = document.createElement('canvas'); c.width = W; c.height = h; const g = c.getContext('2d', { willReadFrequently: true })!; g.drawImage(i, 0, 0); const d = g.getImageData(0, 0, W, h).data, o = new Uint8Array(w * h * ch); for (let y = 0; y < h; y++) { const yy = h - 1 - y; for (let x = 0; x < w; x++) { const q = (y * w + x) * ch; o[q] = d[(yy * W + x) * 4]; if (ch === 2) o[q + 1] = d[(yy * W + x + w) * 4]; } } if (ch === 2) spread(o, w, h); imgs.delete(n); c.width = c.height = 1; tex.dispose(); tex.image = { data: o, width: w, height: h } as never; tex.needsUpdate = true; })).catch(e => console.warn("kép", n, e)); return t;
}
/** A távoli nézetben se kopjon ki a haj: az átlátszóságot kicsit erősítjük. */
function spread(o: Uint8Array, w: number, h: number) { for (let i = 1; i < w * h * 2; i += 2) o[i] = Math.min(255, o[i] * 1.12); }
const canvasTex = (c: HTMLCanvasElement) => { const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; t.wrapS = t.wrapT = THREE.RepeatWrapping; return t; };
export function colorTex(n: string, paint?: (g: CanvasRenderingContext2D, w: number, h: number) => void, key = ''): THREE.Texture {
  const k = n + key; let t = texs.get(k); if (t) return t; const c = document.createElement('canvas'); c.width = c.height = 8; const g0 = c.getContext('2d')!; g0.fillStyle = '#cfc4bb'; g0.fillRect(0, 0, 8, 8); const tex = canvasTex(c); texs.set(k, t = tex);
  void track(image(n).then(i => { const a = texInfo(n).a, w = a ? i.width / 2 : i.width, q = document.createElement('canvas'); q.width = w; q.height = i.height; const g = q.getContext('2d', { willReadFrequently: true })!; g.drawImage(i, 0, 0); if (a) { const al = document.createElement('canvas'); al.width = w; al.height = i.height; const ag = al.getContext('2d', { willReadFrequently: true })!; ag.drawImage(i, -w, 0); const A = ag.getImageData(0, 0, w, i.height).data, I = g.getImageData(0, 0, w, i.height); for (let p = 0; p < A.length; p += 4) I.data[p + 3] = A[p]; g.putImageData(I, 0, 0); } paint?.(g, w, i.height); tex.dispose(); tex.image = q; tex.needsUpdate = true; })).catch(e => console.warn("kép", n, e)); return t;
}
export { canvasTex };
