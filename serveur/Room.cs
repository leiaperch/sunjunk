using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Coop.Net;
using Coop.Sim;

namespace Coop.Server
{
    /// <summary>Une salle de six places, dont le mode choisi ouvre une à six. Tout son état est protégé par <c>gate</c>.</summary>
    public sealed class Room
    {
        private sealed class Seat
        {
            public bool Taken, Ready;
            /// <summary>Vrai si cette personne a joué la dernière chasse.</summary>
            public bool Played;
            public Connection Connection;
            public byte[] Token;
            public HeroId Hero;
            public Gear Gear;
            public int Skin;
            public double GoneAt, HeardAt;
            public Orders Orders;
            public uint Number, ReceivedStep;
        }

        private const int LoopMs = 5;
        private const double MaxLag = 0.25, InputTimeout = 0.5, AwaySeconds = 2.5, GraceSeconds = 4, CountdownSeconds = 15;
        private static readonly HeroId[] Preferred = { HeroId.Magpie, HeroId.Roz, HeroId.Drip, HeroId.Carom, HeroId.Lido, HeroId.Bumper, HeroId.Mizzle, HeroId.Glare };

        public readonly string Code;
        private readonly Lobby lobby;
        private readonly object gate = new object();
        private readonly Seat[] seats = { new Seat(), new Seat(), new Seat(), new Seat(), new Seat(), new Seat() };
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private readonly Broadcast broadcast = new Broadcast();
        private readonly Orders[] inputs = new Orders[Limits.Seats];
        private Hunt hunt;
        private StartInfo start;
        private ArenaId arena;
        private ModeId mode;
        private uint step;
        private int hunts, host, level;
        private double activeAt, occupiedAt, launchAt = -1;
        private bool closed;

        public Room(Lobby lobby, string code)
        {
            this.lobby = lobby;
            Code = code;
        }

        private Rules Rules => Messages.RulesOf(arena, mode, level);

        private double Now => watch.Elapsed.TotalSeconds;

        public void Start() => Task.Run(Loop);

        public void Join(Connection c)
        {
            lock (gate)
            {
                int free = FreeSeat();
                if (closed) c.Refuse(Refusal.UnknownCode);
                else if (hunt != null) c.Refuse(Refusal.HuntRunning);
                else if (free < 0) c.Refuse(Refusal.RoomFull);
                else Sit(c, free);
            }
        }

        /// <summary>Première place libre du mode, dans l'équipe la moins remplie ; -1 si tout est pris.</summary>
        private int FreeSeat()
        {
            Rules rules = Rules;
            int best = -1, fewest = int.MaxValue;
            for (int i = 0; i < rules.Seats; i++)
            {
                if (seats[i].Taken) continue;
                int side = i / rules.SideSize, people = 0;
                for (int k = 0; k < rules.SideSize; k++) people += seats[side * rules.SideSize + k].Taken ? 1 : 0;
                if (people >= fewest) continue;
                best = i;
                fewest = people;
            }
            return best;
        }

        /// <summary>Vrai si un champion est déjà pris dans l'équipe de cette place.</summary>
        private bool Used(HeroId hero, int index)
        {
            int size = Rules.SideSize, first = index / size * size;
            for (int i = first; i < first + size; i++)
                if (i != index && seats[i].Taken && seats[i].Hero == hero) return true;
            return false;
        }

        private void Sit(Connection c, int index)
        {
            Seat s = seats[index];
            s.Hero = FreeHero(index);
            s.Gear = Gear.None;
            s.Skin = 0;
            s.Taken = true;
            s.Ready = s.Played = false;
            s.Token = RandomNumberGenerator.GetBytes(Limits.TokenLength);
            Attach(c, index);
            SendRoom();
        }

        private HeroId FreeHero(int index) => Array.Find(Preferred, id => !Used(id, index));

        private void Attach(Connection c, int index)
        {
            Seat s = seats[index];
            s.Connection = c;
            s.Orders = default;
            s.Number = 0;
            s.HeardAt = Now;
            c.Room = this;
            c.Seat = index;
            activeAt = occupiedAt = Now;
            if (hunt != null) hunt.Heroes[index].IsBot = false;
        }

        public void Resume(Connection c, byte[] token)
        {
            lock (gate)
            {
                int index = closed ? -1 : Array.FindIndex(seats, s => s.Taken && CryptographicOperations.FixedTimeEquals(s.Token, token));
                if (index < 0)
                {
                    c.Refuse(Refusal.SeatLost);
                    return;
                }
                seats[index].Connection?.Close();
                Attach(c, index);
                SendRoom();
                if (hunt != null) SendStart(index);
                else if (seats[index].Played) SendEnding(index);
            }
        }

