using System;
using Coop.Sim;

namespace Coop.Net
{
    /// <summary>La partie à plusieurs vue par le jeu. Appeler <see cref="Send"/> puis <see cref="Tick"/> à chaque image.</summary>
    public sealed class Online
    {
        private const int MaxBadMessages = 3;
        private const double InputPeriod = 1.0 / 30, MoveStep = 0.05, MaxFrame = 0.25;

        private readonly WireWriter writer = new WireWriter(Limits.MaxClientMessage);
        private readonly WireReader reader = new WireReader();
        private readonly RoomInfo room = new RoomInfo();
        private readonly StartInfo start = new StartInfo();
        private Link link;
        private Orders orders, sent;
        private uint number;
        private double since;
        private bool joined;
        private int bad;
        private double quiet;

        public LinkState State => link == null ? LinkState.Idle : link.State;
        public LinkError Error => link == null ? LinkError.None : link.Reason;
        public int PingMs => link?.PingMs ?? 0;
        /// <summary>Nul tant qu'aucune salle n'est rejointe.</summary>
        public RoomInfo Room => joined ? room : null;
        /// <summary>La chasse en cours, ou la dernière jouée tant que la suivante n'a pas commencé.</summary>
        public Replica Replica { get; private set; }
        public Refusal Refusal { get; private set; }
        /// <summary>Tenue de chaque place dans la chasse en cours.</summary>
        public int[] Skins { get; private set; } = new int[Limits.Seats];
        /// <summary>Octets reçus depuis la création, pour les mesures.</summary>
        public long ReceivedBytes { get; private set; }
        /// <summary>Secondes écoulées depuis le dernier message d'une chasse en cours.</summary>
        public double Quiet => State == LinkState.Hunting || State == LinkState.Reconnecting ? quiet : 0;
        /// <summary>De quoi reprendre sa place après la fermeture du jeu, ou nul.</summary>
        public string Ticket => joined ? room.Code + Convert.ToBase64String(room.Token) : null;

        public void Create(string url)
        {
            Begin(ClientMessage.Create);
            Open(url);
        }

        public void Join(string url, string code)
        {
            Begin(ClientMessage.Join);
            Messages.WriteCode(writer, (code ?? "").Trim().ToUpperInvariant());
            Open(url);
        }

        /// <summary>Reprend une place avec un <see cref="Ticket"/> gardé ; faux s'il est illisible.</summary>
        public bool Return(string url, string ticket)
        {
            if (ticket == null || ticket.Length <= Limits.CodeLength) return false;
            var token = new byte[Limits.TokenLength];
            if (!Convert.TryFromBase64String(ticket.Substring(Limits.CodeLength), token, out int length) || length != token.Length) return false;
            Begin(ClientMessage.Resume);
            Messages.WriteCode(writer, ticket.Substring(0, Limits.CodeLength));
            writer.Bytes(token, token.Length);
            Open(url);
            return true;
        }

        private void Begin(ClientMessage type)
        {
            Leave();
            writer.Reset();
            writer.Byte((int)type);
            writer.Byte(Limits.Version);
        }

        private void Open(string url)
        {
            link = new Link();
            link.Open(url, writer.ToArray());
        }

        public void Pick(HeroId hero, Gear gear, int skin = 0) => Choose(ClientMessage.Pick, (int)hero, (int)gear, skin);

        /// <summary>Arène et mode de la prochaine chasse ; seul l'hôte est écouté.</summary>
        public void Setup(ArenaId arena, ModeId mode) => Choose(ClientMessage.Setup, (int)arena, (int)mode, 0);

        /// <summary>Niveau de la traversée à jouer ensemble ; seul l'hôte est écouté.</summary>
        public void Setup(int level) => Choose(ClientMessage.Setup, (int)Levels.At(level).Arena, (int)Levels.At(level).Mode, level);

        /// <summary>Passe dans l'autre équipe s'il y reste une place.</summary>
        public void Switch() => link?.Send(new[] { (byte)ClientMessage.Switch });

        private void Choose(ClientMessage type, int first, int second, int third = -1)
        {
            Refusal = Refusal.None;
            writer.Reset();
            writer.Byte((int)type);
            writer.Byte(first);
            writer.Byte(second);
            if (third >= 0) writer.Byte(third);
            link?.Send(writer.ToArray());
        }

