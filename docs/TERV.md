# Everlife – fejlesztési terv Claude Code-hoz

Dec 22, 2026 · @Édu&Kende

## Áttekintés

Az Everlife egy böngészőben futó 3D életszimulátor, amelyben egy 1–10 fős családot irányítasz: házat építesz, berendezed, dolgozol, barátkozol, és a karakterek végigélik az életszakaszaikat. A műfaj és a hangulat a Virtual Families 2 családos, folyamatosan telő életét ötvözi a Sims 4 kényelmes építő- és szerkesztőfunkcióival.

- **Eredetiség:** saját név, saját karakterek, bútorok, felület és ikonok. Más játékból semmilyen grafika, modell, név, hang vagy felületelem nem kerülhet bele.
- **Platform:** asztali és mobil böngésző (Chrome, Safari, Edge), érintéssel és egérrel is.
- **Kimenet:** egyetlen HTML-fájlba buildelhető, ami telepítés nélkül megnyitható.
- **Kinézet:** a lehető legélethűbb 3D figurák (felnőtt arányok, valódi arcvonások), világos, meleg, otthonos színvilág.
- **Fő élmény:** minden testreszabható (karakter, ház, bútor, színek), a pénzkeresés könnyebb a megszokottnál, és állítható.

**Fő döntések, amelyek már megszülettek:**

| Téma | Döntés |
| --- | --- |
| Hangulatjelző | Kis lebegő szív a fej fölött, a hangulat szerint színezve; rákoppintva részletes ablak |
| Háztartás mérete | 1–10 fő |
| Életszakaszok | Újszülött, óvodás, kisiskolás, kamasz, ifjú felnőtt, felnőtt, idős; hosszuk szakaszonként állítható |
| Kezdés | Kész ház vagy üres telek, választható |
| Világ | Szomszédság más telkekkel és közösségi helyekkel |
| Pénz | Pénzszorzó (1×, 2×, 5×, 10×) és mellékes kereset hobbikból |
| Karakterek | Minden részből több alaptípus, utána csúszkás finomítás |

## Technológia és projektstruktúra

A projekt Vite + TypeScript + Three.js alapon készül, keretrendszer nélküli felülettel, és a végén egyetlen HTML-fájlba buildelődik.

| Terület | Választás | Miért |
| --- | --- | --- |
| Nyelv | TypeScript (strict) | A sok rendszer és adat típusokkal biztonságosabb |
| Build | Vite + vite-plugin-singlefile | Gyors fejlesztés, a kész játék egy HTML-fájl |
| 3D | Three.js (aktuális stabil verzió), GLTFLoader, DRACOLoader | Böngészőben fut, telefonon is |
| Felület | Sima TypeScript + CSS (DOM elemek a 3D vászon fölött) | Kevés függőség, könnyű módosítani |
| Útkeresés | Saját A\* a rácson | Egyszerű, gyors, a falakat és bútorokat ismeri |
| Mentés | IndexedDB (localStorage tartalék) | Nagyobb mentések is elférnek |
| Tesztek | Vitest a játéklogikára | Az igények, idő, pénz számítása ellenőrizhető |

**Mappastruktúra:**

```
everlife/
  index.html
  vite.config.ts
  CLAUDE.md
  src/
    main.ts              belépési pont, játékhurok
    core/                idő, eseménybusz, véletlen, mentés
    sim/                 igények, hangulat, életszakaszok, kapcsolatok, autonómia
    character/           3D figura, morph célok, haj, ruhák, animációk
    cas/                 karakterszerkesztő felület és logika
    world/               telek, rács, falak, padló, szomszédság
    build/               építő mód eszközei
    buy/                 bútorkatalógus, elhelyezés, színezés
    objects/             bútortípusok, interakciók
    careers/             munkák, iskola, hobbik, képességek, pénz
    ui/                  HUD, panelek, menük, ikonok
    data/                JSON adatok: bútorok, munkák, jellemvonások, házak
  public/assets/
    characters/          alap emberi modell (.glb) morph célokkal
    hair/ clothes/       frizurák és ruhák (.glb)
    furniture/           bútorok (.glb)
    animations/          mozgások (.glb)
  tests/
```

**3D eszközök (asset) szabályai:** csak saját készítésű vagy szabad licencű (CC0) modellek, a forrásukat és licencüket egy `public/assets/LICENSES.md` fájlban kell vezetni. Amíg nincs kész modell, minden rendszer egyszerű helyettesítő formákkal is működjön.

## Fejlesztési fázisok

A játék 10 fázisban készül; minden fázis végén a játék elindul és játszható, és csak akkor jöhet a következő, ha az átvételi feltételek teljesülnek.

1. **Alap és jelenet** – Vite + TS + Three.js projekt, kamera (forgatás, nagyítás, mozgatás ujjal és egérrel), napszakos fények, árnyékok, füves telek rácsa.
   - Átvétel: telefonon és gépen is 30+ FPS, a kamera gördülékeny, a build egy HTML-fájlt ad.
