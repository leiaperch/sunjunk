using System;

namespace Coop.Sim
{
    public enum CritterKind { Small, Runner, Big, Thief, Spitter, Popper, Shield, Lantern, Hopper, Wagon, Crab, Ostrich, Cat, Caterpillar, Octopus, Mole, Head, Nest }

    /// <summary>Bête du désert, de la petite qui fonce au grand monstre.</summary>
    public class Critter : Body
    {
        public const double BiteWindup = 0.45;
        private const double Rest = 1, BaseRadius = 0.55, SpitRange = 9, SpitRest = 3.2, FuseTime = 1.1, FuseRadius = 2.7, FuseDamage = 26;
        private const double ShieldTurn = 2.2, ShieldFront = -0.35, ShieldShare = 0.25;
        private const double LanternFear = 5, LanternReach = 4.5, LanternHeal = 0.07;
        private const double HopRange = 6, HopRadius = 1.5, HopTime = 0.75, HopRest = 1.6, HopPush = 3;

        private readonly struct Traits
        {
            public readonly double Hp, Speed, Damage, R, Weight;

            public Traits(double hp, double speed, double damage, double r, double weight)
            {
                Hp = hp;
                Speed = speed;
                Damage = damage;
                R = r;
                Weight = weight;
            }
        }

        /// <summary>Réglages dans l'ordre de <see cref="CritterKind"/>.</summary>
        private static readonly Traits[] Kinds =
        {
            new Traits(190, 3.6, 9, BaseRadius, 1), new Traits(110, 5.3, 7, 0.42, 0.8), new Traits(760, 2.5, 24, 1.1, 4),
            new Traits(150, 4.3, 5, 0.5, 1), new Traits(210, 2.8, 0, 0.6, 1.2), new Traits(120, 4.2, 0, 0.55, 1),
            new Traits(260, 2.9, 12, 0.65, 2), new Traits(170, 3.4, 0, 0.55, 0.8), new Traits(150, 3, 14, 0.5, 0.9), new Traits(Config.Boss.WagonHp, 0, 0, 1.05, 200),
            new Traits(Config.Boss.CrabHp, 2.6, 0, 2, 200), new Traits(Config.Boss.OstrichHp, 11, 0, 1.9, 200), 
            new Traits(Config.Boss.CatHp, 6.5, 0, 2, 200), new Traits(Config.Boss.CaterpillarHp, 5, 0, 1.4, 200),
            new Traits(Config.Boss.OctopusHp, 0, 0, 2, 200), new Traits(Config.Boss.MoleHp, 9, 0, 1.5, 200), new Traits(1e9, 0, 0, 0.8, 200),
            new Traits(Config.Boss.NestHp, 0, 0, 1.3, 200),
        };

        public readonly CritterKind Kind;
        public readonly double MaxHp;
        public double Hp;
        public double Angle = Math.PI;
        /// <summary>Temps restant avant la morsure, nul hors attaque.</summary>
        public double Bite;
        public bool Walking;
        /// <summary>Temps restant sans pouvoir bouger, après la grêle.</summary>
        public double Numb;
        /// <summary>Vrai si la bête s'en prend au tacot ou à la borne avant les champions.</summary>
        public bool Greedy;

        protected readonly Hunt hunt;
        private readonly Traits traits;
        private readonly double damage;
        private double rest = 1.5;
        private bool pierced;
        private Vec leapFrom, leapTo;

        public Critter(Hunt hunt, Vec at, CritterKind kind = CritterKind.Small)
        {
            this.hunt = hunt;
            Kind = kind;
            traits = Kinds[(int)kind];
            Hp = MaxHp = Math.Round(traits.Hp * hunt.Rules.Power * (Grand ? hunt.Rules.Share : 1));
            damage = traits.Damage * (hunt.Foe ? 1 : Hunt.SwarmBite) * hunt.Rules.Grit;
            R = traits.R;
            MoveTo(at);
        }

