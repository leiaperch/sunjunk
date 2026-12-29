using System;
using System.Collections.Generic;

namespace Coop.Sim
{
    public enum Stage { Arrival, First, Chase, Ruins, Final, Won, Lost, Swarm, Versus, Quest }

    public struct Loot
    {
        public int Horns, Tail, Machine, Scrap, Nuts;
    }

    /// <summary>Bilan de la partie, pour l'écran de fin et l'équilibrage.</summary>
    public sealed class HuntLog
    {
        public int Horns, Stuns, Shades, Downs, Bogs, Booms, Crushed;
        public bool Tail, Machine;
    }

    /// <summary>Une partie complète. L'affichage lit l'état et vide <see cref="Events"/>.</summary>
    public sealed class Hunt
    {
        public const int TeamSize = 3, MaxHeroes = TeamSize * Sim.Versus.Sides;
        private const double CactusHeal = 45, CactusRange = 1.7;
        private static readonly Vec[] TeamOffsets = { new Vec(0, 0), new Vec(-1.6, -2.4), new Vec(-1.6, 2.4) };
        internal const double SwarmBite = 0.8;
        private const double WaveRest = 3, WaveMend = 0.55, SwarmPaint = 0.5, BurrowGap = 5;
        private readonly Region[] firstZone, lastZone, chaseWalk, lastWalk;

        public readonly Rng Rng;
        public readonly List<SimEvent> Events = new List<SimEvent>();
        public readonly Rules Rules;
        public readonly Map Map;
        public readonly List<Barrel> Barrels = new List<Barrel>();
        public readonly List<Solid> Rocks = new List<Solid>();
        public readonly List<Flower> Flowers = new List<Flower>();
        public readonly List<Solid> Solids = new List<Solid>();
        public readonly List<Cactus> Cacti = new List<Cactus>();
        public readonly List<Scrap> Scraps = new List<Scrap>();
        public readonly List<Marble> Marbles = new List<Marble>();
        public readonly List<Spit> Spits = new List<Spit>();
        public readonly List<Puddle> Puddles = new List<Puddle>();
        public readonly List<Paint> Paints = new List<Paint>();
        public readonly List<Critter> Critters = new List<Critter>();
        /// <summary>Coups annoncés au sol.</summary>
        public readonly List<Blow> Blows = new List<Blow>();
        public readonly List<Hero> Heroes = new List<Hero>();
        public readonly Lizard Lizard;
        public readonly HuntLog Log = new HuntLog();
        /// <summary>Portière plantée de chaque équipe, ou nul.</summary>
        public readonly Door[] Doors = new Door[Sim.Versus.Sides];
        /// <summary>Score du combat entre équipes, nul dans les autres modes.</summary>
        public readonly Versus Versus;
        /// <summary>Mission en cours, nulle dans les autres modes.</summary>
        public readonly Quest Quest;
        /// <summary>Partie guidée, nulle ailleurs.</summary>
        public readonly Lesson Lesson;
        public double Time;
        public int ScrapFound;

        private readonly Orders[] solo = new Orders[MaxHeroes];
        private readonly Climate climate;
        private int nextWave;
        private double waveRest;
        private int offers;
        private readonly List<Marble> twins = new List<Marble>();

        /// <param name="rules">Arène et mode, la chasse dans les dunes par défaut.</param>
        /// <param name="player">Rang du héros joué, ou -1 pour laisser jouer les bots.</param>
        public Hunt(IReadOnlyList<HeroId> team, int player = 0, uint seed = 1, double hp = Config.Lizard.Hp, IReadOnlyList<Gear> gear = null, Rules rules = null)
        {
            Rules = rules ?? new Rules();
            Map = Map.Of(Rules);
            Rng = new Rng(seed);
            firstZone = new[] { Map.First };
            lastZone = new[] { Map.Last };
            chaseWalk = new[] { Map.First, Map.Track, Map.Last };
            lastWalk = new[] { Map.Last, Map.Track };
            Arena = firstZone;
            foreach (double[] r in Map.Rocks) Rocks.Add(new Solid { X = r[0], Z = r[1], R = r[2], Kind = SolidKind.Rock });
            foreach (double[] f in Map.Flowers)
                Flowers.Add(new Flower
                {
                    X = f[0], Z = f[1], R = Config.FlowerRadius, Kind = SolidKind.Flower, Fall = f[2],
                    Shade = new Vec(f[0], f[1]).Along(f[2], Config.ShadeDistance),
                });
            foreach (Vec b in Map.Barrels) AddBarrel(b);
            if (Rules.Hazard == Hazard.Kegs)
                foreach (Vec b in Climate.Kegs(this)) AddBarrel(b);
            climate = new Climate(this);
            RefreshSolids();
            foreach (Vec c in Map.Cacti) Cacti.Add(new Cactus { X = c.X, Z = c.Z });
            foreach (Vec s in Map.Scraps) Scraps.Add(new Scrap { X = s.X, Z = s.Z });
            for (int i = 0; i < team.Count; i++)
                Heroes.Add(new Hero(this, team[i], StartOf(i), i != player, i, gear == null || Rules.Versus ? Gear.None : gear[i]));
            Player = player >= 0 && player < Heroes.Count ? Heroes[player] : null;
            Lizard = new Lizard(this, Map.LizardStart, Math.PI * 0.85, hp * Rules.Toughness);
            if (Rules.Lesson)
            {
                Lesson = new Lesson(this);
                Stage = Stage.First;
            }
            else if (Foe) NextWave();
            else
            {
                Lizard.Enter(LizardState.Under);
                Stage = Rules.Versus ? Stage.Versus : Rules.Quest ? Stage.Quest : Stage.Swarm;
                waveRest = WaveRest;
                if (Rules.Versus) Versus = new Versus(this);
                if (Rules.Mode == ModeId.Convoy) Arena = chaseWalk;
                if (Rules.Quest) Quest = new Quest(this);
            }
        }

