using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    /// <summary>Batterie solaire à rapporter.</summary>
    public sealed class Cell : Body
    {
        public Hero Holder;
        public Critter Thief;
        public bool Done;

        public bool Loose => Holder == null && Thief == null && !Done;
    }

    /// <summary>Mission en cours : ce qu'il faut pousser, rapporter, garder ou battre.</summary>
    public sealed class Quest
    {
        public const int CellsNeeded = 14;
        /// <summary>Temps restant à tenir en Veille. Il s'arrête quand la borne est à l'ombre.</summary>
        public double HoldLeft => (1 - Progress) * HoldTime;

        public const double CarryPace = 0.8, PushRange = 5, HoldTime = 120;
        private const int CellsOut = 3, CellsMost = 4, HordeMax = 11, NestsMost = 5, BroodMax = 8, FirstSteps = 3, HerdStep = 5;
        private const double PushBase = 0.55, PushEach = 0.17, PushMend = 3, AmbushEvery = 10, AmbushAhead = 11, DropRange = 2.6, GrabRange = 1.3, CellEvery = 5.5, BroodEvery = 6;

        public readonly ModeId Mode;
        /// <summary>Tacot ou borne, nul dans un combat contre un grand monstre.</summary>
        public readonly Body Core;
        public readonly double MaxHp;
        public double Hp, Angle;
        /// <summary>Avancement, de 0 à 1.</summary>
        public double Progress;
        public int Count;
        public readonly List<Cell> Cells = new List<Cell>();
        /// <summary>Grands monstres de la mission, un ou deux, morts compris.</summary>
        public readonly List<Boss> Bosses = new List<Boss>();
        /// <summary>Grand monstre à battre en ce moment : le premier encore debout, nul hors de ces combats.</summary>
        public Boss Boss => Bosses.Find(b => b.Hp > 0) ?? (Bosses.Count > 0 ? Bosses[Bosses.Count - 1] : null);
        /// <summary>Nids de la mission, cassés compris.</summary>
        public readonly List<Nest> Nests = new List<Nest>();
        /// <summary>Vrai si le tacot roule ou si la borne tourne.</summary>
        public bool Moving;

        private readonly Hunt hunt;
        private readonly Vec[] road;
        private readonly List<Nest> emptied = new List<Nest>();
        private readonly double length;
        private double travelled, spawn = 2.5, sprout = CellEvery;
        private int ambushes, herd;

        public Quest(Hunt hunt)
        {
            this.hunt = hunt;
            Mode = hunt.Rules.Mode;
            Vec center = hunt.Map.First.Center;
            herd = hunt.Rules.Level > FirstSteps ? hunt.Rules.Level * HerdStep : 0;
            if (hunt.Rules.Boss)
            {
                Enlist(Mode, hunt.Map.LizardStart, hunt.Map.Nests[0]);
                if (hunt.Rules.Guest is ModeId guest) Enlist(guest, hunt.Map.Nests[2], hunt.Map.Nests[1]);
                return;
            }
            if (Mode == ModeId.Nests)
            {
                for (int i = 0; i < Math.Min(NestsMost, hunt.Map.Nests.Length); i++) Nests.Add(new Nest(hunt, hunt.Map.Nests[i]));
                hunt.Critters.AddRange(Nests);
                return;
            }
            Hp = MaxHp = Mode == ModeId.Convoy ? 520 : 620;
            Core = new Body { R = Mode == ModeId.Convoy ? 1.5 : 1.3 };
            Core.MoveTo(center);
            if (Mode == ModeId.Convoy)
            {
                road = Road(hunt.Map);
                for (int i = 1; i < road.Length; i++) length += Geo.Distance(road[i - 1], road[i]);
                Core.MoveTo(road[0]);
                Angle = Geo.AngleTo(road[0], road[1]);
            }
            if (Mode == ModeId.Harvest)
                for (int i = 0; i < CellsOut; i++) DropCell();
        }

        /// <summary>Fait entrer un grand monstre.</summary>
        /// <param name="open">Place de ceux qui marchent.</param>
        /// <param name="nest">Place de ceux qui se posent sous une fleur.</param>
        private void Enlist(ModeId mode, Vec open, Vec nest)
        {
            Boss boss = mode switch
            {
                ModeId.Crab => new Crab(hunt, open),
                ModeId.Ostrich => new Ostrich(hunt, nest),
                ModeId.Cat => new Cat(hunt, nest),
                ModeId.Caterpillar => new Caterpillar(hunt, open),
                ModeId.Octopus => new Octopus(hunt, nest),
                _ => new Mole(hunt, open),
            };
            Bosses.Add(boss);
            hunt.Critters.Add(boss);
            if (boss is Caterpillar convoy) hunt.Critters.AddRange(convoy.Wagons);
        }

        /// <summary>Bout de la piste du convoi.</summary>
        public Vec Goal => road[road.Length - 1];
        public double GoalAngle => Geo.AngleTo(road[road.Length - 2], road[road.Length - 1]);

        /// <summary>Cible des bêtes gourmandes.</summary>
        public Body Prey => Core == null || Mode == ModeId.Guard && Sheltered ? null : Core;
        /// <summary>Vrai si la borne est à l'ombre : intouchable, mais arrêtée.</summary>
        public bool Sheltered => Core != null && hunt.ShadeAt(Core) != null;

        private static Vec[] Road(Map map)
        {
            var stops = new Vec[map.Tunnel.Length + 2];
            stops[0] = map.Start.Along(Geo.AngleTo(map.Start, map.Tunnel[0]), 3);
            map.Tunnel.CopyTo(stops, 1);
            stops[stops.Length - 1] = map.Last.Center.Along(Geo.AngleTo(map.Tunnel[map.Tunnel.Length - 1], map.Last.Center), 6);
            return stops;
        }

        private Vec RoadAt(double d, out double angle)
        {
            angle = 0;
            for (int i = 1; i < road.Length; i++)
            {
                double leg = Geo.Distance(road[i - 1], road[i]);
                angle = Geo.AngleTo(road[i - 1], road[i]);
                if (d <= leg || i == road.Length - 1) return road[i - 1].Along(angle, Math.Min(d, leg));
                d -= leg;
            }
            return road[0];
        }

        public Cell CarriedBy(Hero hero) => Cells.Find(c => c.Holder == hero);

        public void Gnaw(double amount)
        {
            if (Core == null || Sheltered) return;
            Hp = Math.Max(0, Hp - amount);
            hunt.Emit(new SimEvent { Type = EventType.Gnaw, X = Core.X, Z = Core.Z, Amount = amount });
        }

        /// <summary>Fait avancer la mission et renvoie vrai si elle est gagnée, faux si elle est perdue, nul sinon.</summary>
        public bool? Step(double dt)
        {
            if (Boss != null)
            {
                double life = 0;
                foreach (Boss b in Bosses) life += b.Life;
                Progress = 1 - life / Bosses.Count;
                Escort(dt);
                if (Boss.Hp <= 0) return true;
            }
            else if (Mode == ModeId.Nests) Brood(dt);
            else if (Mode == ModeId.Convoy) Push(dt);
            else if (Mode == ModeId.Harvest) Gather(dt);
            else Hold(dt);
            if (Core != null && Hp <= 0 || !hunt.Heroes.Exists(h => h.Up) || hunt.Time > hunt.Rules.Limit) return false;
            return Boss == null && Progress >= 1 ? true : (bool?)null;
        }

        /// <summary>Petites bêtes qui accompagnent un grand monstre en colère.</summary>
        private void Escort(double dt)
        {
            spawn -= dt;
            if (spawn > 0 || Boss.Rage == 0 || hunt.Critters.FindAll(c => !c.Massive).Count > 2) return;
            spawn = 16;
            CritterKind kind = EscortKind();
            for (int i = 0; i <= Boss.Rage; i++) Send(hunt.Rules.Themed(i == 0 && Boss.Rage == 2 ? CritterKind.Lantern : kind, i), hunt.BurrowSpot(), false);
        }

        /// <summary>Les nids debout lâchent des bêtes, plus vite à mesure que les autres tombent. Un nid cassé libère les siennes.</summary>
        private void Brood(double dt)
        {
            Moving = true;
            double life = 0;
            foreach (Nest n in Nests) life += n.Life;
            Progress = 1 - life / Nests.Count;
            int broken = Nests.FindAll(n => n.Hp <= 0).Count;
            for (; Count < broken; Count++)
            {
                Nest fallen = Nests.Find(n => n.Hp <= 0 && !emptied.Contains(n));
                emptied.Add(fallen);
                hunt.Emit(new SimEvent { Type = EventType.Deliver, X = fallen.X, Z = fallen.Z, Index = Count + 1 });
                if (broken < Nests.Count) Pack(fallen, Troop(2));
            }
            spawn -= dt;
            if (spawn > 0) return;
            spawn = BroodEvery - 2 * Progress;
            List<Nest> alive = Nests.FindAll(n => n.Hp > 0);
            if (alive.Count == 0 || hunt.Critters.FindAll(c => !c.Massive).Count >= BroodMax * hunt.Rules.Power) return;
            Pack(alive[(int)(hunt.Rng.Next() * alive.Count)], Troop(2 + Progress * 1.5));
        }

        private CritterKind EscortKind() => Boss switch
        {
            Crab _ => CritterKind.Popper,
            Ostrich _ => CritterKind.Hopper,
            Octopus _ => CritterKind.Hopper,
            Mole _ => CritterKind.Shield,
            _ => CritterKind.Runner,
        };

        private void Push(double dt)
        {
            int near = 0;
            foreach (Hero h in hunt.Heroes)
            {
                if (!h.Up || Geo.Distance(h, Core) > PushRange) continue;
                near++;
                h.Mend(PushMend * dt, null);
            }
            bool jammed = hunt.Critters.Exists(c => c.Greedy && Geo.Distance(c, Core) < Core.R + c.R + 1);
            Moving = near > 0 && !jammed;
            if (!Moving) return;
            travelled += (PushBase + PushEach * near) * dt;
            Core.MoveTo(RoadAt(travelled, out double angle));
            Angle = Geo.TurnToward(Angle, angle, 1.5 * dt);
            Progress = Math.Min(1, travelled / length);
            if (travelled < (ambushes + 0.5) * AmbushEvery || Progress > 0.93) return;
            ambushes++;
            Vec ahead = RoadAt(travelled + AmbushAhead, out _);
            Pack(ahead, Troop(3 + ambushes / 2));
            if (ambushes % 3 == 0) Pack(RoadAt(Math.Max(0, travelled - AmbushAhead), out _), Troop(3));
        }

        /// <summary>Taille d'une troupe selon la force du niveau.</summary>
        private int Troop(double size) => (int)Math.Round(size * hunt.Rules.Power);

        private void Pack(Vec at, int size)
        {
            for (int i = 0; i < size; i++)
            {
                Vec spot = at.Along(hunt.Rng.Next() * Math.PI * 2, 1 + hunt.Rng.Next() * 3);
                Geo.Confine(ref spot, 1, hunt.Arena);
                Send(Pick(), spot, true);
            }
        }

        private static readonly CritterKind[] Herd =
        {
            CritterKind.Small, CritterKind.Runner, CritterKind.Hopper, CritterKind.Spitter, CritterKind.Runner, CritterKind.Small,
            CritterKind.Popper, CritterKind.Shield, CritterKind.Runner, CritterKind.Big, CritterKind.Small, CritterKind.Spitter,
            CritterKind.Small, CritterKind.Lantern,
        };

        private CritterKind Pick()
        {
            CritterKind kind = Herd[herd % Herd.Length];
            return hunt.Rules.Themed(kind, herd++);
        }

        private void Send(CritterKind kind, Vec at, bool greedy)
        {
            var c = new Critter(hunt, at, kind) { Greedy = greedy && Gnaws(kind) };
            hunt.Spawn(c);
            hunt.Emit(EventType.Burrow, at);
        }

        private static bool Gnaws(CritterKind kind) =>
            kind != CritterKind.Runner && kind != CritterKind.Spitter && kind != CritterKind.Lantern && kind != CritterKind.Hopper;

        private bool Due(double dt, double every)
        {
            spawn -= dt;
            if (spawn > 0) return false;
            spawn = every;
            return hunt.Critters.Count < HordeMax * hunt.Rules.Power;
        }

        private void Hold(double dt)
        {
            Moving = !Sheltered;
            if (Moving) Progress = Math.Min(1, Progress + dt / HoldTime);
            if (!Due(dt, 7.5 - 3 * Progress)) return;
            for (int i = 0; i < Troop(2 + (int)(Progress * 2.5)); i++) Send(Pick(), hunt.BurrowSpot(), true);
        }

        private void DropCell()
        {
            Region ground = hunt.Map.First;
            Vec at = ground.Center.Along(hunt.Rng.Next() * Math.PI * 2, 7 + hunt.Rng.Next() * (ground.R - 9));
            foreach (Solid s in hunt.Solids) Geo.PushOut(ref at, 1, s);
            Cells.Add(new Cell { X = at.X, Z = at.Z, R = 0.5 });
        }

        private void Gather(double dt)
        {
            Moving = true;
            foreach (Cell c in Cells)
            {
                if (c.Thief != null && c.Thief.Hp <= 0) c.Thief = null;
                if (c.Holder != null && !c.Holder.Up) c.Holder = null;
                if (c.Thief != null) c.MoveTo(c.Thief);
                if (c.Holder != null)
                {
                    c.MoveTo(c.Holder);
                    if (Geo.Distance(c, Core) < DropRange) Deliver(c);
                }
                else if (c.Loose) Grab(c);
            }
            Cells.RemoveAll(c => c.Done);
            sprout -= dt;
            if (Cells.Count == 0) sprout = Math.Min(sprout, 1);
            if (sprout <= 0)
            {
                sprout = CellEvery;
                if (Cells.Count < CellsMost) DropCell();
            }
            Progress = Math.Min(1, (double)Count / CellsNeeded);
            if (!Due(dt, 6.5 - 1.5 * Progress)) return;
            if (!hunt.Critters.Exists(c => c.Kind == CritterKind.Thief)) Send(CritterKind.Thief, hunt.BurrowSpot(), false);
            for (int i = 0; i < Troop(2 + (int)(Progress * 2)); i++) Send(Pick(), hunt.BurrowSpot(), false);
        }

        private void Grab(Cell c)
        {
            foreach (Hero h in hunt.Heroes)
            {
                if (!h.Up || Geo.Distance(h, c) > GrabRange || CarriedBy(h) != null) continue;
                c.Holder = h;
                hunt.Emit(EventType.Scrap, c);
                return;
            }
        }

        private void Deliver(Cell c)
        {
            c.Done = true;
            Count++;
            hunt.Emit(new SimEvent { Type = EventType.Deliver, X = Core.X, Z = Core.Z, Index = Count });
        }

        /// <summary>Chapardeur : attrape une batterie libre et l'emporte au bord. Faux s'il n'a rien à voler.</summary>
        internal bool Steal(Critter thief, double dt)
        {
            Cell held = Cells.Find(c => c.Thief == thief);
            Region ground = hunt.Map.First;
            if (held != null)
            {
                thief.Walk(Geo.AngleTo(ground.Center, thief), dt, 0.85);
                if (Geo.Distance(thief, ground.Center) > ground.R - 1)
                {
                    held.Done = true;
                    thief.Hp = 0;
                    hunt.Emit(EventType.Under, thief);
                }
                return true;
            }
            Cell goal = Bots.Closest(thief, Cells, c => c.Loose);
            if (goal == null) return false;
            thief.Walk(Geo.AngleTo(thief, goal), dt);
            if (Geo.Distance(thief, goal) < 0.9) goal.Thief = thief;
            thief.Settle();
            return true;
        }
    }
}
