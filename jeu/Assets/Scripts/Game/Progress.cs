using System;
using System.Collections.Generic;
using Coop.Sim;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Bilan d'une partie rangée.</summary>
    public struct Report
    {
        public bool Record;
        /// <summary>Écrous gagnés par la partie, puis par le défi du jour.</summary>
        public int Nuts, Daily;
        /// <summary>Étoiles de cette partie de la Traversée, et niveau qu'elle vient d'ouvrir ou 0.</summary>
        public int Stars, Opened;
        /// <summary>Succès atteints pendant cette partie.</summary>
        public List<Trophy> Trophies;
    }

    /// <summary>Équipe, butin, tenues, succès et records, gardés sur l'appareil.</summary>
    public sealed class Progress
    {
        [Serializable]
        private sealed class Data
        {
            public int horns, tail, machine, scrap, nuts, arena, mode, claimed, daily = -1;
            /// <summary>Niveau choisi de la Traversée, ou 0 pour une partie libre.</summary>
            public int level = 1;
            /// <summary>Partie guidée : 0 jamais ouverte, 1 vue ou passée, 2 finie.</summary>
            public int lesson;
            /// <summary>Coffres ouverts de la Traversée, un bit chacun.</summary>
            public int chests;
            public int[] stars = new int[Levels.Count];
            /// <summary>Par arène puis par mode : meilleur temps, ou meilleure vague en Ruée.</summary>
            public int[] records = new int[Rules.ArenaCount * Rules.ModeCount];
            /// <summary>Par champion : tenues achetées (un bit chacune) et tenue portée.</summary>
            public int[] skins = new int[Champions], skin = new int[Champions];
            public Stats stats = new Stats();
            public int[] wins = new int[Champions];
            /// <summary>Par champion : objets fabriqués (un bit par objet) et objet porté.</summary>
            public int[] owned = new int[Champions], worn = new int[Champions];
            public int[] team = { (int)HeroId.Magpie, (int)HeroId.Roz, (int)HeroId.Drip };
        }

        private const string Key = "coop.progress";
        private const int LessonNew = 0, LessonSeen = 1, LessonDone = 2, LessonGift = 30;
        private const int Champions = Config.Playable;
        private const int FirstLevels = 24, ThirtyLevels = 30;
        /// <summary>Arènes des sauvegardes dont la liste des records est plus courte que l’actuelle.</summary>
        private const int OldArenas = 3;
        /// <summary>Records d'une sauvegarde à quatre arènes et quatorze modes.</summary>
        private const int FairRecords = 4 * 14;
        /// <summary>Niveaux ajoutés aux 24 premiers.</summary>
        private static readonly int[] LaterLevels = { 5, 9, 15, 19, 25, 29 };

        /// <summary>Partie d'essai : rien n'est lu ni écrit.</summary>
        public static bool Volatile;

        private readonly Data data;

        public Progress()
        {
            data = Volatile ? new Data() : Read();
        }

        /// <summary>Vrai tant que la partie guidée n'a été ni jouée ni passée.</summary>
        public bool Newcomer => data.lesson == LessonNew;

        /// <summary>Retient que la partie guidée a été ouverte, sans la compter comme finie.</summary>
        public void SeeLesson()
        {
            if (data.lesson != LessonNew) return;
            data.lesson = LessonSeen;
            Write();
        }

        /// <summary>Compte la partie guidée comme finie. Renvoie les écrous offerts la première fois, ou 0.</summary>
        public int FinishLesson()
        {
            if (data.lesson == LessonDone) return 0;
            data.lesson = LessonDone;
            data.nuts += LessonGift;
            Write();
            return LessonGift;
        }

        public Loot Stock => new Loot { Horns = data.horns, Tail = data.tail, Machine = data.machine, Scrap = data.scrap, Nuts = data.nuts };
        public int Nuts => data.nuts;
        public Stats Stats => data.stats;
        public ArenaId Arena => (ArenaId)data.arena;
        public ModeId Mode => (ModeId)data.mode;
        public int Level => data.level;
        public Rules Rules => data.level > 0 ? Levels.RulesOf(data.level) : new Rules(Arena, Mode);
        public int Stars(int level) => data.stars[level - 1];
        public bool Reachable(int level) => Levels.Open(level, Stars);
        public int TotalStars
        {
            get
            {
                int sum = 0;
                foreach (int stars in data.stars) sum += stars;
                return sum;
            }
        }

        /// <summary>Premier niveau ouvert encore à gagner, sinon le dernier ouvert.</summary>
        public int Next
        {
            get
            {
                int last = 1;
                for (int i = 1; i <= Levels.Count && Reachable(i); i++)
                {
                    last = i;
                    if (Stars(i) == 0) break;
                }
                return last;
            }
        }

        public int StarsIn(ArenaId arena)
        {
            int sum = 0;
            for (int i = 0; i < Levels.PerArena; i++) sum += data.stars[(int)arena * Levels.PerArena + i];
            return sum;
        }

        /// <summary>Un coffre attend tous les cinq niveaux.</summary>
        public const int ChestEvery = 5;
        public static int Chests => Levels.Count / ChestEvery;

        public bool ChestOpened(int chest) => (data.chests & 1 << chest) != 0;
        public bool ChestReady(int chest) => !ChestOpened(chest) && Stars((chest + 1) * ChestEvery) > 0;

        public bool AnyChest()
        {
            for (int i = 0; i < Chests; i++)
                if (ChestReady(i)) return true;
            return false;
        }

        /// <summary>Contenu d'un coffre, plus garni en fin d'arène et plus loin sur la piste.</summary>
        public static Loot ChestLoot(int chest)
        {
            bool last = chest % 2 == 1;
            return new Loot { Nuts = 40 + 15 * chest + (last ? 25 : 0), Scrap = 6 + chest, Horns = last ? 2 : 0, Tail = last ? 0 : 1, Machine = last ? 1 : 0 };
        }

        /// <summary>Ouvre un coffre gagné ; faux s'il est fermé ou déjà vide.</summary>
        public bool OpenChest(int chest)
        {
            if (!ChestReady(chest)) return false;
            Loot loot = ChestLoot(chest);
            data.chests |= 1 << chest;
            data.nuts += loot.Nuts;
            data.scrap += loot.Scrap;
            data.horns += loot.Horns;
            data.tail += loot.Tail;
            data.machine += loot.Machine;
            Write();
            return true;
        }

        /// <summary>Le mode Enragé s'ouvre avec une première victoire.</summary>
        public bool Open(ModeId mode) => mode != ModeId.Rage || data.stats.wins > 0;

        public void Choose(ArenaId arena, ModeId mode)
        {
            data.level = 0;
            data.arena = (int)arena;
            if (Open(mode)) data.mode = (int)mode;
            Write();
        }

        public void Choose(int level)
        {
            if (!Reachable(level)) return;
            data.level = level;
            Write();
        }

        /// <summary>Meilleur temps en secondes, meilleure vague en Ruée, ou 0.</summary>
        public int Record(ArenaId arena, ModeId mode) => data.records[(int)arena * Rules.ModeCount + (int)mode];

        public bool DailyDone(int day) => data.daily == day;

        public bool OwnsSkin(HeroId id, int skin) => skin == 0 || (data.skins[(int)id] & 1 << skin) != 0;
        public int Skin(HeroId id) => data.skin[(int)id];

        public bool BuySkin(HeroId id, int skin)
        {
            int cost = Skins.Of(id, skin).Cost;
            if (OwnsSkin(id, skin) || data.nuts < cost) return false;
            data.nuts -= cost;
            data.skins[(int)id] |= 1 << skin;
            WearSkin(id, skin);
            return true;
        }

        public void WearSkin(HeroId id, int skin)
        {
            if (!OwnsSkin(id, skin)) return;
            data.skin[(int)id] = skin;
            Write();
        }

        public int Reached(int trophy) => Math.Min(Trophies.All[trophy].Goal, Trophies.All[trophy].Value(data.stats));
        public bool Done(int trophy) => Reached(trophy) >= Trophies.All[trophy].Goal;
        public bool Claimed(int trophy) => (data.claimed & 1 << trophy) != 0;

        /// <summary>Encaisse la récompense d'un succès atteint.</summary>
        public bool Claim(int trophy)
        {
            if (!Done(trophy) || Claimed(trophy)) return false;
            data.claimed |= 1 << trophy;
            data.nuts += Trophies.All[trophy].Nuts;
            Write();
            return true;
        }

        public bool AnyClaim()
        {
            for (int i = 0; i < Trophies.All.Length; i++)
                if (Done(i) && !Claimed(i)) return true;
            return false;
        }

        public int Wins(HeroId id) => data.wins[(int)id];
        /// <summary>Champion joué au rang 0, puis ses deux alliés.</summary>
        public HeroId Team(int slot) => (HeroId)data.team[slot];
        public int SlotOf(HeroId id) => Array.IndexOf(data.team, (int)id);

        /// <summary>Place un champion ; s'il est déjà dans l'équipe, les deux places s'échangent.</summary>
        public void Put(int slot, HeroId id)
        {
            int from = SlotOf(id);
            if (from == slot) return;
            if (from >= 0) data.team[from] = data.team[slot];
            data.team[slot] = (int)id;
            Write();
        }

        public bool Owns(HeroId id, Gear gear) => gear == Gear.None || (data.owned[(int)id] & Bit(gear)) != 0;
        public Gear Worn(HeroId id) => (Gear)data.worn[(int)id];

        public bool CanCraft(HeroId id, Gear gear)
        {
            if (Owns(id, gear)) return false;
            Loot cost = Gears.Of(id, gear).Cost;
            return data.horns >= cost.Horns && data.tail >= cost.Tail && data.machine >= cost.Machine && data.scrap >= cost.Scrap;
        }

        /// <summary>Débite les pièces et met l'objet sur le champion. Faux s'il manque des pièces.</summary>
        public bool Craft(HeroId id, Gear gear)
        {
            if (!CanCraft(id, gear)) return false;
            Loot cost = Gears.Of(id, gear).Cost;
            data.horns -= cost.Horns;
            data.tail -= cost.Tail;
            data.machine -= cost.Machine;
            data.scrap -= cost.Scrap;
            data.owned[(int)id] |= Bit(gear);
            data.stats.gadgets++;
            Wear(id, gear);
            return true;
        }

        public void Wear(HeroId id, Gear gear)
        {
            if (!Owns(id, gear)) return;
            data.worn[(int)id] = (int)gear;
            Write();
        }

        /// <summary>Vrai si une pièce du camp peut être fabriquée avec les réserves.</summary>
        public bool AnyCraft()
        {
            for (int hero = 0; hero < Champions; hero++)
                for (int gear = 1; gear < Gears.Count; gear++)
                    if (CanCraft((HeroId)hero, (Gear)gear)) return true;
            return false;
        }

        private static int Bit(Gear gear) => 1 << (int)gear;

        /// <summary>La première chasse, même ratée, donne de quoi fabriquer un objet à cornes.</summary>
        private void WelcomeGift()
        {
            data.horns = Math.Max(data.horns, Gears.HornedCost.Horns);
            data.scrap = Math.Max(data.scrap, Gears.HornedCost.Scrap);
        }

        /// <summary>Range le butin et les compteurs d'une partie finie.</summary>
        /// <param name="day">Jour du défi du jour joué, ou -1.</param>
        public Report Bank(Hunt hunt, int day = -1)
        {
            Loot loot = hunt.Haul();
            var report = new Report { Nuts = loot.Nuts, Trophies = new List<Trophy>() };
            var done = new bool[Trophies.All.Length];
            for (int i = 0; i < done.Length; i++) done[i] = Done(i);
            data.horns += loot.Horns;
            data.tail += loot.Tail;
            data.machine += loot.Machine;
            data.scrap += loot.Scrap;
            data.nuts += loot.Nuts;
            if (data.stats.hunts == 0) WelcomeGift();
            bool won = hunt.Player == null ? hunt.Stage == Stage.Won : hunt.WonBy(hunt.Player);
            Rank(hunt, ref report);
            if (won) data.wins[(int)(hunt.Player?.Id ?? Team(0))]++;
            Count(hunt, won);
            report.Record = Beat(hunt, won);
            if (day >= 0 && won && data.daily != day)
            {
                data.daily = day;
                data.stats.dailies++;
                data.nuts += report.Daily = Daily.Bonus;
            }
            for (int i = 0; i < done.Length; i++)
                if (!done[i] && Done(i)) report.Trophies.Add(Trophies.All[i]);
            Write();
            return report;
        }

        /// <summary>Garde les meilleures étoiles d'un niveau et relève celui qu'elles ouvrent.</summary>
        private void Rank(Hunt hunt, ref Report report)
        {
            int level = hunt.Rules.Level;
            if (level == 0) return;
            report.Stars = Levels.Stars(hunt);
            bool shut = level < Levels.Count && !Reachable(level + 1);
            data.stars[level - 1] = Math.Max(data.stars[level - 1], report.Stars);
            if (shut && Reachable(level + 1)) report.Opened = level + 1;
            data.stats.stars = TotalStars;
        }

        private void Count(Hunt hunt, bool won)
        {
            Stats s = data.stats;
            HuntLog log = hunt.Log;
            s.hunts++;
            s.horns += log.Horns;
            s.tails += log.Tail ? 1 : 0;
            s.stuns += log.Stuns;
            s.shades += log.Shades;
            s.booms += log.Booms;
            s.bogs += log.Bogs;
            s.crushed += log.Crushed;
            s.bestWave = Math.Max(s.bestWave, hunt.Wave);
            int side = hunt.Player?.Side ?? 0;
            foreach (Hero hero in hunt.Heroes) if (hero.Side == side) s.raised += hero.Raised;
            if (!won) return;
            s.wins++;
            s.Win(hunt.Rules.Mode);
            if (hunt.Rules.Versus) return;
            s.arenas |= 1 << (int)hunt.Rules.Arena;
            if (log.Downs == 0) s.cleanWins++;
            if (hunt.Rules.Mode == ModeId.Rage) s.rageWins++;
        }

        /// <summary>Vrai si la partie se mesure : au temps, ou à la vague en Ruée.</summary>
        public static bool Timed(ModeId mode) => mode != ModeId.Duel && mode != ModeId.Sunfight && mode != ModeId.Guard;

        /// <summary>Note le record d'une partie libre. Faux pour une première marque.</summary>
        private bool Beat(Hunt hunt, bool won)
        {
            if (hunt.Rules.Level > 0 || !Timed(hunt.Rules.Mode)) return false;
            int at = (int)hunt.Rules.Arena * Rules.ModeCount + (int)hunt.Rules.Mode, old = data.records[at];
            bool swarm = hunt.Rules.Mode == ModeId.Swarm;
            int mark = swarm ? hunt.WavesCleared : won ? (int)hunt.Time : 0;
            if (mark == 0 || old > 0 && (swarm ? mark <= old : mark >= old)) return false;
            data.records[at] = mark;
            return old > 0;
        }

        private static Data Read()
        {
            string text = PlayerPrefs.GetString(Key, "");
            if (text.Length == 0) return new Data();
            Data read;
            try { read = JsonUtility.FromJson<Data>(text); }
            catch (ArgumentException) { return new Data(); }
            var clean = new Data();
            read.wins = Grow(read.wins, clean.wins);
            if (!Valid(read.team)) read.team = clean.team;
            read.owned = Grow(read.owned, clean.owned);
            read.worn = Grow(read.worn, clean.worn);
            if (read.records == null || read.records.Length != clean.records.Length) read.records = Widen(read.records, clean.records);
            if (read.stars == null || read.stars.Length != Levels.Count) read.stars = Spread(read.stars, clean.stars);
            for (int i = 0; i < read.stars.Length; i++) read.stars[i] = Mathf.Clamp(read.stars[i], 0, 3);
            read.skins = Grow(read.skins, clean.skins);
            read.skin = Grow(read.skin, clean.skin);
            read.stats ??= clean.stats;
            if (read.lesson == LessonNew && read.stats.hunts > 0) read.lesson = LessonSeen;
            read.arena = Mathf.Clamp(read.arena, 0, Rules.ArenaCount - 1);
            read.mode = Mathf.Clamp(read.mode, 0, Rules.ModeCount - 1);
            read.level = Mathf.Clamp(read.level, 0, Levels.Count);
            if (read.level > 0 && !Levels.Open(read.level, n => read.stars[n - 1])) read.level = 1;
            for (int i = 0; i < Champions; i++)
                if (read.skin[i] < 0 || read.skin[i] >= Skins.Count((HeroId)i) || read.skin[i] > 0 && (read.skins[i] & 1 << read.skin[i]) == 0) read.skin[i] = 0;
            for (int i = 0; i < Champions; i++)
                if (read.worn[i] < 0 || read.worn[i] >= Gears.Count || read.worn[i] > 0 && (read.owned[i] & 1 << read.worn[i]) == 0) read.worn[i] = 0;
            return read;
        }

        /// <summary>Reporte les étoiles d'une Traversée plus courte : 30 niveaux, ou 24 à huit par arène.</summary>
        private static int[] Spread(int[] old, int[] wide)
        {
            if (old == null) return wide;
            if (old.Length == ThirtyLevels) Array.Copy(old, wide, ThirtyLevels);
            if (old.Length != FirstLevels) return wide;
            for (int i = 0, at = 0; i < ThirtyLevels; i++)
                if (Array.IndexOf(LaterLevels, i + 1) < 0) wide[i] = old[at++];
            return wide;
        }

        /// <summary>Reprend une liste par champion écrite quand il y en avait moins.</summary>
        private static int[] Grow(int[] old, int[] wide)
        {
            if (old == null || old.Length > wide.Length) return wide;
            Array.Copy(old, wide, old.Length);
            return wide;
        }

        /// <summary>Reporte les records d'une sauvegarde à trois arènes, qui comptait aussi moins de modes.</summary>
        private static int[] Widen(int[] old, int[] wide)
        {
            if (old == null || old.Length == 0 || old.Length > wide.Length) return wide;
            int arenas = old.Length == FairRecords ? FairRecords / 14 : OldArenas;
            if (old.Length % arenas != 0) return wide;
            int modes = old.Length / arenas;
            if (modes > Rules.ModeCount) return wide;
            for (int i = 0; i < old.Length; i++) wide[i / modes * Rules.ModeCount + i % modes] = old[i];
            return wide;
        }

        private static bool Valid(int[] team)
        {
            if (team == null || team.Length != Hunt.TeamSize) return false;
            for (int i = 0; i < team.Length; i++)
                if (team[i] < 0 || team[i] >= Champions || Array.IndexOf(team, team[i]) != i) return false;
            return true;
        }

        private void Write()
        {
            if (Volatile) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}