        private void AddBarrel(Vec at) => Barrels.Add(new Barrel { X = at.X, Z = at.Z, R = Config.BarrelRadius, Kind = SolidKind.Barrel });

        /// <summary>Place de départ d'un héros. L'équipe de droite est l'image de celle de gauche par rapport au centre.</summary>
        private Vec StartOf(int index)
        {
            int side = Rules.Versus ? index / Rules.SideSize : 0;
            Vec offset = TeamOffsets[index - side * Rules.SideSize];
            int turn = side == 0 ? 1 : -1;
            return new Vec((Map.Start.X + offset.X) * turn, (Map.Start.Z + offset.Z) * turn);
        }

        /// <summary>Remet les champions et le décor en place pour la manche suivante.</summary>
        internal void ResetPlaces()
        {
            Array.Clear(Doors, 0, Doors.Length);
            Marbles.Clear();
            Paints.Clear();
            Scraps.Clear();
            foreach (Hero h in Heroes) h.Return(StartOf(h.Index));
            foreach (Flower f in Flowers)
            {
                f.State = FlowerState.Up;
                f.T = 0;
                f.Hits = 0;
            }
            foreach (Cactus c in Cacti) c.Used = false;
        }

        internal void SendHome(Hero hero) => hero.Return(StartOf(hero.Index));

        /// <summary>Termine le combat entre équipes. La victoire de l'équipe 0 s'écrit Won, celle de l'équipe 1 Lost.</summary>
        internal void EndVersus(int winner) => SetStage(winner == 0 ? Stage.Won : Stage.Lost);

        /// <summary>Vrai si la partie finie est gagnée pour ce héros.</summary>
        public bool WonBy(Hero hero) => Stage == (hero != null && hero.Side == 1 ? Stage.Lost : Stage.Won);

        public Stage Stage { get; private set; } = Stage.Arrival;
        public Hero Player { get; }
        /// <summary>Zone où se battent les bêtes.</summary>
        public Region[] Arena { get; private set; }
        /// <summary>Vrai si le lézard est de la partie.</summary>
        public bool Foe => Rules.Foe;
        /// <summary>Vague en cours du mode Swarm, 0 avant la première.</summary>
        public int Wave { get; internal set; }
        public int WavesCleared => Stage == Stage.Won ? Wave : Math.Max(0, Wave - 1);
        public double TimeLeft => Math.Max(0, Rules.Limit - Time);
        public bool Over => Stage == Stage.Won || Stage == Stage.Lost;

        /// <summary>Zones où un héros peut marcher.</summary>
        public Region[] Walkable =>
            Rules.Mode == ModeId.Convoy ? chaseWalk : !Foe || Stage == Stage.Arrival || Stage == Stage.First ? firstZone : Stage == Stage.Chase ? chaseWalk : lastWalk;

        /// <summary>Étape reçue du serveur, avec la zone de combat qui va avec.</summary>
        internal void Restore(Stage stage)
        {
            Stage = stage;
            Arena = Foe && (stage == Stage.Ruins || stage == Stage.Final || stage == Stage.Won) ? lastZone : Rules.Mode == ModeId.Convoy ? chaseWalk : firstZone;
        }

        /// <summary>Arrondi du prototype : un demi monte toujours.</summary>
        public static double Round(double v) => Math.Floor(v + 0.5);

