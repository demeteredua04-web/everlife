using System;
using System.Collections.Generic;

namespace Everlife.Core
{
    // Field names match the browser game's save format on purpose. Do not rename them.

    public struct Cell : IEquatable<Cell>
    {
        public int x, z; public Cell(int x, int z) { this.x = x; this.z = z; }
        public bool Equals(Cell o) => x == o.x && z == o.z; public override bool Equals(object o) => o is Cell c && Equals(c); public override int GetHashCode() => x * 397 ^ z;
        public static bool operator ==(Cell a, Cell b) => a.x == b.x && a.z == b.z; public static bool operator !=(Cell a, Cell b) => !(a == b);
    }

    public static class Names
    {
        public static readonly string[] Needs = { "ehseg", "energia", "higienia", "mosdo", "szorakozas", "tarsasag" };
        public static readonly string[] Stages = { "ujszulott", "ovodas", "kisiskolas", "kamasz", "ifjuFelnott", "felnott", "idos" };
        public static readonly string[] Outfits = { "hetkoznapi", "munka", "sport", "alvas", "unnepi", "furdo", "templom" };
    }

    public sealed class Settings
    {
        public double moneyMult = 2; public bool bills = true, freeBuild, freeWill = true, aging = true;
        public Map<int> stageDays = new Map<int>();
        public string endOfLife = "vegtelen"; public int pregnancyDays = 3; public bool visitors = true;
        public string quality = "kozepes"; public bool sound = true; public double camSpeed = 1, textScale = 1;
    }
    public sealed class GameTime { public double minute; public int day; public int speed; }

    public sealed class GameState
    {
        public int saveVersion; public GameTime time; public double money; public Settings settings;
        public string householdId; public Map<Household> households; public Map<Sim> sims; public Map<Lot> lots;
        public Map<Relationship> relationships; public List<Visitor> visitors; public List<Memorial> memorial;
        public int nextId; public List<Mail> mail; public Outing outing; public double lastRealTime;
    }
    public sealed class Visitor { public string simId; public double leaveAt; }
    public sealed class Memorial { public string name; public int day; }
    public sealed class Outing { public string lotId; public List<string> simIds; }
    public sealed class Household
    {
        public string id, name; public List<string> memberIds; public string lotId;
        public int? meals; public double? mealQuality; // only in old saves
        public List<Dish> fridge; public int dishes, veggies;
    }
    public sealed class Dish { public string food; public int portions; public double quality, born; public bool bad; public Dish Clone() => (Dish)MemberwiseClone(); }
    public sealed class Moodlet { public string id; public double value, expiresAtMinute; public string reason; }
    public sealed class CareerState { public string careerId; public int level; public double performance; public bool workFromHome; }
    public sealed class Relationship { public double friendship, romance; public string family; }
    public sealed class Spot { public double x, z; }

    public sealed class QueuedAction : IJsonFix
    {
        public string id, actionId, targetObjectId, targetSimId; public Cell? cell;
        public string phase = "walk"; public double progress; public bool auto;
        public double? food, quality; public string recipe; public int? portions; public double? dur; public int tries;
        public int? seed; public bool bad; public Spot fine; public double wait;
        /// <summary>The exact standing place was already worked out ("fine" may still be empty).</summary>
        public bool fineSet; public string seatId;
        public void Fix(Map<object> raw) { if (raw.Has("fine")) fineSet = true; }
    }
    public sealed class Favorites { public string color, food, music, hobby, dislike; }
    public sealed class OutfitItem { public string id; public List<string> colors; public string pat; }
    public sealed class Outfit { public List<OutfitItem> items = new List<OutfitItem>(); }

    public sealed class Makeup
    {
        public double lips; public string lipColor; public double eyes; public string lipStyle, shadow, shadowStyle, liner, linerColor, lash; public double? lashLen; public string lashColor;
        public double? blush; public string blushColor, blushStyle; public double? contour, glow, @base; public Makeup Clone() => (Makeup)MemberwiseClone();
    }
    public sealed class Sculpt { public int v; public double r; public bool m; public double[] d; public string z; }
    public sealed class Skin { public string tone; public double lightness, warmth, freckles, moles, blush, wrinkles; public Skin Clone() => (Skin)MemberwiseClone(); }
    public sealed class Hair { public string style, color, color2, mode; public double length, volume; public string bangs; public double? bangLen; public string strands; public double? strandLen; }
    public sealed class StyleColor { public string style, color; }
    public sealed class Jewel { public string style, color, ear, wrist, ring; }
    public sealed class Under { public string top, bottom; public List<string> colors; }
    public sealed class Appearance
    {
        public string baseBody; public Map<string> presets; public Map<double> morphs = new Map<double>(); public Skin skin; public string eyeColor; public Hair hair;
        public StyleColor facialHair; public Makeup makeup; public StyleColor glasses; public Under under; public Jewel jewel; public string stole, vest;
        public double height = 1; public List<Sculpt> sculpt; public Map<Outfit> outfits;
    }

