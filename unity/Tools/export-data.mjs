// Writes the browser game's tables into Assets/Everlife/Resources/everlife-data.json.
// Usage, from the browser game's folder: node <this file> <output file>
import { writeFileSync, mkdirSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { pathToFileURL } from 'node:url';
const root = process.cwd(), req = createRequire(join(root, 'package.json'));
const { createServer } = await import(pathToFileURL(join(dirname(req.resolve('vite/package.json')), 'dist/node/index.js')).href);
const s = await createServer({ root, server: { middlewareMode: true }, appType: 'custom', logLevel: 'error', configFile: false });
const out = {};
for (const m of ['actions', 'careers', 'life', 'looks', 'objects', 'openings', 'recipes', 'sizes', 'surfaces', 'wardrobe']) for (const [k, v] of Object.entries(await s.ssrLoadModule(`/src/data/${m}.ts`))) if (typeof v !== 'function') out[k] = v;
const H = await s.ssrLoadModule('/src/world/houses.ts'), C = await s.ssrLoadModule('/src/world/churches.ts');
out.HOUSES = H.HOUSES.map(h => ({ ...h, lot: h.make() })); out.CHURCHES = C.CHURCHES.map(c => ({ ...c, lot: c.make() })); out.START_MONEY = H.START_MONEY;
// these can be rebuilt from the lists
for (const k of ['CAREER', 'TRAIT', 'OBJ', 'DOOR', 'WINDOW', 'RECIPE', 'CLOTH', 'HAIR', 'PART', 'SEWN_CLOTHES', 'ALL', 'GROWN']) delete out[k];
const json = JSON.stringify(out, (_, v) => (v instanceof Set ? [...v] : v)); mkdirSync(dirname(process.argv[2]), { recursive: true }); writeFileSync(process.argv[2], json);
console.log(`${Object.keys(out).length} tables, ${(json.length / 1024).toFixed(0)} KB`); await s.close();
