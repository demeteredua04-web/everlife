// Writes Assets/Everlife/Textures/people/list.json and clothes/list.json: what every picture is and how the original uses it.
//   node Tools/export-art/lists.mjs
// Per picture: file, w, h, srgb, repeat, height as in art.json, and
//   use        "skin"  : painted over on a canvas (skin.ts), "colour": an ordinary coloured picture, "grey": brightness only (red channel),
//                        multiplied by the vertex colour; it is also the height picture of the material (materials.ts, tintMat)
//   bumpScale  strength of that height picture in the original
//   alphaRight the file is opaque and twice as wide as the picture: colour on the left, transparency as grey on the right
//   alpha      the file has a real alpha channel
//   unused     no code of the browser game shows it
import { mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { inflateSync } from 'node:zlib';
const root = join(dirname(fileURLToPath(import.meta.url)), '../..'), assets = join(root, 'Assets/Everlife'), dir = join(assets, 'Textures/people'), src = join(root, '../src');
const info = JSON.parse(readFileSync(join(src, 'assets/people/info.json'), 'utf8')), skin = readFileSync(join(src, 'render/people/skin.ts'), 'utf8');
if (!skin.includes("base = 'bor_' + (dark ? 's' : 'n') + (child ? 'f' : g)") || !skin.includes("image('bor_o' + g)")) throw new Error('skin.ts picks its pictures in another way now');
const raw = inflateSync(readFileSync(join(assets, 'Resources/people.bytes')).subarray(4)), meta = JSON.parse(raw.subarray(4, 4 + raw.readUInt32LE(0)).toString('utf8'));
const clothes = new Set(Object.values(meta.garments).flatMap(g => Object.values(g).flat().map(p => p.tex))), list = {};
for (const file of readdirSync(dir).filter(f => f.endsWith('.png')).sort()) {
  const n = file.slice(0, -4), b = readFileSync(join(dir, file)), w = b.readUInt32BE(16), h = b.readUInt32BE(20), e = { file, w, h, srgb: true, repeat: true, height: false, use: 'colour' };
  if (n.startsWith('bor_')) { e.use = 'skin'; if (!/^bor_[nso][fm]$/.test(n)) e.unused = true; }
  else if (!/^(szem|fog|szemuveg_\w+)$/.test(n)) {
    Object.assign(e, { srgb: false, height: true, use: 'grey', bumpScale: n.startsWith('szakall') ? 0.08 : n.startsWith('szemoldok') ? 0.7 : 0.9 });
    // the moustache is made of locks of hair, only the shape of its old piece is still used; the goatee is painted on the skin
    if (/^szakall_(bajusz|kecske)$/.test(n) || (!clothes.has(n) && !/^(szakall|szemoldok)/.test(n))) e.unused = true;
  }
  if (info[n]?.a || n === 'szakall_kecske') { e.alphaRight = true; if (w !== 2 * h && !/^(szakall|szem)/.test(n)) throw new Error('not twice as wide: ' + n); } if (b[25] === 6) e.alpha = true; list[n] = e;
}
const write = (to, l) => { mkdirSync(dirname(to), { recursive: true }); writeFileSync(to, l.length ? '{\n' + l.map(([k, v]) => JSON.stringify(k) + ':' + JSON.stringify(v)).join(',\n') + '\n}\n' : '{}\n'); };
write(join(dir, 'list.json'), Object.entries(list)); write(join(assets, 'Textures/clothes/list.json'), []); // every clothes picture is calculated or painted in C#
const L = Object.entries(list), names = f => L.filter(([, e]) => f(e)).map(([n]) => n); console.log(L.length, 'pictures;', ...['skin', 'colour', 'grey'].flatMap(u => [u, names(e => e.use === u).length])); console.log('alphaRight', names(e => e.alphaRight).join(' ')); console.log('alpha', names(e => e.alpha).join(' ')); console.log('unused', names(e => e.unused).join(' '));
