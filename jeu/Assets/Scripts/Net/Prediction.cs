using System;
using Coop.Sim;

namespace Coop.Net
{
    /// <summary>
    /// Avance le champion local avec la règle de <see cref="Hero"/>. À chaque état reçu, repart de la position du
    /// serveur, rejoue les déplacements qu'il n'a pas encore vus et étale l'écart sur environ 0,15 s.
    /// </summary>
    internal sealed class Prediction
    {
        private const int Frames = 256, Inputs = 128;
        private const double Smoothing = 0.05, Snap = 4, UnknownLag = 0.1;

        private struct Frame
        {
            public double Time, Dt, Mx, Mz;
        }

        private readonly Hunt hunt;
        private readonly Hero hero;
        private readonly Frame[] frames = new Frame[Frames];
        private readonly double[] sentAt = new double[Inputs];
        private readonly uint[] sentNumber = new uint[Inputs];
        private double x, z, angle, offsetX, offsetZ, received;
        private Vec push;
        private int next;
        private bool started;

        public Prediction(Hunt hunt, Hero hero)
        {
            this.hunt = hunt;
            this.hero = hero;
        }

        public void Reset()
        {
            started = false;
            offsetX = offsetZ = 0;
            Array.Clear(frames, 0, Frames);
            Array.Clear(sentNumber, 0, Inputs);
        }

        public void Sent(uint number, double clock)
        {
            sentNumber[number % Inputs] = number;
            sentAt[number % Inputs] = clock;
        }

        public void Reconcile(SnapshotState s, double clock)
        {
            HeroData me = s.Heroes[hero.Index];
            double oldX = x, oldZ = z;
            received = clock;
            x = me.X;
            z = me.Z;
            angle = me.Angle;
            push = new Vec(me.PushX, me.PushZ);
            if (!me.Up || Over(s) || Held(s))
            {
                offsetX = offsetZ = 0;
                started = true;
                return;
            }
            bool known = s.Ack > 0 && sentNumber[s.Ack % Inputs] == s.Ack;
            Rewind(known ? sentAt[s.Ack % Inputs] + s.InputAge * Config.Step : clock - UnknownLag, me.Swing);
            if (started) Absorb(oldX - x, oldZ - z);
            started = true;
        }

        /// <summary>Avant et après une manche, le serveur ignore les ordres.</summary>
        private static bool Held(SnapshotState s) => s.HasVersus && s.Versus.Beat != (int)Beat.Fight;

        private static bool Over(SnapshotState s) => s.Stage == Stage.Won || s.Stage == Stage.Lost;

        private void Absorb(double dx, double dz)
        {
            offsetX += dx;
            offsetZ += dz;
            if (offsetX * offsetX + offsetZ * offsetZ > Snap * Snap) offsetX = offsetZ = 0;
        }

        private void Rewind(double since, double swing)
        {
            for (int i = 0; i < Frames; i++)
            {
                Frame f = frames[(next + i) % Frames];
                if (f.Time <= since || f.Dt <= 0) continue;
                Move(Math.Min(f.Dt, f.Time - since), f.Mx, f.Mz, swing);
            }
        }

        private void Move(double dt, double mx, double mz, double swing)
        {
            hero.X = x;
            hero.Z = z;
            hero.Angle = angle;
            hero.Swing = swing;
            hero.Push = push;
            hero.Move(dt, new Orders { Mx = mx, Mz = mz });
            x = hero.X;
            z = hero.Z;
            angle = hero.Angle;
            push = hero.Push;
        }

        /// <summary>Après l'interpolation : replace le champion local et lui rend ses réglages les plus récents.</summary>
        public void Step(SnapshotState s, double clock, double dt, in Orders orders)
        {
            HeroData me = s.Heroes[hero.Index];
            double age = clock - received;
            double shownSwing = hero.Swing;
            hero.Cooldown = Math.Max(0, me.Cooldown - age);
            hero.Super = me.Super;
            hero.Scrap = me.Scrap;
            hero.Under = Math.Max(0, me.Under - age);
            if (!me.Up || !hero.Up || hunt.Over || !started || Held(s)) return;
            frames[next] = new Frame { Time = clock, Dt = dt, Mx = orders.Mx, Mz = orders.Mz };
            next = (next + 1) % Frames;
            Move(dt, orders.Mx, orders.Mz, Math.Max(0, me.Swing - age));
            double keep = Math.Exp(-dt / Smoothing);
            offsetX *= keep;
            offsetZ *= keep;
            hero.X = x + offsetX;
            hero.Z = z + offsetZ;
            hero.Swing = shownSwing;
        }
    }
}
