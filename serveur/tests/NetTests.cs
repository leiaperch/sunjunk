using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Coop.Demo;
using Coop.Net;
using Coop.Server;
using Coop.Sim;
using Microsoft.AspNetCore.Builder;

namespace Coop.Tests
{
    /// <summary>Serveur réel, clients réels, horloge de jeu trois fois plus rapide.</summary>
    public static class NetTests
    {
        private const int Speed = 3;
        private static int Port = 5290;
        private static string Direct => "ws://127.0.0.1:" + Port;
        private static readonly Stopwatch Watch = Stopwatch.StartNew();

        private sealed class Client
        {
            public readonly Online Online = new Online();
            public readonly Dictionary<Coop.Sim.EventType, int> Events = new Dictionary<Coop.Sim.EventType, int>();
            public readonly string Url;
            public Proxy Proxy;
            public bool Idle;
            public double Last = Watch.Elapsed.TotalSeconds;

            public Client(string url) => Url = url;

            public void Tick()
            {
                double now = Watch.Elapsed.TotalSeconds, dt = (now - Last) * Speed;
                Last = now;
                if (!Idle) Player.Play(Online, dt);
                Online.Tick(dt);
                List<SimEvent> events = Online.Replica?.Hunt.Events;
                if (events == null) return;
                foreach (SimEvent e in events) Events[e.Type] = Events.GetValueOrDefault(e.Type) + 1;
                events.Clear();
            }
        }

        public static void Run() => Serve(5290, () =>
        {
            Refusals();
            Hostile();
            FullHunt();
        });

        /// <summary>Coupures, départs et comptes à rebours, sur un autre port pour tourner en même temps que le reste.</summary>
        public static void EachMode() => Serve(5490, Modes);

        public static void Rooms() => Serve(5390, () =>
        {
            Groups();
            Emptied();
            InputFlood();
            HostGone();
            CountdownAndReturn();
        });

        private static void Serve(int port, Action tests)
        {
            Port = port;
            var options = new Options
            {
                Host = "127.0.0.1", Port = Port, Speed = Speed, MaxPerAddress = 40, OpensPerMinute = 1000,
                EmptySeconds = 3, SeatSeconds = 25,
            };
            WebApplication app = ServerApp.Build(options);
            app.StartAsync().Wait();
            try
            {
                Health("ok 0");
                tests();
                Thread.Sleep(4500);
                Health("ok 0");
            }
            finally
            {
                app.StopAsync().Wait(5000);
            }
        }

        private static void Health(string expected)
        {
            using var http = new HttpClient();
            string got = http.GetStringAsync("http://127.0.0.1:" + Port + "/sante").Result;
            Check.That(got == expected, "/sante : " + got + " au lieu de " + expected);
        }

        /// <summary>Fait tourner les clients jusqu'à la condition, ou échoue après le délai réel.</summary>
        private static bool Until(Func<bool> done, double seconds, params Client[] clients)
        {
            double end = Watch.Elapsed.TotalSeconds + seconds;
            while (Watch.Elapsed.TotalSeconds < end)
            {
                foreach (Client c in clients) c.Tick();
                if (done()) return true;
                Thread.Sleep(5);
            }
            return false;
        }

        private static Client Host()
        {
            var c = new Client(Direct);
            c.Online.Create(Direct);
            Check.That(Until(() => c.Online.State == LinkState.InRoom, 5, c), "création de salle");
            return c;
        }

        private static Client Joined(string url, string code, params Client[] others)
        {
            var c = new Client(url);
            c.Online.Join(url, code);
            Until(() => c.Online.State == LinkState.InRoom || c.Online.State == LinkState.Lost, 5, others.Append(c).ToArray());
            return c;
        }

        private static void Refused(Client c, Refusal why) =>
            Check.That(c.Online.State == LinkState.Lost && c.Online.Refusal == why,
                $"refus attendu {why}, obtenu {c.Online.State} {c.Online.Refusal}");

