using System;

namespace Coop.Sim
{
    /// <summary>Matelas, le chat géant : il ronfle au soleil, boude à l'ombre et bondit. L'eau, un bidon ou la portière gâchent son atterrissage.</summary>
    public sealed class Cat : Boss
    {
        public const double Flight = 0.55;
        private const double CrouchTime = 0.95, LandRadius = 3.1, SulkTime = 6.5, SplashTime = 4.4, NapTime = 7.5, SwatTime = 0.85, Reach = 5.2, HealShare = 0.004, HealRoom = 0.05;
        private int leaps, nest;
        private double paw = 1.5, hair = 3;
        private double lowest;
        private Vec from, goal;

        public Cat(Hunt hunt, Vec at) : base(hunt, at, CritterKind.Cat)
        {
            lowest = MaxHp;
            Enter(BossMood.Planted, NapTime);
        }

        /// <summary>Vrai s'il ronronne au soleil et reprend des forces.</summary>
        public bool Purring => Mood == BossMood.Planted && !Shaded;
        public override bool Weak => Mood == BossMood.Asleep || Mood == BossMood.Stun;
        protected override double Softness => Weak ? 1.6 : Mood == BossMood.Run ? 0.4 : 0.7;

        public override void Step(double dt)
        {
            T += dt;
            Walking = false;
            Bite -= dt;
            lowest = Math.Min(lowest, Hp);
            switch (Mood)
            {
                case BossMood.Planted: Bask(dt); break;
                case BossMood.Walk: Stroll(dt); break;
                case BossMood.Asleep: if (T >= Span) Chase(); break;
                case BossMood.Stun: if (T >= Span) Rest(); break;
                case BossMood.Aim: if (T >= Span) Leap(); break;
                case BossMood.Run: Fly(); return;
            }
            Settle();
        }

        private void Bask(double dt)
        {
            if (Shaded)
            {
                hunt.Hush(this);
                Enter(BossMood.Asleep, SulkTime);
                hunt.Emit(EventType.Stun, this);
                return;
            }
            Hp = Math.Max(Hp, Math.Min(Hp + MaxHp * HealShare * dt, lowest + MaxHp * HealRoom));
            Hero near = hunt.NearestStanding(this);
            if (near == null) return;
            Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, near), 1.6 * dt);
            paw -= dt;
            hair -= dt;
            double gap = Geo.Distance(this, near);
            if (paw <= 0 && gap < Reach + near.R)
            {
                paw = 2.4 - 0.35 * Rage;
                Bite = SwatTime;
                Announce(near, 2, SwatTime, 22, 6);
                if (Rage > 0) Announce(Position.Along(Angle + (hunt.Rng.Next() < 0.5 ? 0.9 : -0.9), R + 1.6), 2, 1.25, 22, 6);
            }
            if (hair <= 0)
            {
                hair = 4.5 - 0.7 * Rage;
                Hero far = Pick();
                if (Geo.Distance(this, far) > Reach) hunt.Lob(this, far);
            }
            if (T >= Span) Chase();
        }

        /// <summary>Retour au soleil, sur une des places dégagées de l'arène.</summary>
        private void Stroll(double dt)
        {
            Vec bed = hunt.Map.Nests[nest];
            Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, bed), 5 * dt);
            Walk(Geo.AngleTo(this, bed), dt);
            if (Geo.Distance(this, bed) < 0.6 || T > 5) Enter(BossMood.Planted, NapTime - Rage);
        }

        private void Rest()
        {
            nest = (nest + 1 + (int)(hunt.Rng.Next() * (hunt.Map.Nests.Length - 1))) % hunt.Map.Nests.Length;
            Enter(BossMood.Walk);
        }

        private void Chase()
        {
            leaps = 2 + Rage;
            hunt.Emit(EventType.Roar, this);
            Crouch(CrouchTime);
        }

        private void Crouch(double span)
        {
            Hero target = Pick();
            if (target == null)
            {
                Rest();
                return;
            }
            Vec landing = target;
            Geo.Confine(ref landing, R, hunt.Arena);
            goal = landing;
            Angle = Geo.AngleTo(this, goal);
            Announce(goal, LandRadius, span + Flight, 30, 7);
            Enter(BossMood.Aim, span);
        }

        private void Leap()
        {
            from = this;
            Enter(BossMood.Run, Flight);
            hunt.Emit(EventType.Dash, this);
        }

        private void Fly()
        {
            double k = Math.Min(1, T / Flight);
            MoveTo(new Vec(from.X + (goal.X - from.X) * k, from.Z + (goal.Z - from.Z) * k));
            if (k < 1) return;
            leaps--;
            if (Spoiled(SplashTime, 0, out double stun)) StunFor(stun);
            else if (leaps > 0) Crouch(CrouchTime * 0.75);
            else Rest();
            Settle();
        }
    }
}
