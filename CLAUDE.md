# Everlife – tudnivalók a folytatáshoz

- Terv: `docs/TERV.md`, hátralévők: `TODO.md`, licencek: `LICENSES.md`. A felhasználó nem programozó: magyarul, szakszavak nélkül kell neki válaszolni, technikai kérdést nem kell feltenni.
- Eredeti játék: csak saját kód vagy CC0 tartalom. Minden felirat magyar.
- Node a projektben van: `export PATH="$PWD/.tools/node/bin:$PATH"`. Parancsok: `npm run dev`, `npm test`, `npm run build` (ez írja újra az `everlife.html`-t).
- `src/core` típusok, idő, mentés · `src/data` adatok · `src/world` telek, útkeresés, házak · `src/sim` szabályok, motor (nem ismeri a 3D-t) · `src/render` 3D · `src/ui` felület · `src/game.ts` összefogja.
- `lab.html` csak próbaoldal (`?m=face|body|stages|obj`), nem kerül a kész játékba.
- Ha a mentés szerkezete változik: `SAVE_VERSION` és `migrate` frissítése.
- Emberek: `src/render/people/*` + `src/render/character.ts`, adatuk `src/assets/people/` (`people.bin` első 4 bájtja a kicsomagolt méret). Újrakészítés: `tools/people-list.mjs` (mit, milyen néven) és `tools/bake-people.mjs <kibontott MakeHuman-készletek mappája>`; a képekhez meg kell nyitni a http://localhost:5199 oldalt. Csak CC0 darab kerülhet be.
- Bútorváltozat: `src/data/objects.ts` `EXTRA` (`like` = melyik alapbútor szerint használják) és rajza a `src/render/furniture2.ts`-ben.
- Kisképek és arcképek a játék saját rajzolójával készülnek (`src/render/thumbs.ts`); arckép csak `whenIdle` után végleges.
- A felhasználó keresztény: jóga és más spirituális tartalom ne kerüljön bele. Meztelenség soha: a ruhacsere ellenőrzése a `tests/looks.test.ts`-ben.
- Haj: teljesen saját, tincsekből épül (`src/render/people/hair.ts`, stílusok: `src/data/looks.ts`); a bajusz is. Mozdulatok: `people/motion.ts`, ékszer: `people/jewel.ts`, szempilla: `people/lashes.ts`. A takaró a fekvő testre simul (`character.ts` `drape`).
- Beszélgetés mondatai: `src/data/talk.ts`. Ajtók, ablakok, falminták: `src/data/openings.ts`. Templomok: `src/world/churches.ts`, berendezésük `src/render/furniture3.ts`, szentképek `src/render/icons.ts`.
- Telefon: fektetett elrendezés, oldalt menü és panelek (`style.css` végén és `src/ui/screen.ts`, a két feltétel egyezzen); állítva elfordítást kér és áll a játék.
- Tesztek: `tests/new.test.ts` a legutóbbi kör szabályai.
- 3. kör új részei: `src/dev.ts` (konzolsegédek, csak fejlesztéskor: `GO, T, HUD, RUN, CAM, PAIR, DO, CH, PAP`) · formálás részenként `people/regions.ts` · varrt ruhák `data/wardrobe.ts` + `people/{fabric,sewn,trims}.ts`, templomi illendőség `sim/churchwear.ts` · felületek `data/surfaces.ts`, méretek `data/sizes.ts` (bútor változása után: `node tools/meret.mjs`) · étel, posta, közös programok `data/recipes.ts`, `sim/home.ts` · bútorrajzok `render/furniture4–8.ts` · emelet, tető `world/storey.ts`, `render/roof.ts` · templomépület `render/church.ts`, képei `render/churchart.ts`, papi ruha `people/vestment.ts`. Lab: `?m=kep` kisképek, `?m=sheet` figurák egymás mellett.
- Kész embereket nem kínálunk; a szerkesztő alapembere legyen élethű. Afrikai/ázsiai előbeállítás nincs, csak csúszka.
- `docs/folytatas/` csak ötletjegyzet és régi forrás, nem kell a játékhoz.
