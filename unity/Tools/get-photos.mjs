// Fetches the photographed surfaces of the realistic look from Poly Haven (all CC0: free for any use, no credit needed) into Assets/Everlife/Resources/Photo.
//   node Tools/get-photos.mjs            shows what would be fetched and how big it is
//   node Tools/get-photos.mjs fetch      fetches it
import fs from 'node:fs'; import { resolve, dirname } from 'node:path'; import { fileURLToPath } from 'node:url';
const out = resolve(dirname(fileURLToPath(import.meta.url)), '../Assets/Everlife/Resources/Photo'), go = process.argv[2] === 'fetch';
/** our name (Unity/RealFinishes.cs) : Poly Haven's name */
const want = { wood: 'oak_veneer_01', fabric: 'rough_linen', plaster: 'painted_plaster_wall', paint: 'beige_wall_001', parquet: 'rectangular_parquet', planks: 'oak_wood_planks', herringbone: 'herringbone_parquet', carpet: 'curly_teddy_natural', marble: 'marble_01', concrete: 'concrete_floor_02', bricks: 'brick_wall_001', stones: 'plaster_stone_wall_01', paving: 'brick_pavement_02', gravel: 'gravel_floor', tiles: 'floor_tiles_06', rooftiles: 'clay_roof_tiles_02', leather: 'brown_leather', lawn: 'leafy_grass' };
let sum = 0; const jobs = [];
await Promise.all(Object.entries(want).map(async ([name, id]) => {
  const f = await (await fetch('https://api.polyhaven.com/files/' + id, { headers: { 'user-agent': 'game-asset-fetch' } })).json(), pick = k => f[k]?.['2k']?.jpg;
  for (const [end, x] of [['c', pick('Diffuse')], ['n', pick('nor_gl')], ['r', pick('Rough')]]) { if (!x) { console.log('missing: ' + id + ' ' + end); continue } sum += x.size; jobs.push({ to: `${out}/${name}_${end}.jpg`, ...x }) }
}));
console.log(`${jobs.length} pictures, ${(sum / 1e6).toFixed(0)} MB`); if (!go) process.exit();
fs.mkdirSync(out, { recursive: true }); const { createHash } = await import('node:crypto');
await Promise.all(Array.from({ length: 6 }, async () => { for (let j; (j = jobs.pop());) { if (fs.existsSync(j.to)) continue; const b = Buffer.from(await (await fetch(j.url, { headers: { 'user-agent': 'game-asset-fetch' } })).arrayBuffer()); if (createHash('md5').update(b).digest('hex') !== j.md5) throw new Error('damaged: ' + j.url); fs.writeFileSync(j.to, b) } }));
console.log('done');
