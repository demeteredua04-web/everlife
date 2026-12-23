// Takes files from the lab page. Usage: node receive.mjs   (stop it when the export is done)
//  - listens on this computer only (127.0.0.1) and answers only the game's own page;
//  - writes only below Assets/Everlife/Models and Assets/Everlife/Textures, only .png, .json and .glb.
// GET  /textures.page.js, /textures.mjs            the scripts the page needs
// GET  /people.json                                names of the body and clothes pictures of the browser game
// POST /png?path=Textures/a/b.png&w=..&h=..&ch=..  raw pixels, saved as PNG
// POST /file?path=Models/a.json                    saved as it is
import { createServer } from 'node:http';
import { mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { png } from './png.mjs';
const here = dirname(fileURLToPath(import.meta.url)), assets = resolve(here, '../../Assets/Everlife'), roots = ['Models', 'Textures'].map(d => join(assets, d)), PORT = 5189, PAGE = 'http://localhost:5188', MAX = 64 << 20;
export function target(p) {
  if (!p || !/^(Models|Textures)(\/[A-Za-z0-9_-]+)*\/[A-Za-z0-9_-]+\.(png|json|glb)$/.test(p)) return null; // no "..", no drive, no backslash, no leading slash
  const f = resolve(assets, p); return roots.some(r => f.startsWith(r + sep)) ? f : null;
}
const server = createServer((q, a) => {
  const u = new URL(q.url, 'http://x'), end = (code, text, type = 'text/plain') => { a.writeHead(code, { 'Access-Control-Allow-Origin': PAGE, 'Access-Control-Allow-Headers': 'content-type', 'Content-Type': type, 'Cache-Control': 'no-store' }); a.end(text); };
  if (q.headers.host !== `127.0.0.1:${PORT}` || (q.headers.origin && q.headers.origin !== PAGE)) return end(403, 'not from here');
  if (q.method === 'OPTIONS') return end(204, '');
  if (q.method === 'GET' && ['/textures.page.js', '/textures.mjs'].includes(u.pathname)) return end(200, readFileSync(join(here, u.pathname.slice(1))), 'text/javascript');
  if (q.method === 'GET' && u.pathname === '/people.json') return end(200, JSON.stringify(readdirSync(resolve(here, '../../../src/assets/people')).filter(f => f.endsWith('.webp')).map(f => f.slice(0, -5))), 'application/json');
  if (q.method !== 'POST' || q.headers.origin !== PAGE) return end(405, 'no');
  const f = target(u.searchParams.get('path')); if (!f) return end(400, 'path not allowed');
  const parts = []; let n = 0; q.on('data', d => { n += d.length; if (n > MAX) { end(413, 'too big'); q.destroy(); } else parts.push(d); });
  q.on('end', () => { try { let b = Buffer.concat(parts); if (u.pathname === '/png') b = png(b, +u.searchParams.get('w'), +u.searchParams.get('h'), +u.searchParams.get('ch')); else if (u.pathname !== '/file') return end(404, 'no'); mkdirSync(dirname(f), { recursive: true }); writeFileSync(f, b); end(200, String(b.length)); } catch (e) { end(500, e.message); } });
});
if (process.argv[1] === fileURLToPath(import.meta.url)) server.listen(PORT, '127.0.0.1', () => console.log('ready on 127.0.0.1:' + PORT));
