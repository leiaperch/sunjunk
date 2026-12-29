using System;

namespace Coop.UI
{
    internal enum Cue
    {
        Swing, Hit, HitWeak, Clang, Bounce1, Bounce2, Bounce3, Bounce4, Bounce5, FlowerHit, FlowerDown, SunFull, Windup, Dash, Sweep,
        Roar, Emerge, Stun, Break, Splash, Hurt, Down, Revive, BetWon, BetLost, Scrap, Cactus, Pop, Won, Lost, Meow, Bell, Honk, Whistle,
        /// <summary>Supers, dans l'ordre des champions.</summary>
        SuperRoz, SuperMagpie, SuperCarom, SuperDrip, SuperBumper, SuperLido, SuperGlare, SuperMizzle, Click,
    }

    /// <summary>Synthèse des sons du prototype en échantillons mono.</summary>
    internal static class SoundSynth
    {
        public const int Rate = 44100;
        private const double Floor = 0.0001, ChordStep = 0.09, ChordLength = 0.32, ChordVolume = 0.1;

        private enum Wave { Triangle, Square, Saw }

        private static float[] noise;

        public static float[] Render(Cue cue)
        {
            switch (cue)
            {
                case Cue.Swing: return Hiss(0.1, 1800, 0.05);
                case Cue.Hit: return Tone(240, 90, 0.12, 0.08);
                case Cue.HitWeak: return Tone(420, 160, 0.12, 0.15);
                case Cue.Clang: return Tone(1500, 1100, 0.09, 0.03, Wave.Square);
                case Cue.Bounce1: return Bounce(1);
                case Cue.Bounce2: return Bounce(2);
                case Cue.Bounce3: return Bounce(3);
                case Cue.Bounce4: return Bounce(4);
                case Cue.Bounce5: return Bounce(5);
                case Cue.FlowerHit: return Tone(320, 480, 0.14, 0.12);
                case Cue.FlowerDown: return Tone(520, 130, 0.5, 0.14);
                case Cue.SunFull: return Chord(660, 880);
                case Cue.Windup: return Tone(110, 180, 0.4, 0.06, Wave.Saw);
                case Cue.Dash: return Hiss(0.6, 700, 0.2);
                case Cue.Sweep: return Hiss(0.25, 1200, 0.18);
                case Cue.Roar: return Mix(Tone(180, 55, 0.9, 0.14, Wave.Saw), Hiss(0.8, 500, 0.16));
                case Cue.Emerge: return Mix(Tone(140, 45, 0.9, 0.14, Wave.Saw), Hiss(0.9, 600, 0.2));
                case Cue.Stun: return Mix(Hiss(0.35, 900, 0.24), Tone(200, 60, 0.4, 0.18));
                case Cue.Break: return Mix(Hiss(0.6, 5000, 0.24), Tone(900, 90, 0.5, 0.08, Wave.Square), Chord(523, 659, 784));
                case Cue.Splash: return Hiss(0.2, 900, 0.08);
                case Cue.Hurt: return Tone(200, 80, 0.2, 0.1, Wave.Saw);
                case Cue.Down: return Tone(300, 60, 0.6, 0.12);
                case Cue.Revive: return Chord(440, 660);
                case Cue.SuperRoz: return Mix(Glide(0.5, 0.1, 3, 2, 5, 880, 1180, 1050, 640), Hiss(0.5, 2600, 0.12), Delayed(Tone(150, 60, 0.3, 0.16), 0.42));
                case Cue.SuperMagpie: return Mix(Tone(110, 900, 0.24, 0.1, Wave.Saw), Delayed(Hiss(0.4, 5200, 0.22), 0.22), Delayed(Ring(690, 0.7), 0.22), Delayed(Ring(930, 0.6), 0.3), Delayed(Ring(540, 0.7), 0.38));
                case Cue.SuperCarom: return Mix(Ring(1480, 0.8), Tone(500, 1500, 0.35, 0.07), Delayed(Ring(1960, 0.7), 0.16));
                case Cue.SuperDrip: return Mix(Hiss(0.45, 1100, 0.24), Tone(520, 110, 0.3, 0.14), Delayed(Tone(180, 70, 0.18, 0.16), 0.5), Delayed(Chord(659, 880, 1318), 0.56));
                case Cue.SuperBumper: return Mix(Tone(190, 560, 0.16, 0.12), Delayed(Hiss(0.12, 7000, 0.3), 0.16), Delayed(Glide(1.15, 0.16, 5, 2, 4, 980, 1400, 820, 1240, 640, 980, 420, 230), 0.18), Delayed(Hiss(1.1, 4200, 0.1), 0.18), Delayed(Glide(0.3, 0.12, 2, 1.4, 1.6, 150, 190, 90), 1.34));
                case Cue.SuperLido: return Mix(Hiss(0.8, 1500, 0.2), Tone(320, 80, 0.5, 0.12));
                case Cue.SuperGlare: return Mix(Tone(260, 2300, 0.2, 0.09, Wave.Saw), Delayed(Hiss(0.5, 3600, 0.14), 0.14), Delayed(Chord(1046, 1318, 1568), 0.14));
                case Cue.SuperMizzle: return Mix(Tone(95, 38, 0.8, 0.16, Wave.Saw), Hiss(0.9, 800, 0.2), Delayed(Chord(784, 988, 1175, 1568), 0.3));
                case Cue.BetWon: return Chord(523, 784, 1046);
                case Cue.BetLost: return Tone(200, 120, 0.3, 0.12);
                case Cue.Scrap: return Tone(900, 1400, 0.07, 0.06);
                case Cue.Cactus: return Chord(587, 740);
                case Cue.Pop: return Tone(700, 200, 0.14, 0.12);
                case Cue.Won: return Chord(523, 659, 784, 1046);
                case Cue.Lost: return Chord(330, 262, 196);
                case Cue.Meow: return Glide(1.15, 0.13, 1.9, 0.62, 3.2, 330, 610, 700, 560, 390);
                case Cue.Bell: return Mix(Ring(1180, 0.9), Delayed(Ring(1180, 0.9), 0.17), Delayed(Ring(1570, 1.1), 0.36));
                case Cue.Honk: return Mix(Glide(0.3, 0.13, 2.4, 1.2, 1.2, 250, 330, 220), Delayed(Glide(0.45, 0.14, 2.6, 1.1, 1.1, 230, 360, 180), 0.32));
                case Cue.Whistle: return Mix(Glide(0.85, 0.06, 1.2, 1.2, 1, 620, 640, 640, 560), Glide(0.85, 0.05, 1.2, 1.2, 1, 780, 805, 805, 700), Hiss(0.7, 3200, 0.05));
                case Cue.Click: return Tone(660, 880, 0.05, 0.06);
                default: throw new ArgumentOutOfRangeException(nameof(cue));
            }
        }