        private static void Refusals()
        {
            Refused(Joined(Direct, "ZZZZZ"), Refusal.UnknownCode);
            Client host = Host();
            string code = host.Online.Room.Code;
            Check.That(code.Length == 5 && code.All(Limits.CodeAlphabet.Contains), "code " + code);
            Client second = Joined(Direct, code.ToLowerInvariant(), host);
            Client third = Joined(Direct, code, host, second);
            Client[] all = { host, second, third };
            Refused(Joined(Direct, code, all), Refusal.RoomFull);
            Taken(all);
            Settings(all);
            Version(code);
            foreach (Client c in all) c.Online.Leave();
            Thread.Sleep(200);
        }

        private static void Taken(Client[] all)
        {
            HeroId mine = all[0].Online.Room.Seats[0].Hero;
            all[1].Online.Pick(mine, Gear.None);
            Check.That(Until(() => all[1].Online.Refusal == Refusal.ChampionTaken, 3, all), "champion pris");
            Check.That(all[1].Online.State == LinkState.InRoom && all[1].Online.Room.Seats[1].Hero != mine, "resté dans la salle");
            Check.That(all[0].Online.Room.Seats.Take(3).Select(s => s.Hero).Distinct().Count() == 3, "champions sans doublon");
        }

        private static void Settings(Client[] all)
        {
            all[1].Online.Setup(ArenaId.Yard, ModeId.Swarm);
            Until(() => false, 0.3, all);
            Check.That(all[0].Online.Room.Arena == ArenaId.Dunes, "réglage refusé à un invité");
            all[0].Online.Setup(ArenaId.Pools, ModeId.Rage);
            Check.That(Until(() => all[2].Online.Room.Arena == ArenaId.Pools && all[2].Online.Room.Mode == ModeId.Rage, 3, all),
                "réglage de l'hôte transmis");
            Sides(all);
            all[0].Online.Leave();
            Check.That(Until(() => all[1].Online.Room.Host == 1, 3, all[1], all[2]), "nouvel hôte");
        }

        /// <summary>Duel refusé à trois, équipes et champions en 3 contre 3, retour à un niveau à trois.</summary>
        private static void Sides(Client[] all)
        {
            all[0].Online.Setup(ArenaId.Dunes, ModeId.Duel);
            Check.That(Until(() => all[0].Online.Refusal == Refusal.TooMany, 3, all) && all[0].Online.State == LinkState.InRoom, "duel refusé à trois");
            all[0].Online.Setup(ArenaId.Yard, ModeId.Sunfight);
            Check.That(Until(() => all.All(c => c.Online.Room.Mode == ModeId.Sunfight), 3, all), "affrontement choisi");
            all[2].Online.Switch();
            Check.That(Until(() => all[2].Online.Room.Seat >= 3 && all[0].Online.Room.Seats[3].Taken, 3, all), "passé en face");
            HeroId same = all[0].Online.Room.Seats[0].Hero;
            all[2].Online.Pick(same, Gear.None);
            Check.That(Until(() => all[0].Online.Room.Seats[3].Hero == same, 3, all), "même champion en face");
            all[0].Online.Setup(4);
            Check.That(Until(() => all.All(c => c.Online.Room.Level == 4), 3, all), "niveau choisi");
            RoomInfo room = all[0].Online.Room;
            Check.That(room.Mode == ModeId.Crab && all[2].Online.Room.Seat == 2 && !room.Seats[3].Taken, "revenu à trois places");
            Check.That(room.Seats.Take(3).Select(s => s.Hero).Distinct().Count() == 3, "champions de nouveau distincts");
        }

