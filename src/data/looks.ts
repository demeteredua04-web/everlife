import { SEWN_CLOTHES } from './wardrobe';
import type { Makeup } from '../core/types';
export type MorphSet = Record<string, number>;
export interface PresetDef { id: string; name: string; m: MorphSet }
export interface PartDef { id: 'face' | 'eyes' | 'nose' | 'mouth' | 'ears' | 'brows' | 'body'; name: string; sliders: [string, string][]; presets: PresetDef[] }
const p = (id: string, name: string, m: MorphSet = {}): PresetDef => ({ id, name, m });
export const PARTS: PartDef[] = [
  { id: 'face', name: 'Arc', sliders: [['faceWidth', 'Arcszélesség'], ['cheek', 'Pofacsont'], ['cheekFat', 'Orca teltsége'], ['jaw', 'Állkapocs'], ['chin', 'Áll szélessége'], ['chinLen', 'Áll hossza'], ['chinOut', 'Áll előreugrása'], ['doubleChin', 'Toka'], ['forehead', 'Homlok']],
    presets: [p('ovalis', 'Ovális', { hOval: .4 }), p('kerek', 'Kerek', { hRound: .7, faceWidth: .3, cheekFat: .5, chinLen: -.3, jaw: .1 }), p('szogletes', 'Szögletes', { hSquare: .8, jaw: .6, chin: .4, faceWidth: .15 }), p('sziv', 'Szív', { hInv: .7, jaw: -.4, chin: -.4, cheek: .5, forehead: .2 }), p('hosszukas', 'Hosszúkás', { hRect: .6, faceWidth: -.4, chinLen: .5, forehead: .3 }), p('gyemant', 'Gyémánt', { hDiamond: .7, cheek: .7, jaw: -.3 }), p('korte', 'Körte', { hTri: .7, jaw: .4, cheekFat: .4 }), p('finom', 'Finom vonású', { faceWidth: -.25, jaw: -.4, chin: -.3, cheek: .3 }), p('markans', 'Markáns', { jaw: .6, chin: .3, chinLen: .4, cheek: .5 })] },
  { id: 'eyes', name: 'Szem', sliders: [['eyeSize', 'Méret'], ['eyeDist', 'Távolság'], ['eyeTilt', 'Dőlés'], ['eyeOpen', 'Nyitottság'], ['eyeY', 'Magasság'], ['eyeFold', 'Szemhéj redője'], ['epicanthus', 'Belső szemzug'], ['eyeBag', 'Szem alatti táska']],
    presets: [p('mandula', 'Mandula', { eyeTilt: .25 }), p('kerekszem', 'Kerek', { eyeOpen: .6, eyeSize: .2 }), p('keskeny', 'Keskeny', { eyeOpen: -.6 }), p('lefele', 'Lefelé ívelő', { eyeTilt: -.6 }), p('macska', 'Macskaszem', { eyeTilt: .9, eyeOpen: -.1 }), p('nagy', 'Nagy, nyílt', { eyeSize: .7, eyeOpen: .35 }), p('melyen', 'Mélyen ülő', { eyeSize: -.3, eyeOpen: -.2, eyeDist: -.1 })] },
  { id: 'nose', name: 'Orr', sliders: [['noseLen', 'Hossz'], ['noseWidth', 'Szélesség'], ['noseTip', 'Orrhegy'], ['noseBridge', 'Orrnyereg'], ['noseTurn', 'Hegy iránya'], ['noseOut', 'Kiugrás'], ['nostril', 'Orrcimpa'], ['noseCurve', 'Ívelés']],
    presets: [p('egyenes', 'Egyenes'), p('pisze', 'Pisze', { noseTurn: .8, noseLen: -.4, noseBridge: -.4 }), p('sas', 'Sasorr', { noseBridge: .8, noseTurn: -.5, noseLen: .3 }), p('szeles', 'Széles', { noseWidth: .8, noseTip: .4 }), p('keskenyorr', 'Keskeny', { noseWidth: -.6, noseBridge: .3 }), p('gombolyu', 'Gömbölyű', { noseTip: .9, noseLen: -.2 }), p('kicsi', 'Kicsi', { noseLen: -.6, noseWidth: -.4, noseTip: -.3 })] },
  { id: 'mouth', name: 'Száj', sliders: [['mouthWidth', 'Szélesség'], ['lipTop', 'Felső ajak'], ['lipBottom', 'Alsó ajak'], ['mouthY', 'Magasság'], ['mouthCurve', 'Szájzug'], ['cupid', 'Ajakív']],
    presets: [p('termeszetes', 'Természetes'), p('telt', 'Telt', { lipTop: .7, lipBottom: .7 }), p('vekony', 'Vékony', { lipTop: -.6, lipBottom: -.6 }), p('szelesszaj', 'Széles', { mouthWidth: .8 }), p('kicsiszaj', 'Kicsi', { mouthWidth: -.6, lipTop: .3, lipBottom: .3 }), p('mosolygos', 'Mosolygós', { mouthCurve: .7, mouthWidth: .3 }), p('duzzogo', 'Alul telt', { lipBottom: .8, lipTop: -.1, mouthWidth: -.2 })] },
  { id: 'ears', name: 'Fül', sliders: [['earSize', 'Méret'], ['earOut', 'Elállás'], ['earLobe', 'Fülcimpa'], ['earPoint', 'Hegyesség']], presets: [p('atlagosful', 'Átlagos'), p('kisful', 'Kicsi', { earSize: -.6 }), p('nagyful', 'Nagy', { earSize: .7 }), p('elallo', 'Elálló', { earOut: .8 }), p('simulo', 'Lesimuló', { earOut: -.7 })] },
  { id: 'brows', name: 'Szemöldök', sliders: [['browThick', 'Vastagság'], ['browLen', 'Hossz'], ['browArch', 'Ív'], ['browY', 'Magasság'], ['browTilt', 'Dőlés']],
    presets: [p('puha', 'Lágy ívű', { browArch: .2 }), p('egyenesb', 'Egyenes', { browArch: -.6 }), p('ives', 'Magasan ívelt', { browArch: .8, browY: .2 }), p('vastag', 'Vastag', { browThick: .8 }), p('vekonyb', 'Vékony', { browThick: -.6, browArch: .3 }), p('szigoru', 'Szigorú', { browTilt: -.6, browThick: .3 })] },
  { id: 'body', name: 'Test', sliders: [['fat', 'Teltség'], ['muscle', 'Izmosság'], ['shoulders', 'Váll'], ['chest', 'Mellkas'], ['waist', 'Derék'], ['hips', 'Csípő'], ['arms', 'Felkar'], ['forearm', 'Alkar, csukló'], ['legs', 'Comb'], ['calf', 'Lábszár'], ['butt', 'Fenék'], ['belly', 'Has'], ['neckW', 'Nyak']],
    presets: [p('atlagos', 'Átlagos'), p('vekonytest', 'Vékony', { fat: -.6, arms: -.3, legs: -.3 }), p('sportos', 'Sportos', { muscle: .45, waist: -.3, shoulders: .2, fat: -.2 }), p('izmos', 'Izmos', { muscle: 1, shoulders: .6, chest: .3 }), p('teltt', 'Telt', { fat: .9, hips: .3 }), p('homokora', 'Homokóra', { waist: -.5, hips: .5, chest: .4 }), p('zomok', 'Zömök', { fat: .5, shoulders: .5, muscle: .3 })] },
];
export const PART = Object.fromEntries(PARTS.map(x => [x.id, x])) as Record<string, PartDef>;

