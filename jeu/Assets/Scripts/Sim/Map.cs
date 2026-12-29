using System;

namespace Coop.Sim
{
    /// <summary>Disposition d'une arène : place de départ, piste de poursuite, place finale.</summary>
    public sealed class Map
    {
        public ArenaId Id;
        public string Name, Twist;
        public Region First, Track, Last;
        public Vec Start, LizardStart;
        /// <summary>Trajet sous terre du lézard, repris par les bots qui le suivent.</summary>
        public Vec[] Tunnel;
        /// <summary>Rochers ou épaves : x, z, rayon.</summary>
        public double[][] Rocks;
        /// <summary>Fleurs solaires : x, z, direction de chute.</summary>
        public double[][] Flowers;
        /// <summary>Mares : x, z, rayon.</summary>
        public double[][] Pools = Array.Empty<double[]>();
        public Vec[] Barrels = Array.Empty<Vec>();
        public Vec[] Cacti, Scraps;
        /// <summary>Positions des petites bêtes de l'arrivée, vague après vague.</summary>
        public Vec[][] Waves;
        private const int NestCount = 4;
        private Vec[] nests;

        /// <summary>Nids de l'Autruche : là où tombe l'ombre d'une fleur de la première place.</summary>
        public Vec[] Nests
        {
            get
            {
                if (nests != null) return nests;
                var spots = new System.Collections.Generic.List<Vec>();
                foreach (double[] f in Flowers)
                {
                    Vec shade = new Vec(f[0], f[1]).Along(f[2], Config.ShadeDistance);
                    if (Geo.Distance(shade, First.Center) < First.R - 2.5) spots.Add(shade);
                }
                for (int i = 0; spots.Count < NestCount && i < 12; i++)
                {
                    Vec at = First.Center.Along(i * 2.4, First.R * 0.62);
                    if (!spots.Exists(s => Geo.Distance(s, at) < 7) && Array.TrueForAll(Rocks, r => Geo.Distance(at, new Vec(r[0], r[1])) > r[2] + 2.5)) spots.Add(at);
                }
                spots.Sort((a, b) => Geo.Distance(b, Start).CompareTo(Geo.Distance(a, Start)));
                return nests = spots.ToArray();
            }
        }

        private static readonly Map[] All = { Dunes(), Pond(), Yard(), Party() };

        private static readonly Map[] Duels = { Clash(ArenaId.Dunes, true), Clash(ArenaId.Pools, true), Clash(ArenaId.Yard, true), Clash(ArenaId.Fair, true) };
        private static readonly Map[] Machines = { Clash(ArenaId.Dunes, false), Clash(ArenaId.Pools, false), Clash(ArenaId.Yard, false), Clash(ArenaId.Fair, false) };

        public static Map Of(ArenaId id) => All[(int)id];

        public static Map Of(Rules rules) => (!rules.Versus ? All : rules.Mode == ModeId.Duel ? Duels : Machines)[(int)rules.Arena];

        /// <summary>Place d'un combat entre équipes. Chaque élément a son double de l'autre côté du centre.</summary>
        private static Map Clash(ArenaId id, bool duel)
        {
            Map look = Of(id);
            double r = duel ? 12 : 15;
            var ground = new Region(0, 0, r);
            const double fall = Config.ShadeDistance;
            return new Map
            {
                Id = id, Name = look.Name, Twist = look.Twist, First = ground, Track = ground, Last = ground,
                Start = new Vec(3 - r, 0), LizardStart = new Vec(0, 0), Tunnel = Array.Empty<Vec>(), Scraps = Array.Empty<Vec>(), Waves = Array.Empty<Vec[]>(),
                Flowers = duel
                    ? new[] { new double[] { 5, -5.8, Math.PI }, new double[] { -5, 5.8, 0 } }
                    : new[] { new double[] { 0, -fall, Math.PI / 2 }, new double[] { 0, fall, -Math.PI / 2 } },
                Rocks = duel
                    ? Both(new double[] { -4.6, -3.2, id == ArenaId.Yard ? 1.5 : 1.3 })
                    : Both(new double[] { -7.6, -6.4, 1.6 }, new double[] { -7.4, 6, 1.3 }),
                Pools = id != ArenaId.Pools && id != ArenaId.Fair ? Array.Empty<double[]>() : Both(duel ? new double[] { -6.5, 1.6, 2 } : new double[] { -4.6, 10.4, 2.6 }),
                Barrels = id != ArenaId.Yard && id != ArenaId.Fair ? Array.Empty<Vec>() : duel ? new[] { new Vec(0, 0) } : new[] { new Vec(-7.5, 0), new Vec(7.5, 0) },
                Cacti = duel ? new[] { new Vec(-1, -10), new Vec(1, 10) } : new[] { new Vec(-7, -11), new Vec(7, 11) },
            };
        }