        public void Emit(in SimEvent e) => Events.Add(e);

        public void Emit(EventType type, Vec at) => Events.Add(new SimEvent { Type = type, X = at.X, Z = at.Z });

        private void SetStage(Stage stage)
        {
            Stage = stage;
            Emit(new SimEvent { Type = EventType.Stage, Stage = stage });
        }

        /// <summary>Partie seule : les ordres vont au héros joué, les bots s'occupent des autres.</summary>
        public void Step(double dt, in Orders input)
        {
            if (Player != null) solo[Player.Index] = input;
            Step(dt, solo);
        }

        /// <param name="inputs">Ordres par rang de héros ; ceux des bots sont ignorés.</param>
        public void Step(double dt, Orders[] inputs)
        {
            if (Over) return;
            Time += dt;
            bool frozen = Versus != null && !Versus.Fighting;
            foreach (Hero hero in Heroes) hero.Step(dt, frozen ? default : hero.IsBot ? Bots.Think(this, hero, dt) : inputs[hero.Index]);
            if (Foe && (Lesson == null || Lesson.Met)) Lizard.Step(dt);
            foreach (Critter c in Critters)
                if (c.Numb > 0) c.Numb -= dt;
                else c.Step(dt);
            Critters.RemoveAll(c => c.Hp <= 0);
            climate.Step(dt);
            StepBlows(dt);
            StepFlowers(dt);
            StepBarrels(dt);
            StepMarbles(dt);
            StepSpits(dt);
            StepGround(dt);
            StepPickups();
            if (Lesson != null) StepLesson(dt);
            else if (Foe) Progress();
            else if (Versus != null) Versus.Step(dt);
            else if (Quest != null) StepQuest(dt);
            else StepSwarm(dt);
        }

        private void StepLesson(double dt)
        {
            if (!Lesson.Tick(dt)) return;
            Lizard.Enter(LizardState.Dead);
            SetStage(Stage.Won);
        }

        private void StepQuest(double dt)
        {
            bool? won = Quest.Step(dt);
            Propose(Quest.Progress);
            if (won != null) SetStage(won.Value ? Stage.Won : Stage.Lost);
        }

        /// <summary>Propose un bricolage à chaque champion quand la partie passe un des moments prévus.</summary>
        private void Propose(double done)
        {
            if (offers >= Tinkers.Moments.Length || done < Tinkers.Moments[offers]) return;
            offers++;
            foreach (Hero h in Heroes) h.Propose();
        }

        /// <summary>Surcroît de dégâts d'un corps pris dans la glu de Drip, 0 ailleurs.</summary>
        internal double GlueOn(Body c)
        {
            foreach (Hero h in Heroes)
            {
                double extra = h.GlueOn(c);
                if (extra > 0) return extra;
            }
            return 0;
        }

        public void Spawn(Critter critter)
        {
            if (!Critters.Contains(critter)) Critters.Add(critter);
        }

        /// <summary>Annule les coups annoncés d'une bête.</summary>
        internal void Hush(Critter owner)
        {
            foreach (Blow b in Blows) b.Done |= b.Owner == owner;
        }

        private void StepBlows(double dt)
        {
            for (int i = 0; i < Blows.Count; i++)
            {
                Blow b = Blows[i];
                b.Done |= b.Owner != null && b.Owner.Hp <= 0;
                b.T += dt;
                if (b.Done || b.T < b.Windup) continue;
                b.Done = true;
                Land(b);
            }
            Blows.RemoveAll(b => b.Done);
        }

        private void Land(Blow b)
        {
            b.Pops?.Rise(b);
            if (b.Sprouts is CritterKind sprout)
            {
                Spawn(new Critter(this, b, sprout));
                Emit(EventType.Burrow, b);
            }
            if (b.Damage <= 0) return;
            Emit(new SimEvent { Type = EventType.Slam, X = b.X, Z = b.Z, Radius = b.R, Angle = b.Angle, Amount = b.Length });
            foreach (Hero h in Heroes)
            {
                if (!h.Up || h.Safe > 0 || !b.Covers(h, h.R)) continue;
                Hurt(h, b.Damage);
                if (h.Up) h.Shove(b.Escape(h) - Math.PI / 2, b.Push);
            }
            if (!b.Wild) return;
            foreach (Critter c in Critters)
                if (c != b.Owner && b.Covers(c, c.R)) c.Take(Config.BlastCritter, null, Geo.AngleTo(b, c), 1.5);
            if (b.Owner == null) return;
            b.Owner.Hp = 0;
            Emit(EventType.Pop, b.Owner);
        }

