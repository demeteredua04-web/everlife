// Loads modules of the browser game in Node, so results can be compared with the C# version.
// Run with the browser game's folder as the current directory. Example:
//   import { open } from './ts.mjs'; const ts = await open(); const { shape } = await ts.load('/src/render/people/shape.ts');
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { readFileSync } from 'node:fs';
export async function open() {
  const root = process.cwd(), req = createRequire(join(root, 'package.json'));
  const { createServer } = await import(pathToFileURL(join(dirname(req.resolve('vite/package.json')), 'dist/node/index.js')).href);
  const s = await createServer({ root, server: { middlewareMode: true, hmr: false, watch: null }, appType: 'custom', logLevel: 'error', configFile: false });
  const real = globalThis.fetch; globalThis.fetch = async (u, o) => (typeof u === 'string' && u.startsWith('/') ? new Response(readFileSync(join(root, u.split('?')[0]))) : real(u, o));
  return { load: p => s.ssrLoadModule(p), close: () => s.close() };
}
