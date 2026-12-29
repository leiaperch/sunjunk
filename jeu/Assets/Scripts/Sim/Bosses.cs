using System;

namespace Coop.Sim
{
    public enum BossMood { Walk, Strike, Aim, Roll, Stun, Planted, Asleep, Run, Dead }

    /// <summary>Grand monstre : une humeur, des coups annoncés, et l'ombre qui l'affaiblit.</summary>
    public abstract class Boss : Critter
    {
        public BossMood Mood;
        /// <summary>Temps passé dans l'humeur en cours, et sa durée quand elle est fixée.</summary>
        public double T, Span;

        protected Boss(Hunt hunt, Vec at, CritterKind kind) : base(hunt, at, kind)
        {
        }

        public bool Shaded => hunt.ShadeAt(this) != null;
        /// <summary>Colère, de 0 à 2, selon la vie restante.</summary>
        public int Rage => Life > 0.66 ? 0 : Life > 0.33 ? 1 : 2;

        protected void Enter(BossMood mood, double span = 0)
        {
            Mood = mood;
            T = 0;
            Span = span;
        }

        public void StunFor(double span)
        {
            hunt.Hush(this);
            Enter(BossMood.Stun, span);
            hunt.Log.Stuns++;
            hunt.Emit(EventType.Stun, this);
        }

        protected Blow Announce(Vec at, double radius, double windup, double damage, double push = 4)
        {
            var blow = new Blow { X = at.X, Z = at.Z, R = radius, Windup = windup, Damage = damage * hunt.Rules.Grit, Push = push, Owner = this };
            hunt.Blows.Add(blow);
            return blow;
        }

        /// <summary>Champion debout tiré au sort.</summary>
        protected Hero Pick()
        {
            Hero best = null;
            int start = (int)(hunt.Rng.Next() * hunt.Heroes.Count);
            for (int i = 0; i < hunt.Heroes.Count && best == null; i++)
            {
                Hero h = hunt.Heroes[(start + i) % hunt.Heroes.Count];
                if (h.Up) best = h;
            }
            return best;
        }

        /// <summary>Longueur du trajet jusqu'au bord de la place.</summary>
        protected double Run()
        {
            double d = 0;
            Vec p = this;
            while (d < 40 && !Geo.Confine(ref p, R, hunt.Arena))
            {
                d += 1;
                p = Position.Along(Angle, d);
            }
            return d;
        }

        /// <summary>Vrai si la portière, une mare, un bidon ou un rocher casse son élan.</summary>
        /// <param name="ahead">Distance entre son centre et le point qui heurte l'obstacle.</param>
        protected bool Spoiled(double time, double ahead, out double stun)
        {
            stun = time;
            Vec nose = Position.Along(Angle, ahead);
            if (hunt.DoorBlocks(nose, R * 0.8))
            {
                stun = hunt.Doors[0].Owner.Spec.Super.DoorStun;
                hunt.BreakDoor();
                return true;
            }
            if (hunt.InWater(this))
            {
                hunt.Log.Bogs++;
                hunt.Emit(EventType.Bog, this);
                return true;
            }
            foreach (Barrel b in hunt.Barrels)
            {
                if (b.Gone || Geo.Distance(nose, b) > R + b.R) continue;
                hunt.HitBarrel(b);
                b.T = -1;
                return true;
            }
            foreach (Solid rock in hunt.Rocks)
                if (Geo.Distance(nose, rock) < R * 0.8 + rock.R) return true;
            return false;
        }

        /// <summary>Blesse une fois chaque champion que le corps bouscule pendant un élan.</summary>
        protected void Trample(double damage, ref int struck)
        {
            foreach (Hero h in hunt.Heroes)
            {
                if (!h.Up || (struck & 1 << h.Index) != 0 || Geo.Distance(this, h) > R + h.R + 0.2) continue;
                struck |= 1 << h.Index;
                hunt.Hurt(h, damage * hunt.Rules.Grit, Geo.AngleTo(this, h) - Math.PI / 2);
            }
        }
    }

    /// <summary>Crabe-tram : il rentre dans son wagon et ricoche. Un rocher, une mare, un bidon ou la portière l'arrête net.</summary>
    public sealed class Crab : Boss
    {
        private const double RollSpeed = 15, AimTime = 1.15, NextAim = 0.55, StunTime = 4.2, SlamReach = 3.4;
        private int bounces, struck;
        private double pause = 2;

        public Crab(Hunt hunt, Vec at) : base(hunt, at, CritterKind.Crab)
        {
        }

        public bool Shut => Mood == BossMood.Aim || Mood == BossMood.Roll;
        public override bool Weak => Mood == BossMood.Stun || !Shut && Shaded;
        protected override double Softness => Mood == BossMood.Stun ? 1.7 : Shut ? 0.2 : Shaded ? 1.4 : 0.75;

