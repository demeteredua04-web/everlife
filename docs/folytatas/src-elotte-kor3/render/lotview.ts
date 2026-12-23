import * as THREE from 'three';
import type { Lot, PlacedObject, Wall } from '../core/types';
import { rng, shade } from '../core/util';
import { OBJ } from '../data/objects';
import { center, dims, DIRS, findRooms, idx, inLot, parseWall, WALL_H, wallKey } from '../world/lot';
import { furniture } from './furniture';
import { material, surfaceMaterial } from './materials';
import { DOOR, noLeaf, WINDOW } from '../data/openings';
import { stainedMaterial } from './icons';
import type { Stage } from './stage';

export type WallMode = 'fel' | 'kivagott' | 'le';
const T = 0.07; // fal fél vastagsága
const LOW = 0.34;

class Batch {
  m = new Map<THREE.Material, { p: number[]; n: number[]; u: number[] }>();
  /** négyszög: a,b,c,d körbejárva; uv a világ-koordinátákból */
  quad(mat: THREE.Material, a: number[], b: number[], c: number[], d: number[], n: number[], uv: number[][]) {
    let e = this.m.get(mat); if (!e) this.m.set(mat, (e = { p: [], n: [], u: [] }));
    for (const i of [0, 1, 2, 0, 2, 3]) { e.p.push(...[a, b, c, d][i]); e.n.push(...n); e.u.push(...uv[i]); }
  }
  build(parent: THREE.Group, cast: boolean) {
    for (const [mat, e] of this.m) { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(e.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(e.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(e.u, 2)); const m = new THREE.Mesh(g, mat); m.castShadow = cast; m.receiveShadow = true; parent.add(m); }
  }
}

type DoorPart = { g: THREE.Group; turn?: number; slide?: number; x?: number };
interface OpenKit { seg: (a: number, c: number, y0: number, y1: number, ends?: boolean) => void; box: (mat: THREE.Material, a: number, c: number, y0: number, y1: number, th: number, off?: number) => THREE.Mesh; at: (u: number, y: number, n: number) => number[]; u0: number; u1: number; mA: THREE.Material; mB: THREE.Material; b: Batch; nA: number[]; nB: number[]; base: number }
interface LeafKit { put: (g: THREE.BufferGeometry, m: THREE.Material, x?: number, y?: number, z?: number, r?: [number, number, number], par?: THREE.Object3D) => THREE.Mesh; bx: (m: THREE.Material, w: number, h: number, d: number, x: number, y: number, z: number, par?: THREE.Object3D, r?: [number, number, number]) => THREE.Mesh; paint: THREE.Material; fr: THREE.Material; glass: THREE.Material; metal: THREE.Material; dark: THREE.Material; shade?: THREE.Material }
export class LotView {
  root = new THREE.Group(); private ground = new THREE.Group(); private floors = new THREE.Group(); walls = new THREE.Group(); objects = new THREE.Group(); private grass: THREE.InstancedMesh | null = null;
  mode: WallMode = 'kivagott'; private lastQuad = -1; rooms: { ids: Int16Array; count: number } = { ids: new Int16Array(0), count: 0 };
  doors: { x: number; z: number; open: number; parts: DoorPart[] }[] = [];
  private wind = { value: 0 }; density = 1; private objMap = new Map<string, { key: string; g: THREE.Group }>(); hidden: string | null = null; outdoorSun = true;
  constructor(private stage: Stage, public lot: Lot) { this.root.add(this.ground, this.floors, this.walls, this.objects); stage.scene.add(this.root); this.makeGround(); this.rebuild(); }
  dispose() { this.stage.scene.remove(this.root); this.stage.lampSpots = []; }

