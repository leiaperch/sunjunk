using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    /// <summary>Commandes d'un pas de temps. Un angle nul demande la visée automatique.</summary>
    public struct Orders
    {
        public double Mx, Mz;
        public bool Fire, Special;
        public double? FireAngle, SpecialAngle, SpecialReach;
        /// <summary>Bricolage choisi, de 1 à 3, ou 0.</summary>
        public int Pick;
    }

    /// <summary>Un champion, joué par une personne ou par un bot.</summary>
    public sealed partial class Hero : Body
    {
        private const double DiveMin = 0.5, DiveSafe = 0.35, Buffer = 0.3, RiseLife = 0.45, RiseSafe = 1.2, AimSlack = 2.2, MarbleAim = 26;

        public readonly HeroId Id;
        public readonly int Index;
        /// <summary>Équipe, 0 sauf dans un combat entre deux équipes.</summary>
        public readonly int Side;
        /// <summary>Temps passé à terre dans un combat entre équipes.</summary>
        public double Away;
        /// <summary>Vrai tant qu'aucune personne ne tient ce champion ; change en cours de partie à plusieurs.</summary>
        public bool IsBot;
        public readonly Gear Gear;
        public readonly HeroSpec Spec;
        public readonly BotMind Mind;
        public double Angle, Hp, Revive, Safe, Cooldown, Swing, Super, Dealt, Healed, Speed;
        public readonly double MaxHp;
        public bool Up = true;
        /// <summary>Alliés relevés pendant la partie.</summary>
        public int Raised;
        public int Scrap;

        private readonly Hunt hunt;
        private readonly List<Critter> struck = new List<Critter>();
        /// <summary>Temps qui reste à Lido sous le sable.</summary>
        public double Under;
        private Body heated;
        private Paint cloud;
        private Vec cloudAim;
        private double cloudBusy, warm;
        private double calm, pushX, pushZ, pendingFor;
        private double? pendingAngle;
        private bool pending;

        public Hero(Hunt hunt, HeroId id, Vec at, bool isBot, int index, Gear gear = Gear.None)
        {
            this.hunt = hunt;
            Id = id;
            Index = index;
            Side = hunt.Rules.Versus ? index / hunt.Rules.SideSize : 0;
            Angle = Side == 0 ? 0 : Math.PI;
            IsBot = isBot;
            Gear = gear;
            Spec = Gears.Equip(id, gear);
            MoveTo(at);
            R = Spec.Radius;
            Hp = MaxHp = Spec.Hp;
            Mind = new BotMind(index);
        }

        public bool HasDoor => Id != HeroId.Roz || hunt.Doors[Side] == null;
        public AttackSpec Weapon => HasDoor ? Spec.Attack : Spec.Fists;
        public bool Ready => Super >= 1;

        public void GainSuper(double amount)
        {
            if (HasDoor) Super = Math.Min(1, Super + amount * Zeal * hunt.Rules.Zeal / Spec.Super.Need);
        }

        public void Step(double dt, in Orders orders)
        {
            Safe = Math.Max(0, Safe - dt);
            Cooldown = Math.Max(0, Cooldown - dt);
            Swing = Math.Max(0, Swing - dt);
            if (!HasDoor) hunt.TickDoor(Side, dt);
            Decide(dt, orders.Pick);
            if (!Up)
            {
                Speed = 0;
                TickRevive(dt);
                return;
            }
            calm += dt;
            Kit(dt);
            Tinker(dt);
            if (calm > Spec.RestDelay) Mend(MaxHp * Config.RestRate * dt, null);
            Move(dt, orders);
            if (Under > 0)
            {
                Under -= dt;
                if (Under <= 0 || orders.Fire && Under < Spec.Super.Duration - DiveMin) Surface();
                return;
            }
            if (orders.Fire)
            {
                pending = true;
                pendingAngle = orders.FireAngle;
                pendingFor = Buffer;
            }
            if (orders.Special && Ready) Special(orders);
            if (!pending) return;
            pendingFor -= dt;
            if (Cooldown <= 0)
            {
                Fire(pendingAngle ?? AutoAim());
                pending = false;
            }
            else if (pendingFor <= 0) pending = false;
        }

        internal void Move(double dt, in Orders orders)
        {
            double length = Math.Sqrt(orders.Mx * orders.Mx + orders.Mz * orders.Mz);
            Speed = Spec.Speed * Pace * (hunt.Rules.Versus ? Config.Versus.Pace[(int)Id] : 1) * Weapon.Stride * (Under > 0 ? Config.DiveStride : 1) * (hunt.Quest?.CarriedBy(this) != null ? Quest.CarryPace : 1) * Math.Min(1, length) * (!Spec.Boots && hunt.InWater(this) ? Config.WaterStride : 1);
            if (length > 0.05)
            {
                X += orders.Mx / length * Speed * dt;
                Z += orders.Mz / length * Speed * dt;
                if (Swing <= 0) Angle = Math.Atan2(orders.Mz, orders.Mx);
            }
            X += pushX * dt;
            Z += pushZ * dt;
            double decay = Math.Exp(-7 * dt);
            pushX *= decay;
            pushZ *= decay;
            Vec p = this;
            if (Under > 0)
            {
                Geo.Confine(ref p, R, hunt.Walkable);
                MoveTo(p);
                return;
            }
            foreach (Solid solid in hunt.Solids) Geo.PushOut(ref p, R, solid);
            if (!hunt.Lizard.Underground)
                for (int i = 0; i < 2; i++) Geo.PushOut(ref p, R, hunt.Lizard.PartAt(i));
            if (hunt.Quest?.Core != null) Geo.PushOut(ref p, R, hunt.Quest.Core);
            foreach (Critter c in hunt.Critters)
                if ((c.Grand && !c.Hidden) || c.Kind == CritterKind.Wagon) Geo.PushOut(ref p, R, c);
            Geo.Confine(ref p, R, hunt.Walkable);
            MoveTo(p);
        }

        /// <summary>Poussée en cours, recopiée chez les téléphones pour leur prédiction.</summary>
        internal Vec Push
        {
            get => new Vec(pushX, pushZ);
            set { pushX = value.X; pushZ = value.Z; }
        }

        public void Shove(double angle, double force)
        {
            pushX += Math.Cos(angle + Math.PI / 2) * force;
            pushZ += Math.Sin(angle + Math.PI / 2) * force;
        }

        private void TickRevive(double dt)
        {
            Hero helper = null;
            foreach (Hero h in hunt.Heroes)
                if (helper == null && h.Up && h.Side == Side && Geo.Distance(h, this) < Config.ReviveRange) helper = h;
            if (hunt.Versus != null && !hunt.Versus.Duel)
            {
                Away += dt;
                if (Away >= Config.Versus.Respawn)
                {
                    hunt.SendHome(this);
                    return;
                }
            }
            if (helper == null)
            {
                Revive = Math.Max(0, Revive - dt * 0.5);
                return;
            }
            Revive += dt * helper.Spec.ReviveSpeed / (Config.ReviveTime * (helper.Spec.Role == Role.Reparateur && hunt.Versus == null ? Config.RepairRevive : 1));
            if (Revive < 1) return;
            helper.Raised++;
            Rise();
        }

        public void Rise()
        {
            Up = true;
            Hp = MaxHp * RiseLife;
            Safe = RiseSafe;
            Revive = 0;
            hunt.Emit(new SimEvent { Type = EventType.Revive, X = X, Z = Z, Index = Index, Hero = Id });
        }

        /// <summary>Revient à une place, debout et soigné.</summary>
        internal void Return(Vec at)
        {
            bool fallen = !Up;
            MoveTo(at);
            Up = true;
            Hp = MaxHp;
            Safe = RiseSafe;
            Revive = Away = Cooldown = Swing = pushX = pushZ = 0;
            Angle = Side == 0 ? 0 : Math.PI;
            pending = false;
            if (fallen) hunt.Emit(new SimEvent { Type = EventType.Revive, X = X, Z = Z, Index = Index, Hero = Id });
        }

        public void Fall()
        {
            Away = 0;
            Hp = 0;
            Up = false;
            Revive = 0;
            Scrap = 0;
            Under = 0;
            cloud = null;
        }

        /// <summary>Part du coup qui blesse. Chaque choc encaissé gonfle Bumper.</summary>
        internal double Absorb(double amount)
        {
            if (Id == HeroId.Bumper && amount >= 1) Scrap = Math.Min(Spec.Attack.MaxScrap, Scrap + 1);
            if (hunt.Versus != null) return amount;
            echo |= Id == HeroId.Bumper && Trick(0) > 0 && amount >= 1;
            return amount * Spec.Armor * Cover();
        }

        /// <summary>Retire de la vie et interrompt la récupération.</summary>
        public void Lose(double amount)
        {
            Hp -= amount;
            calm = 0;
        }

        public void Burn(double amount)
        {
            if (Safe > 0) return;
            Lose(amount);
            if (Hp <= 0) hunt.Hurt(this, 1);
        }

        public void Mend(double amount, Hero owner)
        {
            double real = Math.Min(amount, MaxHp - Hp);
            if (real <= 0) return;
            Hp += real;
            if (owner == null) return;
            owner.Healed += real;
            owner.GainSuper(real * (hunt.Versus != null ? 1 : 3));
        }

        public void Collect()
        {
            if (Id == HeroId.Magpie) Scrap = Math.Min(Spec.Attack.MaxScrap, Scrap + 1);
        }

        /// <summary>Point faible s'il est à portée, sinon la cible la plus proche, sinon la direction du regard.</summary>
        public double AutoAim()
        {
            double reach = Id == HeroId.Carom ? MarbleAim : Weapon.Range + (Spec.Ranged ? 0 : AimSlack);
            if (hunt.Lesson != null && hunt.Lesson.AimsFlower && Geo.Distance(this, hunt.Lesson.Flower) - Config.FlowerRadius < reach)
                return Geo.AngleTo(this, hunt.Lesson.Flower);
            Lizard lizard = hunt.Lizard;
            if (!lizard.Underground)
            {
                LizardPart weak = lizard.WeakSpot();
                if (Geo.Distance(this, weak) - weak.R < reach) return Geo.AngleTo(this, weak);
            }
            Body beast = null;
            double near = reach;
            foreach (Critter c in hunt.Critters)
                if (c.Weak && !c.Hidden) Nearer(c, ref beast, ref near);
            if (beast != null) return Geo.AngleTo(this, beast);
            foreach (Critter c in hunt.Critters)
                if (!c.Hidden) Nearer(c, ref beast, ref near);
            foreach (Hero h in hunt.Heroes)
                if (h.Up && h.Side != Side) Nearer(h, ref beast, ref near);
            if (!lizard.Underground)
                for (int i = 0; i < lizard.PartCount; i++) Nearer(lizard.PartAt(i), ref beast, ref near);
            Body flower = null;
            double flowerNear = reach;
            if (!Spec.Ranged)
                foreach (Flower f in hunt.Flowers)
                    if (f.State == FlowerState.Up) Nearer(f, ref flower, ref flowerNear);
            if (flower != null && (beast == null || flowerNear + 0.6 < near)) return Geo.AngleTo(this, flower);
            return beast == null ? Angle : Geo.AngleTo(this, beast);
        }

        private void Nearer(Body c, ref Body best, ref double near)
        {
            double d = Geo.Distance(this, c) - c.R;
            if (d >= near) return;
            near = d;
            best = c;
        }

        private void Fire(double angle)
        {
            Angle = angle;
            Swing = 0.28;
            double extra = Spec.Attack.Slow * Scrap;
            if (Id == HeroId.Glare) Swing = 0.22;
            Cooldown = (Weapon.Cooldown + extra) * (IsBot ? Config.BotCooldown : 1);
            hunt.Emit(new SimEvent { Type = EventType.Swing, X = X, Z = Z, Hero = Id, Angle = angle, Index = Index });
            if (Id == HeroId.Carom) Shoot(angle, Spec.Attack, null);
            else if (Id == HeroId.Glare) Shine(angle);
            else Slash(angle);
        }

        private void Slash(double angle)
        {
            AttackSpec w = Weapon;
            bool touched = SweepArc(angle, w.Range, w.Half, w.Damage + w.PerScrap * (Id == HeroId.Bumper ? Math.Min(1, Scrap) : Scrap), false);
            AfterSlash(angle, touched);
            if (Id == HeroId.Magpie && touched) Collect();
            if (Id == HeroId.Bumper && touched && Scrap > 0) Scrap--;
            if (Id == HeroId.Mizzle) Fetch(Position.Along(angle, w.Range * 0.7));
            if (Id == HeroId.Drip) PaintAt(Position.Along(angle, 2.6), Spec.Paint.Radius, Spec.Paint.Duration, Spec.Paint.Heal, false);
        }

        private bool InArc(Body c, double angle, double range, double half)
        {
            double gap = Geo.Distance(this, c);
            if (gap - c.R > range) return false;
            double margin = Math.Atan2(c.R, Math.Max(0.6, gap));
            return Math.Abs(Geo.AngleGap(angle, Geo.AngleTo(this, c))) < half + margin;
        }

        /// <summary>Frappe tout ce qui se trouve dans l'arc. Renvoie vrai si une bête est touchée.</summary>
        private bool SweepArc(double angle, double range, double half, double damage, bool fromSuper)
        {
            struck.Clear();
            foreach (Critter c in hunt.Critters)
                if (!c.Hidden && InArc(c, angle, range, half)) struck.Add(c);
            double gauge = Super;
            double push = Spec.Role == Role.Rempart ? 3 : 0.8;
            foreach (Critter c in struck)
            {
                double force = damage * Scent(c.Life, c);
                if (fromSuper) c.Pierce(force, this, angle, push);
                else c.Take(force, this, angle, push);
                if (c.Hp <= 0 || c.Massive) Snack(c.Hp <= 0);
            }
            if (fromSuper && hunt.Quest != null) Super = gauge;
            bool rival = false;
            foreach (Hero h in hunt.Heroes)
            {
                if (h.Side == Side || !h.Up || !InArc(h, angle, range, half)) continue;
                hunt.StrikeHero(this, h, damage, angle, fromSuper);
                rival = true;
            }
            foreach (Flower f in hunt.Flowers)
                if (InArc(f, angle, range, half)) hunt.HitFlower(f);
            foreach (Barrel b in hunt.Barrels)
                if (!b.Gone && InArc(b, angle, range, half)) hunt.HitBarrel(b);
            if (hunt.Lizard.Underground) return rival || struck.Count > 0;
            LizardPart best = null;
            double bestScore = double.MaxValue;
            for (int i = 0; i < hunt.Lizard.PartCount; i++)
            {
                LizardPart p = hunt.Lizard.PartAt(i);
                if (!InArc(p, angle, range, half)) continue;
                double score = Math.Abs(Geo.AngleGap(angle, Geo.AngleTo(this, p))) * 1.5 + Geo.Distance(this, p) - p.R;
                if (score >= bestScore) continue;
                bestScore = score;
                best = p;
            }
            if (best == null) return struck.Count > 0;
            Snack(false);
            hunt.StrikeLizard(this, best.Part, damage * Scent(hunt.Lizard.Life, best), best.Position.Along(Geo.AngleTo(best, this), best.R), fromSuper);
            return true;
        }

        private void Shoot(double angle, AttackSpec spec, Part? lucky)
        {
            var marble = new Marble
            {
                Vx = Math.Cos(angle) * spec.Speed, Vz = Math.Sin(angle) * spec.Speed, R = spec.Radius,
                Damage = spec.Damage, Growth = spec.Growth, MaxBounces = spec.Bounces, Life = spec.Life, Owner = this, Lucky = lucky,
            };
            marble.MoveTo(Position.Along(angle, 0.9));
            hunt.Marbles.Add(marble);
        }

        private void PaintAt(Vec at, double radius, double duration, double heal, bool revives)
        {
            int mine = 0;
            Paint oldest = null;
            foreach (Paint p in hunt.Paints)
            {
                if (p.Owner != this || p.Revives) continue;
                if (oldest == null) oldest = p;
                mine++;
            }
            if (mine >= Spec.Paint.Max && Id != HeroId.Mizzle) oldest.T = oldest.Duration;
            var paint = new Paint { R = radius, Duration = duration, Heal = heal, Owner = this, Revives = revives };
            paint.MoveTo(at);
            hunt.Paints.Add(paint);
            hunt.Emit(new SimEvent { Type = EventType.PaintSplash, X = at.X, Z = at.Z, Radius = radius, Hero = Id });
        }

        private void Special(in Orders orders)
        {
            double aim = orders.SpecialAngle ?? AutoAim();
            Super = 0;
            Angle = aim;
            Swing = 0.4;
            hunt.Emit(new SimEvent { Type = EventType.Super, X = X, Z = Z, Hero = Id, Index = Index, Angle = aim });
            switch (Id)
            {
                case HeroId.Roz: hunt.PlantDoor(this, aim); break;
                case HeroId.Magpie: Unload(aim); break;
                case HeroId.Carom: Shoot(aim, Spec.Super.Marble, hunt.Lizard.WeakSpot().Part); break;
                case HeroId.Bumper: Sorry(aim); break;
                case HeroId.Lido: Dive(); break;
                case HeroId.Glare: Flash(aim); break;
                default: Masterpiece(aim, orders.SpecialReach); break;
            }
        }

        private void Unload(double angle)
        {
            SuperSpec s = Spec.Super;
            SweepArc(angle, s.Range, s.Half, s.Damage + s.PerScrap * Scrap, true);
            hunt.Emit(new SimEvent { Type = EventType.Blast, X = X, Z = Z, Angle = angle, Radius = s.Range });
            for (int i = 0; i < Scrap; i++)
            {
                double a = angle + Math.PI + (i - (Scrap - 1) / 2.0) * 0.7;
                var dropped = new Scrap { Owner = this };
                dropped.MoveTo(Position.Along(a, 2.4 + hunt.Rng.Next()));
                hunt.Scraps.Add(dropped);
                if (Trick(0) > 0) Burst(dropped, JunkRadius, JunkDamage * Trick(0), 0, 1.4);
            }
            Scrap = 0;
        }

        private void Masterpiece(double angle, double? reach)
        {
            SuperSpec s = Spec.Super;
            Hero fallen = null;
            foreach (Hero h in hunt.Heroes)
                if (fallen == null && !h.Up && h.Side == Side && Geo.Distance(h, this) < s.Reach + s.Radius) fallen = h;
            Vec at = reach == null && fallen != null
                ? fallen.Position
                : Position.Along(angle, Math.Min(reach ?? (s.Shade > 0 ? PreyGap() : 0), s.Reach));
            PaintAt(at, s.Radius, s.Duration, s.Heal, true);
        }

        private double PreyGap()
        {
            double near = hunt.Lizard.Underground ? 0 : Geo.Distance(this, hunt.Lizard);
            foreach (Critter c in hunt.Critters)
            {
                if (c.Hidden) continue;
                double d = Geo.Distance(this, c);
                if (near <= 0 || d < near) near = d;
            }
            return near;
        }
    }
}