2. **Játékidő és alap figura** – játékóra (szünet, 1×, 2×, 3×), egy helyettesítő figura, amely a rácson útkereséssel sétál oda, ahová koppintasz.
   - Átvétel: a figura megkerüli az akadályokat, az idő gyorsítható és megállítható.
3. **Építés** – falak, ajtók, ablakok, padló és falszínek, tapéták, bontás, fal le/fel/kivágott nézet, szobák felismerése.
   - Átvétel: egy többszobás ház felépíthető, a figura csak ajtón megy át.
4. **Vásárlás és bútorok** – katalógus kategóriákkal, elhelyezés, forgatás, mozgatás, színezés, eladás, legalább 30 bútor.
   - Átvétel: érvénytelen helyre nem tehető bútor, a pénz helyesen változik.
5. **Igények, hangulat, interakciók** – 6 igény, hangulat és hangulatokok, szív a fej fölött, részletes ablak, bútorinterakciók, cselekvési sor, szabad akarat.
   - Átvétel: egy magára hagyott karakter 3 játéknapig ellátja magát.
6. **Élethű karakterek és karakterszerkesztő** – alap emberi modell morph célokkal, típusválasztás + csúszkák minden részhez, haj, ruhák, animációk.
   - Átvétel: 10 jól megkülönböztethető karakter készíthető, a beállítások mentődnek.
7. **Család, életszakaszok, kapcsolatok** – 1–10 fős háztartás, 7 életszakasz állítható hosszal, öröklődés, társas interakciók, párkapcsolat, gyerekvállalás.
   - Átvétel: egy újszülött felnő az összes szakaszon, a gyerek a szüleire hasonlít.
8. **Munka, iskola, hobbik, pénz** – karrierek szintekkel, iskola, 10 hobbi képességekkel, mellékes kereset, pénzszorzó.
   - Átvétel: egy karakter előléptetést kap, a hobbiból pénzt keres, a szorzó minden bevételre hat.
9. **Világ** – szomszédság több telekkel, szomszéd családok, látogatók, közösségi helyek (park, kávézó, edzőterem, könyvtár, bolt).
   - Átvétel: el lehet menni egy közösségi helyre és vissza, a szomszédok átjönnek.
10. **Mentés, beállítások, csiszolás** – több mentéshely, offline idő telése, beállítások, hangok, teljesítmény-optimalizálás, mobil finomhangolás.
    - Átvétel: bezárás után minden visszatölthető, a játék telefonon is akadás nélkül fut.

## Alaprendszerek

Az egész játék egy közös játékórára épül: minden rendszer játékpercekben számol, így a gyorsítás és az offline idő mindenre egyformán hat.

### Idő

- 1× sebességen 1 játékperc = 1 valós másodperc (egy nap kb. 24 perc). Sebességek: szünet, 1×, 2×, 3×, és egy „ugrás reggelig”, ha mindenki alszik.
- Hét napjai, hétvége (nincs munka, iskola), napszakok a fényekhez.
- **Offline idő (VF2-stílus):** a beállításokban kapcsolható. Bezárás után a visszatéréskor leegyszerűsített szimuláció fut le (legfeljebb 24 játékóra), és egy „Míg távol voltál” összefoglaló jelenik meg. Senki nem halhat meg és nem költözhet el offline.

### Igények

Hat igény, mindegyik 0–100 között, óránkénti csökkenéssel (a jellemvonások és az életszakasz módosítja):

| Igény | Alap csökkenés / játékóra | Mivel tölthető |
| --- | --- | --- |
| Éhség | 4 | Hűtő, főzés, étterem, kávézó |
| Energia | 3 (ébren) | Ágy, kanapén szundi |
| Higiénia | 2,5 | Zuhany, kád, mosdó |
| Mosdó | 6 | WC |
| Szórakozás | 3 | TV, számítógép, hobbik, játékok |
| Társaság | 2,5 | Beszélgetés, telefon, vendégek |

Az újszülött igényeit (etetés, pelenka, ringatás, alvás) a családtagok elégítik ki.

### Hangulat és a szív

- **Hangulatérték:** az igények súlyozott átlaga + a hangulatokok (pl. „+10 Finomat evett”, „−15 Rendetlen szoba”, „+20 Előléptették”), mindegyik lejárati idővel.
- **A szív:** kis, finoman lebegő 3D szív a fej fölött. Színe: zöld (jókedvű), sárga (unatkozik vagy rendben), narancs (fáradt, feszült), piros (rosszkedvű). Sürgős igénynél egy apró ikon jelenik meg mellette.
- **Részletes ablak (szívre koppintva):** igények sávjai, hangulatokok listája okokkal, kapcsolatok, munka és képességek, személyiség, életcél.

### Autonómia és cselekvések

- Minden karakternek van cselekvési sora (legfeljebb 6 elem), amely a képernyőn látszik és törölhető.
- **Szabad akarat** (be/ki, karakterenként is): ha üres a sor, a karakter a legsürgősebb igényére keres tárgyat, pontozással (igény mértéke, távolság, jellemvonások, kedvencek).
- Minden cselekvés fázisai: odasétálás → végrehajtás animációval → hatások (igény, képesség, pénz, hangulatok).

