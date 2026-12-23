import type { Appearance, GameState, LifeStage, Lot, NeedKey, Outfit, Sim } from '../core/types';
import { NEEDS } from '../core/types';
import { clamp, lerp, mixHex, pick, uid } from '../core/util';
import { ASPIRATIONS, defaultSettings, FAV, NAMES, SKILLS, TRAITS } from '../data/life';
import { BANGS, BEARDS, CLOTH, EYE_COLORS, HAIR, HAIR_COLORS, HAIRS, LOOKS, PARTS, SKIN_TONES, STRANDS } from '../data/looks';

type R = () => number;
/** A templom papja. */
export function newPriest(id: string, orth: boolean): Sim {
  const s = newSim('male', orth ? 'idos' : 'felnott', 'atya'), a = s.appearance = defaultAppearance('male'); s.id = id;
  const robe = outfit(orth ? ['sticharion'] : ['alba'], ['szovet', '#26262a'], ['felcipo', '#26221f']); for (const k of Object.keys(a.outfits) as (keyof typeof a.outfits)[]) a.outfits[k] = robe;
  a.hair.style = orth ? 'hatrafesult' : 'klasszikus'; a.hair.color = orth ? '#b9b4ac' : '#4a3426'; a.facialHair = { style: orth ? 'hosszuszakall' : 'nincs', color: a.hair.color }; a.jewel = { style: orth ? 'ortodox' : 'nincs', color: '#d9b45a' }; if (orth) a.jewel.style = 'nagykereszt'; a.vest = orth ? 'felon_arany' : 'romai_bordo'; a.eyeColor = EYE_COLORS[1][1]; s.firstName = orth ? 'Miklós atya' : 'Gábor atya'; s.lastName = ''; s.location = 'away'; s.traits = ['hivo', 'nyugodt', 'baratsagos']; s.agingEnabled = false; return s;
}
export const SAVE_VERSION = 6;
const outfit = (...ids: (string | [string, ...string[]])[]): Outfit => ({ items: ids.map(i => { const [id, ...c] = Array.isArray(i) ? i : [i]; return { id, colors: CLOTH[id].colors.map((d, k) => c[k] ?? d) }; }) });

