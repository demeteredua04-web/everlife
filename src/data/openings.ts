/** Ajtó- és ablakfajták; mindnek állítható a színe. */
export interface Opening { id: string; name: string; color: string; color2: string; parts: [string, string]; /** nyílás: szélső hézag, alja, teteje, íve */ g: number; y0: number; y1: number; rise: number; round?: boolean }
const d = (id: string, name: string, color: string, color2 = '#f4eee2', o: Partial<Opening> = {}): Opening => ({ id, name, color, color2, parts: ['Ajtólap', 'Keret'], g: 0.06, y0: 0, y1: 2.08, rise: 0, ...o });
const w = (id: string, name: string, o: Partial<Opening> = {}): Opening => ({ id, name, color: '#faf6ee', color2: '#6f8f7a', parts: ['Keret', 'Zsalu'], g: 0.08, y0: 0.85, y1: 2.12, rise: 0, ...o });
export const DOORS: Opening[] = [
  d('fa', 'Beltéri', '#c79f74'), d('bejarati', 'Bejárati', '#7d4a33'), d('uveges', 'Üveges', '#e9e2d4'), d('kazettas', 'Kazettás', '#f3efe8'), d('sima', 'Modern, sima', '#4b3a30', '#26262a'),
  d('ketszarnyu', 'Kétszárnyú üveges', '#f3efe8', '#f3efe8', { g: 0.03 }), d('ives', 'Íves', '#7a4f35', '#d8cbb5', { rise: 0.44 }), d('tolo', 'Tolóajtó (pajta)', '#a9784f', '#26262a'), d('osztott', 'Félbe osztott', '#5d8a72'),
  d('kerekablakos', 'Kerek ablakos', '#a9c0cf'), d('atjaro', 'Nyitott átjáró', '#f4eee2', '#f4eee2'), d('ivesatjaro', 'Íves átjáró', '#f4eee2', '#f4eee2', { rise: 0.44 }), d('templomi', 'Vasalt, boltíves', '#5d3a24', '#cfc4b0', { rise: 0.46, y1: 2.3, g: 0.02 }),
  d('racsosuveg', 'Apró üvegszemes', '#5d8a72'), d('zsalus', 'Zsalus', '#d8cbb5'), d('savos', 'Üvegsávos, modern', '#26262a', '#26262a'), d('halszalkas', 'Átlós deszkás', '#a9784f', '#d8cbb5'), d('nepi', 'Festett, tulipános', '#44597a', '#e9dfcd'), d('ketszarnyufa', 'Kétszárnyú faajtó', '#7a4f35', '#d8cbb5', { g: 0.03 }), d('ivesuveges', 'Íves üveges', '#f3efe8', '#f3efe8', { rise: 0.44 }),
];
export const WINDOWS: Opening[] = [
  w('alap', 'Klasszikus'), w('nagy', 'Földig érő', { y0: 0.12, y1: 2.2, g: 0.04 }), w('modern', 'Modern, osztatlan', { color: '#26262a', g: 0.03, y0: 0.7, y1: 2.2 }), w('racsos', 'Apró osztású'), w('ives', 'Íves', { rise: 0.42, y1: 2.25 }),
  w('kerek', 'Kerek', { round: true, y0: 1.08, y1: 1.92 }), w('zsalus', 'Zsalugáteres'), w('kicsi', 'Magas kisablak', { y0: 1.55, y1: 2.15 }), w('viragos', 'Virágládás', { parts: ['Keret', 'Láda'] }), w('templomi', 'Színes üveg, boltíves', { color: '#5b5650', rise: 0.42, y0: 0.9, y1: 2.35, color2: '#3f6fb0', parts: ['Keret', 'Üveg alapszíne'] }),
  w('muhely', 'Műhelyablak', { color: '#26262a', g: 0.03, y0: 0.6, y1: 2.25 }), w('rombusz', 'Rombuszos'), w('harmas', 'Háromrészes', { g: 0.03 }), w('tolo', 'Feltolható'), w('ivesfold', 'Íves, földig érő', { rise: 0.44, y0: 0.12, y1: 2.35, g: 0.04 }), w('spalettas', 'Teli spalettás', { color2: '#8a4a34', parts: ['Keret', 'Spaletta'] }),
];
export const DOOR = Object.fromEntries(DOORS.map(x => [x.id, x])), WINDOW = Object.fromEntries(WINDOWS.map(x => [x.id, x]));
export const noLeaf = (v: string) => v === 'atjaro' || v === 'ivesatjaro';
