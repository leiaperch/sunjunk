using System.Collections.Generic;
using Coop.Game;
using Coop.Sim;
using NUnit.Framework;

namespace Coop.Tests
{
    public sealed class ProgressTests
    {
        const double WeakLizard = 3000;
        const int Day = 100;

        [SetUp]
        public void Isolate() => Progress.Volatile = true;

        [TearDown]
        public void Release() => Progress.Volatile = false;

        static Hunt Played(uint seed)
        {
            var hunt = new Hunt(new[] { HeroId.Magpie, HeroId.Roz, HeroId.Drip }, -1, seed);
            while (hunt.Stage != Stage.Won && hunt.Stage != Stage.Lost) hunt.Step(Config.Step, default);
            return hunt;
        }

        /// <summary>Chasse gagnée par les bots : le lézard n'a presque plus de vie.</summary>
        static Hunt Won()
        {
            for (uint seed = 1; seed <= 20; seed++)
            {
                var hunt = new Hunt(new[] { HeroId.Magpie, HeroId.Roz, HeroId.Drip }, -1, seed, WeakLizard);
                while (!hunt.Over) hunt.Step(Config.Step, default);
                if (hunt.Stage == Stage.Won) return hunt;
            }
            Assert.Fail("Aucune chasse gagnée en 20 essais");
            return null;
        }

        static void Distinct(Progress progress)
        {
            var seen = new HashSet<HeroId>();
            for (int i = 0; i < Hunt.TeamSize; i++) Assert.IsTrue(seen.Add(progress.Team(i)));
        }

        [Test]
        public void PuttingAnAllyFirstSwapsPlaces()
        {
            var progress = new Progress();
            HeroId first = progress.Team(0), ally = progress.Team(2);
            progress.Put(0, ally);
            Assert.AreEqual(ally, progress.Team(0));
            Assert.AreEqual(first, progress.Team(2));
            Distinct(progress);
        }

        [Test]
        public void ANewcomerReplacesWithoutDuplicates()
        {
            var progress = new Progress();
            Assert.AreEqual(-1, progress.SlotOf(HeroId.Carom));
            progress.Put(1, HeroId.Carom);
            Assert.AreEqual(1, progress.SlotOf(HeroId.Carom));
            Distinct(progress);
        }

        [Test]
        public void LootAddsUpAndRecordsOnlyImprove()
        {
            var progress = new Progress();
            int scrap = 0, horns = 0, wins = 0, best = 0;
            for (uint seed = 1; seed <= 3; seed++)
            {
                Hunt hunt = Played(seed);
                Loot loot = hunt.Haul();
                scrap += loot.Scrap;
                horns += loot.Horns;
                // La première chasse complète les réserves jusqu'au prix d'un gadget en corne.
                if (seed == 1)
                {
                    scrap = System.Math.Max(scrap, Gears.HornedCost.Scrap);
                    horns = System.Math.Max(horns, Gears.HornedCost.Horns);
                }
                bool won = hunt.Stage == Stage.Won;
                int time = (int)hunt.Time;
                Assert.AreEqual(won && best > 0 && time < best, progress.Bank(hunt).Record);
                if (!won) continue;
                wins++;
                best = best == 0 ? time : System.Math.Min(best, time);
            }
            Assert.AreEqual(scrap, progress.Stock.Scrap);
            Assert.AreEqual(horns, progress.Stock.Horns);
            Assert.AreEqual(wins, progress.Wins(HeroId.Magpie));
            Assert.AreEqual(best, progress.Record(ArenaId.Dunes, ModeId.Hunt));
        }

        [Test]
        public void ASkinIsBoughtOnceWithEnoughNuts()
        {
            var progress = new Progress();
            int cost = Skins.Of(HeroId.Roz, 1).Cost;
            Assert.IsFalse(progress.BuySkin(HeroId.Roz, 1));
            Assert.IsFalse(progress.OwnsSkin(HeroId.Roz, 1));
            Hunt hunt = Won();
            while (progress.Nuts < cost) progress.Bank(hunt);
            int before = progress.Nuts;
            Assert.IsTrue(progress.BuySkin(HeroId.Roz, 1));
            Assert.AreEqual(before - cost, progress.Nuts);
            Assert.AreEqual(1, progress.Skin(HeroId.Roz));
            Assert.IsFalse(progress.BuySkin(HeroId.Roz, 1));
            Assert.AreEqual(before - cost, progress.Nuts);
            progress.WearSkin(HeroId.Roz, 0);
            Assert.AreEqual(0, progress.Skin(HeroId.Roz));
            Assert.IsTrue(progress.OwnsSkin(HeroId.Roz, 1));
        }

