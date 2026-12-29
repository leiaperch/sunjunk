using System;
using System.Collections.Generic;
using Coop.Sim;

namespace Coop.Net
{
    /// <summary>
    /// Recopie un état, ou un mélange de deux états, dans un <see cref="Hunt"/>. Chaque numéro garde le même objet,
    /// car l'affichage suit les objets par référence.
    /// </summary>
    public sealed class SnapshotApply
    {
        /// <summary>Au-delà de ce saut, en mètres, on n'interpole pas.</summary>
        private const float Jump = 4;

        private readonly Hunt hunt;
        private Pool<Critter> critters = new Pool<Critter>();
        private Pool<Marble> marbles = new Pool<Marble>();
        private Pool<Spit> spits = new Pool<Spit>();
        private Pool<Puddle> puddles = new Pool<Puddle>();
        private Pool<Paint> paints = new Pool<Paint>();
        private Pool<Scrap> scraps = new Pool<Scrap>();
        private Pool<Blow> blows = new Pool<Blow>();
        private Pool<Cell> cells = new Pool<Cell>();
        private SnapshotState to;
        private float k;

        public SnapshotApply(Hunt hunt) => this.hunt = hunt;

        public void Apply(SnapshotState state) => Apply(state, state, 0);

        /// <param name="share">Part du chemin de <paramref name="from"/> vers <paramref name="next"/>, de 0 à 1.</param>
        public void Apply(SnapshotState from, SnapshotState next, float share)
        {
            to = next;
            k = share;
            hunt.Time = Lerp(from.Time, next.Time);
            hunt.Restore(from.Stage);
            hunt.Wave = from.Wave;
            Log(from);
            for (int i = 0; i < hunt.Heroes.Count && i < from.HeroCount && i < next.HeroCount; i++) Hero(hunt.Heroes[i], from.Heroes[i], next.Heroes[i]);
            Lizard(hunt.Lizard, from.Lizard, next.Lizard);
            for (int i = 0; i < hunt.Doors.Length; i++) hunt.Doors[i] = Door(hunt.Doors[i], from.Doors[i], next.Doors[i]);
            Score(from, next);
            Scenery(from);
            Moving(from);
            Ground(from);
            Mission(from);
        }

        private float Lerp(float a, float b) => a + (b - a) * k;

        private double Turn(float a, float b) => a + Geo.AngleGap(a, b) * k;

        private static bool Near(float ax, float az, float bx, float bz) => (bx - ax) * (bx - ax) + (bz - az) * (bz - az) <= Jump * Jump;

        private void Log(SnapshotState s)
        {
            hunt.ScrapFound = s.ScrapFound;
            hunt.Log.Horns = s.LogHorns;
            hunt.Log.Stuns = s.LogStuns;
            hunt.Log.Shades = s.LogShades;
            hunt.Log.Downs = s.LogDowns;
            hunt.Log.Bogs = s.LogBogs;
            hunt.Log.Booms = s.LogBooms;
            hunt.Log.Crushed = s.LogCrushed;
            hunt.Log.Tail = s.LogTail;
            hunt.Log.Machine = s.LogMachine;
        }

        private void Hero(Hero h, in HeroData a, in HeroData next)
        {
            HeroData b = Near(a.X, a.Z, next.X, next.Z) && a.Up == next.Up ? next : a;
            h.X = Lerp(a.X, b.X);
            h.Z = Lerp(a.Z, b.Z);
            h.Angle = Turn(a.Angle, b.Angle);
            h.Hp = Lerp(a.Hp, b.Hp);
            h.Revive = Lerp(a.Revive, b.Revive);
            h.Speed = Lerp(a.Speed, b.Speed);
            h.Safe = a.Safe;
            h.Away = a.Away;
            h.Under = a.Under;
            h.Cooldown = a.Cooldown;
            h.Swing = a.Swing;
            h.Super = a.Super;
            h.Dealt = a.Dealt;
            h.Healed = a.Healed;
            h.Scrap = a.Scrap;
            h.Raised = a.Raised;
            h.Offer = a.Offer;
            h.Tricks = a.Tricks;
            h.Up = a.Up;
            h.IsBot = a.IsBot;
            h.Push = new Vec(a.PushX, a.PushZ);
        }