        /// <summary>Rejoue le départ, le dernier état et la fin pour qui a manqué le bilan.</summary>
        private void SendEnding(int index)
        {
            SendStart(index);
            broadcast.SendTo(seats[index].Connection, step, 0, 0);
            seats[index].Connection.Send(new[] { (byte)ServerMessage.End });
        }

        public void Disconnected(Connection c)
        {
            lock (gate)
            {
                Seat s = SeatOf(c);
                if (s == null) return;
                Drop(s, c.Seat);
                SendRoom();
            }
        }

        private Seat SeatOf(Connection c) => c.Seat >= 0 && seats[c.Seat].Connection == c ? seats[c.Seat] : null;

        /// <summary>La place reste réservée ; un bot tient le champion.</summary>
        private void Drop(Seat s, int index)
        {
            s.Connection = null;
            s.GoneAt = Now;
            if (hunt != null) hunt.Heroes[index].IsBot = true;
        }

        public void Handle(Connection c, ClientMessage type, WireReader r)
        {
            lock (gate)
            {
                Seat s = SeatOf(c);
                if (s == null || closed) return;
                try
                {
                    Apply(c, s, type, r);
                }
                catch (Exception e) when (!(e is WireException))
                {
                    Break(e);
                }
            }
        }

        private void Apply(Connection c, Seat s, ClientMessage type, WireReader r)
        {
            switch (type)
            {
                case ClientMessage.Input: Input(s, r); break;
                case ClientMessage.Pick: Pick(c, s, r); break;
                case ClientMessage.Setup: Setup(c, r); break;
                case ClientMessage.Switch: Switch(c, s, r); break;
                case ClientMessage.Ready: Ready(c, s, r); break;
                case ClientMessage.Leave: Leave(c, s, r); break;
                default: throw new WireException("message inattendu");
            }
        }

        /// <summary>L'hôte prêt lance un compte à rebours ; tout le monde prêt, la chasse part aussitôt.</summary>
        private void Ready(Connection c, Seat s, WireReader r)
        {
            bool ready = r.Bool();
            r.End();
            if (hunt != null) return;
            s.Ready = ready;
            activeAt = Now;
            if (c.Seat == host) launchAt = ready ? Now + CountdownSeconds : -1;
            SendRoom();
            TryStart();
        }

        private void Leave(Connection c, Seat s, WireReader r)
        {
            r.End();
            Drop(s, c.Seat);
            s.Taken = s.Ready = false;
            c.Close();
            SendRoom();
            TryStart();
        }

        private void Setup(Connection c, WireReader r)
        {
            ArenaId nextArena = Messages.ReadArena(r);
            ModeId nextMode = Messages.ReadMode(r);
            int nextLevel = Messages.ReadLevel(r);
            r.End();
            if (hunt != null || c.Seat != host) return;
            activeAt = Now;
            Rules next = Messages.RulesOf(nextArena, nextMode, nextLevel);
            if (Array.FindAll(seats, s => s.Taken).Length > next.Seats)
            {
                c.Send(new[] { (byte)ServerMessage.Refused, (byte)Refusal.TooMany });
                return;
            }
            level = nextLevel;
            arena = next.Arena;
            mode = next.Mode;
            Arrange();
            foreach (Seat s in seats) s.Ready = false;
            launchAt = -1;
            SendRoom();
        }

        /// <summary>Ramène tout le monde dans les places du mode, puis rend les champions uniques par équipe.</summary>
        private void Arrange()
        {
            for (int i = Rules.Seats; i < seats.Length; i++)
                if (seats[i].Taken) Move(i, FreeSeat());
            for (int i = 0; i < Rules.Seats; i++)
                if (seats[i].Taken && Used(seats[i].Hero, i)) Change(i);
        }

        private void Change(int index)
        {
            seats[index].Hero = FreeHero(index);
            seats[index].Gear = Gear.None;
            seats[index].Skin = 0;
        }

        private void Move(int from, int to)
        {
            (seats[from], seats[to]) = (seats[to], seats[from]);
            if (seats[to].Connection != null) seats[to].Connection.Seat = to;
            if (host == from) host = to;
        }

