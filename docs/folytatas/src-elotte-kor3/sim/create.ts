import type { Appearance, GameState, LifeStage, Lot, NeedKey, Outfit, Sim } from '../core/types';
import { NEEDS } from '../core/types';
import { clamp, lerp, mixHex, pick, uid } from '../core/util';
import { ASPIRATIONS, defaultSettings, FAV, NAMES, SKILLS, TRAITS } from '../data/life';
import { BANGS, BEARDS, CLOTH, CLOTH_COLORS, EYE_COLORS, HAIR, HAIR_COLORS, HAIRS, LOOKS, PARTS, SKIN_TONES, STRANDS } from '../data/looks';

type R = () => number;
/** A templom papja. */
export function newPriest(id: string, orth: boolean): Sim {
  const s = newSim('male', orth ? 'idos' : 'felnott', 'atya'), a = s.appearance = defaultAppearance('male'); s.id = id;
  const robe = outfit(['kontos', orth ? '#2a2730' : '#f3efe6'], ['ing', orth ? '#26262a' : '#f6f3ec'], ['szovet', '#26262a'], ['felcipo', '#26221f']); for (const k of Object.keys(a.outfits) as (keyof typeof a.outfits)[]) a.outfits[k] = robe;
  a.hair.style = orth ? 'hatrafesult' : 'klasszikus'; a.hair.color = orth ? '#b9b4ac' : '#4a3426'; a.facialHair = { style: orth ? 'hosszuszakall' : 'nincs', color: a.hair.color }; a.jewel = { style: orth ? 'ortodox' : 'kereszt', color: '#d9b45a' }; if (orth) a.jewel.style = 'nagykereszt'; a.stole = orth ? '#8a6a24' : '#3f7a4d'; a.eyeColor = EYE_COLORS[1][1]; s.firstName = orth ? 'Miklós atya' : 'Gábor atya'; s.lastName = ''; s.location = 'away'; s.traits = ['hivo', 'nyugodt', 'baratsagos']; s.agingEnabled = false; return s;
}
export const SAVE_VERSION = 3;
const outfit = (...ids: (string | [string, ...string[]])[]): Outfit => ({ items: ids.map(i => { const [id, ...c] = Array.isArray(i) ? i : [i]; return { id, colors: CLOTH[id].colors.map((d, k) => c[k] ?? d) }; }) });

export function randomOutfits(body: 'female' | 'male', r: R = Math.random): Appearance['outfits'] {
  const c = () => pick(CLOTH_COLORS, r), f = body === 'female';
  const casual = f && r() < 0.4 ? outfit([pick(['ruha', 'fodrosruha', 'egyszeruruha', 'miniruha', 'pantosruha', 'midiruha', 'valltalan', 'lepcsosruha', 'tunika'], r), c()], [pick(['balerina', 'pantoscipo', 'bokacsizma', 'masnis'], r), c()])
    : outfit([pick(f ? ['polo', 'zsebespolo', 'betortpolo', 'hosszuujju', 'testhezallo', 'csikos', 'ing', 'pulover', 'pantosfelso', 'mintasfelso', 'triko'] : ['polo', 'zsebespolo', 'galleros', 'hosszuujju', 'csikos', 'ing', 'pulover', 'kabat', 'betortpolo'], r), c()], pick(f ? ['farmer', 'farmer', 'leggings', 'szoknya', 'rovidnadrag', 'hosszuszoknya', 'fodros', 'ceruza', 'szovet', 'buggyos'] : ['farmer', 'farmer', 'szovet', 'terdnadrag', 'melegito', 'zsebesnadrag'], r), pick(f ? ['sportcipo', 'futocipo', 'balerina', 'bokacsizma', 'pantoscipo'] : ['sportcipo', 'futocipo', 'felcipo', 'bakancs'], r));
  // cipőhöz zokni, szoknyához néha harisnya
  const socks = (o: Outfit, id: string, color: string) => { o.items.push({ id, colors: [color] }); return o; }, has = (o: Outfit, ...l: string[]) => o.items.some(i => l.includes(i.id)), light = ['#f4f0e8', '#d9d6d0', '#5b626b', '#26262a'];
  if (has(casual, 'sportcipo', 'futocipo', 'felcipo', 'bakancs', 'bokacsizma')) socks(casual, r() < 0.5 ? 'bokazokni' : 'zokni', pick(light, r)); else if (r() < 0.3 && !has(casual, 'farmer', 'leggings', 'szovet', 'buggyos')) socks(casual, 'harisnya', pick(['#3a3532', '#c99f86', '#26262a'], r));
  return {
    hetkoznapi: casual,
    munka: f && r() < 0.4 ? socks(outfit('kosztum', 'balerina'), 'harisnya', '#c99f86') : f ? outfit(r() < 0.6 ? pick(['zako', 'ketsoros'], r) : ['ing', c()], f && r() < 0.4 ? 'ceruza' : 'szovet', 'balerina') : socks(outfit(r() < 0.6 ? pick(['zako', 'ketsoros'], r) : ['ing', c()], 'szovet', 'felcipo'), 'zokni', '#26262a'),
    sport: socks(outfit([f ? pick(['sportfelso', 'triko'], r) : pick(['triko', 'polo'], r), c()], f ? 'leggings' : 'terdnadrag', 'futocipo'), 'bokazokni', '#f4f0e8'),
    alvas: outfit(r() < 0.75 ? ['pizsama', c()] : ['kontos', c()], 'mezitlab'),
    unnepi: f ? outfit([pick(['estelyi', 'midiruha', 'lepcsosruha'], r), c()], 'balerina') : socks(outfit(r() < 0.4 ? 'szmoking' : 'zako', 'szovet', 'felcipo'), 'zokni', '#26262a'),
    furdo: outfit([f || r() < 0.4 ? 'furdoruha' : 'furdosort', c()], 'mezitlab'),
  };
}