        /// <summary>Crachat d'une bête vers un point.</summary>
        internal void Lob(Critter from, Vec to)
        {
            Spits.Add(new Spit { From = from, X = to.X, Z = to.Z, Flight = Config.Lizard.SpitFlight });
            Emit(EventType.Spit, from);
        }

        private void NextWave()
        {
            foreach (Vec at in Map.Waves[nextWave++])
            {
                Critters.Add(new Critter(this, at));
                Emit(EventType.Burrow, at);
            }
        }

        private void StepSwarm(double dt)
        {
            if (!Heroes.Exists(h => h.Up) || Time > Rules.Limit)
            {
                SetStage(Stage.Lost);
                return;
            }
            if (Critters.Count > 0) return;
            if (waveRest <= 0)
            {
                if (Wave >= Rules.Waves)
                {
                    SetStage(Stage.Won);
                    return;
                }
                foreach (Hero h in Heroes)
                {
                    if (!h.Up) h.Rise();
                    h.Mend(h.MaxHp * WaveMend, null);
                }
                Propose((double)Wave / Rules.Waves);
                foreach (Cactus c in Cacti) c.Used &= Wave % 3 != 0;
                waveRest = WaveRest;
            }
            waveRest -= dt;
            if (waveRest > 0) return;
            Wave++;
            foreach (CritterKind kind in Rules.WaveOf(Wave)) Critters.Add(new Critter(this, BurrowSpot(), kind));
            foreach (Critter c in Critters) Emit(EventType.Burrow, c);
            Emit(new SimEvent { Type = EventType.Wave, Index = Wave });
        }

        /// <summary>Point au bord de la place, loin des héros.</summary>
        internal Vec BurrowSpot()
        {
            Vec at = default;
            for (int i = 0; i < 8; i++)
            {
                at = Map.First.Center.Along(Rng.Next() * Math.PI * 2, Map.First.R - 1.5 - Rng.Next() * 4);
                Hero near = NearestStanding(at);
                if (near == null || Geo.Distance(near, at) > BurrowGap) break;
            }
            return at;
        }

        /// <summary>Retire toutes les petites bêtes et les vagues à venir.</summary>
        public void ClearCritters()
        {
            nextWave = Map.Waves.Length;
            Critters.Clear();
        }

        public void Progress()
        {
            if (Critters.Count == 0 && nextWave < Map.Waves.Length) NextWave();
            if (Stage == Stage.Arrival)
            {
                if (Time > Config.Arrival || Critters.Count == 0) Lizard.Wake();
                if (Lizard.State != LizardState.Bask) SetStage(Stage.First);
            }
            if (Stage == Stage.First && Lizard.Life < Config.StartLeaveAt && Lizard.State != LizardState.Dig)
            {
                Lizard.Leave();
                SetStage(Stage.Chase);
                Propose(Tinkers.Moments[0]);
            }
            if (Stage == Stage.Ruins && Lizard.Life < Config.FinalAt)
            {
                Lizard.CoreShown = true;
                SetStage(Stage.Final);
                Propose(1);
            }
            if (Lizard.Hp <= 0)
            {
                Lizard.Enter(LizardState.Dead);
                Log.Machine = true;
                SetStage(Stage.Won);
            }
            else if (Time > Rules.Limit || !Heroes.Exists(h => h.Up)) SetStage(Stage.Lost);
        }

        public void ArriveInRuins()
        {
            Arena = lastZone;
            SetStage(Stage.Ruins);
            Emit(EventType.Emerge, Lizard);
        }

        public bool SomeoneIn(Region zone)
        {
            foreach (Hero h in Heroes)
                if (h.Up && Geo.Distance(h, zone.Center) < zone.R - 3) return true;
            return false;
        }

        public Hero NearestStanding(Vec from)
        {
            Hero best = null;
            double near = double.MaxValue;
            foreach (Hero h in Heroes)
            {
                double d = Geo.Distance(from, h);
                if (!h.Up || d >= near) continue;
                near = d;
                best = h;
            }
            return best;
        }

        /// <summary>Centre de l'ombre qui couvre ce point, fleur rabattue ou portière pare-soleil. Nul au soleil.</summary>
        public Vec? ShadeAt(Vec p)
        {
            Flower flower = ShadeOver(p);
            if (flower != null) return flower.Shade;
            foreach (Door door in Doors)
                if (door != null && Geo.Distance(p, door) < door.Shade) return door.Position;
            foreach (Paint rain in Paints)
                if (rain.Revives && rain.Owner != null && Geo.Distance(p, rain) < rain.Owner.Spec.Super.Shade) return rain.Position;
            foreach (Hero h in Heroes)
                if (h.Shades(p)) return h.CloudSpot;
            return null;
        }

