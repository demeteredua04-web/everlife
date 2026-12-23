// Save codes. Current directory = the browser game.
//   node saves.mjs make DIR    writes codes made by the original (today's and imitated older versions) and what the original reads from them
//   node saves.mjs verify DIR  opens the codes written by the C# version with the original, and lets both lives go on for two days
import { readFileSync, existsSync } from 'node:fs'; import { setup, put, clone } from './lib.mjs'; import { family } from './scenarios.mjs';
const [mode, dir] = process.argv.slice(2), M = await setup(), code = st => M.save.toCode(st), S = st => clone(st);

function states() {
  const out = {}, live = (st, days, f) => { const e = new M.engine.Engine(st); f?.(e); for (let i = 0; i < days * 1440; i++) e.step(1); return e; };
  M.seed(1); out.fresh = family(M, 'AaYkTb', 0);
  M.seed(2); out.weeks = family(M, 'AaOyK', 1); live(out.weeks, 11.43, e => { const C = M.careers.CAREERS; e.members.forEach((m, i) => { const l = C.filter(c => c.stages.includes(m.stage)); if (l.length) e.setCareer(m, l[i % l.length].id); }); });
  M.seed(3); out.church = family(M, 'AaKt', 2); { const e = live(out.church, 0.1); e.invite(); live(out.church, 0.02); const e2 = new M.engine.Engine(out.church); e2.goOut('templom_ort', e2.members.map(m => m.id)); for (let i = 0; i < 90; i++) e2.step(0.5); }
  M.seed(4); out.tower = family(M, 'AaYk', 1); { const l = Object.values(out.tower.lots)[0]; for (let k = 1; k < 3; k++) { M.storey.addStorey(l, false); const f = M.storey.stairSpot(l, k - 1); if (f) l.objects['lepcso' + k] = { id: 'lepcso' + k, defId: 'lepcso', ...f, colors: [...M.objects.OBJ.lepcso.colors], state: {} }; } out.tower.sims[Object.keys(out.tower.sims)[0]].pregnancy = { daysLeft: 2, otherParentId: Object.keys(out.tower.sims)[1] }; live(out.tower, 1.6); }
  M.seed(5); out.text = family(M, 'Aa', 0); { const s = Object.values(out.text.sims); s[0].firstName = 'Őzike "Árvíztűrő" \\ tükörfúró'; s[1].firstName = '家 😀\n\tsor\u2028'; s[1].lastName = ''; Object.values(out.text.households)[0].name = "O'Próba <b>&amp;"; live(out.text, 0.7); }
  return out;
}
/** Makes a state look like one from an older version of the game. */
function older(st, v, k) {
  st = S(st); const P = M.util.rng(k * 101 + v), any = l => l[Math.floor(P() * l.length)], ren = Object.keys(M.looks.RENAMED), sims = Object.values(st.sims); if (v > 1 || P() < 0.5) st.saveVersion = v; else delete st.saveVersion;
  for (const s of sims) { const a = s.appearance; if (P() < 0.6) a.hair.style = any([...ren, ...M.looks.OLD_BANGS, 'nincsilyen']); if (P() < 0.3) a.glasses.style = 'nincsilyen'; for (const o of Object.values(a.outfits)) for (const i of o.items) { if (P() < 0.15) i.id = any([...ren, 'nincsilyen', 'masnis']); if (P() < 0.15) i.colors = i.colors.slice(0, 1); if (v < 4) delete i.pat; } if (v < 3) { for (const o of Object.values(a.outfits)) if (P() < 0.6) o.items = o.items.filter(i => M.looks.CLOTH[i.id]?.slot !== 'zokni'); a.morphs.afro = 0.5; a.morphs.azsia = -0.2; for (const p of M.looks.PARTS) for (const [m] of p.sliders) if (P() < 0.4) a.morphs[m] = Math.round(P() * 2000 - 1000) / 1000; } if (v < 5 || P() < 0.3) delete a.outfits.templom; if (P() < 0.2) s.queue.push({ id: 'q9', actionId: 'regi_dolog', phase: 'walk', progress: 0, auto: false }); if (P() < 0.1) delete s.queue; if (P() < 0.1) s.seat = { objectId: 'nincs', slot: 0, from: [3, 3] }; }
  for (const l of Object.values(st.lots)) { const o = Object.values(l.objects); for (let i = 0; i < 2; i++) any(o).defId = 'regi_targy'; } if (v < 5) for (const h of Object.values(st.households)) { delete h.fridge; delete h.dishes; delete h.veggies; if (P() < 0.7) { h.meals = 1 + Math.floor(P() * 4); if (P() < 0.5) h.mealQuality = 4.5; } } if (v < 5) { delete st.mail; for (const l of Object.values(st.lots)) for (const o of Object.values(l.objects)) if (o.defId === 'postalada') delete l.objects[o.id]; }
  if (v < 3) { delete st.visitors; delete st.memorial; } if (P() < 0.4) delete st.settings.stageDays.kamasz; if (P() < 0.3) delete st.settings.endOfLife; if (v < 2 && P() < 0.5) delete st.settings; return st;
}
/** C# also notes that the place to stand was already worked out. */
function marked(st) { const t = S(st); for (const s of Object.values(t.sims)) for (const q of s.queue) if ('fine' in q) q.fineSet = true; return t; }
const packed = st => 'EVERLIFE1:' + Buffer.from(JSON.stringify(st), 'utf8').toString('base64');
if (mode === 'make') {
  const list = [], all = states(); let k = 0; const add = (name, c, raw) => { const uid0 = M.uids(), seed = 9000 + k++; M.seed(seed); const st = M.save.fromCode(c); list.push({ name, code: c, raw, uid0, seed, calls: M.calls(), tree: marked(st) }); };
  for (const [n, st] of Object.entries(all)) { add(n, code(st), S(st)); for (let v = 1; v < 6; v++) for (let j = 0; j < 3; j++) { const o = older(st, v, k); add(`${n}-v${v}-${j}`, packed(o), o); } } { const c = code(all.fresh); add('fresh-with-spaces', '  \n' + c.slice(0, 200) + '\n  ' + c.slice(200) + ' ', S(all.fresh)); }
  const bad = ['', 'x', 'EVERLIFE1:', 'EVERLIFE1:e30=', 'EVERLIFE1:bnVsbA==', 'EVERLIFE1:%%%', 'EVERLIFE2:e30='].map(c => { try { M.save.fromCode(c); return [c, false]; } catch { return [c, true]; } });
  put(dir + '/saves.json', { list, bad, renamed: M.looks.RENAMED }); console.log(list.length + ' save codes recorded');
} else {
  const { list } = JSON.parse(readFileSync(dir + '/saves.json', 'utf8')), first = {}; let bad = 0, n = 0; const empty = v => v === undefined || v === null || v === 0 || v === false || v === '' || (typeof v === 'object' && Object.values(v).every(empty));
  const diff = (a, b, p, skip) => { if (skip(p)) return null; if (empty(a) && empty(b)) return null; if (typeof a === 'number' && typeof b === 'number') return Math.abs(a - b) <= 1e-9 * Math.max(1, Math.abs(a)) ? null : `${p}: ${a} / ${b}`; if (a && b && typeof a === 'object' && typeof b === 'object') { for (const k of new Set([...Object.keys(a), ...Object.keys(b)])) { const r = diff(a[k], b[k], p + '.' + k, skip); if (r) return r; } return null; } return a === b ? null : `${p}: ${JSON.stringify(a)} / ${JSON.stringify(b)}`; };
  const looks = p => /\.outfits\.\w+\.items|\.hair\.style|fineSet/.test(p), say = (name, what, d) => { n++; if (d) { bad++; (first[what] ??= []).push(`${name}: ${d}`); } };
  /** People born meanwhile get running numbers: their ids contain a counter that is not saved. */
  const known = new Set(), sameIds = st => { const m = {}; let k = 0; const t = JSON.parse(JSON.stringify(st).replace(/\bsmbxstdz\w+/g, x => (known.has(x) ? x : (m[x] ??= 'born' + k++)))); t.relationships = Object.fromEntries(Object.entries(t.relationships).map(([k, v]) => [k.split('|').sort().join('|'), v])); return t; };
  const on = (st, seed, up) => { M.seed(seed); const e = new M.engine.Engine(st), said = []; e.onEvent = v => said.push(v.text); if (up) { const l = e.lot; if (!st.outing) { M.storey.addStorey(l, false); const f = M.storey.stairSpot(l, M.lot.levels(l) - 2); if (f) l.objects.ujlepcso = { id: 'ujlepcso', defId: 'lepcso', ...f, colors: [...M.objects.OBJ.lepcso.colors], state: {} }; e.refreshLot(); } } for (let i = 0; i < 2880; i++) e.step(1); return { st: sameIds(st), said, calls: M.calls(), levels: Object.values(st.lots).map(M.lot.levels), rows: Object.values(st.lots).map(M.lot.rows) }; };
  for (const x of list) {
    const f = `${dir}/${x.name}.cs.txt`; if (!existsSync(f)) { say(x.name, 'file', 'no code from C#'); continue; } const c = readFileSync(f, 'utf8'); let a, b; for (const s of Object.keys(x.tree.sims)) known.add(s); for (const h of Object.values(x.tree.households)) { h.dishes ??= 0; h.veggies ??= 0; } /* missing in old saves: the original then counts with NaN, C# with 0 */ try { M.seed(1); a = M.save.fromCode(code(x.tree)); b = M.save.fromCode(c); } catch (e) { say(x.name, 'opening', e.message); continue; }
    say(x.name, 'content', diff(S(a), S(b), 'st', looks)); say(x.name, 'number of levels', diff(Object.values(a.lots).map(M.lot.levels), Object.values(b.lots).map(M.lot.levels), 'levels', () => false)); say(x.name, 'wall height', diff(Object.values(a.lots).map(l => l.wallH ?? 'normal'), Object.values(b.lots).map(l => l.wallH ?? 'normal'), 'wallH', () => false));
    const [, v, j] = x.name.match(/-v(\d)-(\d)/) ?? []; if (j > 0) continue;
    for (const up of [false, true]) { let r, q; try { r = on(S(a), 77, up); } catch (e) { r = { failed: e.message }; } try { q = on(S(b), 77, up); } catch (e) { q = { failed: e.message }; } say(x.name, up ? 'two days after adding a storey' : 'the next two days', diff(r, q, 'after', looks)); }
  }
  console.log('== save codes written by C#, opened by the original'); for (const [k, l] of Object.entries(first)) { console.log(`  DIFF  ${k}: ${l.length} different (expected / from the C# code)`); for (const t of l.slice(0, 3)) console.log('          ' + t); }
  console.log(`  ${bad ? 'DIFF' : 'ok  '}  ${n} checks on ${list.length} C# save codes opened by the original, ${bad} different`); process.exitCode = bad ? 1 : 0;
}
await M.close();
