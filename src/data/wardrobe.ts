/** A saját szabású ruhák leírása. Magasságok az alaptest rajzán, deciméterben: lépés −1, derék 1,8, mell 3,5, vállak 5,2, nyak 5,9. */
import type { Fabric } from '../render/people/fabric';
export interface Cut { top?: number; hem?: number; curve?: number; leg?: number; legSide?: number; /** 0 ujjatlan, 1 könyök, 2 csukló */ sleeve?: number; side?: number; neck?: 'garbo' | 'magasnyak' | 'kerek' | 'bo' | 'hajo' | 'v' | 'negyzet' | 'pant' | 'szelespant' | 'valltalan' | 'nyakpant'; open?: number; openTop?: number; openLow?: number; /** csak egy sáv a nyakvonal mentén */ band?: 'gallér' | 'kihajto' | 'kapucni'; shoe?: 'mokaszin' | 'hegyes' | 'szandal' | 'papucs' | 'belelt' | 'pantos' }
export interface SewnPart { kind?: 'test'; cut: Cut; fab: Fabric; rank: number; ease?: number; loose?: number; drop?: number; sleeve?: [number, number, number]; leg?: [number, number, number]; rib?: number; ribTight?: number; cuff?: number; legCuff?: number; puffer?: number; crease?: number; wrinkle?: number; flare?: number; waist?: number; long?: number; droop?: number; col?: number; trim?: number; /** cipőtalp vastagsága */ sole?: number }
export interface SkirtPart { kind: 'szoknya'; fab: Fabric; top: number; hem: number; flare: number; folds?: number; depth?: number; tight?: number; tiers?: number; slit?: number; open?: number; ease?: number; sharp?: boolean; mermaid?: number; col?: number; trim?: number; rank?: number }
export type Extra = 'ov' | 'gombok' | 'cipzar' | 'gallér' | 'kihajto' | 'kapucni' | 'masni' | 'derekpant' | 'megkoto' | 'zsinor' | 'zsebek' | 'nyakmasni' | 'nyakkendo' | 'csokor';
export interface Sewing { parts: (SewnPart | SkirtPart)[]; extra?: Extra[] }
const T = (fab: Fabric, cut: Cut, o: Partial<SewnPart> = {}): SewnPart => ({ fab, cut, rank: 5.2, ...o });
const sk = (fab: Fabric, hem: number, flare: number, o: Partial<SkirtPart> = {}): SkirtPart => ({ kind: 'szoknya', fab, top: 1, hem, flare, ...o });
/** Nadrág: a szélesség combnál, térdnél és alul, méterben. */
const N = (fab: Fabric, leg: number, w: [number, number, number] | undefined, o: Partial<SewnPart> = {}, top = 1.72): SewnPart => ({ fab, rank: 4, cut: { top, leg }, leg: w, ease: 0.0035, long: leg < -7 ? 0.05 : 0, ...o });
const L = -7.35, KNIT: Partial<SewnPart> = { rib: 0.42, cuff: 0.26 }, crop = 1.35;
export const SEWING: Record<string, Sewing> = {
  // --- papi alsóruhák
  alba: { parts: [T('pamut', { hem: 1.5, sleeve: 1.99, neck: 'magasnyak' }, { ease: 0.01, loose: 0.8, sleeve: [0.022, 0.036, 0.05], wrinkle: 0.004 }), sk('pamut', 0.2, 0.09, { folds: 15, depth: 0.012 }), sk('csipke', 0.055, 0.1, { top: 0.27, folds: 15, depth: 0.012, ease: 0.012 }), sk('szovet', 0.045, 0.084, { top: 0.24, folds: 15, depth: 0.012, col: 1, rank: 3 })] },
  sticharion: { parts: [T('szaten', { hem: 1.5, sleeve: 1.99, neck: 'magasnyak' }, { ease: 0.01, loose: 0.8, sleeve: [0.02, 0.03, 0.04], wrinkle: 0.004, trim: 1 }), sk('szaten', 0.045, 0.11, { folds: 13, depth: 0.013, trim: 1 })] },
  reverenda: { parts: [T('szovet', { hem: 1.5, sleeve: 1.96, neck: 'magasnyak' }, { ease: 0.008, loose: 0.7, waist: 0.3, sleeve: [0.01, 0.012, 0.014] }), sk('szovet', 0.045, 0.08, { folds: 7, depth: 0.009 })], extra: ['gombok', 'derekpant'] },
  // --- női felsők
  garbos_bo: { parts: [T('kotott', { hem: 0.75, sleeve: 1.35, neck: 'garbo' }, { ...KNIT, ease: 0.02, loose: 0.85, sleeve: [0.032, 0.045, 0.05], wrinkle: 0.004, cuff: 0.18 })] },
  garbos_dudor: { parts: [T('bordas', { hem: 1.15, sleeve: 1.98, neck: 'garbo' }, { ...KNIT, ease: 0.013, loose: 0.7, sleeve: [0.016, 0.028, 0.045], wrinkle: 0.003 })] },
  garbo: { parts: [T('bordas', { hem: 0.2, sleeve: 1.97, neck: 'garbo' }, { rank: 2.2, ease: 0.0022, sleeve: [0.0025, 0.0025, 0.0025] })] },
  bo_pulover: { parts: [T('gyapju', { hem: 0.35, sleeve: 1.98, neck: 'kerek' }, { ...KNIT, ease: 0.02, loose: 0.85, sleeve: [0.024, 0.036, 0.042], wrinkle: 0.005 })] },
  dudoros_kotott: { parts: [T('kotott', { hem: 0.9, sleeve: 1.98, neck: 'kerek' }, { ...KNIT, ease: 0.018, loose: 0.8, sleeve: [0.026, 0.044, 0.058], wrinkle: 0.004 })] },
  csavart_pulover: { parts: [T('csavart', { hem: 0.6, sleeve: 1.98, neck: 'kerek' }, { ...KNIT, ease: 0.016, loose: 0.75, sleeve: [0.02, 0.026, 0.032] })] },
  ejtett_pulover: { parts: [T('gyapju', { hem: 0.6, sleeve: 1.98, neck: 'hajo' }, { ...KNIT, ease: 0.015, loose: 0.8, sleeve: [0.022, 0.03, 0.036], wrinkle: 0.004 })] },
  vallfedetlen: { parts: [T('pamut', { hem: 0.75, sleeve: 1.97, neck: 'valltalan' }, { rank: 2.2, ease: 0.0028, loose: 0.12, sleeve: [0.003, 0.003, 0.003], wrinkle: 0.0008 })] },
  vallfedetlen_rovid: { parts: [T('pamut', { hem: 0.75, sleeve: 0.42, neck: 'valltalan' }, { rank: 2.2, ease: 0.0028, loose: 0.12, sleeve: [0.004, 0.004, 0.004] })] },
  bordas_triko: { parts: [T('bordas', { hem: 0.6, side: 1.5, sleeve: 0, neck: 'szelespant' }, { rank: 2.2, ease: 0.0026, loose: 0.15 })] },
  sima_trikofelso: { parts: [T('pamut', { hem: 0.2, sleeve: 0.5, neck: 'kerek' }, { rank: 2.2, ease: 0.003, loose: 0.2, sleeve: [0.005, 0.007, 0.007] })] },
  pantos_kockas: { parts: [T('pamut', { hem: 0.85, sleeve: 0, side: 1.55, neck: 'pant' }, { ease: 0.0032, loose: 0.3, flare: 0.012 })], extra: ['nyakmasni'] },
  fodros_bluz: { parts: [T('selyem', { hem: 0.8, sleeve: 0.55, neck: 'negyzet' }, { rank: 2.2, ease: 0.005, loose: 0.4, sleeve: [0.018, 0.045, 0.045], wrinkle: 0.003 })], extra: ['nyakmasni'] },
  noi_ing: { parts: [T('pamut', { hem: 0.2, sleeve: 1.96, neck: 'v' }, { rank: 2.2, ease: 0.009, loose: 0.7, waist: 0.35, sleeve: [0.012, 0.016, 0.02], cuff: 0.14, wrinkle: 0.003 })], extra: ['gallér', 'gombok'] },
  masnis_bluz: { parts: [T('szaten', { hem: 0.2, sleeve: 1.97, neck: 'magasnyak' }, { rank: 2.2, ease: 0.008, loose: 0.65, waist: 0.35, sleeve: [0.012, 0.024, 0.04], cuff: 0.16, wrinkle: 0.004 })], extra: ['nyakmasni'] },
  konyokig_kotott: { parts: [T('bordas', { hem: 0.2, sleeve: 1.05, neck: 'kerek' }, { rank: 2.2, ease: 0.003, loose: 0.2, sleeve: [0.004, 0.005, 0.005] })] },
  mellenyes: { parts: [T('szovet', { hem: 0.35, sleeve: 0, side: 1.6, neck: 'v' }, { ease: 0.007, loose: 0.55, waist: 0.6 })], extra: ['gombok'] },
  // --- férfi felsők
  ferfi_garbo: { parts: [T('bordas', { hem: 0.1, sleeve: 1.97, neck: 'garbo' }, { ease: 0.005, loose: 0.5, sleeve: [0.005, 0.005, 0.005], rib: 0.3, cuff: 0.2 })] },
  ferfi_pulover: { parts: [T('gyapju', { hem: 0.05, sleeve: 1.97, neck: 'kerek' }, { ...KNIT, ease: 0.012, loose: 0.8, sleeve: [0.009, 0.011, 0.013], wrinkle: 0.003 })] },
  ferfi_csavart: { parts: [T('csavart', { hem: 0.05, sleeve: 1.97, neck: 'kerek' }, { ...KNIT, ease: 0.013, loose: 0.8, sleeve: [0.014, 0.017, 0.019] })] },
  flanel: { parts: [T('gyapju', { hem: -0.25, curve: 0.3, sleeve: 1.96, neck: 'v' }, { ease: 0.011, loose: 0.85, sleeve: [0.012, 0.014, 0.016], cuff: 0.14, wrinkle: 0.004 })], extra: ['gallér', 'gombok'] },
  len_ing: { parts: [T('pamut', { hem: -0.2, curve: 0.3, sleeve: 0.72, neck: 'v' }, { ease: 0.012, loose: 0.9, sleeve: [0.014, 0.022, 0.022], wrinkle: 0.005 })], extra: ['gallér', 'gombok'] },
  henley: { parts: [T('pamut', { hem: 0, sleeve: 1.95, neck: 'kerek' }, { ease: 0.005, loose: 0.6, sleeve: [0.005, 0.006, 0.006], rib: 0.12, cuff: 0.1, wrinkle: 0.002 })], extra: ['gombok'] },
  bo_polo: { parts: [T('pamut', { hem: -0.05, sleeve: 0.85, neck: 'kerek' }, { ease: 0.013, loose: 0.9, sleeve: [0.017, 0.028, 0.028], wrinkle: 0.004 })] },
  galleros_kotott: { parts: [T('bordas', { hem: 0.1, sleeve: 0.78, neck: 'v' }, { ease: 0.008, loose: 0.75, sleeve: [0.01, 0.014, 0.012], rib: 0.3, cuff: 0.14 })], extra: ['gallér'] },
  ferfi_ujjatlan: { parts: [T('sport', { hem: 0, sleeve: 0, side: 2.0, neck: 'kerek' }, { ease: 0.009, loose: 0.85, wrinkle: 0.003 })] },
  ferfi_triko: { parts: [T('bordas', { hem: 0.1, sleeve: 0, side: 1.62, neck: 'szelespant' }, { rank: 2.2, ease: 0.003, loose: 0.3 })] },
  vekony_kotott: { parts: [T('gyapju', { hem: 0.2, sleeve: 1.97, neck: 'kerek' }, { rank: 2.2, ease: 0.005, loose: 0.45, sleeve: [0.005, 0.006, 0.006], cuff: 0.14 })] },
  cipzaras_nyaku: { parts: [T('kotott', { hem: 0.05, sleeve: 1.97, neck: 'magasnyak' }, { ...KNIT, ease: 0.011, loose: 0.75, sleeve: [0.012, 0.015, 0.017] })], extra: ['cipzar'] },
  nyitott_ing: { parts: [T('pamut', { hem: -0.25, curve: 0.25, sleeve: 0.85, neck: 'v', open: 0.5, openTop: 0.2 }, { rank: 7, ease: 0.016, loose: 0.9, sleeve: [0.018, 0.026, 0.026], wrinkle: 0.004 })], extra: ['gallér', 'gombok'] },
  ingdzseki: { parts: [T('gyapju', { hem: 0.15, sleeve: 1.96, neck: 'v', open: 0.3, openTop: 0.18 }, { rank: 7, ease: 0.018, loose: 0.85, sleeve: [0.018, 0.019, 0.02], cuff: 0.1 })], extra: ['gallér', 'gombok'] },
  bomber: { parts: [T('sport', { hem: 0.45, sleeve: 1.97, neck: 'magasnyak', open: 0.34, openTop: 0.12 }, { rank: 7, ease: 0.022, loose: 0.9, sleeve: [0.026, 0.028, 0.03], rib: 0.35, cuff: 0.2, wrinkle: 0.005 })] },
  baranygalleros: { parts: [T('bor', { hem: 0.45, sleeve: 1.96, neck: 'v', open: 0.36, openTop: 0.22 }, { rank: 7, ease: 0.023, loose: 0.9, sleeve: [0.025, 0.026, 0.026], wrinkle: 0.003 })], extra: ['kihajto'] },
  inges_pulover: { parts: [T('gyapju', { hem: 0.1, sleeve: 1.93, neck: 'kerek' }, { ...KNIT, ease: 0.013, loose: 0.75, sleeve: [0.008, 0.01, 0.012] }), T('pamut', { hem: 0.6, sleeve: 2.05, neck: 'magasnyak' }, { rank: 2.2, ease: 0.003, sleeve: [0.004, 0.005, 0.006], col: 1 })], extra: ['gallér'] },
  nyakkendos_pulover: { parts: [T('gyapju', { hem: 0.1, sleeve: 1.93, neck: 'v' }, { ...KNIT, ease: 0.012, loose: 0.7, sleeve: [0.007, 0.01, 0.012] }), T('pamut', { hem: 0.6, sleeve: 2.05, neck: 'magasnyak' }, { rank: 2.2, ease: 0.003, sleeve: [0.004, 0.005, 0.006], col: 1 })], extra: ['gallér', 'nyakkendo'] },
  ing_nyakkendo: { parts: [T('pamut', { hem: 0.2, sleeve: 1.98, neck: 'magasnyak' }, { rank: 2.2, ease: 0.007, loose: 0.6, sleeve: [0.005, 0.007, 0.008], cuff: 0.13, wrinkle: 0.002 })], extra: ['gallér', 'gombok', 'nyakkendo'] },
  ing_csokor: { parts: [T('pamut', { hem: 0.2, sleeve: 1.98, neck: 'magasnyak' }, { rank: 2.2, ease: 0.007, loose: 0.6, sleeve: [0.005, 0.007, 0.008], cuff: 0.13, wrinkle: 0.0015 })], extra: ['gallér', 'gombok', 'csokor'] },
  nyitott_galler: { parts: [T('pamut', { hem: 0.2, sleeve: 1.98, neck: 'v' }, { rank: 2.2, ease: 0.008, loose: 0.65, sleeve: [0.006, 0.008, 0.009], cuff: 0.13, wrinkle: 0.003 })], extra: ['gallér', 'gombok'] },
  ferfi_zako: { parts: [T('szovet', { hem: -0.75, sleeve: 1.93, neck: 'v', open: 0.02, openTop: 0.5, openLow: 0.5 }, { rank: 7, ease: 0.016, loose: 0.8, waist: 0.35, sleeve: [0.012, 0.012, 0.012] })], extra: ['kihajto', 'gombok'] },
  // --- mindkettő
  kapucnis: { parts: [T('pamut', { hem: 0.05, sleeve: 1.98, neck: 'kerek' }, { ...KNIT, ease: 0.02, loose: 0.9, sleeve: [0.024, 0.032, 0.036], wrinkle: 0.006 })], extra: ['kapucni', 'zsinor', 'zsebek'] },
  cipzaros_sport: { parts: [T('sport', { hem: 0.7, sleeve: 1.97, neck: 'magasnyak' }, { ease: 0.003, loose: 0.15, sleeve: [0.003, 0.003, 0.003], trim: 1 })], extra: ['cipzar'] },
  csikos_galleros: { parts: [T('kotott', { hem: 0.1, sleeve: 1.97, neck: 'v' }, { ...KNIT, ease: 0.015, loose: 0.85, sleeve: [0.018, 0.024, 0.028] })], extra: ['gallér'] },
  // --- kabátok, kardigánok (bármi fölé)
  kardigan: { parts: [T('kotott', { hem: 0.9, sleeve: 1.97, neck: 'bo', open: 0.34, openTop: 0.12 }, { rank: 7, ease: 0.012, loose: 0.6, sleeve: [0.01, 0.012, 0.014], rib: 0.3, cuff: 0.22 })], extra: ['gombok'] },
  gombolt_kardigan: { parts: [T('kotott', { hem: 0.4, sleeve: 1.97, neck: 'v', open: 0.02 }, { rank: 7, ease: 0.014, loose: 0.75, sleeve: [0.016, 0.022, 0.028], rib: 0.35, cuff: 0.24 })], extra: ['gombok'] },
  noi_zako: { parts: [T('szovet', { hem: -0.55, sleeve: 1.93, neck: 'v', open: 0.2, openTop: 0.42, openLow: 0.35 }, { rank: 7, ease: 0.017, loose: 0.8, waist: 0.45, sleeve: [0.017, 0.018, 0.02] })], extra: ['kihajto', 'gombok'] },
  kiskabat: { parts: [T('gyapju', { hem: 1.0, sleeve: 1.9, neck: 'kerek', open: 0.16 }, { rank: 7, ease: 0.016, loose: 0.75, sleeve: [0.016, 0.017, 0.018], trim: 1 })], extra: ['gombok'] },
  bordzseki: { parts: [T('bor', { hem: 0.75, sleeve: 1.97, neck: 'v', open: 0.42, openTop: 0.32 }, { rank: 7, ease: 0.021, loose: 0.85, sleeve: [0.024, 0.024, 0.024], rib: 0.25, cuff: 0.16, wrinkle: 0.004, trim: 1 })], extra: ['kihajto'] },
  farmerdzseki: { parts: [T('farmer', { hem: 0.7, sleeve: 1.96, neck: 'v', open: 0.36, openTop: 0.18 }, { rank: 7, ease: 0.018, loose: 0.85, sleeve: [0.019, 0.019, 0.019], cuff: 0.12, wrinkle: 0.003 })], extra: ['gallér', 'gombok'] },
  baranybunda: { parts: [T('barany', { hem: 0.8, sleeve: 1.95, neck: 'v', open: 0.3, openTop: 0.25 }, { rank: 7, ease: 0.025, loose: 0.85, sleeve: [0.026, 0.027, 0.028] })], extra: ['kihajto', 'gombok'] },
  hosszu_kabat: { parts: [T('gyapju', { hem: 1.5, sleeve: 1.97, neck: 'v', open: 0.36, openTop: 0.4, openLow: 0.05 }, { rank: 7, ease: 0.02, loose: 0.85, sleeve: [0.022, 0.022, 0.024] }), sk('gyapju', 0.27, 0.075, { open: 0.33, ease: 0.026, folds: 5, depth: 0.007, rank: 7 })], extra: ['kihajto'] },
  ballonkabat: { parts: [T('pamut', { hem: 1.5, sleeve: 1.96, neck: 'v', open: 0.24, openTop: 0.46 }, { rank: 7, ease: 0.02, loose: 0.8, sleeve: [0.022, 0.022, 0.026], cuff: 0.1 }), sk('pamut', 0.33, 0.12, { open: 0.24, ease: 0.024, folds: 7, depth: 0.011, rank: 7 })], extra: ['kihajto', 'megkoto', 'gombok'] },
  pufikabat: { parts: [T('pufi', { hem: 0.5, sleeve: 1.97, neck: 'magasnyak', open: 0.3, openTop: 0.22 }, { rank: 7, ease: 0.024, loose: 0.85, sleeve: [0.028, 0.028, 0.026], puffer: 0.016, cuff: 0.08 })], extra: ['kapucni'] },
  puhamelleny: { parts: [T('pufi', { hem: 0.4, sleeve: 0, side: 1.78, neck: 'magasnyak', open: 0.28, openTop: 0.2 }, { rank: 7, ease: 0.022, loose: 0.85, puffer: 0.015 })] },
  sidzseki: { parts: [T('sport', { hem: -0.4, sleeve: 1.99, neck: 'magasnyak' }, { rank: 7, ease: 0.03, loose: 0.95, sleeve: [0.032, 0.034, 0.032], cuff: 0.08, wrinkle: 0.007, trim: 1 })], extra: ['cipzar', 'kapucni'] },
  // --- nadrágok
  boszaru_farmer: { parts: [N('farmer', L, [0.098, 0.105, 0.128])], extra: ['derekpant', 'gombok'] },
  trapez_farmer: { parts: [N('farmer', L, [0.082, 0.073, 0.16])], extra: ['derekpant', 'gombok'] },
  egyenes_farmer: { parts: [N('farmer', L, [0.092, 0.079, 0.083])], extra: ['derekpant', 'gombok'] },
  bo_szovet: { parts: [N('szovet', L, [0.104, 0.115, 0.138], { crease: 0.007 })], extra: ['derekpant'] },
  chino: { parts: [N('szovet', L, [0.094, 0.075, 0.072])], extra: ['derekpant', 'gombok'] },
  oldalzsebes: { parts: [N('szovet', L, [0.108, 0.106, 0.104], { wrinkle: 0.005, ease: 0.006 })], extra: ['derekpant', 'gombok', 'zsebek'] },
  ferfi_farmersort: { parts: [N('farmer', -3.2, [0.112, 0.112, 0.112], { ease: 0.007 })], extra: ['derekpant', 'gombok'] },
  eles_nadrag: { parts: [N('szovet', L, [0.098, 0.088, 0.085], { crease: 0.006 })], extra: ['ov'] },
  farmersort: { parts: [N('farmer', -1.95, [0.107, 0.11, 0.11], { cut: { top: 1.72, leg: -1.95, legSide: 0.12 }, ease: 0.006 })], extra: ['derekpant', 'gombok'] },
  szovetsort: { parts: [N('szovet', -2.2, [0.115, 0.12, 0.12], { crease: 0.005, ease: 0.007 })], extra: ['derekpant'] },
  bermuda: { parts: [N('szovet', -3.35, [0.108, 0.1, 0.1], { ease: 0.006 })], extra: ['derekpant'] },
  futonadrag: { parts: [N('sport', -1.75, [0.12, 0.125, 0.125], { cut: { top: 1.5, leg: -1.9, legSide: 0.35 }, ease: 0.008, wrinkle: 0.004 })], extra: ['zsinor'] },
  bo_melegito: { parts: [N('pamut', L, [0.106, 0.112, 0.122], { wrinkle: 0.005, ease: 0.007 }, 1.5)], extra: ['zsinor'] },
  passzes_melegito: { parts: [N('pamut', -7.2, [0.104, 0.1, 0.095], { wrinkle: 0.006, legCuff: -6.85, ease: 0.007, long: 0 }, 1.5)], extra: ['zsinor'] },
  trapez_leggings: { parts: [N('sport', L, [0.074, 0.062, 0.125], { ease: 0.0022 }, 1.95)] },
  leggings_magas: { parts: [N('sport', -7.05, undefined, { ease: 0.0018, long: 0 }, 1.95)] },
  sinadrag: { parts: [N('sport', L, [0.11, 0.103, 0.122], { wrinkle: 0.006, ease: 0.012 }, 1.7)] },
  // --- szoknyák
  szaten_midi: { parts: [sk('szaten', 0.34, 0.035, { folds: 5, depth: 0.007 })] },
  bordas_hosszu: { parts: [sk('bordas', 0.2, 0, { tight: 1, mermaid: 0.045 })], extra: ['ov'] },
  egyenes_midi: { parts: [sk('szovet', 0.36, 0, { tight: 1, slit: 0.32 })] },
  rakott_midi: { parts: [sk('szovet', 0.32, 0.13, { folds: 30, depth: 0.0075, sharp: true })] },
  rakott_mini: { parts: [sk('szovet', 0.66, 0.24, { folds: 24, depth: 0.009, sharp: true })] },
  hosszu_loknis: { parts: [sk('pamut', 0.16, 0.2, { folds: 11, depth: 0.02 })] },
  hosszu_reteges: { parts: [sk('pamut', 0.17, 0.045, { tiers: 3, folds: 17, depth: 0.012 })] },
  hosszu_atlapolt: { parts: [sk('gyapju', 0.19, 0.075, { folds: 3, depth: 0.006 })] },
  farmermini: { parts: [sk('farmer', 0.68, 0.05, { ease: 0.008 })], extra: ['gombok'] },
  mini: { parts: [sk('szovet', 0.68, 0.055, { ease: 0.007 })] },
  // --- ruhák
  szaten_pantos: { parts: [T('szaten', { hem: 1.5, sleeve: 0, side: 1.55, neck: 'pant' }, { ease: 0.004, loose: 0.35, waist: 0.4 }), sk('szaten', 0.33, 0.03, { top: 1.02, folds: 5, depth: 0.007, mermaid: 0.03 })] },
  viragos_nyari: { parts: [T('pamut', { hem: 1.5, sleeve: 0, side: 1.55, neck: 'szelespant' }, { ease: 0.003, loose: 0.15 }), sk('pamut', 0.62, 0.24, { folds: 13, depth: 0.014 })] },
  pantos_hosszu: { parts: [T('pamut', { hem: 1.5, sleeve: 0, side: 1.55, neck: 'pant' }, { ease: 0.003, loose: 0.15 }), sk('pamut', 0.13, 0.16, { folds: 9, depth: 0.018 })], extra: ['nyakmasni'] },
  pillangos: { parts: [T('pamut', { hem: 1.5, sleeve: 0.72, neck: 'negyzet' }, { ease: 0.004, loose: 0.2, sleeve: [0.018, 0.075, 0.075], droop: 0.03 }), sk('pamut', 0.14, 0.2, { folds: 11, depth: 0.018 })] },
  halter_midi: { parts: [T('selyem', { hem: 1.5, sleeve: 0, side: 1.4, neck: 'v' }, { ease: 0.003, loose: 0.2 }), sk('selyem', 0.3, 0.05, { folds: 6, depth: 0.009, mermaid: 0.03 })] },
  derekan_rancolt: { parts: [T('pamut', { hem: 1.5, sleeve: 0.95, neck: 'hajo' }, { ease: 0.006, loose: 0.5, waist: 0.9, sleeve: [0.02, 0.055, 0.055], droop: 0.03, wrinkle: 0.003 }), sk('pamut', 0.63, 0.13, { folds: 7, depth: 0.009 })] },
  ujjatlan_pottyos: { parts: [T('pamut', { hem: 1.5, sleeve: 0, side: 1.62, neck: 'hajo' }, { ease: 0.003, loose: 0.15 }), sk('pamut', 0.63, 0.13, { folds: 8, depth: 0.01 })] },
  // visszafogott, templomba is
  oves_midi: { parts: [T('szovet', { hem: 1.5, sleeve: 0.72, neck: 'kerek' }, { ease: 0.006, loose: 0.45, waist: 0.6, sleeve: [0.008, 0.01, 0.01] }), sk('szovet', 0.3, 0.1, { folds: 7, depth: 0.012 })], extra: ['megkoto'] },
  sello_ruha: { parts: [T('szovet', { hem: 1.5, sleeve: 0.55, neck: 'kerek' }, { ease: 0.005, loose: 0.35, waist: 0.6, sleeve: [0.006, 0.008, 0.008] }), sk('szovet', 0.27, 0, { tight: 1, mermaid: 0.1 })], extra: ['ov'] },
  atlapolt_ruha: { parts: [T('selyem', { hem: 1.5, sleeve: 1.45, neck: 'v' }, { ease: 0.007, loose: 0.5, waist: 0.6, sleeve: [0.012, 0.024, 0.03], cuff: 0.1, wrinkle: 0.003 }), sk('selyem', 0.25, 0.05, { tiers: 2, folds: 14, depth: 0.011 })], extra: ['megkoto'] },
  ingruha: { parts: [T('pamut', { hem: 1.5, sleeve: 1.95, neck: 'v' }, { ease: 0.008, loose: 0.55, waist: 0.6, sleeve: [0.012, 0.018, 0.028], cuff: 0.14, wrinkle: 0.003 }), sk('pamut', 0.3, 0.11, { folds: 9, depth: 0.012 })], extra: ['gallér', 'gombok', 'ov'] },
  hosszu_egyszeru: { parts: [T('pamut', { hem: 1.5, sleeve: 1.9, neck: 'kerek' }, { ease: 0.007, loose: 0.55, waist: 0.6, sleeve: [0.01, 0.02, 0.055], droop: 0.02, wrinkle: 0.003 }), sk('pamut', 0.1, 0.13, { folds: 8, depth: 0.015 })], extra: ['megkoto'] },
  // --- pizsama, köntös
  csikos_pizsama: { parts: [T('selyem', { hem: -0.3, sleeve: 1.93, neck: 'v' }, { ease: 0.013, loose: 0.9, sleeve: [0.015, 0.02, 0.024], wrinkle: 0.005, trim: 1 }), N('selyem', -7.2, [0.106, 0.11, 0.115], { wrinkle: 0.005, ease: 0.008, trim: 1, long: 0.02 }, 1.5)], extra: ['gallér', 'gombok'] },
  bordas_pizsama: { parts: [T('bordas', { hem: 0.35, sleeve: 1.95, neck: 'bo' }, { ease: 0.005, loose: 0.6, sleeve: [0.006, 0.009, 0.014] }), N('bordas', -7.2, [0.1, 0.1, 0.112], { ease: 0.006, long: 0.02 }, 1.5)], extra: ['zsinor'] },
  rovid_pizsama: { parts: [T('pamut', { hem: 0, sleeve: 0.7, neck: 'kerek' }, { ease: 0.012, loose: 0.9, sleeve: [0.015, 0.024, 0.024], wrinkle: 0.004 }), N('pamut', -2.6, [0.115, 0.118, 0.118], { ease: 0.008, long: 0 }, 1.5)] },
  // --- fürdő
  usztriko: { parts: [T('sport', { hem: 0.1, sleeve: 0.75, neck: 'kerek' }, { ease: 0.0025, loose: 0.3, sleeve: [0.003, 0.003, 0.003] }), N('sport', -2.7, undefined, { ease: 0.004, long: 0 }, 1.6)] },
  ketreszes_furdo: { parts: [T('sport', { hem: 2.05, sleeve: 0, side: 1.6, neck: 'szelespant' }, { ease: 0.003, loose: 0.1 }), { fab: 'sport', rank: 4, cut: { top: 1.75, leg: -1.0, legSide: 0.6 }, ease: 0.003 }] },
  egyreszes_furdo: { parts: [{ fab: 'sport', rank: 5.2, cut: { leg: -1.0, legSide: 0.6, sleeve: 0, side: 1.55, neck: 'szelespant' }, ease: 0.0028, loose: 0.08 }] },
  // --- gyerekeknek
  kantaros_nadrag: { parts: [T('pamut', { hem: 0.1, sleeve: 0.62, neck: 'kerek' }, { rank: 2.2, ease: 0.006, loose: 0.4, sleeve: [0.01, 0.016, 0.016], col: 1 }), T('farmer', { hem: 1.5, sleeve: 0, side: 1.3, neck: 'szelespant' }, { rank: 5, ease: 0.008, loose: 0.6 }), N('farmer', -7.1, [0.108, 0.1, 0.098], { ease: 0.008, long: 0, wrinkle: 0.004 }, 1.72)], extra: ['derekpant'] },
  kantaros_ruha: { parts: [T('bordas', { hem: 0.2, sleeve: 1.95, neck: 'garbo' }, { rank: 2.2, ease: 0.003, sleeve: [0.004, 0.004, 0.004], col: 1 }), T('bordas', { hem: 1.5, sleeve: 0, side: 1.35, neck: 'szelespant' }, { rank: 5, ease: 0.007, loose: 0.5 }), sk('bordas', 0.6, 0.17, { ease: 0.009 })], extra: ['gombok'] },
  galleros_ruha: { parts: [T('pamut', { hem: 1.5, sleeve: 0.6, neck: 'kerek' }, { ease: 0.007, loose: 0.6, sleeve: [0.016, 0.034, 0.034] }), sk('pamut', 0.56, 0.17, { folds: 9, depth: 0.009 })], extra: ['gallér'] },
  // --- lábbelik
  mokaszin: { parts: [{ fab: 'bor', rank: 3, cut: { shoe: 'mokaszin' }, ease: 0.0045, sole: 0.012 }] },
  hegyes_cipo: { parts: [{ fab: 'bor', rank: 3, cut: { shoe: 'hegyes' }, ease: 0.0035, sole: 0.007 }] },
  szandal: { parts: [{ fab: 'bor', rank: 3, cut: { shoe: 'szandal' }, ease: 0.0035, sole: 0.011 }] },
  szorme_papucs: { parts: [{ fab: 'barany', rank: 3, cut: { shoe: 'papucs' }, ease: 0.011, sole: 0.014 }] },
  belelt_csizma: { parts: [{ fab: 'gyapju', rank: 3, cut: { shoe: 'belelt' }, ease: 0.0105, sole: 0.02, trim: 1 }] },
  pantos_topan: { parts: [{ fab: 'bor', rank: 3, cut: { shoe: 'pantos' }, ease: 0.004, sole: 0.008 }] },
};
/** Alsónemű: egyszerű, takaró darabok. Gyerekeken és kamaszokon mindig a teljes trikó és a rövidnadrág látszik. */
export const UNDER_TOPS: [string, string][] = [['triko', 'Trikó'], ['rovid', 'Rövid trikó']], UNDER_LOWS: [string, string][] = [['short', 'Rövidnadrág'], ['magas', 'Magas derekú']];
export const UNDER: Record<string, SewnPart> = {
  triko: T('pamut', { hem: 0.4, sleeve: 0, side: 1.62, neck: 'szelespant' }, { rank: 0.5, ease: 0.0022 }), rovid: T('pamut', { hem: 2.05, sleeve: 0, side: 1.62, neck: 'szelespant' }, { rank: 0.5, ease: 0.0022 }),
  short: { fab: 'pamut', rank: 0.4, cut: { top: 1.0, leg: -1.75, legSide: 0.15 }, ease: 0.0022 }, magas: { fab: 'pamut', rank: 0.4, cut: { top: 1.7, leg: -1.45, legSide: 0.3 }, ease: 0.0022 },
};
export interface SewnDef { id: string; name: string; slot: 'felso' | 'also' | 'egybe' | 'cipo' | 'zokni' | 'kabat' | 'fej'; parts: string[]; colors: string[]; sex?: 'f' | 'm'; kid?: boolean; pat?: string; /** csak papnak */ pap?: boolean }
const d = (slot: SewnDef['slot'], sex: SewnDef['sex'], l: [string, string, string, string?, string?][], parts = ['Anyag']): SewnDef[] => l.map(([id, name, c, c2, pat]) => ({ id, name, slot, sex, parts: c2 ? [parts[0], parts[1] ?? 'Minta, szegély'] : [parts[0], 'Minta, szegély'], colors: [c, c2 ?? '#26262a'], pat }));
export const SEWN_CLOTHES: SewnDef[] = [
  ...d('egybe', 'm', [['alba', 'Miseing', '#f7f4ec', '#34323a'], ['sticharion', 'Sztichárion', '#f6f1e4', '#d6ab4b'], ['reverenda', 'Reverenda', '#1f1e22', '#1f1e22']]).map(x => ({ ...x, pap: true })),
  ...d('felso', 'f', [['garbo', 'Vékony garbó', '#26262a'], ['garbos_bo', 'Bő garbós pulóver', '#d8cbb5'], ['garbos_dudor', 'Dudoros ujjú garbó', '#7a2f3d'], ['bo_pulover', 'Bő pulóver', '#5a4030'], ['dudoros_kotott', 'Dudoros kötött', '#f4f0e8'], ['csavart_pulover', 'Csavart mintás pulóver', '#f4f0e8'], ['ejtett_pulover', 'Csónaknyakú pulóver', '#b59f7b'], ['vallfedetlen', 'Ejtett vállú felső', '#26262a'], ['vallfedetlen_rovid', 'Ejtett vállú, rövid ujjú', '#f4f0e8'], ['bordas_triko', 'Bordás trikó', '#f4f0e8'], ['sima_trikofelso', 'Testhezálló póló', '#a9c0cf'], ['pantos_kockas', 'Masnis pántos felső', '#dd8fa8', '#f4f0e8'], ['fodros_bluz', 'Puffos ujjú blúz', '#f4f0e8', '#dd8fa8'], ['noi_ing', 'Karcsúsított ing', '#a9c0cf', '#f4f0e8'], ['masnis_bluz', 'Masnis blúz', '#f4f0e8', '#26262a'], ['konyokig_kotott', 'Könyökig érő kötött', '#e9e2d4'], ['mellenyes', 'Gombos mellény', '#f4f0e8', '#8a6a4b']]),
  ...d('felso', 'm', [['ferfi_garbo', 'Garbó', '#39414f'], ['ferfi_pulover', 'Gyapjúpulóver', '#5d6b52'], ['ferfi_csavart', 'Csavart mintás pulóver', '#e9e2d4'], ['flanel', 'Flanelling', '#8c3a32', '#26262a', 'skot'], ['len_ing', 'Laza lening', '#e9e2d4', '#f4f0e8'], ['henley', 'Gombos nyakú felső', '#7d8288', '#f4f0e8'], ['bo_polo', 'Bő póló', '#f4f0e8'], ['nyitott_galler', 'Betűrt ing, nyitott gallér', '#f4f0e8', '#d6d9dd'], ['ing_nyakkendo', 'Ing nyakkendővel', '#f4f0e8', '#26262a'], ['ing_csokor', 'Ing csokornyakkendővel', '#f7f4ee', '#1b1b1e'], ['inges_pulover', 'Pulóver ing fölött', '#7a6a58', '#f4f0e8'], ['nyakkendos_pulover', 'V-nyakú pulóver, ing, nyakkendő', '#5a2230', '#f4f0e8'], ['vekony_kotott', 'Vékony kötött pulóver', '#5a4030'], ['galleros_kotott', 'Galléros kötött póló', '#39414f'], ['cipzaras_nyaku', 'Cipzáras nyakú pulóver', '#7d8288', '#d6d9dd'], ['ferfi_triko', 'Atléta', '#f4f0e8'], ['ferfi_ujjatlan', 'Ujjatlan sportfelső', '#8aa58c']]),
  ...d('felso', undefined, [['kapucnis', 'Kapucnis pulóver', '#9aa3aa', '#f4f0e8'], ['cipzaros_sport', 'Cipzáros sportfelső', '#2f6f7e', '#f4f0e8'], ['csikos_galleros', 'Galléros kötött pulóver', '#39414f', '#f4f0e8']]),
  ...d('kabat', 'f', [['kardigan', 'Nyitott kardigán', '#b59f7b', '#8a6a4b'], ['gombolt_kardigan', 'Gombos kardigán', '#f4f0e8', '#8a6a4b'], ['noi_zako', 'Karcsú blézer', '#b59f7b', '#4b3a30'], ['kiskabat', 'Kiskabát', '#f4f0e8', '#26262a'], ['baranybunda', 'Báránybunda', '#e9e2d4', '#8a6a4b']]),
  ...d('kabat', 'm', [['ferfi_zako', 'Zakó', '#2f3f5f', '#26262a'], ['nyitott_ing', 'Nyitott ing', '#8fabc6', '#f4f0e8'], ['ingdzseki', 'Ingdzseki', '#7a5334', '#4b3a30'], ['baranygalleros', 'Báránygalléros dzseki', '#a5713f', '#6b4a2e']]),
  ...d('kabat', undefined, [['bomber', 'Bomberdzseki', '#2f3138', '#26262a'], ['bordzseki', 'Bőrdzseki', '#26262a', '#1b1b1e'], ['farmerdzseki', 'Farmerdzseki', '#5f7fa6', '#c9b28a'], ['hosszu_kabat', 'Hosszú gyapjúkabát', '#b08d63', '#4b3a30'], ['ballonkabat', 'Ballonkabát', '#cbb48c', '#6b5238'], ['pufikabat', 'Pufi dzseki', '#39414f', '#26262a'], ['puhamelleny', 'Pufi mellény', '#5a4030', '#26262a'], ['sidzseki', 'Sídzseki', '#a5382e', '#f4f0e8']]),
  ...d('also', 'f', [['boszaru_farmer', 'Bő szárú farmer', '#6d8fb0', '#c9b28a'], ['trapez_farmer', 'Trapéz farmer', '#44597a', '#c9b28a'], ['bo_szovet', 'Bő szövetnadrág', '#e9e2d4', '#8a6a4b'], ['farmersort', 'Farmersort', '#8fabc6', '#c9b28a'], ['szovetsort', 'Szövetsort', '#b59f7b'], ['trapez_leggings', 'Trapéz leggings', '#26262a'], ['leggings_magas', 'Magas derekú leggings', '#4b3a30'], ['szaten_midi', 'Szatén midi szoknya', '#c9a27e'], ['bordas_hosszu', 'Bordás hosszú szoknya', '#4b3a30'], ['egyenes_midi', 'Egyenes midi szoknya', '#b59f7b'], ['rakott_midi', 'Rakott midi szoknya', '#c9918f'], ['rakott_mini', 'Rakott miniszoknya', '#f4f0e8'], ['hosszu_loknis', 'Hosszú loknis szoknya', '#f4f0e8'], ['hosszu_reteges', 'Hosszú fodros szoknya', '#26262a', '#c9b28a'], ['hosszu_atlapolt', 'Hosszú gyapjúszoknya', '#5b6144'], ['farmermini', 'Farmerszoknya', '#6d8fb0', '#c9b28a'], ['mini', 'Egyszerű miniszoknya', '#26262a']]),
  ...d('also', 'm', [['egyenes_farmer', 'Egyenes farmer', '#44597a', '#c9b28a'], ['chino', 'Vászonnadrág', '#b59f7b', '#8a6a4b'], ['eles_nadrag', 'Élre vasalt nadrág', '#e9e2d4', '#4b3a30'], ['ferfi_farmersort', 'Farmersort', '#a9c0cf', '#c9b28a'], ['bermuda', 'Vászon rövidnadrág', '#cbb48c']]),
  ...d('also', undefined, [['oldalzsebes', 'Oldalzsebes nadrág', '#5b6144', '#3f432f'], ['futonadrag', 'Futónadrág', '#26262a', '#f4f0e8'], ['bo_melegito', 'Bő melegítő', '#9aa3aa', '#f4f0e8'], ['passzes_melegito', 'Passzés melegítő', '#5b626b', '#f4f0e8'], ['sinadrag', 'Sínadrág', '#26262a', '#f4f0e8']]),
  ...d('egybe', 'f', [['szaten_pantos', 'Szatén pántos ruha', '#7a2f3d'], ['viragos_nyari', 'Rövid nyári ruha', '#f4f0e8', '#dd8fa8'], ['pantos_hosszu', 'Hosszú pántos ruha', '#a9c0cf', '#f4f0e8'], ['pillangos', 'Lebegő ujjú hosszú ruha', '#e9e2d4', '#c9745a'], ['halter_midi', 'V-nyakú midi ruha', '#5d8a72'], ['derekan_rancolt', 'Derekán ráncolt ruha', '#c9745a', '#f4f0e8'], ['ujjatlan_pottyos', 'Ujjatlan nyári ruha', '#f4f0e8', '#26262a'], ['oves_midi', 'Öves midi ruha', '#a9c0cf'], ['sello_ruha', 'Sellőszabású ruha', '#e9e2d4', '#8a6a4b'], ['atlapolt_ruha', 'Átlapolt fodros ruha', '#8f9c74', '#f4f0e8'], ['ingruha', 'Ingruha', '#f4f0e8', '#8a6a4b'], ['hosszu_egyszeru', 'Hosszú egyszerű ruha', '#efe6cf', '#c9b28a'], ['bordas_pizsama', 'Bordás pizsama', '#f4f0e8', '#a5382e', 'cseresznye'], ['ketreszes_furdo', 'Kétrészes fürdőruha', '#44597a', '#f4f0e8'], ['egyreszes_furdo', 'Egyrészes fürdőruha', '#2f6f7e', '#f4f0e8']]),
  ...d('egybe', undefined, [['csikos_pizsama', 'Inges pizsama', '#e3b4bf', '#a5382e', 'hajszal'], ['rovid_pizsama', 'Rövid pizsama', '#a9c0cf', '#f4f0e8'], ['usztriko', 'Úszópóló rövidnadrággal', '#2f6f7e', '#e6c34a'], ['kantaros_nadrag', 'Kantáros nadrág', '#5f7fa6', '#f4f0e8']]),
  ...d('egybe', 'f', [['kantaros_ruha', 'Kantáros ruha garbóval', '#b07a45', '#f4f0e8'], ['galleros_ruha', 'Galléros ruha', '#2f3f5f', '#f4f0e8']]).map(x => ({ ...x, kid: true })),
  ...d('cipo', 'f', [['hegyes_cipo', 'Hegyes orrú cipő', '#5a2230'], ['pantos_topan', 'Pántos topán', '#6d8fb0']]), ...d('cipo', undefined, [['mokaszin', 'Mokaszin', '#4a2c22', '#d9b45a'], ['szandal', 'Szandál', '#8a5a34'], ['szorme_papucs', 'Szőrmés papucs', '#e9e2d4'], ['belelt_csizma', 'Bélelt bokacsizma', '#a5713f', '#f1e6d2']]),
  { id: 'borharisnya', name: 'Bőrszínű, áttetsző harisnya', slot: 'zokni', parts: [], colors: [], sex: 'f' }, { id: 'finomharisnya', name: 'Színes, áttetsző harisnya', slot: 'zokni', parts: ['Harisnya'], colors: ['#26262a'], sex: 'f' },
  ...d('fej', 'f', [['fejkendo', 'Fejkendő', '#f4f0e8', '#c9918f'], ['csipkekendo', 'Csipkés fejkendő', '#f7f4ee', '#f4f0e8'], ['hajmasni', 'Hajmasni', '#7a2f3d']]), ...d('fej', undefined, [['sal', 'Sál', '#7a2f3d', '#26262a'], ['kotott_sapka', 'Kötött sapka', '#e9e2d4', '#8a6a4b'], ['baseball', 'Baseballsapka', '#cbb48c', '#f4f0e8'], ['forditott_sapka', 'Hátrafordított sapka', '#26262a', '#f4f0e8']]),
];
/** Templomba illő öltözék: fedett váll, hosszú nadrág vagy legalább térd alá érő szoknya; póló, rövid holmi nem. */
const BARE = new Set(['polo', 'zsebespolo', 'betortpolo', 'galleros', 'triko', 'sportfelso', 'pantosfelso', 'korset', 'nyakpantos', 'mintasfelso', 'sima_trikofelso', 'bo_polo', 'vallfedetlen', 'vallfedetlen_rovid', 'cipzaros_sport', 'kapucnis', 'galleros_kotott', 'ferfi_ujjatlan', 'ferfi_triko', 'fodros_bluz']);
const SHORT = new Set(['terdnadrag', 'rovidnadrag', 'szoknya', 'fodros', 'lepcsos', 'ceruza', 'leggings', 'leggings_magas', 'trapez_leggings', 'melegito', 'bo_melegito', 'passzes_melegito', 'sinadrag', 'ruha', 'fodrosruha', 'egyszeruruha', 'miniruha', 'pantosruha', 'midiruha', 'valltalan', 'lepcsosruha', 'tunika', 'estelyi', 'overall', 'kontos', 'pizsama', 'furdoruha', 'furdosort', 'kosztum', 'csikos_pizsama', 'bordas_pizsama', 'kantaros_nadrag']);
/** Miért nem illik a templomba? Üres szöveg: rendben van. */
export function churchFault(items: { id: string }[], slot: (id: string) => string | undefined): string {
  const coat = items.some(i => slot(i.id) === 'kabat' && (SEWING[i.id]?.parts[0] as SewnPart).cut.sleeve! > 1); let body = false, low = false;
  for (const { id } of items) { const s = slot(id), S = SEWING[id]; if (s !== 'felso' && s !== 'also' && s !== 'egybe') continue; if (s !== 'also') body = true; if (s !== 'felso') low = true;
    if (SHORT.has(id)) return s === 'also' ? 'túl rövid vagy túl sportos az alsó' : 'ez a ruha nem templomba való'; if (BARE.has(id) && !coat) return 'pólóban, ujjatlanban nem lehet bemenni';
    for (const p of S?.parts ?? []) { if (isSkirt(p)) { if (p.hem > 0.42) return 'rövid a szoknya'; } else { if (p.cut.leg !== undefined && p.cut.leg > -6) return 'rövid a nadrág'; if (s !== 'also' && p.cut.sleeve !== undefined && p.cut.sleeve < 0.5 && !coat) return 'szabadon van a váll'; } } }
  return body && low ? '' : 'hiányos az öltözék';
}
export const isSkirt = (p: SewnPart | SkirtPart): p is SkirtPart => p.kind === 'szoknya';
void crop;