        public Flower ShadeOver(Vec p)
        {
            foreach (Flower f in Flowers)
                if (f.State == FlowerState.Down && Geo.Distance(p, f.Shade) < Config.ShadeRadius) return f;
            return null;
        }

        public void HitFlower(Flower flower)
        {
            if (flower.State != FlowerState.Up) return;
            flower.Hits++;
            Emit(EventType.FlowerHit, flower);
            if (flower.Hits < Config.FlowerHits) return;
            flower.State = FlowerState.Down;
            flower.T = 0;
            Log.Shades++;
            Emit(EventType.FlowerDown, flower.Shade);
            foreach (Critter c in Critters)
            {
                if (Geo.Distance(c, flower.Shade) >= Config.ShadeRadius) continue;
                c.Take(Config.FlowerCrush, null, flower.Fall);
                if (c.Hp <= 0) Log.Crushed++;
            }
        }

        public bool InWater(Vec p)
        {
            foreach (double[] pool in Map.Pools)
                if (Geo.Distance(p, new Vec(pool[0], pool[1])) < pool[2]) return true;
            return false;
        }

        /// <summary>Refait la liste des obstacles, sans les bidons qui ont sauté.</summary>
        internal void RefreshSolids()
        {
            Solids.Clear();
            Solids.AddRange(Rocks);
            Solids.AddRange(Flowers);
            foreach (Barrel b in Barrels)
                if (!b.Gone) Solids.Add(b);
        }

        public void HitBarrel(Barrel barrel)
        {
            if (barrel.Gone) return;
            barrel.Hits++;
            Emit(EventType.BarrelHit, barrel);
            if (barrel.Hits >= Config.BarrelHits) barrel.T = -1;
        }

        /// <summary>Le bidon saute : tout ce qui est à portée prend un coup, héros compris.</summary>
        public void Explode(Barrel barrel)
        {
            barrel.Gone = true;
            barrel.Hits = 0;
            barrel.T = 0;
            Log.Booms++;
            RefreshSolids();
            Emit(new SimEvent { Type = EventType.Boom, X = barrel.X, Z = barrel.Z, Radius = Config.BlastRadius });
            foreach (Critter c in Critters)
                if (Geo.Distance(c, barrel) < Config.BlastRadius + c.R) c.Take(Config.BlastCritter, null, Geo.AngleTo(barrel, c), 1.5);
            foreach (Hero h in Heroes)
                if (Geo.Distance(h, barrel) < Config.BlastRadius) Hurt(h, Config.BlastHero, Geo.AngleTo(barrel, h) - Math.PI / 2);
            if (Lizard.Underground) return;
            LizardPart near = null;
            double best = Config.BlastRadius;
            for (int i = 0; i < Lizard.PartCount; i++)
            {
                LizardPart p = Lizard.PartAt(i);
                double d = Geo.Distance(p, barrel) - p.R;
                if (d >= best) continue;
                best = d;
                near = p;
            }
            if (near != null) StrikeLizard(null, near.Part, Config.BlastLizard, near);
        }

        /// <summary>Un bidon frappé trois fois saute au pas suivant, une fois les coups de ce pas terminés.</summary>
        private void StepBarrels(double dt)
        {
            foreach (Barrel b in Barrels)
            {
                if (b.T < 0) Explode(b);
                if (!b.Gone) continue;
                b.T += dt;
                if (b.T < Config.BarrelRest || Heroes.Exists(h => Geo.Distance(h, b) < 2) || Geo.Distance(Lizard, b) < 3 && !Lizard.Underground) continue;
                b.Gone = false;
                b.T = 0;
                RefreshSolids();
            }
        }

        public void StepFlowers(double dt)
        {
            foreach (Flower f in Flowers)
            {
                if (f.State == FlowerState.Up) continue;
                f.T += dt;
                if (f.State == FlowerState.Down && f.T > Config.FlowerFolded)
                {
                    f.State = FlowerState.Rest;
                    f.T = 0;
                }
                else if (f.State == FlowerState.Rest && f.T > Config.FlowerRest)
                {
                    f.State = FlowerState.Up;
                    f.T = 0;
                    f.Hits = 0;
                }
            }
        }

