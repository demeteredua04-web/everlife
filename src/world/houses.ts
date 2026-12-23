import type { Lot, Wall } from '../core/types';
import { OBJ } from '../data/objects';
import { DIRS, edgeKey, edgeSide, emptyLot, idx, OUTER_WALL, wallKey } from './lot';

type Surf = [string, string];
/** Kis tervezőeszköz a kész házakhoz. */
export class Builder {
  lot: Lot; n = 0;
  constructor(id: string, name: string, w: number, d: number) { this.lot = emptyLot(id, name, w, d); }
  room(x: number, z: number, w: number, d: number, floor: Surf, wall: Surf) {
    for (let i = x; i < x + w; i++) for (let j = z; j < z + d; j++) {
      this.lot.tiles[idx(this.lot, i, j)] = { pattern: floor[0], color: floor[1] };
      for (let k = 0; k < 4; k++) {
        const nx = i + DIRS[k][0], nz = j + DIRS[k][1];
        if (nx >= x && nx < x + w && nz >= z && nz < z + d) continue;
        const key = edgeKey(i, j, k), W: Wall = (this.lot.walls[key] ??= { kind: 'fal', variant: 'alap', colorA: OUTER_WALL.color, colorB: OUTER_WALL.color, patternA: OUTER_WALL.pattern, patternB: OUTER_WALL.pattern });
        if (edgeSide(k) === 'A') { W.patternA = wall[0]; W.colorA = wall[1]; } else { W.patternB = wall[0]; W.colorB = wall[1]; }
      }
    }
    return this;
  }
  facade(p: string, c: string) { for (const w of Object.values(this.lot.walls)) { if (w.colorA === OUTER_WALL.color) { w.colorA = c; w.patternA = p; } if (w.colorB === OUTER_WALL.color) { w.colorB = c; w.patternB = p; } } return this; }
  door(o: 'h' | 'v', x: number, z: number, variant = 'fa') { const w = this.lot.walls[wallKey(o, x, z)]; if (!w) throw new Error(`nincs fal: ${o}${x},${z}`); w.kind = 'ajto'; w.variant = variant; return this; }
  win(o: 'h' | 'v', ...p: number[]) { for (let i = 0; i < p.length; i += 2) { const w = this.lot.walls[wallKey(o, p[i], p[i + 1])]; if (!w) throw new Error(`nincs fal: ${o}${p[i]},${p[i + 1]}`); w.kind = 'ablak'; } return this; }
  path(x: number, z: number, w: number, d: number, color = '#c9beab') { for (let i = x; i < x + w; i++) for (let j = z; j < z + d; j++) this.lot.tiles[idx(this.lot, i, j)] = { pattern: 'terko', color }; return this; }
  o(defId: string, x: number, z: number, rot = 0, ...colors: string[]) { const id = 'h' + ++this.n; this.lot.objects[id] = { id, defId, x, z, rot, colors: OBJ[defId].colors.map((c, i) => colors[i] || c), state: {} }; return this; }
}

export interface HouseDef { id: string; name: string; desc: string; price: number; make: () => Lot }

function starter(): Lot {
  const b = new Builder('telek', 'Kezdő lakás', 20, 20);
  b.room(5, 5, 6, 7, ['parketta', '#c99f70'], ['sima', '#f3e6d2']).room(11, 5, 4, 4, ['parketta', '#b98a5e'], ['csikos', '#d5dfd6']).room(11, 9, 4, 3, ['csempe', '#dfe6e6'], ['csempe', '#e7eef0']);
  b.facade('sima', '#f0dcc0');
  b.door('h', 7, 12, 'bejarati').door('v', 11, 7).door('v', 11, 10).win('h', 6, 5, 9, 5, 12, 5, 13, 5, 5, 12, 9, 12, 13, 12).win('v', 5, 7, 5, 10, 15, 6);
  b.path(7, 12, 1, 8);
  b.o('huto', 5, 5).o('pult', 6, 5).o('tuzhely', 7, 5).o('mosogato', 8, 5).o('mikro', 9, 5).o('szobanoveny', 10, 5);
  b.o('asztal', 5, 8).o('szek', 5, 7).o('szek', 6, 7).o('szek', 5, 9, 2).o('szek', 6, 9, 2);
  b.o('szonyeg', 8, 8, 1).o('kanape', 7, 8, 1).o('tv', 10, 8, 3).o('konyvespolc', 9, 11, 2).o('festoallvany', 5, 11, 1).o('allolampa', 10, 11, 2).o('telefon', 8, 11, 2);
  b.o('franciaagy', 12, 5).o('ejjeli', 14, 5).o('gardrob', 14, 8, 3).o('falikep', 14, 7, 3).o('komod', 12, 8, 2);
  b.o('wc', 12, 11, 2).o('zuhany', 14, 9, 3).o('mosdo', 14, 11, 2).o('tukor', 14, 11, 3).o('mennyezeti', 7, 7).o('mennyezeti', 13, 7).o('mennyezeti', 12, 10).o('mennyezeti', 9, 9);
  b.o('postalada', 8, 18).o('fa', 2, 3).o('fa', 17, 4).o('fenyo', 1, 9).o('bokor', 4, 13).o('bokor', 5, 13).o('viragagyas', 9, 13).o('viragagyas', 10, 13).o('viragagyas', 11, 13).o('agyas', 16, 12).o('agyas', 16, 14).o('kertipad', 2, 15, 1).o('kertilampa', 6, 16).o('bokor', 15, 17).o('fa', 13, 17);
  return b.lot;
}

