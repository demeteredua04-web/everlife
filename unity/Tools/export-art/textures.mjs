// Every texture of the static art, shared by the page that draws them and by the script that writes art.json.
//
// Two sorts:
//  plain: an ordinary picture, ready to use.
//  tint : the pattern follows one colour the player picks. Every step of the original drawing is "keep this much of what is
//         there, add that much of something else", so each finished pixel is  A + M * colour  (per channel, on 0..255 sRGB
//         values). The file holds A in RGB and M in alpha. It is data, not a picture: import it without sRGB conversion.
export const PATTERNS = ['parketta', 'halszalka', 'kockaparketta', 'szelesdeszka', 'deszka', 'sugaras', 'fonott', 'csempe', 'nagylap', 'sakktabla', 'hatszog', 'mozaik', 'mintascsempe', 'halpikkely', 'csillagcsempe', 'terrazzo', 'marvany', 'beton', 'terko', 'termesko', 'tegla', 'kavics', 'padlotegla', 'szonyegpadlo', 'kockas', 'pottyos', 'csikos', 'fesupadlo', 'sima', 'vakolat', 'szelescsik', 'mintas', 'viragos', 'damaszt', 'indas', 'csillagos', 'mertani', 'rozsas', 'madaras', 'nepi', 'felhos', 'akvarell', 'fa', 'lamberia', 'gerenda', 'kazettasfa', 'lecfal', 'metro', 'meszelttegla', 'kotomb', 'cserep', 'hodfarku', 'pala', 'zsindely', 'lemez', 'nad', 'zoldteto'];
const ICONS = ['krisztus', 'szuzanya', 'miklos', 'istvan', 'erzsebet', 'mihaly'];
const plain = (name, make, o = {}) => ({ name, make, tint: false, srgb: true, repeat: false, ...o }), tint = (name, make, o = {}) => ({ name, make, tint: true, srgb: false, repeat: true, ...o });
/** make(M, colour) returns the canvas; M = the game's modules { materials, icons, churchart, util }. */
export const TEXTURES = [
  ...PATTERNS.map(p => tint('surface/' + p, (M, c) => M.materials.surfaceTexture(p, c).image, { metres: 2 })),
  plain('surface/wood', M => M.materials.woodTex().image, { repeat: true }),
  plain('surface/fabric', M => M.materials.fabricBump().image, { repeat: true, srgb: false, height: true }),
  ...ICONS.map(i => plain('icon/' + i, M => M.icons.iconTexture(i).image)),
  tint('church/inda', (M, c) => M.churchart.art.vine(c).map.image), tint('church/inda_vilagos', (M, c) => M.churchart.art.vine(c, '#cfa44c').map.image),
  tint('church/futo', (M, c) => M.churchart.art.carpet(c).map.image), tint('church/uvegablak', (M, c) => M.icons.stainedMaterial(c).map.image, { repeat: false }),
  // the altar curtain is drawn inside furniture8.ts, which keeps the first colour it was asked for, so it is repeated here
  tint('church/fuggony', (M, c) => { const cv = document.createElement('canvas'); cv.width = 256; cv.height = 8; const x = cv.getContext('2d'); for (let i = 0; i < 256; i++) { x.fillStyle = M.util.shade(c, Math.sin(i * 0.2) * 0.28); x.fillRect(i, 0, 1, 8); } return cv; }),
  ...[['mozaik', a => a.mosaic()], ['kazetta', a => a.coffer()], ['kupola_kat', a => a.dome(false)], ['kupola_ort', a => a.dome(true)], ['apszis_kat', a => a.apse(false)], ['apszis_ort', a => a.apse(true)], ['lunetta', a => a.lunette()], ['vacsora', a => a.supper()], ['felajanlas', a => a.offering()], ['sor_unnep', a => a.row('unnep')], ['sor_apostol', a => a.row('apostol')], ['sor_profeta', a => a.row('profeta')],
    ['rozsa_kat', a => a.floorRose('#8a3a34', '#c9a36a', '#f1ece0')], ['rozsa_ort', a => a.floorRose('#7a2f35', '#2f5f56', '#efe6d6')]].map(([n, f]) => plain('church/' + n, M => f(M.churchart.art).map.image, { repeat: true })),
];
/** From the name the game's code gave a texture (see load.mjs) to ours, and the colour it is tinted with. */
export function byKey(key) {
  const c = key.match(/#[0-9a-f]{6}/g) ?? [], k = key.replace(/#[0-9a-f]{6}/g, '#'); let m;
  if (key === 'wood' || key === 'fabric') return { name: 'surface/' + key };
  if ((m = k.match(/^s:(\w+):#$/))) return { name: 'surface/' + m[1], tint: c[0] };
  if ((m = k.match(/^i:(\w+)$/))) return { name: 'icon/' + m[1] };
  if (k === 't:inda##') return { name: c[1] === '#d2a243' ? 'church/inda' : c[1] === '#cfa44c' ? 'church/inda_vilagos' : fail(key), tint: c[0] };
  if (k === 't:futo#') return { name: 'church/futo', tint: c[0] };
  if (k === 'u:#') return { name: 'church/uvegablak', tint: c[0] };
  if (k === 'fuggony:#') return { name: 'church/fuggony', tint: c[0] };
  if (k === 't:rozsa##') return { name: c[0] === '#8a3a34' ? 'church/rozsa_kat' : c[0] === '#7a2f35' ? 'church/rozsa_ort' : fail(key) };
  if ((m = k.match(/^t:(kupola|apszis)(true|false)$/))) return { name: `church/${m[1]}_${m[2] === 'true' ? 'ort' : 'kat'}` };
  if ((m = k.match(/^t:sor(unnep|apostol|profeta)12$/))) return { name: 'church/sor_' + m[1] };
  if ((m = k.match(/^t:(\w+)$/))) return { name: 'church/' + m[1] };
  return fail(key);
}
function fail(key) { throw new Error('unknown texture ' + key); }
