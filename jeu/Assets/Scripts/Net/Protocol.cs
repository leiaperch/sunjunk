using System;
using Coop.Sim;

namespace Coop.Net
{
    /// <summary>Premier octet d'un message du téléphone.</summary>
    public enum ClientMessage : byte { Create = 1, Join, Resume, Pick, Ready, Input, Leave, Ping, Setup, Switch }

    /// <summary>Premier octet d'un message du serveur.</summary>
    public enum ServerMessage : byte { Room = 1, Refused, Start, Snapshot, Events, End, Pong }

    public enum Refusal { None, BadVersion, UnknownCode, RoomFull, ChampionTaken, HuntRunning, ServerFull, SeatLost, BadMessage, TooMany }

    public static class Limits
    {
        public const int Version = 8;
        /// <summary>Nombres d'arènes et de modes admis.</summary>
        public static readonly int Arenas = Rules.ArenaCount, Modes = Rules.ModeCount;
        public static readonly int EventTypes = Enum.GetValues(typeof(Coop.Sim.EventType)).Length;
        public const int Stages = (int)Stage.Quest + 1;
        public const int Seats = Hunt.MaxHeroes;
        public const int CodeLength = 5, TokenLength = 16;
        /// <summary>Lettres des codes, sans I, L ni O.</summary>
        public const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ";
        public const int MaxClientMessage = 64, MaxServerMessage = 8192;
        public const int StepsPerSnapshot = 3;
        public const int MaxEvents = 200;
        public const int MaxCountdown = 60;
        public const double MaxAngle = 64, MaxReach = 64;
        /// <summary>Tenues possibles par champion ; le serveur les transmet sans les connaître.</summary>
        public const int Skins = 16;
    }

    public sealed class SeatInfo
    {
        public bool Taken, Connected, Ready;
        public HeroId Hero;
        public Gear Gear;
        public int Skin;
    }

    /// <summary>La salle vue par un téléphone.</summary>
    public sealed class RoomInfo
    {
        public string Code = "";
        public int Seat;
        /// <summary>Place de la personne qui choisit l'arène et le mode.</summary>
        public int Host;
        /// <summary>Secondes avant le départ, 0 sans compte à rebours.</summary>
        public int Countdown;
        public ArenaId Arena;
        public ModeId Mode;
        /// <summary>Niveau de la traversée, 0 hors parcours.</summary>
        public int Level;
        /// <summary>Six places, dont seules les <see cref="Open"/> premières servent dans ce mode.</summary>
        public readonly SeatInfo[] Seats = { new SeatInfo(), new SeatInfo(), new SeatInfo(), new SeatInfo(), new SeatInfo(), new SeatInfo() };
        public readonly byte[] Token = new byte[Limits.TokenLength];

        public Rules Rules => Messages.RulesOf(Arena, Mode, Level);
        public int Open => Rules.Seats;

        public void Write(WireWriter w)
        {
            w.Byte((int)ServerMessage.Room);
            Messages.WriteCode(w, Code);
            w.Byte(Seat);
            w.Byte(Host);
            w.Byte(Countdown);
            w.Byte((int)Arena);
            w.Byte((int)Mode);
            w.Byte(Level);
            foreach (SeatInfo s in Seats)
            {
                w.Byte((s.Taken ? 1 : 0) | (s.Connected ? 2 : 0) | (s.Ready ? 4 : 0));
                w.Byte((int)s.Hero);
                w.Byte((int)s.Gear);
                w.Byte(s.Skin);
            }
            w.Bytes(Token, Limits.TokenLength);
        }

