using System;

namespace Coop.Sim
{
    public enum HeroId { Roz, Magpie, Carom, Drip, Bumper, Lido, Glare, Mizzle }

    public enum Role { Rempart, Casseur, Tireur, Reparateur }

    /// <summary>Coup normal. Les champs à zéro ne servent pas au champion concerné.</summary>
    public sealed class AttackSpec
    {
        public double Damage, Cooldown, Range, Half;
        /// <summary>Multiplie la vitesse de course tant que cette arme est en main.</summary>
        public double Stride = 1;
        public double PerScrap, Slow;
        public int MaxScrap;
        public double Growth = 1, Speed, Life, Radius;
        public int Bounces;

        public AttackSpec Copy() => (AttackSpec)MemberwiseClone();
    }

    public sealed class PaintSpec
    {
        public double Radius, Duration, Heal;
        public int Max;

        public PaintSpec Copy() => (PaintSpec)MemberwiseClone();
    }

    public sealed class SuperSpec
    {
        public string Name;
        public double Need, Duration, Half, Reach, Damage, PerScrap, Range, Radius, Heal;
        /// <summary>Bille du super de Carom.</summary>
        public AttackSpec Marble;
        /// <summary>Rayon de l'ombre autour de la portière plantée, 0 sans ombre.</summary>
        public double Shade;
        /// <summary>Durée du lézard sonné par la portière.</summary>
        public double DoorStun = Config.Lizard.StunDoor;
        /// <summary>Durée du monstre sonné par le super de Bumper bien gonflé.</summary>
        public double Stun;

        public SuperSpec Copy()
        {
            var copy = (SuperSpec)MemberwiseClone();
            copy.Marble = Marble?.Copy();
            return copy;
        }
    }

    public sealed class HeroSpec
    {
        public HeroId Id;
        public string Name;
        public Role Role;
        public double Hp, Speed, Radius, Threat;
        public double PickRange = 1.5, RestDelay = 4, ReviveSpeed = 1;
        /// <summary>Insensible au venin et à l'eau.</summary>
        public bool Boots;
        /// <summary>Frappe de loin : bille de Carom, rayon de Glare.</summary>
        public bool Ranged;
        /// <summary>Part des coups qui blesse vraiment ; le reste gonfle Bumper.</summary>
        public double Armor = 1;
        /// <summary>Part de force que garde le miroir de Glare à l'ombre, et chaleur gagnée à chaque touche.</summary>
        public double Dim = 1;
        public int HeatStep = 1;
        public AttackSpec Attack, Fists;
        public PaintSpec Paint;
        public SuperSpec Super;

        public HeroSpec Copy()
        {
            var copy = (HeroSpec)MemberwiseClone();
            copy.Attack = Attack.Copy();
            copy.Fists = Fists?.Copy();
            copy.Paint = Paint?.Copy();
            copy.Super = Super.Copy();
            return copy;
        }
    }

    /// <summary>Réglages repris du prototype web validé. Distances en mètres, durées en secondes.</summary>
    public static class Config
    {
        public const double Step = 1.0 / 60;

        public const double HuntLimit = 420, Arrival = 30, ChaseMax = 16;
        public const double StartLeaveAt = 0.74, FinalAt = 0.36;
        public const double ReviveTime = 3, ReviveRange = 2;

        public const int FlowerHits = 3;
        public const double FlowerFolded = 12, FlowerRest = 20, ShadeRadius = 5.4, ShadeDistance = 5.6, FlowerRadius = 0.9;

        public const double BotReaction = 0.42, BotCooldown = 1.55, BotFlowerPatience = 7;

        /// <summary>Part de sa vie qu'un héros récupère par seconde une fois au calme.</summary>
        public const double RestRate = 0.07;

        /// <summary>Allure dans une mare, et durée du lézard embourbé.</summary>
        public const double GlueStride = 0.5, WaterStride = 0.7, BogStun = 2.6;

