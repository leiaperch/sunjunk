using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Coop.Net;

namespace Coop.Server
{
    /// <summary>Un téléphone connecté. L'envoi ne bloque jamais la salle : file bornée, vieux états jetés.</summary>
    public sealed class Connection
    {
        private const int MaxQueued = 256, HelloSeconds = 10, SilenceSeconds = 30, SendSeconds = 5, CloseSeconds = 2;

        private readonly WebSocket socket;
        private readonly Lobby lobby;
        private readonly LinkedList<byte[]> queue = new LinkedList<byte[]>();
        private readonly SemaphoreSlim pending = new SemaphoreSlim(0);
        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private LinkedListNode<byte[]> state;
        private volatile bool closing;
        private double tokens, refilled;

        public Room Room;
        public int Seat = -1;

        public Connection(WebSocket socket, Lobby lobby)
        {
            this.socket = socket;
            this.lobby = lobby;
            tokens = Burst;
        }

        private double Burst => lobby.Options.MessagesPerSecond * 2;

        public void Send(byte[] message) => Enqueue(message, false);

        /// <summary>Un état remplace celui qui attend encore.</summary>
        public void SendState(byte[] message) => Enqueue(message, true);

        private void Enqueue(byte[] message, bool isState)
        {
            lock (queue)
            {
                if (closing) return;
                if (isState && state != null) queue.Remove(state);
                LinkedListNode<byte[]> node = queue.AddLast(message);
                if (isState) state = node;
                if (queue.Count > MaxQueued)
                {
                    closing = true;
                    stop.CancelAfter(0);
                    return;
                }
            }
            pending.Release();
        }

        public void Refuse(Refusal why)
        {
            Send(new[] { (byte)ServerMessage.Refused, (byte)why });
            Close();
        }

        /// <summary>Ferme une fois la file vidée.</summary>
        public void Close()
        {
            lock (queue) closing = true;
            pending.Release();
            stop.CancelAfter(TimeSpan.FromSeconds(CloseSeconds));
        }

        public async Task Run()
        {
            Task sending = SendLoop();
            try
            {
                await ReceiveLoop();
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException || e is IOException)
            {
                // Coupure ou délai dépassé : la salle en est informée ci-dessous.
            }
            finally
            {
                Room?.Disconnected(this);
                Close();
                await sending;
            }
        }

        private async Task ReceiveLoop()
        {
            var buffer = new byte[Limits.MaxClientMessage + 1];
            var reader = new WireReader();
            while (!stop.IsCancellationRequested)
            {
                int length = await Receive(buffer);
                if (length < 0) return;
                // Après un refus, la suite est lue et ignorée jusqu'à la fermeture du téléphone.
                if (closing) continue;
                bool allowed = Allowed();
                // Après un gel du réseau, les ordres arrivent en rafale : le surplus est jeté.
                if (!allowed && length > 0 && Room != null && buffer[0] == (byte)ClientMessage.Input) continue;
                if (!allowed || length == 0 || length > Limits.MaxClientMessage)
                {
                    Refuse(Refusal.BadMessage);
                    continue;
                }
                try
                {
                    reader.Reset(buffer, length);
                    Handle(reader);
                }
                catch (WireException)
                {
                    Refuse(Refusal.BadMessage);
                }
            }
        }

        /// <summary>Longueur du message, -1 à la fermeture, ou plus que le maximum s'il est trop long.</summary>
        private async Task<int> Receive(byte[] buffer)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            limit.CancelAfter(TimeSpan.FromSeconds(Room == null ? HelloSeconds : SilenceSeconds));
            int length = 0;
            while (true)
            {
                var into = new ArraySegment<byte>(buffer, length, buffer.Length - length);
                WebSocketReceiveResult got = await socket.ReceiveAsync(into, limit.Token);
                if (got.MessageType == WebSocketMessageType.Close) return -1;
                if (got.MessageType != WebSocketMessageType.Binary) return buffer.Length;
                length += got.Count;
                if (got.EndOfMessage || length >= buffer.Length) return length;
            }
        }

        private bool Allowed()
        {
            double now = watch.Elapsed.TotalSeconds;
            tokens = Math.Min(Burst, tokens + (now - refilled) * lobby.Options.MessagesPerSecond);
            refilled = now;
            if (tokens < 1) return false;
            tokens--;
            return true;
        }

        private void Handle(WireReader r)
        {
            var type = (ClientMessage)r.Byte();
            if (type == ClientMessage.Ping)
            {
                uint stamp = r.UInt();
                r.End();
                Send(new[] { (byte)ServerMessage.Pong, (byte)stamp, (byte)(stamp >> 8), (byte)(stamp >> 16), (byte)(stamp >> 24) });
            }
            else if (Room == null) lobby.Enter(this, type, r);
            else Room.Handle(this, type, r);
        }

        private byte[] Next()
        {
            lock (queue)
            {
                LinkedListNode<byte[]> node = queue.First;
                if (node == null) return null;
                queue.RemoveFirst();
                if (node == state) state = null;
                return node.Value;
            }
        }

        private async Task SendLoop()
        {
            try
            {
                while (true)
                {
                    await pending.WaitAsync(stop.Token);
                    byte[] message = Next();
                    if (message == null)
                    {
                        if (closing) break;
                        continue;
                    }
                    using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                    limit.CancelAfter(TimeSpan.FromSeconds(SendSeconds));
                    await socket.SendAsync(new ArraySegment<byte>(message), WebSocketMessageType.Binary, true, limit.Token);
                }
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", stop.Token);
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException || e is IOException ||
                e is ObjectDisposedException)
            {
                socket.Abort();
            }
        }
    }
}