        /// <summary>Dégâts d'un héros sur une partie du lézard. Un super ne recharge pas le suivant.</summary>
        public void StrikeLizard(Hero hero, Part part, double damage, Vec at, bool fromSuper = false)
        {
            StrikeResult? answer = Lizard.Receive(part, damage * (1 + GlueOn(Lizard)), hero != null && hero.Spec.Role == Role.Tireur ? Config.ShooterWeak : 0);
            if (answer == null) return;
            StrikeResult result = answer.Value;
            if (hero != null)
            {
                hero.Dealt += result.Amount;
                if (!fromSuper) hero.GainSuper(result.Amount);
            }
            Emit(new SimEvent
            {
                Type = result.Blocked ? EventType.Clang : EventType.Hit, X = at.X, Z = at.Z,
                Amount = result.Amount, Flag = result.Weak, Part = result.Part, Hero = hero?.Id ?? HeroId.Roz,
            });
            if (result.Broke != Broke.None) PartBroken(result.Broke);
        }

        public void PartBroken(Broke broke)
        {
            if (broke == Broke.Horn) Log.Horns++;
            else Log.Tail = true;
            Vec at = Lizard.BrokenPart(broke);
            Emit(new SimEvent { Type = EventType.Break, X = at.X, Z = at.Z, Part = broke == Broke.Horn ? Part.Horns : Part.Tail });
            Lizard.StunFrom(Config.Lizard.Stun);
        }

        public void Hurt(Hero hero, double amount, double? push = null)
        {
            if (!hero.Up || hero.Safe > 0) return;
            amount = hero.Absorb(amount);
            hero.Lose(amount);
            Emit(new SimEvent { Type = EventType.Hurt, X = hero.X, Z = hero.Z, Amount = amount, Index = hero.Index, Hero = hero.Id });
            if (push != null) hero.Shove(push.Value, 5);
            if (hero.Hp > 0) return;
            hero.Fall();
            Log.Downs++;
            if (Versus != null) Versus.Downs[hero.Side]++;
            Emit(new SimEvent { Type = EventType.Down, X = hero.X, Z = hero.Z, Index = hero.Index, Hero = hero.Id });
        }

        /// <summary>Coup d'un champion sur un adversaire.</summary>
        public void StrikeHero(Hero from, Hero target, double damage, double angle, bool fromSuper = false)
        {
            if (!target.Up || target.Safe > 0) return;
            double amount = damage * (fromSuper ? Config.Versus.SuperStrength : Versus.Duel ? Config.Versus.Strength : Config.Versus.TeamStrength)[(int)from.Id];
            from.Dealt += amount;
            if (!fromSuper) from.GainSuper(damage * Config.Versus.SuperGain);
            Hurt(target, amount, angle - Math.PI / 2);
        }

        public void LaunchSpits(Lizard from)
        {
            Vec mouth = from.Position.Along(from.Angle, 3.4);
            foreach (Hero hero in Heroes)
            {
                if (!hero.Up) continue;
                double x = hero.X + (Rng.Next() - 0.5) * 0.8;
                double z = hero.Z + (Rng.Next() - 0.5) * 0.8;
                Spits.Add(new Spit { From = mouth, X = x, Z = z, Flight = Config.Lizard.SpitFlight });
            }
            Emit(EventType.Spit, mouth);
        }

        /// <summary>La portière de Roz arrête les crachats destinés à elle ou à un allié derrière elle.</summary>
        private bool DoorCatches(Spit spit)
        {
            Hero roz = Heroes.Find(h => h.Id == HeroId.Roz && h.Up && h.HasDoor);
            if (roz == null || Geo.Distance(roz, spit) > 2.6) return false;
            double toSpitter = Geo.AngleTo(roz, spit.From);
            bool facing = Math.Cos(roz.Angle - toSpitter) > 0.4;
            return facing && (Math.Cos(Geo.AngleTo(roz, spit) - toSpitter) < 0.35 || Geo.Distance(roz, spit) < 1.1);
        }

        private void StepSpits(double dt)
        {
            foreach (Spit s in Spits)
            {
                s.T += dt;
                if (s.T < s.Flight) continue;
                s.Done = true;
                if (DoorCatches(s))
                {
                    Emit(EventType.Blocked, s);
                    continue;
                }
                if (!InWater(s)) Puddles.Add(new Puddle { X = s.X, Z = s.Z, R = Config.Lizard.SpitRadius });
                Emit(EventType.Splash, s);
                foreach (Hero h in Heroes)
                    if (Geo.Distance(h, s) < Config.Lizard.SpitRadius) Hurt(h, Config.Lizard.SpitDamage * Rules.Harm);
            }
            Spits.RemoveAll(s => s.Done);
        }

