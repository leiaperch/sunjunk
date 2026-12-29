using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    /// <summary>Conduite des bots dans un combat entre équipes.</summary>
    internal static class Duelists
    {
        private const int AimSamples = 24;
        private const double AimPeriod = 0.45, AimError = 0.13, Lead = 0.55, Hungry = 0.4, Care = 11, Strafe = 0.75;
        private const double WorryAt = 0.2, Pull = 1.2, ShadeSeek = 5, Notice = 8;
        /// <summary>Distance de combat préférée, dans l'ordre de <see cref="HeroId"/>.</summary>
        private static readonly double[] Ideal = { 2.2, 2.6, 7, 2.6, 2.2, 2.6, 7.5, 3.6 };

        public static Orders Think(Hunt hunt, Hero hero, BotMind mind)
        {
            Hero foe = Rival(hunt, hero);
            Orders orders = Goal(hunt, hero, foe, mind);
            if (hero.Cooldown <= 0)
            {
                double? shot = hero.Id == HeroId.Carom ? Aim(hunt, hero, foe, mind, hero.Spec.Attack, false) : Strike(hunt, hero, foe);
                orders.Fire = shot != null;
                orders.FireAngle = shot;
            }
            if (foe == null || !hero.Ready || !UseSuper(hunt, hero, foe, mind, out double? aim)) return orders;
            orders.Special = true;
            orders.SpecialAngle = aim;
            return orders;
        }

        private static Hero Rival(Hunt hunt, Hero hero)
        {
            Hero best = null;
            double score = double.MaxValue;
            foreach (Hero h in hunt.Heroes)
            {
                if (h.Side == hero.Side || !h.Up) continue;
                double s = Geo.Distance(h, hero) + 5 * h.Hp / h.MaxHp;
                if (s >= score) continue;
                score = s;
                best = h;
            }
            return best;
        }

        private static Orders Goal(Hunt hunt, Hero hero, Hero foe, BotMind mind)
        {
            Versus versus = hunt.Versus;
            if (hero.Hp < hero.MaxHp * Hungry)
            {
                Body care = Healing(hunt, hero);
                if (care != null) return Bots.Go(hero, care, 0.6);
            }
            if (versus.Duel)
            {
                bool sun = versus.TimeLeft < ShadeSeek;
                if (sun && hunt.ShadeAt(hero) == null)
                {
                    Orders? cover = Cover(hunt, hero);
                    if (cover != null) return cover.Value;
                }
                return foe == null ? default : Dance(hunt, hero, foe, mind, sun);
            }
            Hero fallen = Fallen(hunt, hero);
            if (fallen != null) return Bots.Go(hero, fallen, Config.ReviveRange * 0.6);
            Vec center = hunt.Map.First.Center;
            Flower flower = Spoiler(hunt, hero);
            if (flower != null) return Bots.Go(hero, flower, flower.R + 1.1);
            bool inside = Geo.Distance(hero, center) < Versus.MachineRadius - 0.6;
            if (foe != null && Geo.Distance(foe, hero) < Notice && (inside || Geo.Distance(foe, center) < Versus.MachineRadius + 2))
                return Dance(hunt, hero, foe, mind, false);
            return Bots.Go(hero, center.Along(hero.Index % hunt.Rules.SideSize * 2.1 + hero.Side, 2), 0.8);
        }

        /// <summary>Tourne autour de l'adversaire à bonne distance, en changeant de sens.</summary>
        private static Orders Dance(Hunt hunt, Hero hero, Hero foe, BotMind mind, bool shaded)
        {
            double gap = Geo.Distance(hero, foe), ideal = Ideal[(int)hero.Id], to = Geo.AngleTo(hero, foe);
            if (hero.Hp < hero.MaxHp * 0.3) ideal += 2.5;
            double near = Math.Max(-1, Math.Min(1, (gap - ideal) / 1.2));
            double turn = Strafe * (Math.Sin(mind.Clock * 1.7 + hero.Index * 2) >= 0 ? 1 : -1);
            double x = Math.Cos(to) * near - Math.Sin(to) * turn, z = Math.Sin(to) * near + Math.Cos(to) * turn;
            Vec center = hunt.Map.First.Center;
            if (!hunt.Versus.Duel && Geo.Distance(hero, center) > Versus.MachineRadius - 1)
            {
                double home = Geo.AngleTo(hero, center);
                x += Math.Cos(home) * Pull;
                z += Math.Sin(home) * Pull;
            }
            Vec next = new Vec(hero.X + x * 1.2, hero.Z + z * 1.2);
            if (shaded && hunt.ShadeAt(next) == null)
            {
                Flower f = Lying(hunt);
                if (f != null) return Bots.Go(hero, f.Shade);
            }
            return new Orders { Mx = x, Mz = z };
        }

        private static Flower Lying(Hunt hunt)
        {
            foreach (Flower f in hunt.Flowers)
                if (f.State == FlowerState.Down) return f;
            return null;
        }

        private static Orders? Cover(Hunt hunt, Hero hero)
        {
            Flower lying = Lying(hunt);
            if (lying != null) return Bots.Go(hero, lying.Shade);
            Flower up = Bots.Closest(hero, hunt.Flowers, f => f.State == FlowerState.Up);
            return up == null ? (Orders?)null : Bots.Go(hero, up, up.R + 1.1);
        }

        private static Body Healing(Hunt hunt, Hero hero)
        {
            Body cactus = Bots.Closest(hero, hunt.Cacti, c => !c.Used);
            Body paint = Bots.Closest(hero, hunt.Paints, p => p.Owner != null && p.Owner.Side == hero.Side && !Bots.OwnCloud(p, hero));
            Body spot = cactus == null || paint != null && Geo.Distance(hero, paint) < Geo.Distance(hero, cactus) ? paint : cactus;
            return spot != null && Geo.Distance(spot, hero) < Care ? spot : null;
        }

        private static Hero Fallen(Hunt hunt, Hero hero)
        {
            foreach (Hero h in hunt.Heroes)
                if (!h.Up && h.Side == hero.Side && Geo.Distance(h, hero) < 5 && Bots.Closest(h, hunt.Heroes, o => o.Up && o.Side == hero.Side) == hero) return h;
            return null;
        }

        /// <summary>Fleur à rabattre pour couper la charge de l'autre équipe. Un seul bot s'en occupe.</summary>
        private static Flower Spoiler(Hunt hunt, Hero hero)
        {
            Versus versus = hunt.Versus;
            int other = 1 - hero.Side;
            bool theirs = versus.Hold == (other == 0 ? Hold.Left : Hold.Right);
            if (!theirs || versus.Charge[other] < WorryAt) return null;
            Flower flower = Bots.Closest(hero, hunt.Flowers, f => f.State == FlowerState.Up);
            if (flower == null || Bots.Closest(flower, hunt.Heroes, h => h.Up && h.IsBot && h.Side == hero.Side && !h.Spec.Ranged) != hero) return null;
            return flower;
        }

        private static double? Strike(Hunt hunt, Hero hero, Hero foe)
        {
            if (foe != null && Bots.Reach(hero, foe)) return Geo.AngleTo(hero, foe);
            Versus versus = hunt.Versus;
            bool wantsShade = versus.Duel ? versus.TimeLeft < ShadeSeek && Lying(hunt) == null : Spoiler(hunt, hero) != null;
            if (!wantsShade) return null;
            Flower flower = Bots.Closest(hero, hunt.Flowers, f => f.State == FlowerState.Up);
            return flower != null && Bots.Reach(hero, flower) ? Geo.AngleTo(hero, flower) : (double?)null;
        }

        /// <summary>Angle d'une bille qui passe sur l'adversaire, avec une erreur de main.</summary>
        /// <param name="bet">Pari de Carom : il faut un rebond avant de toucher.</param>
        private static double? Aim(Hunt hunt, Hero hero, Hero foe, BotMind mind, AttackSpec spec, bool bet)
        {
            if (!bet && mind.Clock < mind.NextAim) return null;
            mind.NextAim = mind.Clock + AimPeriod;
            if (foe == null) return null;
            double flight = Geo.Distance(hero, foe) / spec.Speed * Lead;
            Vec mark = foe.Position.Along(foe.Angle, foe.Speed * flight);
            double straight = Geo.AngleTo(hero, mark), offset = hunt.Rng.Next() * Math.PI * 2, bestScore = 0;
            double? best = null;
            for (int i = 0; i <= AimSamples; i++)
            {
                bool direct = i == AimSamples;
                if (direct && bet) break;
                double angle = direct ? straight : offset + (double)i / AimSamples * Math.PI * 2;
                mind.Trace.Run(hero.Position.Along(angle, 0.9), angle, spec, hunt.Solids, hunt.Doors, hunt.Lizard);
                int bounces = mind.Trace.BouncesTo(mark, foe.R + spec.Radius);
                if (bounces < 0 || bet && bounces == 0) continue;
                double score = direct ? 2 : Math.Pow(Math.Max(1, spec.Growth), bounces) / (1 + bounces);
                if (score <= bestScore) continue;
                bestScore = score;
                best = angle;
            }
            return best == null ? null : best + (hunt.Rng.Next() - 0.5) * 2 * AimError;
        }

        private static bool UseSuper(Hunt hunt, Hero hero, Hero foe, BotMind mind, out double? angle)
        {
            angle = Geo.AngleTo(hero, foe);
            double gap = Geo.Distance(hero, foe);
            switch (hero.Id)
            {
                case HeroId.Roz: return gap < Config.Versus.DoorReach;
                case HeroId.Magpie: return hero.Scrap >= 3 && gap < hero.Spec.Super.Range - 0.6;
                case HeroId.Carom:
                    if (mind.Clock < mind.NextBet) return false;
                    mind.NextBet = mind.Clock + AimPeriod;
                    angle = Aim(hunt, hero, foe, mind, hero.Spec.Super.Marble, true);
                    return angle != null;
                case HeroId.Bumper: return hero.Scrap >= Config.StunAir && gap < hero.Spec.Super.Radius - 0.4;
                case HeroId.Lido: return gap < 6;
                case HeroId.Glare: return gap < hero.Spec.Super.Range - 3 && foe.Speed < 1;
                default:
                    foreach (Hero h in hunt.Heroes)
                        if (h.Side == hero.Side && Geo.Distance(h, hero) < 8 && (!h.Up || h.Hp < h.MaxHp * 0.45)) return true;
                    return false;
            }
        }
    }
}
