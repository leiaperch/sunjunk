using System.Collections.Generic;
using Coop.Sim;

namespace Coop.Net
{
    /// <summary>
    /// La chasse vue par un téléphone. <see cref="Hunt"/> se lit comme une partie locale ; l'affichage vide
    /// <c>Hunt.Events</c> après chaque <see cref="Tick"/>.
    /// </summary>
    public sealed class Replica
    {
        public const double Delay = 0.1;
        private const double ResetGap = 0.5, ClockShare = 0.1;
        private const int Kept = 32, MaxPending = 1024;

        public readonly Hunt Hunt;
        public readonly int Number, Index;

        private readonly SnapshotState[] states = new SnapshotState[Kept];
        private SnapshotState spare = new SnapshotState();
        private readonly Queue<(uint Step, SimEvent Event)> events = new Queue<(uint, SimEvent)>();
        private readonly SnapshotApply apply;
        private readonly Prediction prediction;
        private int first, count;
        private double clock, offset, rendered;

        public Replica(StartInfo start)
        {
            Number = start.Hunt;
            Index = start.Index;
            Hunt = new Hunt(start.Line(), start.Index, gear: start.Gear, rules: start.Rules);
            // Les bêtes et les batteries du départ viennent du premier état reçu.
            Hunt.Critters.Clear();
            Hunt.Quest?.Cells.Clear();
            Hunt.Events.Clear();
            foreach (Hero hero in Hunt.Heroes) hero.IsBot = false;
            apply = new SnapshotApply(Hunt);
            prediction = new Prediction(Hunt, Hunt.Player);
            for (int i = 0; i < Kept; i++) states[i] = new SnapshotState();
        }

        /// <summary>Vrai dès qu'un premier état a été reçu.</summary>
        public bool Ready => count > 0;

        /// <summary>Instant affiché, en secondes de jeu.</summary>
        public double RenderTime => rendered;

        private SnapshotState At(int i) => states[(first + i) % Kept];

        private SnapshotState Newest => At(count - 1);

        private static double TimeOf(SnapshotState s) => s.Step * Config.Step;

        /// <summary>Oublie les états reçus, après une reprise.</summary>
        public void Resync()
        {
            first = count = 0;
            events.Clear();
            prediction.Reset();
        }

        /// <summary>Message Snapshot, octet de type déjà consommé.</summary>
        public void ReadSnapshot(WireReader r)
        {
            SnapshotCodec.Read(r, spare);
            if (count > 0 && spare.Step <= Newest.Step) return;
            if (count == Kept)
            {
                first = (first + 1) % Kept;
                count--;
            }
            int slot = (first + count) % Kept;
            (states[slot], spare) = (spare, states[slot]);
            count++;
            Sync(TimeOf(Newest) - clock);
            prediction.Reconcile(Newest, clock);
        }

        /// <summary>Message Events, octet de type déjà consommé.</summary>
        public void ReadEvents(WireReader r)
        {
            int n = r.Below(Limits.MaxEvents + 1);
            for (int i = 0; i < n; i++)
            {
                SimEvent e = Messages.ReadEvent(r, out uint step);
                if (Messages.Ranked(e.Type) && e.Index >= Hunt.Heroes.Count) throw new WireException("rang de héros");
                if (events.Count >= MaxPending) events.Dequeue();
                events.Enqueue((step, e));
            }
            r.End();
        }

        private void Sync(double sample)
        {
            double gap = sample - offset;
            if (count == 1 || gap > ResetGap || gap < -ResetGap)
            {
                offset = sample;
                rendered = 0;
            }
            else offset += gap * ClockShare;
        }

        /// <summary>Note qu'un Input vient de partir, pour situer la réponse du serveur.</summary>
        public void Sent(uint number) => prediction.Sent(number, clock);

        /// <param name="orders">Ordres du champion local, pour l'avancer sans attendre.</param>
        public void Tick(double dt, in Orders orders)
        {
            clock += dt;
            if (count == 0) return;
            double goal = System.Math.Min(clock + offset - Delay, TimeOf(Newest));
            rendered = System.Math.Max(rendered, goal);
            Interpolate();
            Replay();
            prediction.Step(Newest, clock, dt, orders);
        }

        private void Interpolate()
        {
            int i = count - 1;
            while (i > 0 && TimeOf(At(i)) > rendered) i--;
            SnapshotState a = At(i), b = At(System.Math.Min(i + 1, count - 1));
            double span = TimeOf(b) - TimeOf(a);
            double share = span <= 0 ? 0 : Geo.Clamp((rendered - TimeOf(a)) / span, 0, 1);
            apply.Apply(a, b, (float)share);
        }

        private void Replay()
        {
            while (events.Count > 0 && events.Peek().Step * Config.Step <= rendered + 1e-9)
                Hunt.Events.Add(events.Dequeue().Event);
        }
    }
}
