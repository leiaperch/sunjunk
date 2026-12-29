using System;

namespace Coop.Sim
{
    /// <summary>La Pieuvre : un manège à six bras posé sur un nid. L'ombre cale son moteur solaire.</summary>
    public sealed class Octopus : Boss
    {
        public const int Arms = 6;
        public const double ArmReach = 7.5, DiveTime = 0.9;
        private const int Beams = 3;
        private const double Beat = 1.6, BeatRage = 0.25, TurnRate = 1.2, InkTime = 0.9, SlapReach = 5, SlapRadius = 2.4, SlapWindup = 0.9, SlapDamage = 24, SlapTime = 1.2;
        private const double AimTime = 1.1, RideTime = 2.8, RideRage = 0.5, Spin = 2.1, SpinRage = 0.35, BeamHalf = 0.8, BeamDamage = 18, BeamRest = 0.9;
        private const double NapTime = 6, PopRadius = 3.2, PopWindup = 1, PopDamage = 28, BogTime = 4.4;
        private const int AttacksPerRide = 2, RidesPerDive = 2;
        private readonly double[] swept = new double[Hunt.MaxHeroes];
        private double wait = Beat, spin = 1;
        private int attacks, rides, nest;

        public Octopus(Hunt hunt, Vec at) : base(hunt, at, CritterKind.Octopus) => Enter(BossMood.Planted);

        /// <summary>Vrai pendant l'annonce et la ronde du manège.</summary>
        public bool Riding => Mood == BossMood.Aim || Mood == BossMood.Roll;
        public override bool Hidden => Mood == BossMood.Walk;
        public override bool Weak => Mood == BossMood.Asleep || Mood == BossMood.Stun;
        protected override double Softness => Weak ? 1.6 : Mood == BossMood.Run ? 0.3 : 0.75;

        public override void Step(double dt)
        {
            T += dt;
            wait -= dt;
            Walking = false;
            Bite = Math.Max(0, Bite - dt);
            for (int i = 0; i < swept.Length; i++) swept[i] -= dt;
            switch (Mood)
            {
                case BossMood.Planted: if (!Stall()) Watch(dt); break;
                case BossMood.Strike: if (T >= Span) Enter(BossMood.Planted); break;
                case BossMood.Aim: if (!Stall() && T >= Span) StartRide(); break;
                case BossMood.Roll: if (!Stall()) Ride(dt); break;
                case BossMood.Asleep:
                case BossMood.Stun: if (T >= Span) Enter(BossMood.Planted); break;
                case BossMood.Run: if (T >= Span) Resurface(); break;
                case BossMood.Walk: if (T >= Span) Emerge(); break;
            }
            if (!Hidden) Settle();
        }

        private bool Stall()
        {
            if (!Shaded) return false;
            hunt.Hush(this);
            Enter(BossMood.Asleep, NapTime);
            hunt.Emit(EventType.Stun, this);
            return true;
        }

