import type { Pose } from '../core/types';

/** Beszélgetési témák. A mondatokat | választja el, felváltva mondják (az első a kezdeményezőé). {n} = a másik keresztneve. */
export type TalkGroup = 'Beszélgetés' | 'Vicces' | 'Kedves' | 'Hit' | 'Romantikus' | 'Családi' | 'Vitás' | 'Baba';
export interface TalkTopic {
  id: string; label: string; verb: string; group: TalkGroup; dur: number; anim: Pose; other: Pose; friend: number; romance?: number; social: number; fun?: number;
  minF?: number; minR?: number; auto?: number; romantic?: boolean; partnerOnly?: boolean; notPartner?: boolean; familyOnly?: boolean; priestOnly?: boolean; special?: string;
  /** csak ha mindketten legalább kamaszok */ grown?: boolean; /** csak iskolásnak mondható */ kidOnly?: boolean; /** jellemvonás vagy hobbi, akinek ez különösen tetszik */ likes?: string[];
  mood?: { id: string; value: number; hours: number; reason: string }; talks: string[]; /** a másik válasza, ha nem fogadja jól */ no?: string[];
}
const t = (id: string, label: string, verb: string, group: TalkGroup, o: Partial<TalkTopic>, talks: string[], no?: string[]): TalkTopic => ({ id, label, verb, group, no, dur: 16, anim: 'beszel', other: 'hallgat', friend: 5, social: 24, ...o, talks });

