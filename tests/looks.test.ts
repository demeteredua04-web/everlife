// @ts-ignore a tesztek Node alatt futnak
import fs from 'node:fs';
// @ts-ignore
import zlib from 'node:zlib';
import { beforeAll, describe, expect, it } from 'vitest';
import { fixLooks } from '../src/core/save';
import { rng } from '../src/core/util';
import { BEARDS, CLOTH, CLOTHES, GLASSES, HAIRS, RENAMED, YOUNG } from '../src/data/looks';
import { OBJ, OBJECTS } from '../src/data/objects';
import { defaultAppearance, randomAppearance } from '../src/sim/create';
import { HOUSES } from '../src/world/houses';
import { loadPeople } from '../src/render/people/data';
import { HEADWEAR } from '../src/render/people/trims';
import { churchFault, SEWING, SEWN_CLOTHES } from '../src/data/wardrobe';
import { dress } from '../src/render/people/clothes';
import { canPlace, freeSpot } from '../src/world/lot';

const file = fs.readFileSync('src/assets/people/people.bin'), raw = zlib.inflateSync(file.subarray(4)), n = raw.readUInt32LE(0), META = JSON.parse(raw.subarray(4, 4 + n).toString());
const BODY = ['triko', 'testhezallo', 'harisnya', 'furdoruha', 'mezitlab', 'nincs', 'alul', 'mellresz', 'bokazokni', 'zokni', 'terdzokni', 'derek'];
beforeAll(async () => { (globalThis as any).fetch = async () => ({ arrayBuffer: async () => file.buffer.slice(file.byteOffset, file.byteOffset + file.length) }); await loadPeople(); });
describe('megjelenés', () => {
  it('az adatfájl eleje a kicsomagolt méretet adja', () => expect(file.readUInt32LE(0)).toBe(raw.length));
  it('minden ruhához van modell és kép', () => { for (const c of CLOTHES) if (!BODY.includes(c.id) && !SEWING[c.id] && !HEADWEAR.has(c.id) && !c.id.endsWith('harisnya')) { const g = META.garments[c.id]; expect(g, c.id).toBeTruthy(); for (const v of Object.values(g) as { tex: string }[][]) for (const p of v) if (p.tex) expect(fs.existsSync(`src/assets/people/${p.tex}.webp`), p.tex).toBe(true); } });
  it('minden hajhoz van rajzolási leírás, és egyik sem lehet kopasz', () => { for (const x of HAIRS) if (!['kopasz', 'nullas'].includes(x.id)) { expect(x.s, x.id).toBeTruthy(); expect(x.s!.dens, x.id).toBeGreaterThan(0); expect(x.s!.l, x.id).toBeGreaterThan(0); } });
  it('felöltözve senki sincs csupaszon', () => { for (const g of ['female', 'male'] as const) for (const t of CLOTHES) { const a = defaultAppearance(g), o = { items: [{ id: t.id, colors: t.colors }] }; const { wears, tights } = dress(a, o as any, 'felnott', id => CLOTH[id]?.slot ?? ''); const ids = [...wears.map(w => w.id), ...tights.map(w => w.id)]; expect(ids.length, t.id).toBeGreaterThan(0); if (g === 'female' && t.slot !== 'felso' && t.slot !== 'egybe') expect(ids.some(i => i === 'mellresz' || CLOTH[i]?.slot === 'felso'), t.id + ' ' + ids).toBe(true); if (t.slot !== 'also' && t.slot !== 'egybe') expect(ids.some(i => i === 'alul' || CLOTH[i]?.slot === 'also'), t.id + ' ' + ids).toBe(true); } });
  it('a szemüvegek és az átnevezések léteznek', () => { for (const g of GLASSES) if (g[0] !== 'nincs') expect(META.extra['szemuveg_' + g[0]], g[0]).toBeTruthy(); const hs = new Set(HAIRS.map(x => x.id)); for (const v of Object.values(RENAMED)) expect(hs.has(v) || !!CLOTH[v], v).toBe(true); for (const v of Object.values(YOUNG)) expect(CLOTH[v], v).toBeTruthy(); expect(BEARDS.length).toBeGreaterThan(3); });
  it('a véletlen emberek csak létező dolgot viselnek', () => { const hs = new Set(HAIRS.map(x => x.id)); for (let i = 0; i < 300; i++) { const a = randomAppearance(i % 2 ? 'male' : 'female', rng(i)); expect(hs.has(a.hair.style)).toBe(true); for (const o of Object.values(a.outfits)) for (const k of o.items) expect(CLOTH[k.id], k.id).toBeTruthy(); } });
  it('a régi mentés haja és ruhája átalakul', () => { const a = defaultAppearance('male'); a.hair.style = 'taraj'; a.outfits.hetkoznapi.items = [{ id: 'kapucnis', colors: ['#123456'] }, { id: 'nincsilyen', colors: [] }]; fixLooks(a); expect(a.hair.style).toBe('borzas'); expect(a.outfits.hetkoznapi.items[0].id).toBe('kabat'); expect(a.outfits.hetkoznapi.items[0].colors[0]).toBe('#123456'); expect(CLOTH[a.outfits.hetkoznapi.items[1].id]).toBeTruthy(); });
});
describe('saját szabású ruhák', () => {
  const slot = (id: string) => CLOTH[id]?.slot;
  it('minden új darab leírása teljes', () => { for (const c of SEWN_CLOTHES) { expect(CLOTH[c.id], c.id).toBeTruthy(); if (!c.id.endsWith('harisnya') && c.slot !== 'fej') expect(SEWING[c.id], c.id).toBeTruthy(); } });
  it('gyereken és kamaszon a fürdőruha takaró', () => { for (const st of ['ovodas', 'kisiskolas', 'kamasz']) for (const g of ['female', 'male'] as const) for (const id of ['ketreszes_furdo', 'egyreszes_furdo', 'furdoruha', 'furdosort']) { const { tights } = dress(defaultAppearance(g), { items: [{ id, colors: CLOTH[id].colors }] } as any, st, x => CLOTH[x]?.slot ?? ''); expect(tights.some(t => t.id.startsWith('usztriko')), st + ' ' + id).toBe(true); } });
  it('ruha nélkül mindenkin van alsónemű', () => { for (const st of ['kisiskolas', 'kamasz', 'felnott', 'idos']) for (const g of ['female', 'male'] as const) { const { tights } = dress(defaultAppearance(g), { items: [] } as any, st, () => ''); expect(tights.some(t => t.id.startsWith('u_'))).toBe(true); if (g === 'female' || st === 'kisiskolas' || st === 'kamasz') expect(tights.length).toBeGreaterThan(1); } });
  it('templomba csak illő ruhában lehet menni', () => { const F = (...ids: string[]) => churchFault(ids.map(id => ({ id })), slot); for (const l of [['polo', 'farmer'], ['ing_nyakkendo', 'bermuda'], ['noi_ing', 'mini'], ['viragos_nyari'], ['egyreszes_furdo'], []]) expect(F(...l), l.join()).not.toBe(''); for (const l of [['ing_nyakkendo', 'eles_nadrag', 'ferfi_zako'], ['noi_ing', 'rakott_midi'], ['oves_midi'], ['inges_pulover', 'chino']]) expect(F(...l), l.join()).toBe(''); });
  it('a véletlen templomi öltözék mindig illő', () => { for (let i = 0; i < 200; i++) { const a = randomAppearance(i % 2 ? 'male' : 'female', rng(i)); expect(churchFault(a.outfits.templom!.items, slot), JSON.stringify(a.outfits.templom)).toBe(''); } });
});
describe('bútorok', () => {
  const code = fs.readFileSync('src/render/furniture.ts', 'utf8') + fs.readFileSync('src/render/furniture2.ts', 'utf8') + ['3', '4', '5', '6', '7', '8'].map(n => fs.readFileSync(`src/render/furniture${n}.ts`, 'utf8')).join();
  const icons = fs.readFileSync('src/render/icons.ts', 'utf8');
  it('minden bútornak van rajza, színe, és a változatok alapja létezik', () => { for (const o of OBJECTS.filter(o => !o.hidden)) { expect(new RegExp(`\\b${o.id.replace(/^ikon_/, '')}\\b`).test(code + icons), o.id).toBe(true); expect(o.colors.length, o.id).toBeGreaterThan(0); if (o.like) expect(OBJ[o.like], o.like).toBeTruthy(); } });
  it('minden új bútor szabad helyen jelenik meg a kész házban', () => { const l = HOUSES[1].make(); for (const o of OBJECTS) { if (o.stairs) continue; const s = freeSpot(l, o.id, 10, 9); expect(s, o.id).toBeTruthy(); expect(canPlace(l, o.id, s!.x, s!.z, s!.rot).ok, o.id).toBe(true); } });
  it('nincs két azonos bútor', () => expect(new Set(OBJECTS.map(o => o.id)).size).toBe(OBJECTS.length));
});