const it = (id: string, c0?: string, pat?: string): Outfit['items'][number] => { const d = CLOTH[id], p = pat ?? d.pat; return { id, colors: d.colors.map((x, k) => (k ? x : c0 ?? x)), ...(p ? { pat: p } : {}) }; };
export function randomOutfits(body: 'female' | 'male', r: R = Math.random): Appearance['outfits'] {
  const f = body === 'female', P = <T,>(l: T[]) => pick(l, r), soft = ['#f4f0e8', '#d8cbb5', '#b59f7b', '#a9c0cf', '#8aa58c', '#dd8fa8', '#7a2f3d', '#44597a', '#26262a', '#9aa3aa', '#c9745a', '#5a4030'], man = ['#f4f0e8', '#44597a', '#5d6b52', '#26262a', '#7a2f3d', '#9aa3aa', '#b59f7b', '#2f6f7e', '#5b626b'], dark = ['#26262a', '#39414f', '#4b3a30', '#7a2f3d', '#5b6144', '#44597a'], O = (...l: (Outfit['items'][number] | false | null | '')[]): Outfit => ({ items: l.filter(Boolean) as Outfit['items'] }), S = () => P(f ? soft : man), light = '#f4f0e8';
  const suit = (c: string, top: string, coat = true) => [it(top, top === 'ferfi_garbo' ? '#26262a' : '#f4f0e8'), it('eles_nadrag', c), ...(coat ? [it('ferfi_zako', c)] : [])];
  const jean = f ? P(['boszaru_farmer', 'trapez_farmer', 'farmer']) : P(['egyenes_farmer', 'farmer']);
  const casual = f ? r() < 0.3 ? O(it(P(['viragos_nyari', 'ujjatlan_pottyos', 'oves_midi', 'pantos_hosszu', 'halter_midi', 'ingruha']), P(['#f4f0e8', '#a9c0cf', '#dd8fa8', '#8aa58c', '#c9745a']), r() < 0.35 ? P(['aprovirag', 'pottyos', 'viragos']) : undefined), it(P(['szandal', 'balerina', 'mokaszin']))) : r() < 0.3 ? O(it(P(['bordas_triko', 'garbo', 'konyokig_kotott', 'sima_trikofelso']), S()), it(P(['rakott_midi', 'szaten_midi', 'hosszu_loknis', 'egyenes_midi', 'farmermini']), P(['#e9e2d4', '#b59f7b', '#4b3a30', '#c9918f', '#26262a'])), r() < 0.5 && it(P(['kardigan', 'gombolt_kardigan', 'farmerdzseki'])), it(P(['balerina', 'pantos_topan', 'mokaszin']))) : O(it(P(['polo', 'sima_trikofelso', 'bordas_triko', 'garbo', 'noi_ing', 'bo_pulover', 'garbos_dudor', 'csavart_pulover', 'konyokig_kotott', 'ejtett_pulover', 'dudoros_kotott']), S()), it(jean), r() < 0.25 && it(P(['bordzseki', 'kardigan', 'farmerdzseki', 'noi_zako'])), it('bokazokni', light), it(P(['sportcipo', 'futocipo', 'bokacsizma'])))
    : O(it(P(['polo', 'zsebespolo', 'bo_polo', 'hosszuujju', 'henley', 'flanel', 'len_ing', 'ferfi_pulover', 'ferfi_garbo', 'galleros_kotott', 'vekony_kotott', 'cipzaras_nyaku', 'galleros', 'kapucnis']), S()), it(r() < 0.65 ? jean : P(['chino', 'oldalzsebes', 'eles_nadrag', 'bermuda', 'ferfi_farmersort'])), r() < 0.25 && it(P(['bordzseki', 'bomber', 'ingdzseki', 'nyitott_ing', 'puhamelleny'])), it(P(['bokazokni', 'zokni']), P([light, '#5b626b'])), it(P(['sportcipo', 'futocipo', 'felcipo', 'bakancs'])));
  return {
    hetkoznapi: casual,
    munka: f ? r() < 0.5 ? O(it(P(['noi_ing', 'masnis_bluz', 'garbo']), P(['#f4f0e8', '#a9c0cf', '#26262a'])), it(P(['egyenes_midi', 'bo_szovet']), P(['#b59f7b', '#26262a', '#39414f', '#e9e2d4'])), it('noi_zako', P(['#39414f', '#b59f7b', '#26262a'])), it('mokaszin')) : O(it('noi_ing', P(['#f4f0e8', '#a9c0cf'])), it('bo_szovet', P(['#26262a', '#b59f7b', '#39414f'])), it('hegyes_cipo', '#26262a')) : O(...suit(P(['#39414f', '#2f3f5f', '#4b4640', '#26262a', '#5b626b']), P(['ing_nyakkendo', 'nyitott_galler', 'ferfi_garbo']), r() < 0.6), it('zokni', '#26262a'), it('felcipo')),
    sport: f ? O(it(P(['cipzaros_sport', 'sima_trikofelso', 'triko']), S()), it(P(['leggings_magas', 'trapez_leggings', 'futonadrag']), P(['#26262a', '#4b3a30', '#44597a'])), it('bokazokni', light), it('futocipo')) : O(it(P(['bo_polo', 'polo', 'cipzaros_sport']), S()), it(P(['futonadrag', 'passzes_melegito']), P(['#26262a', '#5b626b', '#39414f'])), it('bokazokni', light), it('futocipo')),
    alvas: O(it(P(f ? ['csikos_pizsama', 'bordas_pizsama', 'rovid_pizsama'] : ['csikos_pizsama', 'rovid_pizsama']), P(f ? ['#e3b4bf', '#f4f0e8', '#a9c0cf', '#c3cf8f'] : ['#a9c0cf', '#44597a', '#9aa3aa'])), it('mezitlab')),
    unnepi: f ? O(it(P(['estelyi', 'midiruha', 'szaten_pantos', 'sello_ruha']), P(['#7a2f3d', '#26262a', '#2f5a48', '#44597a', '#e9e2d4'])), it('hegyes_cipo', '#26262a')) : O(...(r() < 0.4 ? suit('#1b1b1e', 'ing_csokor') : suit(P(['#26262a', '#2f3f5f', '#4b3a30', '#2f4a3c', '#9aa3aa']), 'ing_nyakkendo')), it('zokni', '#26262a'), it('felcipo')),
    furdo: O(it(f ? 'egyreszes_furdo' : 'furdosort', P(['#2f6f7e', '#44597a', '#7a2f3d', '#e09a4a'])), it('mezitlab')),
    templom: f ? O(...(r() < 0.5 ? [it(P(['oves_midi', 'ingruha', 'hosszu_egyszeru', 'atlapolt_ruha', 'sello_ruha']), P(['#a9c0cf', '#f4f0e8', '#8f9c74', '#e9e2d4', '#7a2f3d']))] : [it(P(['masnis_bluz', 'noi_ing', 'konyokig_kotott', 'garbo']), P(['#f4f0e8', '#26262a', '#a9c0cf'])), it(P(['rakott_midi', 'hosszu_loknis', 'hosszu_atlapolt', 'szaten_midi']), P(dark.concat('#c9918f', '#e9e2d4')))]), r() < 0.5 && it(P(['fejkendo', 'csipkekendo'])), it(P(['balerina', 'mokaszin', 'hegyes_cipo']))) : O(...suit(P(['#26262a', '#39414f', '#4b4640', '#2f3f5f']), P(['ing_nyakkendo', 'nyitott_galler']), r() < 0.6), it('zokni', '#26262a'), it('felcipo')),
  };
}