        public bool Grand => Kind >= CritterKind.Crab && Kind <= CritterKind.Mole;
        /// <summary>Vrai sous le sable : ni visée, ni touchée, ni obstacle.</summary>
        public virtual bool Hidden => false;
        /// <summary>Vrai pour un grand monstre ou un morceau de grand monstre.</summary>
        public bool Massive => Kind >= CritterKind.Wagon;
        /// <summary>Vrai si les coups portent davantage en ce moment.</summary>
        public virtual bool Weak => false;
        public double Life => Geo.Clamp(Hp / MaxHp, 0, 1);
        protected double Speed => traits.Speed * (hunt.InWater(this) ? Config.WaterStride : 1) * (Massive ? 1 : hunt.Rules.Haste * (hunt.GlueOn(this) > 0 ? Config.GlueStride : 1));

        /// <summary>Part des dégâts reçus.</summary>
        protected virtual double Softness => 1;

        public virtual void Step(double dt)
        {
            Walking = false;
            rest -= dt;
            if (Kind == CritterKind.Thief && hunt.Quest != null && hunt.Quest.Steal(this, dt)) return;
            Hero target = hunt.NearestStanding(this);
            Body prey = Greedy && hunt.Quest != null ? hunt.Quest.Prey : null;
            if (prey == null) prey = target;
            if (Kind == CritterKind.Lantern)
            {
                Glow(target, dt);
                return;
            }
            if (prey == null) return;
            if (Kind == CritterKind.Hopper)
            {
                Hop(prey, dt);
                return;
            }
            double aim = Geo.AngleTo(this, prey);
            Angle = Kind == CritterKind.Shield ? Geo.TurnToward(Angle, aim, ShieldTurn * dt) : aim;
            if (Kind == CritterKind.Spitter) Lob(prey, dt);
            else if (Kind == CritterKind.Popper) Rush(prey, dt);
            else Chase(prey, dt);
            Settle();
        }

        private void Chase(Body prey, double dt)
        {
            double extra = R - BaseRadius + (prey is Hero ? 0 : prey.R - BaseRadius);
            if (Bite > 0)
            {
                Bite -= dt;
                if (Bite > 0 || Geo.Distance(this, prey) >= 1.9 + extra) return;
                if (prey is Hero hero) hunt.Hurt(hero, damage);
                else hunt.Quest.Gnaw(damage);
                return;
            }
            if (Geo.Distance(this, prey) > 1.4 + extra) Walk(Angle, dt);
            else if (rest <= 0)
            {
                Bite = BiteWindup;
                rest = BiteWindup + Rest;
            }
        }

        /// <summary>Cracheur : garde ses distances et arrose sa cible.</summary>
        private void Lob(Body prey, double dt)
        {
            double gap = Geo.Distance(this, prey);
            if (gap > SpitRange) Walk(Angle, dt);
            else if (gap < SpitRange * 0.5) Walk(Angle + Math.PI, dt, 0.8);
            if (rest > 0 || gap > SpitRange + 1) return;
            rest = SpitRest;
            hunt.Lob(this, prey);
        }

        /// <summary>Pétard : court, puis gonfle sur place. Il saute avec son coup annoncé, sauf s'il tombe avant.</summary>
        private void Rush(Body prey, double dt)
        {
            if (Bite > 0)
            {
                Bite -= dt;
                return;
            }
            if (Geo.Distance(this, prey) > 2.2 + prey.R)
            {
                Walk(Angle, dt);
                return;
            }
            Bite = FuseTime;
            hunt.Blows.Add(new Blow { X = X, Z = Z, R = FuseRadius, Windup = FuseTime, Damage = FuseDamage * hunt.Rules.Grit, Push = 5, Wild = true, Owner = this });
        }

        /// <summary>Lampion : il fuit les champions, rejoint les blessés et soigne les petites bêtes proches.</summary>
        private void Glow(Hero threat, double dt)
        {
            Critter hurt = null;
            double near = double.MaxValue;
            bool healing = false;
            foreach (Critter c in hunt.Critters)
            {
                if (c == this || c.Massive || c.Kind == CritterKind.Lantern || c.Hp <= 0 || c.Hp >= c.MaxHp) continue;
                double d = Geo.Distance(this, c);
                if (d < LanternReach)
                {
                    c.Hp = Math.Min(c.MaxHp, c.Hp + c.MaxHp * LanternHeal * dt);
                    healing = true;
                }
                if (d >= near) continue;
                near = d;
                hurt = c;
            }
            Bite = healing ? 1 : 0;
            if (threat != null && Geo.Distance(this, threat) < LanternFear) Walk(Geo.AngleTo(threat, this), dt);
            else if (hurt != null && near > R + hurt.R + 0.5) Walk(Geo.AngleTo(this, hurt), dt);
            Settle();
        }

