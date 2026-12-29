using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Couleurs et décor d'une arène.</summary>
    public sealed class Scenery
    {
        public Color SandLow, SandHigh, SandDeep, SandFar, Sky, Haze;
        /// <summary>Lumière du ciel, du sol, du soleil et liseré, en valeurs linéaires.</summary>
        public Color Above, Below, Sun, Rim;
        /// <summary>Cabanes : x, z, tour.</summary>
        public float[][] Huts;
        /// <summary>Fleurs géantes enfouies : x, z, taille, tour.</summary>
        public float[][] Relics;
        /// <summary>Place du camion : x, z, tour.</summary>
        public float[] Truck;
        /// <summary>Part de touffes d'herbe parmi les petits détails, de 0 à 1.</summary>
        public float Green;
        public bool Wrecks;
        /// <summary>Stands de fête : x, z, tour. Nul hors de la fête foraine.</summary>
        public float[][] Booths;
        /// <summary>Grandes roues : x, z, tour en degrés, taille.</summary>
        public float[][] Wheels;
        /// <summary>Guirlandes : x et z du premier mât, puis du second.</summary>
        public float[][] Garlands;

        private static readonly Scenery[] All = { Dunes(), Pools(), Yard(), Fair() };

        public static Scenery Of(ArenaId id) => All[(int)id];

        /// <summary>La même arène sous l'aléa du niveau : nuit bleue, canicule dorée, poussière ou lueur des braises.</summary>
        public Scenery Under(Coop.Sim.Hazard hazard)
        {
            switch (hazard)
            {
                case Coop.Sim.Hazard.Night: return Lit(new Color(0.5f, 0.6f, 1), new Color(0.5f, 0.45f, 0.9f), new Color(0.34f, 0.5f, 1), new Color(0.9f, 1.3f, 2), Hex("#2f2a86"), 0.86f).Dyed(new Color(0.46f, 0.5f, 0.88f));
                case Coop.Sim.Hazard.Heat: return Lit(new Color(1.05f, 0.88f, 0.7f), new Color(1.15f, 0.85f, 0.6f), new Color(1.22f, 1.04f, 0.7f), new Color(1.5f, 1, 0.5f), Hex("#ffb35c"), 0.7f);
                case Coop.Sim.Hazard.Storm: return Lit(new Color(0.95f, 0.85f, 0.85f), new Color(1, 0.85f, 0.8f), new Color(0.8f, 0.78f, 0.75f), new Color(1.1f, 0.9f, 0.8f), Hex("#f2a07c"), 0.75f);
                case Coop.Sim.Hazard.Embers: return Lit(new Color(0.85f, 0.62f, 0.75f), new Color(1.25f, 0.7f, 0.65f), new Color(0.95f, 0.72f, 0.6f), new Color(1.9f, 0.8f, 0.5f), Hex("#c2406a"), 0.7f);
                default: return this;
            }
        }

        private Scenery Lit(Color above, Color below, Color sun, Color rim, Color air, float share)
        {
            var lit = (Scenery)MemberwiseClone();
            lit.Above *= above;
            lit.Below *= below;
            lit.Sun *= sun;
            lit.Rim *= rim;
            lit.Sky = Color.Lerp(Sky, air, share);
            lit.Haze = Color.Lerp(Haze, air, share);
            return lit;
        }

        /// <summary>Teinte le sable lui-même, dont la couleur chaude éteint une lumière bleue.</summary>
        private Scenery Dyed(Color dye)
        {
            SandLow *= dye;
            SandHigh *= dye;
            SandDeep *= dye;
            SandFar *= dye;
            return this;
        }

        private static Scenery Dunes() => new Scenery
        {
            SandLow = new Color(1, 0.62f, 0.69f), SandHigh = new Color(1, 0.85f, 0.54f), SandDeep = new Color(1, 0.5f, 0.61f), SandFar = new Color(0.65f, 0.42f, 0.88f),
            Sky = Hex("#a48cf2"), Haze = Hex("#d3a2f0"),
            Above = new Color(0.50f, 0.42f, 0.78f), Below = new Color(0.52f, 0.30f, 0.42f), Sun = new Color(0.72f, 0.62f, 0.36f), Rim = new Color(0.55f, 0.36f, 0.42f),
            Huts = new[] { new[] { -21f, -15, 0.4f }, new[] { 33f, -13, -0.3f }, new[] { 92f, -10, 0.8f }, new[] { 46f, -21, 0.2f }, new[] { -4f, -25, 1 } },
            Relics = new[] { new[] { 20f, -19, 1.9f, 0.5f }, new[] { 60f, -34, 2.6f, -0.4f }, new[] { -28f, -2, 1.7f, 0.2f }, new[] { 98f, 6, 2.2f, 1 }, new[] { 5f, -40, 3, 0.3f }, new[] { 84f, -30, 2.2f, 0.9f } },
            Truck = new[] { -20.5f, 3.5f, 0.15f }, Green = 0.6f,
        };

        private static Scenery Pools() => new Scenery
        {
            SandLow = new Color(1, 0.74f, 0.50f), SandHigh = new Color(1, 0.93f, 0.62f), SandDeep = new Color(1, 0.57f, 0.46f), SandFar = new Color(0.24f, 0.68f, 0.78f),
            Sky = Hex("#6fd3ee"), Haze = Hex("#9be3ee"),
            Above = new Color(0.36f, 0.54f, 0.78f), Below = new Color(0.50f, 0.36f, 0.40f), Sun = new Color(0.74f, 0.62f, 0.38f), Rim = new Color(0.36f, 0.52f, 0.50f),
            Huts = new[] { new[] { -22f, -14, 0.4f }, new[] { 32f, -11, -0.3f }, new[] { 90f, 2, 0.8f }, new[] { 48f, -14, 0.2f } },
            Relics = new[] { new[] { 21f, -17, 2.1f, 0.5f }, new[] { 62f, -22, 2.4f, -0.4f }, new[] { -28f, 2, 1.6f, 0.2f }, new[] { 96f, 18, 2.2f, 1 }, new[] { 4f, -36, 3, 0.3f }, new[] { 80f, -18, 2, 0.9f } },
            Truck = new[] { -21.5f, -4.5f, 0.1f }, Green = 0.9f,
        };

        private static Scenery Fair() => new Scenery
        {
            SandLow = new Color(0.40f, 0.34f, 0.86f), SandHigh = new Color(0.80f, 0.54f, 0.74f), SandDeep = new Color(0.32f, 0.25f, 0.76f), SandFar = new Color(0.24f, 0.16f, 0.62f),
            Sky = Hex("#3b2196"), Haze = Hex("#6a35c4"),
            Above = new Color(0.44f, 0.38f, 0.74f), Below = new Color(0.56f, 0.28f, 0.50f), Sun = new Color(0.76f, 0.62f, 0.42f), Rim = new Color(0.80f, 0.34f, 0.62f),
            Huts = new[] { new[] { -21f, -15, 0.4f }, new[] { 25f, -13, -0.2f }, new[] { 50f, -14, 0.3f }, new[] { 88f, -14, -0.5f }, new[] { 2f, -27, 0 } },
            Booths = new[] { new[] { -9f, -21, 0.2f }, new[] { 12f, -20, -0.1f }, new[] { 37f, -9, 0 }, new[] { 63f, -19, 0.1f }, new[] { 77f, -18, -0.2f } },
            Wheels = new[] { new[] { 15f, -36, 12, 1.25f }, new[] { 70f, -34, -14, 1.1f } },
            Garlands = new[] { new[] { -17f, -13, -8, -18 }, new[] { -8f, -18, 3, -19 }, new[] { 3f, -19, 14, -16 }, new[] { 20f, -9, 32, -8 }, new[] { 32f, -8, 44, -7 }, new[] { 54f, -13, 65, -16 }, new[] { 65f, -16, 78, -15 } },
            Relics = System.Array.Empty<float[]>(), Truck = new[] { -20f, 5, 0.2f }, Green = 0.3f,
        };

        private static Scenery Yard() => new Scenery
        {
            SandLow = new Color(0.76f, 0.52f, 0.95f), SandHigh = new Color(1, 0.68f, 0.72f), SandDeep = new Color(0.58f, 0.38f, 0.90f), SandFar = new Color(0.98f, 0.42f, 0.46f),
            Sky = Hex("#ff8a8f"), Haze = Hex("#ff9d9a"),
            Above = new Color(0.60f, 0.38f, 0.72f), Below = new Color(0.46f, 0.28f, 0.52f), Sun = new Color(0.78f, 0.56f, 0.34f), Rim = new Color(0.62f, 0.38f, 0.30f),
            Huts = new[] { new[] { -21f, -13, 0.4f }, new[] { 24f, -24, -0.3f }, new[] { 86f, -22, 0.8f }, new[] { 41f, -36, 0.2f }, new[] { 2f, -24, 0.7f } },
            Relics = new[] { new[] { 16f, -22, 1.7f, 0.5f }, new[] { 62f, -46, 2.6f, -0.4f }, new[] { 90f, -8, 2, 1 } },
            Truck = new[] { -20f, 6, 0.2f }, Green = 0.2f, Wrecks = true,
        };
    }
}