/** Karakteres formák, amelyek véletlenül csak ritkán jönnek ki (a szerkesztőben persze választhatók). */
const RARE = { female: ['szogletes', 'markans', 'korte', 'szigoru', 'vastag', 'egyenesb', 'sas', 'szeles', 'zomok', 'izmos', 'melyen', 'keskeny', 'elallo', 'nagyful', 'lefele', 'vekony'], male: ['kerek', 'korte', 'sziv', 'vekonyb', 'sas', 'melyen', 'elallo', 'lefele', 'macska', 'zomok'] };
export function randomPart(a: Appearance, part: string, r: R = Math.random, soft = false) {
  const P = PARTS.find(x => x.id === part)!;
  const nice = P.presets.filter(x => !RARE[a.baseBody].includes(x.id));
  a.presets[P.id] = pick(soft && r() < 0.9 ? nice : P.presets, r).id;
  for (const [k] of P.sliders) a.morphs[k] = k === 'earPoint' ? 0 : +((r() + r() - 1) * (k === 'doubleChin' || k === 'eyeBag' || k === 'belly' ? 0.25 : 0.42) * (soft ? 0.42 : 1)).toFixed(2);
}
export function defaultAppearance(body: 'female' | 'male'): Appearance {
  const f = body === 'female';
  return {
    baseBody: body, presets: { face: 'ovalis', eyes: 'mandula', nose: 'egyenes', mouth: 'termeszetes', ears: 'atlagosful', brows: f ? 'puha' : 'egyenesb', body: 'atlagos' }, morphs: {},
    skin: { tone: SKIN_TONES[2], lightness: 0, warmth: 0, freckles: 0, moles: 0, blush: 0.35, wrinkles: 0 }, eyeColor: EYE_COLORS[0][1],
    hair: { style: f ? 'vallig' : 'klasszikus', color: HAIR_COLORS[3], color2: HAIR_COLORS[6], mode: 'egyszinu', length: 0, volume: 0 },
    facialHair: { style: 'nincs', color: HAIR_COLORS[3] }, makeup: { lips: 0, lipColor: '#b5474f', eyes: f ? 0.25 : 0 }, glasses: { style: 'nincs', color: '#33302e' },
    height: 1, outfits: randomOutfits(body),
  };
}
export function randomAppearance(body: 'female' | 'male', r: R = Math.random): Appearance {
  const a = defaultAppearance(body), f = body === 'female';
  for (const p of PARTS) randomPart(a, p.id, r, true);
  const t = Math.floor(r() * SKIN_TONES.length * (r() < 0.6 ? 0.55 : 1));
  a.skin = { tone: SKIN_TONES[t], lightness: 0, warmth: +(r() * 0.6 - 0.3).toFixed(2), freckles: r() < 0.25 ? +r().toFixed(2) : 0, moles: r() < 0.2 ? 0.2 : 0, blush: +(0.2 + r() * 0.4).toFixed(2), wrinkles: 0 };
  a.eyeColor = t > 7 ? pick(['#6b4527', '#40281a', '#93733f'], r) : pick(EYE_COLORS, r)[1];
  const hc = t > 6 ? pick(HAIR_COLORS.slice(0, 3), r) : pick(HAIR_COLORS.slice(0, 10), r);
  let w = r() * HAIRS.reduce((q, x) => q + (f ? x.f : x.m), 0); const style = (HAIRS.find(x => (w -= f ? x.f : x.m) < 0) ?? HAIRS[2]).id;
  a.hair = { style, color: hc, color2: mixHex(hc, '#f0d9a8', 0.5), mode: r() < 0.15 ? 'melir' : 'egyszinu', length: +(r() * 0.6 - 0.3).toFixed(2), volume: +(r() * 0.6 - 0.3).toFixed(2), bangs: f && r() < 0.35 ? pick(BANGS.slice(1), r)[0] : 'nincs', strands: f && HAIR[style].s?.tie && r() < 0.45 ? pick(STRANDS.slice(1), r)[0] : 'nincs' };
  a.facialHair = { style: !f && r() < 0.45 ? pick(BEARDS.slice(1, 6), r)[0] : 'nincs', color: hc };
  a.makeup = f ? { ...pick(r() < 0.7 ? LOOKS.slice(0, 3) : LOOKS.slice(3), r).m } : { lips: 0, lipColor: '#b5474f', eyes: 0 };
  a.glasses = { style: r() < 0.15 ? pick(['vekony', 'szogletes', 'felkeret'], r) : 'nincs', color: '#33302e' };
  a.height = +(0.94 + r() * 0.12).toFixed(3); a.outfits = randomOutfits(body, r);
  return a;
}

