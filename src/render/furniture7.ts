import type { PlacedObject } from '../core/types';
import { shade } from '../core/util';
import type { Kit } from './furniture';
type Make = (k: Kit, c: string[], o?: PlacedObject) => void;
const N = 14, RISE = 2.9 / 15, RUN = 3 / N, each = (f: (s: number) => void) => { f(-1); f(1); };
const tread = (i: number) => ({ y: (i + 1) * RISE, z: 1.5 - (i + 0.5) * RUN }), SL = Math.atan2(RISE, RUN), LEN = Math.hypot(3, N * RISE);
/** Lépcsők: alul a +z végén lehet fellépni, a teteje a következő szint padlójával egy magasságban van. */
export const STAIRS: Record<string, Make> = {
  lepcso(k, c) {
    for (let i = 0; i < N; i++) { const t = tread(i); k.box('fa', c[0], 0.94, 0.045, RUN + 0.03, 0, t.y - 0.022, t.z, 0.008); k.box('matt', c[1], 0.9, RISE, 0.018, 0, t.y - RISE / 2 - 0.03, t.z + RUN / 2 - 0.02, 0); }
    each(s => { k.box('fa', shade(c[1], -0.04), 0.035, 0.3, LEN, s * 0.465, N * RISE / 2 - 0.02, 0, 0.006, [SL, 0, 0]); for (let i = 0; i < N; i++) { const t = tread(i); k.cyl('fa', c[1], 0.013, 0.013, 0.82, s * 0.455, t.y + 0.4, t.z, [0, 0, 0], 8); } k.box('fa', c[0], 0.055, 0.05, LEN, s * 0.455, N * RISE / 2 + 0.92, 0, 0.015, [SL, 0, 0]); k.box('fa', c[1], 0.08, 1.1, 0.08, s * 0.455, 0.55, 1.45, 0.01); k.ball('fa', c[0], 0.055, s * 0.455, 1.14, 1.45); });
  },
  lepcsomodern(k, c) {
    k.box('fem', c[1], 0.14, 0.2, LEN, 0, N * RISE / 2 - 0.12, 0, 0.004, [SL, 0, 0]);
    for (let i = 0; i < N; i++) { const t = tread(i); k.box('fa', c[0], 0.92, 0.06, RUN + 0.05, 0, t.y - 0.03, t.z, 0.006); }
    each(s => { k.box('uveg', '#cfe6ea', 0.012, 0.86, LEN - 0.1, s * 0.462, N * RISE / 2 + 0.42, 0, 0, [SL, 0, 0]); k.cyl('fem', c[1], 0.02, 0.02, LEN, s * 0.462, N * RISE / 2 + 0.9, 0, [Math.PI / 2 + SL, 0, 0], 12); });
  },
  lepcsoszonyeges(k, c) {
    for (let i = 0; i < N; i++) { const t = tread(i); k.box('fa', c[0], 0.94, t.y, RUN + 0.002, 0, t.y / 2, t.z, 0); k.box('szovet', c[1], 0.56, 0.014, RUN + 0.02, 0, t.y + 0.007, t.z, 0.004); k.box('szovet', c[1], 0.56, RISE, 0.014, 0, t.y - RISE / 2, t.z + RUN / 2 + 0.006, 0.003); k.cyl('fem', '#c79a3e', 0.007, 0.007, 0.62, 0, t.y + 0.012 - RISE, t.z + RUN / 2 + 0.014, [0, 0, Math.PI / 2], 8); }
    each(s => { for (let i = 0; i < N; i++) { const t = tread(i); k.lathe('fa', c[0], [[0.018, 0], [0.024, 0.08], [0.012, 0.2], [0.026, 0.42], [0.013, 0.66], [0.018, 0.84]], s * 0.45, t.y, t.z, [1, 1, 1], 10); } k.box('fa', c[2], 0.065, 0.055, LEN, s * 0.45, N * RISE / 2 + 0.94, 0, 0.02, [SL, 0, 0]); k.box('fa', c[2], 0.1, 1.12, 0.1, s * 0.45, 0.56, 1.44, 0.012); k.ball('fa', c[2], 0.075, s * 0.45, 1.18, 1.44); });
  },
};