        /// <summary>Lit un message Room, octet de type déjà consommé.</summary>
        public void Read(WireReader r)
        {
            Code = Messages.ReadCode(r);
            Seat = r.Below(Limits.Seats);
            Host = r.Below(Limits.Seats);
            Countdown = r.Below(Limits.MaxCountdown + 1);
            Arena = Messages.ReadArena(r);
            Mode = Messages.ReadMode(r);
            Level = Messages.ReadLevel(r);
            foreach (SeatInfo s in Seats)
            {
                int flags = r.Below(8);
                s.Taken = (flags & 1) != 0;
                s.Connected = (flags & 2) != 0;
                s.Ready = (flags & 4) != 0;
                s.Hero = Messages.ReadHero(r);
                s.Gear = Messages.ReadGear(r);
                s.Skin = r.Below(Limits.Skins);
            }
            r.Bytes(Token, Limits.TokenLength);
            r.End();
        }
    }

    /// <summary>Composition d'une chasse, envoyée au départ et à la reprise.</summary>
    public sealed class StartInfo
    {
        public int Hunt, Index, Level;
        public ArenaId Arena;
        public ModeId Mode;
        public readonly HeroId[] Team = new HeroId[Limits.Seats];
        public readonly Gear[] Gear = new Gear[Limits.Seats];
        public readonly int[] Skin = new int[Limits.Seats];

        public Rules Rules => Messages.RulesOf(Arena, Mode, Level);

        /// <summary>Champions de la partie, sans les places inutiles à ce mode.</summary>
        public HeroId[] Line()
        {
            var line = new HeroId[Rules.Seats];
            Array.Copy(Team, line, line.Length);
            return line;
        }

        public void Write(WireWriter w)
        {
            w.Byte((int)ServerMessage.Start);
            w.UShort(Hunt);
            w.Byte(Index);
            w.Byte((int)Arena);
            w.Byte((int)Mode);
            w.Byte(Level);
            for (int i = 0; i < Limits.Seats; i++)
            {
                w.Byte((int)Team[i]);
                w.Byte((int)Gear[i]);
                w.Byte(Skin[i]);
            }
        }

        public void Read(WireReader r)
        {
            Hunt = r.UShort();
            Index = r.Below(Limits.Seats);
            Arena = Messages.ReadArena(r);
            Mode = Messages.ReadMode(r);
            Level = Messages.ReadLevel(r);
            for (int i = 0; i < Limits.Seats; i++)
            {
                Team[i] = Messages.ReadHero(r);
                Gear[i] = Messages.ReadGear(r);
                Skin[i] = r.Below(Limits.Skins);
            }
            if (Index >= Rules.Seats) throw new WireException("place hors du mode");
            r.End();
        }
    }

    public static class Messages
    {
        public static HeroId ReadHero(WireReader r) => (HeroId)r.Below(Config.HeroCount);

        public static Gear ReadGear(WireReader r) => (Gear)r.Below(Gears.Count);

        public static ArenaId ReadArena(WireReader r) => (ArenaId)r.Below(Limits.Arenas);

        public static ModeId ReadMode(WireReader r) => (ModeId)r.Below(Limits.Modes);

        public static int ReadLevel(WireReader r) => r.Below(Levels.Count + 1);

        public static Rules RulesOf(ArenaId arena, ModeId mode, int level) => level > 0 ? Levels.RulesOf(level) : new Rules(arena, mode);

        public static void WriteCode(WireWriter w, string code)
        {
            for (int i = 0; i < Limits.CodeLength; i++) w.Byte(i < code.Length && code[i] < 128 ? code[i] : '?');
        }

        public static string ReadCode(WireReader r)
        {
            var letters = new char[Limits.CodeLength];
            for (int i = 0; i < letters.Length; i++)
            {
                letters[i] = char.ToUpperInvariant((char)r.Byte());
                if (Limits.CodeAlphabet.IndexOf(letters[i]) < 0) letters[i] = '?';
            }
            return new string(letters);
        }