/** Öröklődés: a szülők végső arcvonásainak súlyozott keveréke kis eltéréssel. */
export function inherit(p1: Appearance, p2: Appearance, body: 'female' | 'male', r: R = Math.random): Appearance {
  const a = randomAppearance(body, r);
  for (const P of PARTS) {
    const [m, o] = r() < 0.5 ? [p1, p2] : [p2, p1];
    a.presets[P.id] = m.presets[P.id];
    const base = P.presets.find(x => x.id === m.presets[P.id])?.m ?? {}, ob = P.presets.find(x => x.id === o.presets[P.id])?.m ?? {};
    for (const [k] of P.sliders) {
      const mv = (base[k] ?? 0) + (m.morphs[k] ?? 0), ov = (ob[k] ?? 0) + (o.morphs[k] ?? 0), w = 0.15 + r() * 0.5;
      a.morphs[k] = +clamp(lerp(mv, ov, w) - (base[k] ?? 0) + (r() - 0.5) * 0.12, -1, 1).toFixed(2);
    }
  }
  a.skin = { ...p1.skin, tone: mixHex(p1.skin.tone, p2.skin.tone, 0.2 + r() * 0.6), warmth: lerp(p1.skin.warmth, p2.skin.warmth, r()), freckles: r() < 0.5 ? p1.skin.freckles : p2.skin.freckles, wrinkles: 0 };
  a.eyeColor = r() < 0.5 ? p1.eyeColor : p2.eyeColor;
  a.hair.color = r() < 0.7 ? pick([p1.hair.color, p2.hair.color], r) : mixHex(p1.hair.color, p2.hair.color, r());
  a.hair.mode = 'egyszinu'; a.facialHair = { style: 'nincs', color: a.hair.color }; a.glasses.style = 'nincs'; a.makeup = { lips: 0, lipColor: '#b5474f', eyes: 0 };
  a.height = +clamp((p1.height + p2.height) / 2 + (r() - 0.5) * 0.04, 0.9, 1.1).toFixed(3);
  return a;
}

