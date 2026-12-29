using System;

namespace Coop.Sim
{
    /// <summary>Exploit de la troisième étoile.</summary>
    public enum Feat { Time, Core, Calm, Shades, Booms, Stuns }

    /// <summary>Étape de la Traversée : une arène, une mission, un aléa et sa force.</summary>
    public readonly struct Level
    {
        public readonly ArenaId Arena;
        public readonly ModeId Mode;
        /// <summary>Multiplient la vie et les dégâts des bêtes.</summary>
        public readonly double Power, Grit;
        /// <summary>Seuil de l'exploit : secondes, chutes, fleurs, bidons ou étourdissements.</summary>
        public readonly int Need;
        public readonly Feat Feat;
        public readonly Hazard Hazard;
        /// <summary>Second grand monstre du combat, nul le plus souvent.</summary>
        public readonly ModeId? Guest;
        public readonly int Waves;

        public Level(ArenaId arena, ModeId mode, double power, double grit, Feat feat, int need, Hazard hazard = Hazard.None, int waves = 0, ModeId? guest = null)
        {
            Arena = arena;
            Mode = mode;
            Power = power;
            Grit = grit;
            Feat = feat;
            Need = need;
            Hazard = hazard;
            Waves = waves;
            Guest = guest;
        }
    }

    /// <summary>Parcours des niveaux, numérotés à partir de 1.</summary>
    public static class Levels
    {
        public const int PerArena = 10, CalmDowns = 3, StarsToOpen = 15;
        /// <summary>Part de vie que le tacot ou la borne doit garder pour la troisième étoile.</summary>
        public const double SoundCore = 0.6;

        private static readonly Level[] All =
        {
            new Level(ArenaId.Dunes, ModeId.Swarm, 0.8, 0.7, Feat.Time, 75, Hazard.None, 4),
            new Level(ArenaId.Dunes, ModeId.Harvest, 0.8, 0.75, Feat.Time, 110),
            new Level(ArenaId.Dunes, ModeId.Convoy, 0.85, 0.8, Feat.Core, 0),
            new Level(ArenaId.Dunes, ModeId.Crab, 0.7, 0.75, Feat.Shades, 2),
            new Level(ArenaId.Dunes, ModeId.Nests, 0.8, 0.8, Feat.Time, 100),
            new Level(ArenaId.Dunes, ModeId.Cat, 0.75, 0.75, Feat.Time, 130, Hazard.Heat),
            new Level(ArenaId.Dunes, ModeId.Guard, 0.9, 0.9, Feat.Core, 0, Hazard.Springs),
            new Level(ArenaId.Dunes, ModeId.Mole, 1, 1, Feat.Booms, 3, Hazard.Kegs),
            new Level(ArenaId.Dunes, ModeId.Swarm, 1, 0.95, Feat.Calm, 1, Hazard.Night, 7),
            new Level(ArenaId.Dunes, ModeId.Hunt, 0.8, 0.9, Feat.Shades, 6),
            new Level(ArenaId.Pools, ModeId.Harvest, 1, 1, Feat.Time, 120, Hazard.Storm),
            new Level(ArenaId.Pools, ModeId.Ostrich, 0.85, 0.9, Feat.Time, 130),
            new Level(ArenaId.Pools, ModeId.Nests, 1, 1, Feat.Shades, 2, Hazard.Fuses),
            new Level(ArenaId.Pools, ModeId.Convoy, 1, 1, Feat.Core, 0, Hazard.Night),
            new Level(ArenaId.Pools, ModeId.Caterpillar, 0.95, 1, Feat.Booms, 3, Hazard.Kegs),
            new Level(ArenaId.Pools, ModeId.Swarm, 1.05, 1.05, Feat.Time, 190, Hazard.Shields, 8),
            new Level(ArenaId.Pools, ModeId.Crab, 1.05, 1, Feat.Stuns, 4, Hazard.Storm),
            new Level(ArenaId.Pools, ModeId.Octopus, 1.05, 1.05, Feat.Calm, 1),
            new Level(ArenaId.Pools, ModeId.Guard, 1.05, 1.05, Feat.Core, 0, Hazard.Embers),
            new Level(ArenaId.Pools, ModeId.Ostrich, 1.1, 1.1, Feat.Time, 190, Hazard.None, 0, ModeId.Crab),
            new Level(ArenaId.Yard, ModeId.Convoy, 1.2, 1.15, Feat.Core, 0, Hazard.Fuses),
            new Level(ArenaId.Yard, ModeId.Nests, 1, 1.05, Feat.Time, 150, Hazard.Night),
            new Level(ArenaId.Yard, ModeId.Cat, 1.2, 1.15, Feat.Shades, 3, Hazard.Embers),
            new Level(ArenaId.Yard, ModeId.Harvest, 1.12, 1.12, Feat.Calm, 0, Hazard.Springs),
            new Level(ArenaId.Yard, ModeId.Crab, 0.88, 0.95, Feat.Time, 170, Hazard.None, 0, ModeId.Mole),
            new Level(ArenaId.Yard, ModeId.Swarm, 1.15, 1.12, Feat.Booms, 8, Hazard.Kegs, 10),
            new Level(ArenaId.Yard, ModeId.Ostrich, 1.3, 1.2, Feat.Stuns, 4, Hazard.Heat),
            new Level(ArenaId.Yard, ModeId.Guard, 0.95, 1, Feat.Core, 0, Hazard.Shields),
            new Level(ArenaId.Yard, ModeId.Caterpillar, 1.25, 1.2, Feat.Time, 150, Hazard.Night),
            new Level(ArenaId.Yard, ModeId.Rage, 1, 1, Feat.Shades, 8),
            new Level(ArenaId.Fair, ModeId.Convoy, 1.15, 1.1, Feat.Core, 0, Hazard.Springs),
            new Level(ArenaId.Fair, ModeId.Mole, 1.15, 1.02, Feat.Calm, 1, Hazard.Embers),
            new Level(ArenaId.Fair, ModeId.Swarm, 1.18, 1.12, Feat.Time, 170, Hazard.Heat, 9),
            new Level(ArenaId.Fair, ModeId.Nests, 1.05, 1.08, Feat.Shades, 3, Hazard.Storm),
            new Level(ArenaId.Fair, ModeId.Harvest, 1.15, 1.15, Feat.Time, 120, Hazard.Fuses),
            new Level(ArenaId.Fair, ModeId.Cat, 1.25, 1.18, Feat.Time, 200, Hazard.None, 0, ModeId.Ostrich),
            new Level(ArenaId.Fair, ModeId.Guard, 1.05, 1.08, Feat.Core, 0, Hazard.Night),
            new Level(ArenaId.Fair, ModeId.Octopus, 1.3, 1.2, Feat.Booms, 4, Hazard.Kegs),
            new Level(ArenaId.Fair, ModeId.Crab, 1.35, 1.22, Feat.Shades, 3, Hazard.Embers),
            new Level(ArenaId.Fair, ModeId.Octopus, 1.05, 1.05, Feat.Time, 220, Hazard.Storm, 0, ModeId.Mole),
        };