        private void Lizard(Lizard l, in LizardData a, in LizardData next)
        {
            LizardData b = Near(a.X, a.Z, next.X, next.Z) ? next : a;
            bool sameState = a.State == next.State;
            l.X = Lerp(a.X, b.X);
            l.Z = Lerp(a.Z, b.Z);
            l.Angle = Turn(a.Angle, b.Angle);
            l.Hp = Lerp(a.Hp, b.Hp);
            l.Sun = Lerp(a.Sun, b.Sun);
            l.Moving = Lerp(a.Moving, b.Moving);
            l.T = sameState && next.T >= a.T ? Lerp(a.T, next.T) : a.T;
            l.TailDown = a.TailDown;
            l.StunFor = a.StunFor;
            l.HornHp = a.HornHp;
            l.TailHp = a.TailHp;
            l.State = (LizardState)a.State;
            l.HornsLeft = a.HornsLeft;
            l.Target = a.Target >= 0 && a.Target < hunt.Heroes.Count ? hunt.Heroes[a.Target] : null;
            l.TailBroken = a.TailBroken;
            l.CoreShown = a.CoreShown;
            Attack(l, a, next);
        }

        private void Attack(Lizard l, in LizardData a, in LizardData b)
        {
            if (!a.Attacking)
            {
                l.Attack = null;
                return;
            }
            LizardAttack x = l.Attack;
            // Un nouvel objet à chaque nouvelle attaque : la marionnette s'en sert pour relancer l'animation.
            if (x == null || (int)x.Kind != a.Kind || x.Again != a.Again || x.Released && !a.Released) x = l.Attack = new LizardAttack();
            bool same = b.Attacking && a.Kind == b.Kind && a.Again == b.Again && a.Released == b.Released && b.AttackT >= a.AttackT;
            x.Kind = (AttackKind)a.Kind;
            x.Released = a.Released;
            x.Again = a.Again;
            x.T = same ? Lerp(a.AttackT, b.AttackT) : a.AttackT;
            x.Angle = same ? Turn(a.AttackAngle, b.AttackAngle) : a.AttackAngle;
            x.Left = same ? Lerp(a.Left, b.Left) : a.Left;
            x.Windup = a.Windup;
            x.Reach = a.Reach;
            x.Half = a.Half;
            x.Radius = a.Radius;
            x.Recover = a.Recover;
        }

        private Door Door(Door known, in DoorData a, in DoorData b)
        {
            if (!a.Present || a.Owner >= hunt.Heroes.Count)
                return null;
            Door d = known ?? new Door { Kind = SolidKind.Door };
            d.Owner = hunt.Heroes[a.Owner];
            d.X = a.X;
            d.Z = a.Z;
            d.Angle = a.Angle;
            d.Half = a.Half;
            d.Depth = a.Depth;
            d.T = b.Present && b.T >= a.T ? Lerp(a.T, b.T) : a.T;
            d.Duration = a.Duration;
            d.Shade = a.Shade;
            return d;
        }

        private void Scenery(SnapshotState s)
        {
            for (int i = 0; i < s.FlowerCount && i < hunt.Flowers.Count; i++)
            {
                Flower f = hunt.Flowers[i];
                f.State = (FlowerState)s.Flowers[i].State;
                f.Hits = s.Flowers[i].Hits;
                f.T = s.Flowers[i].T;
            }
            Barrels(s);
            for (int i = 0; i < hunt.Cacti.Count && i < 16; i++) hunt.Cacti[i].Used = (s.Cacti & 1 << i) != 0;
        }

        private void Barrels(SnapshotState s)
        {
            bool changed = false;
            for (int i = 0; i < s.BarrelCount && i < hunt.Barrels.Count; i++)
            {
                Barrel b = hunt.Barrels[i];
                changed |= b.Gone != s.Barrels[i].Gone;
                b.Gone = s.Barrels[i].Gone;
                b.Hits = s.Barrels[i].Hits;
                b.T = s.Barrels[i].T;
            }
            // Un bidon sauté ne fait plus obstacle, y compris pour la prédiction.
            if (changed) hunt.RefreshSolids();
        }

        /// <summary>Position interpolée ; renvoie l'état suivant de l'objet, ou le présent s'il n'y en a pas d'utilisable.</summary>
        private Item Place(Body body, in Item a, ItemList nextList)
        {
            int i = nextList.IndexOf(a.Id);
            Item b = i >= 0 && Near(a.X, a.Z, nextList.Items[i].X, nextList.Items[i].Z) ? nextList.Items[i] : a;
            body.X = Lerp(a.X, b.X);
            body.Z = Lerp(a.Z, b.Z);
            return b;
        }