        private void StepGround(double dt)
        {
            foreach (Puddle p in Puddles) p.T += dt;
            Puddles.RemoveAll(p => p.T >= Config.Lizard.Puddle);
            foreach (Paint p in Paints) p.T += dt;
            foreach (Paint p in Paints)
                if (p.T >= p.Duration && p.Owner != null) p.Owner.Dry(p);
            Paints.RemoveAll(p => p.T >= p.Duration);
            foreach (Hero hero in Heroes)
            {
                Paint best = null;
                bool revives = false;
                foreach (Paint p in Paints)
                {
                    if (p.Owner != null && p.Owner.Side != hero.Side || Geo.Distance(hero, p) >= p.R) continue;
                    revives |= p.Revives;
                    if (best == null || p.Heal > best.Heal) best = p;
                }
                if (!hero.Up)
                {
                    if (!revives) continue;
                    hero.Rise();
                    if (Versus != null) DryRevival(hero);
                    continue;
                }
                foreach (Puddle p in Puddles)
                {
                    if (hero.Spec.Boots) break;
                    if (Geo.Distance(hero, p) >= p.R) continue;
                    hero.Burn(Config.Lizard.PuddleDps * Rules.Harm * dt);
                    break;
                }
                if (best != null) hero.Mend(best.Heal * (Foe ? 1 : Versus != null ? Versus.Duel ? Config.Versus.Heal : Config.Versus.TeamHeal : SwarmPaint) * dt, best.Owner);
            }
        }

        private void StepMarbles(double dt)
        {
            foreach (Marble m in Marbles)
            {
                m.T += dt;
                m.Steer(dt);
                m.X += m.Vx * dt;
                m.Z += m.Vz * dt;
                if (m.T > m.Life)
                {
                    m.Done = true;
                    Emit(new SimEvent { Type = EventType.Fade, X = m.X, Z = m.Z, Flag = m.Lucky != null });
                    continue;
                }
                if (m.Blind <= 0 && MarbleHits(m)) continue;
                Solid solid = m.Bounce(Solids, Doors);
                if (solid == null) continue;
                m.Bounces++;
                Emit(new SimEvent { Type = EventType.Bounce, X = m.X, Z = m.Z, Index = m.Bounces });
                if (solid is Flower flower) HitFlower(flower);
                if (solid is Barrel barrel) HitBarrel(barrel);
                if (m.Bounces > m.MaxBounces) m.Done = true;
                Marble twin = m.Owner?.Twin(m);
                if (twin != null) twins.Add(twin);
            }
            Marbles.AddRange(twins);
            twins.Clear();
            Marbles.RemoveAll(m => m.Done);
        }

        public bool MarbleHits(Marble m)
        {
            double damage = m.Lucky != null ? m.Damage : m.Damage * Math.Pow(m.Growth, m.Bounces);
            foreach (Critter c in Critters)
            {
                if (c.Hidden || Geo.Distance(c, m) >= c.R + m.R) continue;
                if (m.Lucky != null && c.Massive) return BetOn(c, m);
                if (m.Lucky != null) c.Pierce(damage, m.Owner, Math.Atan2(m.Vz, m.Vx));
                else c.Take(damage, m.Owner, Math.Atan2(m.Vz, m.Vx));
                m.Done = true;
                m.Owner?.MarbleStruck(m, c);
                return true;
            }
            if (Versus != null) return MarbleHitsHero(m, damage);
            LizardPart touched = Lizard.Underground ? null : Lizard.Touched(m);
            if (touched == null) return false;
            m.Done = true;
            if (m.Lucky == null)
            {
                StrikeLizard(m.Owner, touched.Part, damage, m);
                m.Owner?.MarbleStruck(m, touched);
                return true;
            }
            bool won = m.Bounces > 0 && touched.Part == m.Lucky;
            Emit(new SimEvent { Type = EventType.Bet, X = m.X, Z = m.Z, Flag = won });
            if (won) StrikeLizard(m.Owner, touched.Part, damage * 2, m, true);
            return true;
        }

        /// <summary>Pari sur un grand monstre : il faut un rebond, puis le toucher quand il est fragile.</summary>
        private bool BetOn(Critter c, Marble m)
        {
            m.Done = true;
            bool won = m.Bounces > 0 && c.Weak;
            Emit(new SimEvent { Type = EventType.Bet, X = m.X, Z = m.Z, Flag = won });
            if (won) c.Take(m.Damage * 2, m.Owner, Math.Atan2(m.Vz, m.Vx));
            return true;
        }

        /// <summary>Le pari de Carom ne compte qu'après un rebond, comme contre le lézard.</summary>
        private bool MarbleHitsHero(Marble m, double damage)
        {
            foreach (Hero h in Heroes)
            {
                if (!h.Up || h.Side == m.Owner.Side || Geo.Distance(h, m) >= h.R + m.R) continue;
                m.Done = true;
                bool lucky = m.Lucky != null;
                bool won = lucky && m.Bounces > 0;
                if (lucky) Emit(new SimEvent { Type = EventType.Bet, X = m.X, Z = m.Z, Flag = won });
                if (!lucky || won) StrikeHero(m.Owner, h, won ? damage * 2 : damage, Math.Atan2(m.Vz, m.Vx), lucky);
                return true;
            }
            return false;
        }

