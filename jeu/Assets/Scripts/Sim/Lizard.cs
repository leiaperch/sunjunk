using System;

namespace Coop.Sim
{
    public enum Part { Horns, Head, Body, Tail, Core, Critter }

    public enum LizardState { Bask, Hunt, SeekSun, Attack, Stun, Dig, Under, Emerge, Dead }

    public enum AttackKind { None, Charge, Sweep, Spit }

    public enum Broke { None, Horn, Tail }

    public sealed class LizardPart : Body
    {
        public Part Part;
    }

    /// <summary>Attaque en cours. Release est faux pendant la préparation.</summary>
    public sealed class LizardAttack
    {
        public AttackKind Kind;
        public bool Released, Again;
        public double T, Windup, Angle, Reach, Half, Left, Radius, Recover;
        public readonly bool[] Struck = new bool[Hunt.TeamSize];
    }

    public struct StrikeResult
    {
        public Part Part;
        public bool Weak, Blocked;
        public Broke Broke;
        public double Amount;
    }

    /// <summary>Le lézard : états, attaques et parties cassables.</summary>
    public sealed class Lizard : Body
    {
        private const double EmptyAt = 0.06, FullAt = 0.9, ShadePatience = 5.5, UndergroundSpeed = 7.5;
        private const int HornSlot = 0, BodySlot = 1, TailSlot = 2, TipSlot = 3;

        public double Angle, Hp, T, Moving, TailDown, StunFor;
        public readonly double MaxHp;
        /// <summary>Charge solaire, de 0 (à l'ombre) à 1.</summary>
        public double Sun = 1;
        public LizardState State = LizardState.Bask;
        public LizardAttack Attack;
        public Hero Target;
        public int HornsLeft = Config.Lizard.Horns;
        public double HornHp = Config.Lizard.HornHp, TailHp = Config.Lizard.TailHp;
        public bool TailBroken, CoreShown;
        /// <summary>Vrai dans la partie guidée : il fait face au champion sans marcher ni attaquer.</summary>
        internal bool Calm;

        private readonly Hunt hunt;
        private readonly LizardPart[] parts = { new LizardPart(), new LizardPart(), new LizardPart(), new LizardPart() };
        private double pause = 1, retarget, shadeTime;
        private int leg;

        public Lizard(Hunt hunt, Vec at, double angle, double hp)
        {
            this.hunt = hunt;
            MoveTo(at);
            R = 1.9;
            Angle = angle;
            Hp = hp;
            MaxHp = hp;
        }

        public bool Empty => Sun <= EmptyAt;
        public bool Full => Sun >= FullAt;
        public bool Underground => State == LizardState.Under;
        public bool CoreOpen => CoreShown && (Empty || State == LizardState.Stun);
        public double Life => Geo.Clamp(Hp / MaxHp, 0, 1);

        public int PartCount => TailBroken ? TipSlot : TipSlot + 1;

        /// <summary>Cercle de contact, de la tête (0) au bout de la queue (3), à jour au moment de l'appel.</summary>
        public LizardPart PartAt(int slot)
        {
            LizardPart p = parts[slot];
            switch (slot)
            {
                case HornSlot: return Place(p, 3, 1.15, HornsLeft > 0 ? Part.Horns : Part.Head);
                case BodySlot: return Place(p, 0, R, Part.Body);
                case TailSlot: return Place(p, -2.7, 1.1, Part.Tail);
                default: return Place(p, -4.6, 0.75, Part.Tail);
            }
        }

        private LizardPart Place(LizardPart p, double d, double r, Part part)
        {
            p.MoveTo(Position.Along(Angle, d));
            p.R = r;
            p.Part = part;
            return p;
        }

        /// <summary>Première partie que touche ce cercle, de la tête à la queue.</summary>
        public LizardPart Touched(Body circle)
        {
            for (int i = 0; i < PartCount; i++)
            {
                LizardPart p = PartAt(i);
                if (Geo.Distance(p, circle) < p.R + circle.R) return p;
            }
            return null;
        }

        /// <summary>Partie à viser en ce moment.</summary>
        public LizardPart WeakSpot()
        {
            if (CoreShown) return PartAt(BodySlot);
            if (Calm || HornsLeft > 0 && Empty) return PartAt(HornSlot);
            return PartAt(TailBroken ? BodySlot : TailSlot);
        }

