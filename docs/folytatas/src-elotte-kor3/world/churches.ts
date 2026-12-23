import type { Lot } from '../core/types';
import { Builder } from './houses';

export interface ChurchDef { id: string; name: string; short: string; desc: string; service: string; make: () => Lot; /** hol áll a pap az istentiszteleten */ priest: [number, number]; at: string }
const garden = (b: Builder) => { b.path(10, 20, 1, 8, '#d3c7b0').path(9, 20, 3, 1, '#d3c7b0'); b.o('kertipad', 12, 22, 0).o('kertipad', 7, 22, 0).o('kertilampa', 12, 25).o('kertilampa', 8, 25); for (const x of [6, 7, 8, 12, 13, 14]) b.o(x % 2 ? 'viragagyas' : 'rozsabokor', x, 20); b.o('fa', 18, 8).o('fa', 19, 21).o('fenyo', 1, 5).o('fenyo', 3, 9).o('fa', 17, 25).o('fenyo', 20, 14).o('bokor', 16, 12).o('bokor', 4, 13).o('fa', 1, 24); };
function catholic(): Lot {
  const b = new Builder('templom_kat', 'Szent Erzsébet-templom', 22, 28);
  b.room(6, 5, 9, 15, ['sakktabla', '#b9a58c'], ['vakolat', '#f3e9d5']).facade('kotomb', '#e8d9b8').door('h', 10, 20, 'templomi').win('h', 7, 20, 13, 20).win('v', 6, 7, 6, 10, 6, 13, 6, 16, 15, 7, 15, 10, 15, 13, 15, 16);
  for (const w of Object.values(b.lot.walls)) if (w.kind === 'ablak') { w.variant = 'templomi'; w.color2 = '#3f6fb0'; }
  b.path(10, 9, 1, 11, '#8c2f2a'); for (let z = 9; z < 20; z++) b.lot.tiles[z * 22 + 10] = { pattern: 'szonyegpadlo', color: '#8c2f2a' };
  b.o('fooltar', 9, 5).o('oltar', 9, 8).o('mariaszobor', 6, 5).o('allokereszt', 14, 5).o('szoszek', 13, 8).o('keresztkut', 6, 8).o('gyertyatarto', 7, 6).o('gyertyatarto', 13, 6).o('persely', 6, 19, 1);
  for (const z of [11, 13, 15, 17]) b.o('templompad', 6, z, 2).o('templompad', 12, z, 2);
  b.o('ikon_istvan', 14, 9, 3).o('ikon_erzsebet', 6, 9, 1).o('ikon_szuzanya', 14, 12, 3).o('feszulet', 6, 12, 1).o('templomcsillar', 10, 10).o('templomcsillar', 10, 15).o('templomtorony', 2, 16); garden(b); b.lot.wallH = 4.3; return b.lot;
}
function orthodox(): Lot {
  const b = new Builder('templom_ort', 'Szent Miklós-templom', 22, 28);
  b.room(6, 5, 9, 15, ['mintascsempe', '#7a4438'], ['damaszt', '#cfae62']).facade('vakolat', '#f4efe2').door('h', 10, 20, 'templomi').win('h', 7, 20, 13, 20).win('v', 6, 9, 6, 12, 6, 15, 15, 9, 15, 12, 15, 15);
  for (const w of Object.values(b.lot.walls)) if (w.kind === 'ablak') { w.variant = 'templomi'; w.color2 = '#b8862e'; }
  for (let z = 9; z < 20; z++) b.lot.tiles[z * 22 + 10] = { pattern: 'szonyegpadlo', color: '#7a2f3d' };
  b.o('oltar', 9, 5, 0, '#e9dfcd', '#c79a3e').o('ikonosztaz', 7, 7).o('gyertyatarto', 6, 7).o('gyertyatarto', 14, 7).o('analogion', 10, 12).o('gyertyatarto', 8, 11).o('gyertyatarto', 12, 11).o('persely', 6, 19, 1).o('bibliaallvany', 13, 10, 3).o('keresztkut', 14, 19);
  for (const z of [14, 16]) b.o('templompad', 6, z, 2, '#6b4a35', '#c79a3e').o('templompad', 12, z, 2, '#6b4a35', '#c79a3e');
  b.o('ikon_miklos', 6, 10, 1).o('ikon_szuzanya', 14, 10, 3).o('ikon_mihaly', 6, 13, 1).o('ikon_krisztus', 14, 13, 3).o('ikon_istvan', 14, 16, 3).o('ortkereszt', 6, 16, 1).o('templomcsillar', 10, 10).o('templomcsillar', 10, 15).o('hagymakupolas', 2, 16); garden(b); b.lot.wallH = 4.3; return b.lot;
}
export const CHURCHES: ChurchDef[] = [
  { id: 'templom_kat', name: 'Szent Erzsébet-templom', short: 'Katolikus templom', desc: 'Főoltár, színes ablakok, padsorok, Mária-szobor.', service: 'Szentmise', make: catholic, priest: [10, 7], at: 'oltar' },
  { id: 'templom_ort', name: 'Szent Miklós-templom', short: 'Ortodox templom', desc: 'Aranyozott ikonosztáz, ikonok, gyertyák, hagymakupola.', service: 'Szent Liturgia', make: orthodox, priest: [10, 8], at: 'ikonosztaz' },
];
export const CHURCH = Object.fromEntries(CHURCHES.map(c => [c.id, c]));
