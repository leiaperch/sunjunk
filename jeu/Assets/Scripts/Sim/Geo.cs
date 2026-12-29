using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    /// <summary>Point du sol, en mètres. Un angle a pointe vers (cos a, sin a).</summary>
    public readonly struct Vec
    {
        public readonly double X;
        public readonly double Z;

        public Vec(double x, double z)
        {
            X = x;
            Z = z;
        }

        public Vec Along(double angle, double d) => new Vec(X + Math.Cos(angle) * d, Z + Math.Sin(angle) * d);
    }

    /// <summary>Tout ce qui occupe un cercle au sol.</summary>
    public class Body
    {
        public double X;
        public double Z;
        public double R;

        public Vec Position => new Vec(X, Z);

        public void MoveTo(Vec p)
        {
            X = p.X;
            Z = p.Z;
        }

        public static implicit operator Vec(Body body) => new Vec(body.X, body.Z);
    }

    /// <summary>Cercle ou capsule où l'on peut marcher.</summary>
    public sealed class Region
    {
        public readonly Vec A;
        public readonly Vec B;
        public readonly double R;

        public Region(Vec a, Vec b, double r)
        {
            A = a;
            B = b;
            R = r;
        }

        public Region(double x, double z, double r) : this(new Vec(x, z), new Vec(x, z), r) { }

        public Vec Center => A;

        public Vec Axis(Vec p) => Geo.ClosestOnSegment(p, A, B);
    }

    public static class Geo
    {
        public static double Distance(Vec a, Vec b)
        {
            double dx = a.X - b.X;
            double dz = a.Z - b.Z;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        public static double AngleTo(Vec a, Vec b) => Math.Atan2(b.Z - a.Z, b.X - a.X);

        public static double Clamp(double v, double lo, double hi) => Math.Min(hi, Math.Max(lo, v));

        public static double AngleGap(double a, double b)
        {
            double d = (b - a) % (Math.PI * 2);
            if (d > Math.PI) return d - Math.PI * 2;
            if (d < -Math.PI) return d + Math.PI * 2;
            return d;
        }

        public static double TurnToward(double from, double to, double step) => from + Clamp(AngleGap(from, to), -step, step);

        public static Vec ClosestOnSegment(Vec p, Vec a, Vec b)
        {
            double dx = b.X - a.X;
            double dz = b.Z - a.Z;
            double length = dx * dx + dz * dz;
            if (length <= 0) return a;
            double t = Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / length, 0, 1);
            return new Vec(a.X + dx * t, a.Z + dz * t);
        }

        /// <summary>Ramène p dans l'union des zones. Renvoie vrai si p touchait le bord.</summary>
        public static bool Confine(ref Vec p, double radius, IReadOnlyList<Region> regions)
        {
            double best = double.MaxValue;
            Vec axis = default;
            double limit = 0;
            for (int i = 0; i < regions.Count; i++)
            {
                Vec near = regions[i].Axis(p);
                double over = Distance(p, near) - (regions[i].R - radius);
                if (over <= 0) return false;
                if (over >= best) continue;
                best = over;
                axis = near;
                limit = regions[i].R - radius;
            }
            p = axis.Along(AngleTo(axis, p), limit);
            return true;
        }

        /// <summary>Repousse p hors du cercle. Renvoie vrai s'il le touchait.</summary>
        public static bool PushOut(ref Vec p, double radius, Body circle)
        {
            double d = Distance(p, circle);
            double min = radius + circle.R;
            if (d >= min) return false;
            double a = d > 1e-4 ? AngleTo(circle, p) : 0;
            p = circle.Position.Along(a, min);
            return true;
        }
    }

    /// <summary>Suite pseudo-aléatoire reproductible (mulberry32), identique au prototype web.</summary>
    public sealed class Rng
    {
        private uint state;

        public Rng(uint seed) => state = seed;

        public double Next()
        {
            unchecked
            {
                state += 0x6d2b79f5u;
                uint t = (state ^ (state >> 15)) * (1u | state);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }
}