  private makeGround() {
    const { w, d } = this.lot.size, G = this.ground; G.clear();
    const lawn = surfaceMaterial('szonyegpadlo', '#7d9f56', true).clone(); lawn.map = lawn.map!.clone(); lawn.map.repeat.set(70, 70); lawn.map.needsUpdate = true; lawn.roughness = 1; lawn.envMapIntensity = 0.3;
    const big = new THREE.Mesh(new THREE.PlaneGeometry(280, 280).rotateX(-Math.PI / 2), lawn); big.position.set(w / 2, -0.02, d / 2); big.receiveShadow = true; G.add(big);
    // járda és utca a telek előtt
    const slab = (x: number, z: number, sx: number, sz: number, y: number, mat: THREE.Material) => { const m = new THREE.Mesh(new THREE.BoxGeometry(sx, 0.08, sz), mat); m.position.set(x, y - 0.04, z); m.receiveShadow = true; G.add(m); };
    const walk = surfaceMaterial('beton', '#cfc8ba', true).clone(); walk.map = walk.map!.clone(); walk.map.repeat.set(60, 1); walk.map.needsUpdate = true;
    const road = surfaceMaterial('beton', '#6e6d6c', true).clone(); road.map = road.map!.clone(); road.map.repeat.set(50, 3); road.map.needsUpdate = true;
    slab(w / 2, d + 1.1, 240, 1.8, 0.05, walk); slab(w / 2, d + 5.4, 240, 6, 0.0, road); slab(w / 2, d + 9.4, 240, 1.8, 0.05, walk);
    const line = material('matt', '#efe9da'); for (let i = -14; i < 15; i++) slab(w / 2 + i * 4, d + 5.4, 1.7, 0.13, 0.012, line);
    // telekhatár: alacsony léckerítés elöl nyitott résszel
    const post = material('fa', '#e8ddc8'), P = new THREE.InstancedMesh(new THREE.BoxGeometry(0.09, 0.62, 0.025), post, 4 * (w + d) * 5), mt = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0); let n = 0;
    const gate = Math.floor(w * 0.4);
    const run = (ax: number, az: number, bx: number, bz: number, skip = false) => { const L = Math.hypot(bx - ax, bz - az), a = Math.atan2(-(bz - az), bx - ax); q.setFromAxisAngle(up, a); for (let t = 0.1; t < L; t += 0.2) { const x = ax + ((bx - ax) * t) / L, z = az + ((bz - az) * t) / L; if (skip && x > gate - 1.6 && x < gate + 2.6) continue; mt.compose(new THREE.Vector3(x, 0.31, z), q, new THREE.Vector3(1, 1, 1)); P.setMatrixAt(n++, mt); } for (const y of [0.18, 0.46]) { const parts: [number, number][] = skip ? [[ax, gate - 1.6], [gate + 2.6, bx]] : [[0, 0]]; for (const [s, e] of parts) { const len = skip ? e - s : L; if (len <= 0) continue; const m = new THREE.Mesh(new THREE.BoxGeometry(len, 0.05, 0.03), post); m.position.set(skip ? (s + e) / 2 : (ax + bx) / 2, y, (az + bz) / 2); m.rotation.y = a; m.castShadow = true; G.add(m); } } };
    run(-0.15, -0.15, w + 0.15, -0.15); run(-0.15, d + 0.1, w + 0.15, d + 0.1, true); run(-0.15, -0.15, -0.15, d + 0.1); run(w + 0.15, -0.15, w + 0.15, d + 0.1); P.count = n; P.castShadow = true; P.receiveShadow = true; G.add(P);
    // környék: távoli fák
    const r = rng(77); for (let i = 0; i < 46; i++) { const a = r() * Math.PI * 2, R = Math.max(w, d) * 0.75 + 6 + r() * 42, x = w / 2 + Math.cos(a) * R, z = d / 2 + Math.sin(a) * R; if ((x > -3 && x < w + 3 && z > -3 && z < d + 11) || (z > d - 1.5 && z < d + 12)) continue; const t = furniture({ defId: r() < 0.6 ? 'fa' : 'fenyo', colors: r() < 0.5 ? ['#6f5139', '#6a9649'] : ['#5d4433', '#557f45'] }); t.position.set(x, 0, z); t.scale.setScalar(0.9 + r() * 0.8); t.rotation.y = r() * 6; t.traverse(o => (o.castShadow = false)); G.add(t); }
  }

