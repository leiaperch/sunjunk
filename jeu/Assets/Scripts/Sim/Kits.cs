using System;

namespace Coop.Sim
{
    /// <summary>Gestes propres à Bumper, Lido, Glare et Mizzle.</summary>
    public sealed partial class Hero
    {
        /// <summary>Ce qui vit tout seul : la chaleur du rayon retombe, le nuage suit sa maîtresse.</summary>
        private void Kit(double dt)
        {
            if (Id == HeroId.Glare)
            {
                warm = Math.Max(0, warm - dt);
                if (warm <= 0) Scrap = 0;
            }
            if (Id == HeroId.Mizzle) Lead(dt);
        }

        /// <summary>Le nuage reste derrière Mizzle, ou file sur la cible le temps d'un coup.</summary>
        private void Lead(double dt)
        {
            if (cloud == null || cloud.T >= cloud.Duration)
            {
                cloud = new Paint { Duration = Spec.Paint.Duration, Heal = Spec.Paint.Heal, Owner = this };
                cloud.MoveTo(Position.Along(Angle + Math.PI, Config.CloudHeel));
                hunt.Paints.Add(cloud);
            }
            cloud.R = Spec.Paint.Radius;
            cloud.T = 0;
            cloudBusy = Math.Max(0, cloudBusy - dt);
            Vec to = cloudBusy > 0 ? cloudAim : Position.Along(Angle + Math.PI, Config.CloudHeel);
            double gap = Geo.Distance(cloud, to);
            if (gap > 0.02) cloud.MoveTo(cloud.Position.Along(Geo.AngleTo(cloud, to), Math.Min(gap, Config.CloudSpeed * dt)));
        }

        private void Fetch(Vec at)
        {
            cloudAim = at;
            cloudBusy = Config.CloudStay;
        }

        /// <summary>Rayon de Glare : touche le premier corps sur la ligne et chauffe tant que la cible ne change pas.</summary>
        private void Shine(double angle)
        {
            AttackSpec w = Spec.Attack;
            Body hit = FirstOn(angle, w.Range, w.Radius, out LizardPart part);
            Body mark = part != null ? hunt.Lizard : hit;
            if (mark == null || mark != heated) Scrap = Kept;
            heated = mark;
            if (mark == null) return;
            warm = Config.HeatHold;
            double damage = (w.Damage + w.PerScrap * Scrap) * (hunt.ShadeAt(this) != null ? Spec.Dim : 1);
            Scatter(hit, mark, damage);
            bool full = Scrap % Config.HeatPerHit == Config.HeatPerHit - 1;
            if (part != null) hunt.StrikeLizard(this, part.Part, damage, part.Position.Along(Geo.AngleTo(part, this), part.R));
            else if (hit is Critter c) c.Take(damage, this, angle, 0.05);
            else if (hit is Hero h) hunt.StrikeHero(this, h, damage, angle);
            else if (hit is Flower f && full) hunt.HitFlower(f);
            else if (hit is Barrel b && full) hunt.HitBarrel(b);
            int top = hit is Solid ? Config.HeatPerHit * 3 : w.MaxScrap;
            Scrap = hit is Solid ? (Scrap + 1) % top : Math.Min(top, Scrap + Spec.HeatStep);
        }

        /// <summary>Premier corps sur une ligne partant du héros. Les rochers et la portière d'en face arrêtent le rayon.</summary>
        public Body FirstOn(double angle, double range, double half, out LizardPart part)
        {
            Body best = null;
            part = null;
            double near = range;
            foreach (Solid s in hunt.Solids)
                if (Along(s, angle, half, ref near)) best = s;
            foreach (Critter c in hunt.Critters)
                if (c.Hp > 0 && !c.Hidden && Along(c, angle, half, ref near)) best = c;
            foreach (Hero h in hunt.Heroes)
                if (h.Up && h.Side != Side && Along(h, angle, half, ref near)) best = h;
            foreach (Door d in hunt.Doors)
                if (d != null && d.Owner.Side != Side && Along(d, angle, half, ref near)) best = d;
            if (hunt.Lizard.Underground) return best;
            for (int i = 0; i < hunt.Lizard.PartCount; i++)
            {
                LizardPart p = hunt.Lizard.PartAt(i);
                if (Along(p, angle, half, ref near)) best = part = p;
            }
            return best;
        }