        public override void Step(double dt)
        {
            T += dt;
            Walking = false;
            switch (Mood)
            {
                case BossMood.Walk: Stroll(dt); break;
                case BossMood.Strike: if (T >= Span) Rest(1.3); break;
                case BossMood.Aim: if (T >= Span) StartRoll(); break;
                case BossMood.Roll: Roll(dt); return;
                case BossMood.Stun: if (T >= Span) Rest(0.8); break;
            }
            Settle();
        }

        private void Rest(double wait)
        {
            Enter(BossMood.Walk);
            pause = wait * (1 - 0.2 * Rage);
        }

        private void Stroll(double dt)
        {
            Hero target = hunt.NearestStanding(this);
            if (target == null) return;
            double gap = Geo.Distance(this, target), goal = Geo.AngleTo(this, target);
            Angle = Geo.TurnToward(Angle, goal, 2.6 * dt);
            if (gap > R + 2) Walk(Angle, dt, Shaded ? 0.5 : 1);
            pause -= dt;
            if (pause > 0) return;
            if (gap > 7 && !Shaded || !Shaded && hunt.Rng.Next() < 0.3) AimAt(target, AimTime, 2 + Rage);
            else if (Crowd(5.5) > 1 && hunt.Rng.Next() < 0.5) Ring();
            else Slam();
        }

        private int Crowd(double radius)
        {
            int n = 0;
            foreach (Hero h in hunt.Heroes)
                if (h.Up && Geo.Distance(this, h) < radius) n++;
            return n;
        }

        private void Slam()
        {
            for (int i = 0; i <= Math.Min(1, Rage); i++)
                Announce(Position.Along(Angle + (Rage == 0 ? 0 : i == 0 ? 0.6 : -0.6), SlamReach), 2.7, 0.95 + 0.35 * i, 26);
            Enter(BossMood.Strike, 1.5 + 0.35 * Math.Min(1, Rage));
        }

        /// <summary>Coup de sonnette : tout le tour du wagon tremble.</summary>
        private void Ring()
        {
            Announce(this, 5.6, 1.35, 20, 9);
            Enter(BossMood.Strike, 1.9);
        }

        private void AimAt(Vec at, double span, int hops)
        {
            bounces = hops;
            Angle = Geo.AngleTo(this, at);
            hunt.Blows.Add(new Blow { X = X, Z = Z, R = R, Angle = Angle, Length = Run(), Windup = span, Owner = this });
            Enter(BossMood.Aim, span);
            hunt.Emit(new SimEvent { Type = EventType.Windup, X = X, Z = Z, Attack = AttackKind.Charge, Angle = Angle });
        }

        private void StartRoll()
        {
            struck = 0;
            Enter(BossMood.Roll);
            hunt.Emit(EventType.Dash, this);
        }

        private void Roll(double dt)
        {
            MoveTo(Position.Along(Angle, RollSpeed * dt));
            Trample(28, ref struck);
            if (Spoiled(StunTime, R * 0.6, out double stun))
            {
                StunFor(stun);
                return;
            }
            Vec p = this;
            if (!Geo.Confine(ref p, R, hunt.Arena) && T < 3) return;
            MoveTo(p);
            Hero target = hunt.NearestStanding(this);
            if (bounces <= 0 || target == null) Rest(1.6);
            else AimAt(target, NextAim, bounces - 1);
        }
    }

    /// <summary>L'Autruche : corps planté au soleil, tête qui voyage sous le sable et ressort sous les pieds.</summary>
    public sealed class Ostrich : Boss
    {
        private const double HeadOut = 2.1, StuckTime = 4.5, NapTime = 6, RunDamage = 22;
        private readonly OstrichHead head;
        private int pops, struck, nest;
        private double gap = 1.6;

        public Ostrich(Hunt hunt, Vec at) : base(hunt, at, CritterKind.Ostrich)
        {
            head = new OstrichHead(hunt, this);
            Plant();
        }

        public OstrichHead Head => head;
        /// <summary>Vrai si la tête est coincée hors du sable.</summary>
        public bool Stuck => Mood == BossMood.Stun;
        public override bool Weak => Mood == BossMood.Asleep || Stuck;
        protected override double Softness => Weak ? 1.5 : Mood == BossMood.Run ? 0.6 : 0.45;

        private void Plant()
        {
            Enter(BossMood.Planted);
            pops = 3 + Rage;
            gap = 1.2;
        }

        public override void Step(double dt)
        {
            T += dt;
            Walking = false;
            switch (Mood)
            {
                case BossMood.Planted: Burrow(dt); break;
                case BossMood.Asleep: if (T >= Span || !Shaded) Wake(); break;
                case BossMood.Stun: if (T >= Span) Flee(); break;
                case BossMood.Aim: if (T >= Span) StartRun(); break;
                case BossMood.Run: Sprint(dt); return;
            }
            Settle();
        }

