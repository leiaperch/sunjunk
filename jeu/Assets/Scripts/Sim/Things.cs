namespace Coop.Sim
{
    public enum SolidKind { Rock, Flower, Door, Barrel }

    public enum FlowerState { Up, Down, Rest }

    public class Solid : Body
    {
        public SolidKind Kind;
    }

    public sealed class Flower : Solid
    {
        public double Fall;
        public FlowerState State;
        public int Hits;
        public double T;
        /// <summary>Centre de l'ombre une fois la fleur rabattue.</summary>
        public Vec Shade;
    }

    /// <summary>Bidon solaire : trois coups et il saute, puis un autre prend sa place.</summary>
    public sealed class Barrel : Solid
    {
        public bool Gone;
        public int Hits;
        public double T;
    }

    /// <summary>Portière de Roz plantée dans le sable.</summary>
    public sealed class Door : Solid
    {
        public double Angle, Half, Depth, T, Duration, Shade;
        public Hero Owner;

        public double Front(Vec p) => (p.X - X) * System.Math.Cos(Angle) + (p.Z - Z) * System.Math.Sin(Angle);

        public double Side(Vec p) => -(p.X - X) * System.Math.Sin(Angle) + (p.Z - Z) * System.Math.Cos(Angle);
    }

    public sealed class Cactus : Body
    {
        public bool Used;
    }

    public sealed class Scrap : Body
    {
        /// <summary>Magpie, pour la ferraille qu'elle vient de lâcher. Nul pour celle de la piste.</summary>
        public Hero Owner;
        public bool Taken;
    }

    public sealed class Puddle : Body
    {
        public double T;
    }

    public sealed class Paint : Body
    {
        public double T, Duration, Heal;
        public bool Revives;
        public Hero Owner;
    }

    public sealed class Spit : Body
    {
        public Vec From;
        public double T, Flight;
        public bool Done;
    }

    public enum EventType
    {
        Stage, Burrow, Hit, Clang, Pop, Hurt, Down, Revive, Swing, Super, Blast, PaintSplash, Door, DoorHit,
        Fade, Bounce, Bet, Scrap, Cactus, FlowerHit, FlowerDown, Roar, Windup, Dash, Sweep, Spit, Splash,
        Blocked, Stun, Break, Dig, Under, Emerge, SunFull, BarrelHit, Boom, Bog, Wave, Round, Point,
        Gnaw, Deliver, Slam,
        /// <summary>Un champion prend un bricolage, puis chaque effet de bricolage.</summary>
        Tinker, Trick,
    }

    /// <summary>Ce qui vient de se passer, pour l'image et le son. Seuls les champs utiles au type sont remplis.</summary>
    public struct SimEvent
    {
        public EventType Type;
        public double X, Z, Amount, Angle, Radius;
        public Part Part;
        public AttackKind Attack;
        public HeroId Hero;
        public Stage Stage;
        /// <summary>Rang du héros concerné, ou nombre de rebonds.</summary>
        public int Index;
        /// <summary>Point faible touché, pari gagné ou bille perdue, selon le type.</summary>
        public bool Flag;
    }
}