### Életszakaszok

| Szakasz | Alap hossz (játéknap) | Jellemzők |
| --- | --- | --- |
| Újszülött | 2 | Másoktól függ, kiságyban van |
| Óvodás | 4 | Játszik, óvodába jár, alapképességek |
| Kisiskolás | 7 | Iskola, házi feladat, hobbik kezdete |
| Kamasz | 7 | Középiskola, részmunkaidő, első szerelem |
| Ifjú felnőtt | 14 | Karrier, párkapcsolat, gyerekvállalás |
| Felnőtt | 14 | Előléptetések, család |
| Idős | 10 | Nyugdíj, unokák, lassabb mozgás |

- **Állítható hossz:** szakaszonként 1–60 nap, előbeállítások (Nagyon rövid, Rövid, Normál, Hosszú, Nagyon hosszú), öregedés kikapcsolása egész családra vagy karakterenként, kézi léptetés előre és vissza.
- Születésnap: ünnepi animáció, új szakasz, új jellemvonás választható (kisiskolás, kamasz, ifjú felnőtt korban).
- Az idős szakasz végén a beállítás dönt: a karakter „végtelen idős” marad, vagy méltóságteljesen búcsúzik (emlékképp a családfa őrzi).

### Család és kapcsolatok

- Háztartás: 1–10 fő, bármikor hozzáadható, szerkeszthető, költöztethető.
- Kapcsolat két karakter között: barátság (−100…100) és romántika (0…100), plusz családi viszony (szülő, gyerek, testvér, pár, nagyszülő).
- Társas interakciók kategóriákban (baráti, vicces, romántikus, családi, vitás), a kapcsolati szinthez és életszakaszhoz kötve. Romántikus interakció csak ifjú felnőtt kortól, kamaszok között csak ártatlan formában (kézfogás, bók).
- Gyerekvállalás párban (ifjú felnőtt vagy felnőtt), vagy örökbefogadás. A baba várandóság után (3 nap, állítható) születik, ha van hely (max. 10 fő).
- Családfa nézet.

## Karakterek

Az élethű kinézet egyetlen alap emberi 3D modellből indul, amelynek az arca és teste morph célokkal (shape key) alakítható. A típusválasztás egy előre beállított morph-kombinációt tölt be, a csúszkák pedig ezeket finomítják.

### 3D modell és eszközök

- **Alapmodell:** a MakeHuman ingyenes programmal (Blenderben az MPFB2 bővítménnyel) készül egy női és egy férfi alaptest, csontvázzal és morph célokkal, majd .glb formátumba exportálva. A licencet export előtt ellenőrizni kell, és be kell írni a LICENSES.md-be.
- **Morph célok (legalább):** arcszélesség, pofacsont, áll, állkapocs, homlok; szemméret, szemtávolság, szemdőlés; orrhossz, orrszélesség, orrhegy; szájszélesség, ajakvastagság; fülméret; testméret, izmok, zsír, váll, derék, csípő, mell, kar- és lábvastagság; életkor (gyerek → idős).
- **Haj és ruhák:** külön .glb modellek ugyanarra a csontvázra, futtatáskor felcsatolva. Színük anyagparaméterrel állítható.
- **Bőr:** fizikai alapú anyag (MeshPhysicalMaterial, áttűnésérzet), bőrtónus színszorzóval, plusz rétegek (szeplő, anyajegy, pír, ráncok) átlátszó textúrákkal.
- **Animációk:** séta, futás, állás, ülés, fekvés, alvás, evés, főzés, zuhanyzás, beszélgetés, nevetés, ölelés, integetés, ringatás, festés, gitározás. Forrás: szabad licencű (CC0) animációcsomag vagy saját készítés, a csontvázra átcélozva (retarget).
- **Arcmimika:** pislogás, mosoly, szomorú, dühös, meglepett arc morph célokkal, a hangulathoz kötve.
- **Helyettesítő:** amíg az alapmodell nincs kész, egy egyszerű, felnőtt arányú kódból épített figura használható ugyanazzal a felülettel.
- **Teljesítmény:** karakterenként legfeljebb kb. 30 ezer háromszög, távoli karakternél egyszerűbb változat (LOD), a textúrák legfeljebb 1024 px.

### Karakterszerkesztő

Minden résznél előbb egy alaptípust választasz, aztán csúszkákkal finomítod. Minden rész mellett van „Alaphelyzet” (vissza a típushoz) és „Véletlen” gomb.

