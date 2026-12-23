export type ID = string;
export type LifeStage = 'ujszulott' | 'ovodas' | 'kisiskolas' | 'kamasz' | 'ifjuFelnott' | 'felnott' | 'idos';
export type NeedKey = 'ehseg' | 'energia' | 'higienia' | 'mosdo' | 'szorakozas' | 'tarsasag';
export type OutfitKey = 'hetkoznapi' | 'munka' | 'sport' | 'alvas' | 'unnepi' | 'furdo' | 'templom';
export type Speed = 0 | 1 | 2 | 3;

export const NEEDS: NeedKey[] = ['ehseg', 'energia', 'higienia', 'mosdo', 'szorakozas', 'tarsasag'];
export const STAGES: LifeStage[] = ['ujszulott', 'ovodas', 'kisiskolas', 'kamasz', 'ifjuFelnott', 'felnott', 'idos'];
export const OUTFITS: OutfitKey[] = ['hetkoznapi', 'munka', 'sport', 'alvas', 'unnepi', 'furdo', 'templom'];

export interface Settings {
  moneyMult: 1 | 2 | 5 | 10;
  bills: boolean;
  freeBuild: boolean;
  freeWill: boolean;
  aging: boolean;
  stageDays: Record<LifeStage, number>;
  endOfLife: 'vegtelen' | 'bucsu';
  pregnancyDays: number;
  visitors: boolean;
  quality: 'alacsony' | 'kozepes' | 'magas';
  sound: boolean;
  camSpeed: number;
  textScale: number;
}

export interface GameState {
  saveVersion: number;
  time: { minute: number; day: number; speed: Speed };
  money: number;
  settings: Settings;
  householdId: ID;
  households: Record<ID, Household>;
  sims: Record<ID, Sim>;
  lots: Record<ID, Lot>;
  relationships: Record<string, Relationship>;
  visitors: { simId: ID; leaveAt: number }[];
  memorial: { name: string; day: number }[];
  nextId: number;
  /** Templomlátogatás: hol vannak, és kik mentek el. */
  mail?: Mail[];
  outing?: { lotId: ID; simIds: ID[] } | null;
  lastRealTime: number;
}

export interface Household {
  id: ID; name: string; memberIds: ID[]; lotId: ID;
  /** Megfőzött, még el nem fogyasztott adagok és minőségük (0..10). */
  /** régi mentésekből */ meals?: number; mealQuality?: number;
  /** maradék a hűtőben */ fridge?: Dish[];
  dishes: number; veggies: number;
}

/** Egy tál étel: mi az, hány adag, milyen jó, és mikor készült. */
export interface Dish { food: string; portions: number; quality: number; born: number; bad?: boolean }
export interface Moodlet { id: string; value: number; expiresAtMinute: number; reason: string }
export interface CareerState { careerId: string; level: number; performance: number; workFromHome: boolean }
export interface Relationship { friendship: number; romance: number; family?: 'szulo' | 'gyerek' | 'testver' | 'par' | 'nagyszulo' | 'unoka' }
export interface QueuedAction {
  id: ID; actionId: string; targetObjectId?: ID; targetSimId?: ID;
  cell?: [number, number];
  phase: 'walk' | 'do'; progress: number; auto: boolean;
  food?: number; quality?: number; /** melyik étel, hány adag */ recipe?: string; portions?: number; /** eltérő hossz */ dur?: number; tries?: number;
  /** beszélgetés: melyik mondatok, és jól fogadták-e */ seed?: number; bad?: boolean;
  /** várakozás foglalt helyre (percben) */ fine?: { x: number; z: number } | null; wait?: number;
}
export interface Favorites { color: string; food: string; music: string; hobby: string; dislike: string }
export interface OutfitItem { id: string; colors: string[]; /** minta; ha nincs, egyszínű */ pat?: string }
export interface Outfit { items: OutfitItem[] }