        public LizardPart BrokenPart(Broke broke) => PartAt(broke == Broke.Horn ? HornSlot : TailSlot);

        public void Enter(LizardState state)
        {
            State = state;
            T = 0;
            Attack = null;
            Moving = 0;
        }

        public void Wake()
        {
            if (State != LizardState.Bask) return;
            Resume(1.2);
            hunt.Emit(EventType.Roar, this);
        }

        public void StunFrom(double duration)
        {
            if (Underground || State == LizardState.Dead) return;
            Enter(LizardState.Stun);
            StunFor = duration;
            hunt.Emit(EventType.Stun, this);
        }

        public void Leave()
        {
            Enter(LizardState.Dig);
            hunt.Emit(EventType.Dig, this);
        }

        public void Step(double dt)
        {
            T += dt;
            TailDown = Math.Max(0, TailDown - dt);
            UpdateSun(dt);
            switch (State)
            {
                case LizardState.Hunt: Prowl(dt); break;
                case LizardState.SeekSun: SeekSun(dt); break;
                case LizardState.Attack: RunAttack(dt); break;
                case LizardState.Stun: if (T >= StunFor) Resume(1); break;
                case LizardState.Dig: if (T >= 0.9) GoUnder(); break;
                case LizardState.Under: Burrow(dt); break;
                case LizardState.Emerge: if (T >= 1) Resume(0.8); break;
            }
            if (Underground) return;
            Vec p = this;
            Geo.Confine(ref p, R, hunt.Arena);
            if (State != LizardState.Attack)
                foreach (Solid solid in hunt.Solids) Geo.PushOut(ref p, R, solid);
            MoveTo(p);
        }

        public void UpdateSun(double dt)
        {
            if (Underground || State == LizardState.Dead) return;
            if (hunt.ShadeAt(this) != null)
            {
                Sun = Math.Max(0, Sun - dt / Config.Lizard.DrainTime);
                shadeTime = Empty ? shadeTime + dt : 0;
                return;
            }
            shadeTime = 0;
            if (State == LizardState.Stun) return;
            bool wasFull = Full;
            double final = hunt.Stage == Stage.Final ? 1.6 : 1;
            double weaker = HornsLeft > 0 ? 1 : 0.6;
            Sun = Math.Min(1, Sun + dt / Config.Lizard.ChargeTime * final * weaker * hunt.Rules.Pace);
            if (!wasFull && Full) hunt.Emit(EventType.SunFull, this);
        }

        private void Resume(double wait)
        {
            Enter(LizardState.Hunt);
            pause = wait;
        }

        private void ChooseTarget(double dt)
        {
            retarget -= dt;
            if (Target != null && Target.Up && retarget > 0) return;
            retarget = 3.5;
            double best = 0;
            Target = null;
            foreach (Hero hero in hunt.Heroes)
            {
                if (!hero.Up) continue;
                double score = hero.Spec.Threat / (Geo.Distance(this, hero) + 4);
                if (score <= best) continue;
                best = score;
                Target = hero;
            }
        }

        private void Walk(Vec to, double dt, double factor = 1)
        {
            double goal = Geo.AngleTo(this, to);
            Angle = Geo.TurnToward(Angle, goal, Config.Lizard.Turn * dt);
            double mood = Full ? 1.25 : Empty ? 0.72 : 1;
            double facing = Math.Max(0, Math.Cos(Geo.AngleGap(Angle, goal)));
            double v = Config.Lizard.Speed * mood * factor * facing * hunt.Rules.Pace * (hunt.InWater(this) ? Config.WaterStride : 1);
            MoveTo(Position.Along(Angle, v * dt));
            Moving = v;
        }