        /// <summary>Une partie à trois personnes de chaque mode lancée jusqu'à recevoir du mouvement.</summary>
        private static void Modes()
        {
            foreach (ModeId mode in new[] { ModeId.Sunfight, ModeId.Convoy, ModeId.Harvest, ModeId.Guard, ModeId.Crab, ModeId.Ostrich, ModeId.Cat, ModeId.Caterpillar, ModeId.Octopus, ModeId.Mole, ModeId.Nests })
            {
                Client[] now = { Host() };
                now[0].Online.Setup(ArenaId.Dunes, mode);
                Until(() => now[0].Online.Room.Mode == mode, 3, now);
                now[0].Online.Ready(true);
                Check.That(Until(() => now[0].Online.State == LinkState.Hunting && now[0].Online.Replica.Hunt.Time > 12, 20, now), "partie " + mode);
                Hunt hunt = now[0].Online.Replica.Hunt;
                Check.That(hunt.Rules.Mode == mode && hunt.Heroes.Count == hunt.Rules.Seats, "champions de " + mode);
                Check.That(!hunt.Rules.Versus || hunt.Versus.Beat != Beat.Ready, "manche commencée " + mode);
                Check.That(hunt.Rules.Boss == false || hunt.Critters.Contains(hunt.Quest.Boss), "monstre de " + mode);
                now[0].Online.Leave();
            }
        }

        private static ClientWebSocket Raw()
        {
            var socket = new ClientWebSocket();
            socket.ConnectAsync(new Uri(Direct + "/ws"), CancellationToken.None).Wait(3000);
            return socket;
        }

        private static void Write(ClientWebSocket socket, byte[] data) =>
            socket.SendAsync(data, WebSocketMessageType.Binary, true, CancellationToken.None).Wait(3000);

        /// <summary>Premier message reçu, ou nul si le serveur ferme.</summary>
        private static byte[] Read(ClientWebSocket socket)
        {
            var buffer = new byte[512];
            using var limit = new CancellationTokenSource(5000);
            try
            {
                WebSocketReceiveResult got = socket.ReceiveAsync(new ArraySegment<byte>(buffer), limit.Token).Result;
                return got.MessageType == WebSocketMessageType.Close ? null : buffer.AsSpan(0, got.Count).ToArray();
            }
            catch (AggregateException)
            {
                return null;
            }
        }

        private static bool IsRefusal(byte[] m, Refusal why) => m != null && m.Length == 2 && m[0] == (byte)ServerMessage.Refused && m[1] == (byte)why;

        private static void Version(string code)
        {
            using ClientWebSocket socket = Raw();
            var w = new WireWriter(16);
            w.Byte((int)ClientMessage.Join);
            w.Byte(Limits.Version + 1);
            Messages.WriteCode(w, code);
            Write(socket, w.ToArray());
            Check.That(IsRefusal(Read(socket), Refusal.BadVersion), "mauvaise version");
        }

        private static void Hostile()
        {
            var random = new Random(3);
            for (int i = 0; i < 12; i++)
            {
                using ClientWebSocket socket = Raw();
                var noise = new byte[i == 0 ? 4000 : random.Next(1, 60)];
                random.NextBytes(noise);
                if (i % 2 == 1) noise[0] = (byte)(1 + i % 9);
                Write(socket, noise);
                byte[] answer = Read(socket);
                Check.That(answer == null || answer[0] == (byte)ServerMessage.Refused || answer[0] == (byte)ServerMessage.Room, "bruit " + i);
            }
            Flood();
        }

        private static void Flood()
        {
            using ClientWebSocket socket = Raw();
            var ping = new byte[] { (byte)ClientMessage.Ping, 0, 0, 0, 0 };
            byte[] last = null;
            try
            {
                for (int i = 0; i < 600; i++) Write(socket, ping);
                for (int i = 0; i < 700; i++)
                {
                    last = Read(socket);
                    if (last == null || last[0] == (byte)ServerMessage.Refused) break;
                }
            }
            catch (AggregateException) { }
            Check.That(last == null || IsRefusal(last, Refusal.BadMessage), "débit de messages non borné");
        }