        private static float[] Bounce(int count) => Tone(500 + count * 220, 700 + count * 220, 0.08, 0.08);

        private static double Envelope(double volume, double share) => volume * Math.Pow(Floor / volume, share);

        private static float[] Tone(double from, double to, double length, double volume, Wave wave = Wave.Triangle)
        {
            var data = new float[(int)(length * Rate)];
            double phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                double share = (double)i / data.Length;
                double p = phase - Math.Floor(phase);
                double v;
                if (wave == Wave.Square) v = p < 0.5 ? 1 : -1;
                else if (wave == Wave.Saw) v = p < 0.5 ? 2 * p : 2 * p - 2;
                else v = p < 0.25 ? 4 * p : p < 0.75 ? 2 - 4 * p : 4 * p - 4;
                data[i] = (float)(v * Envelope(volume, share));
                phase += from * Math.Pow(to / from, share) / Rate;
            }
            return data;
        }

        /// <summary>Voix : dent de scie qui suit une courbe de hauteurs, filtrée par une bouche qui s'ouvre puis se ferme.</summary>
        /// <param name="shut">Fréquence du filtre bouche fermée, en multiple de la hauteur.</param>
        /// <param name="end">Même mesure en fin de son.</param>
        /// <param name="open">Même mesure au milieu du son.</param>
        private static float[] Glide(double length, double volume, double shut, double end, double open, params double[] notes)
        {
            const double Resonance = 0.28, Attack = 0.05, Vibrato = 0.018, VibratoRate = 6.5;
            var data = new float[(int)(length * Rate)];
            double phase = 0, low = 0, band = 0;
            for (int i = 0; i < data.Length; i++)
            {
                double share = (double)i / data.Length, at = share * (notes.Length - 1);
                int k = Math.Min((int)at, notes.Length - 2);
                double f = at - k, s = f * f * (3 - 2 * f);
                double pitch = (notes[k] + (notes[k + 1] - notes[k]) * s) * (1 + Vibrato * Math.Sin(2 * Math.PI * VibratoRate * i / Rate));
                double mouth = share < 0.5 ? shut + (open - shut) * share * 2 : open + (end - open) * (share * 2 - 1);
                double g = 2 * Math.Sin(Math.PI * Math.Min(pitch * mouth, Rate / 7.0) / Rate);
                double saw = 2 * (phase - Math.Floor(phase)) - 1;
                low += g * band;
                band += g * (saw - low - Resonance * 2 * band);
                double envelope = Math.Min(1, i / (Attack * Rate)) * Math.Min(1, (1 - share) * 4);
                data[i] = (float)((low * 0.55 + band * 0.6) * volume * envelope);
                phase += pitch / Rate;
            }
            return data;
        }