        private void Prowl(double dt)
        {
            ChooseTarget(dt);
            Moving = 0;
            if (Target == null) return;
            if (Calm)
            {
                Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, Target), Config.Lizard.Turn * dt);
                return;
            }
            if (shadeTime > ShadePatience)
            {
                Enter(LizardState.SeekSun);
                return;
            }
            if (Geo.Distance(this, Target) > 4.2) Walk(Target, dt);
            else Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, Target), Config.Lizard.Turn * 0.6 * dt);
            pause -= dt * (Full ? 1.25 : Empty ? 0.75 : 1);
            if (pause <= 0) StartAttack();
        }

        private void SeekSun(double dt)
        {
            Vec? shade = hunt.ShadeAt(this);
            if (shade == null || T > 4)
            {
                shadeTime = 0;
                Resume(0.6);
                return;
            }
            Walk(Position.Along(Geo.AngleTo(shade.Value, this), 6), dt, 1.5);
        }

        private void StartAttack()
        {
            double gap = Geo.Distance(this, Target);
            bool behind = false;
            foreach (Hero hero in hunt.Heroes) behind |= hero.Up && InSweep(hero, Config.Lizard.SweepRadius - 0.8);
            double sweep = behind ? 3 : 0;
            double charge = gap > 4.5 ? 3 : 1.4;
            double spit = gap > 3 ? 1.6 : 0.8;
            double roll = hunt.Rng.Next() * (sweep + charge + spit);
            Enter(LizardState.Attack);
            if (roll <= sweep) Sweep();
            else if (roll <= sweep + charge) Charge();
            else Spit();
        }

        public bool InSweep(Vec p, double radius)
        {
            if (Geo.Distance(this, p) > radius) return false;
            return Math.Abs(Geo.AngleGap(Angle + Math.PI, Geo.AngleTo(this, p))) < Config.Lizard.SweepHalf;
        }

        public void Charge(bool again = false)
        {
            Attack = new LizardAttack
            {
                Kind = AttackKind.Charge, Again = again, Angle = Angle,
                Windup = again ? Config.Lizard.ChargeAgain : Config.Lizard.ChargeWindup,
                Reach = Config.Lizard.ChargeReach, Left = Config.Lizard.ChargeReach,
                Half = Full || again ? Config.Lizard.ChargeHalfFull : Config.Lizard.ChargeHalf,
            };
            EmitWindup();
        }

        private void Sweep()
        {
            Attack = new LizardAttack
            {
                Kind = AttackKind.Sweep, Windup = Config.Lizard.SweepWindup, Angle = Angle,
                Radius = Full ? Config.Lizard.SweepRadiusFull : Config.Lizard.SweepRadius,
            };
            EmitWindup();
        }

        private void Spit()
        {
            Attack = new LizardAttack { Kind = AttackKind.Spit, Windup = Config.Lizard.SpitWindup, Angle = Angle };
            EmitWindup();
        }

        private void EmitWindup() =>
            hunt.Emit(new SimEvent { Type = EventType.Windup, X = X, Z = Z, Attack = Attack.Kind, Angle = Angle });

        private void RunAttack(double dt)
        {
            LizardAttack a = Attack;
            a.T += dt;
            if (!a.Released)
            {
                if (a.Kind == AttackKind.Charge && a.T < a.Windup * 0.4 && Target != null && Target.Up)
                {
                    Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, Target), 5 * dt);
                    a.Angle = Angle;
                }
                if (a.T >= a.Windup) Release(a);
                return;
            }
            if (a.Kind == AttackKind.Charge) Dash(a, dt);
            else if (a.T >= a.Recover) Resume(1.3);
        }

        private void Release(LizardAttack a)
        {
            a.Released = true;
            a.T = 0;
            if (a.Kind == AttackKind.Charge)
            {
                hunt.Emit(EventType.Dash, this);
                return;
            }
            if (a.Kind == AttackKind.Spit)
            {
                hunt.LaunchSpits(this);
                a.Recover = 0.9;
                return;
            }
            hunt.Emit(new SimEvent { Type = EventType.Sweep, X = X, Z = Z, Radius = a.Radius, Angle = Angle });
            foreach (Hero hero in hunt.Heroes)
                if (hero.Up && InSweep(hero, a.Radius)) hunt.Hurt(hero, Config.Lizard.SweepDamage * hunt.Rules.Harm);
            TailDown = Config.Lizard.SweepDown;
            a.Recover = Config.Lizard.SweepDown;
        }

        private void Dash(LizardAttack a, double dt)
        {
            double step = Config.Lizard.ChargeSpeed * dt;
            MoveTo(Position.Along(a.Angle, step));
            a.Left -= step;
            Moving = Config.Lizard.ChargeSpeed;
            Vec nose = Position.Along(a.Angle, 1.6);
            foreach (Hero hero in hunt.Heroes)
            {
                if (!hero.Up || a.Struck[hero.Index] || Geo.Distance(nose, hero) >= a.Half + 0.9) continue;
                a.Struck[hero.Index] = true;
                hunt.Hurt(hero, Config.Lizard.ChargeDamage * hunt.Rules.Harm, a.Angle);
            }
            if (hunt.DoorBlocks(Position.Along(a.Angle, 2.4), 1.2))
            {
                double stun = hunt.Doors[0].Owner.Spec.Super.DoorStun;
                hunt.BreakDoor();
                StunFrom(stun);
                return;
            }
            if (hunt.InWater(this))
            {
                hunt.Log.Bogs++;
                hunt.Emit(EventType.Bog, this);
                StunFrom(Config.BogStun);
                return;
            }
            foreach (Barrel b in hunt.Barrels)
            {
                if (b.Gone || Geo.Distance(nose, b) >= 1.5 + b.R) continue;
                hunt.Explode(b);
                StunFrom(Config.Lizard.Stun);
                return;
            }
            foreach (Solid rock in hunt.Rocks)
            {
                if (!Geo.PushOut(ref nose, 1.5, rock)) continue;
                StunFrom(Config.Lizard.Stun);
                return;
            }
            Vec p = this;
            if (Geo.Confine(ref p, R, hunt.Arena) || a.Left <= 0) EndDash(a);
        }

        private void EndDash(LizardAttack a)
        {
            if (Full && !a.Again && Target != null && Target.Up)
            {
                Enter(LizardState.Attack);
                Angle = Geo.TurnToward(Angle, Geo.AngleTo(this, Target), 1.6);
                Charge(true);
                return;
            }
            Resume(1.4);
        }

        private void GoUnder()
        {
            Enter(LizardState.Under);
            leg = 0;
            hunt.Emit(EventType.Under, this);
        }

        private void Burrow(double dt)
        {
            Vec goal = hunt.Map.Tunnel[leg];
            double d = Geo.Distance(this, goal);
            if (d > 0.5)
            {
                Angle = Geo.AngleTo(this, goal);
                MoveTo(Position.Along(Angle, Math.Min(d, UndergroundSpeed * dt)));
                return;
            }
            if (leg < hunt.Map.Tunnel.Length - 1)
            {
                leg++;
                return;
            }
            if (!hunt.SomeoneIn(hunt.Map.Last) && T <= Config.ChaseMax + 8) return;
            Enter(LizardState.Emerge);
            Sun = 0.5;
            Angle = Math.PI;
            hunt.ArriveInRuins();
        }

        /// <summary>Applique un coup. Renvoie nul si le lézard est hors d'atteinte.</summary>
        /// <param name="shooter">Multiplicateur des Tireurs sur un point faible, 0 pour les autres.</param>
        public StrikeResult? Receive(Part part, double damage, double shooter)
        {
            if (Underground || State == LizardState.Dead || State == LizardState.Emerge) return null;
            Wake();
            bool down = State == LizardState.Stun;
            var result = new StrikeResult { Part = part == Part.Body && CoreOpen && (shooter > 0 || down) ? Part.Core : part };
            double factor = Empty || down ? 1.2 : 0.8;
            if (result.Part == Part.Horns)
            {
                result.Weak = Empty;
                result.Blocked = !Empty;
                factor = Empty ? 1.35 : 0.35;
            }
            else if (result.Part == Part.Tail && !TailBroken && (TailDown > 0 || down))
            {
                result.Weak = true;
                factor = 1.35;
            }
            else if (result.Part == Part.Core)
            {
                result.Weak = true;
                factor = 1.7;
            }
            if (result.Weak && shooter > 0) factor *= shooter;
            result.Amount = Hunt.Round(damage * factor);
            Hp = Math.Max(0, Hp - result.Amount);
            if (result.Weak) result.Broke = Wear(result.Part, result.Amount);
            return result;
        }

        private Broke Wear(Part part, double amount)
        {
            if (part == Part.Horns)
            {
                HornHp -= amount;
                if (HornHp > 0) return Broke.None;
                HornsLeft--;
                HornHp = Config.Lizard.HornHp;
                return Broke.Horn;
            }
            if (part != Part.Tail) return Broke.None;
            TailHp -= amount;
            if (TailHp > 0) return Broke.None;
            TailBroken = true;
            return Broke.Tail;
        }
    }
}