function country(): Lot {
  const b = new Builder('telek', 'Kertes ház', 24, 24);
  // nappali-étkező, konyha, két háló, fürdő, közlekedő
  b.room(5, 11, 8, 5, ['parketta', '#b07f52'], ['sima', '#efe3cc']).room(13, 11, 5, 5, ['csempe', '#d9c9b0'], ['csempe', '#efe9dc']);
  b.room(5, 5, 5, 5, ['parketta', '#a8794e'], ['mintas', '#c7d3c4']).room(10, 5, 3, 5, ['csempe', '#cfdde0'], ['csempe', '#e4eef0']).room(13, 5, 5, 5, ['szonyegpadlo', '#c9b7a0'], ['csikos', '#dbe3ec']);
  b.room(5, 10, 13, 1, ['parketta', '#b07f52'], ['sima', '#efe3cc']);
  // a közlekedő és a nappali közti fal egy része nyitott
  for (let x = 6; x <= 11; x++) delete b.lot.walls[wallKey('h', x, 11)];
  b.facade('fa', '#dcc7a4');
  b.door('h', 9, 16, 'bejarati').door('v', 13, 13).door('h', 7, 10).door('h', 11, 10).door('h', 14, 10).door('h', 16, 16, 'uveges');
  b.win('h', 6, 16, 7, 16, 11, 16, 14, 16, 6, 5, 8, 5, 11, 5, 14, 5, 16, 5).win('v', 5, 7, 5, 13, 18, 7, 18, 13);
  b.path(9, 16, 1, 8).path(15, 16, 4, 3, '#b9a78c');
  b.o('kanape', 7, 12, 0, '#8197a8').o('fotel', 5, 13, 1).o('telefon', 5, 14, 1).o('tv', 7, 15, 2).o('szonyeg', 6, 13).o('konyvespolc', 5, 11, 1).o('kandallo', 11, 14, 3).o('allolampa', 5, 15, 1).o('hifi', 12, 11, 3, '#6b4a35').o('palma', 12, 15, 2);
  b.o('huto', 17, 11, 3).o('tuzhely', 17, 12, 3).o('pult', 17, 13, 3).o('mosogato', 17, 14, 3).o('kavefozo', 17, 15, 3).o('nagyasztal', 14, 13, 1).o('szek', 13, 14, 1).o('szek', 13, 15, 1).o('szek', 15, 13, 3).o('szek', 15, 14, 3);
  b.o('franciaagy', 6, 5, 0, '#8a5f3d', '#b8705a').o('ejjeli', 5, 5).o('ejjeli', 8, 5).o('gardrob', 9, 9, 3).o('komod', 5, 9, 1).o('falikep', 5, 6, 1).o('kerekszonyeg', 6, 7);
  b.o('kad', 10, 5).o('wc', 12, 5, 3).o('mosdo', 12, 7, 3).o('tukor', 12, 7, 3).o('szobanoveny', 10, 9);
  b.o('agy', 13, 5).o('agy', 17, 5, 0, '#f3efe8', '#c9745a').o('jateklada', 13, 9, 1).o('szamitogep', 17, 8, 2).o('kerekszonyeg', 14, 7, 0, '#c9a24a').o('gardrob', 15, 5, 0, '#f3efe8');
  b.o('mennyezeti', 7, 13).o('mennyezeti', 15, 12).o('mennyezeti', 7, 8).o('mennyezeti', 11, 7).o('mennyezeti', 15, 8).o('mennyezeti', 11, 10);
  b.o('postalada', 10, 22).o('fa', 2, 4).o('fa', 20, 3).o('fenyo', 1, 12).o('fenyo', 3, 1).o('agyas', 1, 17).o('agyas', 1, 19).o('agyas', 4, 19).o('grill', 18, 18, 3).o('kertipad', 20, 15, 3).o('fa', 21, 20).o('kertilampa', 8, 20).o('kertilampa', 10, 20);
  for (const x of [5, 6, 7, 11, 12, 13]) b.o(x % 2 ? 'viragagyas' : 'bokor', x, 16);
  return b.lot;
}

