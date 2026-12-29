using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace Coop.Net
{
    public enum LinkState { Idle, Connecting, InRoom, Hunting, Reconnecting, Lost }

    public enum LinkError { None, BadUrl, Unreachable, Dropped, Refused }

    /// <summary>Message reçu, à rendre par <see cref="Link.Recycle"/> une fois lu.</summary>
    public sealed class Packet
    {
        public readonly byte[] Data = new byte[Limits.MaxServerMessage];
        public int Length;
    }

    /// <summary>WebSocket en tâche de fond. Aucune exception n'en sort : voir <see cref="State"/> et <see cref="Reason"/>.</summary>
    public sealed class Link
    {
        private const int ConnectMs = 5000, RetryMs = 700, PingMillis = 2000, SilenceMs = 6000, CloseMs = 1000;
        private const long ResumeMs = 45000;
        private const int MaxQueued = 256;

        private readonly ConcurrentQueue<Packet> inbox = new ConcurrentQueue<Packet>();
        private readonly ConcurrentBag<Packet> free = new ConcurrentBag<Packet>();
        private readonly ConcurrentQueue<byte[]> outbox = new ConcurrentQueue<byte[]>();
        private readonly SemaphoreSlim pending = new SemaphoreSlim(0);
        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private readonly object gate = new object();
        private byte[] resume;
        private long heard, lostAt = -1;
        private volatile bool connected, closing;
        private volatile int ping;
        private volatile LinkState state = LinkState.Idle;
        private volatile LinkError reason;

        public LinkState State => state;
        public LinkError Reason => reason;
        public int PingMs => ping;

        public void Open(string url, byte[] hello)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) || uri.Scheme != "ws" && uri.Scheme != "wss")
            {
                Fail(LinkError.BadUrl);
                return;
            }
            if (uri.AbsolutePath == "/") uri = new Uri(uri, "/ws");
            state = LinkState.Connecting;
            Task.Run(() => Run(uri, hello));
        }

        /// <summary>Message à rejouer pour reprendre sa place après une coupure.</summary>
        public void SetResume(byte[] message) => Volatile.Write(ref resume, message);

        /// <summary>Le serveur a répondu : la salle ou la chasse est là.</summary>
        public void Mark(LinkState next)
        {
            lock (gate)
            {
                if (state == LinkState.Lost) return;
                state = next;
                lostAt = -1;
            }
        }

        public void Fail(LinkError why)
        {
            lock (gate)
            {
                state = LinkState.Lost;
                reason = why;
            }
            stop.Cancel();
        }

        public void Send(byte[] message)
        {
            if (!connected || outbox.Count >= MaxQueued) return;
            outbox.Enqueue(message);
            pending.Release();
        }

        public bool TryReceive(out Packet packet) => inbox.TryDequeue(out packet);

        public void Recycle(Packet packet) => free.Add(packet);

        /// <summary>Envoie un dernier message puis ferme, sans attendre.</summary>
        public void Close(byte[] farewell)
        {
            closing = true;
            if (farewell != null) Send(farewell);
            state = LinkState.Idle;
            stop.CancelAfter(connected ? CloseMs : 0);
        }

        private async Task Run(Uri uri, byte[] hello)
        {
            try
            {
                while (!stop.IsCancellationRequested && !closing)
                {
                    await Session(uri, Volatile.Read(ref resume) ?? hello).ConfigureAwait(false);
                    if (!Retry()) return;
                    await Task.Delay(RetryMs, stop.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Arrêt demandé.
            }
            catch (Exception)
            {
                if (!closing) Fail(LinkError.Dropped);
            }
        }

        /// <summary>Après une coupure : vrai s'il faut retenter.</summary>
        private bool Retry()
        {
            lock (gate)
            {
                if (closing || state == LinkState.Lost) return false;
                if (lostAt < 0) lostAt = watch.ElapsedMilliseconds;
                bool resumable = Volatile.Read(ref resume) != null;
                if (resumable && watch.ElapsedMilliseconds - lostAt < ResumeMs)
                {
                    state = LinkState.Reconnecting;
                    return true;
                }
                reason = resumable ? LinkError.Dropped : LinkError.Unreachable;
                state = LinkState.Lost;
                return false;
            }
        }

        private async Task Session(Uri uri, byte[] hello)
        {
            using var socket = new ClientWebSocket();
            using var session = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            try
            {
                using (var limit = CancellationTokenSource.CreateLinkedTokenSource(session.Token))
                {
                    limit.CancelAfter(ConnectMs);
                    await socket.ConnectAsync(uri, limit.Token).ConfigureAwait(false);
                }
                while (outbox.TryDequeue(out _)) { }
                outbox.Enqueue(hello);
                pending.Release();
                connected = true;
                Interlocked.Exchange(ref heard, watch.ElapsedMilliseconds);
                Task sending = SendLoop(socket, session.Token);
                Task watching = Watch(socket, session.Token);
                try
                {
                    await ReceiveLoop(socket, session.Token).ConfigureAwait(false);
                }
                finally
                {
                    session.Cancel();
                    await Task.WhenAll(sending, watching).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                // Coupure ou refus de connexion : Retry décide de la suite.
            }
            finally
            {
                connected = false;
            }
        }

        private async Task SendLoop(ClientWebSocket socket, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await pending.WaitAsync(token).ConfigureAwait(false);
                    if (!outbox.TryDequeue(out byte[] message)) continue;
                    await socket.SendAsync(new ArraySegment<byte>(message), WebSocketMessageType.Binary, true, token).ConfigureAwait(false);
                    if (closing && outbox.IsEmpty)
                        await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", token).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                socket.Abort();
            }
        }

        /// <summary>Envoie les Ping et coupe une connexion muette.</summary>
        private async Task Watch(ClientWebSocket socket, CancellationToken token)
        {
            var w = new WireWriter(8);
            try
            {
                while (!token.IsCancellationRequested)
                {
                    w.Reset();
                    w.Byte((int)ClientMessage.Ping);
                    w.UInt((uint)watch.ElapsedMilliseconds);
                    Send(w.ToArray());
                    await Task.Delay(PingMillis, token).ConfigureAwait(false);
                    if (watch.ElapsedMilliseconds - Interlocked.Read(ref heard) > SilenceMs) socket.Abort();
                }
            }
            catch (OperationCanceledException)
            {
                // Fin de session.
            }
        }

        private async Task ReceiveLoop(ClientWebSocket socket, CancellationToken token)
        {
            Packet packet = null;
            while (!token.IsCancellationRequested)
            {
                if (packet == null)
                {
                    if (!free.TryTake(out packet)) packet = new Packet();
                    packet.Length = 0;
                }
                int room = packet.Data.Length - packet.Length;
                if (room == 0) return;
                var into = new ArraySegment<byte>(packet.Data, packet.Length, room);
                WebSocketReceiveResult got = await socket.ReceiveAsync(into, token).ConfigureAwait(false);
                if (got.MessageType != WebSocketMessageType.Binary) return;
                packet.Length += got.Count;
                if (!got.EndOfMessage) continue;
                Interlocked.Exchange(ref heard, watch.ElapsedMilliseconds);
                if (Pong(packet)) Recycle(packet);
                else Keep(packet);
                packet = null;
            }
        }

        private bool Pong(Packet p)
        {
            if (p.Length != 5 || p.Data[0] != (byte)ServerMessage.Pong) return false;
            uint sent = (uint)(p.Data[1] | p.Data[2] << 8 | p.Data[3] << 16 | p.Data[4] << 24);
            ping = (int)Math.Min(9999, unchecked((uint)watch.ElapsedMilliseconds - sent));
            return true;
        }

        /// <summary>Si le jeu ne lit plus, les plus vieux messages partent les premiers.</summary>
        private void Keep(Packet packet)
        {
            inbox.Enqueue(packet);
            while (inbox.Count > MaxQueued && inbox.TryDequeue(out Packet old)) Recycle(old);
        }
    }
}
