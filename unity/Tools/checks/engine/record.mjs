// Plays the scenarios with the original engine. Current directory = the browser game.
// Usage: node record.mjs <output folder> [--only name,name] [--part i/n] [--more N] [--cover] [--trace name:from:to]...
import { setup, put } from './lib.mjs'; import { Run } from './play.mjs'; import { SCENARIOS, invented } from './scenarios.mjs'; import { startCover } from './cover.mjs';
const [out, ...a] = process.argv.slice(2), only = a.includes('--only') ? a[a.indexOf('--only') + 1].split(',') : null, traces = {}; a.forEach((x, i) => { if (x === '--trace') { const [n, f, t] = a[i + 1].split(':'); traces[n] = [+f, +t]; } });
const cover = a.includes('--cover') ? await startCover() : null, [part, parts] = a.includes('--part') ? a[a.indexOf('--part') + 1].split('/').map(Number) : [0, 1], M = await setup(); let n = 0, k = 0; const more = a.includes('--more') ? +a[a.indexOf('--more') + 1] : 0; for (let i = 1; i <= Math.max(more, ...Object.keys(traces).map(t => +(t.match(/^more-(\d+)$/)?.[1] ?? 0))); i++) SCENARIOS['more-' + i] = invented(i);
for (const [name, { seed, f }] of Object.entries(SCENARIOS)) {
  const trace = traces[name]; if (k++ % parts !== part || only && !only.includes(name) || (Object.keys(traces).length && !trace)) continue; const t = performance.now(); M.seed(seed * 7919);
  try { const r = f(M, (st, o) => new Run(M, name, seed, st, { ...o, trace })); const d = r.done(); put(`${out}/${name}${trace ? '.trace' : ''}.json.gz`, d); n++; console.log(`${name}: ${d.steps} steps, day ${r.st.time.day}, ${d.events.length} messages, ${d.line.filter(x => x[0] === 'o').length} orders, ${d.line.filter(x => x[0] === 'c').length} snapshots, ${((performance.now() - t) / 1000).toFixed(1)} s`); } catch (e) { console.log(`${name}: THE ORIGINAL FAILED: ${e.stack.split('\n').slice(0, 6).join('\n')}`); process.exitCode = 2; }
}
if (cover) await cover(`${out}/${part}.cover`); await M.close(); console.log(n + ' scenarios recorded');