export const SKIN_TONES = ['#f2cdb6', '#ecbfa3', '#e6b393', '#dea683', '#d49a73', '#c88c63', '#bd8259', '#a86e48', '#90593a', '#77482f', '#5e3826', '#482b1f'];
export const EYE_COLORS: [string, string][] = [['Kék', '#5b87ad'], ['Világoskék', '#8fb4cc'], ['Szürke', '#8b979d'], ['Zöld', '#6c8f5b'], ['Mogyoró', '#93733f'], ['Barna', '#6b4527'], ['Sötétbarna', '#40281a'], ['Borostyán', '#94692c']];
export const HAIR_COLORS = ['#1c1613', '#33231a', '#4e3423', '#6e4a2e', '#8f6539', '#b58a4e', '#d8b577', '#ead7ad', '#a34b28', '#7c2f20', '#8d8a86', '#d9d6d0', '#c56a8d', '#5c7fb5', '#5d9079'];

/** Egy frizura rajza. part: választék helye (-1 bal … 1 jobb), y: meddig lóg le (m, a fej közepétől), l: rövid haj hossza, slope: elöl hosszabb/rövidebb, layer: lépcsőzés */
export interface HairShape { flow: 'valaszt' | 'hatra' | 'fel' | 'elore' | 'oldalra' | 'korben'; part: number; rows: number; dens: number; w: number; vol: number; y?: number; l: number; sides?: number; slope?: number; layer?: number; wave?: [number, number]; curl?: number; end?: number; bulge?: number; tip?: number; lift?: number; mess?: number; g?: number; sync?: boolean; loose?: number; /** az arcot keretező tincsek */ frame?: [number, number, number, number]; /** elöl kissé megemelt, ívelt haj */ sweep?: boolean; /** szálasabb, levegősebb */ air?: number; /** e magasság alatt a haj kiengedve marad */ half?: number; band?: string; tie?: { kind: 'lofarok' | 'copf' | 'konty' | 'fonat' | 'lazakonty' | 'rozsa' | 'fonottkonty' | 'masni' | 'csavart'; th: number; az?: number; two?: boolean; r?: number; y?: number; up?: number } }
export interface HairDef { id: string; name: string; group: string; f: number; m: number; s?: HairShape }
const h = (id: string, name: string, group: string, f = 1, m = 1, s?: Partial<HairShape>): HairDef => ({ id, name, group, f, m, s: s && { flow: 'valaszt', part: 0, rows: 6, dens: 26, w: 0.034, vol: 1, l: 0.06, ...s } });
export const HAIR_GROUPS = ['Rövid', 'Félhosszú', 'Hosszú', 'Feltűzött és font'];
/** f, m: véletlen karakternél mennyire gyakori nőknél, férfiaknál */
export const HAIRS: HairDef[] = [
  h('kopasz', 'Kopasz', 'Rövid', 0, .2), h('nullas', 'Géppel nyírt', 'Rövid', 0, .8),
  h('klasszikus', 'Oldalra fésült', 'Rövid', 0, 2, { flow: 'oldalra', part: .8, rows: 8, dens: 32, w: .021, l: .085, sides: .032, vol: 3, lift: .01, tip: .3 }),
  h('rovid', 'Rövid, előre fésült', 'Rövid', 0, 1.6, { flow: 'elore', rows: 9, dens: 34, w: .018, l: .05, sides: .026, vol: 1, tip: .25 }),
  h('hatrafesult', 'Hátrafésült', 'Rövid', 0, 1.5, { flow: 'hatra', rows: 8, dens: 32, w: .022, l: .11, sides: .04, vol: 3, lift: .008, tip: .3, g: .2 }),
  h('felfesult', 'Felfésült', 'Rövid', 0, 1.6, { flow: 'fel', rows: 9, dens: 34, w: .0175, l: .1, sides: .024, vol: 4, lift: .017, tip: .1, g: .06, mess: .16, bulge: .2 }),
  h('borzas', 'Borzas', 'Rövid', .1, 1.8, { flow: 'elore', rows: 9, dens: 32, w: .02, l: .06, sides: .04, vol: 5, mess: .55, lift: .012, tip: .08, bulge: .3 }),
  h('tincses', 'Hullámos rövid', 'Rövid', .1, 1.6, { flow: 'oldalra', part: .6, rows: 9, dens: 32, w: .021, l: .085, sides: .045, vol: 5, wave: [.007, .05], mess: .25, tip: .15, bulge: .3 }),
  h('gomolygo', 'Göndör rövid', 'Rövid', .6, 1.2, { flow: 'korben', rows: 10, dens: 38, w: .0135, l: .07, vol: 5, curl: .0062, mess: .5, tip: .4, bulge: .4, g: .15 }),
  h('afro', 'Kerek göndör', 'Rövid', .5, .5, { flow: 'korben', rows: 12, dens: 46, w: .0165, l: .11, vol: 22, curl: .0068, mess: .35, tip: .55, bulge: .4, g: .04 }),
  h('pixie', 'Tündérfrizura', 'Rövid', 1.2, .1, { flow: 'oldalra', part: .7, rows: 9, dens: 32, w: .02, l: .085, sides: .055, vol: 3, tip: .1, lift: .008 }),
  h('csikosbubi', 'Állig érő bubi', 'Félhosszú', 1.4, 0, { y: .125, slope: -.012, end: -.016, vol: 4, rows: 7, dens: 28, tip: .55 }),
  h('allig', 'Oldalra fésült bubi', 'Félhosszú', 1.4, .1, { part: .75, y: .14, end: -.012, vol: 5, rows: 7, dens: 28, tip: .4 }),
  h('ferde', 'Elöl hosszabb bubi', 'Félhosszú', 1, 0, { part: .6, y: .135, slope: -.045, vol: 4, rows: 7, dens: 28, tip: .3 }),
  h('hullamosbubi', 'Hullámos bubi', 'Félhosszú', 1.4, 0, { part: .6, y: .15, wave: [.0095, .085], sync: true, vol: 5, rows: 7, dens: 26, tip: .15, bulge: .28 }),
  h('vallig', 'Vállig érő egyenes', 'Félhosszú', 1.5, .3, { y: .215, vol: 3, rows: 7, dens: 28, tip: .35, layer: .02 }),
  h('hullamosvall', 'Vállig érő hullámos', 'Félhosszú', 1.5, .2, { part: .5, y: .225, wave: [.011, .1], sync: true, vol: 5, rows: 7, dens: 26, layer: .04, tip: .12, bulge: .28 }),
  h('gondorvall', 'Vállig érő göndör', 'Félhosszú', 1.2, .2, { part: .3, y: .2, curl: .0085, vol: 8, rows: 9, dens: 30, w: .017, layer: .07, tip: .3, bulge: .4 }),
  h('hosszu', 'Hosszú egyenes', 'Hosszú', 2, .1, { y: .37, vol: 3, rows: 7, dens: 30, tip: .25, layer: .04 }),
  h('hosszuoldalt', 'Hosszú, oldalt választva', 'Hosszú', 1.6, 0, { part: .85, y: .37, vol: 5, rows: 7, dens: 30, tip: .12, layer: .08, end: .006 }),
  h('hosszuhullam', 'Hosszú, lágy hullámok', 'Hosszú', 2, .1, { part: .45, y: .38, wave: [.013, .125], sync: true, vol: 5, rows: 7, dens: 28, layer: .07, tip: .1, bulge: .28 }),
  h('hosszugondor', 'Hosszú göndör', 'Hosszú', 1.4, .1, { part: .3, y: .33, curl: .0098, vol: 9, rows: 9, dens: 30, w: .019, layer: .1, tip: .25, bulge: .4 }),
  h('lepcsozetes', 'Lépcsőzetes', 'Hosszú', 1.4, .1, { part: .5, y: .33, vol: 6, rows: 9, dens: 28, layer: .17, end: .012, tip: .08 }),
  h('derekig', 'Derékig érő', 'Hosszú', .9, 0, { y: .55, wave: [.007, .2], sync: true, vol: 3, rows: 7, dens: 30, layer: .05, tip: .15 }),
  h('retegelt', 'Hosszú, arcot keretező', 'Hosszú', 2.2, 0, { part: .2, y: .4, vol: 7, rows: 9, dens: 30, w: .028, layer: .15, end: .02, wave: [.006, .2], sync: true, tip: .45, sweep: true, air: .6, frame: [.17, .03, 7, .026] }),
  h('selyem', 'Nagyon hosszú, sima', 'Hosszú', 1.6, 0, { y: .5, vol: 3, rows: 8, dens: 32, w: .028, tip: .6, end: -.02, layer: .02 }),
  h('dusgondor', 'Dús, hosszú göndör', 'Hosszú', 1.5, .1, { part: .1, y: .42, curl: .0085, vol: 15, rows: 10, dens: 32, w: .018, layer: .14, tip: .5, bulge: .35, air: 1.4 }),
  h('lepcsosvall', 'Vállig érő, lépcsős', 'Félhosszú', 1.7, .1, { part: .15, y: .235, vol: 6, rows: 8, dens: 30, w: .026, layer: .1, end: .014, tip: .4, sweep: true, air: .5, frame: [.12, .02, 6, .022] }),
  h('kifelevall', 'Vállig érő, kifelé álló végű', 'Félhosszú', 1.4, .1, { part: .55, y: .225, vol: 5, rows: 8, dens: 30, w: .026, layer: .05, end: .024, tip: .4, sweep: true }),
  h('ivesbob', 'Befelé ívelő bob', 'Félhosszú', 1.6, 0, { part: .8, y: .15, vol: 8, rows: 8, dens: 30, w: .026, end: -.024, tip: .6, sweep: true, wave: [.005, .16], sync: true }),
  h('retro', 'Retró hullámok', 'Félhosszú', 1.2, 0, { part: .8, y: .145, vol: 12, rows: 8, dens: 28, w: .027, wave: [.017, .1], sync: true, layer: .07, tip: .45, bulge: .3, sweep: true }),
  h('rovidborzolt', 'Rövid, dús, borzolt', 'Rövid', 1.2, .4, { flow: 'oldalra', part: .5, rows: 10, dens: 34, w: .02, l: .115, vol: 8, lift: .016, wave: [.008, .08], mess: .3, tip: .35, air: 1.2 }),
  h('gondorbubi', 'Göndör bubi', 'Félhosszú', 1.2, .1, { part: .1, y: .13, curl: .0068, vol: 14, rows: 11, dens: 34, w: .0145, layer: .06, tip: .5, bulge: .35, air: 1 }),
  h('egyenesfrufrus', 'Rövid, egyenes frufrus', 'Rövid', 0, 1.6, { flow: 'elore', rows: 11, dens: 46, w: .015, l: .066, sides: .012, vol: 2, tip: .85 }),
  h('gondorteto', 'Göndör tető, nyírt oldal', 'Rövid', 0, 1.8, { flow: 'elore', rows: 10, dens: 38, w: .0125, l: .062, sides: .01, vol: 5, curl: .0062, mess: .4, tip: .55, bulge: .35, air: .6 }),
  h('lazaelore', 'Laza, homlokba fésült', 'Rövid', .1, 1.9, { flow: 'elore', rows: 10, dens: 36, w: .017, l: .08, sides: .035, vol: 6, lift: .012, mess: .28, tip: .3, air: .8 }),
  h('borzastetos', 'Borzolt tető, nyírt oldal', 'Rövid', 0, 1.8, { flow: 'elore', rows: 10, dens: 36, w: .015, l: .055, sides: .011, vol: 6, lift: .018, mess: .6, tip: .25, air: 1 }),
  h('hatraborzolt', 'Hátraborzolt, nyírt oldal', 'Rövid', 0, 1.8, { flow: 'fel', rows: 10, dens: 36, w: .016, l: .085, sides: .013, vol: 5, lift: .02, mess: .3, g: .08, tip: .25, wave: [.004, .06], air: .7 }),
  h('kocoskozepes', 'Kócos, szemig érő', 'Félhosszú', .1, 1.7, { flow: 'elore', rows: 10, dens: 34, w: .017, l: .125, vol: 10, wave: [.009, .075], mess: .4, lift: .014, g: .2, tip: .3, air: 1.4 }),
  h('hullamosteto', 'Hullámos tető', 'Rövid', 0, 1.9, { flow: 'oldalra', part: -.2, rows: 10, dens: 36, w: .017, l: .1, sides: .028, vol: 7, lift: .018, wave: [.0095, .065], mess: .35, tip: .3, air: 1 }),
  h('fuggonyos', 'Középen választott, fülig érő', 'Félhosszú', .2, 1.8, { y: .09, vol: 8, rows: 9, dens: 32, w: .022, layer: .07, wave: [.007, .13], sync: true, tip: .35, sweep: true, air: .8, frame: [.065, .02, 6, .021] }),
  h('hatrahosszu', 'Hátrafésült, tarkóig érő', 'Félhosszú', 0, 1.7, { flow: 'hatra', rows: 9, dens: 34, w: .021, l: .2, vol: 6, lift: .014, g: .42, wave: [.005, .14], tip: .3, air: .6 }),
  h('felhosszu', 'Oldalra dobott, laza', 'Félhosszú', 0, 1.8, { flow: 'oldalra', part: .7, rows: 9, dens: 34, w: .02, l: .13, vol: 7, lift: .018, g: .25, wave: [.008, .12], mess: .15, tip: .3, air: .8 }),
  h('vallontul', 'Vállon túl érő, laza', 'Hosszú', .5, 1.2, { part: .15, y: .28, vol: 5, rows: 8, dens: 30, w: .025, layer: .08, wave: [.009, .13], tip: .35, air: 1, sweep: true }),
  h('tepettvall', 'Vállig érő, tépett', 'Félhosszú', .6, 1.2, { y: .2, vol: 5, rows: 8, dens: 30, w: .022, layer: .09, end: .01, tip: .25, air: 1.2, sweep: true, frame: [.13, .012, 4, .018] }),
  h('nedves', 'Tarkóig érő, tincses', 'Félhosszú', .1, 1.2, { part: .3, y: .16, vol: 3, rows: 9, dens: 30, w: .016, layer: .06, tip: .15, wave: [.004, .15], bulge: .35, frame: [.09, 0, 4, .009] }),
  h('ferfikonty', 'Hátul kis konty', 'Feltűzött és font', .3, 1.1, { flow: 'hatra', rows: 9, dens: 34, w: .026, vol: 3, loose: .3, frame: [.12, .012, 1, .01], tie: { kind: 'lazakonty', th: 1.35, r: .026 } }),
  h('felcopf', 'Félig összefogott', 'Feltűzött és font', .8, .9, { y: .14, half: .012, vol: 4, rows: 9, dens: 32, w: .024, layer: .04, tip: .35, end: .008, frame: [.1, .012, 3, .014], tie: { kind: 'lofarok', th: .8, r: .022, y: -.03, up: .3 } }),
  h('felrozsa', 'Félig feltűzve, hullámos', 'Feltűzött és font', 1.5, 0, { y: .38, half: .012, vol: 5, rows: 9, dens: 30, w: .027, layer: .08, wave: [.015, .11], sync: true, tip: .4, tie: { kind: 'rozsa', th: 1.15, r: .034 } }),
  h('felcsavart', 'Félig feltűzve, csavart', 'Feltűzött és font', 1.3, 0, { y: .4, half: .012, vol: 4, rows: 9, dens: 30, w: .027, layer: .07, wave: [.014, .115], sync: true, tip: .4, tie: { kind: 'csavart', th: 1.3, r: .03 } }),
  h('hajmasni', 'Hajból kötött masni', 'Feltűzött és font', 1, 0, { y: .39, half: .012, vol: 4, rows: 9, dens: 30, w: .027, layer: .07, wave: [.014, .115], sync: true, tip: .4, tie: { kind: 'masni', th: 1.05, r: .034 } }),
  h('lofarok', 'Magas lófarok', 'Feltűzött és font', 1.6, 0, { rows: 9, dens: 32, w: .03, vol: 1, end: .006, tie: { kind: 'lofarok', th: .62, r: .042, y: .22, up: .25 } }),
  h('alacsonylofarok', 'Alacsony lófarok', 'Feltűzött és font', 1.1, .3, { rows: 9, dens: 32, w: .03, vol: 1, loose: .5, tie: { kind: 'lofarok', th: 1.75, r: .038, y: .33 } }),
  h('hullamlofarok', 'Hullámos lófarok', 'Feltűzött és font', 1.3, 0, { rows: 9, dens: 32, w: .03, vol: 2, wave: [.012, .1], tie: { kind: 'lofarok', th: .85, r: .05, y: .23, up: .15 } }),
  h('konty', 'Magas konty', 'Feltűzött és font', 1.2, .1, { rows: 9, dens: 32, w: .03, vol: 1, tie: { kind: 'konty', th: .38, r: .044 } }),
  h('lazakonty', 'Laza konty', 'Feltűzött és font', 1.5, .1, { rows: 9, dens: 32, w: .028, vol: 3, frame: [.13, .014, 2, .011], tie: { kind: 'lazakonty', th: .7, r: .046 } }),
  h('fonottkonty', 'Fonott konty', 'Feltűzött és font', 1.2, 0, { rows: 9, dens: 32, w: .028, vol: 2, tie: { kind: 'fonottkonty', th: .85, r: .046 } }),
  h('csavartkonty', 'Alacsony, csavart konty', 'Feltűzött és font', 1.4, 0, { part: .4, rows: 9, dens: 32, w: .028, vol: 4, loose: .6, frame: [.12, .014, 2, .012], tie: { kind: 'csavart', th: 1.7, r: .046 } }),
  h('hajpantos', 'Konty hajpánttal', 'Feltűzött és font', 1, 0, { rows: 9, dens: 32, w: .028, vol: 2, band: '#2a2522', frame: [.14, .012, 1, .011], tie: { kind: 'lazakonty', th: 1.05, r: .042 } }),
  h('felkonty', 'Alacsony konty', 'Feltűzött és font', 1.2, 0, { part: .3, rows: 9, dens: 32, w: .03, vol: 2, loose: .6, tie: { kind: 'konty', th: 1.72, r: .042 } }),
  h('copfok', 'Két copf', 'Feltűzött és font', .6, 0, { rows: 8, dens: 32, w: .028, vol: 1, tie: { kind: 'copf', th: 1.35, az: 2.0, two: true, r: .032, y: .2, up: .1 } }),
  h('ketfonat', 'Két fonat', 'Feltűzött és font', .7, 0, { rows: 8, dens: 32, w: .028, vol: 1, tie: { kind: 'fonat', th: 1.95, az: 2.1, two: true, r: .017, y: .28 } }),
  h('fonat', 'Hosszú fonat', 'Feltűzött és font', 1.2, 0, { rows: 9, dens: 32, w: .03, vol: 2, loose: .4, tie: { kind: 'fonat', th: 1.8, r: .023, y: .4 } }),
];
export const BANGS: [string, string][] = [['nincs', 'Nincs'], ['egyenes', 'Egyenes'], ['tepett', 'Tépett'], ['rovidfrufru', 'Rövid'], ['oldalra', 'Oldalra fésült'], ['hosszuoldalra', 'Hosszú, oldalra'], ['fuggony', 'Kétfelé hulló'], ['arcba', 'Hosszú, arcot keretező'], ['gondor', 'Göndör']];
export const STRANDS: [string, string][] = [['nincs', 'Nincs'], ['ketoldalt', 'Kétoldalt elöl'], ['egyoldalt', 'Egyik oldalt'], ['hullamos', 'Hullámos elöl'], ['fulnel', 'Göndör a fülnél'], ['homlokba', 'Homlokba hulló'], ['tarkonal', 'Tarkónál']];
export const HAIR = Object.fromEntries(HAIRS.map(x => [x.id, x])) as Record<string, HairDef>;
/** A régi mentések neveinek megfelelői. */
export const RENAMED: Record<string, string> = { taraj: 'borzas', gondorrovid: 'gomolygo', magaslofarok: 'lofarok', kapucnis: 'kabat', tuskes: 'borzas', gombafrizura: 'csikosbubi', egyenesbubi: 'csikosbubi', bubi: 'csikosbubi', valligfrufru: 'vallig', ferdefrufru: 'ferde', laza: 'hullamosvall', hosszufrufru: 'hosszu', kocos: 'hosszuhullam', dus: 'hosszugondor', kendos: 'hosszuhullam', franciafonat: 'fonat', lazafonat: 'fonat' };
/** Régi frizurák, amelyekhez frufru is tartozott. */
export const OLD_BANGS = new Set(['bubi', 'valligfrufru', 'ferdefrufru', 'hosszufrufru', 'gombafrizura']);
export const LASHES: [string, string][] = [['termeszetes', 'Természetes'], ['dus', 'Dús'], ['hosszu', 'Hosszú'], ['cicas', 'Cicás'], ['babas', 'Babás'], ['nincs', 'Nincs']];
export const LINERS: [string, string][] = [['nincs', 'Nincs'], ['vekony', 'Vékony'], ['vastag', 'Vastag'], ['cicas', 'Cicás'], ['dupla', 'Alul-felül cicás'], ['alul', 'Csak alul'], ['fustos', 'Elmosott']];
export const SHADOW_STYLES: [string, string][] = [['lagy', 'Lágy'], ['szeles', 'Szemöldökig'], ['kulso', 'Külső sarokban'], ['fustos', 'Füstös'], ['csillam', 'Csillámos']];
export const LIP_STYLES: [string, string][] = [['teljes', 'Krémes'], ['matt', 'Matt'], ['feny', 'Szájfény'], ['halvany', 'Elmosott'], ['kontur', 'Kontúros']];
export const BLUSH_STYLES: [string, string][] = [['lagy', 'Lágy'], ['kerek', 'Kerek'], ['ferde', 'Arccsonton'], ['napos', 'Napcsókolta']];
export const LIP_COLORS = ['#b5474f', '#c96a6a', '#8f2d3f', '#c27a68', '#d45a72', '#7a2f3d', '#c4202f', '#e07a62', '#d987a0', '#a8506e', '#8a5546', '#5a2230', '#b03a5e', '#e8a294'];
export const SHADOW_COLORS = ['#7a5346', '#a9785a', '#c98f6a', '#d8ac78', '#b5697a', '#d59aa8', '#7c4a6a', '#5d4a86', '#3f5f94', '#3f7f86', '#4f7a55', '#8a8d92', '#2c2628', '#e9d3b4'];
/** Egy kattintásra felkerülő sminkek. */
export const LOOKS: { name: string; m: Makeup }[] = [
  { name: 'Smink nélkül', m: { lips: 0, lipColor: '#b5474f', eyes: 0 } },
  { name: 'Természetes', m: { lips: .35, lipColor: '#c96a6a', eyes: .25, shadow: '#a9785a', lash: 'termeszetes', lashLen: .2, blush: .3, blushColor: '#d9797a', base: .3 } },
  { name: 'Nappali', m: { lips: .5, lipColor: '#c27a68', lipStyle: 'feny', eyes: .4, shadow: '#c98f6a', liner: 'vekony', linerColor: '#4a2d1e', lash: 'dus', blush: .4, blushColor: '#e58f78', base: .4, glow: .4 } },
  { name: 'Piros rúzsos', m: { lips: .95, lipColor: '#c4202f', lipStyle: 'matt', eyes: .3, shadow: '#e9d3b4', liner: 'cicas', lash: 'cicas', blush: .3, blushColor: '#c9606f', base: .5, contour: .3 } },
  { name: 'Füstös', m: { lips: .5, lipColor: '#c27a68', eyes: .85, shadow: '#4a3a3c', shadowStyle: 'fustos', liner: 'fustos', lash: 'dus', lashLen: .3, blush: .25, blushStyle: 'ferde', base: .5, contour: .5 } },
  { name: 'Barackos', m: { lips: .6, lipColor: '#e07a62', lipStyle: 'feny', eyes: .6, shadow: '#c98f6a', shadowStyle: 'szeles', lash: 'hosszu', blush: .6, blushColor: '#e58f78', blushStyle: 'napos', base: .3, glow: .6 } },
  { name: 'Rózsaszín', m: { lips: .65, lipColor: '#d45a72', lipStyle: 'halvany', eyes: .6, shadow: '#d59aa8', lash: 'babas', blush: .65, blushColor: '#d98fa6', blushStyle: 'kerek', base: .4, glow: .4 } },
  { name: 'Cicás', m: { lips: .6, lipColor: '#a8506e', eyes: .5, shadow: '#b5697a', shadowStyle: 'kulso', liner: 'cicas', lash: 'cicas', lashLen: .3, blush: .35, blushStyle: 'ferde', base: .5, contour: .4 } },
  { name: 'Ünnepi', m: { lips: .8, lipColor: '#8f2d3f', lipStyle: 'kontur', eyes: .8, shadow: '#d8ac78', shadowStyle: 'csillam', liner: 'dupla', lash: 'hosszu', lashLen: .4, blush: .4, blushStyle: 'ferde', base: .6, contour: .5, glow: .7 } },
];
export const BEARDS: [string, string][] = [['nincs', 'Nincs'], ['borosta', 'Borosta'], ['bajusz', 'Bajusz'], ['kecske', 'Kecskeszakáll'], ['korszakall', 'Körszakáll'], ['teljes', 'Teljes szakáll'], ['hosszuszakall', 'Hosszú szakáll']];
export const JEWELS: [string, string][] = [['nincs', 'Nincs'], ['lanc', 'Vékony lánc'], ['pancel', 'Vastag páncéllánc'], ['medal', 'Érmés medál'], ['komedal', 'Fekete köves medál'], ['dupla', 'Dupla lánc medállal'], ['sziv', 'Szív medál'], ['retegzett', 'Rétegzett láncok'], ['gyongy', 'Gyöngysor'], ['karika', 'Merev nyaklánc'], ['kereszt', 'Kereszt'], ['ortodox', 'Ortodox kereszt'], ['nagykereszt', 'Nagy kereszt']];
export const EARS: [string, string][] = [['nincs', 'Nincs'], ['karika', 'Karika'], ['vastag', 'Vastag karika'], ['gyongy', 'Gyöngy'], ['lelogo', 'Lelógó']];
export const WRISTS: [string, string][] = [['nincs', 'Nincs'], ['lanc', 'Karlánc'], ['karperec', 'Karperec'], ['tobb', 'Több karkötő'], ['pancel', 'Páncéllánc'], ['golyos', 'Fekete gyöngyös'], ['ora', 'Karóra'], ['oraslanc', 'Karóra és láncok']];
export const RINGS: [string, string][] = [['nincs', 'Nincs'], ['karika', 'Karikagyűrű'], ['koves', 'Köves gyűrű'], ['pecset', 'Pecsétgyűrű'], ['mintas', 'Mintás gyűrű'], ['tobb', 'Több gyűrű']];
export const GLASSES: [string, string][] = [['nincs', 'Nincs'], ['szogletes', 'Szögletes'], ['vekony', 'Vékony keretes'], ['felkeret', 'Félkeretes'], ['macska', 'Macskaszem'], ['nap', 'Napszemüveg'], ['kerek', 'Kerek napszemüveg']];

