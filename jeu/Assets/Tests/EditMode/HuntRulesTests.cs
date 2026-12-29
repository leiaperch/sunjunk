using System;
using System.Linq;
using Coop.Sim;
using NUnit.Framework;

namespace Coop.Tests
{
    public sealed class HuntRulesTests
    {
        const double Lethal = 999;

        static Hunt Make(params HeroId[] team)
        {
            var hunt = new Hunt(team.Length > 0 ? team : new[] { HeroId.Roz, HeroId.Magpie, HeroId.Drip }, 0, 7);
            hunt.ClearCritters();
            hunt.Lizard.Wake();
            return hunt;
        }

        static Flower Fold(Hunt hunt)
        {
            Flower flower = hunt.Flowers[0];
            for (int i = 0; i < Config.FlowerHits; i++) hunt.HitFlower(flower);
            return flower;
        }

        static HeroId[] TeamOf(HeroId first, params HeroId[] others) =>
            new[] { first }.Concat(others.Where(id => id != first).Take(Hunt.TeamSize - 1)).ToArray();

        [Test]
        public void HornsResistInSunAndBreakInShade()
        {
            Hunt hunt = Make();
            Lizard lizard = hunt.Lizard;
            Assert.IsTrue(lizard.Receive(Part.Horns, 5000, 0).Value.Blocked);
            Assert.AreEqual(2, lizard.HornsLeft);

            Flower flower = Fold(hunt);
            lizard.MoveTo(flower.Shade);
            for (double t = 0; t < Config.Lizard.DrainTime + 0.1; t += Config.Step) lizard.UpdateSun(Config.Step);
            Assert.IsTrue(lizard.Empty);
            Assert.AreEqual(Broke.Horn, lizard.Receive(Part.Horns, Config.Lizard.HornHp, 0).Value.Broke);
            Assert.AreEqual(1, lizard.HornsLeft);
        }

        [Test]
        public void FoldedFlowerRisesThenRestsBeforeServingAgain()
        {
            Hunt hunt = Make();
            Flower flower = Fold(hunt);
            Assert.AreEqual(FlowerState.Down, flower.State);
            hunt.StepFlowers(Config.FlowerFolded + 0.1);
            Assert.AreEqual(FlowerState.Rest, flower.State);
            hunt.HitFlower(flower);
            Assert.AreEqual(FlowerState.Rest, flower.State);
            hunt.StepFlowers(Config.FlowerRest + 0.1);
            Assert.AreEqual(FlowerState.Up, flower.State);
        }

        [Test]
        public void PlantedDoorStunsChargingLizard()
        {
            Hunt hunt = Make();
            Lizard lizard = hunt.Lizard;
            Hero roz = hunt.Heroes[0];
            lizard.MoveTo(new Vec(0, 0));
            lizard.Angle = 0;
            roz.MoveTo(new Vec(9, 0));
            lizard.Target = roz;
            lizard.Enter(LizardState.Attack);
            lizard.Charge();
            hunt.PlantDoor(roz, Math.PI);
            for (double t = 0; t < 2 && lizard.State != LizardState.Stun; t += Config.Step) lizard.Step(Config.Step);
            Assert.AreEqual(LizardState.Stun, lizard.State);
            Assert.IsNull(hunt.Doors[roz.Side]);
        }

        [TestCase(0, Part.Tail, false)]
        [TestCase(1, Part.Horns, false)]
        [TestCase(1, Part.Tail, true)]
        public void CaromBetPaysOnlyAfterBounceOnChosenPart(int bounces, Part lucky, bool pays)
        {
            const int tailSlot = 2;
            Hunt hunt = Make(HeroId.Carom, HeroId.Magpie, HeroId.Drip);
            LizardPart tail = hunt.Lizard.PartAt(tailSlot);
            double before = hunt.Lizard.Hp;
            var marble = new Marble
            {
                X = tail.X, Z = tail.Z, R = 0.5, Vx = 1, Damage = 100, Growth = 1,
                Bounces = bounces, Lucky = lucky, Owner = hunt.Heroes[0],
            };
            hunt.MarbleHits(marble);
            Assert.AreEqual(pays, before - hunt.Lizard.Hp > 0);
        }

        [Test]
        public void DownedAllyRisesWhenSomeoneStaysClose()
        {
            Hunt hunt = Make();
            Hero roz = hunt.Heroes[0];
            hunt.Hurt(roz, Lethal);
            Assert.IsFalse(roz.Up);
            hunt.Heroes[1].MoveTo(new Vec(roz.X + 1, roz.Z));
            hunt.Heroes[2].MoveTo(new Vec(roz.X + 9, hunt.Heroes[2].Z));
            for (double t = 0; t < 3.1; t += Config.Step) roz.Step(Config.Step, default);
            Assert.IsTrue(roz.Up);
        }

        [TestCase(HeroId.Roz, 1)]
        [TestCase(HeroId.Magpie, 2)]
        public void HaulKeepsBrokenPartsAfterDefeat(HeroId first, int horns)
        {
            Hunt hunt = Make(first, HeroId.Carom, HeroId.Drip);
            hunt.PartBroken(Broke.Horn);
            foreach (Hero hero in hunt.Heroes) hunt.Hurt(hero, Lethal);
            hunt.Progress();
            Assert.AreEqual(Stage.Lost, hunt.Stage);
            Assert.AreEqual(horns, hunt.Haul().Horns);
        }

        [TestCase(HeroId.Roz)]
        [TestCase(HeroId.Magpie)]
        [TestCase(HeroId.Carom)]
        [TestCase(HeroId.Drip)]
        public void NobodyLeavesTheField(HeroId id)
        {
            var hunt = new Hunt(TeamOf(id, HeroId.Roz, HeroId.Magpie, HeroId.Carom, HeroId.Drip), 0, 3);
            var middle = new Vec(33, 0);
            for (double t = 0; t < 60 && !hunt.Over; t += Config.Step)
            {
                hunt.Events.Clear();
                hunt.Step(Config.Step, new Orders { Mx = 1, Mz = Math.Sin(t), Fire = true, Special = true, FireAngle = t, SpecialAngle = t });
                foreach (Hero hero in hunt.Heroes) Assert.Less(Geo.Distance(hero, middle), 60);
            }
        }

        [TestCase(HeroId.Roz)]
        [TestCase(HeroId.Magpie)]
        [TestCase(HeroId.Carom)]
        [TestCase(HeroId.Drip)]
        public void EachHeroRunsAtTheirOwnSpeed(HeroId id)
        {
            const int steps = 30;
            var hunt = new Hunt(TeamOf(id, HeroId.Roz, HeroId.Magpie, HeroId.Drip));
            double from = hunt.Player.X;
            for (int i = 0; i < steps; i++) hunt.Step(Config.Step, new Orders { Mx = 1 });
            Assert.AreEqual(hunt.Player.Spec.Speed, (hunt.Player.X - from) / (steps * Config.Step), 0.6);
        }
    }
}