        [Test]
        public void FirstFourHeroesHaveOneCostumePerCollectionAndTheyAreTheDearestSkins()
        {
            for (HeroId id = 0; (int)id < Config.Playable; id++)
            {
                int costumes = 0;
                for (int i = 0; i < Skins.Count(id); i++)
                {
                    Skin skin = Skins.Of(id, i);
                    if (i > 0) Assert.AreEqual(4, skin.To.Length, id + " " + i);
                    if (i > 0) Assert.AreNotEqual(Skins.Of(id, 0).Name, skin.Name);
                    if (!skin.Costume) continue;
                    costumes++;
                    Assert.IsNotEmpty(Skins.Collection(skin));
                    for (int o = 0; o < i; o++) if (!Skins.Of(id, o).Costume) Assert.Less(Skins.Of(id, o).Cost, skin.Cost);
                }
                Assert.AreEqual(id <= HeroId.Drip ? 2 : 0, costumes, id.ToString());
            }
        }

        [Test]
        public void ATrophyPaysOnlyOnce()
        {
            var progress = new Progress();
            Assert.IsFalse(progress.Claim(0));
            progress.Bank(Won());
            int before = progress.Nuts;
            Assert.IsTrue(progress.Claim(0));
            Assert.AreEqual(before + Trophies.All[0].Nuts, progress.Nuts);
            Assert.IsFalse(progress.Claim(0));
            Assert.AreEqual(before + Trophies.All[0].Nuts, progress.Nuts);
        }

        [Test]
        public void TheDailyBonusPaysOncePerDay()
        {
            var progress = new Progress();
            Hunt hunt = Won();
            Assert.AreEqual(Daily.Bonus, progress.Bank(hunt, Day).Daily);
            Assert.IsTrue(progress.DailyDone(Day));
            Assert.AreEqual(0, progress.Bank(hunt, Day).Daily);
            Assert.AreEqual(Daily.Bonus, progress.Bank(hunt, Day + 1).Daily);
        }

        [Test]
        public void RageStaysClosedUntilAFirstWin()
        {
            var progress = new Progress();
            progress.Choose(ArenaId.Pools, ModeId.Rage);
            Assert.IsFalse(progress.Open(ModeId.Rage));
            Assert.AreEqual(ModeId.Hunt, progress.Mode);
            Assert.AreEqual(ArenaId.Pools, progress.Arena);
            progress.Bank(Won());
            progress.Choose(ArenaId.Pools, ModeId.Rage);
            Assert.AreEqual(ModeId.Rage, progress.Mode);
        }

        /// <summary>Treize missions dans quatre arènes : cinquante-deux jours montrent toutes les combinaisons, sans mode répété d'un jour au suivant.</summary>
        [Test]
        public void TheDailyChallengeChangesEveryDay()
        {
            var seen = new HashSet<(ArenaId, ModeId)>();
            for (int day = 0; day < 52; day++)
            {
                Rules today = Daily.Of(day), next = Daily.Of(day + 1);
                seen.Add((today.Arena, today.Mode));
                Assert.AreNotEqual(today.Mode, next.Mode);
                Assert.IsFalse(today.Versus);
            }
            Assert.AreEqual(52, seen.Count);
        }

        [Test]
        public void ALevelOpensWhenThePreviousOneIsWon()
        {
            var stars = new int[Levels.Count + 1];
            Assert.IsTrue(Levels.Open(1, n => stars[n]));
            Assert.IsFalse(Levels.Open(2, n => stars[n]));
            stars[1] = 1;
            Assert.IsTrue(Levels.Open(2, n => stars[n]));
        }

        [Test]
        public void ANewArenaAsksForEnoughStars()
        {
            var stars = new int[Levels.Count + 1];
            for (int i = 1; i <= Levels.PerArena; i++) stars[i] = 1;
            Assert.IsFalse(Levels.Open(Levels.PerArena + 1, n => stars[n]));
            for (int i = 1; i <= Levels.StarsToOpen - Levels.PerArena; i++) stars[i] = 2;
            Assert.IsTrue(Levels.Open(Levels.PerArena + 1, n => stars[n]));
        }

