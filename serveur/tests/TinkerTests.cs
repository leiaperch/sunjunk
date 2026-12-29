using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Coop.Sim;

namespace Coop.Tests
{
    /// <summary>Chaque bricolage agit vraiment, et aucun ne multiplie à lui seul la force de son champion.</summary>
    internal static class TinkerTests
    {
        private const int Seeds = 4, Variants = Tinkers.PerHero + 1;
        private const double MostGain = 1.8;
        private static readonly Rules[] Fields = { new Rules(), new Rules(ArenaId.Pools, ModeId.Swarm), new Rules(ArenaId.Yard, ModeId.Crab) };

        /// <summary>Bricolages sans événement propre : leur effet se lit dans les chiffres ou en continu à l'écran.</summary>
        private static readonly HashSet<(HeroId, int)> Quiet = new() { (HeroId.Drip, 1), (HeroId.Glare, 2), (HeroId.Mizzle, 0) };

        private struct Tally { public double Rate, Hurt, Healed; public int Seen; }

        public static void Run()
        {
            int heroes = Enum.GetValues<HeroId>().Length;
            var sums = new Tally[heroes * Variants * Fields.Length];
            Parallel.For(0, sums.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount - 4) }, i =>
                sums[i] = Play((HeroId)(i / Variants / Fields.Length), i / Fields.Length % Variants - 1, Fields[i % Fields.Length]));
            for (int h = 0; h < heroes; h++)
                for (int slot = 0; slot < Tinkers.PerHero; slot++)
                {
                    TinkerSpec spec = Tinkers.Of((HeroId)h, slot);
                    string line = $"{spec.Hero,-7} {spec.Name,-18}";
                    int seen = 0;
                    double most = 0;
                    for (int f = 0; f < Fields.Length; f++)
                    {
                        Tally bare = sums[(h * Variants) * Fields.Length + f], with = sums[(h * Variants + slot + 1) * Fields.Length + f];
                        double gain = with.Rate / bare.Rate;
                        seen += with.Seen;
                        most = Math.Max(most, gain);
                        line += $" | x{gain:0.00} subis {bare.Hurt:0.0}>{with.Hurt:0.0} soins {bare.Healed:0.0}>{with.Healed:0.0} vus {with.Seen / Seeds}";
                    }
                    Console.WriteLine(line);
                    Check.That(spec.Hero == (HeroId)h && spec.Slot == slot && most <= MostGain && (seen > 0 || Quiet.Contains((spec.Hero, slot))), line);
                }
        }

        /// <summary>Dégâts, coups reçus et soins par seconde d'un champion qui garde un seul bricolage renforcé.</summary>
        private static Tally Play(HeroId id, int slot, Rules rules)
        {
            var sum = new Tally();
            double time = 0;
            for (uint seed = 1; seed <= Seeds; seed++)
            {
                var hunt = new Hunt(new[] { id, HeroId.Roz, HeroId.Drip }, -1, seed, rules: rules);
                while (!hunt.Over && hunt.Time < 150)
                {
                    foreach (Hero h in hunt.Heroes) h.Tricks = 0;
                    if (slot >= 0) hunt.Heroes[0].Tricks = Tinkers.Top << slot * 2;
                    hunt.Step(Config.Step, default);
                    foreach (SimEvent e in hunt.Events)
                    {
                        if (e.Type == EventType.Trick && e.Hero == id && e.Index == slot) sum.Seen++;
                        if (e.Type == EventType.Hurt && e.Index == 0) sum.Hurt += e.Amount;
                    }
                    hunt.Events.Clear();
                }
                time += hunt.Time;
                sum.Rate += hunt.Heroes[0].Dealt;
                sum.Healed += hunt.Heroes[0].Healed;
            }
            sum.Rate /= time;
            sum.Hurt /= time;
            sum.Healed /= time;
            return sum;
        }
    }
}
