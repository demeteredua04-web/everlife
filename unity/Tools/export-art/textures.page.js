// Runs in the browser game's lab page (http://localhost:5188/lab.html), because drawing needs a real canvas:
//   const x = await import('http://127.0.0.1:5189/textures.page.js'); await x.run();  x.check(name, colours)
import { TEXTURES } from './textures.mjs';
export { TEXTURES };
const BASE = new URL('.', import.meta.url).href, at = p => import(location.origin + p);
export const M = { materials: await at('/src/render/materials.ts'), icons: await at('/src/render/icons.ts'), churchart: await at('/src/render/churchart.ts'), util: await at('/src/core/util.ts') };
/** Pixels of a canvas. The game keeps every canvas it has drawn, so its memory is given back at once; reload the page before playing. */
export function pixels(cv, free = true) { const w = cv.width, h = cv.height, d = cv.getContext('2d').getImageData(0, 0, w, h).data; if (free) cv.width = cv.height = 0; return { w, h, d }; }
const grey = v => '#' + v.toString(16).padStart(2, '0').repeat(3);
/** Draws the pattern in several greys and fits  pixel = A + M * colour  to every pixel (least squares). */
export function fit(t) {
  const L = [0, 36, 73, 109, 146, 182, 219, 255], mean = L.reduce((a, b) => a + b) / L.length, vv = 3 * L.reduce((s, v) => s + (v - mean) ** 2, 0); let w, h, avg, cov;
  for (const v of L) { const p = pixels(t.make(M, grey(v))); if (!avg) { ({ w, h } = p); avg = new Float64Array(w * h * 3); cov = new Float64Array(w * h); } for (let i = 0, n = w * h; i < n; i++) { if (p.d[i * 4 + 3] !== 255) throw new Error(t.name + ' is see-through'); for (let c = 0; c < 3; c++) { const x = p.d[i * 4 + c]; avg[i * 3 + c] += x / L.length; cov[i] += x * (v - mean); } } }
  const out = new Uint8Array(w * h * 4); for (let i = 0; i < w * h; i++) { const m = Math.max(0, Math.min(255, Math.round((cov[i] / vv) * 255))); out[i * 4 + 3] = m; for (let c = 0; c < 3; c++) out[i * 4 + c] = Math.max(0, Math.min(255, Math.round(avg[i * 3 + c] - (m / 255) * mean))); } return { w, h, d: out };
}
const post = async (path, p, ch, again = 3) => { let r; try { r = await send(path, p, ch); } catch (e) { if (!again) throw e; await new Promise(f => setTimeout(f, 1500)); return post(path, p, ch, again - 1); } if (!r.ok) throw new Error(path + ': ' + (await r.text())); return +(await r.text()); };
const send = (path, p, ch) => fetch(`${BASE}png?path=Textures/${path}.png&w=${p.w}&h=${p.h}&ch=${ch}`, { method: 'POST', body: p.d });
const drop = (p, ch) => { const d = new Uint8Array(p.w * p.h * ch); for (let i = 0; i < p.w * p.h; i++) for (let c = 0; c < ch; c++) d[i * ch + c] = p.d[i * 4 + c]; return { ...p, d }; };
/** Slopes of the fabric weave as a normal map. three.js bends the light by height difference per screen pixel, so there is no exact copy;
    this is the look when one texture pixel covers three screen pixels. */
