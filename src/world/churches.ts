import type { Lot } from '../core/types';
import { Builder } from './houses';

export interface ChurchDef { id: string; name: string; short: string; desc: string; service: string; make: () => Lot; /** hol áll a pap az istentiszteleten */ priest: [number, number]; at: string }
/** A két templom alaprajza közös: 16 × 28 méteres belső tér a 8..24, 8..36 mezőkön, szentélyfülkével, középen a kupola négy pillérével. */
export const CHURCH_H = 5.5;
function hall(id: string, name: string, floor: [string, string], wall: [string, string], niche: [string, string], out: [string, string]) {
  const b = new Builder(id, name, 32, 48); b.room(8, 8, 16, 28, floor, wall).room(12, 5, 8, 3, niche, wall); for (let x = 12; x < 20; x++) delete b.lot.walls[`h:${x},8`]; b.facade(...out); b.door('h', 15, 36, 'templomi').door('h', 16, 36, 'templomi');
  b.win('v', 8, 9, 8, 12, 8, 17, 8, 20, 8, 27, 8, 30, 8, 33, 24, 9, 24, 12, 24, 17, 24, 20, 24, 27, 24, 30, 24, 33); b.path(12, 36, 8, 6, '#d3c7b0').path(14, 42, 4, 6, '#d3c7b0').path(6, 38, 6, 2, '#d3c7b0').path(20, 38, 6, 2, '#d3c7b0'); b.lot.wallH = CHURCH_H; return b;
}
const garden = (b: Builder, tall: string) => { for (const z of [39, 42, 45]) { b.o('kandelaber', 13, z).o('kandelaber', 18, z); } for (const x of [12, 19]) b.o(tall, x, 38).o(tall, x, 41); for (const x of [6, 7, 8, 9, 22, 23, 24, 25]) b.o(x % 2 ? 'viragagyas' : 'rozsabokor', x, 41); b.o('kertipad', 7, 40, 2).o('kertipad', 23, 40, 2); b.o('fa', 2, 42).o('fa', 28, 44).o('fa', 3, 30).o('fa', 28, 32).o('fenyo', 2, 14).o('fenyo', 29, 12).o('fa', 1, 4).o('fa', 29, 3).o('fenyo', 3, 22).o('fenyo', 29, 22); };
const pillars = (b: Builder, id: string, xs: number[], zs: number[], ...c: string[]) => { for (const x of xs) for (const z of zs) b.o(id, x, z, 0, ...c); };

