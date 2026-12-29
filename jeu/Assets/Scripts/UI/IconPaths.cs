using System;
using System.Collections.Generic;
using System.Globalization;

namespace Coop.UI
{
    /// <summary>Tracé d'une icône en coordonnées 0..24, y vers le bas. Une couleur nulle n'est pas dessinée, vide vaut la couleur courante.</summary>
    internal sealed class IconShape
    {
        public string Fill, Stroke;
        public readonly List<List<float[]>> Loops = new List<List<float[]>>();
        public readonly List<bool> Closed = new List<bool>();
        public readonly List<int[]> Triangles = new List<int[]>();
    }

    /// <summary>Icônes du prototype : lecture des chemins SVG (M L H V C S A Z) et triangulation.</summary>
    internal static class IconPaths
    {
        public const float StrokeWidth = 2.4f;
        private const string Current = "";
        private const int CurveSteps = 10;
        private const double ArcStep = Math.PI / 12;

        private static readonly Dictionary<string, List<IconShape>> Cache = new Dictionary<string, List<IconShape>>();

        public static readonly Dictionary<string, string[][]> Source = new Dictionary<string, string[][]>
        {
            { "star", new[] { P("M12 1l3.4 7 7.6 1-5.6 5.3 1.4 7.7-6.8-3.7-6.8 3.7 1.4-7.7L1 9l7.6-1z", Current) } },
            { "cart", new[] { P("M2 9h11l3-5h3l3 7v5H2z", Current), P("M6 12a5 5 0 1 0 0 10 5 5 0 0 0 0-10zM18 12a5 5 0 1 0 0 10 5 5 0 0 0 0-10z", "#2a1650"), P("M6 14a3 3 0 1 0 0 6 3 3 0 0 0 0-6zM18 14a3 3 0 1 0 0 6 3 3 0 0 0 0-6z", Current) } },
            { "battery", new[] { P("M9 1h6v3h4v19H5V4h4z", Current), P("M13 7l-6 7h4l-1 6 7-8h-4z", "#2a1650") } },
            { "beacon", new[] { P("M12 3a5 5 0 1 0 0 10 5 5 0 0 0 0-10z", Current), P("M10.5 14h3v4h5v4h-13v-4h5z", Current), P("M4 8H1M23 8h-3M5 2l1 1M19 2l-1 1", null, Current) } },
            { "crab", new[] { P("M12 10c5 0 8 3 8 6s-3 6-8 6-8-3-8-6 3-6 8-6z", Current), P("M6 11C1 10 0 5 3 1l2 4 4-2c1 4 0 7-3 8z", Current), P("M18 11c5-1 6-6 3-10l-2 4-4-2c-1 4 0 7 3 8z", Current), P("M9 13a1.5 1.5 0 1 0 0 3 1.5 1.5 0 0 0 0-3zM15 13a1.5 1.5 0 1 0 0 3 1.5 1.5 0 0 0 0-3z", "#2a1650") } },
            { "ostrich", new[] { P("M8 23V11a5.5 5.5 0 0 1 11-1l4 2-4 3c-1 1-3 1-5 1l1 7z", Current), P("M10 5L7 1M13 4V0M16 5l3-4", null, Current), P("M14.5 8.5a1.5 1.5 0 1 0 0 3 1.5 1.5 0 0 0 0-3z", "#2a1650") } },
            { "cat", new[] { P("M3 2l5 4h8l5-4v11a9 9 0 0 1-18 0z", Current), P("M8 11a1.6 2 0 1 0 0 4 1.6 2 0 0 0 0-4zM16 11a1.6 2 0 1 0 0 4 1.6 2 0 0 0 0-4zM10.5 17h3l-1.500 2z", "#2a1650") } },
            { "train", new[] { P("M8 7a6 6 0 1 0 0 12 6 6 0 0 0 0-12z", Current), P("M15 11h8v6a3 3 0 0 1-3 3h-3a3 3 0 0 1-3-3z", Current), P("M6 8L4 3M10 8l2-5", null, Current), P("M6 10.500a1.500 1.500 0 1 0 0 3 1.500 1.500 0 0 0 0-3zM10.500 10.500a1.500 1.500 0 1 0 0 3 1.500 1.500 0 0 0 0-3z", "#2a1650") } },
            { "octopus", new[] { P("M12 2c5 0 8 3.500 8 8 0 2-1 4-2 5H6c-1-1-2-3-2-5 0-4.500 3-8 8-8z", Current), P("M7 14c0 4-2 6-5 5M10 15c0 4-1 6-3 8M14 15c0 4 1 6 3 8M17 14c0 4 2 6 5 5", null, Current), P("M9 8a1.500 1.500 0 1 0 0 3 1.500 1.500 0 0 0 0-3zM15 8a1.500 1.500 0 1 0 0 3 1.500 1.500 0 0 0 0-3z", "#2a1650") } },
            { "mole", new[] { P("M5 19c0-10 3-16 7-16s7 6 7 16z", Current), P("M1 23c1-4 5-5 11-5s10 1 11 5z", Current), P("M9 8a1.200 1.200 0 1 0 0 2.400 1.200 1.200 0 0 0 0-2.400zM15 8a1.200 1.200 0 1 0 0 2.400 1.200 1.200 0 0 0 0-2.400zM12 11.500a2.500 1.800 0 1 0 0 3.600 2.500 1.800 0 0 0 0-3.600z", "#2a1650") } },
            { "duel", new[] { P("M4 3l14 14M20 3L6 17M14 20l7-7M3 13l7 7", null, Current), P("M19 17a2.4 2.4 0 1 0 0 4.8 2.4 2.4 0 0 0 0-4.8zM5 17a2.4 2.4 0 1 0 0 4.8 2.4 2.4 0 0 0 0-4.8z", Current) } },
            { "sunfight", new[] { P("M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10z", Current), P("M3 3a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM3 10a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM3 17a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM21 3a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM21 10a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM21 17a2 2 0 1 0 0 4 2 2 0 0 0 0-4z", Current) } },
            { "road", new[] { P("M5 21c1-7 14-3 14-9S7 9 7 4", null, Current), P("M5 17a3 3 0 1 0 0 6 3 3 0 0 0 0-6z", Current), P("M7 1h8l-2 2.5 2 2.5H7z", Current) } },
            { "nest", new[] { P("M7 4c-2 0-4 3-4 7h8c0-4-2-7-4-7zM17 4c-2 0-4 3-4 7h8c0-4-2-7-4-7z", Current), P("M12 1.500c-2.500 0-4.200 4-4.200 9.500h8.400c0-5.500-1.700-9.500-4.200-9.500z", Current, "#2a1650"), P("M1 12h22c0 6-4 10-11 10S1 18 1 12z", Current), P("M3 15.500l4 3 5-3 5 3 4-3", null, "#2a1650") } },
            { "moon", new[] { P("M15 2A10 10 0 1 0 22 16 8.500 8.500 0 0 1 15 2z", Current) } },
            { "gust", new[] { P("M2 8h12a3 3 0 1 0-3-3M2 13h17a3 3 0 1 1-3 3M2 18h9a2.500 2.500 0 1 1-2.500 2.500", null, Current) } },
            { "ember", new[] { P("M12 1c1 5 7 7 7 14a7 7 0 0 1-14 0c0-4 2-5 3-8 1 2 2 2 2 3 2-3 2-6 2-9z", Current) } },
            { "bomb", new[] { P("M10 8a7 7 0 1 0 0 14 7 7 0 0 0 0-14z", Current), P("M14 9l3-4c1-2 3-2 4 0", null, Current) } },
            { "chest", new[] { P("M3 11c0-5 2-7 5-7h8c3 0 5 2 5 7z", Current), P("M2 12.500h20V21H2z", Current), P("M10 10.500h4v5h-4z", "#2a1650") } },
            { "sun", new[] { P("M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10z", Current), P("M12 1v3M12 20v3M1 12h3M20 12h3M4 4l2 2M18 18l2 2M4 20l2-2M18 6l2-2", null, Current) } },
            { "horn", new[] { P("M3 20c9 1 17-5 18-17-3 6-8 8-14 8-3 3-4 6-4 9z", Current) } },
            { "tail", new[] { P("M2 15c5 5 11 3 13-3l2-1c-1 8-10 13-15 9z", "#8fe01e"), P("M17 2l2 3 4 0-2 4 1 4-4-1-4 2 0-4-3-3 4-1z", "#ffd23a") } },
            { "machine", new[] { P("M4 13h16v7H4z", "#7a5cf0"), P("M12 3a6 6 0 1 0 0 12 6 6 0 0 0 0-12z", "#ff4fa0"), P("M12 6a3 3 0 1 0 0 6 3 3 0 0 0 0-6z", "#fff6e0") } },
            { "scrap", new[] { P("M4 9l7-5 8 3 1 8-7 6-8-3z", "#19b8a6"), P("M9 10l5-1 2 4-4 3-4-2z", "#fff6e0") } },
            { "lizard", new[] { P("M3 13c0-5 5-8 10-7l5-3-1 5 5 3-5 2c0 5-5 7-9 7s-5-3-5-7z", Current) } },
            { "flower", new[] { P("M12 2l3 5 6 0-3 5 3 5-6 0-3 5-3-5-6 0 3-5-3-5 6 0z", Current), P("M12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z", "#2a1650") } },
            { "heart", new[] { P("M12 21C4 15 2 11 2 8a5 5 0 0 1 10-2 5 5 0 0 1 10 2c0 3-2 7-10 13z", Current) } },
            { "pause", new[] { P("M5 3h5v18H5zM14 3h5v18h-5z", Current) } },
            { "gear", new[] { P("M10 1h4l1 4 3 1 3-2 2 4-3 3v2l3 3-2 4-3-2-3 1-1 4h-4l-1-4-3-1-3 2-2-4 3-3v-2l-3-3 2-4 3 2 3-1z", Current), P("M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", "#2a1650") } },
            { "team", new[] { P("M12 2a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM5 21c0-6 3-9 7-9s7 3 7 9z", Current), P("M4 5a3 3 0 1 0 0 6 3 3 0 0 0 0-6zM20 5a3 3 0 1 0 0 6 3 3 0 0 0 0-6zM0 19c0-4 1-6 4-6l1 1c-1 1-2 3-2 5zM24 19c0-4-1-6-4-6l-1 1c1 1 2 3 2 5z", Current) } },
            { "swap", new[] { P("M3 8h15M14 3l5 5-5 5M21 17H6M10 12l-5 5 5 5", null, Current) } },
            { "back", new[] { P("M21 12H5M12 4l-8 8 8 8", null, Current) } },
            { "previous", new[] { P("M16 3L6 12l10 9z", Current) } },
            { "next", new[] { P("M8 3l10 9-10 9z", Current) } },
            { "clock", new[] { P("M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20z", null, Current), P("M12 7v6l4 2", null, Current) } },
            { "roz", new[] { P("M5 21V9l5-6h9v18z", null, Current), P("M8 10l3-4h5v5H8zM13 14h4v2h-4z", Current) } },
            { "magpie", new[] { P("M4 3h5v9a3 3 0 0 0 6 0V3h5v9a8 8 0 0 1-16 0z", Current) } },
            { "carom", new[] { P("M3 20l6-9 5 7 7-14", null, Current), P("M20 1a3 3 0 1 0 0 6 3 3 0 0 0 0-6z", Current) } },
            { "drip", new[] { P("M12 2c5 7 7 9 7 13a7 7 0 0 1-14 0c0-4 2-6 7-13z", Current) } },
            { "bumper", new[] { P("M4 4c5 3 11 3 16 0c-3 5-3 11 0 16c-5-3-11-3-16 0c3-5 3-11 0-16z", Current) } },
            { "lido", new[] { P("M6 15C7 8 12 4 20 3c-3 4-3 8-1 12z", Current), P("M2 20c3-3 5-3 7 0c2 2 4 2 6 0c2-3 5-3 7 0", null, Current) } },
            { "glare", new[] { P("M9 3a6 6 0 1 0 0 12 6 6 0 0 0 0-12z", Current), P("M14 14l7 7M18 8h4M9 18v4", null, Current) } },
            { "mizzle", new[] { P("M7 14a5 5 0 0 1 0-10h11a5 5 0 0 1 0 10z", Current), P("M11 2a5 5 0 1 0 0 10 5 5 0 0 0 0-10z", Current), P("M8 17l-1 4M13 17l-1 4M18 17l-1 4", null, Current) } },
            { "patch", new[] { P("M4 4h16v16H4z", null, Current), P("M9 9h6v6H9z", Current) } },
            { "cushion", new[] { P("M10 6a8 8 0 1 0 0 16 8 8 0 0 0 0-16z", Current), P("M15 7l3-5 4 3-4 5z", Current) } },
            { "snorkel", new[] { P("M18 2v13a5 5 0 0 1-10 0v-1", null, Current), P("M3 9h9v5H3z", Current) } },
            { "buoy", new[] { P("M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z", null, Current), P("M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", null, Current), P("M12 3v5M12 16v5M3 12h5M16 12h5", null, Current) } },
            { "lens", new[] { P("M10 3a7 7 0 1 0 0 14 7 7 0 0 0 0-14z", null, Current), P("M15 15l6 6", null, Current) } },
            { "shades", new[] { P("M2 8h9v3a4.5 4.5 0 0 1-9 0z", Current), P("M13 8h9v3a4.5 4.5 0 0 1-9 0z", Current), P("M2 8h20", null, Current) } },
            { "can", new[] { P("M7 9h9v11H7z", Current), P("M16 15l5-7M18 5l5 4M7 11a4 4 0 0 0 0 7", null, Current) } },
            { "leash", new[] { P("M3 4h11v9H3z", Current), P("M14 11c5 0 7 3 5 6", null, Current), P("M18 17a2 2 0 1 0 0 4 2 2 0 0 0 0-4z", Current) } },
            { "klaxon", new[] { P("M5 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", Current), P("M9 9l13-6v18L9 15z", Current) } },
            { "parasol", new[] { P("M2 12C2 6 6 3 12 3S22 6 22 12z", Current), P("M12 12v7a2 2 0 0 0 4 0", null, Current) } },
            { "magnet", new[] { P("M4 8h5v4a3 3 0 0 0 6 0V8h5v4a8 8 0 0 1-16 0z", Current), P("M4 2h5v4H4zM15 2h5v4h-5z", Current) } },
            { "spring", new[] { P("M6 3h12M6 7l12 3-12 3 12 3-12 3M6 22h12", null, Current) } },
            { "dice", new[] { P("M5 3h14l2 2v14l-2 2H5l-2-2V5z", Current), P("M8 6a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM12 10a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM16 14a2 2 0 1 0 0 4 2 2 0 0 0 0-4z", "#2a1650") } },
            { "flask", new[] { P("M9 1h6v4H9z", Current), P("M12 6c5 0 8 4 8 8s-3 8-8 8-8-4-8-8 3-8 8-8z", Current), P("M9 11a2 2 0 1 0 0 4 2 2 0 0 0 0-4z", "#fff6e0") } },
            { "alarm", new[] { P("M12 6a8 8 0 1 0 0 16 8 8 0 0 0 0-16z", null, Current), P("M12 10v4l3 2", null, Current), P("M2 7l4-5 3 2-4 5zM22 7l-4-5-3 2 4 5z", Current) } },
            { "boots", new[] { P("M7 2h7v11l6 3v6H6l1-9z", Current), P("M8 18h10", null, "#2a1650") } },
            { "nut", new[] { P("M7 3h10l5 9-5 9H7l-5-9z", Current), P("M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", "#2a1650") } },
            { "shop", new[] { P("M4 3h16l3 6H1z", Current), P("M4 11h16v11h-5v-8H9v8H4z", Current) } },
            { "trophy", new[] { P("M7 3h10v6a5 5 0 0 1-10 0z", Current), P("M7 5H3c0 4 2 5 5 5M17 5h4c0 4-2 5-5 5", null, Current), P("M11 13h2v5h4v3H7v-3h4z", Current) } },
            { "calendar", new[] { P("M3 5h18v16H3z", null, Current), P("M3 5h18v5H3z", Current), P("M8 2v4M16 2v4", null, Current), P("M7 13h4v4H7zM14 13h3v3h-3z", Current) } },
            { "map", new[] { P("M2 5l6-2 8 2 6-2v16l-6 2-8-2-6 2z", null, Current), P("M8 3v16M16 5v16", null, Current) } },
            { "rage", new[] { P("M12 1c2 5 8 7 8 13a8 8 0 0 1-16 0c0-3 1-5 3-7l2 4c1-3 2-6 3-10z", Current), P("M7 12l4 2-3 2zM17 12l-4 2 3 2z", "#2a1650") } },
            { "swarm", new[] { P("M7 2a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM18 6a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM9 13a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9z", Current), P("M7 5h1M18 9h1M9 17h1", null, "#2a1650") } },
            { "barrel", new[] { P("M7 2h10c3 5 3 15 0 20H7C4 17 4 7 7 2z", Current), P("M5 8h14M5 16h14", null, "#2a1650") } },
            { "water", new[] { P("M2 8c3-3 4-3 6 0s4 3 6 0 5-3 8 0M2 16c3-3 4-3 6 0s4 3 6 0 5-3 8 0", null, Current) } },
            { "camp", new[] { P("M12 3l11 18h-6l-5-10-5 10H1z", Current) } },
            { "shield", new[] { P("M12 2l9 3v6c0 6-4 9-9 11-5-2-9-5-9-11V5z", Current) } },
            { "hammer", new[] { P("M4 3h12l4 4v3H4z", Current), P("M9 10h4v12H9z", Current) } },
            { "sling", new[] { P("M5 8v2a7 7 0 0 0 14 0V8M12 17v5", null, Current), P("M12 3a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", Current) } },
            { "wrench", new[] { P("M15 2a6 6 0 0 0-6 8l-7 8 4 4 8-7a6 6 0 0 0 8-6l-4 4-4-1-1-4 4-4z", Current) } },
            { "lock", new[] { P("M4 11h16v11H4z", Current), P("M8 11V7a4 4 0 0 1 8 0v4", null, Current), P("M11 14h2v5h-2z", "#2a1650") } },
            { "online", new[] { P("M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20z", null, Current), P("M2 12h20M12 2c-7 5-7 15 0 20 7-5 7-15 0-20z", null, Current) } },
            { "check", new[] { P("M4 13l5 5L20 6", null, Current) } },
            { "bust", new[] { P("M12 2a5 5 0 1 0 0 10 5 5 0 0 0 0-10zM3 22c0-6 4-8 9-8s9 2 9 8z", Current) } },
            { "bell", new[] { P("M12 2a7 7 0 0 1 7 7v6l3 4H2l3-4V9a7 7 0 0 1 7-7z", Current), P("M9 20h6a3 3 0 0 1-6 0z", Current) } },
            { "headlight", new[] { P("M10 4v16a8 8 0 0 1 0-16z", Current), P("M13 6l9-2M13 10h9M13 14h9M13 18l9 2", null, Current) } },
            { "airbag", new[] { P("M9 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z", Current), P("M21 4v16", null, Current), P("M6 8a5 5 0 0 1 4-2v2a3 3 0 0 0-3 2z", "#2a1650") } },
            { "trap", new[] { P("M7 6h10l5 8-5 8H7l-5-8z", Current), P("M12 11a3 3 0 1 0 0 6 3 3 0 0 0 0-6z", "#2a1650"), P("M12 6c0-3 2-4 5-4", null, Current) } },
            { "orbit", new[] { P("M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", Current), P("M3 12a9 9 0 0 1 9-9M21 12a9 9 0 0 1-9 9", null, Current), P("M15 1h5v5h-5zM4 18h5v5H4z", Current) } },
            { "plate", new[] { P("M4 4l5-2 3 2 3-2 5 2v9c0 5-4 8-8 9-4-1-8-4-8-9z", Current), P("M8 8h3v3H8zM13 8h3v3h-3zM8 13h3v3H8zM13 13h3v3h-3z", "#2a1650") } },
            { "twin", new[] { P("M8 9a6 6 0 1 0 0 12 6 6 0 0 0 0-12z", Current), P("M18 3a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", Current) } },
            { "firework", new[] { P("M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", Current), P("M12 1v4M12 19v4M1 12h4M19 12h4M4 4l3 3M17 17l3 3M20 4l-3 3M7 17l-3 3", null, Current) } },
            { "return", new[] { P("M20 19a8 8 0 0 0-8-11H5", null, Current), P("M9 2v12L1 8z", Current) } },
            { "trampoline", new[] { P("M2 14h20M5 14v7M19 14v7", null, Current), P("M12 1l5 6h-3v5h-4V7H7z", Current) } },
            { "glue", new[] { P("M3 3h18v5c0 3-3 3-3 6 0 3-4 3-4 0 0-2-3-2-3 1v5c0 3-4 3-4 0v-6C7 11 3 11 3 8z", Current) } },
            { "burst", new[] { P("M12 1l3 6 7-2-3 6 4 5-7 1-1 6-5-4-6 3 1-7-4-5 6-2z", Current) } },
            { "bounce", new[] { P("M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z", Current), P("M5 5a10 10 0 0 0 0 14M19 5a10 10 0 0 1 0 14", null, Current) } },
            { "bumpercar", new[] { P("M3 12l3-6h7l2 6h6v6H3z", Current), P("M1 20h22M18 12V2", null, Current) } },
            { "wake", new[] { P("M8 13C9 7 12 3 18 2c-2 3-2 7 0 11z", Current), P("M1 17c3-3 5-3 7 0s5 3 7 0 5-3 8 0M4 22h15", null, Current) } },
            { "nose", new[] { P("M2 12l8-7c7-1 11 3 12 7-1 4-5 8-12 7z", Current), P("M15 8a2 2 0 1 0 0 4 2 2 0 0 0 0-4z", "#2a1650"), P("M6 14h9l-3 3H8z", "#2a1650") } },
            { "bite", new[] { P("M2 4h20v5l-3 4-3-4-4 4-4-4-3 4-3-4z", Current), P("M4 20l3-5 3 5 2-5 2 5 3-5 3 5v2H4z", Current) } },
            { "prism", new[] { P("M11 4l8 15H3z", Current), P("M1 9l5 2M17 9l6-4M18 12h5M20 16l3 2", null, Current) } },
            { "thermos", new[] { P("M8 2h8v4H8zM6 8h12v12l-2 3H8l-2-3z", Current), P("M8 13h8v3H8z", "#2a1650") } },
            { "umbrella", new[] { P("M1 12C2 6 6 3 12 3s10 3 11 9l-4-2-3 2-4-2-4 2-3-2z", Current), P("M12 11v8a3 3 0 0 0 6 0", null, Current) } },
            { "storm", new[] { P("M6 12a5 5 0 0 1 0-9h12a5 5 0 0 1 0 9z", Current), P("M13 11l-6 7h4l-2 6 8-9h-4l2-4z", Current) } },
            { "hail", new[] { P("M6 12a5 5 0 0 1 0-9h12a5 5 0 0 1 0 9z", Current), P("M4 15l3 1 0 3-3 1-2-2zM12 17l3 1 0 3-3 1-2-2zM19 14l3 1 0 3-3 1-2-2z", Current) } },
        };