        /// <summary>Numéro puis ordres : déplacement, et angles présents selon les drapeaux.</summary>
        public static void WriteInput(WireWriter w, uint number, in Orders o)
        {
            w.Byte((int)ClientMessage.Input);
            w.UInt(number);
            w.Float(o.Mx);
            w.Float(o.Mz);
            w.Byte((o.Fire ? 1 : 0) | (o.Special ? 2 : 0) | (o.FireAngle.HasValue ? 4 : 0) |
                (o.SpecialAngle.HasValue ? 8 : 0) | (o.SpecialReach.HasValue ? 16 : 0) | (o.Pick > 0 ? 32 : 0));
            if (o.FireAngle.HasValue) w.Float(o.FireAngle.Value);
            if (o.SpecialAngle.HasValue) w.Float(o.SpecialAngle.Value);
            if (o.SpecialReach.HasValue) w.Float(o.SpecialReach.Value);
            if (o.Pick > 0) w.Byte(o.Pick - 1);
        }

        /// <summary>Lit un Input, octet de type déjà consommé. Le déplacement est ramené à une longueur d'au plus 1.</summary>
        public static Orders ReadInput(WireReader r, out uint number)
        {
            number = r.UInt();
            double mx = r.Float(), mz = r.Float();
            double length = Math.Sqrt(mx * mx + mz * mz);
            if (length > 1)
            {
                mx /= length;
                mz /= length;
            }
            int flags = r.Below(64);
            var o = new Orders { Mx = mx, Mz = mz, Fire = (flags & 1) != 0, Special = (flags & 2) != 0 };
            if ((flags & 4) != 0) o.FireAngle = Bounded(r, -Limits.MaxAngle, Limits.MaxAngle);
            if ((flags & 8) != 0) o.SpecialAngle = Bounded(r, -Limits.MaxAngle, Limits.MaxAngle);
            if ((flags & 16) != 0) o.SpecialReach = Bounded(r, 0, Limits.MaxReach);
            if ((flags & 32) != 0) o.Pick = 1 + r.Below(Coop.Sim.Tinkers.PerHero);
            r.End();
            return o;
        }

        private static double Bounded(WireReader r, double min, double max)
        {
            double v = r.Float();
            if (v < min || v > max) throw new WireException("valeur hors limites");
            return v;
        }

        public static void WriteEvent(WireWriter w, uint step, in SimEvent e)
        {
            w.UInt(step);
            w.Byte((int)e.Type);
            w.Byte((e.Amount != 0 ? 1 : 0) | (e.Angle != 0 ? 2 : 0) | (e.Radius != 0 ? 4 : 0) | (e.Flag ? 8 : 0));
            w.Float(e.X);
            w.Float(e.Z);
            if (e.Amount != 0) w.Float(e.Amount);
            if (e.Angle != 0) w.Float(e.Angle);
            if (e.Radius != 0) w.Float(e.Radius);
            w.Byte((int)e.Part);
            w.Byte((int)e.Attack);
            w.Byte((int)e.Hero);
            w.Byte((int)e.Stage);
            w.Byte(e.Index);
        }

        public static SimEvent ReadEvent(WireReader r, out uint step)
        {
            step = r.UInt();
            var e = new SimEvent { Type = (Coop.Sim.EventType)r.Below(Limits.EventTypes) };
            int flags = r.Below(16);
            e.Flag = (flags & 8) != 0;
            e.X = r.Float();
            e.Z = r.Float();
            if ((flags & 1) != 0) e.Amount = r.Float();
            if ((flags & 2) != 0) e.Angle = r.Float();
            if ((flags & 4) != 0) e.Radius = r.Float();
            e.Part = (Part)r.Below((int)Part.Critter + 1);
            e.Attack = (AttackKind)r.Below((int)AttackKind.Spit + 1);
            e.Hero = ReadHero(r);
            e.Stage = (Stage)r.Below(Limits.Stages);
            e.Index = r.Byte();
            if (Ranked(e.Type) && e.Index >= Limits.Seats) throw new WireException("rang de héros");
            return e;
        }

        /// <summary>Vrai si l'événement désigne un héros par son rang.</summary>
        public static bool Ranked(Coop.Sim.EventType type) => type == Coop.Sim.EventType.Swing || type == Coop.Sim.EventType.Super ||
            type == Coop.Sim.EventType.Hurt || type == Coop.Sim.EventType.Down || type == Coop.Sim.EventType.Revive ||
            type == Coop.Sim.EventType.Tinker;
    }
}