function family(): Lot {
  const b = new Builder('telek', 'Családi ház', 26, 24);
  b.room(4, 10, 9, 6, ['parketta', '#d6b58a'], ['sima', '#f5efe2']).room(13, 10, 7, 6, ['csempe', '#e4ded2'], ['sima', '#dfe6dc']);
  b.room(4, 9, 16, 1, ['parketta', '#d6b58a'], ['sima', '#f5efe2']);
  b.room(4, 4, 5, 5, ['parketta', '#c69c6c'], ['mintas', '#e6d3cb']).room(9, 4, 3, 5, ['marvany', '#eceae6'], ['csempe', '#dfeaec']).room(12, 4, 4, 5, ['szonyegpadlo', '#b9c7d3'], ['csikos', '#e9eef2']).room(16, 4, 4, 5, ['szonyegpadlo', '#d9c3b8'], ['mintas', '#f2e3dc']);
  for (let x = 5; x <= 11; x++) delete b.lot.walls[wallKey('h', x, 10)];
  b.facade('tegla', '#c98f73');
  b.door('h', 8, 16, 'bejarati').door('v', 13, 12).door('h', 6, 9).door('h', 10, 9).door('h', 13, 9).door('h', 17, 9).door('h', 17, 16, 'uveges');
  b.win('h', 5, 16, 6, 16, 10, 16, 11, 16, 14, 16, 5, 4, 7, 4, 10, 4, 13, 4, 14, 4, 17, 4, 18, 4).win('v', 4, 7, 4, 12, 4, 14, 20, 6, 20, 12, 20, 14);
  b.path(8, 16, 1, 8, '#bdb4a6').path(16, 16, 6, 3, '#cbb596');
  b.o('szonyeg', 6, 12, 0, '#6f8a94').o('kanape', 6, 11, 0, '#d8cbb5').o('fotel', 4, 12, 1, '#6f8a94').o('tv', 6, 15, 2).o('allolampa', 4, 15, 1).o('konyvespolc', 12, 15, 3).o('konyvespolc', 12, 14, 3).o('zongora', 11, 10, 3).o('palma', 4, 10, 1).o('telefon', 10, 15, 2);
  b.o('huto', 19, 10, 3).o('tuzhely', 19, 11, 3).o('pult', 19, 12, 3).o('mosogato', 19, 13, 3).o('mikro', 19, 14, 3).o('kavefozo', 19, 15, 3).o('nagyasztal', 14, 13).o('szek', 14, 12).o('szek', 15, 12).o('szek', 16, 12).o('szek', 14, 14, 2).o('szek', 15, 14, 2).o('szek', 16, 14, 2);
  b.o('franciaagy', 5, 4, 0, '#7c5a43', '#6d8fb0').o('ejjeli', 4, 4).o('ejjeli', 7, 4).o('gardrob', 8, 8, 3).o('komod', 4, 8, 1).o('falikep', 4, 6, 1).o('festoallvany', 8, 6, 3);
  b.o('kad', 9, 4).o('zuhany', 11, 4, 3).o('wc', 11, 5, 3).o('mosdo', 11, 7, 3).o('tukor', 11, 7, 3);
  b.o('agy', 12, 4).o('agy', 15, 4, 0, '#a9784f', '#8aa58c').o('szamitogep', 15, 7, 2).o('jateklada', 12, 8, 1);
  b.o('agy', 16, 4, 0, '#f3efe8', '#dd8fa8').o('agy', 19, 4, 0, '#f3efe8', '#b58ac0').o('epitokocka', 19, 8, 3).o('gardrob', 16, 8, 1, '#f3efe8').o('kerekszonyeg', 17, 6, 0, '#e3b7a8');
  b.o('mennyezeti', 7, 12).o('mennyezeti', 15, 13).o('mennyezeti', 6, 7).o('mennyezeti', 10, 6).o('mennyezeti', 13, 6).o('mennyezeti', 17, 7).o('mennyezeti', 11, 9);
  b.o('postalada', 9, 22).o('fa', 1, 2).o('fa', 23, 2).o('fenyo', 1, 8).o('fa', 2, 20).o('agyas', 11, 20).o('agyas', 14, 20).o('grill', 21, 16, 3).o('kertipad', 22, 11, 3).o('hintalo', 22, 20).o('fenyo', 23, 14).o('kertilampa', 7, 20).o('kertilampa', 15, 17);
  for (const x of [4, 5, 6, 10, 11, 12]) b.o(x % 2 ? 'bokor' : 'viragagyas', x, 16);
  return b.lot;
}

export const HOUSES: HouseDef[] = [
  { id: 'kezdo', name: 'Kezdő lakás', desc: 'Egy háló, egy fürdő, világos nappali-konyha és kis kert. Ideális 1–2 főnek.', price: 15000, make: starter },
  { id: 'kertes', name: 'Kertes ház', desc: 'Két háló, kandallós nappali, vidéki konyha, veteményes. 2–4 főnek.', price: 25000, make: country },
  { id: 'csaladi', name: 'Családi ház', desc: 'Három háló, nagy étkező, zongora és terasz. 3–6 főnek.', price: 34000, make: family },
];
export const START_MONEY = 40000;
export const emptyLots: [string, string, number][] = [['kicsi', 'Kis telek (20 × 20)', 20], ['kozepes', 'Közepes telek (26 × 26)', 26], ['nagy', 'Nagy telek (32 × 32)', 32]];
