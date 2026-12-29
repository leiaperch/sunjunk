using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Coop.Sim;

namespace Coop.Tests
{
    /// <summary>Parties jouées par trois bots : les monstres récents, les nids et les niveaux de la Traversée restent gagnables.</summary>
    internal static class BalanceTests
    {
        private const int Seeds = 6, WinsNeeded = 4;
        private const double Shortest = 60, Longest = 200;
        private static readonly HeroId[] Team = { HeroId.Magpie, HeroId.Roz, HeroId.Drip };

        /// <param name="args">Rien, « monstres », ou le premier et le dernier niveau à jouer.</param>
        public static void Run(string[] args)
        {
            bool range = args.Length > 2;
            if (!range) Bosses();
            if (args.Length == 2) return;
            Road(range ? int.Parse(args[1]) : 1, range ? int.Parse(args[2]) : Levels.Count);
        }

        private static void Bosses()
        {
            var bosses = new List<Rules>();
            foreach (ModeId mode in new[] { ModeId.Octopus, ModeId.Mole, ModeId.Nests })
                foreach (ArenaId arena in Enum.GetValues<ArenaId>()) bosses.Add(new Rules(arena, mode));
            foreach ((Rules rules, int won, double time, _) in Play(bosses))
            {
                string name = rules.Mode + " " + rules.Arena + " " + won + "/" + Seeds + " " + time.ToString("0") + " s";
                Console.WriteLine(name);
                Check.That(won >= WinsNeeded && time >= Shortest && time <= Longest, name);
            }
        }

        private static void Road(int first, int last)
        {
            var levels = new List<Rules>();
            for (int level = first; level <= last; level++) levels.Add(Levels.RulesOf(level));
            foreach ((Rules rules, int won, double time, string feats) in Play(levels))
            {
                string name = "niveau " + rules.Level + " " + rules.Arena + " " + rules.Mode + (rules.Guest == null ? "" : "+" + rules.Guest) + " " + rules.Hazard + " " + won + "/" + Seeds + " " + time.ToString("0") + " s";
                Console.WriteLine(name + feats);
                Check.That(won > 0, name);
            }
        }

        /// <summary>Victoires et durée moyenne des parties gagnées, pour chaque réglage.</summary>
        private static (Rules, int, double, string)[] Play(List<Rules> all)
        {
            var results = new (Rules, int, double, string)[all.Count];
            Parallel.For(0, all.Count, i =>
            {
                int won = 0;
                double time = 0;
                int thirds = 0, downs = 0, shades = 0, booms = 0, stuns = 0;
                for (uint seed = 1; seed <= Seeds; seed++)
                {
                    var hunt = new Hunt(Team, -1, seed, rules: all[i]);
                    while (!hunt.Over)
                    {
                        hunt.Step(Config.Step, default);
                        hunt.Events.Clear();
                    }
                    if (hunt.Stage != Stage.Won) continue;
                    won++;
                    time += hunt.Time;
                    downs += hunt.Log.Downs;
                    shades += hunt.Log.Shades;
                    booms += hunt.Log.Booms;
                    stuns += hunt.Log.Stuns;
                    if (all[i].Level > 0 && Levels.Stars(hunt) - (hunt.Log.Downs <= Levels.CalmDowns ? 1 : 0) > 1) thirds++;
                }
                string each = "";
                if (all[i].Level > 0 && won > 0)
                    each = $" | {Levels.At(all[i].Level).Feat} {Levels.At(all[i].Level).Need} : {thirds} | chutes {(double)downs / won:0.0} fleurs {(double)shades / won:0.0} bidons {(double)booms / won:0.0} sonnés {(double)stuns / won:0.0}";
                results[i] = (all[i], won, won > 0 ? time / won : 0, each);
            });
            return results;
        }
    }
}