        public static int Count => All.Length;

        public static Level At(int number) => All[number - 1];

        public static Rules RulesOf(int number) => new Rules(At(number).Arena, At(number).Mode, number);

        private static bool Third(Hunt hunt)
        {
            Level at = At(hunt.Rules.Level);
            switch (at.Feat)
            {
                case Feat.Core: return hunt.Quest.Hp >= hunt.Quest.MaxHp * SoundCore;
                case Feat.Calm: return hunt.Log.Downs <= at.Need;
                case Feat.Shades: return hunt.Log.Shades >= at.Need;
                case Feat.Booms: return hunt.Log.Booms >= at.Need;
                case Feat.Stuns: return hunt.Log.Stuns >= at.Need;
                default: return hunt.Time <= at.Need;
            }
        }

        /// <summary>Étoiles d'une partie finie : victoire, peu de chutes, et l'exploit propre à la mission.</summary>
        public static int Stars(Hunt hunt)
        {
            if (hunt.Rules.Level == 0 || hunt.Stage != Stage.Won) return 0;
            return 1 + (hunt.Log.Downs <= CalmDowns ? 1 : 0) + (Third(hunt) ? 1 : 0);
        }

        /// <summary>Vrai si l'arène du niveau est ouverte avec ces étoiles et le niveau d'avant gagné.</summary>
        /// <param name="stars">Étoiles de chaque niveau, dans l'ordre.</param>
        public static bool Open(int number, Func<int, int> stars)
        {
            if (number == 1) return true;
            if (stars(number - 1) == 0) return false;
            if ((number - 1) % PerArena != 0) return true;
            int sum = 0;
            for (int i = number - PerArena; i < number; i++) sum += stars(i);
            return sum >= StarsToOpen;
        }
    }
}