        /// <summary>À l'ombre, elle croit qu'il fait nuit et s'endort.</summary>
        private void Burrow(double dt)
        {
            if (head.Out) return;
            if (Shaded)
            {
                hunt.Hush(this);
                Enter(BossMood.Asleep, NapTime);
                hunt.Emit(EventType.Stun, this);
                return;
            }
            gap -= dt;
            if (gap > 0) return;
            Hero target = Pick();
            if (target == null) return;
            Announce(target, 2.3, 1 - 0.1 * Rage, 28).Pops = head;
            pops--;
            gap = 99;
        }

        /// <summary>La tête vient de sortir : elle reste coincée après la dernière sortie d'une série.</summary>
        internal void Popped()
        {
            if (pops <= 0)
            {
                head.Stay(StuckTime);
                StunFor(StuckTime);
                return;
            }
            head.Stay(HeadOut);
            gap = 0.7 - 0.15 * Rage;
        }

        private void Wake()
        {
            hunt.Emit(EventType.Roar, this);
            Flee();
        }

        private void Flee()
        {
            head.Leave();
            Vec[] nests = hunt.Map.Nests;
            nest = (nest + 1 + (int)(hunt.Rng.Next() * (nests.Length - 1))) % nests.Length;
            if (Geo.Distance(this, nests[nest]) < 3) nest = (nest + 1) % nests.Length;
            Angle = Geo.AngleTo(this, nests[nest]);
            hunt.Blows.Add(new Blow { X = X, Z = Z, R = R, Angle = Angle, Length = Geo.Distance(this, nests[nest]), Windup = 0.9, Owner = this });
            Enter(BossMood.Aim, 0.9);
        }

        private void StartRun()
        {
            struck = 0;
            Enter(BossMood.Run);
            hunt.Emit(EventType.Dash, this);
        }

        private void Sprint(double dt)
        {
            Vec goal = hunt.Map.Nests[nest];
            double d = Geo.Distance(this, goal);
            Angle = Geo.AngleTo(this, goal);
            MoveTo(Position.Along(Angle, Math.Min(d, Speed * dt)));
            Walking = true;
            Trample(RunDamage, ref struck);
            if (d < 0.4) Plant();
        }

        public override void Take(double damage, Hero hero, double angle, double push = 0.8)
        {
            base.Take(damage, hero, angle, 0);
            if (Hp <= 0) head.Leave();
        }

        /// <summary>Coup porté sur la tête : il compte pour tout le corps.</summary>
        internal void TakeOnHead(double damage, Hero hero)
        {
            if (Hp <= 0) return;
            double amount = Hunt.Round(damage * (Stuck ? 1.9 : 1.45) * (hero != null && hero.Spec.Role == Role.Tireur ? Config.ShooterWeak : 1));
            Hp -= amount;
            hero?.GainSuper(amount);
            if (hero != null) hero.Dealt += amount;
            Hit(head, amount, true, hero);
            if (Hp > 0) return;
            hunt.Emit(EventType.Pop, this);
            head.Leave();
        }
    }

    /// <summary>Tête de l'Autruche, cible à part tant qu'elle dépasse du sable.</summary>
    public sealed class OstrichHead : Critter
    {
        private readonly Ostrich body;
        private const double PeckRange = 3.2, PeckRest = 1.6;
        private double left, peck;

        public OstrichHead(Hunt hunt, Ostrich body) : base(hunt, body, CritterKind.Head) => this.body = body;

        public bool Out => left > 0;
        public override bool Weak => true;

        internal void Rise(Vec at)
        {
            MoveTo(at);
            Hp = MaxHp;
            left = 0.01;
            peck = 0.45;
            hunt.Spawn(this);
            body.Popped();
        }

        internal void Stay(double span) => left = span;

        internal void Leave() => Hp = left = 0;

        public override void Step(double dt)
        {
            Hero near = hunt.NearestStanding(this);
            if (near != null) Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, near), 4 * dt);
            left -= dt;
            if (left <= 0)
            {
                Leave();
                return;
            }
            peck -= dt;
            if (body.Stuck || near == null || peck > 0 || Geo.Distance(this, near) > PeckRange) return;
            peck = PeckRest;
            hunt.Blows.Add(new Blow { X = X, Z = Z, R = 1.1, Angle = Angle = Geo.AngleTo(this, near), Length = PeckRange, Windup = 0.75, Damage = 20 * hunt.Rules.Grit, Push = 4, Owner = this });
        }

        public override void Take(double damage, Hero hero, double angle, double push = 0.8) => body.TakeOnHead(damage, hero);
    }
}
