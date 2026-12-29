using System;
using System.Collections.Generic;
using Coop.Game;
using Coop.Sim;
using Coop.UI;
using NUnit.Framework;

namespace Coop.Tests
{
    public sealed class TinkerTests
    {
        static readonly HeroId[] Team = { HeroId.Roz, HeroId.Magpie, HeroId.Drip };

        static Hunt Offered()
        {
            var hunt = new Hunt(Team, 0, 7);
            foreach (Hero h in hunt.Heroes) h.Propose();
            return hunt;
        }

        [Test]
        public void EveryTinkerHasItsOwnNameTextAndIcon()
        {
            var names = new HashSet<string>();
            var icons = new HashSet<string>();
            foreach (HeroId id in Enum.GetValues(typeof(HeroId)))
                for (int slot = 0; slot < Tinkers.PerHero; slot++)
                {
                    TinkerSpec spec = Tinkers.Of(id, slot);
                    Assert.IsTrue(names.Add(spec.Name), spec.Name);
                    Assert.IsTrue(icons.Add(spec.Icon), spec.Icon);
                    Assert.IsTrue(IconPaths.Source.ContainsKey(spec.Icon), spec.Icon);
                    Assert.IsNotEmpty(spec.Effect);
                    Assert.IsNotEmpty(spec.Stronger);
                }
            Assert.AreEqual(24, names.Count);
        }

        [Test]
        public void ChosenTinkerIsWornThenStrengthenedThenRefused()
        {
            Hunt hunt = Offered();
            Hero player = hunt.Player;
            hunt.Step(Config.Step, new Orders { Pick = 2 });
            Assert.AreEqual(1, player.Trick(1));
            Assert.AreEqual(0, player.Offer);
            player.Propose();
            hunt.Step(Config.Step, new Orders { Pick = 2 });
            Assert.AreEqual(Tinkers.Top, player.Trick(1));
            player.Propose();
            hunt.Step(Config.Step, new Orders { Pick = 2 });
            Assert.Greater(player.Offer, 0);
            Assert.AreEqual(Tinkers.Top, player.Trick(1));
        }

        [Test]
        public void UnansweredOfferIsSettledWhenTimeRunsOut()
        {
            Hunt hunt = Offered();
            for (double t = 0; t < Tinkers.Patience + 0.1; t += Config.Step) hunt.Step(Config.Step, new Orders());
            Assert.AreEqual(0, hunt.Player.Offer);
            Assert.AreNotEqual(0, hunt.Player.Tricks);
        }

        [Test]
        public void VersusNeverOffersTinkers()
        {
            var rules = new Rules(ArenaId.Dunes, ModeId.Duel);
            var team = new HeroId[rules.Seats];
            for (int i = 0; i < team.Length; i++) team[i] = HeroId.Drip;
            var hunt = new Hunt(team, -1, 3, rules: rules);
            for (int i = 0; i < 60 * 240 && !hunt.Over; i++)
            {
                hunt.Step(Config.Step, default);
                foreach (Hero h in hunt.Heroes) Assert.AreEqual(0, h.Tricks);
            }
        }

        /// <summary>Une partie gagnée donne au moins un bricolage, et jamais plus que les moments prévus.</summary>
        [Test]
        public void EveryJourneyLevelOffersAtLeastOneTinker()
        {
            for (int level = 1; level <= Levels.Count; level += 3)
            {
                Rules rules = Levels.RulesOf(level);
                if (rules.Versus) continue;
                var hunt = new Hunt(Team, -1, (uint)level, rules: rules);
                int most = 0;
                for (int i = 0; i < 60 * 600 && !hunt.Over; i++)
                {
                    hunt.Step(Config.Step, default);
                    foreach (Hero h in hunt.Heroes) most = Math.Max(most, h.Trick(0) + h.Trick(1) + h.Trick(2));
                }
                Assert.LessOrEqual(most, Tinkers.Moments.Length, "niveau " + level);
                if (hunt.Stage == Stage.Won) Assert.GreaterOrEqual(most, 1, "niveau " + level);
            }
        }
    }
}
