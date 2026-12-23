// Folds of clothes, by simulating cloth:  node Tools/folds.mjs [preview folder]
// Three tubes of cloth hang on simple bodies (arm, leg, trunk), a little longer and wider than needed, so that they buckle as real sleeves, trousers and shirts do. The finished shapes are stored as pictures of height:
//   Resources/Cloth/folds.bytes = arm, leg, trunk; each SIZE x SIZE pixels of 4 bytes, first row = lower end: height (0.5 = none, 0..1 = -2..2 cm), slope around, slope along (0.5 = flat, +-1.6), hollowness (0.5 = flat, lower = in a valley)
// Across: once around, starting at the back (angle -pi .. pi, 0 = front, to the person's left). Along: the ranges in PIECES, in metres on a body of 1.72 m, the same as vertex data aF.z. Used by ClothFolds.hlsl.
import fs from 'node:fs'; import path from 'node:path'; import zlib from 'node:zlib'; import { fileURLToPath } from 'node:url'; import { Worker, isMainThread, workerData, parentPort } from 'node:worker_threads';
const SIZE = 512, root = path.join(path.dirname(fileURLToPath(import.meta.url)), '..');
const mix = (a, b, t) => a + (b - a) * t, sm = (a, b, x) => { const t = Math.max(0, Math.min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
const curve = (...k) => s => { for (let i = 0; i + 2 < k.length; i += 2) if (s < k[i + 2]) return mix(k[i + 1], k[i + 3], sm(k[i], k[i + 2], Math.max(s, k[i]))); return k[k.length - 1]; };
// s = metres along the piece from the upper end. joint/bend: where and how much the limb is bent (to the front +). body(s, angle) and cloth(s) = radii; extra = how much longer the cloth is than its way; twist = turn of the lower end.
const PIECES = {
    arm: { from: 0, to: 0.62, down: true, joint: 0.285, bend: 0.42, body: curve(0, 0.056, 0.1, 0.050, 0.285, 0.041, 0.36, 0.043, 0.60, 0.029), cloth: curve(0, 0.068, 0.2, 0.062, 0.33, 0.059, 0.56, 0.047, 0.62, 0.043), end: curve(0, 0.040), extra: 0.17, twist: 0.4, weight: 2, grip: 0.4, around: 128, seed: 3 },
    leg: { from: 0.03, to: 0.86, down: false, joint: 0.42, bend: -0.16, body: curve(0, 0.092, 0.12, 0.084, 0.38, 0.058, 0.50, 0.056, 0.58, 0.055, 0.83, 0.038), cloth: curve(0, 0.098, 0.15, 0.093, 0.42, 0.077, 0.83, 0.071), end: curve(0, 0.069), extra: 0.12, twist: 0.2, weight: 1, grip: 0.5, around: 160, seed: 8 },
    trunk: { from: 0.86, to: 1.46, down: false, joint: 0.3, bend: 0.05, oval: true, body: curve(0, 0.140, 0.10, 0.146, 0.30, 0.122, 0.42, 0.133, 0.60, 0.138), cloth: curve(0, 0.143, 0.10, 0.154, 0.30, 0.153, 0.60, 0.158), end: curve(0, 0.149), extra: 0.055, twist: 0.16, weight: 0.25, grip: 0.7, around: 224, seed: 5 },
};
function random(seed) { let a = seed * 7919 + 13; return () => { a = (a * 1664525 + 1013904223) >>> 0; return a / 4294967296; }; }

function simulate(q) {
    const L = q.to - q.from, rnd = random(q.seed), dir = [[0, -1, 0], [0, -1, 0]], P1 = [0, -q.joint, 0], pose = t => { dir[1][1] = -Math.cos(q.bend * t); dir[1][2] = Math.sin(q.bend * t); }; // starts straight and stretched out, then the limb bends and the lower end comes up
    const wave = Array.from({ length: 24 }, () => { const around = Math.round(rnd() * 5) * (rnd() < 0.5 ? -1 : 1), along = 2 * Math.PI / (0.035 + 0.07 * rnd()); return [around, along, rnd() * 6.283, rnd() * 6.283, 0.05 + 0.1 * rnd()]; }), push = (a, x, step) => { let o = 0; for (const w of wave) o += Math.sin(w[0] * a + w[1] * x + w[2]) * Math.sin(w[4] * step + w[3]); return o / 5; };
    // nearest point on the axis: distance along it and the offset
    const near = (x, y, z) => { let s = Math.max(-0.05, Math.min(q.joint, -y)), ox = x, oy = y + s, oz = z, d = ox * ox + oy * oy + oz * oz; const g = Math.max(0, (y - P1[1]) * dir[1][1] + z * dir[1][2]), px = x, py = y - P1[1] - dir[1][1] * g, pz = z - dir[1][2] * g, e = px * px + py * py + pz * pz; return e < d - 1e-12 ? [q.joint + g, px, py, pz, 1] : [s, ox, oy, oz, 0]; };
    const oval = a => q.oval ? 1 / Math.hypot(Math.sin(a) / 1.17, Math.cos(a) / 0.83) : 1;
    const at = (s, a, r) => { const k = s > q.joint ? 1 : 0, d = dir[k], b = k ? P1 : [0, 0, 0], g = k ? s - q.joint : s; const f = [0, d[2], -d[1]], c = Math.cos(a) * r, n = Math.sin(a) * r; return [b[0] + d[0] * g + n, b[1] + d[1] * g + c * f[1], b[2] + d[2] * g + c * f[2]]; }; // f = to the front, square to the axis
    let W = q.around / 4, H, p, v;
    const cellOf = W => 2 * Math.PI * q.cloth(L / 2) / W;
    for (let level = 0; level < 3; level++) {
        const h2 = Math.round(L * (1 + q.extra) / cellOf(W)) + 1, w2 = W, n = w2 * h2, np = new Float64Array(n * 3);
        for (let j = 0; j < h2; j++) for (let i = 0; i < w2; i++) {
            const o = (j * w2 + i) * 3;
            if (level === 0) { const t = j / (h2 - 1) * (1 + q.extra), a = -Math.PI + i / w2 * 2 * Math.PI, r = Math.max(q.cloth(t * L), q.body(t * L) + 0.002) * oval(a) + (rnd() - 0.5) * 0.006, u = at(t * L, a + (rnd() - 0.5) * 0.05, r); np[o] = u[0]; np[o + 1] = u[1]; np[o + 2] = u[2]; }
            else { const fj = j / (h2 - 1) * (H - 1), fi = i * W0 / w2, j0 = Math.min(H - 2, Math.floor(fj)), i0 = Math.floor(fi), tj = fj - j0, ti = fi - i0; for (let d = 0; d < 3; d++) { const g = (a, b) => p[(b * W0 + a % W0) * 3 + d]; np[o + d] = mix(mix(g(i0, j0), g(i0 + 1, j0), ti), mix(g(i0, j0 + 1), g(i0 + 1, j0 + 1), ti), tj); } }
        }
        H = h2; p = np; var W0 = w2; v = new Float64Array(n * 3); const old = Float64Array.from(p), dv = L * (1 + q.extra) / (H - 1);
        const around = new Float64Array(H); for (let j = 0; j < H; j++) around[j] = 2 * Math.PI * q.cloth(j / (H - 1) * L) / W0;
        const C = []; // a, b, rest length, stiffness
        const add = (i, j, k, l, r, s) => C.push((j * W0 + i % W0) * 3, (l * W0 + k % W0) * 3, r, s);
        for (let j = 0; j < H; j++) for (let i = 0; i < W0; i++) { const a = around[j]; add(i, j, i + 1, j, a, 1); if (j + 1 < H) { add(i, j, i, j + 1, dv, 1); const m = (a + around[j + 1]) / 2, g = Math.hypot(m, dv); add(i, j, i + 1, j + 1, g, 0.31); add(i + 1, j, i, j + 1, g, 0.31); } const k = [0.006, 0.012, 0.03][level]; add(i, j, i + 2, j, a * 2, k); if (j + 2 < H) add(i, j, i, j + 2, dv * 2, k); }
        const c = new Float64Array(C), top = [], low = [], ends = t => { pose(t); for (let i = 0; i < W0; i++) { const a = -Math.PI + i / W0 * 2 * Math.PI, y = L * (1 + q.extra * (1 - t)); top[i] = at(0, a, Math.max(q.cloth(0), q.body(0) + 0.002) * oval(a)); low[i] = at(y, a + q.twist * t, Math.max(q.end(L), q.body(L) + 0.002) * oval(a + q.twist * t)); } }; ends(level ? 1 : 0);
        const steps = [420, 110, 60][level], turns = [14, 14, 16][level], dt = 1 / 90, count = c.length / 4, thick = 0.0015;
        for (let step = 0; step < steps; step++) {
            if (level === 0) { const t = Math.min(1, step / steps / 0.6); ends(t); if (t < 1) for (let j = 1; j < H - 1; j++) for (let i = 0; i < W0; i++) { const o = (j * W0 + i) * 3, [, ox, oy, oz] = near(p[o], p[o + 1], p[o + 2]), r = Math.hypot(ox, oy, oz) || 1, k = 0.35 * push(i / W0 * 2 * Math.PI, j * dv, step) / r * dt * 30; v[o] += ox * k; v[o + 1] += oy * k; v[o + 2] += oz * k; } }
            for (let i = 0; i < n; i++) { const o = i * 3; v[o + 1] -= (q.weight ?? 3) * dt; for (let d = 0; d < 3; d++) { old[o + d] = p[o + d]; p[o + d] += v[o + d] * dt * 0.985; } }
            for (let it = 0; it < turns; it++) {
                for (let e = 0; e < count; e++) { const x = (it & 1 ? count - 1 - e : e) * 4, a = c[x], b = c[x + 1], dx = p[b] - p[a], dy = p[b + 1] - p[a + 1], dz = p[b + 2] - p[a + 2], l = Math.sqrt(dx * dx + dy * dy + dz * dz) || 1e-9, bend = c[x + 3] < 0.3; if (bend && l > c[x + 2]) continue; const k = (l - c[x + 2]) / l * 0.5 * c[x + 3]; p[a] += dx * k; p[a + 1] += dy * k; p[a + 2] += dz * k; p[b] -= dx * k; p[b + 1] -= dy * k; p[b + 2] -= dz * k; }
                for (let i = 0; i < W0; i++) { const o = i * 3, u = top[i], w = low[i], m = ((H - 1) * W0 + i) * 3; for (let d = 0; d < 3; d++) { p[o + d] = u[d]; p[m + d] = w[d]; } }
            }
            for (let i = W0; i < n - W0; i++) { // the body, with friction
                const o = i * 3; let [s, ox, oy, oz, k0] = near(p[o], p[o + 1], p[o + 2]); if (level > 0 || step > steps * 0.6) { const most = L - 0.002 * (H - 1 - Math.floor(i / W0)); if (s > most) { const d = dir[k0]; for (let e = 0; e < 3; e++) p[o + e] -= d[e] * (s - most); } } /* the hand or the shoe stops the lower end */ const r = Math.sqrt(ox * ox + oy * oy + oz * oz) || 1e-9, R = q.body(s) * oval(Math.atan2(ox, oz)) + thick; if (r < R) { const k = (R - r) / r; p[o] += ox * k; p[o + 1] += oy * k; p[o + 2] += oz * k; for (let d = 0; d < 3; d++) p[o + d] = mix(p[o + d], old[o + d], q.grip); }
            }
            const damp = step > steps * 0.7 ? 0.9 : 0.97; for (let i = 0; i < n * 3; i++) v[i] = (p[i] - old[i]) / dt * damp;
        }
        if (level < 2) W *= 2;
    }
    // back to a picture: radius over angle and length, the outermost layer counts
    const R = new Float32Array(SIZE * SIZE), n = W0 * H, S = new Float64Array(n), A = new Float64Array(n), D = new Float64Array(n); for (let i = 0; i < n; i++) { const [s, ox, oy, oz, k] = near(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]), d = dir[k], f = [d[2], -d[1]]; S[i] = s; A[i] = Math.atan2(ox, oy * f[0] + oz * f[1]); D[i] = Math.hypot(ox, oy, oz); }
    const tri = (a, b, c) => {
        let u0 = A[a], u1 = A[b], u2 = A[c]; if (u1 - u0 > Math.PI) u1 -= 2 * Math.PI; if (u1 - u0 < -Math.PI) u1 += 2 * Math.PI; if (u2 - u0 > Math.PI) u2 -= 2 * Math.PI; if (u2 - u0 < -Math.PI) u2 += 2 * Math.PI;
        const X = u => (u + Math.PI) / (2 * Math.PI) * SIZE - 0.5, Y = s => (q.down ? s / L : 1 - s / L) * SIZE - 0.5, x0 = X(u0), x1 = X(u1), x2 = X(u2), y0 = Y(S[a]), y1 = Y(S[b]), y2 = Y(S[c]), det = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0); if (Math.abs(det) < 1e-9) return;
        for (let y = Math.max(0, Math.ceil(Math.min(y0, y1, y2))); y <= Math.min(SIZE - 1, Math.max(y0, y1, y2)); y++) for (let x = Math.ceil(Math.min(x0, x1, x2)); x <= Math.max(x0, x1, x2); x++) { const wb = ((x - x0) * (y2 - y0) - (x2 - x0) * (y - y0)) / det, wc = ((x1 - x0) * (y - y0) - (x - x0) * (y1 - y0)) / det; if (wb < -1e-6 || wc < -1e-6 || wb + wc > 1 + 1e-6) continue; const o = y * SIZE + (x % SIZE + SIZE) % SIZE; R[o] = Math.max(R[o], D[a] * (1 - wb - wc) + D[b] * wb + D[c] * wc); }
    };
    for (let j = 0; j + 1 < H; j++) for (let i = 0; i < W0; i++) { const a = j * W0 + i, b = j * W0 + (i + 1) % W0; tri(a, b, a + W0); tri(b, b + W0, a + W0); }
    for (let x = 0; x < SIZE; x++) { let last = 0; for (let y = 0; y < SIZE; y++) { const o = y * SIZE + x; if (R[o] > 0) last = R[o]; else R[o] = last; } last = 0; for (let y = SIZE - 1; y >= 0; y--) { const o = y * SIZE + x; if (R[o] > 0) last = R[o]; else R[o] = last; } }
    // height above the smooth shape: the game's own garments have their own cut
    const mean = q.cloth(L / 2) * (q.oval ? 0.98 : 1), px = 2 * Math.PI * mean / SIZE, py = L / SIZE; const blur = (src, sigma) => { const o = new Float32Array(src.length), t = new Float32Array(src.length); const kern = s => { const r = Math.min(SIZE - 1, Math.ceil(s * 2.6)), k = []; let sum = 0; for (let i = -r; i <= r; i++) { const e = Math.exp(-i * i / (2 * s * s)); k.push(e); sum += e; } return [r, k.map(e => e / sum)]; }; let [r, k] = kern(sigma / px); for (let y = 0; y < SIZE; y++) for (let x = 0; x < SIZE; x++) { let a = 0; for (let i = -r; i <= r; i++) a += src[y * SIZE + ((x + i) % SIZE + SIZE) % SIZE] * k[i + r]; t[y * SIZE + x] = a; } [r, k] = kern(sigma / py); for (let y = 0; y < SIZE; y++) for (let x = 0; x < SIZE; x++) { let a = 0; for (let i = -r; i <= r; i++) a += t[Math.max(0, Math.min(SIZE - 1, y + i)) * SIZE + x] * k[i + r]; o[y * SIZE + x] = a; } return o; };
    const soft = blur(R, 0.0022), base = blur(R, q.oval ? 0.045 : 0.03), h = soft.map((a, i) => a - base[i]), wide = blur(h, 0.011), out = Buffer.alloc(SIZE * SIZE * 4); let low = 9, high = -9, steep = 0; const byte = a => Math.max(0, Math.min(255, Math.round(a * 255)));
    for (let y = 0; y < SIZE; y++) for (let x = 0; x < SIZE; x++) { const o = y * SIZE + x, gx = (h[y * SIZE + (x + 1) % SIZE] - h[y * SIZE + (x + SIZE - 1) % SIZE]) / (2 * px), gy = (h[Math.min(SIZE - 1, y + 1) * SIZE + x] - h[Math.max(0, y - 1) * SIZE + x]) / (2 * py); low = Math.min(low, h[o]); high = Math.max(high, h[o]); steep += Math.hypot(gx, gy); out[o * 4] = byte(0.5 + h[o] / 0.04); out[o * 4 + 1] = byte(0.5 + gx / 3.2); out[o * 4 + 2] = byte(0.5 + gy / 3.2); out[o * 4 + 3] = byte(0.5 + (h[o] - wide[o]) / 0.008); }
    return { out, note: `height ${(low * 1000).toFixed(1)} to ${(high * 1000).toFixed(1)} mm, mean slope ${(steep / SIZE / SIZE).toFixed(3)}, cloth ${W0} x ${H}, radius ${mean.toFixed(4)}` };
}

