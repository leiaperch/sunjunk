using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    public sealed class Marble : Body
    {
        public double Vx, Vz, Damage, Growth, Life, T;
        public int Bounces, MaxBounces;
        public Hero Owner;
        /// <summary>Partie visée par le pari de Carom. Nul pour une bille ordinaire.</summary>
        public Part? Lucky;
        public bool Done;
        /// <summary>Cible d'une bille qui revient, temps où elle ignore tout, et retours déjà faits.</summary>
        public Body Seek;
        public double Blind;
        public int Returns;

        private const double SteerRate = 9;

        /// <summary>Courbe la course d'une bille vers sa cible.</summary>
        public void Steer(double dt)
        {
            Blind = Math.Max(0, Blind - dt);
            if (Seek == null || Blind > 0) return;
            if (Seek is Critter c && (c.Hp <= 0 || c.Hidden))
            {
                Seek = null;
                return;
            }
            double speed = Math.Sqrt(Vx * Vx + Vz * Vz), angle = Geo.TurnToward(Math.Atan2(Vz, Vx), Geo.AngleTo(this, Seek), SteerRate * dt);
            Vx = Math.Cos(angle) * speed;
            Vz = Math.Sin(angle) * speed;
        }

        /// <summary>Rebond sur un cercle ou sur la portière plantée. Renvoie l'obstacle touché, ou nul.</summary>
        public Solid Bounce(List<Solid> solids, Door[] doors)
        {
            foreach (Solid c in solids)
            {
                double min = c.R + R;
                if (Geo.Distance(this, c) >= min) continue;
                double a = Geo.AngleTo(c, this);
                Reflect(Math.Cos(a), Math.Sin(a));
                MoveTo(c.Position.Along(a, min + 0.01));
                return c;
            }
            foreach (Door door in doors)
                if (door != null && Against(door)) return door;
            return null;
        }

        private bool Against(Door door)
        {
            double front = door.Front(this);
            if (Math.Abs(front) >= door.Depth + R || Math.Abs(door.Side(this)) >= door.Half + R) return false;
            double nx = Math.Cos(door.Angle);
            double nz = Math.Sin(door.Angle);
            int side = front >= 0 ? 1 : -1;
            Reflect(nx * side, nz * side);
            double off = (R + door.Depth + 0.01) * side - front;
            X += nx * off;
            Z += nz * off;
            return true;
        }

        private void Reflect(double nx, double nz)
        {
            double dot = Vx * nx + Vz * nz;
            if (dot >= 0) return;
            Vx -= 2 * dot * nx;
            Vz -= 2 * dot * nz;
        }
    }

    /// <summary>Trajet prévu d'une bille. Le lézard est supposé immobile pendant le trajet.</summary>
    public sealed class MarbleTrace
    {
        public readonly List<Vec> Points = new List<Vec>();
        public int Bounces;
        public Part? Part;

        private readonly Marble probe = new Marble();

        /// <summary>Nombre de rebonds avant de passer à portée d'un point, ou -1.</summary>
        public int BouncesTo(Vec p, double radius)
        {
            for (int i = 1; i < Points.Count; i++)
            {
                double dx = Points[i].X - Points[i - 1].X, dz = Points[i].Z - Points[i - 1].Z;
                double length = Math.Max(1e-6, dx * dx + dz * dz);
                double along = Math.Max(0, Math.Min(1, ((p.X - Points[i - 1].X) * dx + (p.Z - Points[i - 1].Z) * dz) / length));
                if (Geo.Distance(p, new Vec(Points[i - 1].X + dx * along, Points[i - 1].Z + dz * along)) < radius) return i - 1;
            }
            return -1;
        }

        public void Run(Vec origin, double angle, AttackSpec spec, List<Solid> solids, Door[] doors, Lizard lizard)
        {
            probe.MoveTo(origin);
            probe.R = spec.Radius;
            probe.Vx = Math.Cos(angle) * spec.Speed;
            probe.Vz = Math.Sin(angle) * spec.Speed;
            Points.Clear();
            Points.Add(probe);
            Bounces = 0;
            Part = null;
            for (double t = 0; t < spec.Life; t += Config.Step)
            {
                probe.X += probe.Vx * Config.Step;
                probe.Z += probe.Vz * Config.Step;
                LizardPart touched = lizard.Underground ? null : lizard.Touched(probe);
                if (touched != null)
                {
                    Points.Add(probe);
                    Part = touched.Part;
                    return;
                }
                if (probe.Bounce(solids, doors) == null) continue;
                Points.Add(probe);
                Bounces++;
                if (Bounces > spec.Bounces) return;
            }
            Points.Add(probe);
        }
    }
}
