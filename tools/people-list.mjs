// Mi kerül be a MakeHuman CC0 készleteiből, és milyen néven. forrás: [mappa, darabok sorszáma méret szerint]
const S = 'sys/clothes/', D = 'dress01/clothes/', H = 'shirts01/clothes/', P = 'pants01/clothes/', K = 'skirts01/clothes/', U = 'suits01/clothes/', Z = 'shoes01/clothes/';
/** id: { f?, m?, src: [[mappa, [darabok csoportonként = színezhető részek]]], flat: minta elsimítása, erase: felirat törlése, cut: levágás y (dm) } */
export const GARMENTS = {
  polo: { f: [[S + 'female_casualsuit01', [[0]]]], m: [[S + 'male_casualsuit04', [[1]]]], erase: 1, flat: .5 },
  zsebespolo: { src: [[S + 'male_casualsuit06', [[0]]]], erase: 1, flat: .9 },
  betortpolo: { src: [[H + 'toigo_basic_tucked_t-shirt', [[0]]]] },
  galleros: { src: [[H + 'namuhekam_male_polo_shirt', [[0, 1, 2], [3, 4]]]] },
  hosszuujju: { src: [[S + 'male_casualsuit02', [[0]]]], erase: 1, flat: .5 },
  csikos: { f: [[S + 'female_elegantsuit01', [[0]]]], m: [[S + 'male_casualsuit03', [[0]]]] },
  ing: { f: [[S + 'female_elegantsuit01', [[0]]]], m: [[S + 'male_casualsuit03', [[0]]]], flat: .93, erase: 1 },
  pulover: { src: [[H + 'toigo_fisherman_sweater', [[0]]]] },
  kabat: { src: [[S + 'male_casualsuit05', [[0], [2, 3]]]] },
  zako: { f: [[U + 'toigo_female_suit_2', [[0, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14], [2, 3]]]], m: [[U + 'toigo_male_suit_3', [[0, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14], [2, 3]]]] },
  ketsoros: { f: [[U + 'toigo_female_double-breasted_suit', [[1, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16], [2, 3, 4]]]], m: [[U + 'toigo_male_double-breasted_suit', [[1, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16], [2, 3, 4]]]] },
  szmoking: { src: [[U + 'toigo_suit_with_dinner_jacket', [[0], [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15]]]] },
  sportfelso: { src: [[S + 'female_sportsuit01', [[0]]]], erase: 1 },
  pantosfelso: { src: [[H + 'toigo_camisole_top', [[0]]]] },
  korset: { src: [[H + 'toigo_bodice-style_top', [[0]]]] },
  nyakpantos: { src: [[H + 'toigo_turtleneck_halter_top', [[0]]]] },
  mintasfelso: { src: [[H + 'toigo_keyhole_tank_top', [[0]]]] },
  farmer: { f: [[S + 'female_casualsuit01', [[1]]]], m: [[S + 'male_casualsuit04', [[0]]]] },
  szovet: { f: [[U + 'toigo_female_suit_2', [[1]]]], m: [[U + 'toigo_male_suit_3', [[1]]]] },
  melegito: { src: [[P + 'toigo_wool_pants', [[0]]]] },
  zsebesnadrag: { src: [[P + 'cortu_cargo_pants', [[0]]]] },
  buggyos: { src: [[P + 'toigo_harem_pants', [[0]]]] },
  leggings: { src: [[S + 'female_sportsuit01', [[1]]]], erase: 1, flat: .9 },
  terdnadrag: { src: [[S + 'male_casualsuit04', [[0]]]], cut: -3.6 },
  rovidnadrag: { f: [[S + 'female_casualsuit02', [[0, 2]]]], m: [[S + 'male_casualsuit04', [[0]]]], cut: -2.1, erase: 1 },
  szoknya: { src: [[K + 'frankyaye_mini_skirt_02', [[0], [1, 2]]]] },
  fodros: { src: [[K + 'toigo_skirt_with_lace_ruffle', [[0]]]] },
  lepcsos: { src: [[K + 'toigo_tiered_mini_skirt', [[0, 1]]]] },
  ceruza: { src: [[S + 'female_elegantsuit01', [[1]]]] },
  hosszuszoknya: { src: [[K + 'toigo_long_full_skirt', [[0]]]] },
  lepcsoshosszu: { src: [[K + 'toigo_tiered_skirt', [[0]]]] },
  ruha: { src: [[D + 'toigo_camisole_dress_with_full_skirt', [[0]]]] },
  fodrosruha: { src: [[D + 'toigo_bodice_dress_with_lace_ruffle_skirt', [[0]]]] },
  miniruha: { src: [[D + 'toigo_cut_out_dress', [[0]]]] },
  lepcsosruha: { src: [[D + 'toigo_dress_with_tiered_skirt', [[0], [1]]]] },
  pantosruha: { src: [[D + 'toigo_halter_dress_knee_length', [[0]]]] },
  midiruha: { src: [[D + 'toigo_halter_dress_midi', [[0]]]] },
  egyszeruruha: { src: [[D + 'toigo_shift_dress', [[0]]]] },
  valltalan: { src: [[D + 'toigo_strapless_ruffle_top_dress', [[0]]]] },
  tunika: { src: [[D + 'wdg_mycenaean_tunic', [[0]]]] },
  estelyi: { src: [[D + 'toigo_halter_dress_with_fluted_skirt', [[0]]]] },
  kontos: { src: [[D + 'mindfront_kimono', [[0, 1]]]] },
  kosztum: { src: [[U + 'toigo_female_suit', [[0, 1, 2, 4, 5, 6, 7, 8, 9, 10, 11, 12], [3]]]] },
  overall: { src: [[S + 'male_worksuit01', [[0, 2, 3, 4, 5], [1]]]] },
  pizsama: { src: [[S + 'male_casualsuit02', [[0]]], [P + 'toigo_wool_pants', [[0]]]], flat: .8, erase: 1 },
  furdosort: { src: [[S + 'male_casualsuit04', [[0]]]], cut: -2.1, flat: .85, erase: 1 },
  sportcipo: { src: [[S + 'shoes06', [[0, 1], [2, 3]]]] },
  futocipo: { src: [[S + 'shoes02', [[0, 1], [2, 3]]]], flat: .5 },
  felcipo: { src: [[S + 'shoes01', [[0, 1], [2, 3]]]] },
  lakkcipo: { src: [[S + 'shoes03', [[0, 1, 4, 5, 6, 7, 8, 9, 10, 11], [2, 3]]]] },
  bakancs: { src: [[Z + 'toigo_ankle_boots_male', [[0, 1]]]] },
  bokacsizma: { src: [[Z + 'toigo_ankle_boots_female', [[0, 1]]]] },
  csizma: { src: [[Z + 'culturalibre_heroine_boots_3', [[0, 1]]]] },
  gumicsizma: { src: [[Z + 'culturalibre_hero_boots_2', [[0, 1]]]] },
  balerina: { src: [[Z + 'toigo_ballet_flats', [[0, 1]]]] },
  masnis: { src: [[Z + 'toigo_ballet_flats_with_bows', [[0, 1], [2, 3, 4, 5, 6, 7]]]] },
  pantoscipo: { src: [[Z + 'cortu_t-bar', [[0, 1]]]] },
};
/** A hajat a játék maga rajzolja (src/render/people/hair.ts). */
export const HAIR = {};
const b = 'bodyparts05/clothes/', g = 'glasses01/clothes/';
export const EXTRA = {
  szakall_bajusz: b + 'rehmanpolanski_moustache_viking', szakall_teljes: b + 'grinsegold_beard_sigmund_wip', szakall_hosszu: b + 'rehmanpolanski_beard_viking',
  szemuveg_szogletes: g + 'spamrakuen_tbm_glasses_frames_01', szemuveg_nap: g + 'frankyaye_glasses_library_male', szemuveg_kerek: g + 'toigo_round_glasses_leopard', szemuveg_vekony: g + 'spamrakuen_sagerfrogs_glasses_02', szemuveg_macska: g + 'spamrakuen_sagerfrogs_glasses_01', szemuveg_felkeret: g + 'spamrakuen_sagerfrogs_glasses_03',
  szem: 'sys/eyes/high-poly', fog: 'sys/teeth/teeth_base', pilla1: 'sys/eyelashes/eyelashes01',
  ...Object.fromEntries(Array.from({ length: 12 }, (_, i) => ['szemoldok' + (i + 1), 'sys/eyebrows/eyebrow' + String(i + 1).padStart(3, '0')])),
};
export const SKINS = { nf: 'young_caucasian_female', nm: 'young_caucasian_male', sf: 'young_african_female', sm: 'young_african_male', of: 'old_caucasian_female', om: 'old_caucasian_male', af: 'young_asian_female', am: 'young_asian_male' };
/** Finomító célformák: kulcs -> [fájlok]. A két oldal egybe kerül. */
const lr = (d, n) => [`${d}/l-${n}`, `${d}/r-${n}`], pm = (o, k, a, c) => { o[k + '+'] = [].concat(a); o[k + '-'] = [].concat(c); };
export const DETAIL = {}; { const o = DETAIL, s = (k, p) => pm(o, k, p + '-incr', p + '-decr'), e = (k, d, p) => pm(o, k, lr(d, p + '-incr'), lr(d, p + '-decr'));
  s('faceWidth', 'head/head-scale-horiz'); e('cheek', 'cheek', 'cheek-bones'); e('cheekFat', 'cheek', 'cheek-volume'); s('jaw', 'chin/chin-bones'); s('chin', 'chin/chin-width'); s('chinLen', 'chin/chin-height'); s('chinOut', 'chin/chin-prominent'); s('forehead', 'forehead/forehead-scale-vert'); s('doubleChin', 'neck/neck-double'); s('headAge', 'head/head-age'); s('headFat', 'head/head-fat');
  for (const [k, f] of Object.entries({ hRound: 'round', hSquare: 'square', hOval: 'oval', hRect: 'rectangular', hTri: 'triangular', hInv: 'invertedtriangular', hDiamond: 'diamond' })) o[k + '+'] = ['head/head-' + f];
  e('eyeSize', 'eyes', 'eye-scale'); pm(o, 'eyeDist', lr('eyes', 'eye-trans-out'), lr('eyes', 'eye-trans-in')); pm(o, 'eyeTilt', [...lr('eyes', 'eye-corner2-up')], [...lr('eyes', 'eye-corner2-down')]); e('eyeOpen', 'eyes', 'eye-height2'); pm(o, 'eyeY', lr('eyes', 'eye-trans-up'), lr('eyes', 'eye-trans-down')); pm(o, 'eyeFold', lr('eyes', 'eye-eyefold-convex'), lr('eyes', 'eye-eyefold-concave')); pm(o, 'epicanthus', lr('eyes', 'eye-epicanthus-in'), lr('eyes', 'eye-epicanthus-out')); e('eyeBag', 'eyes', 'eye-bag');
  s('noseLen', 'nose/nose-scale-vert'); s('noseWidth', 'nose/nose-scale-horiz'); s('noseTip', 'nose/nose-point-width'); s('noseBridge', 'nose/nose-hump'); pm(o, 'noseTurn', 'nose/nose-point-up', 'nose/nose-point-down'); s('noseOut', 'nose/nose-scale-depth'); s('nostril', 'nose/nose-flaring'); pm(o, 'noseCurve', 'nose/nose-curve-convex', 'nose/nose-curve-concave');
  s('mouthWidth', 'mouth/mouth-scale-horiz'); pm(o, 'lipTop', ['mouth/mouth-upperlip-volume-incr', 'mouth/mouth-upperlip-height-incr'], ['mouth/mouth-upperlip-volume-decr', 'mouth/mouth-upperlip-height-decr']); pm(o, 'lipBottom', ['mouth/mouth-lowerlip-volume-incr', 'mouth/mouth-lowerlip-height-incr'], ['mouth/mouth-lowerlip-volume-decr', 'mouth/mouth-lowerlip-height-decr']); pm(o, 'mouthY', 'mouth/mouth-trans-up', 'mouth/mouth-trans-down'); pm(o, 'mouthCurve', 'mouth/mouth-angles-up', 'mouth/mouth-angles-down'); s('cupid', 'mouth/mouth-cupidsbow');
  e('earSize', 'ears', 'ear-scale'); e('earOut', 'ears', 'ear-wing'); e('earLobe', 'ears', 'ear-lobe'); o['earPoint+'] = lr('ears', 'ear-shape-pointed'); pm(o, 'browTilt', 'eyebrows/eyebrows-angle-up', 'eyebrows/eyebrows-angle-down'); pm(o, 'browY', 'eyebrows/eyebrows-trans-up', 'eyebrows/eyebrows-trans-down');
  s('shoulders', 'measure/measure-shoulder-dist'); s('chestM', 'torso/torso-muscle-pectoral'); s('waist', 'measure/measure-waist-circ'); s('hips', 'hip/hip-scale-horiz'); s('butt', 'buttocks/buttocks-volume'); s('neckW', 'neck/neck-scale-horiz'); s('belly', 'stomach/stomach-tone'); o['pregnant+'] = ['stomach/stomach-pregnant-incr'];
  for (const [k, a, c] of [['arms', 'upperarm', 'lowerarm'], ['legs', 'upperleg', 'lowerleg']]) pm(o, k, [...lr('armslegs', a + '-fat-incr'), ...lr('armslegs', c + '-fat-incr')], [...lr('armslegs', a + '-fat-decr'), ...lr('armslegs', c + '-fat-decr')]);
  for (const a of ['child', 'young', 'old']) for (const [c, q] of [['+', 'max'], ['-', 'min']]) o[`cup_${a}${c}`] = [`breast/female-${a}-averagemuscle-averageweight-${q}cup-averagefirmness`];
  for (const x of ['female', 'male']) o['ideal_' + x + '+'] = [`macrodetails/proportions/${x}-young-averagemuscle-averageweight-idealproportions`];
  const X = 'expression/units/caucasian/', u = (...l) => l.map(q => X + q);
  o['x_blink'] = u('eye-left-closure', 'eye-right-closure'); o['x_slit'] = u('eye-left-slit', 'eye-right-slit'); o['x_smile'] = u('mouth-corner-puller'); o['x_sad'] = u('mouth-depression'); o['x_open'] = u('mouth-open'); o['x_part'] = u('mouth-parling'); o['x_browUp'] = u('eyebrows-left-inner-up', 'eyebrows-right-inner-up'); o['x_wide'] = u('eye-left-opened-up', 'eye-right-opened-up'); o['x_browDown'] = u('eyebrows-left-down', 'eyebrows-right-down');
}
export const MACRO = []; for (const g of ['female', 'male']) for (const a of ['baby', 'child', 'young', 'old']) { for (const r of ['caucasian', 'african', 'asian']) MACRO.push([`${r}_${g}_${a}`, `macrodetails/${r}-${g}-${a}`]); for (const [m, w] of [['average', 'average'], ['average', 'max'], ['average', 'min'], ['max', 'average'], ['min', 'average']]) MACRO.push([`${g}_${a}_${m}_${w}`, `macrodetails/universal-${g}-${a}-${m}muscle-${w}weight`]); }