        static int[] Carried(string method, int[] old, int length) => (int[])typeof(Progress)
            .GetMethod(method, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            .Invoke(null, new object[] { old, new int[length] });

        /// <summary>Sauvegarde à 24 niveaux : les étoiles suivent leur niveau, les six nouveaux restent vides.</summary>
        [Test]
        public void StarsOfAnOlderSaveFollowTheirLevel()
        {
            var old = new int[24];
            for (int i = 0; i < old.Length; i++) old[i] = 1 + i;
            int[] stars = Carried("Spread", old, Levels.Count);
            Assert.AreEqual(0, stars[4]);
            Assert.AreEqual(4, stars[3]);
            Assert.AreEqual(5, stars[5]);
            Assert.AreEqual(24, stars[29]);
            Assert.AreEqual(0, stars[Levels.Count - 1]);
        }

        /// <summary>Sauvegarde à 3 arènes, 12 modes et 30 niveaux : records et étoiles gardent leur place.</summary>
        [Test]
        public void ASaveWithThreeArenasKeepsItsRecordsAndStars()
        {
            const int OldArenas = 3, OldModes = 12, OldLevels = 30;
            var old = new int[OldArenas * OldModes];
            for (int i = 0; i < old.Length; i++) old[i] = 100 + i;
            int[] records = Carried("Widen", old, Rules.ArenaCount * Rules.ModeCount);
            for (int i = 0; i < old.Length; i++)
                Assert.AreEqual(100 + i, records[i / OldModes * Rules.ModeCount + i % OldModes]);
            for (int mode = 0; mode < Rules.ModeCount; mode++)
                Assert.AreEqual(0, records[(int)ArenaId.Fair * Rules.ModeCount + mode]);
            var stars = new int[OldLevels];
            for (int i = 0; i < stars.Length; i++) stars[i] = 1 + i % 3;
            int[] carried = Carried("Spread", stars, Levels.Count);
            for (int i = 0; i < Levels.Count; i++) Assert.AreEqual(i < OldLevels ? stars[i] : 0, carried[i]);
        }

        /// <summary>Sauvegarde à 4 arènes et 14 modes, avant les Nids : chaque record garde son arène et son mode.</summary>
        [Test]
        public void ASaveWithFourArenasKeepsItsRecords()
        {
            const int OldArenas = 4, OldModes = 14;
            var old = new int[OldArenas * OldModes];
            for (int i = 0; i < old.Length; i++) old[i] = 100 + i;
            int[] records = Carried("Widen", old, Rules.ArenaCount * Rules.ModeCount);
            for (int i = 0; i < old.Length; i++)
                Assert.AreEqual(100 + i, records[i / OldModes * Rules.ModeCount + i % OldModes]);
            for (int arena = 0; arena < OldArenas; arena++)
                Assert.AreEqual(0, records[arena * Rules.ModeCount + (int)ModeId.Nests]);
        }

        [Test]
        public void AChestWaitsForItsLevelThenOpensOnce()
        {
            var progress = new Progress();
            Assert.AreEqual(8, Progress.Chests);
            Assert.IsFalse(progress.AnyChest());
            Assert.IsFalse(progress.OpenChest(0));
            Give(progress, Progress.ChestEvery, 1);
            Assert.IsTrue(progress.ChestReady(0));
            Assert.IsFalse(progress.ChestReady(1));
            int before = progress.Nuts;
            Assert.IsTrue(progress.OpenChest(0));
            Assert.AreEqual(before + Progress.ChestLoot(0).Nuts, progress.Nuts);
            Assert.IsFalse(progress.OpenChest(0));
            Assert.AreEqual(before + Progress.ChestLoot(0).Nuts, progress.Nuts);
        }

        private static void Give(Progress progress, int level, int stars)
        {
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            object data = typeof(Progress).GetField("data", Hidden).GetValue(progress);
            ((int[])data.GetType().GetField("stars").GetValue(data))[level - 1] = stars;
        }

        /// <summary>Deux niveaux qui se suivent changent de mission, et une arène ne répète aucun ensemble mission, aléa et second monstre.</summary>
        [Test]
        public void TheRoadNeverRepeatsItself()
        {
            for (int arena = 0; arena < Rules.ArenaCount; arena++)
            {
                var seen = new HashSet<(ModeId, Hazard, ModeId?)>();
                for (int i = 1; i <= Levels.PerArena; i++)
                {
                    int number = arena * Levels.PerArena + i;
                    Level level = Levels.At(number);
                    Assert.AreEqual((ArenaId)arena, level.Arena);
                    Assert.IsTrue(seen.Add((level.Mode, level.Hazard, level.Guest)), "niveau " + number);
                    if (number > 1) Assert.AreNotEqual(Levels.At(number - 1).Mode, level.Mode, "niveau " + number);
                }
            }
        }

        [Test]
        public void RecordsOfAnOlderSaveKeepTheirArenaAndMode()
        {
            const int OldArenas = 3, OldModes = 10;
            var old = new int[OldArenas * OldModes];
            for (int i = 0; i < old.Length; i++) old[i] = 100 + i;
            int[] records = Carried("Widen", old, Rules.ArenaCount * Rules.ModeCount);
            for (int arena = 0; arena < OldArenas; arena++)
            {
                Assert.AreEqual(100 + arena * OldModes + 3, records[arena * Rules.ModeCount + 3]);
                Assert.AreEqual(0, records[arena * Rules.ModeCount + OldModes]);
            }
        }
    }
}