        private static string[] P(string d, string fill, string stroke = null) => new[] { d, fill, stroke };

        public static List<IconShape> Get(string name)
        {
            if (Cache.TryGetValue(name, out List<IconShape> shapes)) return shapes;
            shapes = new List<IconShape>();
            foreach (string[] path in Source[name])
            {
                var shape = new IconShape { Fill = path[1], Stroke = path[2] };
                Parse(path[0], shape);
                if (shape.Fill != null)
                    foreach (List<float[]> loop in shape.Loops) shape.Triangles.Add(Triangulate(loop));
                shapes.Add(shape);
            }
            Cache[name] = shapes;
            return shapes;
        }

        private static void Parse(string d, IconShape shape)
        {
            int i = 0;
            char command = 'M';
            double x = 0, y = 0, startX = 0, startY = 0, controlX = 0, controlY = 0;
            List<float[]> loop = null;

            double Number()
            {
                while (d[i] == ' ' || d[i] == ',') i++;
                int from = i;
                if (d[i] == '-') i++;
                while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.')) i++;
                return double.Parse(d.Substring(from, i - from), CultureInfo.InvariantCulture);
            }

            void Add(double px, double py)
            {
                if (loop == null)
                {
                    loop = new List<float[]> { new[] { (float)x, (float)y } };
                    shape.Loops.Add(loop);
                    shape.Closed.Add(false);
                }
                float[] last = loop[loop.Count - 1];
                if (Math.Abs(last[0] - px) > 1e-3 || Math.Abs(last[1] - py) > 1e-3) loop.Add(new[] { (float)px, (float)py });
            }

            while (i < d.Length)
            {
                if (d[i] == ' ' || d[i] == ',') { i++; continue; }
                if (char.IsLetter(d[i])) command = d[i++];
                bool relative = char.IsLower(command);
                char kind = char.ToUpperInvariant(command);
                if (kind == 'Z')
                {
                    if (loop != null)
                    {
                        shape.Closed[shape.Closed.Count - 1] = true;
                        float[] first = loop[0], last = loop[loop.Count - 1];
                        if (loop.Count > 1 && Math.Abs(first[0] - last[0]) < 1e-3 && Math.Abs(first[1] - last[1]) < 1e-3) loop.RemoveAt(loop.Count - 1);
                    }
                    x = startX;
                    y = startY;
                    loop = null;
                    continue;
                }
                double ox = relative ? x : 0, oy = relative ? y : 0;
                switch (kind)
                {
                    case 'M':
                        x = ox + Number();
                        y = oy + Number();
                        startX = x;
                        startY = y;
                        loop = null;
                        command = relative ? 'l' : 'L';
                        break;
                    case 'L':
                    {
                        double nx = ox + Number(), ny = oy + Number();
                        Add(nx, ny);
                        x = nx;
                        y = ny;
                        break;
                    }
                    case 'H':
                    {
                        double nx = ox + Number();
                        Add(nx, y);
                        x = nx;
                        break;
                    }
                    case 'V':
                    {
                        double ny = oy + Number();
                        Add(x, ny);
                        y = ny;
                        break;
                    }
                    case 'C':
                    case 'S':
                    {
                        double ax = 2 * x - controlX, ay = 2 * y - controlY;
                        if (kind == 'C') { ax = ox + Number(); ay = oy + Number(); }
                        double bx = ox + Number(), by = oy + Number(), ex = ox + Number(), ey = oy + Number();
                        for (int s = 1; s <= CurveSteps; s++)
                        {
                            double t = (double)s / CurveSteps, u = 1 - t;
                            Add(u * u * u * x + 3 * u * u * t * ax + 3 * u * t * t * bx + t * t * t * ex,
                                u * u * u * y + 3 * u * u * t * ay + 3 * u * t * t * by + t * t * t * ey);
                        }
                        controlX = bx;
                        controlY = by;
                        x = ex;
                        y = ey;
                        break;
                    }
                    case 'A':
                    {
                        double rx = Number(), ry = Number();
                        Number();
                        bool large = Number() != 0, sweep = Number() != 0;
                        double ex = ox + Number(), ey = oy + Number();
                        Arc(x, y, ex, ey, Math.Max(rx, ry), large, sweep, Add);
                        x = ex;
                        y = ey;
                        break;
                    }
                    default:
                        throw new FormatException("Commande de chemin inconnue : " + command);
                }
                if (kind != 'C' && kind != 'S') { controlX = x; controlY = y; }
            }
        }

