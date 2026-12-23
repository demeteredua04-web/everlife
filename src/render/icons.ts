import * as THREE from 'three';
import { rng, shade } from '../core/util';

/** Szent ikonok: saját, bizánci stílusú festések vászonra rajzolva. */
export const ICONS: [string, string][] = [['krisztus', 'Krisztus'], ['szuzanya', 'Szűzanya a Gyermekkel'], ['miklos', 'Szent Miklós'], ['istvan', 'Szent István király'], ['erzsebet', 'Árpád-házi Szent Erzsébet'], ['mihaly', 'Szent Mihály arkangyal']];
export type C = CanvasRenderingContext2D;
const W = 512, H = 680;
export const P = (c: C, f: () => void, fill?: string | CanvasGradient, stroke?: string, w = 2) => { c.beginPath(); f(); if (fill) { c.fillStyle = fill; c.fill(); } if (stroke) { c.strokeStyle = stroke; c.lineWidth = w; c.stroke(); } };
export const line = (c: C, p: number[], stroke: string, w: number) => P(c, () => { c.moveTo(p[0], p[1]); if (p.length === 4) c.lineTo(p[2], p[3]); else if (p.length === 6) c.quadraticCurveTo(p[2], p[3], p[4], p[5]); else c.bezierCurveTo(p[2], p[3], p[4], p[5], p[6], p[7]); }, undefined, stroke, w);