        public const int BarrelHits = 3;
        public const double BarrelRadius = 0.7, BarrelRest = 24, BlastRadius = 4.4, BlastLizard = 900, BlastCritter = 380, BlastHero = 24;
        /// <summary>Dégâts d'une fleur qui tombe sur une bête.</summary>
        public const double FlowerCrush = 320;

        public const double ShooterWeak = 1.25, RepairRevive = 2.0 / 3;

        public static class Lizard
        {
            public const double Hp = 34000, Speed = 3.3, Turn = 2.3, ChargeTime = 6, DrainTime = 3;
            public const int Horns = 2;
            public const double HornHp = 1000, TailHp = 2000, Stun = 3, StunDoor = 4;
            public const double ChargeWindup = 1, ChargeAgain = 0.75, ChargeSpeed = 17, ChargeReach = 16;
            public const double ChargeHalf = 1.6, ChargeHalfFull = 2.1, ChargeDamage = 38;
            public const double SweepWindup = 0.8, SweepRadius = 6, SweepRadiusFull = 7, SweepHalf = 1.9, SweepDamage = 28, SweepDown = 2;
            public const double SpitWindup = 1, SpitFlight = 0.9, SpitRadius = 1.8, SpitDamage = 18, Puddle = 6, PuddleDps = 12;
        }

        /// <summary>Vie des grands monstres qui se partagent les missions avec le lézard.</summary>
        public static class Boss
        {
            public static double CrabHp = 17000, OstrichHp = 17000, CatHp = 12500, CaterpillarHp = 26000, WagonHp = 2900, OctopusHp = 10500, MoleHp = 5800, NestHp = 2600;
        }

        /// <summary>Combat entre champions. Les armes sont réglées contre le lézard, ces parts les ramènent à une vie de champion.</summary>
        public static class Versus
        {
            /// <summary>Part des dégâts d'une arme puis d'un super, dans l'ordre de <see cref="HeroId"/>.</summary>
            public static readonly double[] Strength = { 0.345, 0.21, 0.162, 0.32, 0.23, 0.24, 0.077, 0.22 }, TeamStrength = { 0.095, 0.072, 0.122, 0.135, 0.054, 0.062, 0.095, 0.06 }, SuperStrength = { 1, 0.1, 0.05, 0.1, 0.05, 0.035, 0.08, 0.1 };
            /// <summary>Allure de chacun, dans le même ordre : le corps à corps doit pouvoir rattraper un tireur.</summary>
            public static readonly double[] Pace = { 1.1, 1.05, 0.9, 0.98, 1.08, 1.05, 0.88, 0.98 };
            public static double SuperGain = 1.8, Heal = 0.4, TeamHeal = 0.06, Respawn = 7;
            public const double DoorDamage = 40, DoorReach = 3.4, DoorPush = 14;
        }

        /// <summary>Allure de Lido sous le sable, air qu'il faut à Bumper pour sonner un monstre, temps que garde sa chaleur le rayon de Glare.</summary>
        public const double DiveStride = 1.7, HeatHold = 0.7;
        public const int StunAir = 3, HeatPerHit = 4;
        /// <summary>Le nuage de Mizzle : écart derrière elle, vitesse, temps passé sur la cible.</summary>
        public const double CloudHeel = 1.3, CloudSpeed = 11, CloudStay = 0.9;