        public void Ready(bool ready)
        {
            writer.Reset();
            writer.Byte((int)ClientMessage.Ready);
            writer.Bool(ready);
            link?.Send(writer.ToArray());
        }

        /// <summary>Ordres de l'image. Un coup ou un super restent en attente jusqu'à leur envoi.</summary>
        public void Send(in Orders next)
        {
            Orders kept = orders;
            orders = next;
            if (kept.Fire && !next.Fire)
            {
                orders.Fire = true;
                orders.FireAngle = kept.FireAngle;
            }
            if (next.Pick == 0) orders.Pick = kept.Pick;
            if (!kept.Special || next.Special) return;
            orders.Special = true;
            orders.SpecialAngle = kept.SpecialAngle;
            orders.SpecialReach = kept.SpecialReach;
        }

        public void Tick(double dt)
        {
            if (link == null) return;
            dt = Math.Max(0, Math.Min(MaxFrame, dt));
            quiet += dt;
            Receive();
            bool hunting = State == LinkState.Hunting && Replica != null;
            if (hunting) SendInput(dt);
            else orders = default;
            Replica?.Tick(dt, hunting ? orders : default);
        }

        public void Leave()
        {
            link?.Close(new[] { (byte)ClientMessage.Leave });
            link = null;
            Replica = null;
            Refusal = Refusal.None;
            joined = false;
            orders = sent = default;
            number = 0;
            bad = 0;
            quiet = 0;
        }

        private void SendInput(double dt)
        {
            since += dt;
            bool turned = Math.Abs(orders.Mx - sent.Mx) > MoveStep || Math.Abs(orders.Mz - sent.Mz) > MoveStep;
            if (!orders.Fire && !orders.Special && orders.Pick == 0 && !turned && since < InputPeriod) return;
            since = 0;
            writer.Reset();
            Messages.WriteInput(writer, ++number, orders);
            link.Send(writer.ToArray());
            Replica.Sent(number);
            sent = orders;
            orders.Fire = orders.Special = false;
            orders.Pick = 0;
        }

        private void Receive()
        {
            while (link.TryReceive(out Packet packet))
            {
                ReceivedBytes += packet.Length;
                quiet = 0;
                try
                {
                    reader.Reset(packet.Data, packet.Length);
                    Handle((ServerMessage)reader.Byte());
                }
                catch (WireException)
                {
                    // Message illisible : ignoré, le suivant remet l'état à jour.
                }
                link.Recycle(packet);
            }
        }

        private void Handle(ServerMessage type)
        {
            switch (type)
            {
                case ServerMessage.Room: OnRoom(); break;
                case ServerMessage.Refused: OnRefused(); break;
                case ServerMessage.Start: OnStart(); break;
                case ServerMessage.Snapshot: Replica?.ReadSnapshot(reader); break;
                case ServerMessage.Events: Replica?.ReadEvents(reader); break;
                case ServerMessage.End: link.Mark(LinkState.InRoom); break;
            }
        }

        private void OnRoom()
        {
            room.Read(reader);
            joined = true;
            var resume = new WireWriter(Limits.MaxClientMessage);
            resume.Byte((int)ClientMessage.Resume);
            resume.Byte(Limits.Version);
            Messages.WriteCode(resume, room.Code);
            resume.Bytes(room.Token, Limits.TokenLength);
            link.SetResume(resume.ToArray());
            if (link.State == LinkState.Connecting || link.State == LinkState.Reconnecting) link.Mark(LinkState.InRoom);
        }

        private void OnRefused()
        {
            var why = (Refusal)reader.Below((int)Refusal.TooMany + 1);
            // Le serveur ferme ensuite la connexion ; Link reprend la place.
            if (why == Refusal.BadMessage && joined && ++bad <= MaxBadMessages) return;
            Refusal = why;
            // Un champion déjà pris laisse la personne dans la salle.
            if (Refusal != Refusal.ChampionTaken && Refusal != Refusal.TooMany) link.Fail(LinkError.Refused);
        }

        private void OnStart()
        {
            start.Read(reader);
            if (Replica != null && Replica.Number == start.Hunt) Replica.Resync();
            else Replica = new Replica(start);
            Skins = (int[])start.Skin.Clone();
            orders = sent = default;
            link.Mark(LinkState.Hunting);
        }
    }
}