| Rész | Alaptípusok | Csúszkák |
| --- | --- | --- |
| Arc | 8–10 arcforma (kerek, ovális, szögletes, szív, hosszúkás…) | Szélesség, pofacsont, áll, állkapocs, homlok |
| Szem | Mandula, kerek, keskeny, lefelé ívelő… | Méret, távolság, dőlés, szín |
| Orr, száj, fül, szemöldök | Részenként 5–8 típus | Méret, szélesség, magasság, dőlés |
| Bőr | 12+ alap bőrtónus | Világosság, árnyalat (meleg–hideg), szeplő, anyajegy, pír, ráncok |
| Haj | 25+ frizura (rövid, közepes, hosszú, göndör, összefogott, kopasz) | Hossz, dússág, szín, melír, ombré, kétszínű |
| Arcszőrzet | Szakáll- és bajusztípusok | Hossz, sűrűség, szín |
| Test | Vékony, sportos, átlagos, izmos, telt | Magasság, váll, derék, csípő, kar, láb |
| Smink és kiegészítők | Szemüveg, ékszer, kalap, táska, tetoválás | Szín, erősség |

- **Ruhák:** külön szett minden alkalomra (hétköznapi, munka, sport, alvás, ünnepi, fürdőruha), minden darab szabadon színezhető. A karakter magától átöltözik, ha kell.
- **Személyiség:** 3 jellemvonás (pl. vidám, lusta, ambiciózus, rendmániás, kreatív, félénk, romantikus, hirtelen haragú, családcentrikus), életcél jutalommal, kedvencek (szín, étel, zene, hobbi) és amit nem szeret.
- **Egyéb:** hangszín (a figurák kitalált nyelven „beszélnek”), járásmód, családi kapcsolatok megadása.
- **Öröklődés:** a gyerek morph értékei a két szülő értékeinek véletlen súlyozású keveréke kis véletlen eltéréssel; haj-, szem- és bőrszín hasonlóan. Utólag szerkeszthető.
- **Élethelyzetek a kinézetben:** az életkor morph automatikusan változik a szakaszokkal (idős korban őszülő haj, ráncok), de a játékos felülírhatja.
- **Szerkesztő nézet:** saját stúdióháttér jó fényekkel, a karakter ujjal forgatható, az arc részeinél a kamera automatikusan ráközelít.

## Ház, építés és bútorok

Új játéknál a játékos kész házat vagy üres telket választ; utána Építés és Vásárlás módban mindent átalakíthat.

### Telek és rács

- A telek négyzetrács, 1 cella = 1 méter. Telekméretek: kicsi (20×20), közepes (30×30), nagy (40×40).
- Falak a cellák határalé élein állnak; bútorok cellákat foglalnak, 90 fokos forgatással. Egy kapcsolóval félcellás finom elhelyezés és 45 fokos forgatás is lehetséges.
- Szintek: földszint + 1 emelet (később bővíthető), lépcsővel.

### Kész házak

Legalább 5 saját tervezésű ház, berendezve:

| Ház | Méret | Stílus | Ár (1× szorzónál) |
| --- | --- | --- | --- |
| Kezdő lakás | 1 háló, 1 fürdő | Modern, egyszerű | 15 000 |
| Kertes ház | 2 háló, 1 fürdő | Vidéki, fa | 30 000 |
| Családi ház | 3 háló, 2 fürdő | Klasszikus | 50 000 |
| Nagy családi ház | 5 háló, 3 fürdő, emelet | Modern | 90 000 |
| Villa | 6 háló, medence | Luxus | 150 000 |

Kezdő pénz: 40 000 (a szorzótól független). Üres teleknél a teljes összeg építésre mehet. A házak JSON-ban vannak leírva (`src/data/houses/*.json`), így könnyen bővíthetők.

### Építő mód

- **Falak:** húzással vagy két koppintással rajzolható, egyenes és 45 fokos. „Szoba” eszköz: téglalapot húzva négy falat tesz le.
- **Ajtók és ablakok:** több típus, falra kattintva; az ajtón át lehet menni, az ablakon nem.
- **Felületek:** padló (parketta, csempe, szőnyegpadló, márvány, beton) és fal (sima, csíkos, mintás, tégla, fa burkolat), mindegyik bármilyen színre. Egy cellára, egy falra vagy egész szobára (kitöltés).
- **Tető:** automatikus tető a külső falakra, típus és szín választható; nézetben elrejthető.
- **Kert:** fű, ösvény, kerítés, fák, bokrok, virágok.
- **Falak nézete:** fel, kivágott (a kamerához közelebbi falak alacsonyak), le.
- **Bontás, visszavonás és újra:** legalább 50 lépés vissza.
- **Szobák felismerése:** a falakkal körülzárt területek szobává válnak; ez kell a hangulatokokhoz (pl. szép szoba, rendetlen szoba) és a szobás színezéshez.

### Vásárlás mód