        /// <summary>Arc circulaire SVG converti en segments.</summary>
        private static void Arc(double x0, double y0, double x1, double y1, double r, bool large, bool sweep, Action<double, double> add)
        {
            double hx = (x0 - x1) / 2, hy = (y0 - y1) / 2;
            double half = hx * hx + hy * hy;
            if (half < 1e-9) return;
            r = Math.Max(r, Math.Sqrt(half));
            double k = Math.Sqrt(Math.Max(0, (r * r - half) / half)) * (large == sweep ? -1 : 1);
            double cx = k * hy + (x0 + x1) / 2, cy = -k * hx + (y0 + y1) / 2;
            double a0 = Math.Atan2(y0 - cy, x0 - cx);
            double span = Math.Atan2(y1 - cy, x1 - cx) - a0;
            if (sweep && span < 0) span += Math.PI * 2;
            if (!sweep && span > 0) span -= Math.PI * 2;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(span) / ArcStep));
            for (int s = 1; s <= steps; s++)
            {
                double a = a0 + span * s / steps;
                add(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r);
            }
        }

        public static float Area(IReadOnlyList<float[]> loop)
        {
            float area = 0;
            for (int i = 0; i < loop.Count; i++)
            {
                float[] a = loop[i], b = loop[(i + 1) % loop.Count];
                area += a[0] * b[1] - b[0] * a[1];
            }
            return area / 2;
        }

        private static float Cross(float[] a, float[] b, float[] c) =>
            (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);

        /// <summary>Découpe par oreilles d'un polygone simple, sans trou.</summary>
        private static int[] Triangulate(List<float[]> loop)
        {
            var left = new List<int>();
            for (int i = 0; i < loop.Count; i++) left.Add(i);
            float turn = Math.Sign(Area(loop));
            var result = new List<int>();
            while (left.Count > 3)
            {
                bool cut = false;
                for (int i = 0; i < left.Count && !cut; i++)
                {
                    int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                    float[] a = loop[ia], b = loop[ib], c = loop[ic];
                    float bend = Cross(a, b, c) * turn;
                    if (bend < -1e-5f) continue;
                    bool ear = true;
                    foreach (int j in left)
                    {
                        if (j == ia || j == ib || j == ic || bend <= 1e-5f) continue;
                        float[] p = loop[j];
                        if (Cross(a, b, p) * turn > 1e-5f && Cross(b, c, p) * turn > 1e-5f && Cross(c, a, p) * turn > 1e-5f) { ear = false; break; }
                    }
                    if (!ear) continue;
                    result.Add(ia);
                    result.Add(ib);
                    result.Add(ic);
                    left.RemoveAt(i);
                    cut = true;
                }
                if (!cut) break;
            }
            if (left.Count == 3) result.AddRange(left);
            return result.ToArray();
        }
    }
}