        private static void FullHunt()
        {
            var proxies = new[] { new Proxy(Port + 1, Port, 13, 7), new Proxy(Port + 2, Port, 13, 7), new Proxy(Port + 3, Port, 13, 7) };
            var clients = new Client[3];
            try
            {
                for (int i = 0; i < 3; i++) clients[i] = new Client("ws://127.0.0.1:" + (Port + 1 + i)) { Proxy = proxies[i] };
                Play(clients);
            }
            finally
            {
                foreach (Client c in clients) c?.Online.Leave();
                foreach (Proxy p in proxies) p.Dispose();
            }
        }

        private static void Start(Client[] all)
        {
            all[0].Online.Create(all[0].Url);
            Check.That(Until(() => all[0].Online.Room != null, 5, all), "salle à travers le relais");
            for (int i = 1; i < 3; i++)
            {
                Client next = all[i];
                next.Online.Join(next.Url, all[0].Online.Room.Code);
                Until(() => next.Online.State == LinkState.InRoom, 5, all);
            }
            Check.That(Until(() => all.All(c => c.Online.State == LinkState.InRoom), 5, all), "trois personnes en salle");
            all[0].Online.Setup(ArenaId.Dunes, ModeId.Hunt);
            Until(() => false, 0.3, all);
            foreach (Client c in all) c.Online.Ready(true);
            Check.That(Until(() => all.All(c => c.Online.State == LinkState.Hunting && c.Online.Replica.Ready), 5, all), "départ");
        }

        private static void Play(Client[] all)
        {
            Start(all);
            double began = Watch.Elapsed.TotalSeconds;
            long[] before = all.Select(c => c.Online.ReceivedBytes).ToArray();
            for (int i = 0; i < 3; i++)
                Check.That(all[i].Online.Replica.Hunt.Player == all[i].Online.Replica.Hunt.Heroes[i], "champion local de la place " + i);
            Prediction(all);
            Until(() => false, 6, all);
            Recovery(all);
            MissedEnding(all);
            Check.That(Until(() => all.All(c => c.Online.State == LinkState.InRoom && c.Online.Replica.Hunt.Over), 200, all),
                "chasse terminée et retour en salle : " + string.Join(" ", all.Select(c => c.Online.State + " " + c.Online.Replica?.Hunt.Time)));
            Report(all, before, Watch.Elapsed.TotalSeconds - began);
            Again(all);
        }

        private static Hero Mine(Client c) => c.Online.Replica.Hunt.Player;

        /// <summary>Le champion local part dès la première image et finit là où le serveur le voit.</summary>
        private static void Prediction(Client[] all)
        {
            Client mover = all[1];
            mover.Idle = true;
            mover.Online.Send(default);
            Until(() => false, 0.5, all);
            double x = Mine(mover).X, z = Mine(mover).Z;
            mover.Online.Send(new Orders { Mz = -1 });
            Thread.Sleep(17);
            mover.Tick();
            Check.That(Math.Abs(Mine(mover).Z - z) > 0.05, "le champion local ne part pas tout de suite");
            Until(() => false, 0.4, all);
            mover.Online.Send(default);
            Until(() => false, 0.8, all);
            Hero seen = all[0].Online.Replica.Hunt.Heroes[1];
            double gap = Geo.Distance(Mine(mover), seen);
            Console.WriteLine($"prédiction : {Math.Abs(Mine(mover).Z - z):0.0} m parcourus, écart final {gap:0.000} m entre les deux téléphones");
            Check.That(gap < 0.3 && Geo.Distance(seen, new Vec(x, z)) > 1, "position locale différente de celle du serveur : " + gap);
            mover.Idle = false;
        }