        private static double[][] Both(params double[][] spots)
        {
            var all = new double[spots.Length * 2][];
            for (int i = 0; i < spots.Length; i++)
            {
                all[i * 2] = spots[i];
                all[i * 2 + 1] = new[] { -spots[i][0], -spots[i][1], spots[i][2] };
            }
            return all;
        }

        /// <summary>Distance au bord de la zone de jeu, négative à l'intérieur.</summary>
        public double Outside(Vec p) => Math.Min(Gap(p, First), Math.Min(Gap(p, Track), Gap(p, Last)));

        private static double Gap(Vec p, Region r) => Geo.Distance(p, r.Axis(p)) - r.R;

        private static Map Dunes() => new Map
        {
            Id = ArenaId.Dunes, Name = "Dunes roses", Twist = "Beaucoup de fleurs solaires, donc beaucoup d’ombre à faire tomber.",
            First = new Region(0, 0, 17), Track = new Region(new Vec(12, 0), new Vec(52, -3), 5), Last = new Region(66, -3, 20),
            Start = new Vec(-13, 4), LizardStart = new Vec(8.5, 0.5),
            Tunnel = new[] { new Vec(14, 0), new Vec(50, -3), new Vec(64, -3) },
            Rocks = new[]
            {
                new double[] { -8, -10, 1.7 }, new double[] { 9, 10.5, 1.9 }, new double[] { 12.2, -7.5, 1.5 }, new double[] { -10.5, 10.5, 1.4 },
                new double[] { 53, 8.5, 1.8 }, new double[] { 79.5, 8.5, 2 }, new double[] { 81, -11, 1.7 }, new double[] { 57, -16, 1.9 }, new double[] { 67, -20, 1.5 },
            },
            Flowers = new[]
            {
                new double[] { 1.5, -10.5, Math.PI / 2 }, new double[] { 55, -4, 0.25 }, new double[] { 71, 9.5, -1.9 }, new double[] { 77, -4.5, -2.7 },
            },
            Cacti = new[] { new Vec(-14, -4), new Vec(24, 3), new Vec(41, -5.5), new Vec(63, 13.5), new Vec(84, -2) },
            Scraps = new[] { new Vec(20, -2), new Vec(26, 1), new Vec(31, -3), new Vec(37, 0), new Vec(43, -2), new Vec(48, 0) },
            Waves = new[]
            {
                new[] { new Vec(-4, 1), new Vec(-2.5, 5), new Vec(-4, 7.5) },
                new[] { new Vec(-2, -6), new Vec(2, 6), new Vec(-10, -5), new Vec(-1, 10) },
            },
        };

        private static Map Pond() => new Map
        {
            Id = ArenaId.Pools, Name = "Mares bleues", Twist = "Un lézard qui charge dans l’eau s’embourbe et reste sonné.",
            First = new Region(0, 0, 18), Track = new Region(new Vec(12, 2), new Vec(50, 9), 5.5), Last = new Region(65, 11, 20),
            Start = new Vec(-14, -3), LizardStart = new Vec(8, 1),
            Tunnel = new[] { new Vec(14, 2.5), new Vec(49, 9), new Vec(63, 11) },
            Rocks = new[] { new double[] { -11.5, -10.5, 1.5 }, new double[] { 13, -9.5, 1.6 }, new double[] { 82, 16, 1.7 }, new double[] { 52, 21, 1.6 }, new double[] { 70, -6, 1.6 } },
            Pools = new[]
            {
                new double[] { -5, 9.5, 3.6 }, new double[] { 5.5, -9, 3.4 }, new double[] { 31, 4.5, 2.4 },
                new double[] { 58, 1, 3.4 }, new double[] { 74, 8, 3.2 }, new double[] { 63, 21, 3.6 },
            },
            Flowers = new[] { new double[] { -3.5, -11, 1.3 }, new double[] { 53, 11, 0.2 }, new double[] { 79, 17, -2.5 } },
            Cacti = new[] { new Vec(-14, 6), new Vec(23, 7.5), new Vec(42, 4), new Vec(60, 27.5), new Vec(81, 3) },
            Scraps = new[] { new Vec(19, 1.5), new Vec(25, 5.5), new Vec(30, 8.6), new Vec(36, 4), new Vec(43, 9), new Vec(47, 7) },
            Waves = new[]
            {
                new[] { new Vec(-5, -2), new Vec(-3, 2.5), new Vec(-6, -6) },
                new[] { new Vec(0, 6), new Vec(2, -4), new Vec(-9, 4), new Vec(4, 4) },
            },
        };

