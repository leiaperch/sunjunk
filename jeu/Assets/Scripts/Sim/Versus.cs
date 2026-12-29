using System;

namespace Coop.Sim
{
    public enum Beat { Ready, Fight, Outro }

    /// <summary>Qui tient la machine solaire.</summary>
    public enum Hold { Nobody, Left, Right, Contested, Shaded }

    /// <summary>Score d'un combat entre deux équipes. L'équipe 0 commence à gauche.</summary>
    public sealed class Versus
    {
        public const int Sides = 2, RoundsToWin = 2;
        public const double MachineRadius = 4.4;
        private const double ReadyTime = 2.6, OutroTime = 1.8, ChargeTime = 40, Overtime = 60;
        private const double SunAt = 30, SunDps = 4, SunRise = 0.8;

        public readonly double[] Charge = new double[Sides];
        public readonly int[] Rounds = new int[Sides];
        public readonly int[] Downs = new int[Sides];
        public int Round = 1;
        public Beat Beat = Beat.Ready;
        /// <summary>Durée du temps en cours : préparation, combat ou fin de manche.</summary>
        public double T;
        public Hold Hold;

        private readonly Hunt hunt;

        internal Versus(Hunt hunt) => this.hunt = hunt;

        public bool Duel => hunt.Rules.Mode == ModeId.Duel;
        public bool Fighting => Beat == Beat.Fight;
        /// <summary>Secondes avant que les champions puissent bouger.</summary>
        public double Countdown => Beat == Beat.Ready ? Math.Max(0, ReadyTime - T) : 0;
        /// <summary>Vrai quand le soleil brûle les duellistes.</summary>
        public bool Scorching => Duel && Beat == Beat.Fight && T > SunAt;
        /// <summary>Secondes avant que le soleil brûle, ou avant la fin du combat d'équipe.</summary>
        public double TimeLeft => Math.Max(0, Duel ? SunAt - (Beat == Beat.Fight ? T : 0) : hunt.Rules.Limit - hunt.Time);

        internal void Step(double dt)
        {
            T += dt;
            if (Beat == Beat.Ready)
            {
                if (T >= ReadyTime) Enter(Beat.Fight);
                return;
            }
            if (!Duel) StepMachine(dt);
            else if (Beat == Beat.Outro) StepOutro();
            else StepDuel(dt);
        }

        private void Enter(Beat beat)
        {
            Beat = beat;
            T = 0;
            if (beat != Beat.Outro) hunt.Emit(new SimEvent { Type = EventType.Round, Index = Round, Flag = beat == Beat.Fight });
        }

        private void StepDuel(double dt)
        {
            if (Scorching)
                foreach (Hero h in hunt.Heroes)
                    if (h.Up && hunt.ShadeAt(h) == null) h.Burn((SunDps + (T - SunAt) * SunRise) * dt);
            Hero left = hunt.Heroes[0], right = hunt.Heroes[1];
            if (left.Up && right.Up) return;
            if (left.Up || right.Up)
            {
                int winner = left.Up ? 0 : 1;
                Rounds[winner]++;
                hunt.Emit(new SimEvent { Type = EventType.Point, Index = winner });
            }
            Enter(Beat.Outro);
        }

        private void StepOutro()
        {
            if (T < OutroTime) return;
            for (int side = 0; side < Sides; side++)
                if (Rounds[side] >= RoundsToWin)
                {
                    hunt.EndVersus(side);
                    return;
                }
            Round = Rounds[0] + Rounds[1] + 1;
            hunt.ResetPlaces();
            Enter(Beat.Ready);
        }

        private void StepMachine(double dt)
        {
            Hold = Holder();
            if (Hold == Hold.Left || Hold == Hold.Right)
            {
                int side = Hold == Hold.Left ? 0 : 1;
                Charge[side] = Math.Min(1, Charge[side] + dt / ChargeTime);
                if (Charge[side] >= 1)
                {
                    hunt.EndVersus(side);
                    return;
                }
            }
            if (hunt.Time < hunt.Rules.Limit) return;
            bool settled = Math.Abs(Charge[0] - Charge[1]) > 0.001;
            if (settled) hunt.EndVersus(Charge[0] > Charge[1] ? 0 : 1);
            else if (hunt.Time > hunt.Rules.Limit + Overtime) hunt.EndVersus(Downs[1] > Downs[0] ? 0 : 1);
        }

        private Hold Holder()
        {
            Vec center = hunt.Map.First.Center;
            if (hunt.ShadeOver(center) != null) return Hold.Shaded;
            int left = 0, right = 0;
            foreach (Hero h in hunt.Heroes)
            {
                if (!h.Up || Geo.Distance(h, center) > MachineRadius) continue;
                if (h.Side == 0) left++;
                else right++;
            }
            return left > right ? Hold.Left : right > left ? Hold.Right : left > 0 ? Hold.Contested : Hold.Nobody;
        }
    }
}
