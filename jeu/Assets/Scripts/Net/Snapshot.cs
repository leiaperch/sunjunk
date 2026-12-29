using System;
using System.Collections.Generic;
using Coop.Sim;

namespace Coop.Net
{
    /// <summary>Relève un <see cref="Hunt"/>, et donne à chaque objet un numéro stable d'un relevé à l'autre.</summary>
    public sealed class SnapshotCapture
    {
        private Dictionary<Body, int> known = new Dictionary<Body, int>();
        private Dictionary<Body, int> seen = new Dictionary<Body, int>();
        private int next;

        public void Capture(Hunt hunt, SnapshotState s)
        {
            seen.Clear();
            s.Time = (float)hunt.Time;
            s.Stage = hunt.Stage;
            s.Wave = hunt.Wave;
            CaptureLog(hunt, s);
            s.HeroCount = Math.Min(hunt.Heroes.Count, s.Heroes.Length);
            for (int i = 0; i < s.HeroCount; i++) s.Heroes[i] = Of(hunt.Heroes[i]);
            s.Lizard = Of(hunt.Lizard);
            for (int i = 0; i < s.Doors.Length; i++) s.Doors[i] = Of(hunt.Doors[i]);
            s.HasVersus = hunt.Versus != null;
            if (s.HasVersus) s.Versus = Of(hunt.Versus);
            CaptureScenery(hunt, s);
            CaptureMoving(hunt, s);
            CaptureGround(hunt, s);
            CaptureQuest(hunt, s);
            (known, seen) = (seen, known);
        }

        private static void CaptureLog(Hunt hunt, SnapshotState s)
        {
            s.ScrapFound = hunt.ScrapFound;
            s.LogHorns = hunt.Log.Horns;
            s.LogStuns = hunt.Log.Stuns;
            s.LogShades = hunt.Log.Shades;
            s.LogDowns = hunt.Log.Downs;
            s.LogBogs = hunt.Log.Bogs;
            s.LogBooms = hunt.Log.Booms;
            s.LogCrushed = hunt.Log.Crushed;
            s.LogTail = hunt.Log.Tail;
            s.LogMachine = hunt.Log.Machine;
        }

        private const float AlmostFull = 0.999999f;

        /// <summary>Un super incomplet ne doit pas s'arrondir à 1, ce qui l'afficherait prêt.</summary>
        private static float Charge(Hero h) => h.Ready ? (float)h.Super : Math.Min((float)h.Super, AlmostFull);

        private static HeroData Of(Hero h) => new HeroData
        {
            X = (float)h.X, Z = (float)h.Z, Angle = (float)h.Angle, Hp = (float)h.Hp, Revive = (float)h.Revive, Safe = (float)h.Safe,
            Cooldown = (float)h.Cooldown, Swing = (float)h.Swing, Super = Charge(h), Dealt = (float)h.Dealt, Healed = (float)h.Healed,
            Speed = (float)h.Speed, PushX = (float)h.Push.X, PushZ = (float)h.Push.Z, Scrap = h.Scrap, Raised = h.Raised, Up = h.Up, IsBot = h.IsBot,
            Away = (float)h.Away, Under = (float)h.Under, Offer = (float)h.Offer, Tricks = h.Tricks,
        };

        private static VersusData Of(Versus v) => new VersusData
        {
            Beat = (int)v.Beat, Hold = (int)v.Hold, Round = v.Round, T = (float)v.T, RoundsA = v.Rounds[0], RoundsB = v.Rounds[1],
            DownsA = v.Downs[0], DownsB = v.Downs[1], ChargeA = (float)v.Charge[0], ChargeB = (float)v.Charge[1],
        };

        private static LizardData Of(Lizard l)
        {
            var d = new LizardData
            {
                X = (float)l.X, Z = (float)l.Z, Angle = (float)l.Angle, Hp = (float)l.Hp, T = (float)l.T, Moving = (float)l.Moving,
                TailDown = (float)l.TailDown, StunFor = (float)l.StunFor, Sun = (float)l.Sun, HornHp = (float)l.HornHp,
                TailHp = (float)l.TailHp, State = (int)l.State, HornsLeft = Math.Max(0, l.HornsLeft),
                Target = l.Target == null ? -1 : l.Target.Index, TailBroken = l.TailBroken, CoreShown = l.CoreShown,
            };
            LizardAttack a = l.Attack;
            if (a == null) return d;
            d.Attacking = true;
            d.Released = a.Released;
            d.Again = a.Again;
            d.Kind = (int)a.Kind;
            d.AttackT = (float)a.T;
            d.Windup = (float)a.Windup;
            d.AttackAngle = (float)a.Angle;
            d.Reach = (float)a.Reach;
            d.Half = (float)a.Half;
            d.Left = (float)a.Left;
            d.Radius = (float)a.Radius;
            d.Recover = (float)a.Recover;
            return d;
        }

        private static DoorData Of(Door d) => d == null ? default : new DoorData
        {
            Present = true, Owner = d.Owner.Index, X = (float)d.X, Z = (float)d.Z, Angle = (float)d.Angle, Half = (float)d.Half,
            Depth = (float)d.Depth, T = (float)d.T, Duration = (float)d.Duration, Shade = (float)d.Shade,
        };

