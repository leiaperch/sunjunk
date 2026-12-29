using System;

namespace Coop.Sim
{
    /// <summary>Conduite des bots pendant une mission.</summary>
    internal static class Errands
    {
        private const double Watch = 9, Bother = 5;

        /// <summary>Bête à frapper : la fragile d'abord, puis la plus proche. Un grand monstre passe après les petites qui collent.</summary>
        internal static Critter Prey(Hunt hunt, Hero hero)
        {
            Boss boss = hunt.Quest?.Boss;
            if (hunt.Rules.Mode == ModeId.Nests)
            {
                Critter close = Bots.Closest(hero, hunt.Critters, c => !c.Massive);
                return close != null && Geo.Distance(close, hero) < Bother ? close : (Critter)Nest(hunt, hero) ?? close;
            }
            if (boss == null) return Bots.Closest(hero, hunt.Critters);
            Critter pest = Bots.Closest(hero, hunt.Critters, c => !c.Massive);
            if (pest != null && (boss.Hidden || Geo.Distance(pest, hero) < Bother)) return pest;
            if (boss is Caterpillar) return Bots.Closest(hero, hunt.Critters, c => c.Kind == CritterKind.Wagon && c.Weak) ?? Bots.Closest(hero, hunt.Critters, c => c.Kind == CritterKind.Wagon) ?? boss;
            Critter head = hunt.Critters.Find(c => c.Kind == CritterKind.Head);
            return head != null && (hero.Spec.Ranged || Geo.Distance(head, hero) < 7) ? head : boss;
        }

        internal static Orders Goal(Hunt hunt, Hero hero, BotMind mind)
        {
            Quest quest = hunt.Quest;
            Flower flower = Flower(hunt, hero);
            if (flower != null) return Bots.Go(hero, flower, flower.R + 1.1);
            double reach = Bots.Ideal[(int)hero.Id] - 0.8;
            if (quest.Boss != null)
            {
                if (quest.Boss is Octopus ride && ride.Riding) return Bots.Keep(hero, ride, Octopus.ArmReach + 1.2);
                Critter prey = Prey(hunt, hero);
                return Bots.Keep(hero, prey, reach + (prey.Grand ? prey.R - 0.3 : 0));
            }
            if (quest.Mode == ModeId.Nests)
            {
                Critter prey = Prey(hunt, hero);
                return prey == null ? default : Bots.Keep(hero, prey, reach + (prey.Massive ? prey.R - 0.3 : 0));
            }
            if (quest.Mode == ModeId.Harvest) return Fetch(hunt, hero, reach);
            Critter near = Bots.Closest(quest.Core, hunt.Critters);
            if (near != null && Geo.Distance(near, quest.Core) < Watch) return Bots.Keep(hero, Bots.Closest(hero, hunt.Critters), reach);
            double turn = quest.Angle + Math.PI + (hero.Index - 1) * 0.9;
            return Bots.Go(hero, quest.Core.Position.Along(turn, quest.Core.R + 1.6), 0.6);
        }

        /// <summary>Nid visé par toute l'équipe : le plus entamé, puis le plus proche du premier champion.</summary>
        private static Nest Nest(Hunt hunt, Hero hero)
        {
            Nest best = null;
            double score = double.MaxValue;
            foreach (Nest n in hunt.Quest.Nests)
            {
                double at = n.Life * 30 + Geo.Distance(n, hunt.Heroes[0]);
                if (n.Hp <= 0 || at >= score) continue;
                best = n;
                score = at;
            }
            return best;
        }

        private static Orders Fetch(Hunt hunt, Hero hero, double reach)
        {
            Quest quest = hunt.Quest;
            if (quest.CarriedBy(hero) != null) return Bots.Go(hero, quest.Core, 1);
            Cell stolen = quest.Cells.Find(c => c.Thief != null);
            if (stolen != null && hero.Spec.Role != Role.Reparateur) return Bots.Keep(hero, stolen, reach);
            Critter pest = Bots.Closest(hero, hunt.Critters);
            if (pest != null && Geo.Distance(pest, hero) < (hero.Spec.Ranged ? 9 : Bother)) return Bots.Keep(hero, pest, reach);
            Cell cell = Bots.Closest(hero, quest.Cells, c => c.Loose && Bots.Closest(c, hunt.Heroes, h => h.Up && quest.CarriedBy(h) == null) == hero)
                ?? Bots.Closest(hero, quest.Cells, c => c.Loose);
            return cell == null ? default : Bots.Go(hero, cell, 0.3);
        }

        /// <summary>Fleur que ce bot doit rabattre sur le grand monstre, nulle si un autre s'en charge.</summary>
        internal static Flower Flower(Hunt hunt, Hero hero)
        {
            if (hunt.Rules.Mode == ModeId.Nests) return Tap(hunt, Nest(hunt, hero), hero);
            Boss boss = hunt.Quest?.Boss;
            if (boss == null || boss.Hidden || boss.Shaded || boss.Weak || boss.Mood != BossMood.Planted && boss.Mood != BossMood.Walk && boss.Mood != BossMood.Strike) return null;
            Critter mark = boss is Caterpillar ? Bots.Closest(hero, hunt.Critters, c => c.Kind == CritterKind.Wagon) ?? boss : boss;
            return Tap(hunt, mark, hero);
        }

        /// <summary>Fleur dont l'ombre couvrirait la cible, si ce bot est le mieux placé pour la rabattre.</summary>
        private static Flower Tap(Hunt hunt, Critter mark, Hero hero)
        {
            if (mark == null || mark.Weak) return null;
            Flower flower = Bots.Closest(mark, hunt.Flowers, f => f.State == FlowerState.Up && Geo.Distance(f.Shade, mark) < Config.ShadeRadius - 1);
            if (flower == null || Bots.Closest(flower, hunt.Heroes, h => h.Up && h.IsBot && !h.Spec.Ranged) != hero) return null;
            return flower;
        }

        /// <summary>Roz plante sa portière face à une roulade, ou quand elle est débordée.</summary>
        internal static bool PlantDoor(Hunt hunt, Hero hero, out double? angle)
        {
            angle = null;
            if (hunt.Quest.Boss is Boss boss && boss.Mood == BossMood.Aim)
            {
                Blow lane = hunt.Blows.Find(b => b.Owner == boss && b.Lane);
                if (lane == null || lane.Ripeness < 0.4 || !lane.Covers(hero, 0.4)) return false;
                angle = Geo.AngleTo(hero, boss);
                return true;
            }
            int near = 0;
            foreach (Critter c in hunt.Critters)
                if (!c.Massive && Geo.Distance(c, hero) < 3) near++;
            if (near < 3) return false;
            angle = Geo.AngleTo(hero, Bots.Closest(hero, hunt.Critters));
            return true;
        }
    }
}