function basilica(): Lot {
  const b = hall('templom_kat', 'Szent István-bazilika', ['csillagcsempe', '#d9c4a4'], ['marvany', '#e9d8bc'], ['marvany', '#e3d2b4'], ['kotomb', '#ddcfb2']);
  for (const w of Object.values(b.lot.walls)) if (w.kind === 'ablak') { w.variant = 'templomi'; w.color2 = '#3f6fb0'; }
  pillars(b, 'piller', [10, 20], [13, 23]); pillars(b, 'oszlop', [11, 20], [27, 30, 33]);
  b.o('nagyoltar', 12, 5, 0).o('marvanyracs', 9, 12).o('marvanyracs', 20, 12).o('oltar', 14, 10, 0, '#efe6d6', '#c79a3e'); b.o('vorosszek', 13, 8, 0).o('vorosszek', 18, 8, 0).o('nagygyertya', 13, 11).o('nagygyertya', 18, 11).o('viragoszlop', 12, 10).o('viragoszlop', 19, 10).o('szoszek', 19, 12, 0).o('allokereszt', 12, 12, 0);
  b.o('mellekoltar', 8, 18, 1, '#8a3a34', '#28507a').o('mellekoltar', 23, 18, 3, '#8a3a34', '#5b3a22').o('mariaszobor', 8, 14, 1).o('keresztkut', 22, 34).o('persely', 9, 35, 2).o('gyertyatarto', 9, 22).o('gyertyatarto', 22, 22).o('imazsamoly', 9, 16, 3).o('imazsamoly', 22, 16, 1);
  for (const z of [25, 26, 27, 28, 29, 30, 31, 32]) if (z % 2) b.o('templompad', 12, z, 2, '#4b3226', '#8c2f2a').o('templompad', 17, z, 2, '#4b3226', '#8c2f2a'); b.o('templompad', 12, 22, 2, '#4b3226', '#8c2f2a').o('templompad', 17, 22, 2, '#4b3226', '#8c2f2a');
  b.o('ikon_istvan', 23, 25, 3).o('ikon_erzsebet', 8, 25, 1).o('ikon_szuzanya', 23, 31, 3).o('feszulet', 8, 31, 1).o('horosz', 15, 18, 0, '#c79a3e').o('templomcsillar', 15, 29).o('templomcsillar', 9, 29).o('templomcsillar', 22, 29); garden(b, 'ciprus'); b.o('mariaszobor', 9, 44, 0).o('imazsamoly', 9, 45, 2); return b.lot;
}
function sava(): Lot {
  const b = hall('templom_ort', 'Szent Száva-székesegyház', ['marvany', '#d9c3a0'], ['damaszt', '#cfae62'], ['damaszt', '#d6b86e'], ['nagylap', '#f1ece2']);
  for (const w of Object.values(b.lot.walls)) if (w.kind === 'ablak') { w.variant = 'templomi'; w.color2 = '#b8862e'; }
  pillars(b, 'piller', [10, 20], [13, 23], '#e6d2a4', '#f1ece0', '#c79a3e', '#e2b553'); pillars(b, 'oszlop', [11, 20], [27, 30, 33], '#5f8276', '#c79a3e');
  b.o('nagyikonosztaz', 8, 11).o('oltar', 14, 7, 0, '#e9dfcd', '#c79a3e').o('harmasgyertya', 13, 7).o('harmasgyertya', 18, 7); b.o('viragosikon', 15, 19).o('gyertyatarto', 13, 19).o('gyertyatarto', 18, 19).o('harmasgyertya', 13, 13).o('harmasgyertya', 18, 13).o('analogion', 12, 15, 1).o('analogion', 19, 15, 3).o('bibliaallvany', 18, 22, 3).o('puspokiszek', 22, 19, 3); for (const x of [8, 23]) b.o('gyertyatarto', x, 25).o('nagygyertya', x, 13);
  for (const z of [27, 29, 31]) b.o('templompad', 12, z, 2, '#6b4a35', '#c79a3e').o('templompad', 17, z, 2, '#6b4a35', '#c79a3e'); b.o('persely', 9, 35, 2).o('keresztkut', 22, 34);
  b.o('ikon_miklos', 8, 15, 1).o('ikon_szuzanya', 23, 15, 3).o('ikon_mihaly', 8, 23, 1).o('ikon_krisztus', 23, 23, 3).o('ikon_istvan', 23, 32, 3).o('ortkereszt', 8, 32, 1).o('horosz', 15, 18).o('templomcsillar', 15, 30).o('templomcsillar', 9, 30).o('templomcsillar', 22, 30); garden(b, 'ciprus'); return b.lot;
}
export const CHURCHES: ChurchDef[] = [
  { id: 'templom_kat', name: 'Szent István-bazilika', short: 'Katolikus bazilika', desc: 'Két harangtorony, nagy kupola, márványoszlopok, aranyozott főoltár Szent István szobrával.', service: 'Szentmise', make: basilica, priest: [16, 9], at: 'oltar' },
  { id: 'templom_ort', name: 'Szent Száva-székesegyház', short: 'Ortodox székesegyház', desc: 'Fehér márvány, hatalmas kupola aranykereszttel, négy torony, háromajtós ikonosztáz, aranymozaikok.', service: 'Szent Liturgia', make: sava, priest: [16, 13], at: 'nagyikonosztaz' },
];
export const CHURCH = Object.fromEntries(CHURCHES.map(c => [c.id, c]));