export function ground(c: C) {
  const r = rng(9), g = c.createLinearGradient(0, 0, W, H); g.addColorStop(0, '#e8c164'); g.addColorStop(0.45, '#d4a441'); g.addColorStop(1, '#b98529'); c.fillStyle = g; c.fillRect(0, 0, W, H);
  for (let i = 0; i < 2600; i++) { c.fillStyle = r() < 0.5 ? 'rgba(90,50,10,.05)' : 'rgba(255,240,190,.09)'; c.fillRect(r() * W, r() * H, 1 + r() * 14, 1 + r() * 2); }
}
function frame(c: C) { c.strokeStyle = '#6d1f1a'; c.lineWidth = 26; c.strokeRect(13, 13, W - 26, H - 26); c.strokeStyle = '#e9cb7c'; c.lineWidth = 3; c.strokeRect(27, 27, W - 54, H - 54); c.strokeStyle = '#3c120f'; c.lineWidth = 3; c.strokeRect(4, 4, W - 8, H - 8); }
export function halo(c: C, x: number, y: number, r: number, cross = false) {
  const g = c.createRadialGradient(x, y, r * 0.2, x, y, r); g.addColorStop(0, '#fbe7a6'); g.addColorStop(1, '#e2b553'); P(c, () => c.arc(x, y, r, 0, 7), g, '#7d2a1d', 4); P(c, () => c.arc(x, y, r - 9, 0, 7), undefined, 'rgba(140,85,20,.55)', 2);
  if (cross) { c.fillStyle = '#a8382a'; c.save(); c.beginPath(); c.arc(x, y, r - 10, 0, 7); c.clip(); c.fillRect(x - 20, y - r, 40, r); c.fillRect(x - r, y - 24, 2 * r, 40); c.restore(); }
  else for (let i = 0; i < 40; i++) { const a = (i / 40) * Math.PI * 2; P(c, () => c.arc(x + Math.cos(a) * (r - 20), y + Math.sin(a) * (r - 20), 2.2, 0, 7), 'rgba(130,75,15,.6)'); }
}
export interface Face { x: number; y: number; s: number; tilt?: number; hair?: string; beard?: 'hosszu' | 'rovid' | 'kerek'; beardC?: string; long?: boolean; young?: boolean; look?: number; bald?: boolean; brow?: string }
/** Arc: hosszúkás, mandulaszemű, meleg árnyalású. */
export function face(c: C, f: Face) {
  c.save(); c.translate(f.x, f.y); c.rotate(f.tilt ?? 0); c.scale(f.s, f.s); const hair = f.hair ?? '#4a2c1a', beard = f.beardC ?? hair, look = f.look ?? 0;
  if (f.long) P(c, () => { c.moveTo(-54, -40); c.bezierCurveTo(-60, -92, 60, -92, 54, -40); c.bezierCurveTo(66, 10, 62, 60, 74, 96); c.bezierCurveTo(50, 110, 30, 100, 22, 80); c.lineTo(-22, 80); c.bezierCurveTo(-34, 104, -54, 108, -72, 92); c.bezierCurveTo(-62, 58, -66, 10, -54, -40); }, hair);
  // nyak
  P(c, () => { c.moveTo(-22, 40); c.lineTo(-25, 100); c.lineTo(25, 100); c.lineTo(22, 40); }, '#a9713f');
  const g = c.createRadialGradient(6, -14, 6, 0, 0, 74); g.addColorStop(0, '#f0c795'); g.addColorStop(0.55, '#d9a26b'); g.addColorStop(1, '#9c6536');
  const oval = () => { c.moveTo(-43, -26); c.bezierCurveTo(-44, -84, 44, -84, 43, -26); c.bezierCurveTo(44, 14, 26, 58, 0, 62); c.bezierCurveTo(-26, 58, -44, 14, -43, -26); }; P(c, oval, g);
  // haj a homlok körül
  if (!f.bald) P(c, () => { c.moveTo(-48, 2); c.bezierCurveTo(-60, -96, 60, -96, 48, 2); c.bezierCurveTo(46, -30, 34, -54, 3, -58); c.bezierCurveTo(-34, -54, -46, -30, -48, 2); }, hair);
  else { P(c, () => { c.moveTo(-46, 4); c.bezierCurveTo(-56, -30, -46, -52, -36, -54); c.bezierCurveTo(-44, -34, -42, -14, -41, 4); }, hair); P(c, () => { c.moveTo(46, 4); c.bezierCurveTo(56, -30, 46, -52, 36, -54); c.bezierCurveTo(44, -34, 42, -14, 41, 4); }, hair); P(c, () => c.ellipse(0, -62, 12, 7, 0, 0, 7), hair); line(c, [-22, -46, 0, -52, 22, -46], 'rgba(120,70,30,.5)', 2); line(c, [-20, -38, 0, -43, 20, -38], 'rgba(120,70,30,.4)', 1.6); }
  if (f.beard) { const L = f.beard === 'hosszu' ? 96 : f.beard === 'kerek' ? 80 : 74; P(c, () => { c.moveTo(-43, -8); c.bezierCurveTo(-44, 38, -30, L - 8, f.beard === 'kerek' ? -6 : -7, L); c.quadraticCurveTo(0, L - (f.beard === 'kerek' ? -4 : 9), 7, L); c.bezierCurveTo(30, L - 8, 44, 38, 43, -8); c.bezierCurveTo(38, 14, 30, 24, 17, 22); c.quadraticCurveTo(0, 16, -17, 22); c.bezierCurveTo(-30, 24, -38, 14, -43, -8); }, beard); for (let i = -4; i <= 4; i++) line(c, [i * 8, 34, i * 7, 50, i * 4, L - 14], shade(beard, 0.22), 1.6); }
  // árnyékok, orr
  line(c, [-4, -22, -8, 4, -9, 13], 'rgba(110,62,28,.75)', 3); line(c, [-9, 13, 0, 21, 9, 13], '#8a5128', 2.6); line(c, [3, -24, 4, 2, 4, 10], 'rgba(255,238,205,.75)', 3.4);
  for (const s of [-1, 1]) {
    line(c, [s * 8, -24, s * 20, -33, s * 34, -23], f.brow ?? shade(hair, -0.25), 4); // szemöldök
    P(c, () => { c.moveTo(s * 9, -11); c.quadraticCurveTo(s * 20, -22, s * 33, -11); c.quadraticCurveTo(s * 20, -4, s * 9, -11); }, '#f3e8d3', '#4b2a16', 1.6);
    P(c, () => c.arc(s * 20 + look * 4, -12.5, 5.6, 0, 7), '#4a2d18'); P(c, () => c.arc(s * 20 + look * 4, -12.5, 2.6, 0, 7), '#160c06'); P(c, () => c.arc(s * 20 + look * 4 + 2, -14.6, 1.3, 0, 7), '#fff');
    line(c, [s * 8, -11, s * 20, -23.5, s * 35, -10], '#38200f', 2.8); line(c, [s * 12, -3, s * 21, 1, s * 31, -4], 'rgba(120,70,32,.55)', 2); line(c, [s * 24, 6, s * 30, 8, s * 34, 2], 'rgba(255,235,200,.55)', 3.2);
    if (f.young) P(c, () => c.ellipse(s * 25, 11, 9, 6, 0, 0, 7), 'rgba(210,100,75,.22)');
  }
  if (f.beard) { P(c, () => { c.moveTo(-20, 27); c.quadraticCurveTo(-9, 18, 0, 23); c.quadraticCurveTo(9, 18, 20, 27); c.quadraticCurveTo(8, 27, 0, 26); c.quadraticCurveTo(-8, 27, -20, 27); }, shade(beard, -0.12)); }
  P(c, () => { c.moveTo(-10, 31); c.quadraticCurveTo(-4, 27, 0, 29); c.quadraticCurveTo(4, 27, 10, 31); c.quadraticCurveTo(0, 38.5, -10, 31); }, '#a8503a'); line(c, [-10, 31, 0, 33, 10, 31], '#6b2a1c', 1.4);
  c.restore();
}
/** Ruha redőkkel. */
export function robe(c: C, path: () => void, color: string, folds: number[][], hi = 0.35) { P(c, path, color, shade(color, -0.45), 3); c.save(); c.beginPath(); path(); c.clip(); for (const f of folds) { line(c, f, shade(color, -0.35), 5); line(c, f.map((v, i) => (i % 2 ? v : v + 6)), shade(color, hi), 2.6); } c.restore(); }
/** Áldó jobb kéz. */
export function bless(c: C, x: number, y: number, s: number, flip = 1) { c.save(); c.translate(x, y); c.scale(s * flip, s); c.lineCap = 'round'; const sk = '#dfab74', ln = '#8a5128'; const fin = (p: number[], w: number) => { line(c, p, ln, w + 3); line(c, p, sk, w); }; fin([-9, 6, -13, -20, -12, -42], 9); fin([0, 4, -1, -24, 2, -46], 9); fin([9, 8, 12, -6, 3, -16], 9); fin([16, 14, 18, 2, 6, -8], 8.5); P(c, () => c.ellipse(4, 18, 19, 20, 0, 0, 7), sk, ln, 1.6); fin([-12, 22, -20, 6, -2, 0], 9); c.restore(); }
/** Oldalra nyúló, laza kéz mandzsettával. */
export function hand(c: C, x: number, y: number, s: number, rot: number, cuff: string) { c.save(); c.translate(x, y); c.rotate(rot); if (Math.abs(rot) > 1.6) c.scale(s, -s); else c.scale(s, s); c.lineCap = 'round'; const sk = '#dfab74', ln = '#8a5128'; for (const [a, b, l] of [[-2, 15, 62], [-6, 7, 74], [-9, -2, 78], [-11, -11, 70]] as number[][]) { const p = [6, b, 36, b + a * 0.4 - 3, l, b + a * 0.7 + 2]; line(c, p, ln, 12); line(c, p, sk, 9.4); } P(c, () => c.ellipse(2, 2, 27, 20, 0.05, 0, 7), sk); P(c, () => { c.moveTo(20, 21); c.quadraticCurveTo(0, 25, -22, 15); c.moveTo(-22, -13); c.quadraticCurveTo(-4, -20, 14, -17); }, undefined, ln, 1.8); line(c, [-2, -12, 14, -28, 32, -30], ln, 11); line(c, [-2, -12, 14, -28, 32, -30], sk, 8.6); P(c, () => { c.moveTo(-18, -24); c.lineTo(-70, -36); c.lineTo(-74, 40); c.lineTo(-20, 26); c.closePath(); }, cuff, shade(cuff, -0.45), 2.4); line(c, [-22, -23, -23, 25], '#e9cb7c', 5); c.restore(); }
export function book(c: C, x: number, y: number, s: number, rot: number) { c.save(); c.translate(x, y); c.rotate(rot); c.scale(s, s); c.fillStyle = '#f0e2bd'; c.fillRect(-40, -52, 86, 108); c.fillStyle = '#8c2a22'; c.fillRect(-46, -56, 84, 112); c.strokeStyle = '#e9cb7c'; c.lineWidth = 5; c.strokeRect(-41, -51, 74, 102); c.fillStyle = '#f1d27f'; c.fillRect(-9, -36, 10, 70); c.fillRect(-26, -18, 44, 10); for (const [a, b] of [[-32, -42], [24, -42], [-32, 42], [24, 42]]) P(c, () => c.arc(a, b, 5, 0, 7), '#2f6f7e', '#e9cb7c', 2); c.restore(); }
export function text(c: C, t: string, x: number, y: number, size = 34) { c.font = `bold ${size}px Georgia, "Times New Roman", serif`; c.textAlign = 'center'; c.fillStyle = '#7d2118'; c.fillText(t, x, y); }
const shoulders = (c: C, y: number, w = 190) => () => { c.moveTo(256 - 34, y); c.bezierCurveTo(256 - 90, y + 26, 256 - w, y + 44, 256 - w - 8, y + 150); c.lineTo(256 - w - 20, H); c.lineTo(256 + w + 20, H); c.lineTo(256 + w + 8, y + 150); c.bezierCurveTo(256 + w, y + 44, 256 + 90, y + 26, 256 + 34, y); c.closePath(); };
export const crossMark = (c: C, x: number, y: number, s: number, col: string) => { c.fillStyle = col; c.fillRect(x - s * 0.17, y - s, s * 0.34, s * 2); c.fillRect(x - s * 0.7, y - s * 0.5, s * 1.4, s * 0.34); };

