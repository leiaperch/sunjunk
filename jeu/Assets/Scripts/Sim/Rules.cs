using System;

namespace Coop.Sim
{
    public enum ArenaId { Dunes, Pools, Yard, Fair }

    public enum ModeId { Hunt, Rage, Swarm, Duel, Sunfight, Convoy, Harvest, Guard, Crab, Ostrich, Cat, Caterpillar, Octopus, Mole, Nests }

    /// <summary>Aléa d'un niveau : il change le terrain, le temps qu'il fait ou la troupe.</summary>
    public enum Hazard { None, Night, Storm, Embers, Kegs, Heat, Springs, Fuses, Shields }

    /// <summary>Arène et mode d'une partie.</summary>
    public sealed class Rules
    {
        public static readonly int ArenaCount = Enum.GetValues(typeof(ArenaId)).Length;
        public static readonly int ModeCount = Enum.GetValues(typeof(ModeId)).Length;
        public const int LastWave = 10;
        private const double SwarmLimit = 600, SunfightLimit = 180, QuestLimit = 300;
        private const double NightHaste = 1.15, HeatZeal = 1.8, DuoShare = 0.6, TameLife = 0.2;

        public readonly ArenaId Arena;
        public readonly ModeId Mode;
        /// <summary>Niveau de la Traversée, 0 en partie libre.</summary>
        public readonly int Level;
        /// <summary>Multiplient la vie et les dégâts des bêtes.</summary>
        public readonly double Power = 1, Grit = 1;
        /// <summary>Vagues à repousser en Ruée.</summary>
        public readonly int Waves = LastWave;
        public readonly Hazard Hazard;
        /// <summary>Second grand monstre, nul le plus souvent.</summary>
        public readonly ModeId? Guest;
        /// <summary>Vrai pour la partie guidée.</summary>
        public readonly bool Lesson;
        private readonly double Tame = 1;

        public Rules(ArenaId arena = ArenaId.Dunes, ModeId mode = ModeId.Hunt, int level = 0)
        {
            Arena = arena;
            Mode = mode;
            Level = level;
            if (level == 0) return;
            Level spec = Levels.At(level);
            Power = spec.Power;
            Grit = spec.Grit;
            Hazard = spec.Hazard;
            Guest = spec.Guest;
            if (spec.Waves > 0) Waves = spec.Waves;
        }

        private Rules(bool lesson)
        {
            Lesson = lesson;
            Tame = TameLife;
        }

        /// <summary>Règles de la partie guidée : un champion seul dans les dunes.</summary>
        public static readonly Rules Training = new Rules(true);

        /// <summary>Vrai pour une mission : convoi, récolte, veille ou grand monstre.</summary>
        public bool Quest => Mode >= ModeId.Convoy;
        /// <summary>Vrai si la partie oppose l'équipe à un grand monstre, lézard compris.</summary>
        public bool Boss => Foe || Mode >= ModeId.Crab && Mode <= ModeId.Mole;
        /// <summary>Multiplie la vitesse des petites bêtes.</summary>
        public double Haste => Hazard == Hazard.Night ? NightHaste : 1;
        /// <summary>Multiplie la charge des supers.</summary>
        public double Zeal => Hazard == Hazard.Heat ? HeatZeal : 1;
        /// <summary>Multiplie la vie de chaque grand monstre quand ils sont deux.</summary>
        public double Share => Guest != null ? DuoShare : 1;

        /// <summary>Bête qui remplace une bête ordinaire sur deux dans les troupes à thème.</summary>
        private CritterKind? Theme => Hazard switch
        {
            Hazard.Springs => CritterKind.Hopper,
            Hazard.Fuses => CritterKind.Popper,
            Hazard.Shields => CritterKind.Shield,
            _ => (CritterKind?)null,
        };

        /// <summary>Bête d'une troupe, changée une fois sur deux par le thème du niveau.</summary>
        public CritterKind Themed(CritterKind kind, int rank) =>
            Theme is CritterKind theme && rank % 2 == 1 && kind != CritterKind.Big && kind != CritterKind.Lantern ? theme : kind;

        /// <summary>Vrai si deux équipes de champions s'affrontent.</summary>
        public bool Versus => Mode == ModeId.Duel || Mode == ModeId.Sunfight;
        /// <summary>Vrai si le lézard est de la partie.</summary>
        public bool Foe => Mode == ModeId.Hunt || Mode == ModeId.Rage;
        /// <summary>Champions par équipe.</summary>
        public int SideSize => Lesson || Mode == ModeId.Duel ? 1 : Hunt.TeamSize;
        /// <summary>Champions en jeu, les deux équipes comprises.</summary>
        public int Seats => Versus ? SideSize * Sim.Versus.Sides : SideSize;
        private bool Rage => Mode == ModeId.Rage;
        /// <summary>Multiplie les dégâts du lézard.</summary>
        public double Harm => (Rage ? 1.25 : 1) * Grit;
        /// <summary>Multiplie la vitesse de marche et la recharge au soleil.</summary>
        public double Pace => Rage ? 1.2 : 1;
        /// <summary>Multiplie la vie du lézard.</summary>
        public double Toughness => (Rage ? 1.3 : 1) * (Foe ? Power : 1) * Tame;
        public double Limit => Lesson ? double.MaxValue : Mode == ModeId.Swarm ? SwarmLimit : Mode == ModeId.Sunfight ? SunfightLimit : Versus ? double.MaxValue : Quest ? QuestLimit : Config.HuntLimit;

        /// <summary>Écrous gagnés, la monnaie des tenues.</summary>
        public int Nuts(bool won, int wavesCleared)
        {
            if (Mode == ModeId.Duel) return won ? 15 : 5;
            if (Mode == ModeId.Sunfight) return won ? 25 : 10;
            if (Mode == ModeId.Swarm) return 5 * wavesCleared + (won ? 30 : 0);
            if (Quest) return (won ? 30 : 10) + (won && Boss ? 10 : 0);
            return (won ? 40 : 15) * (Rage ? 2 : 1);
        }

        /// <summary>Bêtes d'une vague, à partir de 1.</summary>
        public CritterKind[] WaveOf(int wave)
        {
            int big = wave % 5 == 0 ? wave / 5 + 1 : wave > 7 ? 2 : wave > 3 ? 1 : 0;
            int fast = wave < 3 ? 0 : 1 + wave / 2;
            var beasts = new CritterKind[big + fast + 4 + wave / 2 + wave / 4];
            for (int i = 0; i < beasts.Length; i++) beasts[i] = Themed(i < big ? CritterKind.Big : i < big + fast ? CritterKind.Runner : Filler(wave, i - big - fast), i);
            return beasts;
        }

        /// <summary>Le gros de la troupe : cracheurs dès la vague 3, pétards dès la 5, ressorts dès la 2, boucliers dès la 4, un lampion dès la 6.</summary>
        private static CritterKind Filler(int wave, int rank)
        {
            if (wave >= 6 && rank == 0) return CritterKind.Lantern;
            if (wave >= 3 && rank % 4 == 1) return CritterKind.Spitter;
            if (wave >= 5 && rank % 4 == 3) return CritterKind.Popper;
            if (wave >= 2 && rank % 4 == 2) return CritterKind.Hopper;
            return wave >= 4 && rank % 8 == 4 ? CritterKind.Shield : CritterKind.Small;
        }
    }
}