        /// <summary>Entre équipes, un chef-d'œuvre ne relève qu'un champion.</summary>
        private void DryRevival(Hero raised)
        {
            foreach (Paint p in Paints)
                if (p.Revives && p.Owner.Side == raised.Side && Geo.Distance(raised, p) < p.R) p.Revives = false;
        }

        private void StepPickups()
        {
            foreach (Hero hero in Heroes)
            {
                if (!hero.Up) continue;
                foreach (Scrap s in Scraps)
                {
                    if (s.Taken || Geo.Distance(hero, s) > hero.Spec.PickRange) continue;
                    if (s.Owner != null && hero.Id != HeroId.Magpie) continue;
                    s.Taken = true;
                    if (s.Owner == null) ScrapFound++;
                    hero.Collect();
                    Emit(EventType.Scrap, s);
                }
                foreach (Cactus c in Cacti)
                {
                    if (c.Used || Geo.Distance(hero, c) >= CactusRange) continue;
                    if (hero.Hp < hero.MaxHp * 0.8)
                    {
                        c.Used = true;
                        hero.Mend(CactusHeal, null);
                        Emit(EventType.Cactus, c);
                    }
                    break;
                }
            }
            Scraps.RemoveAll(s => s.Taken);
        }

        public void PlantDoor(Hero hero, double angle)
        {
            Vec at = hero.Position.Along(angle, 1.6);
            Doors[hero.Side] = new Door
            {
                Kind = SolidKind.Door, X = at.X, Z = at.Z, Angle = angle, Half = hero.Spec.Super.Half, Depth = 0.3,
                Duration = hero.Spec.Super.Duration, Shade = hero.Spec.Super.Shade, Owner = hero,
            };
            Emit(new SimEvent { Type = EventType.Door, X = at.X, Z = at.Z, Angle = angle });
            if (Versus == null) return;
            foreach (Hero foe in Heroes)
            {
                if (foe.Side == hero.Side || !foe.Up || Geo.Distance(foe, at) > Config.Versus.DoorReach) continue;
                StrikeHero(hero, foe, Config.Versus.DoorDamage, angle, true);
                foe.Shove(angle - Math.PI / 2, Config.Versus.DoorPush);
            }
        }

        public void TickDoor(int side, double dt)
        {
            Door door = Doors[side];
            door.T += dt;
            if (door.T > door.Duration) Doors[side] = null;
        }

        public bool DoorBlocks(Vec p, double radius)
        {
            Door door = Doors[0];
            return door != null && Math.Abs(door.Front(p)) < door.Depth + radius && Math.Abs(door.Side(p)) < door.Half + radius * 0.6;
        }

        public void BreakDoor()
        {
            Emit(EventType.DoorHit, Doors[0]);
            Log.Stuns++;
            Doors[0] = null;
        }

        /// <summary>Ce que l'équipe rapporte, victoire ou non. Un Casseur ajoute une pièce à chaque partie cassée.</summary>
        public Loot Haul()
        {
            int bonus = Heroes.Exists(h => h.Spec.Role == Role.Casseur) ? 1 : 0;
            if (Quest != null) return Spoils(bonus);
            return new Loot
            {
                Horns = Log.Horns > 0 ? Log.Horns + bonus : 0,
                Tail = Log.Tail ? 1 + bonus : 0,
                Machine = Log.Machine ? 1 : 0,
                Scrap = ScrapFound + WavesCleared / 2,
                Nuts = Rules.Nuts(Stage == Stage.Won, WavesCleared),
            };
        }

        /// <summary>Butin d'une mission : des pointes pour le crabe et la Taupe, un panache pour l'Autruche, Matelas et la Pieuvre, deux machines pour la Chenille.</summary>
        private Loot Spoils(int bonus)
        {
            bool won = Stage == Stage.Won;
            return new Loot
            {
                Horns = won && (Rules.Mode == ModeId.Crab || Rules.Mode == ModeId.Mole) ? 2 + bonus : 0,
                Tail = won && (Rules.Mode == ModeId.Ostrich || Rules.Mode == ModeId.Cat || Rules.Mode == ModeId.Octopus) ? 1 + bonus : 0,
                Machine = !won ? 0 : Rules.Mode == ModeId.Caterpillar ? 2 : 1,
                Scrap = ScrapFound + (won ? 4 : 2),
                Nuts = Rules.Nuts(won, 0),
            };
        }
    }
}