        /// <summary>Vrai si ce corps coupe la ligne avant la distance retenue, qui se raccourcit alors.</summary>
        private bool Along(Body c, double angle, double half, ref double near)
        {
            double gap = Geo.Distance(this, c), off = Geo.AngleGap(angle, Geo.AngleTo(this, c));
            double ahead = Math.Cos(off) * gap, aside = Math.Abs(Math.Sin(off) * gap), reach = c.R + half;
            if (aside >= reach || ahead < 0 && gap >= reach) return false;
            double front = Math.Max(0, ahead - Math.Sqrt(reach * reach - aside * aside));
            if (front >= near) return false;
            near = front;
            return true;
        }

        /// <summary>Super de Glare : tout ce qui se trouve dans le couloir de lumière prend le coup.</summary>
        private void Flash(double angle)
        {
            SuperSpec s = Spec.Super;
            double gauge = Super;
            struck.Clear();
            foreach (Critter c in hunt.Critters)
                if (!c.Hidden && InLane(c, angle)) struck.Add(c);
            foreach (Critter c in struck) c.Pierce(s.Damage, this, angle, 0.4);
            if (hunt.Quest != null) Super = gauge;
            foreach (Hero h in hunt.Heroes)
                if (h.Up && h.Side != Side && InLane(h, angle)) hunt.StrikeHero(this, h, s.Damage, angle, true);
            foreach (Flower f in hunt.Flowers)
                if (InLane(f, angle)) hunt.HitFlower(f);
            foreach (Barrel b in hunt.Barrels)
                if (!b.Gone && InLane(b, angle)) hunt.HitBarrel(b);
            hunt.Emit(new SimEvent { Type = EventType.Blast, X = X, Z = Z, Angle = angle, Radius = s.Range, Hero = Id });
            if (hunt.Lizard.Underground) return;
            LizardPart weak = hunt.Lizard.WeakSpot(), best = InLane(weak, angle) ? weak : null;
            for (int i = 0; best == null && i < hunt.Lizard.PartCount; i++)
                if (InLane(hunt.Lizard.PartAt(i), angle)) best = hunt.Lizard.PartAt(i);
            if (best != null) hunt.StrikeLizard(this, best.Part, s.Damage, best.Position.Along(Geo.AngleTo(best, this), best.R), true);
        }

        private bool InLane(Body c, double angle)
        {
            double near = Spec.Super.Range;
            return Along(c, angle, Spec.Super.Radius, ref near);
        }

        /// <summary>Super de Bumper : il rend d'un coup tout l'air encaissé, et sonne les monstres s'il en a assez.</summary>
        private void Sorry(double angle)
        {
            SuperSpec s = Spec.Super;
            int air = Scrap;
            Scrap = 0;
            SweepArc(angle, s.Radius, Math.PI, s.Damage + s.PerScrap * air, true);
            hunt.Emit(new SimEvent { Type = EventType.Blast, X = X, Z = Z, Angle = angle, Radius = s.Radius, Hero = Id });
            foreach (Hero h in hunt.Heroes)
                if (h.Up && h.Side != Side && Geo.Distance(this, h) < s.Radius) h.Shove(Geo.AngleTo(this, h) - Math.PI / 2, Config.Versus.DoorPush);
            if (Trick(2) > 0)
            {
                gust = GustDelay;
                gustPower = s.Damage + s.PerScrap * air;
            }
            if (air < Config.StunAir) return;
            foreach (Critter c in hunt.Critters)
                if (c is Boss boss && boss.Hp > 0 && !boss.Hidden && boss.Mood != BossMood.Asleep && Geo.Distance(this, c) - c.R < s.Radius) boss.StunFor(s.Stun);
            for (int i = 0; i < hunt.Lizard.PartCount; i++)
            {
                LizardPart p = hunt.Lizard.PartAt(i);
                if (hunt.Lizard.Underground || Geo.Distance(this, p) - p.R >= s.Radius) continue;
                hunt.Log.Stuns++;
                hunt.Lizard.StunFrom(s.Stun);
                break;
            }
        }

        private void Dive()
        {
            Under = Spec.Super.Duration;
            Safe = Under + DiveSafe;
            pending = false;
            hunt.Emit(new SimEvent { Type = EventType.Dig, X = X, Z = Z, Angle = Angle, Hero = Id });
        }

        /// <summary>Lido jaillit et frappe tout ce qui se trouve autour de lui.</summary>
        private void Surface()
        {
            SuperSpec s = Spec.Super;
            Under = 0;
            Safe = DiveSafe;
            Swing = 0.4;
            SweepArc(Angle, s.Radius, Math.PI, s.Damage, true);
            hunt.Emit(new SimEvent { Type = EventType.Blast, X = X, Z = Z, Angle = Angle, Radius = s.Radius, Hero = Id });
        }
    }
}