export const TALK: TalkTopic[] = [
  // ---- beszélgetés ----
  t('beszelgetes', 'Hogy vagy?', 'Beszélget', 'Beszélgetés', { friend: 6, social: 28, auto: 4 }, [
    'Szia, {n}! Hogy telt a napod?|Egész jól, köszönöm. És a tiéd?|Nyugisan. Jó most itt lenni veled.|Szerintem is.',
    'Na, mesélj! Mi újság veled?|Semmi különös, csak rohan az idő.|Nálam is. Legalább mi beszélgetünk egy kicsit.|Ez mindig feltölt.',
    '{n}, minden rendben? Olyan elgondolkodó vagy.|Csak elkalandoztam. Jól vagyok.|Ha kell valami, szólj nyugodtan!|Tudom. Köszönöm, hogy figyelsz rám.',
    'Aludtál jól?|Mint a bunda! Te?|Kicsit forgolódtam, de már ébren vagyok.|Egy kávé majd segít.']),
  t('t_idojaras', 'Az időjárásról', 'Az időjárásról beszélget', 'Beszélgetés', { friend: 4, social: 20, auto: 3, dur: 12, likes: ['kerteszkedes', 'termeszet'] }, [
    'Nézd, milyen szép idő van ma!|Tényleg, kár lenne bent ülni.|Sétálhatnánk egyet később.|Benne vagyok!',
    'Szerinted esni fog?|A térdem szerint igen.|A te térded pontosabb, mint a tévé.|Évek óta nem tévedett!',
    'Olyan jó illata van ilyenkor a levegőnek.|Szeretem ezt az évszakot.|Én is. Ilyenkor minden szebb.|Főleg jó társaságban.',
    'Kabát kell ma, vagy elég egy pulóver?|Hagymásan öltözz, úgy biztos a biztos.|Anyukám is mindig ezt mondta.|Az anyukáknak mindig igazuk van.']),
  t('t_munka', 'Munka és tervek', 'A munkáról mesél', 'Beszélgetés', { grown: true, auto: 1, likes: ['ambiciozus'] }, [
    'Ma annyi dolgom volt, hogy ebédelni is elfelejtettem.|Hű, pihenj egy kicsit!|Ez a beszélgetés már pihenés.|Akkor ülj le, és meséld el!',
    'Szeretnék valami újba fogni.|Mibe? Kíváncsi vagyok.|Még csak tervezgetem, de izgalmas.|Menni fog, én hiszek benned.',
    'Te mit csinálnál, ha nem kellene dolgozni?|Kertet gondoznék, és sokat olvasnék.|Én utaznék. De néha haza is jönnék.|Akkor majd nálam pihensz meg.']),
  t('t_iskola', 'Az iskoláról', 'Az iskoláról beszélget', 'Beszélgetés', { kidOnly: true, auto: 3, likes: ['okos'] }, [
    'Milyen volt az iskolában?|Volt egy nehéz dolgozat.|És hogy sikerült?|Szerintem egész jól!',
    'Mi a kedvenc tantárgyad?|A rajz! Meg a nagyszünet.|A nagyszünet nekem is az volt.|Látod, abban ötös vagyok.']),
  t('t_hobbi', 'Hobbikról', 'A hobbijáról mesél', 'Beszélgetés', { friend: 6, fun: 6, auto: 3, likes: ['festes', 'kreativ'] }, [
    'Mostanában megint van időm a hobbimra.|Az nagyon kell az embernek!|Neked mi az, ami kikapcsol?|A zene. Amikor szól, minden megáll.',
    'Megtanítanál arra, amiben olyan ügyes vagy?|Szívesen! De türelem kell hozzá.|Türelmem van, tehetségem majd lesz.|Ez a jó hozzáállás!',
    'Kipróbáltam valami újat a hétvégén.|És milyen volt?|Borzalmasan ment, de nagyon élveztem.|Pont ez a lényeg!']),
  t('t_etel', 'Ételekről', 'Ételekről beszélget', 'Beszélgetés', { friend: 5, fun: 4, auto: 2, likes: ['fozes', 'inyenc'] }, [
    'Mit ennél most a legszívesebben?|Egy jó húslevest, sok zöldséggel.|Házi tésztával!|Ne mondd, mert megéhezem.',
    'Van egy új receptem.|Ugye nem titkos?|Neked elárulom: a vaj sosem elég.|Ezt sejtettem!',
    'A nagymamám lekvárja volt a legfinomabb.|A házi lekvárnál nincs is jobb.|Friss kenyérrel…|Jaj, most már nekem is kell!']),
  t('t_csalad', 'A családról', 'A családjáról mesél', 'Beszélgetés', { friend: 7, auto: 2, likes: ['csaladcentrikus'] }, [
    'Olyan jó, amikor együtt van a család.|Az a legfontosabb a világon.|Többet kellene közösen vacsorázni.|Vasárnaponként kezdhetnénk.',
    'Kire hasonlítasz jobban, anyukádra vagy apukádra?|A makacsságom apué, a szívem anyué.|Szép örökség mindkettő.|Igen, hálás vagyok értük.',
    'Találtam egy régi családi fényképet.|Ki van rajta?|Mindenki, és mindenki nevet.|Azt be kell keretezni!']),
  t('t_emlek', 'Régi emlékek', 'Régi emlékeket idéz fel', 'Beszélgetés', { friend: 8, minF: 20, auto: 2 }, [
    'Emlékszel, amikor eltévedtünk?|Te mondtad, hogy tudod az utat!|Tudtam is, csak egy másikat.|Életem legjobb sétája volt.',
    'Gyerekkoromban azt hittem, a Hold követ minket.|Én ma is ezt hiszem.|Akkor jó, hogy nem csak én.|Ő is szeret velünk lenni.',
    'Milyen régen ismerjük már egymást…|Nekem olyan, mintha tegnap lett volna.|Sokat nevettünk azóta.|És még sokat fogunk.']),
  t('t_alom', 'Álmokról, vágyakról', 'A vágyairól mesél', 'Beszélgetés', { friend: 8, minF: 15, auto: 1, likes: ['romantikus', 'kreativ'] }, [
    'Ha bárhová mehetnél, hová mennél?|A tengerhez. És te?|Egy kis hegyi házba, kandallóval.|Akkor felváltva látogatjuk egymást!',
    'Van egy nagy álmom, de senkinek nem mondtam még.|Nekem elmondhatod.|Szeretnék valami maradandót létrehozni.|Ez gyönyörű. Segítek, ha tudok.',
    'Szerinted milyen lesz az életünk tíz év múlva?|Remélem, ugyanilyen, csak több sütivel.|Az jó terv!|A jó tervek egyszerűek.']),
  t('t_allat', 'Állatokról', 'Az állatokról beszélget', 'Beszélgetés', { friend: 5, fun: 5, auto: 1, likes: ['termeszet'] }, [
    'Láttam ma egy sünit a kertben!|Jaj, de aranyos! Megijedt?|Összegömbölyödött, aztán továbbsétált.|Biztos sietett haza.',
    'Te kutyás vagy vagy cicás?|Mindkettő! Nem lehet választani.|Bölcs válasz.|A cicám is ezt szokta mondani.',
    'A madarak ma nagyon korán kezdték.|Nekem tetszik, olyan, mint egy koncert.|Hajnali négykor?|Jó, az első sor kicsit hangos.']),
  t('t_film', 'Filmek és könyvek', 'Filmekről, könyvekről beszélget', 'Beszélgetés', { friend: 5, fun: 6, auto: 2, likes: ['iras', 'okos'] }, [
    'Olvastál mostanában valami jót?|Igen, le sem tudtam tenni!|Majd kölcsönadod?|Ha megígéred, hogy nem hajtod be a sarkát.',
    'Tegnap láttam egy filmet, és végigsírtam.|Szomorú volt?|Nem, boldog! Az a legrosszabb.|Hozok zsebkendőt legközelebb.',
    'A könyv vagy a film?|Mindig a könyv.|Mert ott te vagy a rendező.|És a szereplők is úgy néznek ki, ahogy én akarom.']),
  t('t_kert', 'A kertről', 'A kertről beszélget', 'Beszélgetés', { friend: 5, auto: 0, likes: ['kerteszkedes', 'termeszet'] }, [
    'Kihajtott a paradicsom!|De jó! Naponta beszélsz hozzájuk?|Persze, ettől nőnek.|Akkor én is köszönök majd nekik.',
    'Milyen virágot ültessünk?|Levendulát! Az illata miatt.|És szeretik a méhek is.|Akkor eldőlt.']),
  t('t_utazas', 'Utazásokról', 'Utazásról mesél', 'Beszélgetés', { friend: 6, fun: 6, auto: 1, likes: ['aktiv'] }, [
    'Hol nyaraltál a legjobbat?|Egy tóparton, ahol semmi nem volt.|Semmi?|Csak csend, víz és szúnyogok.',
    'Egyszer elmennék vonattal, jegy nélkül, bárhová.|Jegy nélkül messze nem jutsz.|Úgy értem, cél nélkül!|Az más! Mikor indulunk?']),
  t('t_hir', 'Hírek, pletykák', 'A legújabb hírekről mesél', 'Beszélgetés', { friend: 4, fun: 8, auto: 1, dur: 12, likes: ['baratsagos'] }, [
    'Hallottad, mi történt a szomszédban?|Nem! Mondd gyorsan!|Pirosra festették a kaput.|Végre valami izgalom!',
    'Állítólag új pékség nyílik a sarkon.|Ez életem legjobb híre.|Reggel elsők leszünk!|Már húzom is a cipőm.']),
  t('t_tanacs', 'Tanácsot kér', 'Tanácsot kér', 'Beszélgetés', { friend: 7, minF: 15, other: 'beszel', likes: ['okos'], mood: { id: 'tanacs', value: 4, hours: 4, reason: 'Kikérték a véleményét' } }, [
    '{n}, kérhetek tőled egy tanácsot?|Persze, mondd csak!|Nem tudom, jól döntöttem-e.|Hallgass a szívedre, de aludj rá egyet.',
    'Te mit tennél a helyemben?|Először mély levegőt vennék.|És utána?|Utána apró lépésekkel elindulnék.']),
  // ---- vicces ----
  t('vicc', 'Vicc mesélése', 'Viccet mesél', 'Vicces', { friend: 5, social: 16, fun: 14, auto: 3, dur: 13, other: 'nevet', likes: ['vidam', 'vicces'] }, [
    'Két tojás beszélget a hűtőben.|Na, és miről?|„Te miért vagy ilyen szőrös?” „Mert én kivi vagyok!”|Hahaha, szegény kivi!',
    'Miért visznek létrát a boltba?|Fogalmam sincs, miért?|Mert magasak az árak!|Jaj, ez fájt! De jó volt!',
    '„Doktor úr, mindenki levegőnek néz!”|És mit mond az orvos?|„Kérem a következőt!”|Haha, ezt megjegyzem!',
    'Mit mond a nulla a nyolcasnak?|Na, mit?|„De csinos az öved!”|Hahaha!',
    'Mi az: kicsi, sárga, és nagyon veszélyes?|Nem tudom, mi?|Kiscsibe fekete öves karatéban!|Te jó ég! Még egyet!',
    '„Pincér, egy légy van a levesemben!”|És erre a pincér?|„Nyugalom, a pók a kenyéren mindjárt elkapja!”|Hahaha, pfuj!',
    '„Miért késtél el az iskolából?”|Na, miért?|„Mert ki volt írva: Lassíts, iskola!”|Ez zseniális!'], ['Ezt nem igazán értettem…', 'Hm. Ezt már hallottam.']),
  t('trefa', 'Ugratás', 'Ugrat', 'Vicces', { friend: 3, social: 12, fun: 16, minF: 10, dur: 10, other: 'nevet', likes: ['vicces'] }, [
    '{n}, van valami az arcodon!|Hol? Mi az?|Egy mosoly. Most már van!|Te kis csirkefogó!',
    'Kész a vacsora!|Végre! Hol?|A szomszédban, onnan jön az illat.|Ezért még kapsz!'], ['Ez most nem volt vicces.', 'Hagyjál már ezzel!']),
  t('t_sztori', 'Kínos történet', 'Egy kínos történetet mesél', 'Vicces', { friend: 6, fun: 14, auto: 1, other: 'nevet', likes: ['baratsagos'] }, [
    'Ma integettem valakinek, aki nem is nekem köszönt.|Ne! És mit csináltál?|Úgy tettem, mintha ablakot pucolnék.|Hahaha! Zseniális!',
    'Fél napig két különböző zokniban jártam.|Az ma divat!|Mondtam is mindenkinek.|Haha, így kell ezt!',
    'Elaludtam a buszon, és egy bácsi vállán ébredtem.|Jaj! Mit szólt?|Azt mondta: „Csak hallkabban horkoljon.”|Hahaha!']),
  t('t_enek', 'Közös éneklés', 'Énekel', 'Vicces', { friend: 6, fun: 18, minF: 10, dur: 14, anim: 'tancol', other: 'tancol', likes: ['zene'] }, [
    'Laaa-la-la-laaa!|Várj, ezt én is tudom! La-la-laaa!|Te viszed a magasat!|Aú, az nagyon magas volt!',
    'Énekeljünk valamit!|De hamisan fogok!|Az a legjobb benne!|Na jó! Három, négy…']),
  // ---- kedves ----
  t('dicseret', 'Dicséret', 'Dicsér', 'Kedves', { friend: 6, social: 14, dur: 9, auto: 1, mood: { id: 'dicseret', value: 6, hours: 4, reason: 'Megdicsérték' } }, [
    '{n}, nagyon ügyes vagy!|Jaj, ez jólesik. Köszönöm!|Komolyan mondom.|Most egész nap mosolyogni fogok.',
    'Milyen jól áll neked ez a ruha!|Tényleg? Bizonytalan voltam benne.|Nagyon csinos vagy.|Köszönöm, ez kellett ma!',
    'Felnézek rád, tudod?|Rám? Miért?|Mert mindig segítesz másoknak.|Ezt nagyon szépen mondtad.']),
  t('t_koszonet', 'Köszönetet mond', 'Köszönetet mond', 'Kedves', { friend: 6, social: 12, dur: 9, minF: 10, mood: { id: 'koszonet', value: 5, hours: 4, reason: 'Megköszönték neki' } }, [
    'Szeretném megköszönni, amit értem tettél.|Ugyan, ez természetes.|Nekem sokat jelentett.|Akkor örülök, hogy tudtam segíteni.',
    'Hálás vagyok érted, {n}.|Én is érted.|Ezt ritkán mondjuk ki.|Mondjuk gyakrabban!']),
  t('segitseg', 'Vigasztalás', 'Vigasztal', 'Kedves', { friend: 6, social: 18, minF: 15, dur: 13, anim: 'olel', other: 'olel', mood: { id: 'vigasz', value: 10, hours: 5, reason: 'Megvigasztalták' } }, [
    'Gyere ide, minden rendben lesz.|Olyan nehéz most…|Tudom. Itt vagyok veled.|Köszönöm. Már könnyebb.',
    'Nem vagy egyedül.|Jó ezt hallani.|Együtt megoldjuk.|Igen. Együtt.']),
  t('oleles', 'Ölelés', 'Ölel', 'Kedves', { friend: 6, social: 18, minF: 25, dur: 7, auto: 0, anim: 'olel', other: 'olel', mood: { id: 'oleles', value: 6, hours: 4, reason: 'Megölelték' } }, [
    'Gyere, megölellek!|Ó, ez most nagyon jó.', 'Úgy hiányoztál!|Te is nekem!'], ['Most inkább ne, jó?']),
  t('t_bocsanat', 'Bocsánatkérés', 'Bocsánatot kér', 'Kedves', { friend: 14, social: 12, dur: 11, mood: { id: 'bocsanat', value: 6, hours: 5, reason: 'Kibékültek' } }, [
    'Szeretnék bocsánatot kérni.|Tudom, hogy nem akartál rosszat.|Haragszol még?|Már nem. Felejtsük el!',
    'Hibáztam, és nagyon sajnálom.|Köszönöm, hogy kimondtad.|Szent a béke?|Szent a béke.'], ['Ehhez most még idő kell.']),
  // ---- hit ----
  t('t_hit', 'Beszélgetés a hitről', 'A hitről beszélget', 'Hit', { friend: 7, social: 24, auto: 1, likes: ['hivo'], mood: { id: 'hit', value: 5, hours: 6, reason: 'Jó beszélgetés a hitről' } }, [
    'Neked mit jelent a hit?|Azt, hogy sosem vagyok egyedül.|Nekem békét. Főleg, ha nehéz nap volt.|Milyen jó, hogy erről is beszélhetünk.',
    'Olvastam ma az evangéliumból.|Melyik részt?|Az irgalmas szamaritánust.|Azt mindig jó újra meghallani.',
    'Ma hálát adtam mindenért, ami van.|Szép szokás. Én este szoktam.|Együtt is imádkozhatnánk néha.|Szívesen, nagyon szívesen.',
    'Mit gondolsz, miért fontos a megbocsátás?|Mert nekünk is megbocsátanak.|Ez nem mindig könnyű.|Nem. De kegyelemmel megy.']),
  t('t_ima', 'Közös ima', 'Együtt imádkoznak', 'Hit', { friend: 8, social: 22, minF: 5, dur: 15, anim: 'ima', other: 'ima', likes: ['hivo'], mood: { id: 'ima', value: 8, hours: 8, reason: 'Közösen imádkoztak' } }, [
    'Imádkozzunk együtt!|Igen, szívesen.|Uram, köszönjük a mai napot és egymást.|Ámen.',
    'Mondjunk el egy imát a családunkért.|Jó. Kezdd te.|Őrizd meg őket, Uram, minden bajtól.|Ámen.']),
  t('t_templomba', 'Templomba hívás', 'Templomba hív', 'Hit', { friend: 5, social: 16, dur: 10, special: 'templom', likes: ['hivo'] }, [
    'Eljönnél velem vasárnap a templomba?|Szívesen, régen voltam.|Utána beülhetnénk egy sütire.|Akkor biztosan ott leszek!',
    'Olyan szép ilyenkor a templom, tele gyertyával.|Szeretem azt a csendet.|Gyere el velem!|Menjünk!'], ['Köszönöm, most nem tudok menni.']),
  t('t_aldas', 'Áldást kívánni', 'Áldást kíván', 'Hit', { friend: 6, social: 12, dur: 8, anim: 'aldas', other: 'ima', mood: { id: 'aldas', value: 6, hours: 8, reason: 'Áldást kapott' } }, [
    'Isten áldjon meg, {n}!|Köszönöm. Téged is!', 'Vigyázzon rád az Úr ezen a napon.|Ámen. Köszönöm szépen.']),
  t('t_aldaskeres', 'Áldást kérni', 'Áldást kér', 'Hit', { friend: 8, social: 16, dur: 11, anim: 'ima', other: 'aldas', priestOnly: true, mood: { id: 'atyaaldas', value: 10, hours: 12, reason: 'Megáldotta az atya' } }, [
    'Atyám, kérem az áldását.|Áldjon meg téged a mindenható Isten.|Ámen.|Menj békével!']),
  t('t_atya', 'Beszélgetés az atyával', 'Az atyával beszélget', 'Hit', { friend: 7, social: 26, priestOnly: true, mood: { id: 'atya', value: 9, hours: 10, reason: 'Megnyugtató beszélgetés az atyával' } }, [
    'Atyám, nehéz hetem volt.|Tedd le a terhedet, itt meghallgatlak.|Köszönöm. Már ettől is könnyebb.|Az Úr közel van a megtört szívűekhez.',
    'Hogyan tudnék jobban figyelni másokra?|Kezdd egy kedves szóval minden nap.|Ennyi elég?|Kicsiben kezdődik minden jó.',
    'Szeretnék többet imádkozni, de elkalandozom.|Ez mindenkivel előfordul. Csak térj vissza!|Akárhányszor?|Akárhányszor. Ő mindig vár.']),
  t('t_gyonas', 'Gyónás', 'Gyónik', 'Hit', { friend: 6, social: 10, dur: 18, anim: 'terdel', other: 'aldas', priestOnly: true, mood: { id: 'gyonas', value: 14, hours: 24, reason: 'Megkönnyebbült a lelke' } }, [
    '…|Isten irgalmas. Bízz benne!|…|Bűneid bocsánatot nyertek. Menj békével!']),
  // ---- romantikus ----
  t('bok', 'Bókolás', 'Bókol', 'Romantikus', { friend: 2, romance: 7, social: 12, dur: 9, romantic: true, minF: 5 }, [
    'Gyönyörű a mosolyod, {n}.|Jaj, elpirulok!|Akkor még szebb vagy.|Te aztán tudsz bókolni!',
    'Ha belépsz, világosabb lesz a szoba.|Ezt hol olvastad?|Sehol. A szívemből jött.|Akkor köszönöm. Nagyon.'], ['Ez kicsit sok volt most…', 'Maradjunk inkább barátok.']),
  t('flort', 'Flörtölés', 'Flörtöl', 'Romantikus', { friend: 2, romance: 10, social: 18, fun: 8, romantic: true, minF: 12, other: 'nevet', likes: ['romantikus'] }, [
    'Mondták már, hogy veszélyesen jól nevetsz?|Veszélyesen?|Teljesen elveszítem tőle a fonalat.|Akkor még nevetek egy kicsit.',
    'Van ma este programod?|Attól függ. Miért kérded?|Mert szeretnék benne lenni.|Akkor most már van.',
    'Véletlenül álltál mellém?|Véletlenül, már harmadszor.|Szeretem az ilyen véletleneket.|Én is.'], ['Bocsi, ez most nem megy.', 'Nem gondolok rád így.']),
  t('t_kezfogas', 'Kézfogás, összebújás', 'Összebújik', 'Romantikus', { friend: 3, romance: 8, social: 18, dur: 14, romantic: true, minR: 15, anim: 'osszebuj', other: 'osszebuj' }, [
    'Bújj ide egy kicsit.|Itt a legjobb a világon.', 'Olyan jó illatod van.|Maradjunk így még egy percig.'], ['Most inkább ne.']),
  t('t_puszi', 'Puszi', 'Puszit ad', 'Romantikus', { friend: 3, romance: 7, social: 12, dur: 6, romantic: true, minR: 15, anim: 'puszi', other: 'puszitkap', mood: { id: 'puszi', value: 5, hours: 4, reason: 'Puszit kapott' } }, ['Kapsz egy puszit!|Hihi, köszönöm!', 'Ezt neked hoztam.|Ez a legszebb ajándék.'], ['Hé, ezt még ne!']),
  t('csok', 'Csók', 'Csókolózik', 'Romantikus', { friend: 3, romance: 12, social: 16, dur: 7, romantic: true, minR: 35, anim: 'csok', other: 'csok', mood: { id: 'csok', value: 9, hours: 6, reason: 'Csókot kapott' } }, ['{n}…|…', 'Gyere közelebb!|…'], ['Ez most túl gyors nekem.']),
  t('t_szeretlek', '„Szeretlek”', 'Szerelmet vall', 'Romantikus', { friend: 5, romance: 13, social: 18, dur: 10, romantic: true, minR: 40, mood: { id: 'szeretlek', value: 10, hours: 10, reason: 'Azt mondták neki: szeretlek' } }, [
    'Szeretlek, {n}.|Én is szeretlek.|Mindennap elmondom majd.|Mindennap meghallgatom.',
    'Veled minden nap ünnep.|Te vagy az otthonom.|Szeretlek.|Én még jobban.'], ['Ez… erre még nem tudok mit mondani.']),
  t('jaras', 'Járjunk együtt!', 'Megkéri, hogy járjanak', 'Romantikus', { friend: 5, romance: 12, social: 20, dur: 13, romantic: true, minR: 45, notPartner: true, special: 'par' }, [
    'Szeretnék kérdezni valami fontosat.|Hallgatlak…|Lennél a párom?|Igen! Ezerszer is igen!']),
  t('gyerek', 'Legyen gyerekünk!', 'A jövőről álmodozik', 'Romantikus', { friend: 5, romance: 6, social: 20, dur: 15, romantic: true, partnerOnly: true, minR: 50, anim: 'olel', other: 'olel', special: 'gyerek' }, [
    'El tudnál képzelni itt egy bölcsőt?|Hónapok óta erre gondolok.|Akkor vágjunk bele!|Ez lesz a legszebb kalandunk.']),
  // ---- családi ----
  t('kozos_jatek', 'Közös játék', 'Játszik valakivel', 'Családi', { friend: 8, social: 26, fun: 24, dur: 25, minF: 5, auto: 1, anim: 'integet', other: 'nevet' }, [
    'Gyere, játsszunk!|Igen! Mit játsszunk?|Barchobát! Gondoltam valamire.|Élőlény? Megehető? Pizza!',
    'Fogócska! Te vagy a fogó!|Nem ér, még fel sem készültem!|Aki lemarad, kimarad!|Mindjárt elkaplak!']),
  t('esti_mese', 'Mesélés', 'Mesét mond', 'Családi', { friend: 7, social: 24, fun: 16, dur: 22, familyOnly: true }, [
    'Egyszer volt, hol nem volt, volt egyszer egy kis róka…|És mi volt a neve?|Bundás, és nagyon bátor volt.|Még, még! Mi történt utána?',
    'Hetedhét országon is túl élt egy szegény ember…|Volt neki kutyája?|Volt bizony, és tudott beszélni!|De jó! Mesélj tovább!']),
  t('t_neveles', 'Jó tanács a gyereknek', 'Jó tanácsot ad', 'Családi', { friend: 5, social: 18, familyOnly: true }, [
    'Tudod, mindig büszke vagyok rád.|Akkor is, ha elrontok valamit?|Akkor is. Főleg, ha újra megpróbálod.|Jó. Megpróbálom!',
    'Ha valaki szomorú az iskolában, ülj mellé.|És mit mondjak neki?|Nem kell semmit. Csak legyél ott.|Értem. Ezt tudom.']),
  t('koltozz', 'Költözz hozzánk!', 'Összeköltözést javasol', 'Családi', { friend: 6, social: 16, dur: 11, minF: 55, special: 'koltozz' }, ['Mi lenne, ha ideköltöznél hozzánk?|Komolyan mondod?|A legkomolyabban. Van hely bőven.|Akkor megyek csomagolni!']),
  // ---- vitás ----
  t('vita', 'Vitatkozás', 'Vitatkozik', 'Vitás', { friend: -12, romance: -4, social: 6, dur: 11, other: 'beszel', mood: { id: 'vita', value: -8, hours: 4, reason: 'Összeveszett valakivel' } }, [
    'Már megint nem figyeltél rám!|Ez nem igaz, figyeltem!|Akkor mit mondtam az előbb?|…Azt, hogy nem figyelek.',
    'Ezt nem így beszéltük meg!|Dehogynem, csak elfelejtetted!|Én soha nem felejtek el semmit!|Akkor hol a kulcsod?']),
  t('t_panasz', 'Panaszkodás', 'Panaszkodik', 'Vitás', { friend: 1, social: 16, dur: 11, auto: -8, grown: true }, [
    'Ma semmi nem sikerült.|Majd holnap jobb lesz.|Mindig ezt mondod!|Mert mindig van holnap.', 'Fáj a hátam, fáradt vagyok, és elfogyott a kávé.|Melyik a legrosszabb?|A kávé.|Sejtettem.']),
  t('szakitas', 'Szakítás', 'Szakít', 'Vitás', { friend: -20, romance: -60, social: 2, dur: 11, partnerOnly: true, special: 'szakitas' }, ['Beszélnünk kell… Ez így nem megy tovább.|Biztos vagy benne?|Igen. Sajnálom.|Én is sajnálom.']),
];
const NO = ['Ne haragudj, most nincs kedvem beszélgetni.', 'Majd később, jó?', 'Hm… hagyjuk ezt most.'];
/** Az adott beszélgetés mondatai; seed választja ki, melyik változat. */
export function lines(id: string, seed: number, name: string, bad = false): string[] {
  const d = TALK.find(x => x.id === id); if (!d) return []; const l = d.talks[Math.floor(seed) % d.talks.length].split('|'); if (bad) { const n = d.no ?? NO; l.splice(1, 9, n[Math.floor(seed * 7) % n.length]); }
  return l.map(x => x.replaceAll('{n}', name));
}