/** Karakteres formák, amelyek véletlenül csak ritkán jönnek ki (a szerkesztőben persze választhatók). */
const RARE = { female: ['szogletes', 'markans', 'korte', 'szigoru', 'vastag', 'egyenesb', 'sas', 'szeles', 'zomok', 'izmos', 'melyen', 'keskeny', 'elallo', 'nagyful', 'lefele', 'vekony'], male: ['kerek', 'korte', 'sziv', 'vekonyb', 'sas', 'melyen', 'elallo', 'lefele', 'macska', 'zomok'] };
export function randomPart(a: Appearance, part: string, r: R = Math.random, soft = false) {
  const P = PARTS.find(x => x.id === part)!;
  const nice = P.presets.filter(x => !RARE[a.baseBody].includes(x.id));
  a.presets[P.id] = pick(soft && r() < 0.9 ? nice : P.presets, r).id;
  for (const [k] of P.sliders) a.morphs[k] = k === 'afro' || k === 'azsia' || k === 'earPoint' ? 0 : +((r() + r() - 1) * (k === 'doubleChin' || k === 'eyeBag' || k === 'belly' ? 0.25 : 0.42) * (soft ? 0.42 : 1)).toFixed(2);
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
  const o = r(); if (t > 7) { a.morphs.afro = +(0.55 + r() * 0.45).toFixed(2); a.morphs.azsia = 0; } else if (t < 6 && o < 0.18) { a.morphs.azsia = +(0.6 + r() * 0.4).toFixed(2); a.morphs.epicanthus = 0.3; } else if (t > 4 && o < 0.5) a.morphs.afro = +(r() * 0.6).toFixed(2);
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
    households: { csalad: { id: 'csalad', name, memberIds: sims.map(s => s.id), lotId: lot.id, meals: 2, mealQuality: 3, dishes: 0, veggies: 0 } },
    sims: Object.fromEntries(sims.map(s => [s.id, s])), lots: { [lot.id]: lot }, relationships, visitors: [], memorial: [], nextId: 1, lastRealTime: Date.now(),
  };
  // néhány szomszéd, akiket meg lehet hívni
  for (let i = 0; i < 6; i++) { const n = newSim(i % 2 ? 'male' : 'female', pick(['ifjuFelnott', 'ifjuFelnott', 'felnott', 'idos'] as LifeStage[])); n.location = 'away'; st.sims[n.id] = n; }
  sims.forEach(s => (s.daysInStage = 0));
  return st;
}