- **Katalógus kategóriák:** Hálószoba, Konyha, Fürdő, Nappali, Étkező, Gyerekszoba, Hobbi, Dekoráció, Világítás, Kert. Kereső és ár szerinti szűrés.
- **Elhelyezés:** a bútor kísérteties előnézete követi az ujjat vagy egeret; pirosan jelez, ha ütközik. Gombok: Forgat, Lerak, Mégse.
- **Meglévő bútor:** mozgatás, forgatás, szín- és anyagváltás (minden bútornak 1–3 színezhető része van, pl. váz és kárpit), másolás, eladás 80%-os áron.
- **Bútortípusok:** minden bútor JSON-ban: név, kategória, ár, méret cellákban, modellfájl, színezhető részek, használati pontok (hova áll, ül vagy fekszik a karakter), interakciók, szépségérték.
- **Első készlet (min. 30):** franciaagy, egyszemélyes ágy, kiságy, gardrób, éjjeliszekrény, hűtő, tűzhely, konyhapult, mosogató, mikró, étkezőasztal, szék, kanapé, fotel, dohányzóasztal, TV, könyvespolc, WC, zuhany, kád, mosdó, tükör, íróasztal számítógéppel, festőállvány, gitár, zongora, futópad, játékláda, zöldségágyás, állólámpa, mennyezeti lámpa, szobanövény, szőnyeg, falikép.
- **Modellek:** saját készítés vagy CC0 bútorcsomag; egységes, meleg, élethű stílusban, fizikai alapú anyagokkal.

## Munka, iskola, hobbik és pénz

A pénzkeresés alapból könnyebb a megszokottnál: az alapértelmezett pénzszorzó 2×, és minden hobbiból lehet mellékesen keresni.

### Pénz

- Pénznem: saját kitalált név (pl. „krajcár”), saját ikonnal.
- **Pénzszorzó:** 1×, 2× (alap), 5×, 10×. Minden bevételre hat (fizetés, hobbi, eladás), a kiadásokra nem.
- **Számlák:** hetente, a ház és a bútorok értékének 1%-a; beállításban kikapcsolható.
- **Könnyítések:** „Ajándék pénz” gomb a beállításokban (+10 000), és „Ingyen építés” kapcsoló.

### Karrierek

Minden karrier 10 szintes; a teljesítmény a munkába érkezéskori hangulattól és a karrierhez tartozó képességtől függ, 100%-nál előléptetés jár.

| Karrier | Munkaidő | Kezdő órabér (1×) | Kulcsképesség |
| --- | --- | --- | --- |
| Irodai munka | 9–17, H–P | 25 | Logika |
| Szakács | 11–19, Sze–V | 22 | Főzés |
| Ápoló / orvos | 7–15, H–P | 28 | Logika |
| Programozó | 10–18, H–P | 30 | Programozás |
| Tanár | 8–16, H–P | 24 | Karizma |
| Művész | 12–18, K–Szo | 20 | Festés |
| Zenész | 18–24, Cs–V | 20 | Zene |
| Sportoló | 8–14, H–Szo | 24 | Fitnesz |
| Kertész | 7–13, H–P | 20 | Kertészet |
| Üzletember | 9–18, H–P | 32 | Karizma |

- Szintenként az órabér kb. 25%-kal nő.
- Munka közben a karakter „elmegy” (kis autó, majd eltűnik a telekről); hazatéréskor összefoglaló a napról.
- Kamaszoknak részmunkaidős állások (bolti eladó, étterem, bébiszitter), hétvégén vagy iskola után.
- Idősek nyugdíjba vonulhatnak napi nyugdíjjal.
- Otthoni munka: programozó, művész és üzletember karrier választható otthonról is, számítógépnél végezve.

### Óvoda és iskola

- Óvodás: 8–12 (opcionális), alapképességek fejlődnek.
- Kisiskolás és kamasz: 8–14, H–P, osztályzat (1–5), amelyet a hangulat és a házi feladat befolyásol. Jó jegyek jutalmat adnak, kamasznál jobb karrierkezdést.

### Hobbik és képességek

Minden képesség 0–10 szint; magasabb szinten jobb minőségű termék, több pénz.

| Hobbi | Tárgy | Mivel lehet keresni |
| --- | --- | --- |
| Főzés | Tűzhely | Jobb étel, étel eladása piacon |
| Sütés | Sütő | Torta, sütemény eladása |
| Festés | Festőállvány | Képek eladása vagy kiakasztása |
| Kertészkedés | Zöldségágyás | Termés eladása, saját főzéshez |
| Zene | Gitár, zongora | Fellépés a parkban, dalírás |
| Sport | Futópad, edzőterem | Edzői órák, verseny |
| Olvasás, írás | Könyvespolc, számítógép | Könyvírás, jogdíj |
| Programozás | Számítógép | Szabadúszó megbízások, játékírás |
| Fotózás | Fényképezőgép | Fotók eladása |
| Horgászás | Tó a parkban | Hal eladása, főzés |

- Kiegészítő képességek: logika, karizma (társas interakciókból).
- A képességek gyorsabban nőnek, ha a hobbi kedvenc vagy a jellemvonás illik hozzá (pl. kreatív → festés).

## Világ

A család egy kis szomszédságban él, ahol több lakótelek és közösségi hely van; egyszerre mindig csak egy telek töltődik be, így telefonon is gyors marad.