        /// <summary>Ressort : un bond annoncé sur la place de sa cible, puis un repos.</summary>
        private void Hop(Body prey, double dt)
        {
            if (Bite > 0)
            {
                Bite = Math.Max(0, Bite - dt);
                double k = 1 - Bite / HopTime;
                MoveTo(new Vec(leapFrom.X + (leapTo.X - leapFrom.X) * k, leapFrom.Z + (leapTo.Z - leapFrom.Z) * k));
                if (Bite > 0) return;
                rest = HopRest;
                Settle();
                return;
            }
            Angle = Geo.AngleTo(this, prey);
            double gap = Geo.Distance(this, prey);
            if (rest <= 0 && gap < HopRange)
            {
                leapFrom = this;
                Vec landing = prey;
                Geo.Confine(ref landing, R, hunt.Arena);
                leapTo = landing;
                Bite = HopTime;
                hunt.Blows.Add(new Blow { X = landing.X, Z = landing.Z, R = HopRadius, Windup = HopTime, Damage = damage, Push = HopPush, Owner = this });
                return;
            }
            if (gap > R + prey.R + 0.6) Walk(Angle, dt);
            Settle();
        }

        internal void Walk(double angle, double dt, double factor = 1)
        {
            Angle = angle;
            MoveTo(Position.Along(angle, Speed * factor * dt));
            Walking = true;
        }

        internal void Settle()
        {
            Vec p = this;
            foreach (Solid solid in hunt.Solids) Geo.PushOut(ref p, R, solid);
            foreach (Critter other in hunt.Critters)
                if (other != this && other.Kind != CritterKind.Head && !other.Hidden && (!Grand || other.Grand)) Geo.PushOut(ref p, R, other);
            Geo.Confine(ref p, R, hunt.Arena);
            MoveTo(p);
        }

        /// <param name="hero">Auteur du coup, nul pour une fleur ou un bidon.</param>
        public virtual void Take(double damage, Hero hero, double angle, double push = 0.8)
        {
            if (Hp <= 0 || Hidden) return;
            bool weak = Weak, guarded = false;
            if (Kind == CritterKind.Shield)
            {
                bool front = Math.Cos(angle - Angle) < ShieldFront;
                weak = !front;
                guarded = front && hero != null && !pierced;
            }
            if (weak && hero != null && hero.Spec.Role == Role.Tireur) damage *= Config.ShooterWeak;
            double amount = Hunt.Round(damage * (1 + hunt.GlueOn(this)) * Softness * (guarded ? ShieldShare : 1));
            Hp -= amount;
            if (Interruptible) Bite = 0;
            MoveTo(Position.Along(angle, push / traits.Weight));
            hero?.GainSuper(amount);
            if (hero != null) hero.Dealt += amount;
            Hit(this, amount, weak, hero);
            if (Hp <= 0) hunt.Emit(EventType.Pop, this);
        }

        /// <summary>Faux pour les gestes qu'un coup reçu ne coupe pas.</summary>
        private bool Interruptible => Kind != CritterKind.Big && Kind != CritterKind.Popper && Kind != CritterKind.Lantern &&
            Kind != CritterKind.Hopper && Kind != CritterKind.Octopus && Kind != CritterKind.Mole;

        /// <summary>Coup d'un super : il traverse le bouclier.</summary>
        internal void Pierce(double damage, Hero hero, double angle, double push = 0.8)
        {
            pierced = true;
            Take(damage, hero, angle, push);
            pierced = false;
        }

        protected void Hit(Vec at, double amount, bool weak, Hero hero) =>
            hunt.Emit(new SimEvent { Type = EventType.Hit, X = at.X, Z = at.Z, Amount = amount, Flag = weak, Part = Part.Critter, Hero = hero?.Id ?? HeroId.Roz });
    }
}