        private void Moving(SnapshotState s)
        {
            critters.Begin(hunt.Critters);
            for (int i = 0; i < s.Critters.Count; i++)
            {
                Item a = s.Critters.Items[i];
                var kind = (CritterKind)(a.Tag >> 1);
                if (!critters.Take(a.Id, out Critter c) || c.Kind != kind) c = Make(kind, a);
                if (c == null) continue;
                critters.Keep(a.Id, c);
                Item b = Place(c, a, to.Critters);
                c.Angle = Turn(a.P, b.P);
                c.Hp = a.Q;
                c.Bite = b.V > 0 && a.V > 0 ? Lerp(a.V, b.V) : a.V;
                c.Walking = (a.Tag & 1) != 0;
                if (c is Boss boss)
                {
                    boss.T = b.Owner == a.Owner && b.W >= a.W ? Lerp(a.W, b.W) : a.W;
                    boss.Mood = (BossMood)a.Owner;
                    boss.Span = a.U;
                }
                else if (c is OstrichHead head) head.Stay(1);
                hunt.Critters.Add(c);
            }
            Fallen();
            Marbles(s);
            spits.Begin(hunt.Spits);
            for (int i = 0; i < s.Spits.Count; i++)
            {
                Item a = s.Spits.Items[i];
                if (!spits.Take(a.Id, out Spit p)) p = spits.Keep(a.Id, new Spit());
                Item b = Place(p, a, to.Spits);
                p.From = new Vec(a.P, a.Q);
                p.T = Lerp(a.V, b.V);
                p.Flight = a.W;
                hunt.Spits.Add(p);
            }
        }

        /// <summary>Un grand monstre absent de l'état est battu.</summary>
        private void Fallen()
        {
            if (hunt.Quest == null) return;
            foreach (Boss b in hunt.Quest.Bosses)
                if (!hunt.Critters.Contains(b)) b.Hp = 0;
        }

        /// <summary>Wagons déjà vus, pour leur donner un rang.</summary>
        private int cars;

        /// <summary>Le grand monstre et sa tête sont ceux de la mission ; nul si l'état parle d'un autre monstre.</summary>
        private Critter Make(CritterKind kind, in Item a)
        {
            if (kind == CritterKind.Wagon) return new Wagon(hunt, new Vec(a.X, a.Z), cars++);
            if (kind < CritterKind.Crab) return new Critter(hunt, new Vec(a.X, a.Z), kind);
            if (kind == CritterKind.Nest) return new Nest(hunt, new Vec(a.X, a.Z));
            CritterKind owner = kind == CritterKind.Head ? CritterKind.Ostrich : kind;
            Boss boss = hunt.Quest?.Bosses.Find(b => b.Kind == owner);
            return kind == CritterKind.Head ? (boss as Ostrich)?.Head : boss;
        }

        private void Score(SnapshotState from, SnapshotState next)
        {
            Versus v = hunt.Versus;
            if (v == null || !from.HasVersus) return;
            VersusData a = from.Versus, b = next.Versus;
            bool same = next.HasVersus && a.Beat == b.Beat && a.Round == b.Round && b.T >= a.T;
            v.Beat = (Beat)a.Beat;
            v.Hold = (Hold)a.Hold;
            v.Round = a.Round;
            v.T = same ? Lerp(a.T, b.T) : a.T;
            v.Rounds[0] = a.RoundsA;
            v.Rounds[1] = a.RoundsB;
            v.Downs[0] = a.DownsA;
            v.Downs[1] = a.DownsB;
            v.Charge[0] = same ? Lerp(a.ChargeA, b.ChargeA) : a.ChargeA;
            v.Charge[1] = same ? Lerp(a.ChargeB, b.ChargeB) : a.ChargeB;
        }

        private void Mission(SnapshotState s)
        {
            blows.Begin(hunt.Blows);
            for (int i = 0; i < s.Blows.Count; i++)
            {
                Item a = s.Blows.Items[i];
                if (!blows.Take(a.Id, out Blow x)) x = blows.Keep(a.Id, new Blow());
                Item b = Place(x, a, to.Blows);
                x.R = a.P;
                x.Angle = a.Q;
                x.Length = a.V;
                x.T = Lerp(a.W, b.W);
                x.Windup = a.U;
                x.Wild = a.Tag != 0;
                hunt.Blows.Add(x);
            }
            Quest q = hunt.Quest;
            if (q == null || !s.HasQuest) return;
            QuestData from = s.Quest, next = to.HasQuest ? to.Quest : from;
            q.Hp = Lerp(from.Hp, next.Hp);
            q.Progress = Lerp(from.Progress, next.Progress);
            q.Angle = Turn(from.Angle, next.Angle);
            q.Count = from.Count;
            q.Moving = from.Moving;
            if (q.Core != null) q.Core.MoveTo(new Vec(Lerp(from.X, next.X), Lerp(from.Z, next.Z)));
            Cells(q, s);
        }

