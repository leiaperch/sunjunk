using Coop.Game;
using Coop.Sim;
using NUnit.Framework;

namespace Coop.Tests
{
    public sealed class LineupTests
    {
        const int Seeds = 40;

        static Hunt Mirror(HeroId id, int player) => new Hunt(new[] { id, id }, player, 1, rules: new Rules(ArenaId.Dunes, ModeId.Duel));

        [Test]
        public void ARivalPlayingTheSameChampionNeverWearsMyOutfit()
        {
            for (int hero = 0; hero < Config.Playable; hero++)
                for (int skin = 0; skin < Skins.Count((HeroId)hero); skin++)
                {
                    int worn = skin;
                    Hunt hunt = Mirror((HeroId)hero, 0);
                    Assert.AreEqual(worn, Lineup.Shown(hunt, _ => worn, 0), "le joueur garde sa tenue");
                    Assert.AreNotEqual(worn, Lineup.Shown(hunt, _ => worn, 1), $"{(HeroId)hero}, tenue {skin}");
                }
        }

        [Test]
        public void TheSecondSeatSeesTheFirstOneChange()
        {
            Hunt hunt = Mirror(HeroId.Drip, 1);
            Assert.AreEqual(2, Lineup.Shown(hunt, _ => 2, 1));
            Assert.AreNotEqual(2, Lineup.Shown(hunt, _ => 2, 0));
        }

        [Test]
        public void ARivalWithAnotherChampionKeepsItsOutfit()
        {
            var hunt = new Hunt(new[] { HeroId.Drip, HeroId.Roz }, 0, 1, rules: new Rules(ArenaId.Dunes, ModeId.Duel));
            for (int skin = 0; skin < Skins.Count(HeroId.Roz); skin++) Assert.AreEqual(skin, Lineup.Shown(hunt, _ => skin, 1));
        }
    }
}
