using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    /// <summary>Making people: looks, clothes, inheritance, new games.</summary>
    public static class Create
    {
        public const int SaveVersion = 6;

        static OutfitItem Item(string id, params string[] c) => new OutfitItem { id = id, colors = Db.Cloth[id].colors.Select((d, k) => k < c.Length ? c[k] : d).ToList() };
        static OutfitItem It(string id, string c0 = null, string pat = null) { var d = Db.Cloth[id]; return new OutfitItem { id = id, colors = d.colors.Select((x, k) => k > 0 ? x : c0 ?? x).ToList(), pat = pat ?? d.pat }; }
        static Outfit Of(params OutfitItem[] l) => new Outfit { items = l.Where(x => x != null).ToList() };
        static string[] L(params string[] l) => l;

        /// <summary>The priest of a church.</summary>
        public static Sim NewPriest(string id, bool orth)
        {
            var s = NewSim("male", orth ? "idos" : "felnott", "atya"); var a = s.appearance = DefaultAppearance("male"); s.id = id;
            foreach (var k in a.outfits.Keys) a.outfits[k] = Of(Item(orth ? "sticharion" : "alba"), Item("szovet", "#26262a"), Item("felcipo", "#26221f"));
            a.hair.style = orth ? "hatrafesult" : "klasszikus"; a.hair.color = orth ? "#b9b4ac" : "#4a3426"; a.facialHair = new StyleColor { style = orth ? "hosszuszakall" : "nincs", color = a.hair.color }; a.jewel = new Jewel { style = orth ? "nagykereszt" : "nincs", color = "#d9b45a" };
            a.vest = orth ? "felon_arany" : "romai_bordo"; a.eyeColor = Db.T.EYE_COLORS[1][1]; s.firstName = orth ? "Miklós atya" : "Gábor atya"; s.lastName = ""; s.location = "away"; s.traits = new List<string> { "hivo", "nyugodt", "baratsagos" }; s.agingEnabled = false; return s;
        }

        public static Map<Outfit> RandomOutfits(string body, Func<double> r = null)
        {
            r = r ?? Js.Random; bool f = body == "female"; string P(params string[] l) => Js.Pick(l, r);
            string[] soft = L("#f4f0e8", "#d8cbb5", "#b59f7b", "#a9c0cf", "#8aa58c", "#dd8fa8", "#7a2f3d", "#44597a", "#26262a", "#9aa3aa", "#c9745a", "#5a4030"), man = L("#f4f0e8", "#44597a", "#5d6b52", "#26262a", "#7a2f3d", "#9aa3aa", "#b59f7b", "#2f6f7e", "#5b626b"); string S() => P(f ? soft : man); const string light = "#f4f0e8", black = "#26262a";
            List<OutfitItem> Suit(string c, string top, bool coat = true) { var l = new List<OutfitItem> { It(top, top == "ferfi_garbo" ? black : light), It("eles_nadrag", c) }; if (coat) l.Add(It("ferfi_zako", c)); return l; }
            Outfit Join(List<OutfitItem> l, params OutfitItem[] more) => new Outfit { items = l.Concat(more).ToList() };
            // the order of the random picks below matters: it is the same as in the browser game
            string jean = f ? P("boszaru_farmer", "trapez_farmer", "farmer") : P("egyenes_farmer", "farmer"); Outfit casual;
            if (f)
            {
                if (r() < 0.3) { string id = P("viragos_nyari", "ujjatlan_pottyos", "oves_midi", "pantos_hosszu", "halter_midi", "ingruha"), c = P("#f4f0e8", "#a9c0cf", "#dd8fa8", "#8aa58c", "#c9745a"), pat = r() < 0.35 ? P("aprovirag", "pottyos", "viragos") : null; casual = Of(It(id, c, pat), It(P("szandal", "balerina", "mokaszin"))); }
                else if (r() < 0.3) casual = Of(It(P("bordas_triko", "garbo", "konyokig_kotott", "sima_trikofelso"), S()), It(P("rakott_midi", "szaten_midi", "hosszu_loknis", "egyenes_midi", "farmermini"), P("#e9e2d4", "#b59f7b", "#4b3a30", "#c9918f", black)), r() < 0.5 ? It(P("kardigan", "gombolt_kardigan", "farmerdzseki")) : null, It(P("balerina", "pantos_topan", "mokaszin")));
                else casual = Of(It(P("polo", "sima_trikofelso", "bordas_triko", "garbo", "noi_ing", "bo_pulover", "garbos_dudor", "csavart_pulover", "konyokig_kotott", "ejtett_pulover", "dudoros_kotott"), S()), It(jean), r() < 0.25 ? It(P("bordzseki", "kardigan", "farmerdzseki", "noi_zako")) : null, It("bokazokni", light), It(P("sportcipo", "futocipo", "bokacsizma")));
            }
            else casual = Of(It(P("polo", "zsebespolo", "bo_polo", "hosszuujju", "henley", "flanel", "len_ing", "ferfi_pulover", "ferfi_garbo", "galleros_kotott", "vekony_kotott", "cipzaras_nyaku", "galleros", "kapucnis"), S()), It(r() < 0.65 ? jean : P("chino", "oldalzsebes", "eles_nadrag", "bermuda", "ferfi_farmersort")), r() < 0.25 ? It(P("bordzseki", "bomber", "ingdzseki", "nyitott_ing", "puhamelleny")) : null, It(P("bokazokni", "zokni"), P(light, "#5b626b")), It(P("sportcipo", "futocipo", "felcipo", "bakancs")));
            var o = new Map<Outfit>(); o["hetkoznapi"] = casual;
            if (f) o["munka"] = r() < 0.5 ? Of(It(P("noi_ing", "masnis_bluz", "garbo"), P("#f4f0e8", "#a9c0cf", black)), It(P("egyenes_midi", "bo_szovet"), P("#b59f7b", black, "#39414f", "#e9e2d4")), It("noi_zako", P("#39414f", "#b59f7b", black)), It("mokaszin")) : Of(It("noi_ing", P("#f4f0e8", "#a9c0cf")), It("bo_szovet", P(black, "#b59f7b", "#39414f")), It("hegyes_cipo", black));
            else o["munka"] = Join(Suit(P("#39414f", "#2f3f5f", "#4b4640", black, "#5b626b"), P("ing_nyakkendo", "nyitott_galler", "ferfi_garbo"), r() < 0.6), It("zokni", black), It("felcipo"));
            o["sport"] = f ? Of(It(P("cipzaros_sport", "sima_trikofelso", "triko"), S()), It(P("leggings_magas", "trapez_leggings", "futonadrag"), P(black, "#4b3a30", "#44597a")), It("bokazokni", light), It("futocipo")) : Of(It(P("bo_polo", "polo", "cipzaros_sport"), S()), It(P("futonadrag", "passzes_melegito"), P(black, "#5b626b", "#39414f")), It("bokazokni", light), It("futocipo"));
            o["alvas"] = Of(It(f ? P("csikos_pizsama", "bordas_pizsama", "rovid_pizsama") : P("csikos_pizsama", "rovid_pizsama"), f ? P("#e3b4bf", "#f4f0e8", "#a9c0cf", "#c3cf8f") : P("#a9c0cf", "#44597a", "#9aa3aa")), It("mezitlab"));
            if (f) o["unnepi"] = Of(It(P("estelyi", "midiruha", "szaten_pantos", "sello_ruha"), P("#7a2f3d", black, "#2f5a48", "#44597a", "#e9e2d4")), It("hegyes_cipo", black));
            else o["unnepi"] = Join(r() < 0.4 ? Suit("#1b1b1e", "ing_csokor") : Suit(P(black, "#2f3f5f", "#4b3a30", "#2f4a3c", "#9aa3aa"), "ing_nyakkendo"), It("zokni", black), It("felcipo"));
            o["furdo"] = Of(It(f ? "egyreszes_furdo" : "furdosort", P("#2f6f7e", "#44597a", "#7a2f3d", "#e09a4a")), It("mezitlab"));
            if (f)
            {
                var l = new List<OutfitItem>(); if (r() < 0.5) l.Add(It(P("oves_midi", "ingruha", "hosszu_egyszeru", "atlapolt_ruha", "sello_ruha"), P("#a9c0cf", "#f4f0e8", "#8f9c74", "#e9e2d4", "#7a2f3d")));
                else { l.Add(It(P("masnis_bluz", "noi_ing", "konyokig_kotott", "garbo"), P("#f4f0e8", black, "#a9c0cf"))); l.Add(It(P("rakott_midi", "hosszu_loknis", "hosszu_atlapolt", "szaten_midi"), P(black, "#39414f", "#4b3a30", "#7a2f3d", "#5b6144", "#44597a", "#c9918f", "#e9e2d4"))); }
                if (r() < 0.5) l.Add(It(P("fejkendo", "csipkekendo"))); l.Add(It(P("balerina", "mokaszin", "hegyes_cipo"))); o["templom"] = new Outfit { items = l };
            }
            else o["templom"] = Join(Suit(P(black, "#39414f", "#4b4640", "#2f3f5f"), P("ing_nyakkendo", "nyitott_galler"), r() < 0.6), It("zokni", black), It("felcipo"));
            return o;
        }

        /// <summary>Strong shapes that rarely come up by chance (they can still be chosen in the editor).</summary>
        static readonly HashSet<string> RareF = new HashSet<string> { "szogletes", "markans", "korte", "szigoru", "vastag", "egyenesb", "sas", "szeles", "zomok", "izmos", "melyen", "keskeny", "elallo", "nagyful", "lefele", "vekony" }, RareM = new HashSet<string> { "kerek", "korte", "sziv", "vekonyb", "sas", "melyen", "elallo", "lefele", "macska", "zomok" };
        public static void RandomPart(Appearance a, string part, Func<double> r = null, bool soft = false)
        {
            r = r ?? Js.Random; var p = Db.T.PARTS.First(x => x.id == part); var rare = a.baseBody == "female" ? RareF : RareM; var nice = p.presets.Where(x => !rare.Contains(x.id)).ToList();
            a.presets[p.id] = Js.Pick(soft && r() < 0.9 ? nice : p.presets, r).id;
            foreach (var s in p.sliders) { string k = s[0]; a.morphs[k] = k == "earPoint" ? 0 : Js.Fixed((r() + r() - 1) * (k == "doubleChin" || k == "eyeBag" || k == "belly" ? 0.25 : 0.42) * (soft ? 0.42 : 1), 2); }
        }
        static Makeup NoMakeup(double eyes = 0) => new Makeup { lips = 0, lipColor = "#b5474f", eyes = eyes };
        public static Appearance DefaultAppearance(string body)
        {
            bool f = body == "female"; var T = Db.T; var presets = new Map<string> { { "face", "ovalis" }, { "eyes", "mandula" }, { "nose", "egyenes" }, { "mouth", "termeszetes" }, { "ears", "atlagosful" }, { "brows", f ? "puha" : "egyenesb" }, { "body", "atlagos" } };
            return new Appearance
            {
                baseBody = body, presets = presets, skin = new Skin { tone = T.SKIN_TONES[2], blush = 0.35 }, eyeColor = T.EYE_COLORS[0][1], hair = new Hair { style = f ? "vallig" : "klasszikus", color = T.HAIR_COLORS[3], color2 = T.HAIR_COLORS[6], mode = "egyszinu" },
                facialHair = new StyleColor { style = "nincs", color = T.HAIR_COLORS[3] }, makeup = NoMakeup(f ? 0.25 : 0), glasses = new StyleColor { style = "nincs", color = "#33302e" }, height = 1, outfits = RandomOutfits(body)
            };
        }
        public static Appearance RandomAppearance(string body, Func<double> r = null)
        {
            r = r ?? Js.Random; var a = DefaultAppearance(body); bool f = body == "female"; var T = Db.T; foreach (var p in T.PARTS) RandomPart(a, p.id, r, true);
            double t0 = r() * T.SKIN_TONES.Count; int t = Js.Floor(t0 * (r() < 0.6 ? 0.55 : 1));
            a.skin = new Skin { tone = T.SKIN_TONES[t] }; a.skin.warmth = Js.Fixed(r() * 0.6 - 0.3, 2); a.skin.freckles = r() < 0.25 ? Js.Fixed(r(), 2) : 0; a.skin.moles = r() < 0.2 ? 0.2 : 0; a.skin.blush = Js.Fixed(0.2 + r() * 0.4, 2);
            a.eyeColor = t > 7 ? Js.Pick(L("#6b4527", "#40281a", "#93733f"), r) : Js.Pick(T.EYE_COLORS, r)[1]; string hc = t > 6 ? Js.Pick(T.HAIR_COLORS.Take(3).ToList(), r) : Js.Pick(T.HAIR_COLORS.Take(10).ToList(), r);
            double w = r() * T.HAIRS.Aggregate(0.0, (q, x) => q + (f ? x.f : x.m)); string style = T.HAIRS[2].id; foreach (var x in T.HAIRS) if ((w -= f ? x.f : x.m) < 0) { style = x.id; break; }
            var h = a.hair = new Hair { style = style, color = hc, color2 = Js.MixHex(hc, "#f0d9a8", 0.5) }; h.mode = r() < 0.15 ? "melir" : "egyszinu"; h.length = Js.Fixed(r() * 0.6 - 0.3, 2); h.volume = Js.Fixed(r() * 0.6 - 0.3, 2);
            h.bangs = f && r() < 0.35 ? Js.Pick(T.BANGS.Skip(1).ToList(), r)[0] : "nincs"; h.strands = f && Db.Hair[style].s?.tie != null && r() < 0.45 ? Js.Pick(T.STRANDS.Skip(1).ToList(), r)[0] : "nincs";
            a.facialHair = new StyleColor { style = !f && r() < 0.45 ? Js.Pick(T.BEARDS.Skip(1).Take(5).ToList(), r)[0] : "nincs", color = hc };
            a.makeup = f ? Js.Pick(r() < 0.7 ? T.LOOKS.Take(3).ToList() : T.LOOKS.Skip(3).ToList(), r).m.Clone() : NoMakeup(); a.glasses = new StyleColor { style = r() < 0.15 ? Js.Pick(L("vekony", "szogletes", "felkeret"), r) : "nincs", color = "#33302e" };
            a.height = Js.Fixed(0.94 + r() * 0.12, 3); a.outfits = RandomOutfits(body, r); return a;
        }

        /// <summary>Inheritance: a weighted mix of the parents' final features with small differences.</summary>
        public static Appearance Inherit(Appearance p1, Appearance p2, string body, Func<double> r = null)
        {
            r = r ?? Js.Random; var a = RandomAppearance(body, r);
            foreach (var P in Db.T.PARTS)
            {
                bool first = r() < 0.5; Appearance m = first ? p1 : p2, o = first ? p2 : p1; a.presets[P.id] = m.presets[P.id]; Map<double> b = P.presets.Find(x => x.id == m.presets[P.id])?.m ?? new Map<double>(), ob = P.presets.Find(x => x.id == o.presets[P.id])?.m ?? new Map<double>();
                foreach (var s in P.sliders) { string k = s[0]; double mv = b[k] + m.morphs[k], ov = ob[k] + o.morphs[k], w = 0.15 + r() * 0.5; a.morphs[k] = Js.Fixed(Js.Clamp(Js.Lerp(mv, ov, w) - b[k] + (r() - 0.5) * 0.12, -1, 1), 2); }
            }
            var sk = p1.skin.Clone(); sk.tone = Js.MixHex(p1.skin.tone, p2.skin.tone, 0.2 + r() * 0.6); sk.warmth = Js.Lerp(p1.skin.warmth, p2.skin.warmth, r()); sk.freckles = r() < 0.5 ? p1.skin.freckles : p2.skin.freckles; sk.wrinkles = 0; a.skin = sk;
            a.eyeColor = r() < 0.5 ? p1.eyeColor : p2.eyeColor; a.hair.color = r() < 0.7 ? Js.Pick(L(p1.hair.color, p2.hair.color), r) : Js.MixHex(p1.hair.color, p2.hair.color, r());
            a.hair.mode = "egyszinu"; a.facialHair = new StyleColor { style = "nincs", color = a.hair.color }; a.glasses.style = "nincs"; a.makeup = NoMakeup(); a.height = Js.Fixed(Js.Clamp((p1.height + p2.height) / 2 + (r() - 0.5) * 0.04, 0.9, 1.1), 3); return a;
        }

        public static Sim NewSim(string body, string stage, string lastName = null, Func<double> r = null)
        {
            r = r ?? Js.Random; var T = Db.T; var needs = new Needs(); foreach (var n in Names.Needs) needs[n] = 68 + Js.Floor(r() * 25); var skills = new Map<Skill>(); foreach (var k in T.SKILLS.Keys) skills[k] = new Skill();
            var tr = Js.Sort(T.TRAITS.ToList(), (a, b) => r() - 0.5).Take(3).Select(t => t.id).ToList();
            var s = new Sim { id = Js.Uid("s"), stage = stage, agingEnabled = true, traits = tr, needs = needs, skills = skills, moodlets = new List<Moodlet>(), position = new Position { x = 8.5, z = 14.5 }, location = "home", path = new List<Cell>(), queue = new List<QueuedAction>(), freeWill = true, parentIds = new List<string>(), stats = new Map<double>() };
            s.firstName = Js.Pick(T.NAMES[body], r); s.lastName = lastName ?? Js.Pick(T.NAMES["last"], r); s.appearance = RandomAppearance(body, r); s.aspiration = Js.Pick(T.ASPIRATIONS, r).id;
            var F = T.FAV; s.favorites = new Favorites(); s.favorites.color = Js.Pick(F.color, r)[0]; s.favorites.food = Js.Pick(F.food, r); s.favorites.music = Js.Pick(F.music, r); s.favorites.hobby = Js.Pick(F.hobby, r); s.favorites.dislike = Js.Pick(F.dislike, r); FixStage(s); return s;
        }
        /// <summary>Looks and school that fit the life stage.</summary>
        public static void FixStage(Sim s)
        {
            string st = s.stage; s.school = st == "ovodas" || st == "kisiskolas" || st == "kamasz" ? s.school ?? new School { grade = 4, performance = 60, homework = true } : null; if (st == "ujszulott" || st == "ovodas") s.career = null;
            if (st == "ujszulott" || st == "ovodas" || st == "kisiskolas") { s.appearance.facialHair.style = "nincs"; s.appearance.makeup.lips = 0; s.appearance.makeup.eyes = 0; }
        }

        public static GameState NewGame(string name, List<Sim> sims, Lot lot, double money)
        {
            var st = new GameState { saveVersion = SaveVersion, time = new GameTime { minute = 480, day = 1, speed = 1 }, money = money, settings = Db.DefaultSettings(), householdId = "csalad", households = new Map<Household>(), sims = new Map<Sim>(), lots = new Map<Lot>(), relationships = new Map<Relationship>(), visitors = new List<Visitor>(), memorial = new List<Memorial>(), nextId = 1, lastRealTime = Js.NowMs() };
            st.households["csalad"] = new Household { id = "csalad", name = name, memberIds = sims.Select(s => s.id).ToList(), lotId = lot.id, fridge = new List<Dish> { new Dish { food = "gulyas", portions = 3, quality = 4, born = 480 } } }; foreach (var s in sims) st.sims[s.id] = s; st.lots[lot.id] = lot;
            // a few neighbours who can be invited
            for (int i = 0; i < 6; i++) { var stage = Js.Pick(L("ifjuFelnott", "ifjuFelnott", "felnott", "idos")); var n = NewSim(i % 2 != 0 ? "male" : "female", stage); n.location = "away"; st.sims[n.id] = n; } foreach (var s in sims) s.daysInStage = 0; return st;
        }
    }
}
