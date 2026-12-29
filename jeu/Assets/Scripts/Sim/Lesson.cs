using System;

namespace Coop.Sim
{
    public enum LessonStep { Walk, Strike, Sun, Flower, Shade, Super, Finish }

    /// <summary>Partie guidée : un geste à la fois, contre un lézard qui n'attaque pas.</summary>
    public sealed class Lesson
    {
        public static readonly int StepCount = Enum.GetValues(typeof(LessonStep)).Length;
        /// <summary>Coups contre l'armure avant de passer à la fleur.</summary>
        public const int SunHits = 3;
        private const double PraiseTime = 1.4, SunTime = 1.6, SpotRadius = 1.7, HornHp = 400;
        private const double HeroFloor = 0.5, SuperCap = 0.9, LizardFloor = 0.4, LastLife = 0.08, FollowFar = 5, FollowShare = 0.7;
        private static readonly Vec Spot = new Vec(-9, -2.5);
        private static readonly Vec[] Dens = { new Vec(-5.5, -7), new Vec(-3.6, -1) };

        private readonly Hunt hunt;
        private readonly Hero hero;
        private readonly Body spot = new Solid { X = Spot.X, Z = Spot.Z, R = SpotRadius };
        private double praise, since, last;

        public Lesson(Hunt hunt)
        {
            this.hunt = hunt;
            hero = hunt.Heroes[0];
            Flower = hunt.Flowers[0];
            Lizard lizard = hunt.Lizard;
            lizard.Calm = true;
            lizard.HornHp = HornHp;
            lizard.MoveTo(Flower.Shade);
            lizard.Enter(LizardState.Under);
        }

        public LessonStep Step { get; private set; } = LessonStep.Walk;
        /// <summary>Vrai juste après une étape réussie, avant la consigne suivante.</summary>
        public bool Praising => praise > 0;
        public Flower Flower { get; }
        /// <summary>Vrai dès que le lézard est sorti du sable.</summary>
        public bool Met => Step >= LessonStep.Sun;
        /// <summary>Coups portés au lézard en plein soleil.</summary>
        public int Hits { get; private set; }
        /// <summary>Vrai tant que la fleur passe avant le lézard dans la visée.</summary>
        public bool AimsFlower => Step == LessonStep.Flower && Flower.State == FlowerState.Up;

        /// <summary>Ce que la consigne désigne, nul entre deux étapes.</summary>
        public Body Target
        {
            get
            {
                if (Praising) return null;
                switch (Step)
                {
                    case LessonStep.Walk: return spot;
                    case LessonStep.Strike: return Nearest();
                    case LessonStep.Flower: return Flower;
                    default: return hunt.Lizard.State == LizardState.Dead ? null : hunt.Lizard.WeakSpot();
                }
            }
        }

        /// <summary>Avance d'un pas. Renvoie vrai quand le lézard est à terre.</summary>
        internal bool Tick(double dt)
        {
            Shield();
            if (Praising)
            {
                praise -= dt;
                if (!Praising) Begin(Step + 1);
                return false;
            }
            since += dt;
            if (!Reached()) return false;
            if (Step == LessonStep.Finish) return true;
            praise = PraiseTime;
            return false;
        }

        private bool Reached()
        {
            Lizard lizard = hunt.Lizard;
            switch (Step)
            {
                case LessonStep.Walk: return Geo.Distance(hero, spot) < spot.R;
                case LessonStep.Strike: return hunt.Critters.Count == 0;
                case LessonStep.Sun:
                    if (lizard.Hp < last) Hits++;
                    last = lizard.Hp;
                    return Hits >= SunHits && since > SunTime;
                case LessonStep.Flower: return Flower.State == FlowerState.Down;
                case LessonStep.Shade: return lizard.HornsLeft < Config.Lizard.Horns;
                case LessonStep.Super: return !hero.Ready;
                default: return lizard.Hp <= 0;
            }
        }

        private void Begin(LessonStep step)
        {
            Step = step;
            since = 0;
            Lizard lizard = hunt.Lizard;
            switch (step)
            {
                case LessonStep.Strike:
                    foreach (Vec den in Dens)
                    {
                        hunt.Spawn(new Critter(hunt, den));
                        hunt.Emit(EventType.Burrow, den);
                    }
                    break;
                case LessonStep.Sun:
                    lizard.Angle = Geo.AngleTo(lizard, hero);
                    lizard.Enter(LizardState.Emerge);
                    last = lizard.Hp;
                    hunt.Emit(EventType.Emerge, lizard);
                    hunt.Emit(EventType.Roar, lizard);
                    break;
                case LessonStep.Super: hero.Super = 1; break;
                case LessonStep.Finish: lizard.Hp = Math.Min(lizard.Hp, lizard.MaxHp * LastLife); break;
            }
        }

        /// <summary>Garde le champion debout, le lézard en vie et la fleur en place jusqu'à l'étape qui en a besoin.</summary>
        private void Shield()
        {
            if (!hero.Up) hero.Rise();
            hero.Hp = Math.Max(hero.Hp, hero.MaxHp * HeroFloor);
            Lizard lizard = hunt.Lizard;
            if (Step < LessonStep.Super) hero.Super = Math.Min(hero.Super, SuperCap);
            if (Step < LessonStep.Finish) lizard.Hp = Math.Max(lizard.Hp, lizard.MaxHp * LizardFloor);
            if (Step < LessonStep.Shade) lizard.HornsLeft = Config.Lizard.Horns;
            if (Step < LessonStep.Flower || Step == LessonStep.Flower && since <= 0) Flower.Hits = 0;
            if (Flower.State == FlowerState.Down) Flower.T = 0;
        }

        /// <summary>Ordres d'un joueur qui suit la consigne, pour les tests et les captures.</summary>
        public Orders Follow()
        {
            var orders = new Orders();
            Body goal = Target;
            if (goal == null) return orders;
            double reach = hero.Spec.Ranged ? FollowFar : hero.Weapon.Range * FollowShare;
            double stop = Step == LessonStep.Walk ? 0 : goal.R + reach;
            if (Geo.Distance(hero, goal) > stop)
            {
                double angle = Geo.AngleTo(hero, goal);
                orders.Mx = Math.Cos(angle);
                orders.Mz = Math.Sin(angle);
            }
            else if (Step == LessonStep.Super) orders.Special = true;
            else orders.Fire = true;
            return orders;
        }

        private Critter Nearest()
        {
            Critter best = null;
            foreach (Critter c in hunt.Critters)
                if (best == null || Geo.Distance(hero, c) < Geo.Distance(hero, best)) best = c;
            return best;
        }
    }
}
