// Streams the hair picture and the unpacked beard and brow pictures of the original game to standard output; CheckTexture.cs compares them.
// Usage (current directory = the browser game): node texture.mjs <folder with the exported PNGs> | texture.exe
import { readFileSync } from 'node:fs';
import { inflateSync } from 'node:zlib';
import { join } from 'node:path';
import { open } from '../ts.mjs';
// the pictures the game uses with tintMat 'haj' and 'szor'
const dir = process.argv[2], names = ['szakall_teljes', 'szakall_hosszu', ...Array.from({ length: 12 }, (_, i) => 'szemoldok' + (i + 1))];
function png(f) { // 8 bit RGB or RGBA, as export-art writes them; gives RGBA, top row first
  const b = readFileSync(f), w = b.readUInt32BE(16), h = b.readUInt32BE(20), ch = b[25] === 6 ? 4 : 3, z = []; if (b[24] !== 8 || (b[25] !== 2 && b[25] !== 6)) throw new Error('png ' + f);
  for (let p = 8; p < b.length; ) { const n = b.readUInt32BE(p); if (b.toString('latin1', p + 4, p + 8) === 'IDAT') z.push(b.subarray(p + 8, p + 8 + n)); p += n + 12; }
  const d = inflateSync(Buffer.concat(z)), row = w * ch, o = new Uint8Array(row * h), out = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) { const f = d[y * (row + 1)]; for (let i = 0; i < row; i++) { const a = i >= ch ? o[y * row + i - ch] : 0, u = y ? o[(y - 1) * row + i] : 0, c = y && i >= ch ? o[(y - 1) * row + i - ch] : 0, q = a + u - c, pa = Math.abs(q - a), pu = Math.abs(q - u), pc = Math.abs(q - c); o[y * row + i] = d[y * (row + 1) + 1 + i] + [0, a, u, (a + u) >> 1, pa <= pu && pa <= pc ? a : pu <= pc ? u : c][f]; } }
  for (let i = 0; i < w * h; i++) { for (let k = 0; k < 3; k++) out[i * 4 + k] = o[i * ch + k]; out[i * 4 + 3] = ch === 4 ? o[i * ch + 3] : 255; } return { w, h, d: out };
}
// just enough of a browser: a canvas that hands out empty pixels, or those of the picture drawn on it
globalThis.document = { createElement: () => { let p = null; return { width: 0, height: 0, getContext: () => ({ createImageData: (w, h) => ({ data: new Uint8ClampedArray(w * h * 4) }), drawImage: i => { p = i.px; }, getImageData: () => ({ data: p.d }) }) }; } };
globalThis.Image = class { set src(u) { const n = names.find(n => u.includes('/' + n + '.')); try { this.px = png(join(dir, n + '.png')); this.width = this.px.w; this.height = this.px.h; queueMicrotask(() => this.onload()); } catch (e) { queueMicrotask(() => this.onerror(e)); } } };
const ts = await open(), { hairMat } = await ts.load('/src/render/people/hair.ts'), D = await ts.load('/src/render/people/data.ts'), out = async b => { if (!process.stdout.write(b)) await new Promise(r => process.stdout.once('drain', r)); }, int = (...n) => { const b = Buffer.alloc(n.length * 4); n.forEach((v, i) => b.writeInt32LE(v, i * 4)); return b; };
const m = hairMat(); await out(int(m.map.image.width, m.map.image.height)); await out(m.map.image.data); await out(m.normalMap.image.data); await out(int(names.length));
for (const n of names) {
  const t = D.greyTex(n); await D.image(n).catch(() => { throw new Error('no picture ' + n); }); for (let i = 0; i < 50 && t.image.width === 1; i++) await new Promise(r => setTimeout(r, 1)); if (t.image.width === 1) throw new Error('not loaded ' + n);
  const p = png(join(dir, n + '.png')); // top row first
  await out(int(n.length)); await out(Buffer.from(n)); await out(int(p.w, p.h, t.image.width, t.image.height)); await out(p.d); await out(t.image.data);
}
await ts.close();
