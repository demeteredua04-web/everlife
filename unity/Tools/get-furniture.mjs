// Fetches the detailed furniture we try out in the realistic look from Poly Haven (all CC0: free for any use, no credit needed).
//   node Tools/get-furniture.mjs <folder>            shows what would be fetched and how big it is
//   node Tools/get-furniture.mjs <folder> fetch      fetches it: one folder per model, glTF with 2k pictures
import fs from 'node:fs'; import { resolve, dirname, sep } from 'node:path'; import { createHash } from 'node:crypto';
const out = resolve(process.argv[2]), go = process.argv[3] === 'fetch', head = { headers: { 'user-agent': 'game-asset-fetch' } };
const want = 'Sofa_01,sofa_02,sofa_03,modern_arm_chair_01,mid_century_lounge_chair,ArmChair_01,Ottoman_01,GreenChair_01,Rockingchair_01,WoodenChair_01,dining_chair_02,bar_chair_round_01,dining_table,round_wooden_table_01,WoodenTable_01,wooden_picnic_table,coffee_table_round_01,modern_coffee_table_01,CoffeeTable_01,ClassicNightstand_01,modern_wooden_cabinet,drawer_cabinet,GothicBed_01,wooden_bookshelf_worn,electric_stove,Television_01,classic_laptop,Chandelier_01,modern_ceiling_lamp_01,desk_lamp_arm_01,potted_plant_01,potted_plant_02,potted_plant_04,ornate_mirror_01,ClassicConsole_01,side_table_01,chess_set,wicker_basket_01,mantel_clock_01,fancy_picture_frame_01'.split(',');
const jobs = []; let sum = 0;
await Promise.all(want.map(async id => {
  const f = await (await fetch('https://api.polyhaven.com/files/' + id, head)).json(), g = f.gltf?.['2k']?.gltf ?? f.gltf?.['1k']?.gltf; if (!g) { console.log('missing: ' + id); return }
  for (const [name, x] of [[id + '.gltf', g], ...Object.entries(g.include || {})]) { const to = resolve(out, id, name); if (!to.startsWith(resolve(out, id) + sep) || !/^https:\/\/dl\.polyhaven\.org\//.test(x.url)) throw new Error('unexpected: ' + name + ' ' + x.url); jobs.push({ to, url: x.url, md5: x.md5 }); sum += x.size }
}));
console.log(`${want.length} models, ${jobs.length} files, ${(sum / 1e6).toFixed(0)} MB`); if (!go) process.exit();
await Promise.all(Array.from({ length: 8 }, async () => { for (let j; (j = jobs.pop());) { if (fs.existsSync(j.to)) continue; const b = Buffer.from(await (await fetch(j.url, head)).arrayBuffer()); if (createHash('md5').update(b).digest('hex') !== j.md5) throw new Error('damaged: ' + j.url); fs.mkdirSync(dirname(j.to), { recursive: true }); fs.writeFileSync(j.to, b) } }));
console.log('done');
