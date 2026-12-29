namespace Coop.Sim
{
    /// <summary>Nid : il ne bouge pas, lâche des bêtes et devient fragile à l'ombre d'une fleur.</summary>
    public sealed class Nest : Critter
    {
        private const double Bare = 0.9, Shaded = 1.8;

        public Nest(Hunt hunt, Vec at) : base(hunt, at, CritterKind.Nest)
        {
        }

        public override bool Weak => hunt.ShadeAt(this) != null;
        protected override double Softness => Weak ? Shaded : Bare;

        public override void Step(double dt)
        {
        }
    }
}
