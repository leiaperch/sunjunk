using System;

namespace Coop.Sim
{
    /// <summary>Coup annoncé au sol : un cercle, ou une bande quand Length n'est pas nul.</summary>
    public sealed class Blow : Body
    {
        public double T, Windup, Damage, Push, Angle, Length;
        /// <summary>Vrai si le coup touche aussi les petites bêtes.</summary>
        public bool Wild;
        public bool Done;
        public Critter Owner;
        /// <summary>Tête qui sort du sable quand le coup tombe.</summary>
        internal OstrichHead Pops;
        /// <summary>Bête qui sort du sable quand le coup tombe.</summary>
        internal CritterKind? Sprouts;

        public bool Lane => Length > 0;
        public double Ripeness => Geo.Clamp(T / Windup, 0, 1);

        public bool Covers(Vec p, double margin)
        {
            if (!Lane) return Geo.Distance(this, p) < R + margin;
            return Geo.Distance(p, Geo.ClosestOnSegment(p, this, Position.Along(Angle, Length))) < R + margin;
        }

        /// <summary>Direction la plus courte pour sortir de la zone.</summary>
        public double Escape(Vec p)
        {
            if (!Lane) return Geo.AngleTo(this, p);
            return Angle + (Geo.AngleGap(Angle, Geo.AngleTo(this, p)) >= 0 ? 1 : -1) * Math.PI / 2;
        }
    }
}