        /// <summary>Passe dans l'autre équipe s'il y reste une place.</summary>
        private void Switch(Connection c, Seat s, WireReader r)
        {
            r.End();
            Rules rules = Rules;
            if (hunt != null || !rules.Versus) return;
            int first = c.Seat < rules.SideSize ? rules.SideSize : 0;
            int free = Array.FindIndex(seats, first, rules.SideSize, o => !o.Taken);
            if (free < 0) return;
            activeAt = Now;
            if (c.Seat == host) launchAt = -1;
            Move(c.Seat, free);
            if (Used(s.Hero, free)) Change(free);
            s.Ready = false;
            SendRoom();
        }

        private void Input(Seat s, WireReader r)
        {
            Orders o = Messages.ReadInput(r, out uint number);
            if (hunt == null || number <= s.Number) return;
            // Un coup ou un super attend le prochain pas, même si un autre message arrive avant.
            if (s.Orders.Fire && !o.Fire)
            {
                o.Fire = true;
                o.FireAngle = s.Orders.FireAngle;
            }
            if (s.Orders.Special && !o.Special)
            {
                o.Special = true;
                o.SpecialAngle = s.Orders.SpecialAngle;
                o.SpecialReach = s.Orders.SpecialReach;
            }
            if (o.Pick == 0) o.Pick = s.Orders.Pick;
            s.Orders = o;
            s.Number = number;
            s.ReceivedStep = step;
            s.HeardAt = Now;
            if (o.Fire || o.Special || o.Pick > 0 || o.Mx != 0 || o.Mz != 0) activeAt = Now;
        }

        private void Pick(Connection c, Seat s, WireReader r)
        {
            HeroId hero = Messages.ReadHero(r);
            Gear gear = Messages.ReadGear(r);
            int skin = r.Below(Limits.Skins);
            r.End();
            if (hunt != null || (int)hero >= Config.Playable) return;
            activeAt = Now;
            if (Used(hero, c.Seat))
            {
                c.Send(new[] { (byte)ServerMessage.Refused, (byte)Refusal.ChampionTaken });
                return;
            }
            s.Hero = hero;
            s.Gear = gear;
            s.Skin = skin;
            s.Ready = false;
            if (c.Seat == host) launchAt = -1;
            SendRoom();
        }