- **Térképnézet:** a szomszédság felülnézeti térképe a telkekkel. Innen lehet telket választani, költözni, vagy elmenni valahova.
- **Lakótelkek:** 6–8 telek, ebből 4–5-ön előre elkészített szomszéd családok laknak (saját nevekkel, kinézettel, személyiséggel). Bármelyik szomszéd család játszhatóvá tehető.
- **Közösségi helyek:** park (játszótér, tó horgászáshoz, színpad fellépéshez), kávézó, edzőterem, könyvtár, bolt (étel és hobbikellékek vásárlása, termékek eladása).
- **Elmenés:** egy vagy több családtag elmehet egy helyre; ott ugyanúgy irányíthatók. Az otthon maradtak egyszerűsített módon élnek tovább, és hazatéréskor összefoglaló jelenik meg.
- **Szomszédok élete:** a nem játszott családok leegyszerűsítve élnek (öregednek, munkába járnak, gyereket vállalnak); ez a beállításokban kikapcsolható.
- **Látogatók:** a szomszédok néha becsengetnek (üdvözlő sütemény, baráti látogatás). Telefonon meg lehet hívni bárkit, vagy bulit lehet rendezni.
- **Események:** véletlenszerű kis események (elromlott készülék, ajándék, versenyfelhívás), amelyek a beállításokban ritkíthatók vagy kikapcsolhatók.

## Felület és kezelés

A felület saját tervezésű: világos, lekerekített panelek meleg kiemelő színnel, és minden gomb elég nagy az ujjal való koppintáshoz (min. 44 px).

### Képernyő felépítése

- **Felső sáv:** pénz, nap és óra, sebességgombok, beállítások.
- **Alsó sáv (Élet módban):** a családtagok portréi (a szív színével keretezve); a kiválasztott karakter igényszávjai és cselekvési sora.
- **Módváltó:** Élet, Építés, Vásárlás, Család, Térkép.
- **Panelek:** telefonon alulról felcsúszó lap, gépen oldalsó panel.
- **Kör alakú menü:** tárgyra vagy karakterre koppintva a lehetséges cselekvésekkel; kategóriák (pl. Baráti, Vicces, Romántikus) almenüvel.
- **Értesítések:** kis buboréküzenetek a képernyő sarkában (előléptetés, születésnap, látogató).

### Kezelés

| Művelet | Érintés | Egér és billentyűzet |
| --- | --- | --- |
| Kamera forgatása | Egy ujjal húzás | Jobb gomb húzás, Q / E |
| Nagyítás | Két ujjas csípés | Görgő |
| Kamera mozgatása | Két ujjas húzás | Középső gomb vagy W A S D |
| Kiválasztás, menü | Koppintás | Bal kattintás |
| Bútor forgatása | Forgat gomb | R vagy , / . |
| Visszavonás | Visszavon gomb | Ctrl+Z / Ctrl+Y |
| Sebesség | Gombok fent | Szóköz (szünet), 1 / 2 / 3 |

- Koppintás és húzás megkülönböztetése: 8 px elmozdulás alatt koppintás.
- Követő kamera: a kiválasztott karakter követhető egy gombbal.
- Teljesítményszintek a beállításokban (alacsony, közepes, magas): árnyékok, élsimítás, felbontás.
- Akadálymentesség: szövegméret állítható, a szív mellett a hangulat ikonnal is jelezve (nem csak színnel), animációk csökkentése a rendszerbeállítás szerint.
- Nyelv: magyar, minden szöveg egy központi fájlban (`src/data/strings.hu.json`), hogy később fordítható legyen.

## Mentés és beállítások

A játék magától ment, és bármikor ott folytatható, ahol abbahagytad.

### Mentés

- **Automatikus mentés:** 60 valós másodpercenként, módváltáskor, és amikor a lap háttérbe kerül.
- **Mentéshelyek:** 5 külön játék, mindegyiknél a család neve, a nap és egy kis előnézeti kép.
- **Tárolás:** IndexedDB; ha nem elérhető, localStorage; ha egyik sem, a játék mentés nélkül fut, és ezt jelzi.
- **Exportálás és importálás:** a mentés egy szöveges kódként másolható és visszailleszthető, így gép és telefon között is átvihető.
- **Verziószám:** minden mentésben van egy `saveVersion`; új verziónál egy átalakító függvény frissíti a régi mentést, így semmi nem vész el.
- **Galéria:** a karakterek és a házak külön is elmenthetők, és más játékban betölthetők.

### Beállítások

| Csoport | Beállítások |
| --- | --- |
| Játékmenet | Pénzszorzó; számlák be/ki; ingyen építés; ajándék pénz; szabad akarat (mindenkire / karakterenként); véletlen események gyakorisága |
| Életszakaszok | Öregedés be/ki; szakaszonkénti hossz (1–60 nap); előbeállítások; mi történik az idős szakasz végén; várandósság hossza |
| Idő | Offline idő telése be/ki; legnagyobb offline idő; nap hossza |
| Világ | Szomszédok öregednek és élnek be/ki; látogatók gyakorisága |
| Grafika | Minőség (alacsony, közepes, magas); árnyékok; felbontás; falak alapnézete |
| Hang | Fő hangerő, zene, effektek, karakterhangok |
| Kezelés | Kamera érzékenység; fordított forgatás; szövegméret |
| Adatok | Mentés most; exportálás; importálás; új játék (megerősítéssel) |

