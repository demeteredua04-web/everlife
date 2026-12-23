export interface Slot { x: number; y: number; z: number; rot: number }
export interface ObjDef {
  id: string; name: string; cat: string; price: number; w: number; d: number; h: number;
  colors: string[]; parts: string[]; actions: string[];
  use: 'front' | 'around' | 'slot';
  slots?: Slot[]; lie?: Slot;
  layer?: 'normal' | 'floor' | 'wall' | 'ceiling';
  beauty: number; light?: { y: number; color: string; power: number };
  seat?: boolean; table?: boolean; outdoor?: boolean;
  /** Melyik alapbútor változata: ugyanazt tudja, csak más a formája. */
  like?: string;
}
const s = (x: number, y: number, z: number, rot = 0): Slot => ({ x, y, z, rot });
const WOOD = '#a9784f', DARK = '#6b4a35', WHITE = '#f3efe8', STEEL = '#c3c7ca', CREAM = '#e9dfcd', SAGE = '#8aa58c', BLUE = '#6d8fb0', TERRA = '#c9745a';
export const CATS = ['Hálószoba', 'Gyerekszoba', 'Konyha', 'Étkező', 'Fürdő', 'Nappali', 'Hobbi', 'Világítás', 'Dekoráció', 'Hit', 'Kert'];
export const OBJECTS: ObjDef[] = [
  // Hálószoba
  { id: 'franciaagy', name: 'Franciaágy', cat: 'Hálószoba', price: 850, w: 2, d: 2, h: 1.1, colors: [WOOD, SAGE, WHITE], parts: ['Keret', 'Takaró', 'Párna'], actions: ['alvas', 'szundi'], use: 'slot', slots: [s(-0.45, 0.56, 0), s(0.45, 0.56, 0)], beauty: 6 },
  { id: 'agy', name: 'Egyszemélyes ágy', cat: 'Hálószoba', price: 420, w: 1, d: 2, h: 1, colors: [WHITE, BLUE, WHITE], parts: ['Keret', 'Takaró', 'Párna'], actions: ['alvas', 'szundi'], use: 'slot', slots: [s(0, 0.53, 0)], beauty: 3 },
  { id: 'gardrob', name: 'Gardrób', cat: 'Hálószoba', price: 480, w: 1, d: 1, h: 2.05, colors: [WOOD, DARK], parts: ['Szekrény', 'Fogantyú'], actions: ['atoltozes'], use: 'front', beauty: 3 },
  { id: 'komod', name: 'Fiókos komód', cat: 'Hálószoba', price: 290, w: 1, d: 1, h: 0.9, colors: [CREAM, DARK], parts: ['Test', 'Fogantyú'], actions: ['atoltozes'], use: 'front', beauty: 3 },
  { id: 'ejjeli', name: 'Éjjeliszekrény lámpával', cat: 'Hálószoba', price: 140, w: 1, d: 1, h: 0.95, colors: [WOOD, '#f0d9a8'], parts: ['Szekrény', 'Lámpaernyő'], actions: ['naplo', 'kapcsolas'], use: 'around', beauty: 2, light: { y: 0.85, color: '#ffcf8f', power: 5 } },
  // Gyerekszoba
  { id: 'kisagy', name: 'Kiságy', cat: 'Gyerekszoba', price: 320, w: 1, d: 1, h: 1, colors: [WHITE, '#cfe0d2'], parts: ['Rács', 'Takaró'], actions: ['nezegetes'], use: 'around', slots: [s(0, 0.5, 0)], beauty: 3 },
  { id: 'jateklada', name: 'Játékláda', cat: 'Gyerekszoba', price: 130, w: 1, d: 1, h: 0.6, colors: [BLUE, '#e6c34a'], parts: ['Láda', 'Tető'], actions: ['jatek'], use: 'front', beauty: 2 },
  { id: 'hintalo', name: 'Hintaló', cat: 'Gyerekszoba', price: 180, w: 1, d: 1, h: 0.95, colors: [WOOD, TERRA], parts: ['Test', 'Nyereg'], actions: ['hintalo'], use: 'slot', slots: [s(0, 0.56, -0.05)], beauty: 3 },
  { id: 'epitokocka', name: 'Építőkocka-asztal', cat: 'Gyerekszoba', price: 110, w: 1, d: 1, h: 0.55, colors: [CREAM, TERRA], parts: ['Asztal', 'Kockák'], actions: ['jatek'], use: 'around', beauty: 2 },
  // Konyha
  { id: 'huto', name: 'Hűtőszekrény', cat: 'Konyha', price: 780, w: 1, d: 1, h: 1.9, colors: [STEEL], parts: ['Test'], actions: ['foetel', 'nasi'], use: 'front', beauty: 2 },
  { id: 'tuzhely', name: 'Tűzhely sütővel', cat: 'Konyha', price: 620, w: 1, d: 1, h: 0.95, colors: [WHITE], parts: ['Test'], actions: ['fozes', 'sutes_elad'], use: 'front', beauty: 2 },
  { id: 'pult', name: 'Konyhapult', cat: 'Konyha', price: 190, w: 1, d: 1, h: 0.92, colors: [SAGE, '#d8cdbb'], parts: ['Szekrény', 'Munkalap'], actions: ['szendvics'], use: 'front', beauty: 2 },
  { id: 'mosogato', name: 'Mosogató', cat: 'Konyha', price: 320, w: 1, d: 1, h: 1.15, colors: [SAGE, '#d8cdbb'], parts: ['Szekrény', 'Munkalap'], actions: ['mosogatas', 'vizivas', 'kezmosas'], use: 'front', beauty: 2 },
  { id: 'mikro', name: 'Mikró a pulton', cat: 'Konyha', price: 300, w: 1, d: 1, h: 1.25, colors: [SAGE, '#d8cdbb', '#4a4a4c'], parts: ['Szekrény', 'Munkalap', 'Mikró'], actions: ['melegites'], use: 'front', beauty: 1 },
  { id: 'kavefozo', name: 'Kávésarok', cat: 'Konyha', price: 340, w: 1, d: 1, h: 1.25, colors: [SAGE, '#d8cdbb', TERRA], parts: ['Szekrény', 'Munkalap', 'Kávéfőző'], actions: ['kave'], use: 'front', beauty: 2 },
  // Étkező
  { id: 'asztal', name: 'Étkezőasztal', cat: 'Étkező', price: 260, w: 2, d: 1, h: 0.78, colors: [WOOD], parts: ['Asztal'], actions: ['kartya'], use: 'around', beauty: 3, table: true },
  { id: 'nagyasztal', name: 'Nagy étkezőasztal', cat: 'Étkező', price: 440, w: 3, d: 1, h: 0.78, colors: [DARK], parts: ['Asztal'], actions: ['kartya'], use: 'around', beauty: 5, table: true },
  { id: 'szek', name: 'Szék', cat: 'Étkező', price: 60, w: 1, d: 1, h: 0.95, colors: [WOOD, CREAM], parts: ['Váz', 'Ülés'], actions: ['pihenes'], use: 'slot', slots: [s(0, 0.47, 0.02)], beauty: 1, seat: true },
  // Fürdő
  { id: 'wc', name: 'WC', cat: 'Fürdő', price: 260, w: 1, d: 1, h: 0.85, colors: [WHITE, WHITE], parts: ['Test', 'Fedél'], actions: ['wc'], use: 'slot', slots: [s(0, 0.44, -0.02)], beauty: 0 },
  { id: 'zuhany', name: 'Zuhanykabin', cat: 'Fürdő', price: 540, w: 1, d: 1, h: 2.1, colors: [WHITE, STEEL], parts: ['Tálca', 'Szerelvény'], actions: ['zuhanyzas'], use: 'slot', slots: [s(0, 0.1, 0)], beauty: 2 },
  { id: 'kad', name: 'Fürdőkád', cat: 'Fürdő', price: 620, w: 1, d: 2, h: 0.6, colors: [WHITE, '#c9a765'], parts: ['Kád', 'Csap'], actions: ['furdes'], use: 'slot', slots: [s(0, 0.2, -0.42)], beauty: 5 },
  { id: 'mosdo', name: 'Mosdókagyló', cat: 'Fürdő', price: 220, w: 1, d: 1, h: 0.95, colors: [WOOD, WHITE], parts: ['Szekrény', 'Medence'], actions: ['fogmosas', 'kezmosas'], use: 'front', beauty: 2 },
  { id: 'tukor', name: 'Falitükör', cat: 'Fürdő', price: 120, w: 1, d: 1, h: 1.9, colors: [WOOD], parts: ['Keret'], actions: ['tukor'], use: 'around', layer: 'wall', beauty: 4 },
  // Nappali
  { id: 'kanape', name: 'Kanapé', cat: 'Nappali', price: 640, w: 2, d: 1, h: 0.85, colors: [SAGE, WOOD, CREAM], parts: ['Kárpit', 'Láb', 'Párna'], actions: ['pihenes', 'szundi'], use: 'slot', slots: [s(-0.45, 0.45, 0.08), s(0.45, 0.45, 0.08)], lie: s(0, 0.5, 0.05, 1), beauty: 5, seat: true },
  { id: 'fotel', name: 'Fotel', cat: 'Nappali', price: 340, w: 1, d: 1, h: 0.9, colors: [TERRA, WOOD], parts: ['Kárpit', 'Láb'], actions: ['pihenes'], use: 'slot', slots: [s(0, 0.45, 0.06)], beauty: 4, seat: true },
  { id: 'dohanyzo', name: 'Dohányzóasztal', cat: 'Nappali', price: 150, w: 1, d: 1, h: 0.42, colors: [WOOD], parts: ['Asztal'], actions: ['kartya'], use: 'around', beauty: 2, table: true },
  { id: 'tv', name: 'Televízió szekrényen', cat: 'Nappali', price: 750, w: 2, d: 1, h: 1.3, colors: [WOOD], parts: ['Szekrény'], actions: ['tevezes', 'fozomusor'], use: 'front', beauty: 4 },
  { id: 'konyvespolc', name: 'Könyvespolc', cat: 'Nappali', price: 390, w: 1, d: 1, h: 2, colors: [WOOD], parts: ['Polc'], actions: ['olvasas', 'mese', 'tanulas'], use: 'front', beauty: 5 },
  { id: 'kandallo', name: 'Kandalló', cat: 'Nappali', price: 980, w: 2, d: 1, h: 1.3, colors: ['#b9aa98', DARK], parts: ['Kő', 'Párkány'], actions: ['melegedes', 'kapcsolas'], use: 'front', beauty: 9, light: { y: 0.5, color: '#ff9a4a', power: 6 } },
  { id: 'hifi', name: 'Lemezjátszó', cat: 'Nappali', price: 310, w: 1, d: 1, h: 0.95, colors: [DARK, CREAM], parts: ['Szekrény', 'Hangszóró'], actions: ['zenehallgatas'], use: 'front', beauty: 3 },
  { id: 'telefon', name: 'Telefonasztalka', cat: 'Nappali', price: 90, w: 1, d: 1, h: 0.95, colors: [WOOD, TERRA], parts: ['Asztal', 'Telefon'], actions: ['telefon'], use: 'around', beauty: 2 },
  // Hobbi
  { id: 'szamitogep', name: 'Számítógépes asztal', cat: 'Hobbi', price: 900, w: 1, d: 2, h: 1.25, colors: [WOOD, '#3c4148'], parts: ['Asztal', 'Szék'], actions: ['jatek_gep', 'programozas', 'szabaduszo', 'konyviras', 'hazifeladat'], use: 'slot', slots: [s(0, 0.48, 0.28, 2)], beauty: 3 },
  { id: 'festoallvany', name: 'Festőállvány', cat: 'Hobbi', price: 260, w: 1, d: 1, h: 1.75, colors: [WOOD], parts: ['Állvány'], actions: ['festes'], use: 'front', beauty: 4 },
  { id: 'gitar', name: 'Gitár állvánnyal', cat: 'Hobbi', price: 280, w: 1, d: 1, h: 1.1, colors: ['#c07a3e'], parts: ['Gitár'], actions: ['gitarozas', 'fellepes'], use: 'around', beauty: 4 },
  { id: 'zongora', name: 'Pianínó', cat: 'Hobbi', price: 1600, w: 2, d: 2, h: 1.25, colors: ['#3a2a24', TERRA], parts: ['Hangszer', 'Pad'], actions: ['zongorazas', 'dalszerzes'], use: 'slot', slots: [s(0, 0.5, 0.35, 2)], beauty: 9 },
  { id: 'futopad', name: 'Futópad', cat: 'Hobbi', price: 720, w: 1, d: 2, h: 1.35, colors: ['#3b3f45', TERRA], parts: ['Váz', 'Csík'], actions: ['futas'], use: 'slot', slots: [s(0, 0.2, 0.2, 2)], beauty: 0 },
  { id: 'sulyzo', name: 'Súlyzóállvány', cat: 'Hobbi', price: 340, w: 1, d: 1, h: 0.9, colors: ['#3b3f45', TERRA], parts: ['Állvány', 'Súlyok'], actions: ['sulyzozas', 'edzoora'], use: 'front', beauty: 0 },
  { id: 'sakkasztal', name: 'Sakkasztal', cat: 'Hobbi', price: 240, w: 1, d: 2, h: 0.85, colors: [DARK, CREAM], parts: ['Asztal', 'Ülés'], actions: ['sakk', 'hazifeladat'], use: 'slot', slots: [s(0, 0.46, 0.5, 2)], beauty: 4 },
  // Világítás
  { id: 'allolampa', name: 'Állólámpa', cat: 'Világítás', price: 110, w: 1, d: 1, h: 1.7, colors: [DARK, '#f0d9a8'], parts: ['Állvány', 'Ernyő'], actions: ['kapcsolas'], use: 'around', beauty: 3, light: { y: 1.5, color: '#ffd59a', power: 9 } },
  { id: 'mennyezeti', name: 'Mennyezeti lámpa', cat: 'Világítás', price: 90, w: 1, d: 1, h: 2.6, colors: [DARK, '#f7ecd6'], parts: ['Foglalat', 'Búra'], actions: ['kapcsolas'], use: 'around', layer: 'ceiling', beauty: 3, light: { y: 2.1, color: '#ffe0b0', power: 13 } },
  { id: 'falikar', name: 'Falikar', cat: 'Világítás', price: 80, w: 1, d: 1, h: 1.9, colors: ['#b08d57', '#f7ecd6'], parts: ['Kar', 'Búra'], actions: ['kapcsolas'], use: 'around', layer: 'wall', beauty: 3, light: { y: 1.8, color: '#ffd59a', power: 6 } },
  { id: 'kertilampa', name: 'Kerti lámpa', cat: 'Világítás', price: 120, w: 1, d: 1, h: 2.1, colors: ['#39413d', '#f7ecd6'], parts: ['Oszlop', 'Búra'], actions: ['kapcsolas'], use: 'around', beauty: 3, light: { y: 1.9, color: '#ffd08a', power: 10 }, outdoor: true },
  // Dekoráció
  { id: 'szonyeg', name: 'Szőnyeg', cat: 'Dekoráció', price: 160, w: 3, d: 2, h: 0.02, colors: ['#b8705a', CREAM], parts: ['Alap', 'Minta'], actions: ['torna'], use: 'slot', slots: [s(0, 0.02, 0)], layer: 'floor', beauty: 5 },
  { id: 'kerekszonyeg', name: 'Kerek szőnyeg', cat: 'Dekoráció', price: 120, w: 2, d: 2, h: 0.02, colors: ['#7f9bb3', CREAM], parts: ['Alap', 'Minta'], actions: ['torna'], use: 'slot', slots: [s(0, 0.02, 0)], layer: 'floor', beauty: 4 },
  { id: 'falikep', name: 'Falikép', cat: 'Dekoráció', price: 140, w: 1, d: 1, h: 1.9, colors: [DARK, '#7ea2a8'], parts: ['Keret', 'Kép'], actions: ['nezegetes'], use: 'around', layer: 'wall', beauty: 6 },
  { id: 'szobanoveny', name: 'Szobanövény', cat: 'Dekoráció', price: 60, w: 1, d: 1, h: 1, colors: [TERRA, '#5c8a50'], parts: ['Cserép', 'Levél'], actions: ['virag_gondozas'], use: 'around', beauty: 4 },
  { id: 'palma', name: 'Nagy szobapálma', cat: 'Dekoráció', price: 130, w: 1, d: 1, h: 1.9, colors: [CREAM, '#4f8248'], parts: ['Cserép', 'Levél'], actions: ['virag_gondozas'], use: 'around', beauty: 6 },
  // Kert
  { id: 'agyas', name: 'Zöldséges ágyás', cat: 'Kert', price: 120, w: 2, d: 1, h: 0.5, colors: [WOOD], parts: ['Deszka'], actions: ['ultetes', 'ontozes', 'betakaritas'], use: 'around', beauty: 3, outdoor: true },
  { id: 'fa', name: 'Lombos fa', cat: 'Kert', price: 180, w: 1, d: 1, h: 4.2, colors: ['#6f5139', '#5f8f45'], parts: ['Törzs', 'Lomb'], actions: ['nezegetes'], use: 'around', beauty: 6, outdoor: true },
  { id: 'fenyo', name: 'Fenyőfa', cat: 'Kert', price: 170, w: 1, d: 1, h: 4, colors: ['#5d4433', '#3f6b4a'], parts: ['Törzs', 'Lomb'], actions: ['nezegetes'], use: 'around', beauty: 5, outdoor: true },
  { id: 'bokor', name: 'Bokor', cat: 'Kert', price: 40, w: 1, d: 1, h: 0.9, colors: ['#54843f'], parts: ['Lomb'], actions: ['virag_gondozas'], use: 'around', beauty: 2, outdoor: true },
  { id: 'viragagyas', name: 'Virágágyás', cat: 'Kert', price: 70, w: 1, d: 1, h: 0.5, colors: ['#d9688a', '#e9c04f'], parts: ['Virág', 'Másik virág'], actions: ['virag_gondozas', 'nezegetes'], use: 'around', beauty: 6, outdoor: true },
  { id: 'kertipad', name: 'Kerti pad', cat: 'Kert', price: 150, w: 2, d: 1, h: 0.85, colors: [WOOD, '#39413d'], parts: ['Deszka', 'Láb'], actions: ['pihenes'], use: 'slot', slots: [s(-0.45, 0.46, 0.05), s(0.45, 0.46, 0.05)], beauty: 4, seat: true, outdoor: true },
  { id: 'grill', name: 'Kerti grill', cat: 'Kert', price: 280, w: 1, d: 1, h: 1.05, colors: ['#a5382e', '#2f3234'], parts: ['Fedél', 'Váz'], actions: ['grillezes'], use: 'front', beauty: 2, outdoor: true },
  { id: 'medence', name: 'Medence', cat: 'Kert', price: 4200, w: 3, d: 4, h: 0.5, colors: ['#e8e2d6', '#4fa9c4'], parts: ['Perem', 'Víz'], actions: ['uszas'], use: 'slot', slots: [s(-0.7, 0.36, 0), s(0.7, 0.36, 0)], beauty: 14, outdoor: true },
];
/** Változat egy meglévő bútorra: minden tulajdonságát örökli, a felsoroltak kivételével. */
const v = (like: string, id: string, name: string, price: number, beauty: number, colors: string[], parts: string[], o: Partial<ObjDef> = {}): ObjDef => ({ ...OBJECTS.find(x => x.id === like)!, slots: OBJECTS.find(x => x.id === like)!.slots?.map(q => ({ ...q })), id, name, price, beauty, colors, parts, like, ...o });
const LEAF = '#5c8a50', GOLD = '#b08d57';
const EXTRA: ObjDef[] = [
  v('franciaagy', 'karpitosagy', 'Kárpitos franciaágy', 1250, 8, [BLUE, CREAM, WHITE], ['Kárpit', 'Takaró', 'Párna'], { h: 1.2, slots: [s(-0.42, 0.58, 0), s(0.42, 0.58, 0)] }),
  v('franciaagy', 'baldachinosagy', 'Baldachinos ágy', 1900, 11, [DARK, '#7a2f3d', WHITE, CREAM], ['Keret', 'Takaró', 'Párna', 'Függöny'], { h: 2.15, slots: [s(-0.42, 0.57, 0), s(0.42, 0.57, 0)] }),
  v('agy', 'vasagy', 'Kovácsoltvas ágy', 480, 4, ['#26262a', TERRA, WHITE], ['Keret', 'Takaró', 'Párna']),
  v('gardrob', 'tolosgardrob', 'Tükrös tolóajtós gardrób', 980, 6, [CREAM, STEEL], ['Szekrény', 'Sín'], { w: 2, h: 2.15 }),
  v('gardrob', 'ruhafogas', 'Állványos ruhatartó', 160, 2, ['#26262a', WOOD], ['Állvány', 'Polc'], { h: 1.7, use: 'around' }),
  v('tukor', 'fesulkodo', 'Fésülködőasztal', 420, 6, [WHITE, '#dd8fa8'], ['Asztal', 'Ülőke'], { cat: 'Hálószoba', h: 1.45, layer: 'normal', use: 'front', actions: ['tukor'] }),
  v('agy', 'autosagy', 'Autós ágy', 620, 6, ['#a5382e', BLUE], ['Autó', 'Takaró'], { cat: 'Gyerekszoba', h: 0.8, slots: [s(0, 0.55, -0.05)] }),
  v('agy', 'hercegnosagy', 'Hercegnős ágy', 680, 7, [WHITE, '#dd8fa8'], ['Keret', 'Takaró, fátyol'], { cat: 'Gyerekszoba', h: 2.05 }),
  v('jateklada', 'babahaz', 'Babaház', 240, 4, ['#e9c8cf', '#a5382e'], ['Fal', 'Tető'], { h: 1.1 }),
  v('jateklada', 'plussmaci', 'Óriás plüssmaci', 120, 4, ['#a9784f', '#a5382e'], ['Bunda', 'Masni'], { h: 0.9, use: 'around', actions: ['jatek', 'nezegetes'] }),
  v('huto', 'retrohuto', 'Retró hűtő', 940, 5, ['#a9c0cf'], ['Test'], { h: 1.75 }),
  v('huto', 'ketajtoshuto', 'Kétajtós hűtő', 1450, 4, [STEEL], ['Test'], { h: 1.95 }),
  v('tuzhely', 'retrotuzhely', 'Retró tűzhely', 880, 5, ['#c9745a'], ['Test'], { h: 1.15 }),
  v('pult', 'fiokospult', 'Fiókos konyhapult', 230, 3, [SAGE, '#d8cdbb'], ['Szekrény', 'Munkalap']),
  v('pult', 'felsoszekreny', 'Fali konyhaszekrény', 180, 3, [SAGE, '#b9b2a4'], ['Szekrény', 'Fogantyú'], { h: 2.1, layer: 'wall', use: 'around', actions: ['nezegetes'] }),
  v('pult', 'konyhasziget', 'Konyhasziget', 560, 6, ['#44597a', '#e8e2d6'], ['Szekrény', 'Munkalap'], { w: 2, use: 'around' }),
  v('asztal', 'kerekasztal', 'Kerek asztalka', 190, 3, [WOOD, BLUE], ['Asztal', 'Váza'], { w: 1 }),
  v('asztal', 'uvegasztal', 'Üveg étkezőasztal', 520, 6, ['#3b3f45', CREAM], ['Váz', 'Futó']),
  v('szek', 'karpitosszek', 'Kárpitos szék', 130, 3, [SAGE, DARK], ['Kárpit', 'Láb'], { h: 1.05 }),
  v('szek', 'modernszek', 'Modern szék', 95, 2, [WHITE, WOOD], ['Ülés', 'Láb'], { h: 0.85 }),
  v('szek', 'barszek', 'Bárszék', 110, 2, ['#a5382e', STEEL], ['Ülés', 'Láb'], { slots: [s(0, 0.66, 0.02)] }),
  v('komod', 'talalo', 'Tálalószekrény', 460, 6, [WOOD, GOLD], ['Szekrény', 'Fogantyú'], { cat: 'Étkező', w: 2, h: 1.2, actions: ['nezegetes'] }),
  v('kad', 'sarokkad', 'Beépített kád', 980, 7, [WHITE, STEEL], ['Kád', 'Csap'], { h: 0.85, slots: [s(0, 0.24, -0.42)] }),
  v('mosdo', 'labazatosmosdo', 'Oszlopos mosdó', 260, 3, [WHITE, GOLD], ['Mosdó', 'Csap'], { h: 1.05 }),
  v('tukor', 'kerektukor', 'Kerek falitükör', 130, 4, [GOLD], ['Keret']),
  v('tukor', 'allotukor', 'Állótükör', 210, 5, [WOOD], ['Keret'], { cat: 'Hálószoba', layer: 'normal', use: 'front', h: 1.8 }),
  v('kanape', 'sarokkanape', 'Sarokkanapé', 1480, 9, ['#9aa3aa', DARK, '#e6c34a'], ['Kárpit', 'Láb', 'Párna'], { w: 3, d: 2, slots: [s(-0.85, 0.46, -0.4), s(0, 0.46, -0.4), s(0.88, 0.46, -0.4)], lie: s(-0.3, 0.5, -0.42, 1) }),
  v('kanape', 'modernkanape', 'Modern kanapé', 890, 7, [CREAM, '#3b3f45', TERRA], ['Kárpit', 'Váz', 'Párna'], { h: 0.8 }),
  v('kanape', 'borkanape', 'Bőrkanapé', 1150, 8, ['#6b3f2a', DARK], ['Bőr', 'Láb']),
  v('fotel', 'fulesfotel', 'Füles fotel', 460, 6, ['#5d8a72', DARK], ['Kárpit', 'Láb'], { h: 1.2 }),
  v('fotel', 'hintaszek', 'Hintaszék', 280, 5, [WOOD, CREAM], ['Fa', 'Párna'], { h: 1.25, slots: [s(0, 0.5, 0.06)] }),
  v('fotel', 'babzsak', 'Babzsák fotel', 110, 3, ['#e09a4a'], ['Huzat'], { h: 0.8, slots: [s(0, 0.4, 0.08)] }),
  v('fotel', 'puff', 'Puff', 90, 2, ['#b58ac0', WOOD], ['Kárpit', 'Láb'], { h: 0.46, slots: [s(0, 0.45, 0.02)] }),
  v('dohanyzo', 'uvegdohanyzo', 'Üveg dohányzóasztal', 240, 4, ['#3b3f45', WOOD], ['Váz', 'Polc']),
  v('tv', 'falitv', 'Fali tévé lebegő polccal', 1400, 7, ['#1b1d20', DARK], ['Tévé', 'Polc'], { h: 1.9 }),
  v('konyvespolc', 'letrapolc', 'Létrapolc', 320, 5, [WOOD, '#26262a'], ['Polc', 'Váz']),
  v('konyvespolc', 'vitrin', 'Vitrines szekrény', 620, 7, [CREAM, GOLD], ['Szekrény', 'Fogantyú'], { h: 2, actions: ['nezegetes'] }),
  v('kandallo', 'modernkandallo', 'Modern kandalló', 1700, 10, ['#5b626b', STEEL], ['Fal', 'Keret'], { h: 1.6, light: { y: 0.75, color: '#ff9a4a', power: 6 } }),
  v('szamitogep', 'gamerasztal', 'Játékos gépasztal', 1500, 4, ['#24272b', '#b58ac0'], ['Asztal', 'Fény, csík'], { slots: [s(0, 0.5, 0.28, 2)] }),
  v('szamitogep', 'irokasztal', 'Klasszikus íróasztal', 1050, 6, ['#7a4f35', '#5d8a72'], ['Asztal', 'Szék']),
  v('allolampa', 'ivlampa', 'Íves állólámpa', 260, 5, ['#26262a', '#f7ecd6'], ['Állvány', 'Búra'], { h: 1.9, light: { y: 1.55, color: '#ffd59a', power: 9 } }),
  v('allolampa', 'haromlabulampa', 'Háromlábú lámpa', 190, 5, [WOOD, '#f0e4cc'], ['Láb', 'Ernyő'], { light: { y: 1.4, color: '#ffd59a', power: 9 } }),
  v('allolampa', 'asztalilampa', 'Lámpás asztalka', 150, 4, [BLUE, '#f0e4cc', WOOD], ['Lámpatest', 'Ernyő', 'Asztal'], { h: 1.2, light: { y: 1.05, color: '#ffcf8f', power: 7 } }),
  v('mennyezeti', 'csillar', 'Gyertyás csillár', 480, 8, [GOLD, '#fff3d6'], ['Váz', 'Fény']),
  v('mennyezeti', 'papirlampa', 'Papírlámpás', 70, 3, ['#26262a', '#f7f0e0'], ['Zsinór', 'Gömb']),
  v('szonyeg', 'csikosszonyeg', 'Csíkos szőnyeg', 140, 4, [BLUE, CREAM, '#e6c34a'], ['Első szín', 'Második szín', 'Harmadik szín']),
  v('szonyeg', 'persaszonyeg', 'Mintás perzsaszőnyeg', 420, 9, ['#7a2f3d', '#d8cbb5', '#44597a'], ['Alap', 'Minta', 'Díszítés']),
  v('kerekszonyeg', 'bolyhosszonyeg', 'Bolyhos szőnyeg', 220, 6, [CREAM], ['Szőr']),
  v('falikep', 'kepharmas', 'Három kis kép', 160, 6, [DARK, TERRA], ['Keret', 'Kép']),
  v('falikep', 'absztraktkep', 'Modern festmény', 320, 8, [WHITE, TERRA, '#44597a'], ['Keret', 'Nagy forma', 'Kis forma'], { h: 2.1 }),
  v('falikep', 'faliora', 'Falióra', 60, 3, [WOOD, WHITE], ['Keret', 'Számlap']),
  v('falikep', 'fuggony', 'Függöny', 90, 5, [TERRA, GOLD], ['Anyag', 'Karnis'], { h: 2.35 }),
  v('szobanoveny', 'kaktusz', 'Kaktusz', 50, 4, [TERRA, '#5d8a5a'], ['Cserép', 'Kaktusz'], { h: 1.1 }),
  v('falikep', 'akvarium', 'Akvárium', 520, 9, [DARK, TERRA], ['Szekrény', 'Halak'], { layer: 'normal', use: 'front', h: 1.15 }),
  v('kertipad', 'hintaagy', 'Kerti hintaágy', 480, 7, [SAGE, '#39413d'], ['Huzat', 'Váz'], { h: 1.85, slots: [s(-0.4, 0.49, 0.06), s(0.4, 0.49, 0.06)] }),
  v('kertipad', 'kertiszek', 'Kerti szék', 90, 2, [CREAM, '#39413d'], ['Párna', 'Váz'], { w: 1, h: 0.95, slots: [s(0, 0.48, 0.03)] }),
  v('agy', 'napozoagy', 'Napozóágy', 220, 4, [WOOD, '#2f6f7e'], ['Fa', 'Matrac'], { cat: 'Kert', h: 0.8, actions: ['szundi'], outdoor: true, slots: [s(0, 0.46, 0)] }),
  v('asztal', 'napernyosasztal', 'Napernyős asztal', 260, 5, [WOOD, TERRA], ['Asztal', 'Napernyő'], { cat: 'Kert', w: 1, h: 2.35, outdoor: true }),
  v('fa', 'szokokut', 'Szökőkút', 1300, 14, ['#c9c2b4', '#4fa9c4'], ['Kő', 'Víz'], { w: 2, d: 2, h: 1.4 }),
  v('bokor', 'sovenyes', 'Nyírt sövény', 55, 3, ['#4d7a3f'], ['Lomb'], { h: 1 }),
  v('bokor', 'rozsabokor', 'Rózsabokor', 80, 6, ['#c2384a', LEAF], ['Virág', 'Lomb'], { h: 0.9, actions: ['virag_gondozas', 'nezegetes'] }),
];
/** Keresztény tárgyak: otthonra és a templomokba. */
const IK = ['ima', 'keresztvetes', 'ikoncsok'], GILT = '#c79a3e';
const holy = (id: string, name: string, price: number, beauty: number, colors: string[], parts: string[], actions: string[], o: Partial<ObjDef> = {}): ObjDef => ({ id, name, cat: 'Hit', price, w: 1, d: 1, h: 1.9, colors, parts, actions, use: 'front', beauty, ...o });
OBJECTS.push(
  ...([['krisztus', 'Krisztus-ikon'], ['szuzanya', 'Szűzanya a Gyermekkel'], ['miklos', 'Szent Miklós-ikon'], ['istvan', 'Szent István-ikon'], ['erzsebet', 'Szent Erzsébet-ikon'], ['mihaly', 'Szent Mihály-ikon']] as [string, string][]).map(([i, n]) => holy('ikon_' + i, n, 180, 8, [DARK], ['Keret'], IK, { use: 'around', layer: 'wall' })),
  holy('falikereszt', 'Falikereszt', 60, 5, [WOOD], ['Fa'], ['ima', 'keresztvetes'], { use: 'around', layer: 'wall' }),
  holy('feszulet', 'Feszület', 140, 7, [DARK, '#e0bd98'], ['Kereszt', 'Alak'], ['ima', 'keresztvetes'], { use: 'around', layer: 'wall' }),
  holy('ortkereszt', 'Ortodox kereszt', 120, 7, [GILT], ['Kereszt'], ['ima', 'keresztvetes'], { use: 'around', layer: 'wall' }),
  holy('ikonsarok', 'Imasarok ikonokkal', 520, 12, [WOOD, '#a5382e'], ['Asztal', 'Szegély'], ['ima', 'gyertyagyujtas', 'keresztvetes', 'ikoncsok'], { h: 1.4, light: { y: 1.1, color: '#ffb46a', power: 3 } }),
  holy('imazsamoly', 'Imazsámoly', 160, 4, [WOOD, '#7a2f3d'], ['Fa', 'Párna'], ['terdeles'], { h: 0.95, use: 'slot', slots: [s(0, 0.3, 0.14, 2)] }),
  holy('bibliaallvany', 'Biblia állványon', 190, 6, [WOOD, '#f3efe8'], ['Állvány', 'Terítő'], ['biblia', 'ima'], { h: 1.25 }),
  holy('mariaszobor', 'Szűz Mária-szobor', 420, 10, ['#6d8fb0', WHITE], ['Palást', 'Ruha'], ['ima', 'keresztvetes'], { h: 1.75 }),
  holy('allokereszt', 'Álló feszület', 380, 9, [DARK, '#e0bd98'], ['Kereszt', 'Alak'], ['ima', 'keresztvetes'], { h: 2.25 }),
  holy('gyertyatarto', 'Gyertyatartó', 240, 7, [GILT], ['Fém'], ['gyertyagyujtas', 'ima'], { h: 1.5, use: 'around', light: { y: 1.3, color: '#ffb46a', power: 5 } }),
  holy('templompad', 'Templomi pad', 260, 3, [DARK, '#7a2f3d'], ['Fa', 'Párna'], ['mise', 'pihenes', 'ima'], { w: 3, h: 1.05, use: 'slot', slots: [s(-0.95, 0.5, 0.04), s(0, 0.5, 0.04), s(0.95, 0.5, 0.04)], seat: true }),
  holy('analogion', 'Ikonállvány', 260, 7, [DARK, '#7a2f3d'], ['Fa', 'Kendő'], IK, { h: 1.3 }),
  holy('szoszek', 'Felolvasóállvány', 220, 4, [DARK], ['Fa'], ['biblia'], { h: 1.3 }),
  holy('oltar', 'Oltár', 900, 12, ['#d9d2c4', '#a5382e'], ['Kő', 'Szegély'], ['ima', 'keresztvetes'], { w: 3, h: 1.4, use: 'around' }),
  holy('fooltar', 'Főoltár oszlopokkal', 2400, 24, ['#cfc4b0'], ['Kő'], ['ima', 'keresztvetes'], { w: 3, h: 4 }),
  holy('ikonosztaz', 'Ikonosztáz', 3600, 34, [DARK, '#a5382e'], ['Fa', 'Függöny'], IK, { w: 7, h: 4 }),
  holy('keresztkut', 'Keresztelőmedence', 480, 7, ['#d9d2c4'], ['Kő'], ['keresztvetes'], { h: 0.95, use: 'around' }),
  holy('persely', 'Persely', 60, 2, [WOOD], ['Fa'], ['adakozas'], { h: 1 }),
  holy('templomcsillar', 'Templomi csillár', 760, 12, [GILT], ['Váz'], ['kapcsolas'], { layer: 'ceiling', use: 'around', light: { y: 2.7, color: '#ffd9a0', power: 12 } }),
  holy('templomtorony', 'Templomtorony', 6000, 30, ['#efe2c8', '#a5432f'], ['Fal', 'Tető'], ['nezegetes'], { w: 3, d: 3, h: 13, use: 'around', outdoor: true }),
  holy('hagymakupolas', 'Hagymakupolás torony', 6500, 32, ['#f1ece0', '#c79a3e'], ['Fal', 'Kupola'], ['nezegetes'], { w: 3, d: 3, h: 11, use: 'around', outdoor: true }),
);
OBJECTS.push(...EXTRA); { const at = (o: ObjDef) => OBJECTS.findIndex(x => x.id === (o.like ?? o.id)), ix = new Map(OBJECTS.map(o => [o.id, at(o) + (o.like ? 0.5 : 0)])); OBJECTS.sort((a, b) => ix.get(a.id)! - ix.get(b.id)!); }
export const OBJ: Record<string, ObjDef> = Object.fromEntries(OBJECTS.map(o => [o.id, o]));
/** Az alapbútor neve, amelynek ez a változata. */
export const kindOf = (id: string) => OBJ[id]?.like ?? id;
/** Bútorokhoz ajánlott színek: fák, fémek, majd élénkebb színek. */
export const FURNITURE_COLORS = ['#f3efe8', '#e9dfcd', '#d8b98f', '#c19a6b', '#a9784f', '#7a4f35', '#4b3a30', '#26262a', '#5b626b', '#9aa3aa', '#c3c7ca', '#b08d57', '#44597a', '#6d8fb0', '#a9c0cf', '#2f6f7e', '#5d8a72', '#8aa58c', '#c3cf8f', '#e6c34a', '#e09a4a', '#c9745a', '#a5382e', '#7a2f3d', '#dd8fa8', '#b58ac0', '#6a4a78'];