        private static void Recovery(Client[] all)
        {
            Client victim = all[2];
            HeroId id = Mine(victim).Id;
            Replica replica = victim.Online.Replica;
            victim.Proxy.Cut();
            Check.That(Until(() => victim.Online.State == LinkState.Reconnecting, 8, all), "coupure non vue : " + victim.Online.State);
            Check.That(Until(() => all[0].Online.Replica.Hunt.Heroes[2].IsBot, 5, all), "le bot ne reprend pas");
            victim.Proxy.Restore();
            Check.That(Until(() => victim.Online.State == LinkState.Hunting, 8, all), "reprise : " + victim.Online.State + " " + victim.Online.Error);
            Check.That(victim.Online.Replica == replica && Mine(victim).Id == id, "même chasse, même champion");
            Check.That(Until(() => !all[0].Online.Replica.Hunt.Heroes[2].IsBot, 5, all), "la personne ne reprend pas son champion");
        }

        /// <summary>Une personne coupée pendant les derniers instants retrouve quand même la fin et son butin.</summary>
        private static void MissedEnding(Client[] all)
        {
            Hunt seen = all[0].Online.Replica.Hunt;
            Until(() => seen.Lizard.Life < 0.04 || seen.Over, 150, all);
            Check.That(!seen.Over, "chasse finie avant la coupure");
            all[2].Proxy.Cut();
            Check.That(Until(() => all[0].Online.Replica.Hunt.Over && all[0].Online.State == LinkState.InRoom, 60, all), "fin vue par l'hôte");
            Check.That(!all[2].Online.Replica.Hunt.Over, "la coupure n'a rien caché");
            all[2].Proxy.Restore();
        }

        private static void Groups()
        {
            string Of(string ip) => ServerApp.Group(System.Net.IPAddress.Parse(ip));
            Check.That(Of("::ffff:203.0.113.7") == Of("203.0.113.7"), "IPv4 déguisée en IPv6");
            Check.That(Of("2001:db8:1:2::1") == Of("2001:db8:1:2:ffff::9"), "même foyer IPv6");
            Check.That(Of("2001:db8:1:2::1") != Of("2001:db8:1:3::1"), "foyers IPv6 différents");
        }

        private static void Emptied()
        {
            Client host = Host();
            string code = host.Online.Room.Code;
            host.Online.Leave();
            Thread.Sleep(1500);
            Refused(Joined(Direct, code), Refusal.UnknownCode);
        }

        /// <summary>Un trop-plein de commandes est jeté sans couper la personne.</summary>
        private static void InputFlood()
        {
            Client host = Host();
            host.Idle = true;
            using ClientWebSocket socket = Raw();
            var w = new WireWriter(16);
            w.Byte((int)ClientMessage.Join);
            w.Byte(Limits.Version);
            Messages.WriteCode(w, host.Online.Room.Code);
            Write(socket, w.ToArray());
            Check.That(Read(socket)?[0] == (byte)ServerMessage.Room, "entrée en salle à la main");
            for (uint i = 1; i <= 1500; i++)
            {
                w.Reset();
                Messages.WriteInput(w, i, default);
                Write(socket, w.ToArray());
            }
            Until(() => false, 0.5, host);
            Check.That(host.Online.Room.Seats[1].Connected, "commandes en trop : personne coupée");
            host.Online.Leave();
        }

        private static void HostGone()
        {
            using var proxy = new Proxy(Port + 1, Port, 5, 2);
            var host = new Client("ws://127.0.0.1:" + (Port + 1)) { Proxy = proxy };
            host.Online.Create(host.Url);
            Until(() => host.Online.Room != null, 5, host);
            Client guest = Joined(Direct, host.Online.Room.Code, host);
            proxy.Cut();
            Check.That(Until(() => guest.Online.Room.Host == 1, 20, guest), "hôte coupé jamais remplacé");
            guest.Online.Setup(ArenaId.Yard, ModeId.Rage);
            Check.That(Until(() => guest.Online.Room.Arena == ArenaId.Yard, 3, guest), "le nouvel hôte ne peut rien régler");
            guest.Online.Leave();
            host.Online.Leave();
        }

