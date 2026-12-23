using System.Collections.Generic;

namespace Everlife.Nature
{
    /// <summary>
    /// The sheet of small plant pictures (Resources/Nature/leaves_c and leaves_n, painted by Tools/nature): twigs with leaves, needles, blossoms, grasses.
    /// Places are counted in squares of 1/16 of the sheet from its lower left corner. Every picture grows upwards from the middle of its lower edge, except blossoms, which are seen from the front.
    ///   leaves_c: colour, alpha = shape. Grey (no colour of its own) = takes the player's colour: linear value x 4 is the factor. Everything with a colour of its own keeps it.
    ///   leaves_n: x and y of the surface direction, how much light shines through, how open the place is (ambient occlusion).
    /// </summary>
    public static class Sprites
    {
        public const int Grid = 16;
        public struct Sprite { public int x, y, w, h; /// <summary>Real height in metres.</summary>
            public double size; public double U0 => (x + 0.02) / Grid; public double U1 => (x + w - 0.02) / Grid; public double V0 => (y + 0.02) / Grid; public double V1 => (y + h - 0.02) / Grid; public double Width => size * w / h; }
        static readonly Dictionary<string, Sprite[]> all = new Dictionary<string, Sprite[]>();
        public static IEnumerable<KeyValuePair<string, Sprite[]>> All => all;
        public static Sprite[] Of(string name) => all[name];
        static void Row(string name, int x, int y, int w, int h, int n, double size) { var a = new Sprite[n]; for (int i = 0; i < n; i++) a[i] = new Sprite { x = x + i * w, y = y, w = w, h = h, size = size }; all[name] = a; }
        static Sprites()
        {
            Row("linden", 0, 0, 2, 2, 4, 0.5); Row("oak", 8, 0, 2, 2, 4, 0.5);
            Row("apple", 0, 2, 2, 2, 3, 0.42); Row("lindenBig", 6, 2, 2, 2, 2, 1.15); Row("oakBig", 10, 2, 2, 2, 1, 1.15); Row("appleBig", 12, 2, 2, 2, 1, 0.9); Row("blossom", 14, 2, 2, 2, 1, 0.42);
            Row("spruce", 0, 4, 2, 2, 4, 0.55); Row("pine", 8, 4, 2, 2, 2, 0.4); Row("spruceBig", 12, 4, 2, 2, 2, 1.2);
            Row("bush", 0, 6, 2, 2, 4, 0.3); Row("rose", 8, 6, 2, 2, 3, 0.3); Row("ivy", 14, 6, 2, 2, 1, 0.3);
            Row("palm", 0, 8, 2, 2, 1, 0.7); Row("ficus", 2, 8, 2, 2, 2, 0.24); Row("fern", 6, 8, 2, 2, 1, 0.35); Row("tuft", 8, 8, 2, 2, 4, 0.6);
            Row("seed", 0, 10, 1, 2, 4, 0.7); Row("poppyPlant", 4, 10, 1, 2, 1, 0.5); Row("cornPlant", 5, 10, 1, 2, 1, 0.5); Row("daisyPlant", 6, 10, 1, 2, 1, 0.5); Row("butterPlant", 7, 10, 1, 2, 1, 0.45); Row("sage", 8, 10, 1, 2, 1, 0.5); Row("yarrow", 9, 10, 1, 2, 1, 0.5); Row("dandelionPlant", 10, 10, 1, 2, 1, 0.3); Row("cloverPlant", 11, 10, 1, 2, 1, 0.3); Row("lavender", 12, 10, 1, 2, 2, 0.4); Row("stem", 14, 10, 1, 2, 2, 0.35);
            Row("roseBloom", 0, 12, 1, 1, 4, 0.085); Row("roseSide", 4, 12, 1, 1, 2, 0.085); Row("roseBud", 6, 12, 1, 1, 2, 0.05); Row("daisy", 8, 12, 1, 1, 2, 0.06); Row("marigold", 10, 12, 1, 1, 2, 0.06); Row("petunia", 12, 12, 1, 1, 2, 0.07); Row("tulip", 14, 12, 1, 1, 2, 0.08);
            Row("poppy", 0, 13, 1, 1, 2, 0.07); Row("cornflower", 2, 13, 1, 1, 1, 0.04); Row("buttercup", 3, 13, 1, 1, 1, 0.03); Row("cloverBloom", 4, 13, 1, 1, 1, 0.025); Row("dandelion", 5, 13, 1, 1, 1, 0.04); Row("cloverLeaf", 6, 13, 1, 1, 2, 0.05); Row("plantain", 8, 13, 1, 1, 1, 0.12); Row("fruit", 9, 13, 1, 1, 1, 0.07);
            Row("bedLeaf", 0, 14, 2, 2, 3, 0.22); Row("tomato", 6, 14, 2, 2, 1, 0.3); Row("carrot", 8, 14, 2, 2, 1, 0.3); Row("lettuce", 10, 14, 2, 2, 1, 0.16); Row("paprika", 12, 14, 2, 2, 1, 0.28); Row("litter", 14, 14, 2, 2, 1, 0.4);
        }
    }
}
