using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    /// <summary>La Chenille : un manège qui a filé avec ses wagons. Un wagon à l'ombre se décroche, et la perte d'un wagon la sonne.</summary>
    public sealed class Caterpillar : Boss
    {
        public const int Cars = 6;
        public const double Spacing = 2.45;
        private const double Lead = 2.7, Mark = 0.25, AimTime = 1.05, ChargeSpeed = 14, CrashTime = 3.6, LostTime = 2.6;
        private const double RingTime = 4.2, RingWide = 6.6, RingTight = 4.4, RingSpeed = 11, SqueezeTime = 1.2;
        private const double BumpRest = 1.3, BumpDamage = 12;
        private readonly List<Wagon> wagons = new List<Wagon>();
        /// <summary>Trace de la tête, un point tous les <see cref="Mark"/> mètres, le plus récent en dernier.</summary>
        private readonly List<Vec> trail = new List<Vec>();
        private readonly double[] bumped = new double[Hunt.MaxHeroes];
        private double pause = 3, sway;
        private Vec centre;
        private int struck;

        public Caterpillar(Hunt hunt, Vec at) : base(hunt, at, CritterKind.Caterpillar)
        {
            Angle = Geo.AngleTo(at, hunt.Map.First.Center);
            int marks = (int)((Lead + Cars * Spacing) / Mark) + 8;
            for (int i = marks; i >= 0; i--)
            {
                Vec p = at.Along(Angle + Math.PI, i * Mark);
                Geo.Confine(ref p, 1, hunt.Arena);
                trail.Add(p);
            }
            for (int i = 0; i < Cars; i++) wagons.Add(new Wagon(hunt, at, i) { Lag = Lead + i * Spacing });
            Follow(0);
        }

        public IReadOnlyList<Wagon> Wagons => wagons;
        private int Left => wagons.Count;
        public override bool Weak => Mood == BossMood.Stun;
        protected override double Softness => (Mood == BossMood.Stun ? 1.6 : 1) * (hunt.Critters.Exists(c => c.Kind == CritterKind.Wagon) ? 0.4 : 1.1);

        public override void Step(double dt)
        {
            T += dt;
            Walking = false;
            wagons.RemoveAll(w => w.Hp <= 0);
            for (int i = 0; i < bumped.Length; i++) bumped[i] -= dt;
            switch (Mood)
            {
                case BossMood.Walk: Cruise(dt); break;
                case BossMood.Aim: if (T >= Span) Rush(); break;
                case BossMood.Run: Charge(dt); break;
                case BossMood.Roll: Encircle(dt); break;
                case BossMood.Strike: Circle(dt, RingTight); if (T >= Span) Rest(1.6); break;
                case BossMood.Stun: if (T >= Span) Rest(1); break;
            }
            Settle();
            Record();
            Follow(dt);
            if (Mood != BossMood.Stun && Mood != BossMood.Run) Bump();
        }

        private void Rest(double wait)
        {
            Enter(BossMood.Walk);
            pause = wait + 1.2 - 0.4 * Rage;
        }

        /// <summary>Serpente vers un champion, de plus en plus vite à mesure qu'elle raccourcit.</summary>
        private void Cruise(double dt)
        {
            Hero target = hunt.NearestStanding(this);
            if (target == null) return;
            sway += dt;
            double goal = Geo.AngleTo(this, target) + Math.Sin(sway * 1.7) * 0.7;
            Walk(Geo.TurnToward(Angle, goal, 1.9 * dt), dt, (1 + 0.07 * (Cars - Left)) * (Shaded ? 0.55 : 1));
            pause -= dt;
            if (pause > 0) return;
            Hero prey = Pick();
            if (Left >= 3 && hunt.Rng.Next() < 0.5) StartRing(prey);
            else AimAt(prey);
        }

        private void AimAt(Vec at)
        {
            Angle = Geo.AngleTo(this, at);
            hunt.Blows.Add(new Blow { X = X, Z = Z, R = R + 0.2, Angle = Angle, Length = Run(), Windup = AimTime, Owner = this });
            Enter(BossMood.Aim, AimTime);
            hunt.Emit(new SimEvent { Type = EventType.Windup, X = X, Z = Z, Attack = AttackKind.Charge, Angle = Angle });
        }

        private void Rush()
        {
            struck = 0;
            Enter(BossMood.Run);
            hunt.Emit(EventType.Dash, this);
        }

        private void Charge(double dt)
        {
            MoveTo(Position.Along(Angle, ChargeSpeed * dt));
            Walking = true;
            Trample(26, ref struck);
            if (Spoiled(CrashTime, R * 0.6, out double stun))
            {
                StunFor(stun);
                return;
            }
            Vec p = this;
            if (Geo.Confine(ref p, R, hunt.Arena) || T > 3) Rest(1.8);
        }

        /// <summary>Fait la ronde autour d'un champion. Il sort par le trou de la queue ou en cassant un wagon.</summary>
        private void StartRing(Vec at)
        {
            centre = at;
            Geo.Confine(ref centre, RingWide + R, hunt.Arena);
            Enter(BossMood.Roll, RingTime);
            hunt.Emit(EventType.Roar, this);
        }

        private void Encircle(double dt)
        {
            Circle(dt, RingWide + (RingTight - RingWide) * T / Span);
            if (T < Span) return;
            Announce(centre, RingTight - 0.6, SqueezeTime, 32, 0);
            Enter(BossMood.Strike, SqueezeTime + 0.3);
        }

        private void Circle(double dt, double radius)
        {
            double around = Geo.AngleTo(centre, this);
            Vec next = centre.Along(around + RingSpeed * 0.25 / radius, radius);
            Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, next), 7 * dt);
            MoveTo(Position.Along(Angle, RingSpeed * dt));
            Walking = true;
        }

        private void Record()
        {
            Vec last = trail[trail.Count - 1];
            double gap = Geo.Distance(last, this), angle = Geo.AngleTo(last, this);
            for (double d = Mark; d <= gap; d += Mark) trail.Add(last.Along(angle, d));
            int keep = (int)((Lead + Cars * Spacing) / Mark) + 8;
            if (trail.Count > keep * 2) trail.RemoveRange(0, trail.Count - keep);
        }

        private void Follow(double dt)
        {
            for (int i = 0; i < wagons.Count; i++)
            {
                Wagon w = wagons[i];
                w.Lag += Geo.Clamp(Lead + i * Spacing - w.Lag, -4 * dt, 4 * dt);
                Vec at = Behind(w.Lag);
                w.Pull(at, Geo.AngleTo(at, Behind(w.Lag - 0.6)));
            }
        }

        private Vec Behind(double distance)
        {
            double f = Math.Max(0, distance - Geo.Distance(trail[trail.Count - 1], this)) / Mark;
            int i = Math.Max(1, trail.Count - 1 - (int)f);
            Vec a = trail[i], b = trail[i - 1];
            double k = f - (int)f;
            return new Vec(a.X + (b.X - a.X) * k, a.Z + (b.Z - a.Z) * k);
        }

        /// <summary>Un champion frôlé par le convoi prend un coup, puis un court répit.</summary>
        private void Bump()
        {
            foreach (Hero h in hunt.Heroes)
            {
                if (!h.Up || bumped[h.Index] > 0 || !Touches(h)) continue;
                bumped[h.Index] = BumpRest;
                hunt.Hurt(h, BumpDamage * hunt.Rules.Grit);
            }
        }

        private bool Touches(Hero h)
        {
            if (Geo.Distance(this, h) < R + h.R + 0.15) return true;
            foreach (Wagon w in wagons)
                if (Geo.Distance(w, h) < w.R + h.R + 0.1) return true;
            return false;
        }

        /// <summary>Coup porté sur un wagon : il compte pour tout le convoi.</summary>
        internal void Share(double amount)
        {
            Hp -= amount;
            if (Hp <= 0) Scatter();
        }

        internal void Lost()
        {
            if (Hp > 0) StunFor(LostTime);
        }

        public override void Take(double damage, Hero hero, double angle, double push = 0.8)
        {
            base.Take(damage, hero, angle, 0);
            if (Hp <= 0) Scatter();
        }

        private void Scatter()
        {
            foreach (Wagon w in wagons) w.Hp = 0;
        }
    }

    /// <summary>Wagon de la Chenille, tiré le long de la trace de la tête.</summary>
    public sealed class Wagon : Critter
    {
        /// <summary>Rang dans le convoi au départ, qui fixe sa couleur.</summary>
        public readonly int Rank;
        internal double Lag;

        public Wagon(Hunt hunt, Vec at, int rank) : base(hunt, at, CritterKind.Wagon) => Rank = rank;

        private Boss Head => hunt.Quest?.Boss;
        public override bool Weak => Head != null && Head.Mood == BossMood.Stun || hunt.ShadeAt(this) != null;
        protected override double Softness => Weak ? 1.7 : 0.6;

        public override void Step(double dt)
        {
        }

        internal void Pull(Vec at, double angle)
        {
            MoveTo(at);
            Angle = angle;
            Walking = Head != null && Head.Walking;
        }

        public override void Take(double damage, Hero hero, double angle, double push = 0.8)
        {
            if (Hp <= 0) return;
            double before = Hp;
            base.Take(damage, hero, angle, 0);
            if (!(Head is Caterpillar head)) return;
            head.Share(before - Math.Max(0, Hp));
            if (Hp <= 0) head.Lost();
        }
    }
}
