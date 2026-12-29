using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    /// <summary>Aléa du niveau qui agit sur l'arène : rafales de la tempête, braises qui tombent, bidons en plus.</summary>
    public sealed class Climate
    {
        private const double GustEvery = 10, GustFrom = 6, GustTime = 3.4, GustHero = 13, GustCritter = 1.7, GustTurn = 2.4;
        private const double EmberEvery = 2.2, EmberFirst = 5, EmberWindup = 1.35, EmberDamage = 20, EmberSpread = 3.5;
        /// <summary>Rayon d'une braise, que l'affichage reconnaît aussi.</summary>
        public const double EmberRadius = 1.9;
        private const int KegSpots = 14, KegsMost = 6, BarrelsMost = 16;
        private const double KegRing = 0.6, KegRoom = 2.6;

        private readonly Hunt hunt;
        private double ember = EmberFirst;

        internal Climate(Hunt hunt)
        {
            this.hunt = hunt;
        }

        /// <summary>Force de la rafale à cet instant, de 0 à 1, et sa direction.</summary>
        public static double Gust(double time, out double angle)
        {
            double turn = Math.Floor(time / GustEvery), t = time - turn * GustEvery - GustFrom;
            angle = turn * GustTurn;
            return t < 0 || t > GustTime ? 0 : Math.Sin(Math.PI * t / GustTime);
        }

        internal void Step(double dt)
        {
            if (hunt.Rules.Hazard == Hazard.Storm) Blow(dt);
            if (hunt.Rules.Hazard == Hazard.Embers) Rain(dt);
        }

        private void Blow(double dt)
        {
            double force = Gust(hunt.Time, out double angle);
            if (force <= 0) return;
            foreach (Hero h in hunt.Heroes)
                if (h.Up) h.Shove(angle - Math.PI / 2, GustHero * force * dt);
            foreach (Critter c in hunt.Critters)
            {
                if (c.Massive) continue;
                c.MoveTo(c.Position.Along(angle, GustCritter * force * dt));
                c.Settle();
            }
        }

        /// <summary>Annonce une braise près d'un champion. Elle brûle aussi les bêtes qui se trouvent dessous.</summary>
        private void Rain(double dt)
        {
            ember -= dt;
            if (ember > 0) return;
            ember = EmberEvery;
            Hero mark = hunt.Heroes[(int)(hunt.Rng.Next() * hunt.Heroes.Count)];
            if (!mark.Up) return;
            Vec at = mark.Position.Along(hunt.Rng.Next() * Math.PI * 2, hunt.Rng.Next() * EmberSpread);
            Geo.Confine(ref at, 1, hunt.Arena);
            hunt.Blows.Add(new Blow { X = at.X, Z = at.Z, R = EmberRadius, Windup = EmberWindup, Damage = EmberDamage * hunt.Rules.Grit, Push = 3, Wild = true });
        }

        /// <summary>Places des bidons ajoutés : un anneau sur la première place, hors des obstacles et des mares.</summary>
        internal static List<Vec> Kegs(Hunt hunt)
        {
            var kegs = new List<Vec>();
            Region ground = hunt.Map.First;
            for (int i = 0; i < KegSpots; i++)
            {
                if (kegs.Count == KegsMost || hunt.Barrels.Count + kegs.Count >= BarrelsMost) break;
                Vec at = ground.Center.Along(i * 5 % KegSpots * Math.PI * 2 / KegSpots, ground.R * KegRing);
                if (Free(hunt, at) && !kegs.Exists(k => Geo.Distance(k, at) < KegRoom * 2)) kegs.Add(at);
            }
            return kegs;
        }

        private static bool Free(Hunt hunt, Vec at)
        {
            if (hunt.InWater(at) || Geo.Distance(at, hunt.Map.Start) < KegRoom * 2 || Geo.Distance(at, hunt.Map.LizardStart) < KegRoom) return false;
            if (hunt.Rocks.Exists(r => Geo.Distance(r, at) < r.R + KegRoom) || hunt.Flowers.Exists(f => Geo.Distance(f, at) < KegRoom)) return false;
            return !hunt.Barrels.Exists(b => Geo.Distance(b, at) < KegRoom) && !Array.Exists(hunt.Map.Nests, n => Geo.Distance(n, at) < KegRoom);
        }
    }
}