- Minden beállítás a mentéssel együtt tárolódik, a grafika és a hang külön is (eszközenként).

## Adatmodell

A játék teljes állapota egy sima, JSON-ná alakítható `GameState` objektum; a 3D jelenet ebből épül fel, így a mentés egyszerű és megbízható. Az alábbi típusok a kiindulási pontot adják; Claude Code bővítheti őket, de a kulcsokat ne nevezze át (mentések kompatibilitása miatt).

```ts
type ID = string;

interface GameState {
  saveVersion: number;
  time: { minute: number; day: number; speed: 0 | 1 | 2 | 3 };
  money: number;
  settings: Settings;
  householdId: ID;                 // az éppen játszott háztartás
  households: Record<ID, Household>;
  sims: Record<ID, Sim>;
  lots: Record<ID, Lot>;
  relationships: Record<string, Relationship>; // kulcs: "simA|simB" ABC-sorrendben
  lastRealTime: number;            // offline időhöz (ms)
}

interface Household { id: ID; name: string; memberIds: ID[]; lotId: ID | null; funds: number; }

type LifeStage = 'ujszulott' | 'ovodas' | 'kisiskolas' | 'kamasz' | 'ifjuFelnott' | 'felnott' | 'idos';
type NeedKey = 'ehseg' | 'energia' | 'higienia' | 'mosdo' | 'szorakozas' | 'tarsasag';

interface Sim {
  id: ID; firstName: string; lastName: string;
  stage: LifeStage; daysInStage: number; agingEnabled: boolean;
  appearance: Appearance;
  traits: string[];                // max. 3 jellemvonás-azonosító
  aspiration: string; favorites: Favorites;
  needs: Record<NeedKey, number>;  // 0..100
  moodlets: Moodlet[];
  skills: Record<string, { level: number; xp: number }>;
  career: CareerState | null;
  school: { grade: number; performance: number } | null;
  position: { lotId: ID | null; x: number; z: number; floor: number; rotY: number };
  queue: QueuedAction[]; freeWill: boolean;
  parentIds: ID[]; partnerId: ID | null;
  pregnancy: { daysLeft: number; otherParentId: ID } | null;
}

interface Appearance {
  baseBody: 'female' | 'male';
  presets: { face: string; eyes: string; nose: string; mouth: string; ears: string; brows: string; body: string };
  morphs: Record<string, number>;  // csúszkák: -1..1, a preset értékéhez képest
  skin: { tone: string; lightness: number; warmth: number; freckles: number; moles: number; blush: number; wrinkles: number };
  eyeColor: string;
  hair: { style: string; color: string; color2?: string; mode: 'egyszinu' | 'melir' | 'ombre' | 'ketszinu'; length: number; volume: number };
  facialHair?: { style: string; color: string; length: number; density: number };
  height: number;                  // 0.9..1.1 szorzó
  outfits: Record<'hetkoznapi' | 'munka' | 'sport' | 'alvas' | 'unnepi' | 'furdo', Outfit>;
  accessories: { id: string; color: string }[];
  voice: number; walkStyle: string;
}

interface Outfit { items: { id: string; colors: string[] }[] }
interface Moodlet { id: string; value: number; expiresAtMinute: number; reason: string }
interface CareerState { careerId: string; level: number; performance: number; workFromHome: boolean }
interface Relationship { friendship: number; romance: number; family?: 'szulo' | 'gyerek' | 'testver' | 'par' | 'nagyszulo' | 'unoka' }
interface QueuedAction { id: ID; actionId: string; targetObjectId?: ID; targetSimId?: ID; phase: 'walk' | 'do' | 'done'; progress: number }

interface Lot {
  id: ID; name: string; type: 'lakas' | 'park' | 'kavezo' | 'edzoterem' | 'konyvtar' | 'bolt';
  size: { w: number; d: number };
  floors: Floor[];                 // szintenként
  objects: Record<ID, PlacedObject>;
  roof: { style: string; color: string } | null;
}

interface Floor {
  tiles: (TileSurface | null)[];   // w*d, null = fű vagy semmi
  walls: Record<string, Wall>;     // kulcs: "h:x,z" vagy "v:x,z" (cellaélek)
}
interface TileSurface { pattern: string; color: string }
interface Wall { kind: 'fal' | 'ajto' | 'ablak'; variant: string; colorA: string; colorB: string; patternA: string; patternB: string }
interface PlacedObject { id: ID; defId: string; x: number; z: number; floor: number; rot: number; colors: string[]; state?: Record<string, unknown> }
```

**Statikus adatok (JSON, `src/data/`):** `objects.json` (bútortípusok és interakcióik), `actions.json` (cselekvések hatásai), `traits.json`, `aspirations.json`, `careers.json`, `skills.json`, `moodlets.json`, `presets/*.json` (arc-, test-, haj-típusok morph értékei), `houses/*.json`, `neighborhood.json`, `strings.hu.json`.