        private static void CaptureScenery(Hunt hunt, SnapshotState s)
        {
            s.FlowerCount = Math.Min(hunt.Flowers.Count, SnapshotState.MaxFlowers);
            for (int i = 0; i < s.FlowerCount; i++)
            {
                Flower f = hunt.Flowers[i];
                s.Flowers[i] = new FlowerData { State = (int)f.State, Hits = f.Hits, T = (float)f.T };
            }
            s.BarrelCount = Math.Min(hunt.Barrels.Count, SnapshotState.MaxBarrels);
            for (int i = 0; i < s.BarrelCount; i++)
            {
                Barrel b = hunt.Barrels[i];
                s.Barrels[i] = new BarrelData { Gone = b.Gone, Hits = b.Hits, T = (float)b.T };
            }
            s.Cacti = 0;
            for (int i = 0; i < hunt.Cacti.Count && i < 16; i++)
                if (hunt.Cacti[i].Used) s.Cacti |= 1 << i;
        }

        private Item At(Body b) => new Item { Id = IdOf(b), X = (float)b.X, Z = (float)b.Z };

        private int IdOf(Body b)
        {
            if (!seen.TryGetValue(b, out int id) && !known.TryGetValue(b, out id)) id = next = (next + 1) & 0xffff;
            seen[b] = id;
            return id;
        }

        private void CaptureMoving(Hunt hunt, SnapshotState s)
        {
            s.Critters.Count = s.Marbles.Count = s.Spits.Count = 0;
            foreach (Critter c in hunt.Critters)
            {
                Item it = At(c);
                it.P = (float)c.Angle;
                it.Q = (float)c.Hp;
                it.V = (float)c.Bite;
                it.Tag = (c.Walking ? 1 : 0) | (int)c.Kind << 1;
                if (c is Boss boss)
                {
                    it.Owner = (int)boss.Mood;
                    it.W = (float)boss.T;
                    it.U = (float)boss.Span;
                }
                s.Critters.Add(it);
            }
            foreach (Marble m in hunt.Marbles)
            {
                Item it = At(m);
                it.P = (float)m.Vx;
                it.Q = (float)m.Vz;
                it.V = (float)m.R;
                it.Tag = (m.Bounces & 15) | (m.Lucky == null ? 0 : ((int)m.Lucky.Value + 1) << 4);
                it.Owner = m.Owner.Index;
                s.Marbles.Add(it);
            }
            foreach (Spit p in hunt.Spits)
            {
                Item it = At(p);
                it.P = (float)p.From.X;
                it.Q = (float)p.From.Z;
                it.V = (float)p.T;
                it.W = (float)p.Flight;
                s.Spits.Add(it);
            }
        }

        private void CaptureGround(Hunt hunt, SnapshotState s)
        {
            s.Puddles.Count = s.Paints.Count = s.Scraps.Count = 0;
            foreach (Puddle p in hunt.Puddles)
            {
                Item it = At(p);
                it.P = (float)p.T;
                it.Q = (float)p.R;
                s.Puddles.Add(it);
            }
            foreach (Paint p in hunt.Paints)
            {
                Item it = At(p);
                it.P = (float)p.T;
                it.Q = (float)p.R;
                it.V = (float)p.Duration;
                it.W = (float)p.Heal;
                it.Tag = p.Revives ? 1 : 0;
                it.Owner = p.Owner.Index;
                s.Paints.Add(it);
            }
            // Au-delà du plafond, les ferrailles les plus anciennes ne sont pas envoyées.
            for (int i = Math.Max(0, hunt.Scraps.Count - SnapshotState.MaxScraps); i < hunt.Scraps.Count; i++)
            {
                Item it = At(hunt.Scraps[i]);
                it.Owner = hunt.Scraps[i].Owner == null ? Hunt.MaxHeroes : hunt.Scraps[i].Owner.Index;
                s.Scraps.Add(it);
            }
        }

        private void CaptureQuest(Hunt hunt, SnapshotState s)
        {
            s.Blows.Count = s.Cells.Count = 0;
            foreach (Blow b in hunt.Blows)
            {
                Item it = At(b);
                it.P = (float)b.R;
                it.Q = (float)b.Angle;
                it.V = (float)b.Length;
                it.W = (float)b.T;
                it.U = (float)b.Windup;
                it.Tag = b.Wild ? 1 : 0;
                s.Blows.Add(it);
            }
            Quest q = hunt.Quest;
            s.HasQuest = q != null;
            if (q == null) return;
            s.Quest = new QuestData
            {
                Moving = q.Moving, Solid = q.Core != null, Count = q.Count, Hp = (float)q.Hp, Angle = (float)q.Angle, Progress = (float)q.Progress,
                X = q.Core == null ? 0 : (float)q.Core.X, Z = q.Core == null ? 0 : (float)q.Core.Z,
            };
            foreach (Cell c in q.Cells)
            {
                Item it = At(c);
                it.Tag = (int)(c.Done ? CellState.Done : c.Holder != null ? CellState.Held : c.Thief != null ? CellState.Stolen : CellState.Loose);
                it.Owner = c.Holder != null ? c.Holder.Index : c.Thief != null ? IdOf(c.Thief) : 0;
                s.Cells.Add(it);
            }
        }
    }
}
