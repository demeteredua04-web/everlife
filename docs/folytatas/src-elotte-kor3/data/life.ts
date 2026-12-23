import type { LifeStage, NeedKey, Settings } from '../core/types';

export const STAGE_INFO: Record<LifeStage, { name: string; days: number; desc: string }> = {
  ujszulott: { name: 'Újszülött', days: 2, desc: 'Másoktól függ, etetni, pelenkázni és ringatni kell.' },
  ovodas: { name: 'Óvodás', days: 4, desc: 'Játszik, óvodába jár.' },
  kisiskolas: { name: 'Kisiskolás', days: 7, desc: 'Iskolába jár, házi feladatot ír, hobbikat kezd.' },
  kamasz: { name: 'Kamasz', days: 7, desc: 'Középiskolás, részmunkát vállalhat.' },
  ifjuFelnott: { name: 'Ifjú felnőtt', days: 14, desc: 'Karrier, párkapcsolat, gyerekvállalás.' },
  felnott: { name: 'Felnőtt', days: 14, desc: 'Előléptetések, család.' },
  idos: { name: 'Idős', days: 10, desc: 'Nyugdíjas, unokázik, lassabban mozog.' },
};
export const STAGE_PRESETS: Record<string, number> = { 'Nagyon rövid': 0.3, 'Rövid': 0.6, 'Normál': 1, 'Hosszú': 2, 'Nagyon hosszú': 4 };

export const NEED_INFO: Record<NeedKey, { name: string; decay: number; weight: number; icon: string; low: string }> = {
  ehseg: { name: 'Éhség', decay: 4, weight: 1.4, icon: 'food', low: 'Éhes' },
  energia: { name: 'Energia', decay: 3, weight: 1.3, icon: 'bolt', low: 'Fáradt' },
  higienia: { name: 'Higiénia', decay: 2.5, weight: 0.8, icon: 'drop', low: 'Koszosnak érzi magát' },
  mosdo: { name: 'Mosdó', decay: 6, weight: 1, icon: 'wc', low: 'Mosdóba kell mennie' },
  szorakozas: { name: 'Szórakozás', decay: 3, weight: 0.8, icon: 'star', low: 'Unatkozik' },
  tarsasag: { name: 'Társaság', decay: 2.5, weight: 0.8, icon: 'chat', low: 'Magányos' },
};

export function defaultSettings(): Settings {
  const stageDays = {} as Settings['stageDays'];
  (Object.keys(STAGE_INFO) as LifeStage[]).forEach(s => (stageDays[s] = STAGE_INFO[s].days));
  return { moneyMult: 2, bills: true, freeBuild: false, freeWill: true, aging: true, stageDays, endOfLife: 'vegtelen', pregnancyDays: 3, visitors: true, quality: 'kozepes', sound: true, camSpeed: 1, textScale: 1 };
}

export interface TraitDef { id: string; name: string; desc: string; decay?: Partial<Record<NeedKey, number>>; skill?: Record<string, number>; social?: number; romance?: number; mood?: number; likes?: string[]; work?: number }
export const TRAITS: TraitDef[] = [
  { id: 'vidam', name: 'Vidám', desc: 'Alapból jobb a kedve.', mood: 7 },
  { id: 'lusta', name: 'Lusta', desc: 'Szeret pihenni, a munkában lassabban halad.', decay: { energia: 1.2 }, work: 0.85, likes: ['tevezes', 'szundi'] },
  { id: 'ambiciozus', name: 'Ambiciózus', desc: 'Gyorsabban lép előre a munkában.', work: 1.3 },
  { id: 'rendmanias', name: 'Rendmániás', desc: 'Magától is elmosogat és tisztálkodik.', decay: { higienia: 1.15 }, likes: ['mosogatas', 'zuhanyzas'] },
  { id: 'kreativ', name: 'Kreatív', desc: 'Gyorsabban fejlődik festésben és zenében.', skill: { festes: 1.4, zene: 1.3, iras: 1.2 }, likes: ['festes', 'gitarozas'] },
  { id: 'felenk', name: 'Félénk', desc: 'Kevesebb társaság is elég neki, de lassabban barátkozik.', decay: { tarsasag: 0.6 }, social: 0.75 },
  { id: 'baratsagos', name: 'Barátságos', desc: 'Könnyen barátkozik.', social: 1.35, likes: ['beszelgetes'] },
  { id: 'romantikus', name: 'Romantikus', desc: 'A gyengéd szavak mestere.', romance: 1.4 },
  { id: 'hirtelen', name: 'Hirtelen haragú', desc: 'Kicsit nehezebb a természete.', mood: -4, social: 0.9 },
  { id: 'csaladcentrikus', name: 'Családcentrikus', desc: 'A családtagokkal gyorsabban mélyül a kapcsolata.', social: 1.15, likes: ['jatek_babaval'] },
  { id: 'aktiv', name: 'Aktív', desc: 'Lassabban fárad, gyorsabban edződik.', decay: { energia: 0.85 }, skill: { sport: 1.4 }, likes: ['futas', 'torna'] },
  { id: 'okos', name: 'Éles eszű', desc: 'Logikában és programozásban erős.', skill: { logika: 1.4, programozas: 1.3 }, likes: ['olvasas'] },
  { id: 'inyenc', name: 'Ínyenc', desc: 'Szeret enni és főzni.', decay: { ehseg: 1.1 }, skill: { fozes: 1.4 }, likes: ['fozes'] },
  { id: 'termeszet', name: 'Természetkedvelő', desc: 'A kertben érzi jól magát.', skill: { kerteszkedes: 1.5 }, likes: ['ontozes', 'virag_gondozas'] },
  { id: 'nyugodt', name: 'Nyugodt', desc: 'Semmi sem hozza ki a sodrából.', mood: 4, decay: { szorakozas: 0.8 } },
  { id: 'hivo', name: 'Hívő', desc: 'A hitéből merít erőt: magától is imádkozik, szeret templomba járni.', mood: 3, likes: ['ima', 'terdeles', 'gyertyagyujtas', 'biblia', 'keresztvetes', 'ikoncsok', 'mise', 't_hit', 't_ima'] },
  { id: 'vicces', name: 'Tréfás', desc: 'A viccei nagyot szólnak.', social: 1.1, skill: { karizma: 1.3 }, likes: ['vicc'] },
];
export const TRAIT = Object.fromEntries(TRAITS.map(t => [t.id, t]));