        private static void CountdownAndReturn()
        {
            using var proxy = new Proxy(Port + 1, Port, 5, 2);
            Client host = Host();
            Client guest = Joined("ws://127.0.0.1:" + (Port + 1), host.Online.Room.Code, host);
            host.Online.Ready(true);
            Check.That(Until(() => guest.Online.Room.Countdown > 0, 3, host, guest), "compte à rebours non annoncé");
            host.Online.Ready(false);
            Check.That(Until(() => guest.Online.Room.Countdown == 0, 3, host, guest), "compte à rebours non annulé");
            host.Online.Ready(true);
            double from = Watch.Elapsed.TotalSeconds;
            Check.That(Until(() => host.Online.State == LinkState.Hunting && guest.Online.State == LinkState.Hunting && guest.Online.Replica.Ready, 20, host, guest),
                "départ sans le retardataire");
            Check.That(Watch.Elapsed.TotalSeconds - from > 12, "départ trop tôt");

            HeroId hero = Mine(guest).Id;
            string ticket = guest.Online.Ticket;
            proxy.Cut();
            Until(() => false, 2, host);
            var again = new Client(Direct);
            Check.That(!new Online().Return(Direct, "ABC") && !new Online().Return(Direct, "ABCDE***"), "ticket abîmé accepté");
            Check.That(again.Online.Return(Direct, ticket), "ticket refusé");
            Check.That(Until(() => again.Online.State == LinkState.Hunting && again.Online.Replica != null && again.Online.Replica.Ready, 8, host, again),
                "retour après fermeture du jeu : " + again.Online.State + " " + again.Online.Refusal);
            Check.That(again.Online.Replica != null && Mine(again).Id == hero, "retour avec un autre champion");
            again.Online.Leave();
            host.Online.Leave();
            guest.Online.Leave();
        }

        private static void Report(Client[] all, long[] before, double real)
        {
            Hunt hunt = all[0].Online.Replica.Hunt;
            double game = hunt.Time;
            for (int i = 0; i < 3; i++)
            {
                long bytes = all[i].Online.ReceivedBytes - before[i];
                Console.WriteLine($"client {i + 1} : {bytes / game:0} octets par seconde de jeu, ping {all[i].Online.PingMs} ms réels");
                Loot a = hunt.Haul(), b = all[i].Online.Replica.Hunt.Haul();
                Check.That(a.Horns == b.Horns && a.Tail == b.Tail && a.Machine == b.Machine && a.Scrap == b.Scrap, "butin identique");
            }
            Console.WriteLine($"chasse {hunt.Stage} en {game:0} s de jeu, {real:0} s réelles");
            // La troisième personne a manqué les événements pendant sa coupure.
            foreach (var pair in all[0].Events)
                Check.That(all[1].Events.GetValueOrDefault(pair.Key) == pair.Value, "événements " + pair.Key + " différents");
            Check.That(all[0].Events.GetValueOrDefault(Coop.Sim.EventType.Swing) > 10, "aucun coup reçu");
        }

        private static void Again(Client[] all)
        {
            Replica first = all[0].Online.Replica;
            Check.That(all[0].Online.Room.Seats.Take(3).All(s => s.Taken && !s.Ready), "salle après la chasse");
            all[0].Online.Setup(ArenaId.Yard, ModeId.Swarm);
            Check.That(Until(() => all[2].Online.Room.Mode == ModeId.Swarm, 3, all), "changement de mode");
            foreach (Client c in all) c.Online.Ready(true);
            Check.That(Until(() => all.All(c => c.Online.State == LinkState.Hunting), 5, all) && all[0].Online.Replica != first, "deuxième chasse");
            Check.That(Until(() => all.All(c => c.Online.Replica.Hunt.Wave >= 2), 30, all), "vagues reçues");
            foreach (Client c in all)
            {
                Hunt hunt = c.Online.Replica.Hunt;
                Check.That(hunt.Rules.Arena == ArenaId.Yard && hunt.Rules.Mode == ModeId.Swarm && !hunt.Foe && hunt.Barrels.Count > 0,
                    "arène et mode du départ");
            }
        }
    }
}