        private void SendRoom()
        {
            // L'hôte qui part cède sa place à la première personne présente.
            if (!seats[host].Taken) Promote();
            var info = new RoomInfo { Code = Code, Host = host, Arena = arena, Mode = mode, Level = level, Countdown = Remaining() };
            for (int i = 0; i < seats.Length; i++)
            {
                Seat s = seats[i];
                SeatInfo seat = info.Seats[i];
                seat.Taken = s.Taken;
                seat.Connected = s.Connection != null;
                seat.Ready = s.Ready;
                seat.Hero = s.Hero;
                seat.Gear = s.Gear;
                seat.Skin = s.Skin;
            }
            var w = new WireWriter(128);
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i].Connection == null) continue;
                info.Seat = i;
                seats[i].Token.CopyTo(info.Token, 0);
                w.Reset();
                info.Write(w);
                seats[i].Connection.Send(w.ToArray());
            }
        }

        private void Promote()
        {
            host = Math.Max(0, Array.FindIndex(seats, s => s.Connection != null));
            launchAt = seats[host].Ready ? Now + CountdownSeconds : -1;
        }

        private int Remaining() => hunt != null || launchAt < 0 ? 0 : (int)Math.Ceiling(Math.Clamp(launchAt - Now, 1, CountdownSeconds));

        /// <summary>Lance la chasse si toutes les personnes présentes sont prêtes, ou à la fin du compte à rebours.</summary>
        private void TryStart()
        {
            if (hunt != null || closed) return;
            bool someone = false, all = true;
            foreach (Seat s in seats)
            {
                if (s.Connection != null)
                {
                    someone = true;
                    all &= s.Ready;
                }
                // Une coupure brève ne fait pas partir la chasse sans la personne.
                else if (s.Taken && Now - s.GoneAt < GraceSeconds) return;
            }
            if (someone && (all || launchAt >= 0 && Now >= launchAt)) Launch();
        }

        private void Compose()
        {
            start = new StartInfo { Hunt = ++hunts, Arena = arena, Mode = mode, Level = level };
            Rules rules = Rules;
            for (int i = 0; i < rules.Seats; i++)
            {
                Seat s = seats[i];
                if (!s.Taken)
                {
                    // Les champions restants vont aux bots.
                    int first = i / rules.SideSize * rules.SideSize;
                    start.Team[i] = Array.Find(Preferred, id => !Used(id, i) && Array.IndexOf(start.Team, id, first, i - first) < 0);
                    continue;
                }
                start.Team[i] = s.Hero;
                start.Gear[i] = s.Gear;
                start.Skin[i] = s.Skin;
            }
        }

        private void Launch()
        {
            Compose();
            launchAt = -1;
            uint seed = (uint)RandomNumberGenerator.GetInt32(1, int.MaxValue);
            hunt = new Hunt(start.Line(), -1, seed, gear: start.Gear, rules: start.Rules);
            step = 0;
            broadcast.Clear();
            for (int i = 0; i < hunt.Heroes.Count; i++)
            {
                Seat s = seats[i];
                hunt.Heroes[i].IsBot = s.Connection == null;
                s.Orders = default;
                s.Ready = false;
                s.Played = s.Taken;
                s.HeardAt = Now;
                if (s.Connection != null) SendStart(i);
            }
            broadcast.Collect(hunt, step);
        }

        private void SendStart(int index)
        {
            var w = new WireWriter(32);
            start.Index = index;
            start.Write(w);
            seats[index].Connection.Send(w.ToArray());
        }

        private async Task Loop()
        {
            double last = Now, owed = 0;
            try
            {
                while (true)
                {
                    await Task.Delay(LoopMs);
                    lock (gate)
                    {
                        double now = Now, speed = lobby.Options.Speed;
                        owed = hunt == null ? 0 : Math.Min(MaxLag * speed, owed + (now - last) * speed);
                        last = now;
                        for (; owed >= Config.Step && hunt != null; owed -= Config.Step) Advance();
                        Sweep(now);
                        if (closed) return;
                    }
                }
            }
            catch (Exception e)
            {
                lock (gate) Break(e);
            }
        }

        private void Advance()
        {
            for (int i = 0; i < hunt.Heroes.Count; i++)
            {
                Seat s = seats[i];
                double silence = s.Connection == null ? double.MaxValue : Now - s.HeardAt;
                bool fresh = silence < InputTimeout;
                // Une appli en arrière-plan reste connectée sans rien envoyer.
                hunt.Heroes[i].IsBot = silence > AwaySeconds;
                inputs[i] = fresh ? s.Orders : default;
                s.Orders.Fire = s.Orders.Special = false;
                s.Orders.Pick = 0;
            }
            hunt.Step(Config.Step, inputs);
            step++;
            broadcast.Collect(hunt, step);
            if (step % Limits.StepsPerSnapshot == 0 || hunt.Over) Flush();
            if (hunt.Over) Finish();
        }

        private void Flush()
        {
            broadcast.Capture(hunt);
            foreach (Seat s in seats)
                if (s.Connection != null) broadcast.SendTo(s.Connection, step, s.Number, (int)(step - s.ReceivedStep));
            broadcast.ClearEvents();
        }

        private void Finish()
        {
            Log.Write("salle " + Code + " " + mode + " " + (hunt.Stage == Stage.Won ? "gagnée" : "perdue") + " en " + (int)hunt.Time + " s");
            hunt = null;
            activeAt = Now;
            foreach (Seat s in seats) s.Connection?.Send(new[] { (byte)ServerMessage.End });
            SendRoom();
        }

        /// <summary>Libère les places abandonnées et ferme la salle vide ou inactive.</summary>
        private void Sweep(double now)
        {
            if (closed) return;
            bool someone = false, freed = false;
            foreach (Seat s in seats)
            {
                someone |= s.Connection != null;
                if (hunt != null || !s.Taken || s.Connection != null || now - s.GoneAt < lobby.Options.SeatSeconds) continue;
                s.Taken = false;
                freed = true;
            }
            if (hunt == null && seats[host].Taken && seats[host].Connection == null && someone && now - seats[host].GoneAt > GraceSeconds)
            {
                Promote();
                freed = true;
            }
            if (freed) SendRoom();
            TryStart();
            if (someone) occupiedAt = now;
            if (!Array.Exists(seats, s => s.Taken) || now - occupiedAt > lobby.Options.EmptySeconds || now - activeAt > lobby.Options.IdleSeconds) Shut();
        }

        private void Break(Exception e)
        {
            Log.Write("salle " + Code + " en erreur : " + e.GetType().Name + " " + e.StackTrace);
            Shut();
        }

        private void Shut()
        {
            closed = true;
            hunt = null;
            foreach (Seat s in seats) s.Connection?.Close();
            lobby.Remove(this);
        }
    }
}
