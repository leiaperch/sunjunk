using System;
using Coop.Sim;

namespace Coop.Game
{
    /// <summary>Défi du jour : même arène et même mode pour tout le monde, tirés de la date.</summary>
    public static class Daily
    {
        public const int Bonus = 60;
        private static readonly ModeId[] Cycle = { ModeId.Crab, ModeId.Swarm, ModeId.Convoy, ModeId.Ostrich, ModeId.Harvest, ModeId.Cat, ModeId.Rage, ModeId.Caterpillar, ModeId.Guard, ModeId.Hunt, ModeId.Octopus, ModeId.Mole, ModeId.Nests };

        public static int Today => Day(DateTime.UtcNow);

        public static int Day(DateTime utc) => (int)(utc.Date - DateTime.UnixEpoch).TotalDays;

        /// <summary>Deux jours de suite diffèrent ; chaque couple d’arène et de mode passe une fois par tour complet, car 13 modes et 4 arènes n’ont pas de diviseur commun.</summary>
        public static Rules Of(int day) => new Rules((ArenaId)(day % Rules.ArenaCount), Cycle[day % Cycle.Length]);

        /// <summary>Temps restant avant la suivante.</summary>
        public static TimeSpan Left(DateTime utc) => utc.Date.AddDays(1) - utc;
    }
}
