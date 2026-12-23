using Everlife.Core;

namespace Everlife.Game
{
    /// <summary>
    /// The game's own line drawings (from src/ui/dom.ts) as SVG shapes in a 24 × 24 square: no fill, lines 2 wide with round ends, in the colour of the text.
    /// Badge shapes are filled instead.
    /// </summary>
    public static class Icons
    {
        /// <summary>Badge names. Heart: 24 × 24 in the colour of the mood. Logo: 64 × 64 with its own colours.</summary>
        public const string Heart = "sziv", Logo = "logo";
        public static readonly Map<string> Shape = new Map<string>
        {
            { "menu", "<path d='M4 7h16M4 12h16M4 17h16'/>" },
            { "save", "<path d='M5 4h11l3 3v13H5zM8 4v5h7V4M8 20v-6h8v6'/>" },
            { "exit", "<path d='M10 4H5v16h5M9 12h11M16 8l4 4-4 4'/>" },
            { "mail", "<path d='M3 6h18v12H3zM3 7l9 7 9-7'/>" },
            { "pipette", "<path d='M13.500 6.500l4 4M15.500 8.500l-9 9L4 20l2.500-.500M12 5l7 7M15.500 8.500L18 6a2 2 0 00-3-3l-2.500 2.500M4 20l1-3.500 8-8'/>" },
            { "church", "<path d='M12 2v5M10 4h4M6 21V13l6-6 6 6v8zM10 21v-4a2 2 0 014 0v4'/>" },
            { "home", "<path d='M4 11l8-7 8 7M6 10v10h12V10M10 20v-6h4v6'/>" },
            { "heart", "<path d='M12 20C5 14.5 3 11 4.6 7.6 6.2 4.6 10 5 12 8.2 14 5 17.800 4.6 19.400 7.6 21 11 19 14.500 12 20z'/>" },
            { "alaprajz", "<path d='M4 4h16v16H4zM4 11h7M11 4v10M15 20v-6h5'/>" },
            { "house", "<path d='M4 11l8-7 8 7M6 10v9h12v-9M10 19v-5h4v5'/>" },
            { "wall", "<path d='M4 6h16v12H4zM4 12h16M9 6v6M15 12v6M15 6v2'/>" },
            { "sofa", "<path d='M6 11V8a2 2 0 012-2h8a2 2 0 012 2v3M4 11a2 2 0 014 1v2h8v-2a2 2 0 014-1v7H4zM6 18v2M18 18v2'/>" },
            { "people", "<circle cx='9' cy='8' r='3'/><path d='M3.500 19c0-4 2-6 5.500-6s5.500 2 5.500 6'/><circle cx='17' cy='9.500' r='2.300'/><path d='M16.500 14c2.700 0 4.200 1.600 4.200 4.500'/>" },
            { "gear", "<circle cx='12' cy='12' r='3'/><path d='M12 3v3M12 18v3M3 12h3M18 12h3M5.600 5.600l2.100 2.100M16.300 16.300l2.100 2.100M18.400 5.600l-2.100 2.100M7.700 16.300l-2.100 2.100'/>" },
            { "pause", "<path d='M9 6v12M15 6v12'/>" },
            { "play", "<path d='M8 5.500l10 6.500-10 6.500z'/>" },
            { "ff", "<path d='M4.500 6l7 6-7 6zM12.500 6l7 6-7 6z'/>" },
            { "fff", "<path d='M3 7l5 5-5 5zM9.500 7l5 5-5 5zM16 7l5 5-5 5z'/>" },
            { "coin", "<circle cx='12' cy='12' r='8'/><path d='M10 8v8M14.500 8.500L10.500 12l4 3.500'/>" },
            { "food", "<path d='M7 4v16M5 4v4a2 2 0 004 0V4M16 20V4c-2.500 1.500-3 5-3 8h3'/>" },
            { "bolt", "<path d='M13 3L6 13h5l-1 8 8-11h-5z'/>" },
            { "drop", "<path d='M12 4c4 5 5.500 7.500 5.500 10a5.500 5.500 0 01-11 0C6.500 11.500 8 9 12 4z'/>" },
            { "wc", "<path d='M7 4v7h11M8 11c0 4 2 6 5 6s5-2 5-6M11 17v3h5'/>" },
            { "star", "<path d='M12 4l2.300 5 5.200.600-3.900 3.600 1.100 5.300L12 15.800l-4.700 2.700 1.100-5.300L4.500 9.600 9.700 9z'/>" },
            { "chat", "<path d='M4 6h16v10h-8l-4 4v-4H4z'/>" },
            { "turnl", "<path d='M5 12a7 7 0 107-7H6M9 2L6 5l3 3'/>" },
            { "turnr", "<path d='M19 12a7 7 0 11-7-7h6M15 2l3 3-3 3'/>" },
            { "top", "<path d='M12 4l8 4-8 4-8-4zM4 12l8 4 8-4M4 16l8 4 8-4'/>" },
            { "levels", "<path d='M4 19h16M4 13h16M4 7h16M7 7v12M17 7v12'/>" },
            { "roof", "<path d='M3 14L12 5l9 9M7 14l5-5 5 5M6 18h12'/>" },
            { "plus", "<path d='M12 5v14M5 12h14'/>" },
            { "minus", "<path d='M5 12h14'/>" },
            { "close", "<path d='M6 6l12 12M18 6L6 18'/>" },
            { "back", "<path d='M14 5l-7 7 7 7'/>" },
            { "rotate", "<path d='M19 12a7 7 0 11-2-5M19 4v4h-4'/>" },
            { "move", "<path d='M12 3v18M3 12h18M9 6l3-3 3 3M9 18l3 3 3-3M6 9l-3 3 3 3M18 9l3 3-3 3'/>" },
            { "check", "<path d='M5 13l4.500 4.500L19 7'/>" },
            { "undo", "<path d='M8 5L4 9l4 4M4 9h10a5 5 0 010 10h-3'/>" },
            { "redo", "<path d='M16 5l4 4-4 4M20 9H10a5 5 0 000 10h3'/>" },
            { "room", "<path d='M4 4h16v16H4zM4 14h5M14 4v6h6'/>" },
            { "door", "<path d='M7 20V4h10v16M4 20h16M14 12v.500'/>" },
            { "window", "<path d='M5 5h14v14H5zM12 5v14M5 12h14'/>" },
            { "hammer", "<path d='M4 20l8-8M10 6l3-2 6 6-2 3zM12 8l4 4'/>" },
            { "brush", "<path d='M19 4l-8 9M11 13c-3-1-5 1-5 3s-1 3-3 3c2 2 9 2 10-3 0-1.500-1-2.500-2-3z'/>" },
            { "floor", "<path d='M3 15l9-5 9 5-9 5zM7.500 12.500l9 5M16.500 12.500l-9 5'/>" },
            { "dice", "<rect x='4.500' y='4.500' width='15' height='15' rx='3'/><path d='M9 9v.100M15 9v.100M12 12v.100M9 15v.100M15 15v.100'/>" },
            { "reset", "<path d='M5 12a7 7 0 107-7H7M10 2L7 5l3 3'/>" },
            { "eye", "<path d='M3 12c3-5 6-7 9-7s6 2 9 7c-3 5-6 7-9 7s-6-2-9-7z'/><circle cx='12' cy='12' r='2.500'/>" },
            { "sell", "<path d='M4 12V4h8l8 8-8 8zM8 8v.100'/>" },
            { "copy", "<path d='M8 8h11v11H8zM5 15V5h10'/>" },
            { "brief", "<path d='M4 8h16v11H4zM9 8V5h6v3M4 13h16'/>" },
            { "sun", "<circle cx='12' cy='12' r='4'/><path d='M12 3v2M12 19v2M3 12h2M19 12h2M5.600 5.600L7 7M17 17l1.400 1.400M18.400 5.600L17 7M7 17l-1.400 1.400'/>" },
            { "target", "<circle cx='12' cy='12' r='7'/><circle cx='12' cy='12' r='2'/><path d='M12 2v3M12 19v3M2 12h3M19 12h3'/>" },
            { "search", "<circle cx='11' cy='11' r='6'/><path d='M16 16l4 4'/>" },
            { "trash", "<path d='M5 7h14M9 7V4h6v3M7 7l1 13h8l1-13'/>" },
            { "gift", "<path d='M4 9h16v4H4zM6 13v7h12v-7M12 9v11M12 9c-5 0-5-5-2-5 1.500 0 2 3 2 5zM12 9c5 0 5-5 2-5-1.500 0-2 3-2 5z'/>" },
        };
        public const string HeartShape = "<path fill='currentColor' d='M12 21C4 15 2 11 4 7c1.600-3.400 6-3 8 .500C14 4 18.400 3.600 20 7c2 4 0 8-8 14z'/>";
        public const string LogoShape = "<path d='M32 58C10 41 4 29 9 18c4-9 17-10 23 0 6-10 19-9 23 0 5 11-1 23-23 40z' fill='#e8674a'/><path d='M18 33l14-12 14 12v13H36v-8h-8v8H18z' fill='#fff8e6'/>";
    }
}
