using Coop.Sim;

namespace Coop.Game
{
    /// <summary>Compose les participants d'une partie sans réseau : l'équipe du joueur, puis les adversaires en affrontement.</summary>
    public sealed class Lineup
    {
        private const int Champions = Config.Playable;

        public readonly HeroId[] Heroes;
        public readonly Gear[] Gears;
        public readonly int[] Skins;

        public Lineup(Progress progress, Rules rules, int seed)
        {
            int side = rules.SideSize;
            Heroes = new HeroId[rules.Seats];
            Gears = new Gear[rules.Seats];
            Skins = new int[rules.Seats];
            uint roll = (uint)seed * 2654435761u;
            int first = (int)((roll >> 8) % Champions);
            for (int i = 0; i < Heroes.Length; i++)
            {
                bool own = i < side;
                HeroId id = own ? progress.Team(i) : (HeroId)((first + i - side) % Champions);
                Heroes[i] = id;
                Gears[i] = own ? progress.Worn(id) : default;
                Skins[i] = own ? progress.Skin(id) : (int)((roll >> (12 + 3 * (i - side))) % Coop.Game.Skins.Count(id));
            }
        }

        /// <summary>Tenue à montrer : un adversaire qui joue le champion d'un allié en change, pour que les deux ne se confondent pas.</summary>
        public static int Shown(Hunt hunt, System.Func<int, int> worn, int index)
        {
            int own = worn(index), side = hunt.Player?.Side ?? 0;
            Hero hero = hunt.Heroes[index];
            if (hunt.Versus == null || hero.Side == side) return own;
            foreach (Hero ally in hunt.Heroes)
                if (ally.Side == side && ally.Id == hero.Id) return Coop.Game.Skins.Apart(hero.Id, worn(ally.Index));
            return own;
        }
    }
}