/** Smink. A kérdőjeles részek a régi mentésekből hiányozhatnak. */
export interface Makeup { lips: number; lipColor: string; eyes: number; lipStyle?: string; shadow?: string; shadowStyle?: string; liner?: string; linerColor?: string; lash?: string; lashLen?: number; lashColor?: string; blush?: number; blushColor?: string; blushStyle?: string; contour?: number; glow?: number; base?: number }
export interface Sculpt { v: number; r: number; m: boolean; d: [number, number, number]; /** melyik testrészre hat; a többi nem mozdul */ z?: string }
export interface Appearance {
  baseBody: 'female' | 'male';
  presets: { face: string; eyes: string; nose: string; mouth: string; ears: string; brows: string; body: string };
  morphs: Record<string, number>;
  skin: { tone: string; lightness: number; warmth: number; freckles: number; moles: number; blush: number; wrinkles: number };
  eyeColor: string;
  hair: { style: string; color: string; color2: string; mode: 'egyszinu' | 'melir' | 'ombre'; length: number; volume: number; bangs?: string; bangLen?: number; strands?: string; strandLen?: number };
  facialHair: { style: string; color: string };
  makeup: Makeup;
  glasses: { style: string; color: string };
  /** nyaklánc: kereszt; a papon stóla is */
  /** alsónemű: felső, alsó rész és színük */ under?: { top: string; bottom: string; colors: string[] };
  jewel?: { style: string; color: string; /** fülbevaló, karkötő */ ear?: string; wrist?: string; ring?: string }; stole?: string; /** papi felsőruha */ vest?: string;
  height: number;
  /** Egérrel formált részek: v a megfogott pont, r a kör sugara (dm), m: a másik oldal is, d: elmozdulás (0,1 mm). */
  sculpt?: Sculpt[];
  outfits: Record<OutfitKey, Outfit>;
}

export interface Sim {
  id: ID; firstName: string; lastName: string;
  stage: LifeStage; daysInStage: number; agingEnabled: boolean;
  appearance: Appearance;
  traits: string[]; aspiration: string; aspirationDone: boolean; favorites: Favorites;
  needs: Record<NeedKey, number>;
  moodlets: Moodlet[];
  skills: Record<string, { level: number; xp: number }>;
  career: CareerState | null;
  school: { grade: number; performance: number; homework: boolean } | null;
  position: { x: number; z: number; rotY: number; /** lépcsőn: magasság a saját szintje fölött */ h?: number };
  location: 'home' | 'work' | 'school' | 'away';
  seat: { objectId: ID; slot: number; from: [number, number] } | null;
  path: [number, number][];
  queue: QueuedAction[];
  asleep: boolean;
  freeWill: boolean;
  parentIds: ID[]; partnerId: ID | null;
  pregnancy: { daysLeft: number; otherParentId: ID } | null;
  stats: Record<string, number>;
  workLog: string | null;
  idle: number;
}

export interface TileSurface { pattern: string; color: string }
export interface Wall { kind: 'fal' | 'ajto' | 'ablak'; variant: string; colorA: string; colorB: string; patternA: string; patternB: string; /** ajtólap vagy ablakkeret színe, illetve a keret vagy zsalu színe */ color?: string; color2?: string }
export interface PlacedObject { id: ID; defId: string; x: number; z: number; rot: number; colors: string[]; state: { off?: boolean; stage?: number; water?: number; growth?: number; art?: number; /** lámpa: magától kapcsol */ auto?: boolean; /** tál étel */ portions?: number; quality?: number; born?: number; bad?: boolean; food?: string }; /** másik tárgyon áll */ on?: ID; /** ennyivel van feljebb az alaphelyzetnél */ y?: number }
export interface Lot {
  id: ID; name: string; size: { w: number; d: number }; value: number;
  tiles: (TileSurface | null)[];
  walls: Record<string, Wall>;
  objects: Record<ID, PlacedObject>;
  /** különleges épület (templom) magasabb falai */
  wallH?: number;
  /** szintek száma; az emeletek a földszint sorai után következnek, egy üres sorral elválasztva */
  levels?: number;
  roof?: Roof;
}
export interface Roof { kind: 'nyereg' | 'kontyolt' | 'felnyereg' | 'lapos' | 'nincs'; pattern: string; color: string; /** meredekség */ pitch: number; /** gerinc iránya */ turn?: boolean }

/** Közben folyó beszélgetés: nem kell hozzá megállni. */
export interface Chat { a: ID; b: ID; id: string; p: number; seed: number; bad: boolean; auto: boolean; wait: number }
export interface Mail { id: ID; kind: 'level' | 'szamla' | 'kepeslap' | 'ajandek'; from: string; title: string; text: string; amount?: number; due?: number; day: number; read: boolean; done?: boolean }
export type Pose = 'vag' | 'puszi' | 'puszitkap' | 'osszebuj' | 'all' | 'ul' | 'fekszik' | 'hasznal' | 'eszik' | 'foz' | 'gepel' | 'fest' | 'gitar' | 'zongora' | 'fut' | 'beszel' | 'nevet' | 'olel' | 'integet' | 'olvas' | 'ringat' | 'mosakszik' | 'kertesz' | 'kad' | 'torna' | 'iszik' | 'csok' | 'ir' | 'mosogat' | 'fogmos' | 'zuhany' | 'telefon' | 'as' | 'hallgat' | 'ima' | 'terdel' | 'keresztvet' | 'gyertya' | 'ikon' | 'aldas' | 'pap' | 'jatszik' | 'suly' | 'tancol' | 'uszik';