export function newSim(body: 'female' | 'male', stage: LifeStage, lastName?: string, r: R = Math.random): Sim {
  const needs = {} as Record<NeedKey, number>; NEEDS.forEach(n => (needs[n] = 68 + Math.floor(r() * 25)));
  const skills: Sim['skills'] = {}; Object.keys(SKILLS).forEach(k => (skills[k] = { level: 0, xp: 0 }));
  const tr = [...TRAITS].sort(() => r() - 0.5).slice(0, 3).map(t => t.id);
  const s: Sim = {
    id: uid('s'), firstName: pick(NAMES[body], r), lastName: lastName ?? pick(NAMES.last, r), stage, daysInStage: 0, agingEnabled: true,
    appearance: randomAppearance(body, r), traits: tr, aspiration: pick(ASPIRATIONS, r).id, aspirationDone: false,
    favorites: { color: pick(FAV.color, r)[0], food: pick(FAV.food, r), music: pick(FAV.music, r), hobby: pick(FAV.hobby, r), dislike: pick(FAV.dislike, r) },
    needs, moodlets: [], skills, career: null, school: null, position: { x: 8.5, z: 14.5, rotY: 0 }, location: 'home', seat: null, path: [], queue: [], asleep: false,
    freeWill: true, parentIds: [], partnerId: null, pregnancy: null, stats: {}, workLog: null, idle: 0,
  };
  fixStage(s); return s;
}
/** Szakaszhoz illő kinézet és iskola. */
export function fixStage(s: Sim) {
  const st = s.stage;
  s.school = st === 'ovodas' || st === 'kisiskolas' || st === 'kamasz' ? s.school ?? { grade: 4, performance: 60, homework: true } : null;
  if (st === 'ujszulott' || st === 'ovodas') s.career = null;
  if (['ujszulott', 'ovodas', 'kisiskolas'].includes(st)) { s.appearance.facialHair.style = 'nincs'; s.appearance.makeup.lips = 0; s.appearance.makeup.eyes = 0; }
}

export function newGame(name: string, sims: Sim[], lot: Lot, money: number): GameState {
  const relationships: GameState['relationships'] = {};
  const st: GameState = {
    saveVersion: SAVE_VERSION, time: { minute: 8 * 60, day: 1, speed: 1 }, money, settings: defaultSettings(), householdId: 'csalad',
    households: { csalad: { id: 'csalad', name, memberIds: sims.map(s => s.id), lotId: lot.id, fridge: [{ food: 'gulyas', portions: 3, quality: 4, born: 480 }], dishes: 0, veggies: 0 } },
    sims: Object.fromEntries(sims.map(s => [s.id, s])), lots: { [lot.id]: lot }, relationships, visitors: [], memorial: [], nextId: 1, lastRealTime: Date.now(),
  };
  // néhány szomszéd, akiket meg lehet hívni
  for (let i = 0; i < 6; i++) { const n = newSim(i % 2 ? 'male' : 'female', pick(['ifjuFelnott', 'ifjuFelnott', 'felnott', 'idos'] as LifeStage[])); n.location = 'away'; st.sims[n.id] = n; }
  sims.forEach(s => (s.daysInStage = 0));
  return st;
}
