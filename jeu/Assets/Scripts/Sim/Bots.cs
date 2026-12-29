using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    /// <summary>Ce qu'un bot retient d'un pas de temps à l'autre.</summary>
    public sealed class BotMind
    {
        public double Clock, Alarm, Wait, NextAim, NextBet;
        public readonly MarbleTrace Trace = new MarbleTrace();

        public BotMind(int index) => Clock = index * 0.13;
    }

    public static class Bots
    {
        private const int AimSamples = 40;
        private const double AimPeriod = 0.35, BetPeriod = 0.6;
        /// <summary>Écart gardé entre deux champions debout, et vitesse à laquelle un bot s'écarte.</summary>
        private const double Elbow = 0.95, Aside = 0.8;
        /// <summary>Distance de combat préférée, dans l'ordre de <see cref="HeroId"/>.</summary>
        internal static readonly double[] Ideal = { 2.6, 2.7, 8.5, 3.4, 2.5, 2.7, 8.5, 4.2 };

        /// <summary>Commandes d'un bot pour ce pas de temps.</summary>
        public static Orders Think(Hunt hunt, Hero hero, double dt)
        {
            BotMind mind = hero.Mind;
            mind.Clock += dt;
            int pick = hero.Offer > 0 && hero.Offer < Tinkers.Patience - Tinkers.BotDelay ? 1 + (int)(hunt.Rng.Next() * Tinkers.PerHero) : 0;
            if (!hero.Up) return new Orders { Pick = pick };
            if (hunt.Versus != null) return Duelists.Think(hunt, hero, mind);
            Orders orders = Dodge(hunt, hero, mind, dt) ?? Spread(hunt, hero, Goal(hunt, hero, mind));
            orders.Pick = pick;
            double? shot = Strike(hunt, hero, mind);
            if (shot != null)
            {
                orders.Fire = true;
                orders.FireAngle = shot;
            }
            if (hero.Ready && UseSuper(hunt, hero, mind, out double? aim))
            {
                orders.Special = true;
                orders.SpecialAngle = aim;
            }
            return orders;
        }

        /// <summary>Écarte le bot d'un allié debout qui occupe la même place.</summary>
        private static Orders Spread(Hunt hunt, Hero hero, Orders orders)
        {
            foreach (Hero other in hunt.Heroes)
            {
                if (other == hero || !other.Up) continue;
                double d = Geo.Distance(other, hero);
                if (d >= Elbow) continue;
                double away = d < 0.05 ? hero.Index * 2.1 : Geo.AngleTo(other, hero);
                orders.Mx += Math.Cos(away) * Aside;
                orders.Mz += Math.Sin(away) * Aside;
            }
            double v = Math.Sqrt(orders.Mx * orders.Mx + orders.Mz * orders.Mz);
            if (v <= 1) return orders;
            orders.Mx /= v;
            orders.Mz /= v;
            return orders;
        }

        private static Orders Run(double angle, double v = 1) => new Orders { Mx = Math.Cos(angle) * v, Mz = Math.Sin(angle) * v };

        internal static Orders Go(Hero hero, Vec to, double stop = 0.35)
        {
            double d = Geo.Distance(hero, to);
            return d < stop ? default : Run(Geo.AngleTo(hero, to), Math.Min(1, d / 0.8));
        }

        internal static Orders Keep(Hero hero, Vec to, double ideal)
        {
            double d = Geo.Distance(hero, to);
            if (Math.Abs(d - ideal) < 0.7) return default;
            return Run(d > ideal ? Geo.AngleTo(hero, to) : Geo.AngleTo(to, hero));
        }

        internal static T Closest<T>(Vec from, List<T> list, Predicate<T> keep = null) where T : Body
        {
            T best = null;
            double near = double.MaxValue;
            foreach (T c in list)
            {
                if (keep != null && !keep(c)) continue;
                double d = Geo.Distance(from, c);
                if (d >= near) continue;
                near = d;
                best = c;
            }
            return best;
        }

        /// <summary>Danger le plus pressant, perçu après le temps de réaction.</summary>
        private static Orders? Dodge(Hunt hunt, Hero hero, BotMind mind, double dt)
        {
            double? escape = Threat(hunt, hero);
            if (escape == null)
            {
                mind.Alarm = 0;
                return null;
            }
            mind.Alarm += dt;
            if (mind.Alarm < Config.BotReaction) return null;
            return Run(escape.Value);
        }

        private static double? Threat(Hunt hunt, Hero hero)
        {
            Lizard lizard = hunt.Lizard;
            LizardAttack a = lizard.Attack;
            double gap = Geo.Distance(lizard, hero);
            double toHero = Geo.AngleTo(lizard, hero);
            if (a != null && a.Kind == AttackKind.Charge)
            {
                double off = Geo.AngleGap(a.Angle, toHero);
                double front = Math.Cos(off) * gap;
                double side = Math.Sin(off) * gap;
                if (hero.HasDoor && front > -1 && front < a.Reach + 3 && Math.Abs(side) < a.Half + 1.4)
                    return a.Angle + (side >= 0 ? 1 : -1) * Math.PI / 2;
            }
            if (a != null && a.Kind == AttackKind.Sweep && !a.Released && lizard.InSweep(hero, a.Radius + 0.6))
            {
                int side = Geo.AngleGap(lizard.Angle + Math.PI, toHero) < 0 ? -1 : 1;
                return gap > a.Radius * 0.6 ? toHero : toHero + side * Math.PI / 2;
            }
            if (hero.Id != HeroId.Roz || !hero.HasDoor)
                foreach (Spit s in hunt.Spits)
                    if (Geo.Distance(s, hero) < Config.Lizard.SpitRadius + 0.7) return Geo.AngleTo(s, hero);
            if (hunt.Quest?.Boss is Octopus ride && ride.Riding && gap > 0 && Geo.Distance(ride, hero) < Octopus.ArmReach + 0.4)
                return Geo.AngleTo(ride, hero);
            foreach (Blow b in hunt.Blows)
                if (!b.Done && b.Covers(hero, hero.R + 0.5) && !(b.Lane && hero.HasDoor && hero.Id == HeroId.Roz)) return b.Escape(hero);
            if (hunt.Quest?.Boss is Boss boss && !(boss is Cat || boss is Octopus || boss is Mole) && (boss.Mood == BossMood.Roll || boss.Mood == BossMood.Run))
            {
                double off = Geo.AngleGap(boss.Angle, Geo.AngleTo(boss, hero)), far = Geo.Distance(boss, hero);
                if (Math.Cos(off) > 0 && far < 12 && Math.Abs(Math.Sin(off) * far) < boss.R + 1) return boss.Angle + (off >= 0 ? 1 : -1) * Math.PI / 2;
            }
            foreach (Puddle p in hunt.Puddles)
                if (Geo.Distance(p, hero) < p.R + 0.4) return Geo.AngleTo(p, hero);
            return null;
        }

        private static Orders Goal(Hunt hunt, Hero hero, BotMind mind)
        {
            foreach (Hero fallen in hunt.Heroes)
            {
                if (fallen.Up || Geo.Distance(fallen, hero) >= 24) continue;
                if (Closest(fallen, hunt.Heroes, h => h.Up && h.IsBot) == hero) return Go(hero, fallen, Config.ReviveRange * 0.6);
                break;
            }
            if (hero.Hp < hero.MaxHp * 0.45)
            {
                Body care = Healing(hunt, hero);
                if (care != null) return Go(hero, care, 0.8);
            }
            if (hunt.Quest != null) return Errands.Goal(hunt, hero, mind);
            if (hunt.Critters.Count > 0) return Keep(hero, Closest(hero, hunt.Critters), Ideal[(int)hero.Id] - 0.8);
            if (hunt.Stage == Stage.Arrival) return Go(hero, Beside(hunt.Map.LizardStart, hunt.Map.Start, 7, hero.Index));
            if (hunt.Stage == Stage.Swarm) return Go(hero, Beside(hunt.Map.First.Center, hunt.Map.Start, 0.5, hero.Index));
            if (hunt.Stage == Stage.Chase) return Follow(hunt, hero);
            Flower flower = ShadeDuty(hunt, hero, mind);
            return flower != null ? Go(hero, flower, flower.R + 1.1) : Fight(hunt, hero);
        }

        private static Body Healing(Hunt hunt, Hero hero)
        {
            Region zone = hunt.Arena[0];
            Body cactus = Closest(hero, hunt.Cacti, c => !c.Used && (hunt.Quest != null || Geo.Distance(c, zone.Center) < zone.R));
            Body paint = Closest(hero, hunt.Paints, p => !OwnCloud(p, hero));
            Body spot = cactus == null || paint != null && Geo.Distance(hero, paint) < Geo.Distance(hero, cactus) ? paint : cactus;
            return spot != null && Geo.Distance(spot, hero) < 14 ? spot : null;
        }

        /// <summary>Le nuage suit Mizzle : elle ne peut pas courir après.</summary>
        internal static bool OwnCloud(Paint paint, Hero hero) => paint.Owner == hero && hero.Id == HeroId.Mizzle && !paint.Revives;

        private static Orders Follow(Hunt hunt, Hero hero)
        {
            if (hero.Id == HeroId.Magpie)
                foreach (Scrap s in hunt.Scraps)
                    if (s.X > hero.X - 1 && Geo.Distance(s, hero) < 5) return Go(hero, s);
            Vec path = hunt.Map.Last.Center;
            foreach (Vec stop in hunt.Map.Tunnel)
            {
                if (hero.X >= stop.X - 1) continue;
                path = stop;
                break;
            }
            return Go(hero, new Vec(path.X, path.Z + (hero.Index - 1) * 2));
        }

        /// <summary>Place d'un bot à d mètres de from vers to, les trois côte à côte.</summary>
        private static Vec Beside(Vec from, Vec to, double d, int index)
        {
            double a = Geo.AngleTo(from, to);
            return from.Along(a, d).Along(a + Math.PI / 2, (index - 1) * 3);
        }

        private static Flower LyingFlower(Hunt hunt)
        {
            Region zone = hunt.Arena[0];
            foreach (Flower f in hunt.Flowers)
                if (f.State == FlowerState.Down && Geo.Distance(f, zone.Center) < zone.R + 3) return f;
            return null;
        }

        /// <summary>Un seul bot s'occupe de rabattre la fleur, après avoir laissé sa chance au joueur.</summary>
        private static Flower ShadeDuty(Hunt hunt, Hero hero, BotMind mind)
        {
            if (LyingFlower(hunt) != null || hunt.Lizard.Empty)
            {
                mind.Wait = 0;
                return null;
            }
            if (hunt.Heroes.Find(h => h.Up && h.IsBot && !h.Spec.Ranged) != hero) return null;
            mind.Wait += Config.Step;
            if (mind.Wait < Config.BotFlowerPatience) return null;
            Region zone = hunt.Arena[0];
            return Closest(hunt.Lizard, hunt.Flowers, f => f.State == FlowerState.Up && Geo.Distance(f, zone.Center) < zone.R + 1);
        }

        /// <summary>Position de combat, en gardant l'ombre entre le lézard et soi.</summary>
        private static Orders Fight(Hunt hunt, Hero hero)
        {
            Lizard lizard = hunt.Lizard;
            if (lizard.Underground) return Go(hero, hunt.Arena[0].Center, 6);
            Flower shade = LyingFlower(hunt);
            if (shade != null && hunt.ShadeAt(lizard) == null && lizard.State != LizardState.Stun && lizard.Target == hero)
                return Go(hero, shade.Shade.Along(Geo.AngleTo(lizard, shade.Shade), 2.5));
            if (hero.Spec.Ranged) return Keep(hero, lizard, Ideal[(int)hero.Id]);
            LizardPart spot = lizard.WeakSpot();
            bool odd = hero.Index % 2 == 1;
            if (spot.Part == Part.Tail) return Go(hero, spot.Position.Along(lizard.Angle + Math.PI + (odd ? 0.9 : -0.9), spot.R + 1.4), 0.5);
            double flank = lizard.Angle + (odd ? 1.1 : -1.1);
            return Go(hero, spot.Position.Along(spot.Part == Part.Body ? flank + Math.PI / 4 : flank, spot.R + 1.5), 0.5);
        }

        private static double? Strike(Hunt hunt, Hero hero, BotMind mind)
        {
            if (hero.Cooldown > 0) return null;
            if (hero.Id == HeroId.Carom) return AimMarble(hunt, hero, mind, hero.Spec.Attack, false);
            if (hunt.Quest != null && Errands.Flower(hunt, hero) is Flower shade && Reach(hero, shade)) return Geo.AngleTo(hero, shade);
            Critter prey = Errands.Prey(hunt, hero);
            if (prey != null && !prey.Hidden && Reach(hero, prey)) return Geo.AngleTo(hero, prey);
            if (mind.Wait >= Config.BotFlowerPatience)
            {
                Flower flower = Closest(hero, hunt.Flowers, f => f.State == FlowerState.Up);
                if (flower != null && Reach(hero, flower)) return Geo.AngleTo(hero, flower);
            }
            if (hunt.Lizard.Underground || hunt.Stage == Stage.Arrival) return null;
            foreach (Barrel b in hunt.Barrels)
                if (!b.Gone && Reach(hero, b) && Geo.Distance(b, hunt.Lizard) < Config.BlastRadius) return Geo.AngleTo(hero, b);
            LizardPart spot = hunt.Lizard.WeakSpot();
            if (Reach(hero, spot)) return Geo.AngleTo(hero, spot);
            for (int i = 0; i < hunt.Lizard.PartCount; i++)
            {
                LizardPart p = hunt.Lizard.PartAt(i);
                if (Reach(hero, p)) return Geo.AngleTo(hero, p);
            }
            return null;
        }

        internal static bool Reach(Hero hero, Body c) => Geo.Distance(hero, c) - c.R < hero.Weapon.Range;

        /// <summary>Cherche l'angle qui touche la bonne partie avec le plus de rebonds utiles.</summary>
        /// <param name="bet">Pari de Carom : il faut toucher le point faible après un rebond.</param>
        private static double? AimMarble(Hunt hunt, Hero hero, BotMind mind, AttackSpec spec, bool bet)
        {
            if (!bet && mind.Clock < mind.NextAim) return null;
            mind.NextAim = mind.Clock + AimPeriod;
            Critter prey = Errands.Prey(hunt, hero);
            if (prey != null) return prey.Hidden ? (double?)null : Geo.AngleTo(hero, prey);
            Lizard lizard = hunt.Lizard;
            if (lizard.Underground || hunt.Stage == Stage.Arrival) return null;
            Part want = lizard.WeakSpot().Part;
            double bestScore = 0;
            double? best = null;
            double offset = hunt.Rng.Next() * Math.PI * 2;
            for (int i = 0; i <= AimSamples; i++)
            {
                bool direct = i == AimSamples;
                if (direct && bet) break;
                double angle = direct ? Geo.AngleTo(hero, lizard.WeakSpot()) : offset + (double)i / AimSamples * Math.PI * 2;
                MarbleTrace trace = mind.Trace;
                trace.Run(hero.Position.Along(angle, 0.9), angle, spec, hunt.Solids, hunt.Doors, lizard);
                if (trace.Part == null || bet && (trace.Part != want || trace.Bounces == 0)) continue;
                double score = (trace.Part == want ? 1.6 : 1) * Math.Pow(spec.Growth, trace.Bounces);
                if (score <= bestScore) continue;
                bestScore = score;
                best = angle;
            }
            return best;
        }

        /// <summary>Vrai si le monstre, ou trois petites bêtes, se trouvent à cette distance.</summary>
        private static bool Crowd(Hunt hunt, Hero hero, double reach)
        {
            int near = 0;
            foreach (Critter c in hunt.Critters)
            {
                if (c.Hidden || Geo.Distance(c, hero) - c.R >= reach) continue;
                if (c.Massive) return true;
                near++;
            }
            if (near >= 3) return true;
            if (hunt.Quest != null || hunt.Lizard.Underground || hunt.Stage == Stage.Arrival) return false;
            LizardPart spot = hunt.Lizard.WeakSpot();
            return Geo.Distance(hero, spot) - spot.R < reach;
        }

        /// <summary>Vrai si le bot lance son super. Un angle nul demande la visée automatique.</summary>
        private static bool UseSuper(Hunt hunt, Hero hero, BotMind mind, out double? angle)
        {
            angle = null;
            Lizard lizard = hunt.Lizard;
            switch (hero.Id)
            {
                case HeroId.Roz:
                    if (hunt.Quest != null) return Errands.PlantDoor(hunt, hero, out angle);
                    LizardAttack a = lizard.Attack;
                    if (a == null || a.Kind != AttackKind.Charge || a.Released || a.T < a.Windup * 0.5) return false;
                    double off = Geo.AngleGap(a.Angle, Geo.AngleTo(lizard, hero));
                    if (Math.Cos(off) <= 0 || Math.Abs(Math.Sin(off) * Geo.Distance(lizard, hero)) >= 2.4) return false;
                    angle = Geo.AngleTo(hero, lizard);
                    return true;
                case HeroId.Magpie:
                    if (hero.Scrap < 4) return false;
                    if (lizard.Underground)
                    {
                        Critter close = Closest(hero, hunt.Critters, c => !c.Hidden);
                        if (close == null || !Reach(hero, close)) return false;
                        angle = Geo.AngleTo(hero, close);
                        return true;
                    }
                    if (!lizard.Empty && lizard.State != LizardState.Stun && lizard.TailDown <= 0.3) return false;
                    LizardPart spot = lizard.WeakSpot();
                    angle = Geo.AngleTo(hero, spot);
                    return Geo.Distance(hero, spot) - spot.R < 3.5;
                case HeroId.Carom:
                    if (hunt.Critters.Count > 0 || mind.Clock < mind.NextBet) return false;
                    mind.NextBet = mind.Clock + BetPeriod;
                    if (!lizard.Empty && lizard.State != LizardState.Stun) return false;
                    angle = AimMarble(hunt, hero, mind, hero.Spec.Super.Marble, true);
                    return angle != null;
                case HeroId.Bumper:
                    return hero.Scrap >= Config.StunAir && Crowd(hunt, hero, hero.Spec.Super.Radius - 0.5) && lizard.State != LizardState.Stun;
                case HeroId.Lido:
                    return Crowd(hunt, hero, 7);
                case HeroId.Glare:
                    Critter seen = Errands.Prey(hunt, hero);
                    if (seen != null && seen.Hidden) return false;
                    Body mark = seen;
                    if (mark == null)
                    {
                        if (lizard.Underground || hunt.Stage == Stage.Arrival || !lizard.Empty && lizard.State != LizardState.Stun) return false;
                        mark = lizard.WeakSpot();
                    }
                    angle = Geo.AngleTo(hero, mark);
                    return Geo.Distance(hero, mark) < hero.Spec.Super.Range - 2;
                default:
                    bool fallen = false;
                    int hurt = 0;
                    foreach (Hero h in hunt.Heroes)
                    {
                        double d = Geo.Distance(h, hero);
                        fallen |= !h.Up && d < 9;
                        if (h.Up && h.Hp < h.MaxHp * 0.55 && d < 8) hurt++;
                    }
                    return fallen || hurt >= 2 || hero.Hp < hero.MaxHp * 0.35;
            }
        }
    }
}
