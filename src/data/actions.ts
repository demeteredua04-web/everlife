import type { LifeStage, NeedKey, OutfitKey, Pose } from '../core/types';
import { TALK, type TalkTopic } from './talk';
type Gains = Partial<Record<NeedKey, number>>;
export interface ActionDef {
  id: string; label: string; verb: string;
  /** hossz játékpercben */
  dur: number; until?: NeedKey;
  /** igényváltozás óránként */
  gains?: Gains;
  /** szabad akarathoz: mit ígér, ha nem közvetlenül tölt */
  advert?: Gains;
  skill?: string; xp?: number;
  anim: Pose; base?: 'stand' | 'sit' | 'lie' | 'on';
  outfit?: OutfitKey; cost?: number;
  stages: LifeStage[]; minSkill?: number;
  mood?: { id: string; value: number; hours: number; reason: string };
  income?: { base: number; perLevel: number; what: string };
  special?: string;
  /** szabad akarat alapvonzereje; undefined = magától nem csinálja */
  auto?: number;
  /** ülőhelyet keres a tárgy közelében (pl. tévézés) */
  seatNear?: boolean;
}
export const ALL: LifeStage[] = ['ovodas', 'kisiskolas', 'kamasz', 'ifjuFelnott', 'felnott', 'idos'];
const KID: LifeStage[] = ['ovodas', 'kisiskolas'];
const S7: LifeStage[] = ALL.slice(1);
const TEEN: LifeStage[] = ALL.slice(2);
export const GROWN: LifeStage[] = ALL.slice(3);

