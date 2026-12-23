// Writes shapes made by three.js 0.188 to a JSON file: node dump.mjs <out.json>   (current directory: ..)
import { createRequire } from 'node:module'; import { join, dirname } from 'node:path'; import { pathToFileURL } from 'node:url'; import { writeFileSync } from 'node:fs';
const req = createRequire(join(process.cwd(), 'package.json')), root = dirname(dirname(req.resolve('three')));
const THREE = await import(pathToFileURL(join(root, 'build/three.module.js')).href), { RoundedBoxGeometry } = await import(pathToFileURL(join(root, 'examples/jsm/geometries/RoundedBoxGeometry.js')).href);
let s = 12345; const rnd = () => ((s = (s * 1103515245 + 12345) & 0x7fffffff) / 0x7fffffff), rr = (a, b) => a + (b - a) * rnd(), ri = (a, b) => Math.floor(rr(a, b + 1)), PI = Math.PI;
const out = [], arr = a => (a ? Array.from(a.array) : null);
const add = (kind, args, g, extra) => out.push({ kind, args, ...extra, p: arr(g.attributes.position), n: arr(g.attributes.normal), u: arr(g.attributes.uv), i: g.index ? arr(g.index) : null });
for (const a of [[1, 2, 3], [0.1, 0.02, 7.5], [1e-3, 1, 1]]) add('box', a, new THREE.BoxGeometry(...a)); for (let i = 0; i < 6; i++) { const a = [rr(0.1, 2), rr(0.1, 2), rr(0.1, 2), ri(1, 4), ri(1, 4), ri(1, 4)]; add('box', a, new THREE.BoxGeometry(...a)); }
for (let i = 0; i < 30; i++) { const a = [rr(0.05, 2), rr(0.05, 2), rr(0.05, 2), i % 6, rr(0.004, 0.3)]; add('rbox', a, new RoundedBoxGeometry(...a)); }
for (let i = 0; i < 60; i++) { const a = [i % 5 == 0 ? 0 : rr(0.01, 1), i % 7 == 0 ? 0.0001 : i % 11 == 0 ? 0 : rr(0.01, 1), rr(0.05, 2), ri(3, 40), ri(1, 5), i % 3 == 0, i % 4 == 0 ? 0 : rr(-4, 4), i % 4 < 2 ? PI * 2 : rr(0.2, 6)]; add('cyl', a, new THREE.CylinderGeometry(...a)); }
for (let i = 0; i < 12; i++) { const a = [rr(0.05, 1), rr(0.05, 2), ri(3, 30), ri(1, 3), i % 2 == 0]; add('cone', a, new THREE.ConeGeometry(...a)); }
for (let i = 0; i < 40; i++) { const a = [rr(0.01, 2), ri(3, 40), ri(2, 24), i % 2 ? 0 : rr(0, 6), i % 2 ? PI * 2 : rr(0.3, 6), i % 3 ? 0 : rr(0.05, 1.5), i % 4 ? PI : rr(0.3, 1.5)]; add('sph', a, new THREE.SphereGeometry(...a)); }
add('sph', [1, 1, 1, 0, PI * 2, 0, PI], new THREE.SphereGeometry(1, 1, 1)); add('sph', [0.5, 20, 10, 0, PI * 2, 0, PI / 2], new THREE.SphereGeometry(0.5, 20, 10, 0, PI * 2, 0, PI / 2)); add('sph', [0.5, 20, 10, 0, PI * 2, PI / 2, PI / 2], new THREE.SphereGeometry(0.5, 20, 10, 0, PI * 2, PI / 2, PI / 2));
for (let i = 0; i < 20; i++) { const a = [rr(0.05, 2), rr(0.004, 0.3), ri(3, 16), ri(3, 60), i % 2 ? PI * 2 : rr(0.3, 6)]; add('tor', a, new THREE.TorusGeometry(...a)); }
for (let i = 0; i < 10; i++) { const a = [rr(0.1, 9), rr(0.1, 9), ri(1, 12), ri(1, 12)]; add('pla', a, new THREE.PlaneGeometry(...a)); }
for (let i = 0; i < 14; i++) { const a = [rr(0.05, 2), ri(1, 40), i % 2 ? 0 : rr(-3, 3), i % 2 ? PI * 2 : rr(0.3, 6)]; add('cir', a, new THREE.CircleGeometry(...a)); }
for (let i = 0; i < 10; i++) { const a = [rr(0.05, 1), rr(1.01, 2), ri(3, 56), ri(1, 4), i % 2 ? 0 : rr(-3, 3), i % 2 ? PI * 2 : rr(0.3, 6)]; add('rin', a, new THREE.RingGeometry(...a)); }
for (let i = 0; i < 10; i++) { const a = [rr(0.05, 1), rr(0, 2), ri(1, 8), ri(3, 20), ri(1, 4)]; add('cap', a, new THREE.CapsuleGeometry(...a)); }
for (let i = 0; i <= 7; i++) { const a = [rr(0.1, 3), i]; add('ico', a, new THREE.IcosahedronGeometry(...a)); }
for (let i = 0; i <= 4; i++) { const a = [rr(0.1, 3), i]; add('oct', a, new THREE.OctahedronGeometry(...a)); }
for (let i = 0; i < 16; i++) { const n = ri(2, 12), pts = Array.from({ length: n }, (_, k) => [i % 4 == 0 && k == n - 1 ? 0 : rr(0, 1), k * 0.1 + rr(0, 0.05)]); if (i == 5) pts.splice(1, 0, [...pts[0]]); const a = [ri(3, 40), i % 2 ? 0 : rr(-3, 3), i % 2 ? PI * 2 : rr(0.3, 7)]; add('lat', a, new THREE.LatheGeometry(pts.map(p => new THREE.Vector2(...p)), ...a), { pts }); }
for (let i = 0; i < 40; i++) {
  const n = i % 5 == 0 ? 2 : ri(3, 12), closed = i % 4 == 3 && n > 2, cc = closed && i % 8 == 3; let pts = Array.from({ length: n }, () => [rr(-1, 1), rr(-1, 1), rr(-1, 1)]); if (i % 6 == 1) pts = pts.map((p, k) => [0, k * 0.2, 0]); if (i % 6 == 2) pts = pts.map((p, k) => [k * 0.1, Math.sin(k), 0]); if (i == 9) pts[1] = [...pts[0]];
  const c = new THREE.CatmullRomCurve3(pts.map(p => new THREE.Vector3(...p)), closed), a = [ri(1, 60), rr(0.002, 0.2), ri(3, 12)], g = new THREE.TubeGeometry(c, ...a, cc);
  add('tub', a, g, { pts, closed, cc, at: [0, 0.013, 0.25, 0.5, 0.77, 1].map(u => [...c.getPoint(u).toArray(), ...c.getPointAt(u).toArray(), ...c.getTangent(u).toArray(), ...c.getTangentAt(u).toArray()]).flat() });
}
// polygons: stars, circles, L shapes, random simple outlines, both windings, with and without holes, repeated end points
const circ = (x, y, r, n, cw) => { const l = Array.from({ length: n }, (_, k) => [x + r * Math.cos((k / n) * PI * 2), y + r * Math.sin((k / n) * PI * 2)]); return cw ? l.reverse() : l; };
const polys = [];
for (let i = 0; i < 60; i++) {
  const n = i % 6 == 5 ? ri(90, 140) : ri(3, 40), o = Array.from({ length: n }, (_, k) => { const a = (k / n) * PI * 2, r = i % 3 == 0 ? 2 : rr(1.2, 2.2); return [r * Math.cos(a), r * Math.sin(a)]; }); if (i % 2) o.reverse(); if (i % 7 == 0) o.push([...o[0]]); if (i % 9 == 1) o.splice(1, 0, [...o[1]]);
  const h = []; if (n > 8 && i % 4) { h.push(circ(-0.35, 0.1, rr(0.05, 0.3), ri(3, 24), i % 5 == 0)); if (i % 4 > 1) h.push(circ(0.4, 0.1, rr(0.05, 0.3), ri(3, 24), i % 3 == 0)); if (i % 4 > 2) h.push([[-0.1, -0.6], [0.2, -0.6], [0.2, -0.4], [-0.1, -0.4]]); } polys.push([o, h]);
}
const rect = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]]; polys.push([rect(0, 0, 1, 1), []], [[[0, 0], [2, 0], [2, 1], [1, 1], [1, 2], [0, 2]], []], [rect(0, 0, 4, 3), [rect(0.5, 0.5, 1, 1), rect(1.5, 0.5, 2, 1), rect(0.5, 1.5, 1, 2), rect(2.5, 1.5, 3.5, 2.8)]], [rect(0, 0, 4, 3), [rect(1, 0, 2, 2)]], [[[0, 0], [1, 0], [2, 0], [2, 1], [1, 1], [0, 1]], []], [rect(-0.5, 0, 0.5, 2.1), [rect(-0.4, 0, 0.4, 2)]]);
polys.forEach(([o, h], i) => {
  const mk = () => { const s = new THREE.Shape(o.map(p => new THREE.Vector2(...p))); for (const x of h) s.holes.push(new THREE.Path(x.map(p => new THREE.Vector2(...p)))); return s; };
  add('sha', [], new THREE.ShapeGeometry(mk()), { o, h }); const d = rr(0.01, 1); add('ext', [d, false, 0, 0, 0], new THREE.ExtrudeGeometry(mk(), { depth: d, bevelEnabled: false }), { o, h });
  const a = [d, true, rr(0.005, 0.1), rr(0.005, 0.05), (i % 5) + (i % 10 ? 1 : 0)]; add('ext', a, new THREE.ExtrudeGeometry(mk(), { depth: a[0], bevelEnabled: true, bevelThickness: a[2], bevelSize: a[3], bevelSegments: a[4] }), { o, h });
});
add('ext', [0.5, true, 0.2, 0.1, 3], new THREE.ExtrudeGeometry(new THREE.Shape(rect(0, 0, 1, 1).map(p => new THREE.Vector2(...p))), { depth: 0.5 }), { o: rect(0, 0, 1, 1), h: [] });
writeFileSync(process.argv[2], JSON.stringify(out)); console.log('shapes ' + out.length);