        private static Map Yard() => new Map
        {
            Id = ArenaId.Yard, Name = "La Casse", Twist = "Trois coups sur un bidon solaire et tout saute autour. Éloigne-toi !",
            First = new Region(0, 0, 17), Track = new Region(new Vec(12, -2), new Vec(46, -14), 5.5), Last = new Region(60, -17, 20),
            Start = new Vec(-12, 6), LizardStart = new Vec(8, -1),
            Tunnel = new[] { new Vec(14, -3), new Vec(45, -14), new Vec(59, -17) },
            Rocks = new[]
            {
                new double[] { -9, -9.5, 1.9 }, new double[] { 10, 10, 2 }, new double[] { -5, 12.5, 1.6 }, new double[] { 29, -3.5, 1.3 },
                new double[] { 48, -3.5, 1.9 }, new double[] { 75, -10, 2 }, new double[] { 70, -31, 1.9 }, new double[] { 50, -29, 1.7 },
            },
            Barrels = new[] { new Vec(2, 6.5), new Vec(3.5, -8), new Vec(-4, -1.5), new Vec(56, -9), new Vec(66, -22), new Vec(54, -23) },
            Flowers = new[] { new double[] { 11.5, -9.5, 2.7 }, new double[] { 63, -4, -1.4 }, new double[] { 76, -21, 2.9 } },
            Cacti = new[] { new Vec(-14, -3), new Vec(22, -9), new Vec(38, -7), new Vec(45, -22), new Vec(63, -34) },
            Scraps = new[] { new Vec(17, -1), new Vec(20, -6), new Vec(25, -8), new Vec(31, -8), new Vec(37, -12.5), new Vec(42, -11) },
            Waves = new[]
            {
                new[] { new Vec(-4, 4), new Vec(-1, 9), new Vec(-7, 1) },
                new[] { new Vec(-2, -6), new Vec(5, 2), new Vec(-9, -4), new Vec(5, 9) },
            },
        };

        private static Map Party() => new Map
        {
            Id = ArenaId.Fair, Name = "La Fête", Twist = "Bidons, mare et fleurs : tout ce qui traîne sert d’arme.",
            First = new Region(0, 0, 18), Track = new Region(new Vec(12, 0), new Vec(52, 5), 5.5), Last = new Region(66, 6, 20),
            Start = new Vec(-13, -4), LizardStart = new Vec(8, 0),
            Tunnel = new[] { new Vec(14, 0.5), new Vec(50, 5), new Vec(64, 6) },
            Rocks = new[]
            {
                new double[] { -11, 10.5, 1.6 }, new double[] { 9.5, -11.5, 1.8 }, new double[] { 12, 10, 1.4 },
                new double[] { 53, -6.5, 1.8 }, new double[] { 80.5, 15, 1.7 }, new double[] { 68, -10.5, 1.6 }, new double[] { 60, 22, 1.5 },
            },
            Pools = new[] { new double[] { -6.5, 4.5, 3 }, new double[] { 73, 14, 3.2 } },
            Barrels = new[] { new Vec(0, -1.5), new Vec(9, 6), new Vec(59, 1), new Vec(74, 0) },
            Flowers = new[]
            {
                new double[] { -2, -12, Math.PI / 2 }, new double[] { 3, 12.5, -1.25 }, new double[] { 57, 18, -1.1 }, new double[] { 79, -3.5, 2.3 },
            },
            Cacti = new[] { new Vec(-15, 2), new Vec(24, 3.5), new Vec(42, 1), new Vec(66, 23.5), new Vec(84, 6) },
            Scraps = new[] { new Vec(20, 1), new Vec(26, 2.5), new Vec(31, 0.5), new Vec(37, 4), new Vec(43, 2.5), new Vec(48, 5.5) },
            Waves = new[]
            {
                new[] { new Vec(-3, -5), new Vec(-2, 8), new Vec(2, 3) },
                new[] { new Vec(3, -7), new Vec(6, 3), new Vec(-9, -10), new Vec(1, 9) },
            },
        };
    }
}