  /** Fű: szélben hajladozó szálak a szabad cellákon. */
  private makeGrass() {
    if (this.grass) { this.root.remove(this.grass); this.grass.geometry.dispose(); this.grass = null; }
    if (this.density <= 0) return;
    const l = this.lot, { w, d } = l.size, per = Math.round(46 * this.density), occ = new Set<number>(), r = rng(8);
    for (const o of Object.values(l.objects)) if (OBJ[o.defId].cat === 'Kert' && ['agyas', 'medence'].includes(o.defId) || !OBJ[o.defId].outdoor) { const e = dims(OBJ[o.defId], o.rot); for (let i = 0; i < e.w; i++) for (let j = 0; j < e.d; j++) if (OBJ[o.defId].layer !== 'wall' && OBJ[o.defId].layer !== 'ceiling') occ.add(idx(l, o.x + i, o.z + j)); }
    const g = new THREE.BufferGeometry(), p: number[] = [], nn: number[] = [], uv: number[] = [];
    for (let b = 0; b < 3; b++) { const a = b * 2.1, dx = Math.cos(a) * 0.016, dz = Math.sin(a) * 0.016, ox = Math.cos(a * 1.7) * 0.035, oz = Math.sin(a * 1.7) * 0.035, lx = Math.cos(a + 1) * 0.045, lz = Math.sin(a + 1) * 0.045; p.push(ox - dx, 0, oz - dz, ox + dx, 0, oz + dz, ox + lx, 1, oz + lz); nn.push(0, 1, 0, 0, 1, 0, 0, 1, 0); uv.push(0, 0, 1, 0, 0.5, 1); }
    g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(nn, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
    const mat = new THREE.MeshStandardMaterial({ roughness: 1, side: THREE.DoubleSide, envMapIntensity: 0.3 });
    mat.onBeforeCompile = s => { s.uniforms.uT = this.wind; s.vertexShader = 'uniform float uT;\nvarying float vH;\n' + s.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>\nvH = position.y; vec4 wp = instanceMatrix * vec4(0.,0.,0.,1.); float sw = sin(uT*1.7 + wp.x*.6 + wp.z*.8)*.035 + sin(uT*3.1 + wp.x*2.)*.012; transformed.x += sw*vH*vH; transformed.z += sw*.6*vH*vH;'); s.fragmentShader = 'varying float vH;\n' + s.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\ndiffuseColor.rgb *= mix(.8, 1.15, vH);').replace('#include <normal_fragment_begin>', '#include <normal_fragment_begin>\nnormal = normalize(vNormal);'); };
    const m = new THREE.InstancedMesh(g, mat, w * d * per), mt = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0), c = new THREE.Color(); let n = 0;
    for (let z = 0; z < d; z++) for (let x = 0; x < w; x++) { if (l.tiles[idx(l, x, z)] || occ.has(idx(l, x, z)) || this.rooms.ids[idx(l, x, z)] > 0) continue; for (let i = 0; i < per; i++) { q.setFromAxisAngle(up, r() * 6.28); const px = x + r(), pz = z + r(), k = 0.8 + Math.sin(px * 0.7) * Math.sin(pz * 0.9) * 0.2, h = (0.07 + r() * 0.09) * k; mt.compose(new THREE.Vector3(px, -0.01, pz), q, new THREE.Vector3(1.1, h, 1.1)); m.setMatrixAt(n, mt); c.setHSL(0.245 + (r() - 0.5) * 0.045, 0.36 + r() * 0.1, 0.27 + r() * 0.09); m.setColorAt(n++, c); } }
    m.count = n; m.receiveShadow = true; m.frustumCulled = false; this.grass = m; this.root.add(m);
  }

  rebuild() { this.rooms = findRooms(this.lot); this.makeFloors(); this.makeWalls(); this.syncObjects(); this.makeGrass(); }
  makeFloors() {
    this.clear(this.floors); const b = new Batch(), l = this.lot;
    for (let z = 0; z < l.size.d; z++) for (let x = 0; x < l.size.w; x++) {
      const t = l.tiles[idx(l, x, z)] ?? (this.rooms.ids[idx(l, x, z)] > 0 ? { pattern: 'beton', color: '#cbbfa9' } : null); if (!t) continue; const y = this.rooms.ids[idx(l, x, z)] > 0 ? 0.004 : 0.002;
      b.quad(surfaceMaterial(t.pattern, t.color, true), [x, y, z + 1], [x + 1, y, z + 1], [x + 1, y, z], [x, y, z], [0, 1, 0], [[x / 2, -(z + 1) / 2], [(x + 1) / 2, -(z + 1) / 2], [(x + 1) / 2, -z / 2], [x / 2, -z / 2]]);
    } b.build(this.floors, false);
  }
  private clear(g: THREE.Group) { g.traverse(o => { if ((o as THREE.Mesh).isMesh && (o.parent === g || g === this.walls)) (o as THREE.Mesh).geometry.dispose(); }); g.clear(); }

  private quadrant() { const y = this.stage.yaw, sx = Math.sin(y), cz = Math.cos(y); return (sx > 0.22 ? 2 : sx < -0.22 ? 0 : 1) * 3 + (cz > 0.22 ? 2 : cz < -0.22 ? 0 : 1); }
  /** Milyen magas most ez a fal a képen. */
  shownHeight(k: string) { const { o, x, z } = parseWall(k); return this.isCut(o, x, z) ? (this.mode === 'le' ? 0.14 : LOW) : this.wallH; }
  setMode(m: WallMode) { this.mode = m; this.makeWalls(); }
  /** A kamera és egy szoba közti fal alacsony lesz. */
  private isCut(o: 'h' | 'v', x: number, z: number): boolean {
    if (this.mode === 'fel') return false; if (this.mode === 'le') return true;
    const sx = Math.sin(this.stage.yaw), cz = Math.cos(this.stage.yaw), l = this.lot, room = (a: number, b: number) => inLot(l, a, b) && this.rooms.ids[idx(l, a, b)] > 0;
    if (o === 'h') { if (Math.abs(cz) < 0.22) return false; return cz > 0 ? room(x, z - 1) : room(x, z); }
    if (Math.abs(sx) < 0.22) return false; return sx > 0 ? room(x - 1, z) : room(x, z);
  }
  makeWalls() {
    this.clear(this.walls); this.doors = []; this.lastQuad = this.quadrant();
    const b = new Batch(), l = this.lot, W = l.walls, cap = material('matt', '#d9cfbf'), has = (o: 'h' | 'v', x: number, z: number) => !!W[wallKey(o, x, z)];
    for (const [key, w] of Object.entries(W)) {
      const { o, x, z } = parseWall(key), cut = this.isCut(o, x, z), H = cut ? (this.mode === 'le' ? 0.14 : LOW) : this.wallH;
      // helyi rendszer: u a fal mentén, n merőleges (A oldal = -n, B oldal = +n)
      const at = (u: number, y: number, n: number): number[] => (o === 'h' ? [x + u, y, z + n] : [x + n, y, z + u]);
      const nB = o === 'h' ? [0, 0, 1] : [1, 0, 0], nA = nB.map(v => -v), eu = o === 'h' ? [1, 0, 0] : [0, 0, 1], em = eu.map(v => -v), base = o === 'h' ? x : z;
      const mA = surfaceMaterial(w.patternA, w.colorA, false), mB = surfaceMaterial(w.patternB, w.colorB, false);
      let u0 = 0, u1 = 1;
      if (o === 'h') { // L-saroknál a vízszintes fal kitölti a sarkot
        const corner = (vx: number) => (has('v', vx, z) ? 1 : 0) + (has('v', vx, z - 1) ? 1 : 0);
        if (!has('h', x - 1, z) && corner(x) === 1) u0 = -T + 0.001; if (!has('h', x + 1, z) && corner(x + 1) === 1) u1 = 1 + T - 0.001;
      }
      const seg = (a: number, c: number, y0: number, y1: number, ends = true) => {
        if (y1 <= y0 || c <= a) return; const uv = (u: number, y: number) => [(base + u) / 2, y / 2];
        const f = o === 'h' ? 1 : -1; // körbejárás iránya
        const q = (mat: THREE.Material, p: number[][], n: number[], t: number[][], flip: boolean) => (flip ? b.quad(mat, p[3], p[2], p[1], p[0], n, [t[3], t[2], t[1], t[0]]) : b.quad(mat, p[0], p[1], p[2], p[3], n, t));
        const T4 = [uv(a, y0), uv(c, y0), uv(c, y1), uv(a, y1)];
        q(mB, [at(a, y0, T), at(c, y0, T), at(c, y1, T), at(a, y1, T)], nB, T4, f < 0); q(mA, [at(a, y0, -T), at(c, y0, -T), at(c, y1, -T), at(a, y1, -T)], nA, T4, f > 0);
        const s0 = [[0, 0], [0.07, 0], [0.07, 0.5], [0, 0.5]];
        q(cap, [at(a, y1, T), at(c, y1, T), at(c, y1, -T), at(a, y1, -T)], [0, 1, 0], s0, f < 0); if (y0 > 0.01) q(cap, [at(a, y0, T), at(c, y0, T), at(c, y0, -T), at(a, y0, -T)], [0, -1, 0], s0, f > 0);
        if (ends) { q(a < 0 ? this.outer(x, z, W, 0) ?? mB : cap, [at(a, y0, -T), at(a, y0, T), at(a, y1, T), at(a, y1, -T)], em, a < 0 ? T4 : s0, f < 0); q(c > 1 ? this.outer(x, z, W, 1) ?? mB : cap, [at(c, y0, -T), at(c, y0, T), at(c, y1, T), at(c, y1, -T)], eu, c > 1 ? T4 : s0, f > 0); }
      };
      const box = (mat: THREE.Material, a: number, c: number, y0: number, y1: number, th: number, off = 0) => { const L = c - a, g = new THREE.BoxGeometry(o === 'h' ? L : th, y1 - y0, o === 'h' ? th : L), m = new THREE.Mesh(g, mat); const p = at((a + c) / 2, (y0 + y1) / 2, off); m.position.set(p[0], p[1], p[2]); m.castShadow = !(mat as THREE.MeshStandardMaterial).transparent; m.receiveShadow = true; this.walls.add(m); return m; };
      if (w.kind === 'fal') { seg(u0, u1, 0, H); if (H > 1) { const sk = material('matt', '#f4eee2'); for (const s of [-1, 1]) { const side = s < 0 ? this.cellRoom(o, x, z, -1) : this.cellRoom(o, x, z, 0); if (side) box(sk, 0, 1, 0, 0.08, 0.014, s * (T + 0.006)); } } }
      else this.opening(w, o, x, z, H, cut, { seg, box, at, u0, u1, mA, mB, b, nA, nB, base });
    }
    b.build(this.walls, true);
  }
  /** Ajtó vagy ablak: a nyílás alakja, kerete és betétje fajtánként más. */
  private opening(w: Wall, o: 'h' | 'v', x: number, z: number, H: number, cut: boolean, K: OpenKit) {
    const door = w.kind === 'ajto', D = door ? DOOR[w.variant] ?? DOOR.fa : WINDOW[w.variant] ?? WINDOW.alap, col = w.color ?? D.color, col2 = w.color2 ?? D.color2, tall = this.wallH > 3.4 && w.variant === 'templomi', y0 = D.y0, y1 = tall ? (door ? 2.7 : 3.3) : D.y1, a = D.g, c = 1 - D.g, { seg, box, u0, u1 } = K, glass = material('uveg', '#cfe6ea');
    const F = new THREE.Group(), p0 = K.at(0.5, 0, 0); F.position.set(p0[0], 0, p0[2]); F.rotation.y = o === 'h' ? 0 : -Math.PI / 2; this.walls.add(F); // helyi x a fal mentén, z merőleges
    const put = (g: THREE.BufferGeometry, m: THREE.Material, px = 0, py = 0, pz = 0, r: [number, number, number] = [0, 0, 0], par: THREE.Object3D = F) => { const q = new THREE.Mesh(g, m); q.position.set(px, py, pz); q.rotation.set(...r); q.castShadow = !(m as THREE.MeshStandardMaterial).transparent; q.receiveShadow = true; par.add(q); return q; };
    const bx = (m: THREE.Material, bw: number, bh: number, bd: number, px: number, py: number, pz: number, par: THREE.Object3D = F, r: [number, number, number] = [0, 0, 0]) => put(new THREE.BoxGeometry(bw, bh, bd), m, px, py, pz, r, par);
    const paint = material(door ? 'fa' : 'matt', col), fr = material('matt', door ? col2 : col), metal = material('fem', '#b08d57'), dark = material('matt', '#2a2522'), wd = (c - a) / 2;
    if (cut) { // kivágott nézet: csak a fal alja
      if (door) { seg(u0, a, 0, H); seg(c, u1, 0, H); for (const s of [-1, 1]) bx(fr, 0.05, H + 0.02, T * 2 + 0.05, s * (wd - 0.02), (H + 0.02) / 2, 0); if (!noLeaf(w.variant)) this.leaves(noLeaf(w.variant) ? 'atjaro' : w.variant, x, z, o, F, wd - 0.04, H, 0, true, { put, bx, paint, fr, glass, metal, dark, shade: material('fa', shade(col, 0.1)) });  }
      else { seg(u0, u1, 0, Math.min(H, y0)); if (y0 < H) { seg(u0, a, y0, H); seg(c, u1, y0, H); bx(glass, wd * 2, H - y0, 0.012, 0, (y0 + H) / 2, 0); } } return;
    }
    const spring = y1 - D.rise, top = this.wallH, N = 14;
    if (D.round) { const R = (y1 - y0) / 2, cy = (y0 + y1) / 2; seg(u0, 0.5 - R, 0, top); seg(0.5 + R, u1, 0, top); seg(0.5 - R, 0.5 + R, 0, cy - R, false); for (let i = 0; i < N * 2; i++) { const q0 = (i / (N * 2)) * Math.PI, q1 = ((i + 1) / (N * 2)) * Math.PI, A = 0.5 - R * Math.cos(q0), B = 0.5 - R * Math.cos(q1); this.trap(K, A, B, cy + R * Math.sin(q0), cy + R * Math.sin(q1), top, true); this.trap(K, A, B, cy - R * Math.sin(q0), cy - R * Math.sin(q1), cy - R, false); } }
    else { if (y0) seg(u0, u1, 0, y0); seg(u0, a, y0, top); seg(c, u1, y0, top); if (D.rise) for (let i = 0; i < N; i++) { const q0 = (i / N) * Math.PI, q1 = ((i + 1) / N) * Math.PI; this.trap(K, 0.5 - wd * Math.cos(q0), 0.5 - wd * Math.cos(q1), spring + D.rise * Math.sin(q0), spring + D.rise * Math.sin(q1), top, true); } else seg(a, c, y1, top); }
    // a nyílás körvonala g-vel szűkítve
    const line = (g: number) => { const s = new THREE.Shape(), W = wd - g; if (D.round) { s.absarc(0, (y0 + y1) / 2, (y1 - y0) / 2 - g, 0, Math.PI * 2, false); return s; } const b0 = door ? 0 : y0 + g; s.moveTo(-W, b0); s.lineTo(W, b0); if (D.rise) { s.lineTo(W, spring); s.absellipse(0, spring, W, D.rise - g, 0, Math.PI, false, 0); } else { s.lineTo(W, y1 - g); s.lineTo(-W, y1 - g); } s.closePath(); return s; };
    const ring = (g0: number, g1: number, depth: number, m: THREE.Material) => { const s = line(g0); s.holes.push(new THREE.Path(line(g1).getPoints(20))); const e = new THREE.ExtrudeGeometry(s, { depth, bevelEnabled: false, curveSegments: 20 }); put(e, m, 0, 0, -depth / 2); };
    if (door) {
      ring(-0.045, 0.045, T * 2 + 0.05, fr); if (!noLeaf(w.variant)) this.leaves(noLeaf(w.variant) ? 'atjaro' : w.variant, x, z, o, F, wd - 0.045, y1 - 0.045, D.rise, false, { put, bx, paint, fr, glass, metal, dark, shade: material('fa', shade(col, 0.1)) }); return;
    }
    ring(0, 0.05, 0.07, fr); if (!D.round) { bx(fr, wd * 2 + 0.12, 0.035, T * 2 + 0.12, 0, y0 - 0.018, 0); if (w.variant !== 'modern' && w.variant !== 'nagy') for (const s of [-1, 1]) for (const g of [a - 0.03]) bx(fr, 0.06, spring - y0 + (D.rise ? 0 : 0.06), 0.014, (0.5 - g) * (g < 0 ? -1 : 1), (y0 + spring) / 2 + (D.rise ? 0 : 0.03), s * (T + 0.007)), bx(fr, 0.06, spring - y0 + (D.rise ? 0 : 0.06), 0.014, -(0.5 - g), (y0 + spring) / 2 + (D.rise ? 0 : 0.03), s * (T + 0.007)); if (!D.rise && w.variant !== 'modern' && w.variant !== 'nagy') for (const s of [-1, 1]) bx(fr, wd * 2 + 0.12, 0.07, 0.016, 0, y1 + 0.035, s * (T + 0.008)); }
    const pane = new THREE.ShapeGeometry(line(0.03), 20); if (w.variant === 'templomi') { const uv = pane.attributes.uv, ps = pane.attributes.position; for (let i = 0; i < uv.count; i++) uv.setXY(i, ps.getX(i) / (wd * 2) + 0.5, (ps.getY(i) - y0) / (y1 - y0)); put(pane, stainedMaterial(col2), 0, 0, 0); } else put(pane, glass, 0, 0, 0);
    const v = (px: number, th = 0.034, h1 = D.rise ? y1 - 0.03 : y1) => bx(fr, th, h1 - y0, 0.045, px, (y0 + h1) / 2, 0), hz = (y: number, th = 0.034) => bx(fr, wd * 2, th, 0.045, 0, y, 0);
    if (w.variant === 'alap' || w.variant === 'zsalus' || w.variant === 'viragos') { v(0, 0.04); hz(y0 + (y1 - y0) * 0.62); }
    else if (w.variant === 'nagy') { v(0, 0.05); hz(0.95, 0.025); } else if (w.variant === 'racsos') { v(0, 0.036); v(-0.21, 0.018); v(0.21, 0.018); for (let i = 1; i < 4; i++) hz(y0 + ((y1 - y0) * i) / 4, i === 2 ? 0.03 : 0.018); }
    else if (w.variant === 'ives') { v(0, 0.036); hz(spring, 0.036); hz((y0 + spring) / 2, 0.02); } else if (D.round) { bx(fr, 0.026, y1 - y0, 0.04, 0, (y0 + y1) / 2, 0); bx(fr, y1 - y0, 0.026, 0.04, 0, (y0 + y1) / 2, 0); }
    // zsalu és virágláda az utca felőli oldalra kerül
    const inB = this.cellRoom(o, x, z, 0), inA = this.cellRoom(o, x, z, -1), out = (inB && !inA ? -1 : 1) * (o === 'h' ? 1 : -1);
    if (w.variant === 'zsalus') { const m = material('matt', col2); for (const s of [-1, 1]) { const px = s * (wd + 0.02), pz = out * (T + 0.03); bx(m, 0.04, y1 - y0 + 0.08, 0.035, s * (wd + 0.0), (y0 + y1) / 2, pz); const w2 = 0.2; bx(m, 0.03, y1 - y0 + 0.08, 0.03, s * (wd - w2), (y0 + y1) / 2, pz); for (const y of [y0 - 0.02, (y0 + y1) / 2, y1 + 0.02]) bx(m, w2, 0.05, 0.03, s * (wd - w2 / 2), y, pz); for (let i = 1; i < 18; i++) bx(m, w2, 0.045, 0.012, s * (wd - w2 / 2), y0 + ((y1 - y0) * i) / 18, pz, F, [0.6 * out, 0, 0]); void px; } }
    if (w.variant === 'viragos') { const m = material('fa', col2), pz = out * (T + 0.12); bx(m, 0.8, 0.16, 0.18, 0, y0 - 0.12, pz); const g = new THREE.IcosahedronGeometry(0.055, 1), cs = ['#c2384a', '#f3efe8', '#dd8fa8', '#e6c34a']; for (let i = 0; i < 15; i++) { put(g, material('level', '#5d8a5a'), -0.36 + i * 0.052, y0 - 0.02 + (i % 2) * 0.03, pz + ((i % 3) - 1) * 0.05); put(g, material('level', cs[i % 4]), -0.36 + i * 0.052, y0 + 0.035 + ((i * 7) % 3) * 0.022, pz + (((i * 5) % 3) - 1) * 0.055).scale.setScalar(0.62); } }
  }
  /** Ajtószárnyak: nyílók vagy a fal mentén elcsúszó pajtaajtó. */
  private leaves(v: string, x: number, z: number, o: 'h' | 'v', F: THREE.Group, W: number, h: number, rise: number, cut: boolean, q: LeafKit) {
    const { put, bx, paint, glass, metal, dark } = q, two = v === 'ketszarnyu' || v === 'templomi', parts: DoorPart[] = [];
    for (const s of two ? [-1, 1] : [-1]) {
      const g = new THREE.Group(), lw = two ? W - 0.003 : W * 2, dir = -s; g.position.set(s * W, 0, v === 'tolo' ? T + 0.04 : 0); F.add(g); // a szárny a zsanértól dir felé nyúlik
      const X = (u: number) => dir * u * lw, hr = rise && !cut ? rise - 0.045 : 0, sp = h - hr, slab = (y0: number, y1: number, m: THREE.Material, th = 0.045) => { // boltíves tetejű lap
        if (!hr || y1 <= sp) return bx(m, lw, y1 - y0, th, X(0.5), (y0 + y1) / 2, 0, g); const S = new THREE.Shape(), R = W, a0 = -s * W; S.moveTo(0, y0); S.lineTo(dir * lw, y0); const n = 18; for (let i = 0; i <= n; i++) { const lx = dir * lw * (1 - i / n), wx = a0 * -1 * 1 + lx, t = Math.sqrt(Math.max(0, 1 - ((s * W + lx) / R) ** 2)); void wx; S.lineTo(lx, sp + hr * t); } S.closePath(); return put(new THREE.ExtrudeGeometry(S, { depth: th, bevelEnabled: false }), m, 0, 0, -th / 2, [0, 0, 0], g); };
      const knob = (y = 1.02) => { if (cut) return; for (const k of [-1, 1]) { put(new THREE.SphereGeometry(0.028, 12, 8), metal, X(1) - dir * 0.08, y, k * 0.055, [0, 0, 0], g); } bx(metal, 0.03, 0.12, 0.056, X(1) - dir * 0.08, y, 0, g); }, rail = (y: number, th = 0.09) => bx(paint, lw, th, 0.045, X(0.5), y, 0, g), stile = (u: number, y0: number, y1: number, th = 0.08) => bx(paint, th, y1 - y0, 0.045, X(u), (y0 + y1) / 2, 0, g);
      const relief = (cx: number, cy: number, w: number, hh: number) => { for (const k of [-1, 1]) bx(q.shade ?? paint, w, hh, 0.012, X(cx), cy, k * 0.0265, g); };
      if (cut) { v === 'uveges' || v === 'ketszarnyu' ? (bx(glass, lw, h, 0.02, X(0.5), h / 2, 0, g), rail(0.06, 0.1)) : slab(0, h - 0.01, paint); }
      else if (v === 'uveges' || v === 'ketszarnyu') { bx(glass, lw - 0.06, h - 0.1, 0.012, X(0.5), h / 2, 0, g); stile(0.05, 0, h); stile(0.95, 0, h); rail(0.09, 0.18); rail(h - 0.05, 0.1); if (two) for (const y of [0.75, 1.3]) rail(y, 0.025); else rail(1.0, 0.05); knob(); }
      else if (v === 'kazettas') { slab(0, h, paint); for (const cx of [0.27, 0.73]) for (const [cy, hh] of [[0.38, 0.46], [1.05, 0.62], [1.72, 0.44]]) relief(cx, cy, lw * 0.32, hh); knob(); }
      else if (v === 'sima') { slab(0, h, paint); for (const k of [-1, 1]) { bx(metal, 0.02, 1.1, 0.03, X(0.88), 1.05, k * 0.045, g); for (const y of [0.5, 1, 1.5]) bx(dark, lw * 0.72, 0.008, 0.003, X(0.42), y, k * 0.024, g); } }
      else if (v === 'tolo') { slab(0, h + 0.04, paint); for (const k of [-1, 1]) { for (const y of [0.1, h / 2, h - 0.08]) bx(q.shade ?? paint, lw, 0.12, 0.02, X(0.5), y, k * 0.03, g); for (const u of [0.05, 0.95]) bx(q.shade ?? paint, 0.1, h, 0.02, X(u), h / 2, k * 0.031, g); bx(q.shade ?? paint, 0.1, Math.hypot(h / 2 - 0.2, lw - 0.1), 0.018, X(0.5), h * 0.26, k * 0.029, g, [0, 0, dir * Math.atan2(lw - 0.15, h / 2 - 0.15)]); } bx(dark, 0.03, 0.22, 0.05, X(0.9), 1.02, 0.03, g); bx(dark, 1.9, 0.045, 0.02, 0.42, h + 0.1, T + 0.06); for (const u of [0.18, 0.82]) { put(new THREE.CylinderGeometry(0.05, 0.05, 0.02, 18), dark, X(u), h + 0.1, 0.03, [Math.PI / 2, 0, 0], g); bx(dark, 0.035, 0.24, 0.012, X(u), h - 0.02, 0.035, g); } }
      else if (v === 'osztott') { bx(paint, lw, 1.0, 0.045, X(0.5), 0.5, 0, g); bx(q.shade ?? paint, lw, 0.05, 0.09, X(0.5), 1.02, 0, g); relief(0.5, 0.5, lw * 0.7, 0.66); stile(0.05, 1.05, h); stile(0.95, 1.05, h); rail(1.1, 0.1); rail(h - 0.05, 0.1); bx(glass, lw - 0.1, h - 1.2, 0.012, X(0.5), (1.1 + h) / 2, 0, g); stile(0.5, 1.1, h, 0.03); rail((1.1 + h) / 2, 0.03); knob(0.85); }
      else if (v === 'kerekablakos') { slab(0, h, paint); for (const k of [-1, 1]) { put(new THREE.TorusGeometry(0.17, 0.022, 8, 32), metal, X(0.5), 1.55, k * 0.028, [0, 0, 0], g); put(new THREE.CircleGeometry(0.17, 28), material('fenyes', '#bcd8de'), X(0.5), 1.55, k * 0.0245, [0, k < 0 ? Math.PI : 0, 0], g); } relief(0.5, 0.6, lw * 0.62, 0.7); knob(); }
      else { slab(0, h, paint); if (v === 'templomi') { for (const k of [-1, 1]) { for (const y of [0.45, 1.2, 1.9]) bx(dark, lw * 0.86, 0.055, 0.012, X(0.44), y, k * 0.028, g); for (let i = 1; i < 4; i++) bx(q.shade ?? paint, 0.012, sp, 0.006, X(i / 4), sp / 2, k * 0.025, g); } put(new THREE.TorusGeometry(0.05, 0.011, 8, 20), dark, X(0.86), 1.05, 0.045, [0, 0, 0], g); }
        else if (v === 'ives') { for (let i = 1; i < 6; i++) for (const k of [-1, 1]) bx(q.shade ?? paint, 0.012, sp, 0.006, X(i / 6), sp / 2, k * 0.0245, g); for (const y of [0.4, 1.45]) for (const k of [-1, 1]) bx(dark, lw * 0.7, 0.05, 0.01, X(0.36), y, k * 0.028, g); knob(); }
        else { relief(0.5, 0.55, lw * 0.68, 0.62); if (v === 'bejarati') { relief(0.5, 1.2, lw * 0.68, 0.42); for (const k of [-1, 1]) for (const c of [0.28, 0.5, 0.72]) bx(material('fenyes', '#bcd8de'), lw * 0.17, 0.28, 0.008, X(c), 1.74, k * 0.025, g); } else relief(0.5, 1.42, lw * 0.68, 0.72); knob(); } }
      parts.push(v === 'tolo' ? { g, slide: 0.86, x: g.position.x } : { g, turn: dir * 1.5 * (v === 'atjaro' ? 0 : 1) });
    }
    this.doors.push({ x: o === 'h' ? x + 0.5 : x, z: o === 'h' ? z : z + 0.5, open: 0, parts });
  }
  /** Falrész egy ív fölött (vagy alatt): ferde szélű darab a két oldalon, és a boltív belső lapja. */
  private trap(K: OpenKit, ua: number, uc: number, ya: number, yc: number, edge: number, up: boolean) {
    const { at, b, mA, mB, nA, nB, base } = K, uv = (u: number, y: number) => [(base + u) / 2, y / 2], P = up ? [[ua, ya], [uc, yc], [uc, edge], [ua, edge]] : [[ua, edge], [uc, edge], [uc, yc], [ua, ya]], h = nB[2] === 1;
    for (const [n, off, m] of [[nB, T, mB], [nA, -T, mA]] as [number[], number, THREE.Material][]) { let q = P.map(p => at(p[0], p[1], off)), t = P.map(p => uv(p[0], p[1])); if ((off > 0) !== h) { q = q.reverse(); t = t.reverse(); } b.quad(m, q[0], q[1], q[2], q[3], n, t); }
    const L = Math.hypot(uc - ua, yc - ya) || 1, k = up ? -1 : 1, nu = (-(yc - ya) / L) * k, ny = ((uc - ua) / L) * k, n = h ? [nu, ny, 0] : [0, ny, nu]; let q = [at(ua, ya, -T), at(uc, yc, -T), at(uc, yc, T), at(ua, ya, T)]; const e1 = new THREE.Vector3(...q[1]).sub(new THREE.Vector3(...q[0])), e2 = new THREE.Vector3(...q[2]).sub(new THREE.Vector3(...q[0])); if (e1.cross(e2).dot(new THREE.Vector3(...n)) < 0) q = q.reverse(); b.quad(mB, q[0], q[1], q[2], q[3], n, [[0, 0], [0.05, 0], [0.05, 0.07], [0, 0.07]]);
  }
  get wallH() { return this.lot.wallH ?? WALL_H; }
  private cellRoom(o: 'h' | 'v', x: number, z: number, k: number) { const a = o === 'v' ? x + k : x, c = o === 'h' ? z + k : z; return inLot(this.lot, a, c) && this.rooms.ids[idx(this.lot, a, c)] > 0; }
  /** Az L-sarok külső oldalának anyaga a merőleges falról. */
  private outer(x: number, z: number, W: Record<string, Wall>, end: 0 | 1) { const v = W[wallKey('v', x + end, z)] ?? W[wallKey('v', x + end, z - 1)]; return v ? (end ? surfaceMaterial(v.patternB, v.colorB, false) : surfaceMaterial(v.patternA, v.colorA, false)) : null; }

  placeObject(g: THREE.Object3D, o: { defId: string; x: number; z: number; rot: number }) { const c = center(o); g.position.set(c.x, 0, c.z); g.rotation.y = (o.rot * Math.PI) / 2; }
  syncObjects() {
    const seen = new Set<string>();
    for (const o of Object.values(this.lot.objects)) {
      seen.add(o.id); const key = JSON.stringify([o.defId, o.colors, o.state.stage, Math.floor((o.state.growth ?? 0) / 25), o.state.art, o.defId === 'gyertyatarto']); let e = this.objMap.get(o.id);
      if (!e || e.key !== key) { if (e) this.objects.remove(e.g); const g = furniture(o), def = OBJ[o.defId], dd = dims(def, 0); const px = new THREE.Mesh(new THREE.BoxGeometry(dd.w * 0.96, Math.max(0.06, def.layer === 'wall' || def.layer === 'ceiling' ? 0.8 : def.h), def.layer === 'wall' ? 0.16 : dd.d * 0.96), PROXY); px.position.set(0, def.layer === 'wall' ? 1.5 : def.layer === 'ceiling' ? 2.3 : Math.max(0.03, def.h / 2), def.layer === 'wall' ? -0.42 : 0); px.userData.objectId = o.id; g.add(px); g.userData.objectId = o.id; e = { key, g }; this.objMap.set(o.id, e); this.objects.add(g); }
      this.placeObject(e.g, o); e.g.visible = o.id !== this.hidden;
    }
    for (const [id, e] of this.objMap) if (!seen.has(id)) { this.objects.remove(e.g); this.objMap.delete(id); }
    this.stage.lampSpots = Object.values(this.lot.objects).filter(o => OBJ[o.defId].light && !o.state.off).map(o => { const L = OBJ[o.defId].light!, c = center(o); return { pos: new THREE.Vector3(c.x, L.y, c.z), color: L.color, power: L.power }; });
    this.ceilingVis();
  }
  refreshGrass() { this.makeGrass(); }
  /** Falra szerelt tárgyak csak akkor látszanak, ha a faluk is áll; mennyezeti lámpa kivágott nézetben félreáll. */
  private ceilingVis() { for (const o of Object.values(this.lot.objects)) { const def = OBJ[o.defId], e = this.objMap.get(o.id); if (!e || !def.layer || def.layer === 'floor') continue; if (def.layer === 'ceiling') e.g.visible = this.mode === 'fel' && o.id !== this.hidden || this.showCeiling && o.id !== this.hidden; else { const k = (o.rot + 2) % 4, [dx, dz] = DIRS[k]; const [wo, wx, wz] = dx ? ['v', dx > 0 ? o.x + 1 : o.x, o.z] : ['h', o.x, dz > 0 ? o.z + 1 : o.z]; e.g.visible = !this.isCut(wo as 'h' | 'v', wx as number, wz as number) && o.id !== this.hidden; } } }
  showCeiling = false;
  update(dt: number, people: { x: number; z: number }[]) {
    this.wind.value += dt; if (this.mode === 'kivagott' && this.quadrant() !== this.lastQuad) { this.makeWalls(); this.ceilingVis(); }
    for (const d of this.doors) { const near = people.some(p => Math.hypot(p.x - d.x, p.z - d.z) < 1.05); d.open += ((near ? 1 : 0) - d.open) * Math.min(1, dt * 7); for (const p of d.parts) if (p.slide) p.g.position.x = p.x! + d.open * p.slide; else p.g.rotation.y = -d.open * p.turn!; }
  }
  setWallMode(m: WallMode) { this.mode = m; this.makeWalls(); this.ceilingVis(); }
  setShowCeiling(v: boolean) { this.showCeiling = v; this.syncObjects(); }
}
const PROXY = new THREE.MeshBasicMaterial({ visible: false });

/** Csak a falak, kisképhez. */
export function wallPiece(lot: Lot): THREE.Group { const v = Object.create(LotView.prototype) as LotView, a = v as unknown as Record<string, unknown>; a.lot = lot; a.mode = 'fel'; a.walls = new THREE.Group(); a.doors = []; a.stage = { yaw: 0 }; a.rooms = { ids: new Int16Array(lot.size.w * lot.size.d), count: 0 }; v.makeWalls(); return v.walls; }