const L: ActionDef[] = [
  // alvás
  { id: 'alvas', label: 'Alvás', verb: 'Alszik', dur: 720, until: 'energia', gains: { energia: 7.5 }, anim: 'fekszik', base: 'lie', outfit: 'alvas', stages: ALL, auto: 0, mood: { id: 'kipihent', value: 8, hours: 6, reason: 'Jól kialudta magát' } },
  { id: 'szundi', label: 'Szundikálás', verb: 'Szundikál', dur: 90, until: 'energia', gains: { energia: 6 }, anim: 'fekszik', base: 'lie', stages: ALL, auto: -8 },
  { id: 'foldon_alvas', label: 'Alvás a földön', verb: 'Kimerülten a földön alszik', dur: 240, gains: { energia: 6 }, anim: 'fekszik', base: 'lie', stages: ALL, mood: { id: 'foldon', value: -10, hours: 5, reason: 'A földön aludt' } },
  // étkezés
  { id: 'nasi', label: 'Nassolás', verb: 'Nassolnivalót keres', dur: 4, advert: { ehseg: 38 }, cost: 4, anim: 'hasznal', stages: ALL, auto: 0, special: 'nasi' },
  { id: 'foetel', label: 'Maradék elővétele', verb: 'Maradékot vesz elő', dur: 4, advert: { ehseg: 75 }, anim: 'hasznal', stages: ALL, auto: 6, special: 'foetel' },
  { id: 'szendvics', label: 'Szendvicskészítés', verb: 'Szendvicset készít', dur: 10, advert: { ehseg: 48 }, cost: 6, anim: 'vag', stages: S7, auto: 1, special: 'szendvics', skill: 'fozes', xp: 20 },
  { id: 'melegites', label: 'Gyorsétel melegítése', verb: 'Ételt melegít', dur: 8, advert: { ehseg: 52 }, cost: 9, anim: 'hasznal', stages: S7, auto: 1, special: 'gyorsetel' },
  { id: 'fozes', label: 'Főzés: mi legyen?', verb: 'Főz', dur: 45, advert: { ehseg: 60 }, cost: 24, anim: 'foz', stages: TEEN, auto: 5, special: 'fozes', skill: 'fozes', xp: 90 },
  { id: 'szed', label: 'Szedés az ételből', verb: 'Szed magának', dur: 2, advert: { ehseg: 80 }, anim: 'hasznal', stages: ALL, auto: 12, special: 'szed' },
  { id: 'hivas', label: 'Mindenki asztalhoz!', verb: 'Asztalhoz hív mindenkit', dur: 1, anim: 'integet', stages: ALL, special: 'hivas' },
  { id: 'elrak', label: 'Eltevés a hűtőbe', verb: 'A maradékot elteszi', dur: 4, anim: 'hasznal', stages: S7, special: 'elrak', auto: 0 },
  { id: 'kidob', label: 'Kidobás', verb: 'Kidobja az ételt', dur: 3, anim: 'hasznal', stages: S7, special: 'kidob', auto: 0 },
  { id: 'melegit', label: 'Maradék melegítése', verb: 'Megmelegíti az ételt', dur: 6, anim: 'hasznal', stages: ALL, special: 'melegit' },
  { id: 'posta', label: 'Posta megnézése', verb: 'A postát nézi', dur: 3, anim: 'hasznal', stages: S7, special: 'posta', auto: 0 },
  { id: 'tarsas', label: 'Társasjáték', verb: 'Társasjátékozik', dur: 50, gains: { szorakozas: 30, tarsasag: 6 }, anim: 'jatszik', stages: ALL, auto: 0, seatNear: true, skill: 'logika', xp: 30 },
  { id: 'tuzkore', label: 'Beszélgetés a tűznél', verb: 'A tűz körül ül', dur: 60, gains: { szorakozas: 22, energia: 2 }, anim: 'ul', base: 'sit', stages: ALL, auto: -2, mood: { id: 'tuz', value: 7, hours: 5, reason: 'Hangulatos este volt a tűznél' } },
  { id: 'piknik', label: 'Piknik', verb: 'Piknikezik', dur: 30, gains: { szorakozas: 24, ehseg: 60 }, cost: 5, anim: 'eszik', base: 'sit', stages: ALL, auto: -3, mood: { id: 'piknik', value: 7, hours: 6, reason: 'Jót piknikezett' } },
  { id: 'sutes_elad', label: 'Sütemény sütése eladásra', verb: 'Süteményt süt', dur: 70, cost: 15, anim: 'foz', stages: TEEN, minSkill: 1, skill: 'fozes', xp: 90, income: { base: 35, perLevel: 22, what: 'A sütemény elkelt' } },
  { id: 'grillezes', label: 'Grillezés: mi legyen?', verb: 'Grillezik', dur: 40, advert: { ehseg: 60, szorakozas: 10 }, gains: { szorakozas: 14 }, cost: 22, anim: 'foz', stages: TEEN, auto: 2, special: 'fozes', skill: 'fozes', xp: 80 },
  { id: 'eves', label: 'Evés', verb: 'Eszik', dur: 22, anim: 'eszik', stages: ALL, special: 'eves' },
  { id: 'kave', label: 'Kávézás', verb: 'Kávézik', dur: 10, gains: { energia: 60, szorakozas: 20 }, cost: 2, anim: 'iszik', stages: GROWN, auto: -6, mood: { id: 'kave', value: 5, hours: 3, reason: 'Finom kávét ivott' } },
  { id: 'vizivas', label: 'Egy pohár víz', verb: 'Vizet iszik', dur: 6, gains: { energia: 14, mosdo: -20 }, anim: 'iszik', stages: ALL, auto: -5 },
  { id: 'mosogatas', label: 'Mosogatás', verb: 'Mosogat', dur: 15, gains: { higienia: -4 }, anim: 'mosogat', stages: S7, special: 'mosogatas' },
  { id: 'kezmosas', label: 'Kézmosás', verb: 'Kezet mos', dur: 4, gains: { higienia: 200 }, anim: 'mosakszik', stages: ALL, auto: -8 },
  // fürdő
  { id: 'wc', label: 'WC használata', verb: 'A mosdóban van', dur: 6, gains: { mosdo: 1100, higienia: -30 }, anim: 'ul', base: 'sit', stages: ALL, auto: 6 },
  { id: 'zuhanyzas', label: 'Zuhanyzás', verb: 'Zuhanyzik', dur: 18, gains: { higienia: 290, energia: 6 }, anim: 'zuhany', base: 'on', outfit: 'furdo', stages: ALL, auto: 2, mood: { id: 'friss', value: 5, hours: 5, reason: 'Friss és tiszta' } },
  { id: 'furdes', label: 'Habfürdő', verb: 'Fürdik', dur: 40, gains: { higienia: 140, szorakozas: 18, energia: 4 }, anim: 'kad', base: 'sit', outfit: 'furdo', stages: ALL, auto: 1, mood: { id: 'habfurdo', value: 9, hours: 6, reason: 'Pihentető habfürdőt vett' } },
  { id: 'tukor', label: 'Beszéd gyakorlása', verb: 'Beszédet gyakorol a tükörnél', dur: 30, gains: { szorakozas: 4 }, anim: 'beszel', stages: S7, skill: 'karizma', xp: 90, auto: -8 },
  { id: 'fogmosas', label: 'Fogmosás', verb: 'Fogat mos', dur: 5, gains: { higienia: 150 }, anim: 'fogmos', stages: ALL, auto: -5 },
  // szórakozás
  { id: 'tevezes', label: 'Tévézés', verb: 'Tévézik', dur: 75, gains: { szorakozas: 24, energia: 1 }, anim: 'ul', stages: ALL, auto: 3, seatNear: true },
  { id: 'fozomusor', label: 'Főzőműsor nézése', verb: 'Főzőműsort néz', dur: 60, gains: { szorakozas: 14 }, anim: 'ul', stages: ALL, seatNear: true, skill: 'fozes', xp: 45 },
  { id: 'zenehallgatas', label: 'Zenehallgatás és tánc', verb: 'Táncol', dur: 35, gains: { szorakozas: 34, energia: -3 }, anim: 'tancol', stages: ALL, auto: 1 },
  { id: 'pihenes', label: 'Leülés', verb: 'Pihen', dur: 25, gains: { energia: 2, szorakozas: 4 }, anim: 'ul', base: 'sit', stages: ALL, auto: -14 },
  { id: 'olvasas', label: 'Olvasás', verb: 'Olvas', dur: 60, gains: { szorakozas: 17 }, anim: 'olvas', stages: S7, auto: 0, seatNear: true, skill: 'iras', xp: 80 },
  { id: 'tanulas', label: 'Szakkönyv tanulmányozása', verb: 'Tanul', dur: 60, gains: { szorakozas: -2 }, anim: 'olvas', stages: S7, seatNear: true, skill: 'logika', xp: 110 },
  { id: 'mese', label: 'Mesekönyv nézegetése', verb: 'Mesekönyvet nézeget', dur: 35, gains: { szorakozas: 26 }, anim: 'olvas', stages: KID, seatNear: true, auto: 1, skill: 'iras', xp: 30 },
  { id: 'jatek', label: 'Játék', verb: 'Játszik', dur: 45, gains: { szorakozas: 40, energia: -1 }, anim: 'jatszik', stages: KID, auto: 5, skill: 'logika', xp: 25 },
  { id: 'hintalo', label: 'Lovaglás', verb: 'Hintalovagol', dur: 30, gains: { szorakozas: 48 }, anim: 'jatszik', base: 'sit', stages: KID, auto: 4 },
  { id: 'sakk', label: 'Sakkozás', verb: 'Sakkozik', dur: 50, gains: { szorakozas: 16 }, anim: 'jatszik', base: 'sit', stages: S7, auto: -1, skill: 'logika', xp: 100 },
  { id: 'kartya', label: 'Kártyázás', verb: 'Kártyázik', dur: 30, gains: { szorakozas: 18 }, anim: 'jatszik', stages: S7, auto: -5, skill: 'logika', xp: 30, seatNear: true },
  { id: 'melegedes', label: 'Melegedés a tűznél', verb: 'A tűznél melegszik', dur: 30, gains: { szorakozas: 16, energia: 3 }, anim: 'all', stages: ALL, auto: -4, mood: { id: 'tuz', value: 6, hours: 4, reason: 'Kellemesen átmelegedett' } },
  // számítógép
  { id: 'jatek_gep', label: 'Számítógépes játék', verb: 'Számítógépen játszik', dur: 60, gains: { szorakozas: 32 }, anim: 'gepel', base: 'sit', stages: S7, auto: 1 },
  { id: 'programozas', label: 'Programozás tanulása', verb: 'Programozni tanul', dur: 60, gains: { szorakozas: 3 }, anim: 'gepel', base: 'sit', stages: S7, auto: -6, skill: 'programozas', xp: 110 },
  { id: 'szabaduszo', label: 'Szabadúszó megbízás', verb: 'Megbízáson dolgozik', dur: 120, gains: { szorakozas: -4 }, anim: 'gepel', base: 'sit', stages: TEEN, minSkill: 1, skill: 'programozas', xp: 90, income: { base: 60, perLevel: 48, what: 'Elkészült a programozói megbízás' } },
  { id: 'konyviras', label: 'Könyvírás', verb: 'Könyvet ír', dur: 120, gains: { szorakozas: 3 }, anim: 'gepel', base: 'sit', stages: TEEN, minSkill: 1, skill: 'iras', xp: 90, income: { base: 50, perLevel: 44, what: 'A kiadó kifizette a kéziratot' } },
  { id: 'hazifeladat', label: 'Házi feladat', verb: 'Házi feladatot ír', dur: 45, gains: { szorakozas: -4 }, anim: 'ir', base: 'sit', stages: ['kisiskolas', 'kamasz'], special: 'hazi', auto: 0, skill: 'logika', xp: 60 },
  // hobbik
  { id: 'festes', label: 'Festés', verb: 'Fest', dur: 100, gains: { szorakozas: 14, higienia: -2 }, cost: 8, anim: 'fest', stages: S7, auto: -3, skill: 'festes', xp: 100, income: { base: 30, perLevel: 42, what: 'Elkelt a festmény' }, special: 'festmeny' },
  { id: 'gitarozas', label: 'Gitározás', verb: 'Gitározik', dur: 50, gains: { szorakozas: 22 }, anim: 'gitar', stages: S7, auto: -2, skill: 'zene', xp: 100 },
  { id: 'fellepes', label: 'Online koncert adása', verb: 'Online koncertet ad', dur: 75, gains: { szorakozas: 10, tarsasag: 6 }, anim: 'gitar', stages: TEEN, minSkill: 2, skill: 'zene', xp: 80, income: { base: 40, perLevel: 36, what: 'A koncert nézői adakoztak' } },
  { id: 'zongorazas', label: 'Zongorázás', verb: 'Zongorázik', dur: 50, gains: { szorakozas: 22 }, anim: 'zongora', base: 'sit', stages: S7, auto: -2, skill: 'zene', xp: 110 },
  { id: 'dalszerzes', label: 'Dalszerzés', verb: 'Dalt szerez', dur: 100, gains: { szorakozas: 8 }, anim: 'zongora', base: 'sit', stages: TEEN, minSkill: 2, skill: 'zene', xp: 80, income: { base: 55, perLevel: 46, what: 'Eladta az új dalát' } },
  { id: 'futas', label: 'Futás', verb: 'Fut a futópadon', dur: 45, gains: { energia: -7, higienia: -18, szorakozas: 12 }, anim: 'fut', base: 'on', outfit: 'sport', stages: TEEN, auto: -5, skill: 'sport', xp: 120, mood: { id: 'edzett', value: 6, hours: 5, reason: 'Jót edzett' } },
  { id: 'sulyzozas', label: 'Súlyzózás', verb: 'Súlyzózik', dur: 40, gains: { energia: -7, higienia: -18, szorakozas: 10 }, anim: 'suly', outfit: 'sport', stages: TEEN, auto: -7, skill: 'sport', xp: 120, mood: { id: 'edzett', value: 6, hours: 5, reason: 'Jót edzett' } },
  { id: 'edzoora', label: 'Edzésvideó készítése', verb: 'Edzést tart', dur: 60, gains: { energia: -7, higienia: -16 }, anim: 'suly', outfit: 'sport', stages: TEEN, minSkill: 2, skill: 'sport', xp: 80, income: { base: 45, perLevel: 38, what: 'Az edzésvideó bevételt hozott' } },
  { id: 'torna', label: 'Torna', verb: 'Tornázik', dur: 35, gains: { szorakozas: 14, energia: 2 }, anim: 'torna', base: 'on', outfit: 'sport', stages: ALL, auto: -6, skill: 'sport', xp: 50, mood: { id: 'torna', value: 5, hours: 4, reason: 'Kinyújtózott' } },
  { id: 'uszas', label: 'Úszás', verb: 'Úszik', dur: 45, gains: { szorakozas: 32, energia: -5, higienia: 25 }, anim: 'uszik', base: 'on', outfit: 'furdo', stages: S7, auto: 0, skill: 'sport', xp: 90, mood: { id: 'uszas', value: 7, hours: 5, reason: 'Felfrissült a vízben' } },
  // kert
  { id: 'ultetes', label: 'Vetés', verb: 'Zöldséget ültet', dur: 20, gains: { szorakozas: 10, higienia: -12 }, cost: 6, anim: 'as', stages: S7, special: 'ultetes', auto: 0, skill: 'kerteszkedes', xp: 70 },
  { id: 'ontozes', label: 'Öntözés', verb: 'Öntöz', dur: 10, gains: { szorakozas: 12 }, anim: 'kertesz', stages: ALL, special: 'ontozes', auto: 4, skill: 'kerteszkedes', xp: 40 },
  { id: 'betakaritas', label: 'Betakarítás', verb: 'Betakarít', dur: 20, gains: { szorakozas: 14, higienia: -12 }, anim: 'as', stages: S7, special: 'betakaritas', auto: 8, skill: 'kerteszkedes', xp: 90 },
  { id: 'virag_gondozas', label: 'Gondozás', verb: 'A növényt gondozza', dur: 12, gains: { szorakozas: 20 }, anim: 'kertesz', stages: S7, auto: -7, skill: 'kerteszkedes', xp: 35 },
  // apróságok
  { id: 'atoltozes', label: 'Nézelődés a gardróbban', verb: 'Ruhákat próbál', dur: 12, gains: { szorakozas: 25 }, anim: 'hasznal', stages: ALL, auto: -8, mood: { id: 'csinos', value: 5, hours: 5, reason: 'Csinosnak érzi magát' } },
  { id: 'naplo', label: 'Naplóírás', verb: 'Naplót ír', dur: 25, gains: { szorakozas: 12 }, anim: 'olvas', stages: S7, auto: -8, skill: 'iras', xp: 45 },
  { id: 'nezegetes', label: 'Gyönyörködés', verb: 'Nézelődik', dur: 10, gains: { szorakozas: 26 }, anim: 'all', stages: ALL, auto: -8, mood: { id: 'szep', value: 4, hours: 4, reason: 'Szép dolgot látott' } },
  { id: 'telefon', label: 'Barát hívása', verb: 'Telefonál', dur: 25, gains: { tarsasag: 62 }, anim: 'telefon', stages: S7, auto: 0 },
  { id: 'kapcsolas', label: 'Fel- vagy lekapcsolás', verb: 'Kapcsolgat', dur: 1, anim: 'hasznal', stages: ALL, special: 'kapcsolas' },
  // hit
  { id: 'ima', label: 'Ima', verb: 'Imádkozik', dur: 15, gains: { szorakozas: 14, tarsasag: 14 }, anim: 'ima', stages: ALL, auto: -5, mood: { id: 'ima', value: 8, hours: 8, reason: 'Békét talált az imában' } },
  { id: 'terdeles', label: 'Ima térdelve', verb: 'Térdelve imádkozik', dur: 18, gains: { szorakozas: 14, tarsasag: 14 }, anim: 'terdel', base: 'on', stages: ALL, auto: -4, mood: { id: 'ima', value: 8, hours: 8, reason: 'Békét talált az imában' } },
  { id: 'keresztvetes', label: 'Keresztvetés', verb: 'Keresztet vet', dur: 4, gains: { szorakozas: 20 }, anim: 'keresztvet', stages: ALL, auto: -6, mood: { id: 'keresztvetes', value: 3, hours: 4, reason: 'Keresztet vetett' } },
  { id: 'gyertyagyujtas', label: 'Gyertyagyújtás', verb: 'Gyertyát gyújt', dur: 8, gains: { szorakozas: 16 }, cost: 1, anim: 'gyertya', stages: ALL, auto: -5, special: 'gyertya', mood: { id: 'gyertya', value: 6, hours: 8, reason: 'Gyertyát gyújtott valakiért' } },
  { id: 'ikoncsok', label: 'Az ikon megcsókolása', verb: 'Az ikon előtt tiszteleg', dur: 6, gains: { szorakozas: 16 }, anim: 'ikon', stages: ALL, auto: -5, mood: { id: 'ikon', value: 5, hours: 6, reason: 'Tisztelettel állt az ikon előtt' } },
  { id: 'biblia', label: 'Bibliaolvasás', verb: 'A Bibliát olvassa', dur: 35, gains: { szorakozas: 15, tarsasag: 5 }, anim: 'olvas', stages: S7, auto: -5, seatNear: true, skill: 'iras', xp: 50, mood: { id: 'biblia', value: 7, hours: 8, reason: 'Erőt merített a Bibliából' } },
  { id: 'mise', label: 'Szentmise, liturgia', verb: 'Istentiszteleten vesz részt', dur: 50, gains: { szorakozas: 14, tarsasag: 40 }, anim: 'ul', base: 'sit', stages: ALL, auto: -5, mood: { id: 'mise', value: 14, hours: 24, reason: 'Részt vett az istentiszteleten' } },
  { id: 'liturgia', label: 'Istentisztelet vezetése', verb: 'Az istentiszteletet vezeti', dur: 50, anim: 'pap', stages: GROWN, special: 'liturgia' },
  { id: 'adakozas', label: 'Adakozás (20 krajcár)', verb: 'Adakozik', dur: 4, cost: 20, anim: 'hasznal', stages: ALL, mood: { id: 'adakozas', value: 6, hours: 10, reason: 'Adakozott a rászorulóknak' } },
  // elmenés
  { id: 'munkaba', label: 'Munkába megy', verb: 'Munkába indul', dur: 0, anim: 'all', stages: TEEN, special: 'munkaba' },
  { id: 'iskolaba', label: 'Iskolába megy', verb: 'Iskolába indul', dur: 0, anim: 'all', stages: ALL, special: 'iskolaba' },
  { id: 'hazamegy', label: 'Hazamegy', verb: 'Hazaindul', dur: 0, anim: 'all', stages: ALL, special: 'hazamegy' },
  { id: 'odamegy', label: 'Odamegy', verb: 'Sétál', dur: 1, anim: 'all', stages: ALL },
  { id: 'varakozik', label: 'Vár', verb: 'Figyel valakire', dur: 14, anim: 'all', stages: ALL },
];
export const ACTION: Record<string, ActionDef> = Object.fromEntries(L.map(a => [a.id, a]));