export interface ClothDef { id: string; name: string; /** f: női, m: férfi; üres: mindkettő */ sex?: 'f' | 'm'; kid?: boolean; pat?: string; slot: 'felso' | 'also' | 'egybe' | 'cipo' | 'zokni' | 'kabat' | 'fej'; parts: string[]; colors: string[]; shiny?: boolean; pap?: boolean }
/** Gyerekeknek, kamaszoknak nem való darabok helyett ez látszik rajtuk. */
export const YOUNG: Record<string, string> = { vallfedetlen: 'hosszuujju', vallfedetlen_rovid: 'polo', pantos_kockas: 'polo', bordas_triko: 'polo', szaten_pantos: 'galleros_ruha', pantos_hosszu: 'galleros_ruha', halter_midi: 'galleros_ruha', viragos_nyari: 'galleros_ruha', mini: 'rakott_mini', farmermini: 'rakott_mini', ketreszes_furdo: 'usztriko', egyreszes_furdo: 'usztriko', furdoruha: 'usztriko', furdosort: 'usztriko', borharisnya: 'harisnya', finomharisnya: 'harisnya', hegyes_cipo: 'pantos_topan',  sportfelso: 'polo', triko: 'polo', korset: 'polo', nyakpantos: 'polo', pantosfelso: 'zsebespolo', mintasfelso: 'zsebespolo', testhezallo: 'hosszuujju', lepcsos: 'fodros', ceruza: 'fodros', miniruha: 'egyszeruruha', valltalan: 'egyszeruruha', pantosruha: 'egyszeruruha', midiruha: 'ruha', estelyi: 'ruha', fodrosruha: 'ruha', kosztum: 'egyszeruruha' };
export const isYoung = (st: string) => ['ujszulott', 'ovodas', 'kisiskolas', 'kamasz'].includes(st);
/** Ezeknek a régebbi daraboknak a mintája csak kérésre látszik. */
export const PATTERNED = new Set(['pantosfelso', 'mintasfelso', 'csikos', 'rovidnadrag', 'szoknya', 'hosszuszoknya', 'lepcsoshosszu', 'ruha', 'fodrosruha', 'miniruha', 'pantosruha', 'lepcsosruha']);
/** Női és férfi ruhatár: ami nincs benne, mindkettőnek jó. */
const F_ONLY = new Set(['betortpolo', 'testhezallo', 'triko', 'sportfelso', 'pantosfelso', 'korset', 'nyakpantos', 'mintasfelso', 'buggyos', 'leggings', 'rovidnadrag', 'szoknya', 'fodros', 'lepcsos', 'ceruza', 'hosszuszoknya', 'lepcsoshosszu', 'ruha', 'fodrosruha', 'egyszeruruha', 'miniruha', 'pantosruha', 'midiruha', 'valltalan', 'lepcsosruha', 'tunika', 'estelyi', 'kosztum', 'furdoruha', 'bokacsizma', 'csizma', 'balerina', 'masnis', 'pantoscipo', 'harisnya', 'lakkcipo']), M_ONLY = new Set(['zsebespolo', 'galleros', 'kabat', 'ketsoros', 'szmoking', 'zako', 'zsebesnadrag', 'terdnadrag', 'furdosort', 'felcipo', 'csikos']);
export const PATTERNS: [string, string][] = [['sima', 'Egyszínű'], ['csikos', 'Csíkos'], ['hajszal', 'Hajszálcsíkos'], ['pottyos', 'Pöttyös'], ['aprovirag', 'Apróvirágos'], ['viragos', 'Virágos'], ['kockas', 'Kockás'], ['skot', 'Skótkockás'], ['halszalka', 'Halszálka'], ['cseresznye', 'Cseresznyés'], ['csillagos', 'Csillagos'], ['oldalcsik', 'Oldalcsíkos']];
export const CLOTHES: ClothDef[] = [
  { id: 'polo', name: 'Póló', slot: 'felso', parts: ['Anyag'], colors: ['#7f9bb3'] },
  { id: 'zsebespolo', name: 'Zsebes póló', slot: 'felso', parts: ['Anyag'], colors: ['#e8e4dc'] },
  { id: 'betortpolo', name: 'Derékig érő póló', slot: 'felso', parts: ['Anyag'], colors: ['#9aa3aa'] },
  { id: 'galleros', name: 'Galléros póló', slot: 'felso', parts: ['Anyag','Gomb'], colors: ['#5d8a72','#f4f0e8'] },
  { id: 'hosszuujju', name: 'Hosszú ujjú', slot: 'felso', parts: ['Anyag'], colors: ['#8aa58c'] },
  { id: 'testhezallo', name: 'Testhezálló felső', slot: 'felso', parts: ['Anyag'], colors: ['#44597a'] },
  { id: 'ing', name: 'Ing, blúz', slot: 'felso', parts: ['Anyag'], colors: ['#e9eef2'] },
  { id: 'csikos', name: 'Vászoning', slot: 'felso', parts: ['Anyag'], colors: ['#7a2f3d'] },
  { id: 'pulover', name: 'Kötött pulóver', slot: 'felso', parts: ['Fonal'], colors: ['#c9745a'] },
  { id: 'kabat', name: 'Dzseki inggel', slot: 'felso', parts: ['Dzseki','Ing'], colors: ['#5b626b','#c9745a'] },
  { id: 'zako', name: 'Zakó inggel, egyben', slot: 'felso', parts: ['Zakó','Ing, nyakkendő'], colors: ['#39414f','#f2f0ea'] },
  { id: 'ketsoros', name: 'Kétsoros zakó', slot: 'felso', parts: ['Zakó','Ing, nyakkendő'], colors: ['#44597a','#f2f0ea'] },
  { id: 'szmoking', name: 'Szmoking', slot: 'felso', parts: ['Kabát','Ing, csokor'], colors: ['#f4f0e8','#f4f0e8'], shiny: true },
  { id: 'triko', name: 'Ujjatlan felső', slot: 'felso', parts: ['Anyag'], colors: ['#d9a441'] },
  { id: 'sportfelso', name: 'Rövid sportfelső', slot: 'felso', parts: ['Anyag'], colors: ['#2f6f7e'] },
  { id: 'pantosfelso', name: 'Vékony pántos felső', slot: 'felso', parts: ['Anyag'], colors: ['#dd8fa8'] },
  { id: 'korset', name: 'Fűzős felső', slot: 'felso', parts: ['Anyag'], colors: ['#6a4a78'], shiny: true },
  { id: 'nyakpantos', name: 'Nyakpántos felső', slot: 'felso', parts: ['Anyag'], colors: ['#b58ac0'], shiny: true },
  { id: 'mintasfelso', name: 'Bő ujjatlan felső', slot: 'felso', parts: ['Anyag'], colors: ['#b59f7b'] },
  { id: 'farmer', name: 'Farmernadrág', slot: 'also', parts: ['Anyag'], colors: ['#4a5f7d'] },
  { id: 'szovet', name: 'Szövetnadrág', slot: 'also', parts: ['Anyag'], colors: ['#4b4640'] },
  { id: 'melegito', name: 'Melegítő', slot: 'also', parts: ['Anyag'], colors: ['#7d8288'] },
  { id: 'zsebesnadrag', name: 'Zsebes nadrág', slot: 'also', parts: ['Anyag'], colors: ['#8a6a4b'] },
  { id: 'buggyos', name: 'Buggyos nadrág', slot: 'also', parts: ['Anyag'], colors: ['#5d8a72'] },
  { id: 'leggings', name: 'Testhezálló', slot: 'also', parts: ['Anyag'], colors: ['#2f3138'] },
  { id: 'terdnadrag', name: 'Térdnadrág', slot: 'also', parts: ['Anyag'], colors: ['#6d8fb0'] },
  { id: 'rovidnadrag', name: 'Rövidnadrág', slot: 'also', parts: ['Anyag'], colors: ['#b59f7b'] },
  { id: 'szoknya', name: 'Öves szoknya', slot: 'also', parts: ['Anyag','Öv'], colors: ['#a5382e','#26262a'] },
  { id: 'fodros', name: 'Fodros szoknya', slot: 'also', parts: ['Anyag'], colors: ['#8a6fa8'] },
  { id: 'lepcsos', name: 'Lépcsős miniszoknya', slot: 'also', parts: ['Anyag'], colors: ['#26262a'], shiny: true },
  { id: 'ceruza', name: 'Ceruzaszoknya', slot: 'also', parts: ['Anyag'], colors: ['#5b626b'] },
  { id: 'hosszuszoknya', name: 'Hosszú szoknya', slot: 'also', parts: ['Anyag'], colors: ['#5d7a68'] },
  { id: 'lepcsoshosszu', name: 'Hosszú lépcsős szoknya', slot: 'also', parts: ['Anyag'], colors: ['#c98fae'] },
  { id: 'ruha', name: 'Nyári ruha', slot: 'egybe', parts: ['Anyag'], colors: ['#d98f7a'] },
  { id: 'fodrosruha', name: 'Fodros ruha', slot: 'egybe', parts: ['Anyag'], colors: ['#e09a4a'] },
  { id: 'egyszeruruha', name: 'Egyszerű ruha', slot: 'egybe', parts: ['Anyag'], colors: ['#44597a'] },
  { id: 'miniruha', name: 'Miniruha', slot: 'egybe', parts: ['Anyag'], colors: ['#c9745a'] },
  { id: 'pantosruha', name: 'Nyakpántos ruha', slot: 'egybe', parts: ['Anyag'], colors: ['#7a2f3d'] },
  { id: 'midiruha', name: 'Midi ruha', slot: 'egybe', parts: ['Anyag'], colors: ['#5d8a72'], shiny: true },
  { id: 'valltalan', name: 'Vállfedetlen ruha', slot: 'egybe', parts: ['Anyag'], colors: ['#dd8fa8'] },
  { id: 'lepcsosruha', name: 'Lépcsős nyári ruha', slot: 'egybe', parts: ['Szoknya','Felső rész'], colors: ['#f4f0e8','#f4f0e8'] },
  { id: 'tunika', name: 'Tunika', slot: 'egybe', parts: ['Anyag'], colors: ['#f4f0e8'] },
  { id: 'estelyi', name: 'Estélyi ruha', slot: 'egybe', parts: ['Anyag'], colors: ['#5a3550'], shiny: true },
  { id: 'kosztum', name: 'Kosztüm szoknyával', slot: 'egybe', parts: ['Kosztüm','Blúz'], colors: ['#39414f','#f2f0ea'] },
  { id: 'overall', name: 'Kertésznadrág pólóval', slot: 'egybe', parts: ['Nadrág','Póló'], colors: ['#6d8fb0','#f4f0e8'] },
  { id: 'kontos', name: 'Köntös', slot: 'egybe', parts: ['Anyag'], colors: ['#dd8fa8'], shiny: true },
  { id: 'pizsama', name: 'Pizsama', slot: 'egybe', parts: ['Felső','Nadrág'], colors: ['#a9c0cf','#a9c0cf'] },
  { id: 'furdoruha', name: 'Fürdőruha', slot: 'egybe', parts: ['Anyag'], colors: ['#2f6f7e'] },
  { id: 'furdosort', name: 'Fürdősort', slot: 'egybe', parts: ['Anyag'], colors: ['#e09a4a'] },
  { id: 'sportcipo', name: 'Sportcipő', slot: 'cipo', parts: ['Cipő'], colors: ['#44597a'] },
  { id: 'futocipo', name: 'Futócipő', slot: 'cipo', parts: ['Cipő'], colors: ['#9aa3aa'] },
  { id: 'felcipo', name: 'Félcipő', slot: 'cipo', parts: ['Cipő'], colors: ['#4a3126'] },
  { id: 'lakkcipo', name: 'Bebújós cipő', slot: 'cipo', parts: ['Cipő'], colors: ['#26262a'] },
  { id: 'bakancs', name: 'Bőr bokacipő', slot: 'cipo', parts: ['Cipő'], colors: ['#5a4030'] },
  { id: 'bokacsizma', name: 'Bokacsizma', slot: 'cipo', parts: ['Cipő'], colors: ['#d8cbb5'] },
  { id: 'csizma', name: 'Hosszú csizma', slot: 'cipo', parts: ['Csizma'], colors: ['#4b3a30'] },
  { id: 'gumicsizma', name: 'Gumicsizma', slot: 'cipo', parts: ['Csizma'], colors: ['#e6c34a'] },
  { id: 'balerina', name: 'Balerinacipő', slot: 'cipo', parts: ['Cipő'], colors: ['#26262a'] },
  { id: 'masnis', name: 'Masnis balerina', slot: 'cipo', parts: ['Cipő','Masni'], colors: ['#c9745a','#f4f0e8'] },
  { id: 'pantoscipo', name: 'Pántos cipő', slot: 'cipo', parts: ['Cipő'], colors: ['#4b3a30'] },
  { id: 'bokazokni', name: 'Rövid zokni', slot: 'zokni', parts: ['Zokni'], colors: ['#f4f0e8'] },
  { id: 'zokni', name: 'Hosszú zokni', slot: 'zokni', parts: ['Zokni'], colors: ['#5b626b'] },
  { id: 'terdzokni', name: 'Térdzokni', slot: 'zokni', parts: ['Zokni'], colors: ['#f4f0e8'] },
  { id: 'harisnya', name: 'Harisnya', slot: 'zokni', parts: ['Harisnya'], colors: ['#3a3532'] },
  { id: 'mezitlab', name: 'Nincs cipő', slot: 'cipo', parts: [], colors: [] },
].map(c => ({ ...c, sex: F_ONLY.has(c.id) ? 'f' : M_ONLY.has(c.id) ? 'm' : undefined }) as ClothDef).concat(SEWN_CLOTHES as ClothDef[]);
export const CLOTH = Object.fromEntries(CLOTHES.map(x => [x.id, x])) as Record<string, ClothDef>;
export const OUTFIT_NAMES = { hetkoznapi: 'Hétköznapi', munka: 'Munka', sport: 'Sport', alvas: 'Alvás', unnepi: 'Ünnepi', furdo: 'Fürdő', templom: 'Templom' } as const;
export const CLOTH_COLORS = ['#f4f0e8', '#d8cbb5', '#b59f7b', '#8a6a4b', '#4b3a30', '#26262a', '#5b626b', '#9aa3aa', '#44597a', '#6d8fb0', '#a9c0cf', '#2f6f7e', '#5d8a72', '#8aa58c', '#c3cf8f', '#e6c34a', '#e09a4a', '#c9745a', '#a5382e', '#7a2f3d', '#dd8fa8', '#b58ac0', '#6a4a78'];
/** A végső alakérték: alaptípus + saját finomítás. */
export function finalMorph(a: { presets: Record<string, string>; morphs: Record<string, number> }): (k: string) => number {
  const base: MorphSet = {};
  for (const part of PARTS) Object.assign(base, part.presets.find(x => x.id === a.presets[part.id])?.m ?? {});
  return k => (base[k] ?? 0) + (a.morphs[k] ?? 0);
}