        private void Watch(double dt)
        {
            Hero near = hunt.NearestStanding(this);
            if (near == null) return;
            Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, near), TurnRate * dt);
            if (wait > 0) return;
            wait = Beat - BeatRage * Rage;
            bool close = Geo.Distance(this, near) < SlapReach;
            double draw = hunt.Rng.Next();
            if (attacks >= AttacksPerRide || draw > (close ? 0.7 : 0.6)) Carousel();
            else if (close && draw < 0.35) Slap(near);
            else Ink();
        }

        private void Ink()
        {
            attacks++;
            foreach (Hero h in hunt.Heroes)
                if (h.Up) hunt.Lob(this, h);
            Enter(BossMood.Strike, InkTime);
        }

        private void Slap(Hero at)
        {
            attacks++;
            Bite = SlapWindup;
            Announce(at, SlapRadius, SlapWindup, SlapDamage);
            Enter(BossMood.Strike, SlapTime);
        }

        /// <summary>Annonce les trois bras qui vont balayer.</summary>
        private void Carousel()
        {
            attacks = 0;
            for (int i = 0; i < Beams; i++)
            {
                Blow lane = Announce(this, BeamHalf + 0.1, AimTime, 0);
                lane.Angle = Angle + i * Math.PI * 2 / Beams;
                lane.Length = ArmReach;
            }
            Enter(BossMood.Aim, AimTime);
            hunt.Emit(new SimEvent { Type = EventType.Windup, X = X, Z = Z, Attack = AttackKind.Sweep, Angle = Angle });
        }

        private void StartRide()
        {
            spin = hunt.Rng.Next() < 0.5 ? -1 : 1;
            Enter(BossMood.Roll, RideTime + RideRage * Rage);
            hunt.Emit(EventType.Dash, this);
        }

        private void Ride(double dt)
        {
            Angle = Geo.AngleGap(0, Angle + spin * (Spin + SpinRage * Rage) * dt);
            Sweep();
            if (T < Span) return;
            if (++rides >= RidesPerDive) Sink();
            else Enter(BossMood.Planted);
        }

        /// <summary>Un champion pris sous un bras est blessé et emporté dans le sens de la ronde.</summary>
        private void Sweep()
        {
            foreach (Hero h in hunt.Heroes)
            {
                if (!h.Up || h.Safe > 0 || swept[h.Index] > 0) continue;
                double d = Geo.Distance(this, h);
                if (d < R || d > ArmReach) continue;
                double off = Math.IEEERemainder(Geo.AngleGap(Angle, Geo.AngleTo(this, h)), Math.PI * 2 / Beams);
                if (Math.Abs(Math.Sin(off)) * d >= BeamHalf) continue;
                swept[h.Index] = BeamRest;
                double arm = Geo.AngleTo(this, h) - off;
                hunt.Hurt(h, BeamDamage * hunt.Rules.Grit, arm + spin * Math.PI / 2 - Math.PI / 2);
            }
        }

        private void Sink()
        {
            rides = 0;
            hunt.Hush(this);
            Enter(BossMood.Run, DiveTime);
            hunt.Emit(EventType.Under, this);
        }

        /// <summary>Sous le sable, elle gagne le nid suivant, ou les pieds d'un champion quand elle est en colère.</summary>
        private void Resurface()
        {
            Hero under = Rage > 0 && hunt.Rng.Next() < 0.5 ? Pick() : null;
            Vec at = under != null ? under.Position : NextNest();
            Geo.Confine(ref at, R, hunt.Arena);
            MoveTo(at);
            Announce(at, PopRadius, PopWindup, PopDamage);
            Enter(BossMood.Walk, PopWindup);
        }

        private Vec NextNest()
        {
            Vec[] nests = hunt.Map.Nests;
            nest = (nest + 1) % nests.Length;
            if (Geo.Distance(this, nests[nest]) < 3) nest = (nest + 1) % nests.Length;
            return nests[nest];
        }

        private void Emerge()
        {
            Enter(BossMood.Planted);
            wait = Beat;
            hunt.Emit(EventType.Emerge, this);
            if (!hunt.InWater(this)) return;
            hunt.Log.Bogs++;
            hunt.Emit(EventType.Bog, this);
            StunFor(BogTime);
        }
    }

    /// <summary>La Taupe de fête foraine : elle creuse, sort parmi des leurres, puis replonge.</summary>
    public sealed class Mole : Boss
    {
        public const double RiseTime = 0.35;
        private const double BurrowSpeed = 9, BurrowLeast = 1.2, NearFrom = 3, NearTo = 7, AimTime = 0.9, PopRadius = 2.2, PopDamage = 24;
        private const double OutTime = 3, OutRage = 0.4, LobEvery = 1, SlapReach = 3.5, SlapRadius = 2, SlapWindup = 0.7, SlapDamage = 20, SlapRest = 1.4;
        private const double HurtShare = 0.07, DizzyTime = 3.2, NapTime = 5;
        private double lob, paw, life;
        private Vec goal;
        private Hero mark;

        public Mole(Hunt hunt, Vec at) : base(hunt, at, CritterKind.Mole) => Burrow();

        public override bool Hidden => Mood == BossMood.Run || Mood == BossMood.Aim;
        public override bool Weak => Mood == BossMood.Asleep || Mood == BossMood.Stun;
        protected override double Softness => Mood == BossMood.Stun ? 1.7 : Mood == BossMood.Asleep ? 1.5 : 0.9;

        public override void Step(double dt)
        {
            T += dt;
            Walking = false;
            Bite = Math.Max(0, Bite - dt);
            switch (Mood)
            {
                case BossMood.Run: Dig(dt); break;
                case BossMood.Aim: if (T >= Span) Rise(); break;
                case BossMood.Planted: Peek(dt); break;
                case BossMood.Asleep:
                case BossMood.Stun: if (T >= Span) Burrow(); break;
            }
            if (!Hidden) Settle();
        }

        private void Burrow()
        {
            Enter(BossMood.Run);
            mark = Pick();
            Vec at = mark == null ? Position : mark.Position.Along(hunt.Rng.Next() * Math.PI * 2, NearFrom + (NearTo - NearFrom) * hunt.Rng.Next());
            Geo.Confine(ref at, R, hunt.Arena);
            goal = at;
            hunt.Emit(EventType.Under, this);
        }

        private void Dig(double dt)
        {
            Walking = true;
            double d = Geo.Distance(this, goal);
            if (d > 0.1)
            {
                Angle = Geo.AngleTo(this, goal);
                MoveTo(Position.Along(Angle, Math.Min(d, BurrowSpeed * dt)));
            }
            else if (T >= BurrowLeast) Warn();
        }

        /// <summary>Annonce la sortie et les leurres, qui font sortir une bête chacun.</summary>
        private void Warn()
        {
            Enter(BossMood.Aim, AimTime);
            Announce(this, PopRadius, AimTime, PopDamage);
            int at = mark == null ? 0 : mark.Index;
            for (int i = 0; i <= Rage; i++)
            {
                Hero near = Another(at + 1 + i);
                if (near == null) return;
                Vec spot = near.Position.Along(hunt.Rng.Next() * Math.PI * 2, 1 + 1.5 * hunt.Rng.Next());
                Geo.Confine(ref spot, R, hunt.Arena);
                Announce(spot, PopRadius, AimTime, PopDamage).Sprouts = hunt.Rng.Next() < 0.5 ? CritterKind.Small : CritterKind.Popper;
            }
        }

        /// <summary>Premier champion debout à partir de ce rang.</summary>
        private Hero Another(int from)
        {
            for (int i = 0; i < hunt.Heroes.Count; i++)
            {
                Hero h = hunt.Heroes[(from + i) % hunt.Heroes.Count];
                if (h.Up) return h;
            }
            return null;
        }

        private void Rise()
        {
            Enter(BossMood.Planted, OutTime - OutRage * Rage);
            life = Hp;
            lob = paw = 0;
            Hero near = hunt.NearestStanding(this);
            if (near != null) Angle = Geo.AngleTo(this, near);
            hunt.Emit(EventType.Emerge, this);
        }

        private void Peek(double dt)
        {
            if (Shaded)
            {
                hunt.Hush(this);
                Enter(BossMood.Asleep, NapTime);
                hunt.Emit(EventType.Stun, this);
                return;
            }
            if (life - Hp > MaxHp * HurtShare)
            {
                StunFor(DizzyTime);
                return;
            }
            if (T >= Span)
            {
                Burrow();
                return;
            }
            Hero near = hunt.NearestStanding(this);
            if (near == null || T < RiseTime) return;
            Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, near), 5 * dt);
            lob -= dt;
            paw -= dt;
            if (lob <= 0)
            {
                lob = LobEvery;
                hunt.Lob(this, Pick());
            }
            if (paw > 0 || Geo.Distance(this, near) >= SlapReach) return;
            paw = SlapRest;
            Bite = SlapWindup;
            Announce(near, SlapRadius, SlapWindup, SlapDamage);
        }
    }
}