export const DRAW: Record<string, (c: C) => void> = {
  krisztus(c) {
    halo(c, 256, 220, 142, true); robe(c, shoulders(c, 330), '#8c2f2a', [[250, 350, 240, 460, 250, 680], [300, 350, 300, 480, 320, 680], [200, 360, 180, 460, 200, 680]]);
    robe(c, () => { c.moveTo(286, 334); c.bezierCurveTo(380, 356, 462, 380, 470, 480); c.lineTo(480, 680); c.lineTo(230, 680); c.bezierCurveTo(300, 600, 330, 470, 286, 334); }, '#28507a', [[330, 370, 380, 480, 350, 680], [380, 390, 440, 500, 420, 680], [310, 380, 330, 500, 270, 670], [430, 420, 470, 520, 465, 680]]);
    robe(c, () => { c.moveTo(60, 500); c.bezierCurveTo(70, 400, 130, 366, 190, 350); c.bezierCurveTo(150, 430, 130, 560, 140, 680); c.lineTo(40, 680); c.closePath(); }, '#28507a', [[90, 440, 70, 560, 80, 680], [150, 380, 110, 500, 110, 680]]);
    c.fillStyle = '#e9cb7c'; c.fillRect(196, 352, 15, 330); face(c, { x: 256, y: 222, s: 1.42, hair: '#4a2a17', beard: 'rovid', long: true }); bless(c, 178, 520, 1.35); book(c, 372, 560, 1.12, 0.1); text(c, 'IC', 82, 118); text(c, 'XC', 430, 118); line(c, [60, 82, 104, 82], '#7d2118', 4); line(c, [408, 82, 452, 82], '#7d2118', 4);
  },
  szuzanya(c) {
    halo(c, 240, 206, 138); const veil = '#6b2233'; robe(c, () => { c.moveTo(240, 96); c.bezierCurveTo(330, 96, 346, 190, 340, 290); c.bezierCurveTo(400, 340, 460, 400, 470, 520); c.lineTo(486, 680); c.lineTo(26, 680); c.lineTo(48, 500); c.bezierCurveTo(60, 400, 100, 340, 144, 296); c.bezierCurveTo(130, 190, 150, 96, 240, 96); }, veil, [[120, 380, 90, 520, 100, 680], [170, 330, 150, 500, 190, 680], [330, 320, 410, 440, 430, 680], [160, 200, 156, 260, 176, 320], [326, 200, 330, 260, 316, 320]]);
    P(c, () => { c.moveTo(240, 122); c.bezierCurveTo(316, 124, 322, 220, 306, 290); c.quadraticCurveTo(250, 350, 178, 292); c.bezierCurveTo(158, 220, 166, 124, 240, 122); }, '#24425f'); face(c, { x: 242, y: 214, s: 1.3, tilt: 0.12, hair: '#24425f', brow: '#4a2c1a', young: true, look: 0.5 });
    line(c, [144, 296, 230, 400, 334, 292], '#e9cb7c', 6); line(c, [150, 190, 150, 100, 240, 100], '#e9cb7c', 5); line(c, [240, 100, 332, 100, 334, 190], '#e9cb7c', 5); for (const [x, y] of [[240, 112], [120, 400]]) { P(c, () => c.arc(x, y, 5, 0, 7), '#f6dd8d'); for (let i = 0; i < 8; i++) line(c, [x, y, x + Math.cos(i * 0.785) * 15, y + Math.sin(i * 0.785) * 15], '#f6dd8d', 2.6); }
    // a Gyermek
    halo(c, 356, 388, 66, true); robe(c, () => { c.moveTo(334, 436); c.bezierCurveTo(296, 460, 286, 520, 300, 620); c.quadraticCurveTo(360, 660, 424, 616); c.bezierCurveTo(430, 540, 420, 460, 378, 436); c.closePath(); }, '#d58b34', [[330, 460, 320, 540, 340, 630], [370, 460, 390, 540, 380, 630], [310, 520, 350, 560, 410, 540]], 0.5); face(c, { x: 356, y: 392, s: 0.66, hair: '#6a3f1f', young: true, look: -0.6 }); bless(c, 306, 520, 0.6);
    hand(c, 196, 596, 1.15, 0.05, '#8a2f42'); hand(c, 402, 640, 0.85, Math.PI - 0.12, '#8a2f42');
    text(c, 'MP', 78, 108, 32); text(c, 'ΘY', 436, 108, 32); line(c, [54, 74, 102, 74], '#7d2118', 4); line(c, [412, 74, 460, 74], '#7d2118', 4);
  },
  miklos(c) {
    halo(c, 256, 214, 138); robe(c, shoulders(c, 326), '#8a2b2b', [[120, 400, 90, 520, 100, 680], [170, 370, 150, 520, 170, 680], [350, 370, 370, 520, 350, 680], [410, 400, 430, 520, 430, 680]]);
    P(c, () => { c.moveTo(170, 346); c.quadraticCurveTo(256, 420, 342, 346); c.lineTo(330, 420); c.lineTo(292, 430); c.lineTo(296, 680); c.lineTo(216, 680); c.lineTo(220, 430); c.lineTo(182, 420); c.closePath(); }, '#f3ecd9', '#b9a77d', 3); crossMark(c, 256, 500, 34, '#28507a'); crossMark(c, 256, 620, 34, '#28507a'); crossMark(c, 196, 392, 20, '#28507a'); crossMark(c, 316, 392, 20, '#28507a');
    face(c, { x: 256, y: 222, s: 1.4, hair: '#e6e0d3', beard: 'kerek', bald: true }); bless(c, 150, 530, 1.25); book(c, 378, 560, 1.1, 0.08); text(c, 'Szent', 92, 96, 27); text(c, 'Miklós', 424, 96, 27);
  },
  istvan(c) {
    halo(c, 256, 226, 140); robe(c, shoulders(c, 336), '#a5342b', [[130, 400, 100, 520, 110, 680], [180, 380, 170, 520, 190, 680], [340, 380, 350, 520, 330, 680], [400, 400, 420, 520, 420, 680]]);
    P(c, () => { c.moveTo(150, 354); c.quadraticCurveTo(256, 440, 362, 354); c.lineTo(380, 384); c.quadraticCurveTo(256, 486, 132, 384); c.closePath(); }, '#e2b553', '#7d2a1d', 3); for (let i = 0; i < 7; i++) { const t = (i + 0.5) / 7, x = 146 + t * 220, y = 372 + Math.sin(t * Math.PI) * 60; P(c, () => c.arc(x, y, 8, 0, 7), i % 2 ? '#2f6f7e' : '#b3322b', '#fbe7a6', 2); }
    c.fillStyle = '#e2b553'; c.fillRect(236, 452, 40, 230); for (let i = 0; i < 4; i++) crossMark(c, 256, 490 + i * 54, 15, '#7d2a1d'); face(c, { x: 256, y: 236, s: 1.36, hair: '#5b3a22', beard: 'hosszu', long: true });
    // korona pántokkal és kereszttel
    P(c, () => { c.moveTo(188, 170); c.lineTo(184, 128); c.quadraticCurveTo(256, 100, 328, 128); c.lineTo(324, 170); c.quadraticCurveTo(256, 146, 188, 170); }, '#e8bd58', '#7d2a1d', 3); P(c, () => { c.moveTo(190, 126); c.quadraticCurveTo(256, 40, 322, 126); }, undefined, '#e8bd58', 12); line(c, [256, 80, 256, 118], '#e8bd58', 12); crossMark(c, 259, 62, 20, '#e8bd58'); for (let i = 0; i < 5; i++) P(c, () => c.arc(200 + i * 28, 146 - Math.sin((i / 4) * Math.PI) * 12, 7, 0, 7), i % 2 ? '#2f6f7e' : '#b3322b', '#fbe7a6', 2);
    // országalma, jogar
    P(c, () => c.arc(382, 540, 40, 0, 7), '#e8bd58', '#7d2a1d', 3); line(c, [343, 540, 421, 540], '#7d2a1d', 4); crossMark(c, 382, 482, 20, '#e8bd58'); line(c, [128, 640, 142, 430], '#e8bd58', 11); P(c, () => c.arc(143, 420, 17, 0, 7), '#cfe3e6', '#7d2a1d', 3); P(c, () => c.ellipse(136, 540, 23, 26, 0, 0, 7), '#dfab74', '#8a5128', 2); P(c, () => c.ellipse(384, 574, 30, 17, 0, 0, 7), '#dfab74', '#8a5128', 2); text(c, 'Szent', 92, 96, 27); text(c, 'István', 424, 96, 27);
  },
  erzsebet(c) {
    halo(c, 256, 214, 138); robe(c, shoulders(c, 330), '#3f6b57', [[120, 400, 100, 520, 110, 680], [180, 370, 160, 520, 180, 680], [340, 370, 360, 520, 340, 680], [410, 400, 430, 520, 430, 680]]);
    robe(c, () => { c.moveTo(256, 104); c.bezierCurveTo(350, 104, 352, 220, 350, 300); c.quadraticCurveTo(352, 380, 392, 430); c.quadraticCurveTo(256, 470, 120, 430); c.quadraticCurveTo(160, 380, 162, 300); c.bezierCurveTo(160, 220, 162, 104, 256, 104); }, '#f0e8d6', [[180, 220, 176, 330, 150, 420], [332, 220, 336, 330, 362, 420], [230, 350, 226, 400, 210, 440], [284, 350, 288, 400, 300, 440]], 0.6);
    face(c, { x: 256, y: 222, s: 1.32, hair: '#8a5a32', young: true }); P(c, () => { c.moveTo(196, 136); c.lineTo(190, 92); c.lineTo(222, 116); c.lineTo(256, 80); c.lineTo(290, 116); c.lineTo(322, 92); c.lineTo(316, 136); c.quadraticCurveTo(256, 118, 196, 136); }, '#e8bd58', '#7d2a1d', 3);
    P(c, () => { c.moveTo(130, 520); c.quadraticCurveTo(256, 470, 382, 520); c.quadraticCurveTo(360, 640, 256, 650); c.quadraticCurveTo(152, 640, 130, 520); }, '#f0e8d6', '#b9a77d', 3); const r = rng(5); for (let i = 0; i < 17; i++) { const x = 160 + r() * 192, y = 506 + r() * 58, q = 15 + r() * 6, k = r() < 0.6 ? '#b8283a' : '#e58a96'; P(c, () => c.ellipse(x + 16, y + 11, 12, 6, 0.6, 0, 7), '#4d7a3f'); P(c, () => c.arc(x, y, q, 0, 7), k, shade(k, -0.4), 1.6); P(c, () => c.arc(x, y, q * 0.6, 0.6, 5), undefined, shade(k, 0.35), 2.4); P(c, () => c.arc(x, y, q * 0.26, 0, 5), undefined, shade(k, -0.35), 2); }
    for (const s of [-1, 1]) P(c, () => c.ellipse(256 + s * 116, 556, 18, 28, s * 0.3, 0, 7), '#dfab74', '#8a5128', 2); text(c, 'Szent', 88, 96, 27); text(c, 'Erzsébet', 418, 96, 24);
  },
  mihaly(c) {
    for (const s of [-1, 1]) { P(c, () => { c.moveTo(256 + s * 60, 360); c.bezierCurveTo(256 + s * 120, 230, 256 + s * 210, 210, 256 + s * 216, 330); c.bezierCurveTo(256 + s * 224, 460, 256 + s * 190, 600, 256 + s * 150, 670); c.bezierCurveTo(256 + s * 130, 560, 256 + s * 110, 460, 256 + s * 60, 360); }, '#b9773a', '#5d3215', 3); for (let i = 0; i < 9; i++) line(c, [256 + s * (90 + i * 10), 330 + i * 8, 256 + s * (150 + i * 6), 400 + i * 20, 256 + s * (146 + i * 7), 640 - i * 22], i % 2 ? '#f0cf83' : '#7d4a20', 3); }
    halo(c, 256, 214, 134); robe(c, shoulders(c, 330, 140), '#a5342b', [[170, 380, 160, 520, 170, 680], [340, 380, 350, 520, 340, 680]]); P(c, () => { c.moveTo(190, 366); c.quadraticCurveTo(256, 400, 322, 366); c.lineTo(334, 560); c.quadraticCurveTo(256, 596, 178, 560); c.closePath(); }, '#d4a441', '#5d3215', 3); for (let i = 0; i < 6; i++) for (let j = 0; j < 6; j++) P(c, () => c.arc(200 + j * 22.5, 414 + i * 26 + Math.sin((j / 5) * Math.PI) * 14, 11, 0.1, 3.04), undefined, '#7d4a20', 2.6); crossMark(c, 256, 452, 30, '#7d2a1d');
    face(c, { x: 256, y: 222, s: 1.34, hair: '#7a4a24', long: true, young: true }); line(c, [196, 158, 256, 132, 316, 158], '#f3ecd9', 7); P(c, () => c.arc(256, 144, 8, 0, 7), '#b3322b', '#fbe7a6', 2.4);
    line(c, [112, 660, 112, 330], '#d8d8d2', 17); line(c, [112, 660, 112, 330], '#8a8d92', 3); P(c, () => { c.moveTo(103, 332); c.lineTo(112, 296); c.lineTo(121, 332); }, '#d8d8d2'); line(c, [74, 560, 150, 560], '#e8bd58', 13); P(c, () => c.ellipse(114, 600, 23, 27, 0, 0, 7), '#dfab74', '#8a5128', 2); P(c, () => c.arc(394, 560, 46, 0, 7), 'rgba(190,220,232,.9)', '#7d2a1d', 4); crossMark(c, 394, 566, 26, '#a8382a'); text(c, 'Szent', 88, 96, 27); text(c, 'Mihály', 424, 96, 27);
  },
};
const cache = new Map<string, THREE.Texture>();
export const tex = (k: string, w: number, h: number, f: (c: C) => void) => { let t = cache.get(k); if (t) return t; const cv = document.createElement('canvas'); cv.width = w; cv.height = h; f(cv.getContext('2d')!); t = new THREE.CanvasTexture(cv); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; cache.set(k, t); return t; };
export const iconCanvas = (id: string) => iconTexture(id).image as HTMLCanvasElement;
export const iconTexture = (id: string) => tex('i:' + id, W, H, c => { ground(c); c.lineJoin = 'round'; (DRAW[id] ?? DRAW.krisztus)(c); frame(c); });
const mats = new Map<string, THREE.Material>();
export function iconMaterial(id: string) { let m = mats.get(id); if (!m) mats.set(id, (m = new THREE.MeshStandardMaterial({ map: iconTexture(id), roughness: 0.45, envMapIntensity: 0.5 }))); return m; }
/** Színes templomablak kereszttel. */
export function stainedMaterial(color: string) {
  const k = 'u:' + color; let m = mats.get(k); if (m) return m;
  const t = tex(k, 256, 512, c => { const r = rng(21), cols = [color, shade(color, 0.3), '#c23a3a', '#e6b93c', '#3a7a5a', '#6a4a9a', '#d98a3a']; c.fillStyle = '#20201f'; c.fillRect(0, 0, 256, 512); for (let j = 0; j < 12; j++) for (let i = 0; i < 6; i++) { const x = i * 42.7, y = j * 42.7; c.fillStyle = cols[Math.floor(r() * cols.length)]; c.beginPath(); if ((i + j) % 2) { c.moveTo(x + 21, y + 2); c.lineTo(x + 41, y + 21); c.lineTo(x + 21, y + 41); c.lineTo(x + 2, y + 21); } else c.rect(x + 2, y + 2, 38.7, 38.7); c.closePath(); c.fill(); } c.fillStyle = '#20201f'; c.fillRect(100, 116, 56, 300); c.fillRect(44, 186, 168, 56); c.fillStyle = '#ffe7a0'; c.fillRect(105, 121, 46, 290); c.fillRect(49, 191, 158, 46); c.fillStyle = '#c23a3a'; c.beginPath(); c.arc(128, 214, 17, 0, 7); c.fill(); });
  m = new THREE.MeshStandardMaterial({ map: t, emissive: '#ffffff', emissiveMap: t, emissiveIntensity: 0.32, roughness: 0.25, side: THREE.DoubleSide }); mats.set(k, m); return m;
}