export interface AspirationDef { id: string; name: string; desc: string; target: number; reward: number }
export const ASPIRATIONS: AspirationDef[] = [
  { id: 'mesterszakacs', name: 'Mesterszakács', desc: '8. szintű főzés', target: 8, reward: 5000 },
  { id: 'gazdagsag', name: 'Tehetős élet', desc: '100 000 krajcár összegyűjtése', target: 100000, reward: 10000 },
  { id: 'nagycsalad', name: 'Nagycsalád', desc: 'Három gyermek felnevelése', target: 3, reward: 6000 },
  { id: 'karrier', name: 'Csúcsra törő', desc: '8. szint egy karrierben', target: 8, reward: 8000 },
  { id: 'muvesz', name: 'Ünnepelt művész', desc: '10 festmény eladása', target: 10, reward: 5000 },
  { id: 'zoldujj', name: 'Zöldujjú', desc: '15 termés betakarítása', target: 15, reward: 5000 },
  { id: 'baratsag', name: 'Mindenki barátja', desc: '4 jó barát (60 fölötti barátság)', target: 4, reward: 5000 },
  { id: 'atleta', name: 'Atléta', desc: '8. szintű sport', target: 8, reward: 5000 },
  { id: 'kodmester', name: 'Kódmester', desc: '8. szintű programozás', target: 8, reward: 5000 },
];
export const FAV = {
  color: [['Piros', '#c8433a'], ['Narancs', '#e08a3c'], ['Sárga', '#e6c34a'], ['Zöld', '#5a9a5c'], ['Kék', '#4a78b8'], ['Lila', '#8a62a8'], ['Rózsaszín', '#dd8fa8'], ['Fekete', '#33302e'], ['Fehér', '#f2efe8']] as [string, string][],
  food: ['Gulyásleves', 'Pörkölt', 'Lángos', 'Palacsinta', 'Halászlé', 'Töltött káposzta', 'Tészta', 'Saláta', 'Rántott hús', 'Gyümölcs'],
  music: ['Népzene', 'Klasszikus', 'Pop', 'Rock', 'Dzsessz', 'Elektronikus'],
  hobby: ['fozes', 'festes', 'kerteszkedes', 'zene', 'sport', 'programozas', 'iras', 'logika'],
  dislike: ['Korán kelés', 'Eső', 'Hangos zene', 'Rendetlenség', 'Várakozás', 'Pókok', 'Mosogatás'],
};
export const SKILLS: Record<string, string> = { fozes: 'Főzés', festes: 'Festés', kerteszkedes: 'Kertészkedés', zene: 'Zene', sport: 'Sport', programozas: 'Programozás', iras: 'Olvasás és írás', logika: 'Logika', karizma: 'Karizma' };

export const NAMES = {
  female: ['Anna', 'Zsófi', 'Luca', 'Hanna', 'Emma', 'Réka', 'Dóra', 'Kata', 'Lili', 'Boglárka', 'Nóra', 'Eszter', 'Flóra', 'Júlia', 'Sára', 'Virág', 'Panna', 'Ágnes'],
  male: ['Bence', 'Máté', 'Levente', 'Ádám', 'Dániel', 'Balázs', 'Gergő', 'Marci', 'Áron', 'Zalán', 'Botond', 'Péter', 'Tamás', 'Kristóf', 'Andris', 'Milán', 'Vilmos', 'Soma'],
  last: ['Kovács', 'Szabó', 'Tóth', 'Varga', 'Molnár', 'Németh', 'Farkas', 'Balogh', 'Papp', 'Lakatos', 'Juhász', 'Mészáros', 'Rácz', 'Fehér', 'Hegedűs', 'Szűcs', 'Kertész', 'Erdei'],
};