function slopes(p, scale) { const { w, h, d } = p, o = new Uint8Array(w * h * 3), H = (x, y) => d[(((y + h) % h) * w + ((x + w) % w)) * 4] / 255; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const nx = (-(H(x + 1, y) - H(x - 1, y)) * scale) / 6, ny = ((H(x, y + 1) - H(x, y - 1)) * scale) / 6, l = Math.hypot(nx, ny, 1), i = (y * w + x) * 3; o[i] = Math.round((nx / l) * 127.5 + 127.5); o[i + 1] = Math.round((ny / l) * 127.5 + 127.5); o[i + 2] = Math.round((1 / l) * 127.5 + 127.5); } return { w, h, d: o }; }
export const kept = {};
export async function run(only = () => true) {
  const sizes = {};
  for (const t of TEXTURES) {
    if (!only(t.name)) continue;
    if (t.tint) { const p = (kept[t.name] = fit(t)); sizes[t.name] = await post(t.name, p, 4); }
    else { const p = pixels(t.make(M), false); /* a few drawings leave see-through pixels; the original ignores that, so only RGB is kept */ if (t.height) { sizes[t.name + '_normal'] = await post(t.name + '_normal', slopes(p, 0.6), 3); sizes[t.name] = await post(t.name, drop(p, 1), 1); } else sizes[t.name] = await post(t.name, drop(p, 3), 3); }
  }
  return sizes;
}
/** Compares the stored texture, tinted the way a shader does it, with the original drawing in the given colours. */
export function check(name, colours) {
  const t = TEXTURES.find(x => x.name === name), p = kept[name], hist = new Float64Array(256); let n = 0, sum = 0;
  for (const c of colours) {
    const o = pixels(t.make(M, c)), rgb = M.util.hexToRgb(c);
    for (let i = 0; i < o.w * o.h; i++) for (let k = 0; k < 3; k++) { const v = Math.round(p.d[i * 4 + k] + (p.d[i * 4 + 3] * rgb[k]) / 255), e = Math.abs(v - o.d[i * 4 + k]); hist[Math.min(255, e)]++; sum += e; n++; }
  }
  let max = 0; hist.forEach((v, i) => { if (v) max = i; }); let acc = 0, p999 = 0; for (let i = 0; i < 256; i++) { acc += hist[i]; if (acc >= n * 0.999) { p999 = i; break; } }
  return { name, max, mean: +(sum / n).toFixed(3), p999, over2: +((100 * hist.slice(3).reduce((a, b) => a + b, 0)) / n).toFixed(4) };
}

// ---- pictures of bodies and clothes: .webp -> .png ----
let gl;
/** The picture's own numbers. A 2d canvas would multiply colour by alpha and lose what is under see-through pixels, so it goes through
    WebGL with the settings three.js uses. */
function straight(src) {
  gl ??= new OffscreenCanvas(1, 1).getContext('webgl2'); const w = src.naturalWidth ?? src.width, h = src.naturalHeight ?? src.height, t = gl.createTexture(), f = gl.createFramebuffer(), d = new Uint8Array(w * h * 4);
  gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false); gl.pixelStorei(gl.UNPACK_COLORSPACE_CONVERSION_WEBGL, gl.NONE); gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
  gl.bindTexture(gl.TEXTURE_2D, t); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, src); gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0); gl.readPixels(0, 0, w, h, gl.RGBA, gl.UNSIGNED_BYTE, d);
  const e = gl.getError(); gl.deleteFramebuffer(f); gl.deleteTexture(t); if (e) throw new Error('webgl ' + e); return { w, h, d };
}
export const sha = async d => [...new Uint8Array(await crypto.subtle.digest('SHA-1', d))].map(b => b.toString(16).padStart(2, '0')).join('');
/** send = false only looks at the pictures again: sizes, see-through pixels and a checksum to compare with the files. */
export async function people(skip = 0, count = 1000, send = true) {
  const names = (await (await fetch(BASE + 'people.json')).json()).slice(skip, skip + count), out = {};
  for (const n of names) {
    const url = `/src/assets/people/${n}.webp`, img = new Image(); img.src = url; await img.decode(); const p = straight(img), bmp = await createImageBitmap(await (await fetch(url)).blob(), { premultiplyAlpha: 'none', colorSpaceConversion: 'none' }), q = straight(bmp); bmp.close();
    let differ = 0, clear = 0, hidden = 0, partly = 0; for (let i = 0; i < p.d.length; i += 4) { const a = p.d[i + 3]; for (let c = 0; c < 4; c++) if (p.d[i + c] !== q.d[i + c]) differ++; if (!a) { clear++; if (p.d[i] | p.d[i + 1] | p.d[i + 2]) hidden++; } else if (a < 255) partly++; }
    const ch = clear + partly ? 4 : 3; out[n] = { w: p.w, h: p.h, ch, differ, clear, hidden, partly, sha: await sha(p.d), bytes: send ? await post('people/' + n, ch === 4 ? p : drop(p, 3), ch) : 0 };
  }
  return out;
}