/** Társas cselekvések: a beszélgetési témák (data/talk.ts) és a baba körüli teendők. */
export type SocialDef = Omit<TalkTopic, 'talks'> & { babyOnly?: boolean; talks?: string[] };
const Q: SocialDef[] = [
  ...TALK,
  { id: 'etetes', label: 'Etetés', verb: 'A babát eteti', dur: 15, group: 'Baba', anim: 'ringat', other: 'fekszik', friend: 5, social: 14, babyOnly: true },
  { id: 'pelenkazas', label: 'Pelenkázás', verb: 'Pelenkát cserél', dur: 10, group: 'Baba', anim: 'hasznal', other: 'fekszik', friend: 3, social: 10, babyOnly: true },
  { id: 'ringatas', label: 'Ringatás', verb: 'A babát ringatja', dur: 20, group: 'Baba', anim: 'ringat', other: 'fekszik', friend: 6, social: 20, babyOnly: true },
  { id: 'jatek_babaval', label: 'Játék a babával', verb: 'A babával játszik', dur: 15, group: 'Baba', anim: 'integet', other: 'fekszik', friend: 6, social: 22, fun: 12, babyOnly: true },
];
export const SOCIAL: Record<string, SocialDef> = Object.fromEntries(Q.map(a => [a.id, a]));
/** Amit többen is csinálhatnak együtt. */
export const TOGETHER = new Set(['tevezes', 'fozomusor', 'zenehallgatas', 'kartya', 'tarsas', 'tuzkore', 'piknik', 'uszas', 'torna', 'kave', 'melegedes', 'ima', 'biblia', 'mese', 'olvasas', 'jatek', 'pihenes', 'ontozes', 'virag_gondozas', 'nezegetes', 'gyertyagyujtas']);
