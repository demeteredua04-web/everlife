// Small lossless PNG writer. (Canvas.toBlob is no good for the tint textures: it multiplies colour by alpha and loses it.)
import { crc32, deflateSync } from 'node:zlib';
export function png(px, w, h, ch) {
  const row = w * ch, raw = Buffer.alloc((row + 1) * h), type = { 1: 0, 3: 2, 4: 6 }[ch]; if (!type && ch !== 1) throw new Error('channels'); if (px.length !== row * h) throw new Error('size');
  const line = Array.from({ length: 5 }, () => Buffer.alloc(row));
  for (let y = 0; y < h; y++) {
    let best = 0, low = Infinity;
    for (let f = 0; f < 5; f++) {
      let s = 0; const o = line[f];
      for (let i = 0; i < row; i++) { const v = px[y * row + i], a = i >= ch ? px[y * row + i - ch] : 0, b = y ? px[(y - 1) * row + i] : 0, c = y && i >= ch ? px[(y - 1) * row + i - ch] : 0; let p = 0; if (f === 1) p = a; else if (f === 2) p = b; else if (f === 3) p = (a + b) >> 1; else if (f === 4) { const q = a + b - c, A = Math.abs(q - a), B = Math.abs(q - b), C = Math.abs(q - c); p = A <= B && A <= C ? a : B <= C ? b : c; } const d = (v - p) & 255; o[i] = d; s += d < 128 ? d : 256 - d; }
      if (s < low) { low = s; best = f; }
    }
    raw[y * (row + 1)] = best; line[best].copy(raw, y * (row + 1) + 1);
  }
  const chunk = (t, d) => { const b = Buffer.alloc(12 + d.length); b.writeUInt32BE(d.length); b.write(t, 4); d.copy(b, 8); b.writeUInt32BE(crc32(b.subarray(4, 8 + d.length)), 8 + d.length); return b; };
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = type;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', deflateSync(raw, { level: 9, memLevel: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