        private void Cells(Quest q, SnapshotState s)
        {
            cells.Begin(q.Cells);
            for (int i = 0; i < s.Cells.Count; i++)
            {
                Item a = s.Cells.Items[i];
                if (!cells.Take(a.Id, out Cell c)) c = cells.Keep(a.Id, new Cell());
                Place(c, a, to.Cells);
                var state = (CellState)a.Tag;
                c.Done = state == CellState.Done;
                c.Holder = state == CellState.Held && a.Owner < hunt.Heroes.Count ? hunt.Heroes[a.Owner] : null;
                c.Thief = state == CellState.Stolen ? critters.Now(a.Owner) : null;
                q.Cells.Add(c);
            }
        }

        private void Marbles(SnapshotState s)
        {
            marbles.Begin(hunt.Marbles);
            for (int i = 0; i < s.Marbles.Count; i++)
            {
                Item a = s.Marbles.Items[i];
                if (!marbles.Take(a.Id, out Marble m)) m = marbles.Keep(a.Id, new Marble());
                Place(m, a, to.Marbles);
                m.Vx = a.P;
                m.Vz = a.Q;
                m.R = a.V;
                m.Bounces = a.Tag & 15;
                m.Lucky = a.Tag >> 4 == 0 ? (Part?)null : (Part)((a.Tag >> 4) - 1);
                m.Owner = a.Owner < hunt.Heroes.Count ? hunt.Heroes[a.Owner] : null;
                hunt.Marbles.Add(m);
            }
        }

        private void Ground(SnapshotState s)
        {
            puddles.Begin(hunt.Puddles);
            for (int i = 0; i < s.Puddles.Count; i++)
            {
                Item a = s.Puddles.Items[i];
                if (!puddles.Take(a.Id, out Puddle p)) p = puddles.Keep(a.Id, new Puddle());
                Item b = Place(p, a, to.Puddles);
                p.T = Lerp(a.P, b.P);
                p.R = a.Q;
                hunt.Puddles.Add(p);
            }
            paints.Begin(hunt.Paints);
            for (int i = 0; i < s.Paints.Count; i++)
            {
                Item a = s.Paints.Items[i];
                if (!paints.Take(a.Id, out Paint p)) p = paints.Keep(a.Id, new Paint());
                Item b = Place(p, a, to.Paints);
                p.T = Lerp(a.P, b.P);
                p.R = a.Q;
                p.Duration = a.V;
                p.Heal = a.W;
                p.Revives = a.Tag != 0;
                p.Owner = a.Owner < hunt.Heroes.Count ? hunt.Heroes[a.Owner] : null;
                hunt.Paints.Add(p);
            }
            Scraps(s);
        }

        private void Scraps(SnapshotState s)
        {
            scraps.Begin(hunt.Scraps);
            for (int i = 0; i < s.Scraps.Count; i++)
            {
                Item a = s.Scraps.Items[i];
                if (!scraps.Take(a.Id, out Scrap p)) p = scraps.Keep(a.Id, new Scrap());
                Place(p, a, to.Scraps);
                p.Owner = a.Owner < hunt.Heroes.Count ? hunt.Heroes[a.Owner] : null;
                hunt.Scraps.Add(p);
            }
        }

        /// <summary>Objets vivants par numéro, sans allocation une fois les dictionnaires remplis.</summary>
        private sealed class Pool<T> where T : Body
        {
            private Dictionary<int, T> last = new Dictionary<int, T>();
            private Dictionary<int, T> now = new Dictionary<int, T>();

            public void Begin(List<T> list)
            {
                list.Clear();
                (last, now) = (now, last);
                now.Clear();
            }

            public bool Take(int id, out T item)
            {
                if (!last.TryGetValue(id, out item)) return false;
                now[id] = item;
                return true;
            }

            public T Keep(int id, T item) => now[id] = item;

            public T Now(int id) => now.TryGetValue(id, out T item) ? item : null;
        }
    }
}