## Útmutató Claude Code-hoz

A tervet Claude Code-ban fázisonként, egyenként kell kiadni: egy fázis = egy munkamenet, és a következő csak akkor jön, ha az előző átvételi feltételei teljesültek.

### Előkészítés

1. Exportáld ezt a dokumentumot Markdownként, és mentsd el egy üres projektmappába `docs/TERV.md` néven.
2. Hozd létre a mappa gyökerében a `CLAUDE.md` fájlt az alábbi tartalommal.
3. Indítsd el a Claude Code-ot ebben a mappában, és add ki az 1. fázis promptját.
4. Minden fázis végén próbáld ki a játékot (`npm run dev`), és készíts git commitot, hogy vissza tudj lépni, ha valami elromlik.

### CLAUDE.md tartalma

```markdown
# Everlife – böngészős 3D életszimulátor

A teljes terv: docs/TERV.md. Minden munka előtt olvasd el a vonatkozó részt.

## Szabályok
- Eredeti játék: más játékokból (Sims, Virtual Families stb.) semmilyen grafika,
  modell, név, ikon, hang vagy felületelem nem kerülhet bele.
- Csak saját készítésű vagy CC0 licencű asset; mindet vezesd public/assets/LICENSES.md-ben.
- Vite + TypeScript (strict) + Three.js; felület sima TS + CSS, keretrendszer nélkül.
- A játékállapot egy JSON-ná alakítható GameState (TERV.md: Adatmodell).
  A 3D jelenet csak megjeleníti, nem tárol állapotot.
- Minden játéklogika játékpercekben számol, a közös órát használva.
- Minden szöveg magyarul, a src/data/strings.hu.json fájlból.
- Statikus adatok (bútorok, munkák, jellemvonások…) JSON-ban, src/data/ alatt.
- Mobil az első: érintés, min. 44 px-es gombok, 30+ FPS közepes telefonon.
- Mentési kulcsokat ne nevezz át; ha a struktúra változik, növeld a saveVersiont
  és írj átalakítót.
- Játéklogikához írj Vitest teszteket (idő, igények, pénz, öregedés, útkeresés).
- A `npm run build` egyetlen HTML-fájlt adjon (vite-plugin-singlefile);
  a nagy modelleket a dist mellé is lehet tenni, ha nem férnek bele.
- Ha egy asset hiányzik, használj helyettesítő formát, és jegyezd fel a TODO.md-be.

## Parancsok
- npm run dev | npm run build | npm test
```

### Promptok fázisonként

Minden prompt ugyanazzal a mintával indul; csak a fázis száma változik:

```text
Olvasd el a CLAUDE.md-t és a docs/TERV.md „Fejlesztési fázisok” részét, valamint
a(z) [N]. fázishoz tartozó részletes fejezeteket. Készíts először egy rövid tervet a(z)
[N]. fázisról (fájlok, lépések), majd valósítsd meg. A végén futtasd a teszteket és
a buildet, ellenőrizd az átvételi feltételeket egyenként, és írd le, mi kész és mi
maradt a TODO.md-ben.
```

| Fázis | Mit említs meg külön a promptban |
| --- | --- |
| 1. Alap és jelenet | Kamera ujjal és egérrel, napszakos fények, singlefile build működjön |
| 2. Idő és figura | A\* 8 irányban, falak és bútorok kikerülése, tesztek az útkeresésre |
| 3. Építés | Cellaéles falak, szobafelismerés, visszavonás 50 lépésig |
| 4. Vásárlás | 30 bútor JSON-ban, helyettesítő modellekkel, ha nincs .glb |
| 5. Igények és szív | 3 napos autonómia-teszt gyorsított szimulációval |
| 6. Karakterek | Morph célok a .glb-ből, preset + csúszka rendszer, stúdiónézet |
| 7. Család és életszakaszok | Állítható szakaszhosszak, öröklődés, 10 fős korlát |
| 8. Munka és hobbik | Pénzszorzó minden bevételen, 10 karrier, 10 hobbi |
| 9. Világ | Térképnézet, egyszerre egy telek betöltve, szomszédok egyszerűsített élete |
| 10. Csiszolás | Offline idő, mentéshelyek, export/import, teljesítményszintek |

### Tippek

- **Modell:** a nagyobb fázisokhoz (3, 5, 6, 7) Opus ajánlott; a kisebb javításokhoz elég a Sonnet.
- **Eszközök (assetek):** a 6. fázis előtt készítsd el a MakeHuman alapmodelleket, és tedd őket a `public/assets/characters/` mappába. Amíg nincsenek meg, a játék helyettesítő figurával is halad.
- **Új ötlet menet közben:** írd be előbb ebbe a dokumentumba (vagy a `docs/TERV.md`-be), és csak utána kérd Claude Code-t, hogy valósítsa meg.
- **Ha elakad:** kérd meg, hogy írja le, mi nem működik, és javasoljon 2–3 megoldást, mielőtt hozzányúl a kódhoz.