function png(w, h, rgb) { const crc = b => { let c = ~0; for (const x of b) { c ^= x; for (let k = 0; k < 8; k++) c = c >>> 1 ^ (c & 1 ? 0xEDB88320 : 0); } return ~c >>> 0; }, chunk = (t, d) => { const b = Buffer.concat([Buffer.from(t), d]), o = Buffer.alloc(b.length + 8); o.writeUInt32BE(d.length); b.copy(o, 4); o.writeUInt32BE(crc(b), b.length + 4); return o; }, head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 2; const raw = Buffer.alloc((w * 3 + 1) * h); for (let y = 0; y < h; y++) rgb.copy(raw, y * (w * 3 + 1) + 1, y * w * 3, (y + 1) * w * 3); return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]); }

if (!isMainThread) { const t = Date.now(), r = simulate(PIECES[workerData]); parentPort.postMessage({ out: r.out, note: `${workerData}: ${r.note}, ${((Date.now() - t) / 1000).toFixed(1)} s` }); }
else {
    const names = Object.keys(PIECES), all = await Promise.all(names.map(n => new Promise((ok, no) => { const w = new Worker(fileURLToPath(import.meta.url), { workerData: n }); w.on('message', ok); w.on('error', no); }))); for (const a of all) console.log(a.note);
    const file = path.join(root, 'Assets/Everlife/Resources/Cloth/folds.bytes'); fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, Buffer.concat(all.map(a => Buffer.from(a.out))));
    if (process.argv[2]) { const w = SIZE * 3, rgb = Buffer.alloc(w * SIZE * 3); all.forEach((a, k) => { for (let y = 0; y < SIZE; y++) for (let x = 0; x < SIZE; x++) { const o = (y * SIZE + x) * 4, gx = (a.out[o + 1] / 255 - 0.5) * 3.2, gy = (a.out[o + 2] / 255 - 0.5) * 3.2, l = Math.hypot(gx, gy, 1), c = Math.max(0, (-gx * -0.45 + -gy * 0.55 + 0.7) / l) * (0.55 + 0.9 * a.out[o + 3] / 255), row = k === 0 ? y : SIZE - 1 - y; const e = (row * w + k * SIZE + x) * 3; rgb[e] = rgb[e + 1] = rgb[e + 2] = Math.max(0, Math.min(255, c * 190)); } }); fs.writeFileSync(path.join(process.argv[2], 'folds.png'), png(w, SIZE, rgb)); }
}
