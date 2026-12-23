// Shared by the recorders: loads the original game, replaces chance and the clock with repeatable ones.
import { open } from '../ts.mjs';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname } from 'node:path'; import { gzipSync } from 'node:zlib';

export const NOW = 1750000000000;
export async function setup() {
  const ts = await open(), M = {};
  for (const [k, p] of Object.entries({ util: 'core/util', time: 'core/time', save: 'core/save', actions: 'data/actions', careers: 'data/careers', life: 'data/life', objects: 'data/objects', openings: 'data/openings', recipes: 'data/recipes', surfaces: 'data/surfaces', looks: 'data/looks', talk: 'data/talk', lot: 'world/lot', nav: 'world/nav', storey: 'world/storey', houses: 'world/houses', churches: 'world/churches', create: 'sim/create', rules: 'sim/rules', home: 'sim/home', wear: 'sim/churchwear', engine: 'sim/engine' })) M[k] = await ts.load(`/src/${p}.ts`);
  const chance = { calls: 0, r: Math.random };
  Math.random = () => { chance.calls++; return chance.r(); }; Date.now = () => NOW;
  /** Restarts chance from a seed; the call counter starts at zero. */
  M.seed = n => { chance.r = M.util.rng(n); chance.calls = 0; }; M.calls = () => chance.calls; M.chance = chance;
  /** How many ids uid() has given out so far (its counter cannot be reset from outside). */
  M.uids = () => { const c = { ...chance }; chance.r = () => 0; const u = M.util.uid('').slice(NOW.toString(36).length, -1); Object.assign(chance, c); return parseInt(u, 36) + 1; };
  /** Vite sometimes does not finish closing when several run at once; the program then ends by itself. */
  M.close = async () => { await Promise.race([ts.close(), new Promise(r => setTimeout(r, 3000))]); setTimeout(() => process.exit(), 1500).unref(); }; return M;
}
export function put(file, data) { mkdirSync(dirname(file), { recursive: true }); const t = typeof data === 'string' ? data : JSON.stringify(data); writeFileSync(file, file.endsWith('.gz') ? gzipSync(t) : t); }
export const clone = x => JSON.parse(JSON.stringify(x));