        /// <summary>Cloche : partiels inharmoniques qui s'éteignent d'autant plus vite qu'ils sont aigus.</summary>
        private static float[] Ring(double note, double length)
        {
            const double Volume = 0.07;
            double[] partials = { 1, 2.01, 2.76, 4.07 }, levels = { 1, 0.55, 0.45, 0.25 };
            var data = new float[(int)(length * Rate)];
            for (int i = 0; i < data.Length; i++)
            {
                double t = (double)i / Rate, v = 0;
                for (int p = 0; p < partials.Length; p++) v += levels[p] * Math.Sin(2 * Math.PI * note * partials[p] * t) * Math.Exp(-t * (4 + 3 * p));
                data[i] = (float)(v * Volume * Math.Min(1, (length - t) * 20));
            }
            return data;
        }

        private static float[] Delayed(float[] part, double seconds)
        {
            var data = new float[part.Length + (int)(seconds * Rate)];
            Add(data, part, (int)(seconds * Rate));
            return data;
        }

        /// <summary>Bruit blanc, filtre passe-bas biquad (Q de 1 dB), puis enveloppe.</summary>
        private static float[] Hiss(double length, double cutoff, double volume)
        {
            if (noise == null)
            {
                var random = new Random(7);
                noise = new float[Rate];
                for (int i = 0; i < noise.Length; i++) noise[i] = (float)(random.NextDouble() * 2 - 1);
            }
            double w = 2 * Math.PI * cutoff / Rate;
            double alpha = Math.Sin(w) / (2 * Math.Pow(10, 1.0 / 20));
            double a0 = 1 + alpha, a1 = -2 * Math.Cos(w) / a0, a2 = (1 - alpha) / a0;
            double b1 = (1 - Math.Cos(w)) / a0, b0 = b1 / 2;
            var data = new float[(int)(length * Rate)];
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < data.Length; i++)
            {
                double x = noise[i % noise.Length];
                double y = b0 * x + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
                x2 = x1;
                x1 = x;
                y2 = y1;
                y1 = y;
                data[i] = (float)(y * Envelope(volume, (double)i / data.Length));
            }
            return data;
        }

        private static float[] Chord(params double[] notes)
        {
            var data = new float[(int)(((notes.Length - 1) * ChordStep + ChordLength) * Rate) + 1];
            for (int n = 0; n < notes.Length; n++)
                Add(data, Tone(notes[n], notes[n], ChordLength, ChordVolume), (int)(n * ChordStep * Rate));
            return data;
        }

        private static float[] Mix(params float[][] parts)
        {
            int length = 0;
            foreach (float[] part in parts) length = Math.Max(length, part.Length);
            var data = new float[length];
            foreach (float[] part in parts) Add(data, part, 0);
            return data;
        }

        private static void Add(float[] into, float[] part, int at)
        {
            for (int i = 0; i < part.Length && at + i < into.Length; i++) into[at + i] += part[i];
        }
    }
}
