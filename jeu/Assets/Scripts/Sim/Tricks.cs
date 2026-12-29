using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    /// <summary>Bricolages d'un champion : le choix, puis ce que chacun change en jeu.</summary>
    public sealed partial class Hero
    {
        private const double ChimeAhead = 2.4, ChimeRadius = 2.6, ChimeDamage = 42;
        private const double BeamAhead = 2.8, BeamRadius = 3, BeamEvery = 0.5, BeamDamage = 55;
        private const double BagLife = 0.5, BagRadius = 4, BagDamage = 60, BagSafe = 1.5, BagHeal = 0.15;
        private static readonly double[] BagRest = { 14, 8 };
        private const double JunkRadius = 2.3, JunkDamage = 75, OrbitRadius = 2.3, OrbitDamage = 6, OrbitPerScrap = 1.8;
        private static readonly double[] OrbitEvery = { 0.6, 0.45 }, PlatePerScrap = { 0.07, 0.12 };
        private const double TwinSpread = 0.5, TwinReach = 14, FireworkRadius = 1.9, FireworkDamage = 14, ReturnShare = 0.35, ReturnTime = 1.6, ReturnBlind = 0.16;
        private const double JumpEvery = 1.1, JumpDamage = 11, GlueWeak = 0.15, DryDamage = 16, DryHeal = 5;
        private const double EchoRadius = 3.4, EchoDamage = 55, EchoEvery = 0.6;
        private const double CarSpeed = 0.07, CarEvery = 0.5, CarDamage = 26, CarRadius = 1.7;
        private const int CarAir = 1;
        private const double GustDelay = 0.8, GustZeal = 1.35;
        private static readonly double[] GustShare = { 0.5, 1 };
        private const double WakeEvery = 0.3, WakeRadius = 1.9, WakeDamage = 55, ScentLife = 0.5, ScentShare = 0.35, SnackPop = 9, SnackHit = 1.5;
        private const int PrismHeat = 4, HailHits = 3, ChimeHits = 3, JunkHits = 4;
        private const double PrismShare = 0.6, PrismAlone = 0.2, PrismReach = 9, EmberEvery = 0.9, EmberRadius = 1.9, EmberDamage = 17;
        private const double RainShield = 0.2, StormReach = 6, StormRadius = 1.3, StormDamage = 27, HailRadius = 2.1, HailDamage = 25;
        private static readonly double[] StormEvery = { 2, 1 }, HailNumb = { 1.2, 2 };

        /// <summary>Niveaux des bricolages, deux bits chacun.</summary>
        public int Tricks;
        /// <summary>Temps restant pour choisir, nul sans proposition ouverte.</summary>
        public double Offer;

        private readonly List<Critter> splashed = new List<Critter>();
        private int owed, beat;
        private double tick, rested, gust;
        private double gustPower;
        private bool echo;

        public int Trick(int slot) => Tinkers.Level(Tricks, slot);

        /// <summary>Ouvre une proposition, ou la garde pour après si une autre attend déjà.</summary>
        internal void Propose()
        {
            if (Offer > 0) owed++;
            else Offer = Tinkers.Patience;
        }

        /// <summary>Prend un bricolage de la proposition ouverte. Sans effet si rien n'est proposé.</summary>
        public void Choose(int slot)
        {
            if (Offer <= 0 || slot < 0 || slot >= Tinkers.PerHero || Trick(slot) >= Tinkers.Top) return;
            Tricks += 1 << slot * 2;
            Offer = 0;
            hunt.Emit(new SimEvent { Type = EventType.Tinker, X = X, Z = Z, Hero = Id, Index = Index, Amount = slot, Flag = Trick(slot) == Tinkers.Top });
            if (owed == 0) return;
            owed--;
            Offer = Tinkers.Patience;
        }

        /// <summary>Applique le choix reçu. Sans choix à la fin du temps, le hasard décide.</summary>
        private void Decide(double dt, int pick)
        {
            if (Offer <= 0) return;
            if (pick > 0)
            {
                Choose(pick - 1);
                return;
            }
            Offer -= dt;
            if (Offer > 0) return;
            Offer = dt;
            Choose((int)(hunt.Rng.Next() * Tinkers.PerHero));
        }

        /// <summary>Blesse ce qui se trouve dans un cercle et l'annonce à l'affichage.</summary>
        private void Burst(Vec at, double radius, double damage, int slot, double push = 0.8, double numb = 0)
        {
            hunt.Emit(new SimEvent { Type = EventType.Trick, X = at.X, Z = at.Z, Radius = radius, Angle = Geo.AngleTo(this, at), Hero = Id, Index = slot });
            splashed.Clear();
            foreach (Critter c in hunt.Critters)
                if (!c.Hidden && c.Hp > 0 && Geo.Distance(c, at) < radius + c.R) splashed.Add(c);
            foreach (Critter c in splashed)
            {
                if (!c.Massive) c.Numb = Math.Max(c.Numb, numb);
                c.Take(damage, this, Geo.AngleTo(at, c), push);
            }
            if (hunt.Lizard.Underground) return;
            LizardPart best = null;
            double near = radius;
            for (int i = 0; i < hunt.Lizard.PartCount; i++)
            {
                LizardPart p = hunt.Lizard.PartAt(i);
                double d = Geo.Distance(p, at) - p.R;
                if (d >= near) continue;
                near = d;
                best = p;
            }
            if (best != null) hunt.StrikeLizard(this, best.Part, damage, best.Position.Along(Geo.AngleTo(best, at), best.R));
        }

        /// <summary>Vrai une fois par intervalle.</summary>
        private bool Beat(double dt, double every)
        {
            tick += dt;
            if (tick < every) return false;
            tick = 0;
            return true;
        }

        /// <summary>Bricolages qui agissent tout seuls.</summary>
        private void Tinker(double dt)
        {
            rested = Math.Max(0, rested - dt);
            if (Tricks == 0) return;
            switch (Id)
            {
                case HeroId.Roz: Lights(dt); break;
                case HeroId.Magpie: Orbit(dt); break;
                case HeroId.Drip: Jump(dt); break;
                case HeroId.Bumper: Swell(dt); break;
                case HeroId.Lido: Plough(dt); break;
                case HeroId.Mizzle: Thunder(dt); break;
            }
        }

        private void Lights(double dt)
        {
            int beam = Trick(1), bag = Trick(2);
            Door door = hunt.Doors[Side];
            if (beam > 0 && door != null && Beat(dt, BeamEvery)) Burst(door.Position.Along(door.Angle, BeamAhead), BeamRadius, BeamDamage * beam, 1, 0.2);
            if (bag == 0 || rested > 0 || Hp >= MaxHp * BagLife) return;
            rested = BagRest[bag - 1];
            Safe = Math.Max(Safe, BagSafe);
            Mend(MaxHp * BagHeal, null);
            Burst(this, BagRadius, BagDamage, 2, 4);
        }

        private void Orbit(double dt)
        {
            int level = Trick(1);
            if (level == 0 || !Beat(dt, OrbitEvery[level - 1])) return;
            Burst(this, OrbitRadius, (OrbitDamage + OrbitPerScrap * Scrap) * level, 1, 0.3);
        }

        /// <summary>Chaque flaque fait sauter les bêtes qu'elle porte.</summary>
        private void Jump(double dt)
        {
            int level = Trick(0);
            if (level == 0 || !Beat(dt, JumpEvery)) return;
            struck.Clear();
            foreach (Critter c in hunt.Critters)
                if (!c.Hidden && c.Hp > 0 && InPaint(c)) struck.Add(c);
            foreach (Critter c in struck)
            {
                hunt.Emit(new SimEvent { Type = EventType.Trick, X = c.X, Z = c.Z, Radius = c.R + 0.6, Angle = c.Angle, Hero = Id, Index = 0 });
                c.Take(JumpDamage * level, this, c.Angle + Math.PI, 1.6 + level);
            }
            for (int i = 0; !hunt.Lizard.Underground && i < hunt.Lizard.PartCount; i++)
            {
                LizardPart p = hunt.Lizard.PartAt(i);
                if (!InPaint(p)) continue;
                hunt.Emit(new SimEvent { Type = EventType.Trick, X = p.X, Z = p.Z, Radius = p.R + 0.6, Hero = Id, Index = 0 });
                hunt.StrikeLizard(this, p.Part, JumpDamage * level, p);
                return;
            }
        }

        /// <summary>Vrai si ce corps touche une flaque de ce champion.</summary>
        private bool InPaint(Body c)
        {
            foreach (Paint p in hunt.Paints)
                if (p.Owner == this && Geo.Distance(p, c) < p.R + c.R * 0.5) return true;
            return false;
        }

        /// <summary>Surcroît de dégâts dans la glu de ce champion, 0 hors de sa peinture.</summary>
        internal double GlueOn(Body c) => Up && Id == HeroId.Drip && Trick(1) > 0 && InPaint(c) ? GlueWeak * Trick(1) : 0;

        /// <summary>Une flaque de ce champion vient de sécher.</summary>
        internal void Dry(Paint paint)
        {
            int level = Id == HeroId.Drip ? Trick(2) : 0;
            if (level == 0 || !Up) return;
            Burst(paint, paint.R + 0.4, DryDamage * level, 2, 1.2);
            foreach (Hero h in hunt.Heroes)
                if (h.Up && h.Side == Side && Geo.Distance(h, paint) < paint.R + 0.4) h.Mend(DryHeal * level, this);
        }

        private void Swell(double dt)
        {
            if (echo && rested <= 0)
            {
                echo = false;
                rested = EchoEvery;
                Burst(this, EchoRadius, EchoDamage * Trick(0), 0, 2);
            }
            if (Trick(1) > 0 && Scrap >= CarAir && Speed > 1 && Beat(dt, CarEvery) && Touching(CarRadius)) Burst(this, CarRadius, CarDamage * Trick(1), 1, 2.4);
            if (gust <= 0) return;
            gust -= dt;
            if (gust <= 0) Burst(this, Spec.Super.Radius, gustPower * GustShare[Trick(2) - 1], 2, 3);
        }

        private bool Touching(double radius)
        {
            foreach (Critter c in hunt.Critters)
                if (!c.Hidden && Geo.Distance(c, this) < radius + c.R) return true;
            for (int i = 0; !hunt.Lizard.Underground && i < hunt.Lizard.PartCount; i++)
                if (Geo.Distance(hunt.Lizard.PartAt(i), this) < radius + hunt.Lizard.PartAt(i).R) return true;
            return false;
        }

        /// <summary>Allure gagnée par Bumper gonflé. Lue aussi par la prédiction des téléphones.</summary>
        private double Pace => Id == HeroId.Bumper && Tricks > 0 ? 1 + CarSpeed * Trick(1) * Scrap : 1;

        private void Plough(double dt)
        {
            if (Under > 0 && Trick(0) > 0 && Beat(dt, WakeEvery)) Burst(this, WakeRadius, WakeDamage * Trick(0), 0, 0.6);
        }

        /// <summary>Force du coup de Lido selon la vie de sa proie.</summary>
        private double Scent(double life, Vec at)
        {
            if (Id != HeroId.Lido || Trick(1) == 0 || life > ScentLife) return 1;
            hunt.Emit(new SimEvent { Type = EventType.Trick, X = at.X, Z = at.Z, Radius = 1, Angle = Geo.AngleTo(this, at), Hero = Id, Index = 1 });
            return 1 + ScentShare * Trick(1);
        }

        /// <summary>Vie reprise par Lido sur une bête tombée ou sur un grand monstre.</summary>
        private void Snack(bool popped)
        {
            if (Id != HeroId.Lido || Trick(2) == 0) return;
            Mend((popped ? SnackPop : SnackHit) * Trick(2), null);
            if (popped) hunt.Emit(new SimEvent { Type = EventType.Trick, X = X, Z = Z, Radius = 1, Hero = Id, Index = 2 });
        }

        private void Thunder(double dt)
        {
            int level = Trick(1);
            if (level == 0 || cloud == null || !Beat(dt, StormEvery[level - 1])) return;
            Body target = Nearest(cloud, StormReach);
            if (target != null) Burst(target, StormRadius, StormDamage, 1, 0.4);
        }

        /// <summary>Bête ou partie du lézard la plus proche d'un point, ou nul.</summary>
        private Body Nearest(Vec from, double reach)
        {
            Body best = null;
            foreach (Critter c in hunt.Critters)
                if (!c.Hidden && c.Hp > 0) Closer(c, from, ref best, ref reach);
            for (int i = 0; !hunt.Lizard.Underground && i < hunt.Lizard.PartCount; i++) Closer(hunt.Lizard.PartAt(i), from, ref best, ref reach);
            return best;
        }

        private static void Closer(Body c, Vec from, ref Body best, ref double near)
        {
            double d = Geo.Distance(from, c) - c.R;
            if (d >= near) return;
            near = d;
            best = c;
        }

        /// <summary>Vrai si le nuage de ce champion abrite ce point.</summary>
        internal bool Shades(Vec p) => Id == HeroId.Mizzle && Trick(0) > 0 && Up && Overhead is Paint over && Geo.Distance(p, over) < over.R;

        internal Vec CloudSpot => Overhead;

        /// <summary>Nuage de Mizzle encore présent dans l'arène, ou null.</summary>
        public Paint Overhead
        {
            get
            {
                foreach (Paint p in hunt.Paints)
                    if (p.Owner == this && !p.Revives) return p;
                return null;
            }
        }

        internal double Shelter => RainShield * Trick(0);

        /// <summary>Vitesse de charge du super, plus haute avec le second souffle.</summary>
        private double Zeal => Id == HeroId.Bumper && Trick(2) > 0 ? GustZeal : 1;

        /// <summary>Ce qu'un coup au corps à corps déclenche en plus.</summary>
        private void AfterSlash(double angle, bool touched)
        {
            if (Tricks == 0 || !touched) return;
            beat++;
            if (Id == HeroId.Roz && Trick(0) > 0 && beat % ChimeHits == 0) Burst(Position.Along(angle, ChimeAhead), ChimeRadius, ChimeDamage * Trick(0), 0, 2.6);
            if (Id == HeroId.Magpie && Trick(0) > 0 && beat % JunkHits == 0) Burst(Position.Along(angle, 2.4), JunkRadius, JunkDamage * Trick(0), 0, 1.4);
            if (Id == HeroId.Mizzle && Trick(2) > 0 && beat % HailHits == 0)
                Burst(Position.Along(angle, Weapon.Range * 0.7), HailRadius, HailDamage * Trick(2), 2, 0.3, HailNumb[Trick(2) - 1]);
        }

        /// <summary>Part d'un coup qui passe malgré la ferraille portée et la pluie.</summary>
        private double Cover()
        {
            double share = 1;
            if (Id == HeroId.Magpie && Trick(2) > 0 && Scrap > 0)
            {
                share -= PlatePerScrap[Trick(2) - 1] * Scrap;
                hunt.Emit(new SimEvent { Type = EventType.Trick, X = X, Z = Z, Radius = 1, Hero = Id, Index = 2 });
            }
            foreach (Hero h in hunt.Heroes)
                if (h.Side == Side && h.Shades(this)) return share * (1 - h.Shelter);
            return share;
        }

        /// <summary>Le rayon chaud se divise vers d'autres cibles, et embrase le sol sous la première.</summary>
        private void Scatter(Body hit, Body mark, double damage)
        {
            if (Tricks == 0 || hit is Solid || hit is Hero) return;
            if (Trick(1) > 0 && Scrap >= Spec.Attack.MaxScrap && rested <= 0)
            {
                rested = EmberEvery;
                Burst(hit, EmberRadius, EmberDamage * Trick(1), 1, 0.05);
            }
            if (Trick(0) == 0 || Scrap < PrismHeat) return;
            Body first = null;
            for (int i = 0; i < Trick(0); i++)
            {
                Body next = null;
                double near = PrismReach;
                foreach (Critter c in hunt.Critters)
                    if (c != mark && c != first && !c.Hidden && c.Hp > 0) Closer(c, hit, ref next, ref near);
                if (next == null) break;
                first = next;
                double angle = Geo.AngleTo(hit, next);
                hunt.Emit(new SimEvent { Type = EventType.Trick, X = hit.X, Z = hit.Z, Angle = angle, Radius = Geo.Distance(hit, next), Hero = Id, Index = 0 });
                ((Critter)next).Take(damage * PrismShare, this, angle, 0.05);
            }
            if (first != null) return;
            double extra = damage * PrismAlone * Trick(0);
            if (hit is LizardPart part) hunt.StrikeLizard(this, part.Part, extra, part);
            else if (hit is Critter alone) alone.Take(extra, this, Angle, 0.05);
        }

        /// <summary>Chaleur gardée quand la cible change.</summary>
        private int Kept => Trick(2) >= Tinkers.Top ? Scrap : Trick(2) == 1 ? Scrap / 2 : 0;

        /// <summary>Une bille de Carom vient de toucher : elle éclate, ou repart pour un tour.</summary>
        internal void MarbleStruck(Marble m, Body target)
        {
            if (Id != HeroId.Carom || Tricks == 0 || m.Lucky != null) return;
            if (Trick(1) > 0) Burst(m, FireworkRadius + 0.5 * (Trick(1) - 1), FireworkDamage * Trick(1), 1, 1);
            if (m.Returns >= Trick(2)) return;
            m.Returns++;
            m.Damage *= ReturnShare;
            m.Done = false;
            m.Seek = target;
            m.Blind = ReturnBlind;
            m.Life = m.T + ReturnTime;
            double away = Geo.AngleTo(target, m) + (m.Returns % 2 == 0 ? 0.9 : -0.9), speed = Math.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz);
            m.Vx = Math.Cos(away) * speed;
            m.Vz = Math.Sin(away) * speed;
            hunt.Emit(new SimEvent { Type = EventType.Trick, X = m.X, Z = m.Z, Radius = 0.8, Angle = away, Hero = Id, Index = 2 });
        }

        /// <summary>Bille jumelle née d'un rebond, ou nul.</summary>
        internal Marble Twin(Marble m)
        {
            if (Id != HeroId.Carom || m.Lucky != null || m.Bounces > Trick(0) || m.Bounces > m.MaxBounces) return null;
            double angle = Math.Atan2(m.Vz, m.Vx), speed = Math.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz);
            var twin = new Marble
            {
                R = m.R, Damage = m.Damage, Growth = m.Growth, MaxBounces = m.MaxBounces, Bounces = m.Bounces, Life = m.Life, T = m.T, Owner = this,
                Vx = Math.Cos(angle + TwinSpread) * speed, Vz = Math.Sin(angle + TwinSpread) * speed,
            };
            twin.MoveTo(m);
            twin.Blind = ReturnBlind;
            twin.Seek = Nearest(m, TwinReach);
            hunt.Emit(new SimEvent { Type = EventType.Trick, X = m.X, Z = m.Z, Radius = 0.8, Angle = angle, Hero = Id, Index = 0 });
            return twin;
        }
    }
}