    public sealed class Needs
    {
        public double ehseg, energia, higienia, mosdo, szorakozas, tarsasag;
        public double this[string n]
        {
            get { switch (n) { case "ehseg": return ehseg; case "energia": return energia; case "higienia": return higienia; case "mosdo": return mosdo; case "szorakozas": return szorakozas; case "tarsasag": return tarsasag; } throw new ArgumentException(n); }
            set { switch (n) { case "ehseg": ehseg = value; return; case "energia": energia = value; return; case "higienia": higienia = value; return; case "mosdo": mosdo = value; return; case "szorakozas": szorakozas = value; return; case "tarsasag": tarsasag = value; return; } throw new ArgumentException(n); }
        }
        public double Lowest => Math.Min(Math.Min(Math.Min(ehseg, energia), Math.Min(higienia, mosdo)), Math.Min(szorakozas, tarsasag));
    }
    public sealed class Skill { public int level; public double xp; }
    public sealed class School { public int grade; public double performance; public bool homework; }
    public sealed class Position { public double x, z, rotY; public double? h; }
    public sealed class Seat { public string objectId; public int slot; public Cell from; }
    public sealed class Pregnancy { public int daysLeft; public string otherParentId; }

    public sealed class Sim
    {
        public string id, firstName, lastName, stage; public int daysInStage; public bool agingEnabled;
        public Appearance appearance; public List<string> traits; public string aspiration; public bool aspirationDone; public Favorites favorites;
        public Needs needs; public List<Moodlet> moodlets; public Map<Skill> skills;
        [KeepNull] public CareerState career; [KeepNull] public School school;
        public Position position; public string location; [KeepNull] public Seat seat; public List<Cell> path; public List<QueuedAction> queue;
        public bool asleep, freeWill; public List<string> parentIds; [KeepNull] public string partnerId; [KeepNull] public Pregnancy pregnancy;
        public Map<double> stats; [KeepNull] public string workLog; public double idle;
        /// <summary>What they are doing now, or nothing.</summary>
        public QueuedAction Now => queue.Count > 0 ? queue[0] : null;
        public string FullName => lastName + " " + firstName;
    }

    public sealed class TileSurface { public string pattern, color; }
    public sealed class Wall { public string kind, variant, colorA, colorB, patternA, patternB, color, color2; }
    public sealed class ObjState { public bool off; public int stage; public double water, growth; [SkipZero] public int art; public bool auto; public int? portions; public double? quality, born; public bool bad; public string food; }
    public sealed class PlacedObject
    {
        public string id, defId; public double x, z; public int rot; public List<string> colors; public ObjState state = new ObjState();
        /// <summary>Stands on another object, at this height.</summary>
        public string on; public double y;
    }
    public sealed class LotSize { public int w, d; }
    public sealed class Roof { public string kind, pattern, color; public double pitch; public bool turn; }
    public sealed class Lot
    {
        public string id, name; public LotSize size; public double value; public List<TileSurface> tiles; public Map<Wall> walls; public Map<PlacedObject> objects;
        /// <summary>Taller walls of special buildings (churches); 0 = normal.</summary>
        [SkipZero] public double wallH; [SkipZero] public int levels; public Roof roof;
    }
    public sealed class Chat { public string a, b, id; public double p; public int seed; public bool bad, auto; public double wait; }
    public sealed class Mail { public string id, kind, from, title, text; public double? amount; public int? due; public int day; public bool read, done; }

    public static class Clock
    {
        public const int Day = 1440;
        public static readonly string[] Weekdays = { "Hétfő", "Kedd", "Szerda", "Csütörtök", "Péntek", "Szombat", "Vasárnap" };
        public static double AbsMinute(GameTime t) => (t.day - 1) * Day + t.minute;
        /// <summary>0 = Monday … 6 = Sunday.</summary>
        public static int Weekday(int day) => ((day - 1) % 7 + 7) % 7;
        public static bool IsWeekend(int day) => Weekday(day) >= 5;
        public static string Text(double minute) { int m = Js.Floor(minute); return (m / 60).ToString("00") + ":" + (m % 60).ToString("00"); }
        /// <summary>Moves the clock on; returns how many new days began. At normal speed one game minute is one real second.</summary>
        public static int Advance(GameTime t, double dtMin) { t.minute += dtMin; int n = 0; while (t.minute >= Day) { t.minute -= Day; t.day++; n++; } return n; }
    }
}
