// Drives the original Stage with a scripted series of camera moves and writes what it did, plus the light of every quarter hour.
// Usage (in the browser game's folder): node .../camera.mjs <out.json>
import { writeFileSync } from 'node:fs';
import { openGame, rng } from './original.mjs';
const O = await openGame(), { Stage } = await O.load('/src/render/stage.ts'), S = new Stage(O.win.view), r = rng(77), R = (a, b) => a + (b - a) * r(), ops = [], out = [];
const eye = { x0: 8.7, x1: 23.3, z0: 8.8, z1: 35.2, posts: [[11, 14], [21, 14], [11, 24], [21, 24]] };
const act = (n, ...a) => {
  if (n === 'resize') { O.win.view._w = a[0]; O.win.view._h = a[1]; S.resize(); } else if (n === 'eye') S.setEye(a[0] ? eye : null, a[1], a[2], a[3], a[4]); else if (n === 'lift') { S.lift = a[0]; S.side = a[1]; } else if (n === 'update') { S.update(a[0]); S.render(); } else S[n](...a);
  ops.push({ n, a }); const p = S.camera.position, y = S.rayAt(333, 222).direction.clone(), y2 = S.rayAt(900, 500).direction.clone(), g = S.ground(700, 600, 0.4), q = S.screen(new S.target.constructor(9, 1, 8));
  out.push([S.target.x, S.target.y, S.target.z, S.yaw, S.pitch, S.dist, S.closeUp, S.camera.fov, p.x, p.y, p.z, y.x, y.y, y.z, y2.x, y2.y, y2.z, g ? g.x : 0, g ? g.z : 0, q.ok ? q.x : 0, q.ok ? q.y : 0]);
};
act('resize', 1280, 720); act('frame', 26, 24); act('update', 0.016);
for (let i = 0; i < 1500; i++) {
  const k = Math.floor(r() * 16), z = R(-60, 60), w = R(-60, 60);
  if (k < 2) act('rotate', z, w); else if (k < 4) act('pan', z * 3, w * 3); else if (k < 6) act('zoom', Math.exp(R(-0.4, 0.4))); else if (k === 6) act('turn', R(-1, 1)); else if (k === 7) act('focus', R(0, 26), R(0, 6), R(0, 24), ...(r() < 0.5 ? [R(3, 30)] : [])); else if (k === 8) act('follow', R(0, 26), R(0, 24));
  else if (k === 9 && r() < 0.3) act('topView'); else if (k === 10 && r() < 0.3) act('lift', r() < 0.5 ? 0 : R(50, 400), r() < 0.5 ? 0 : R(-84, 300)); else if (k === 11 && r() < 0.25) { const e = r() < 0.6 ? 1 : 0; act('eye', e, 16, 31.5, 0, -0.1); if (!e) act('frame', 32, 40); } else if (k === 12 && r() < 0.2) act('resize', ...[[1280, 720], [844, 390], [768, 1024]][Math.floor(r() * 3)]); else if (k === 13 && r() < 0.2 && !S.eye) act(['wide', 'facade', 'toLevel'][Math.floor(r() * 3)], 2.9);
  act('update', R(0.004, 0.1));
}
const light = []; S.setEye(null);
for (const e of [0, 1]) { S.bounds = { w: 26, d: 24 }; S.eye = e ? eye : null; for (let q = 0; q < 96; q++) { S.setTime(q / 4); const c = x => [x.r, x.g, x.b], s = S.sun; light.push([...c(S.scene.background), ...c(s.color), s.intensity, s.position.x, s.position.y, s.position.z, s.target.position.x, s.target.position.z, s.shadow.camera.right, ...c(S.hemi.color), S.hemi.intensity, S.scene.environmentIntensity, S.night, S.dark]); } }
S.eye = null; S.lampSpots = Array.from({ length: 25 }, () => ({ pos: new S.target.constructor(R(0, 26), R(1, 5), R(0, 24)), color: '#ffd9a0', power: R(1, 9) })); S.setTime(22); S.update(0.02);
const lamps = { spots: S.lampSpots.map(l => [l.pos.x, l.pos.y, l.pos.z, l.power]), target: S.target.toArray(), lit: S.lamps.map(l => [l.position.x, l.position.y, l.position.z, l.intensity]) };
writeFileSync(process.argv[2], JSON.stringify({ ops, out, light, lamps })); console.log('camera steps', ops.length, 'light rows', light.length); await O.close(); process.exit(0);