        private static readonly HeroSpec[] Heroes =
        {
            new HeroSpec
            {
                Id = HeroId.Roz, Name = "Roz", Role = Role.Rempart, Hp = 175, Speed = 4.9, Radius = 0.75, Threat = 2.6,
                Attack = new AttackSpec { Damage = 60, Cooldown = 0.9, Range = 2.7, Half = 1 },
                Fists = new AttackSpec { Damage = 42, Cooldown = 0.5, Range = 2.2, Half = 0.8, Stride = 1.22 },
                Super = new SuperSpec { Name = "Frein à main", Need = 1000, Duration = 5, Half = 1.7, Reach = 4 },
            },
            new HeroSpec
            {
                Id = HeroId.Magpie, Name = "Magpie", Role = Role.Casseur, Hp = 115, Speed = 5.3, Radius = 0.5, Threat = 1,
                Attack = new AttackSpec { Damage = 56, PerScrap = 17, Cooldown = 0.72, Slow = 0.1, Range = 3, Half = 1.2, MaxScrap = 5 },
                Super = new SuperSpec { Name = "Grand débarras", Need = 1700, Damage = 90, PerScrap = 115, Range = 5, Half = 0.8 },
            },
            new HeroSpec
            {
                Id = HeroId.Carom, Name = "Carom", Role = Role.Tireur, Ranged = true, Hp = 95, Speed = 5.4, Radius = 0.5, Threat = 0.9,
                Attack = new AttackSpec { Damage = 58, Growth = 1.5, Bounces = 3, Cooldown = 0.8, Speed = 24, Life = 1.5, Radius = 0.28 },
                Super = new SuperSpec
                {
                    Name = "Quitte ou double", Need = 1500,
                    Marble = new AttackSpec { Damage = 620, Bounces = 4, Speed = 21, Life = 2.4, Radius = 0.55 },
                },
            },
            new HeroSpec
            {
                Id = HeroId.Drip, Name = "Drip", Role = Role.Reparateur, Hp = 105, Speed = 5.4, Radius = 0.5, Threat = 0.8,
                Attack = new AttackSpec { Damage = 38, Cooldown = 0.68, Range = 4.6, Half = 0.5 },
                Paint = new PaintSpec { Radius = 1.7, Duration = 6, Heal = 13, Max = 7 },
                Super = new SuperSpec { Name = "Chef-d'œuvre", Need = 800, Radius = 4.6, Reach = 6, Duration = 6, Heal = 32 },
            },
            new HeroSpec
            {
                Id = HeroId.Bumper, Name = "Bumper", Role = Role.Rempart, Hp = 162, Speed = 5.1, Radius = 0.65, Threat = 2.6, Armor = 0.7,
                Attack = new AttackSpec { Damage = 46, PerScrap = 60, MaxScrap = 5, Cooldown = 0.7, Range = 2.5, Half = 1.1 },
                Super = new SuperSpec { Name = "Mille excuses", Need = 1300, Damage = 140, PerScrap = 80, Radius = 4.6, Stun = 2.6 },
            },
            new HeroSpec
            {
                Id = HeroId.Lido, Name = "Lido", Role = Role.Casseur, Hp = 115, Speed = 5.4, Radius = 0.55, Threat = 1,
                Attack = new AttackSpec { Damage = 82, Cooldown = 0.7, Range = 2.9, Half = 1.1 },
                Super = new SuperSpec { Name = "Plongeon", Need = 1500, Damage = 560, Radius = 3.4, Duration = 2.2 },
            },
            new HeroSpec
            {
                Id = HeroId.Glare, Name = "Glare", Role = Role.Tireur, Ranged = true, Hp = 95, Speed = 5.2, Radius = 0.5, Threat = 0.9, Dim = 0.5,
                Attack = new AttackSpec { Damage = 9, PerScrap = 1.4, MaxScrap = 10, Cooldown = 0.2, Range = 11, Radius = 0.3 },
                Super = new SuperSpec { Name = "Coup de soleil", Need = 1400, Damage = 460, Range = 16, Radius = 1.2 },
            },
            new HeroSpec
            {
                Id = HeroId.Mizzle, Name = "Mizzle", Role = Role.Reparateur, Hp = 105, Speed = 5.4, Radius = 0.5, Threat = 0.8,
                Attack = new AttackSpec { Damage = 42, Cooldown = 0.72, Range = 4.8, Half = 0.45 },
                Paint = new PaintSpec { Radius = 3, Duration = 0.6, Heal = 8, Max = 1 },
                Super = new SuperSpec { Name = "Gros grain", Need = 800, Radius = 4.2, Reach = 8, Duration = 6.5, Heal = 24, Shade = 4.2 },
            },
        };

        public static readonly int HeroCount = Heroes.Length;
        /// <summary>Champions qui ont un corps, et qu'on peut donc choisir.</summary>
        public const int Playable = 8;

        public static HeroSpec Hero(HeroId id) => Heroes[(int)id];
    }
}
