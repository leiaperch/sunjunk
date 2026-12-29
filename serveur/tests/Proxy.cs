using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Coop.Tests
{
    /// <summary>Relais TCP local : retarde les octets sans les désordonner, et peut couper la ligne.</summary>
    public sealed class Proxy : IDisposable
    {
        private readonly TcpListener listener;
        private readonly int target, delayMs, jitterMs;
        private readonly Random random = new Random(11);
        private readonly List<TcpClient> open = new List<TcpClient>();
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private volatile bool down;

        public Proxy(int port, int target, int delayMs, int jitterMs)
        {
            this.target = target;
            this.delayMs = delayMs;
            this.jitterMs = jitterMs;
            listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            Task.Run(Accept);
        }

        /// <summary>Coupe tout et refuse les nouvelles connexions jusqu'à <see cref="Restore"/>.</summary>
        public void Cut()
        {
            down = true;
            lock (open)
            {
                foreach (TcpClient c in open) c.Close();
                open.Clear();
            }
        }

        public void Restore() => down = false;

        private async Task Accept()
        {
            try
            {
                while (true)
                {
                    TcpClient near = await listener.AcceptTcpClientAsync();
                    if (down)
                    {
                        near.Close();
                        continue;
                    }
                    var far = new TcpClient();
                    await far.ConnectAsync(IPAddress.Loopback, target);
                    near.NoDelay = far.NoDelay = true;
                    lock (open) { open.Add(near); open.Add(far); }
                    _ = Pipe(near, far);
                    _ = Pipe(far, near);
                }
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }

        private async Task Pipe(TcpClient from, TcpClient to)
        {
            var channel = Channel.CreateUnbounded<(double Due, byte[] Data)>();
            Task writing = Deliver(channel.Reader, to);
            try
            {
                var buffer = new byte[16384];
                double due = 0;
                NetworkStream stream = from.GetStream();
                int n;
                while ((n = await stream.ReadAsync(buffer)) > 0)
                {
                    int wait;
                    lock (random) wait = delayMs + random.Next(-jitterMs, jitterMs + 1);
                    due = Math.Max(due, watch.Elapsed.TotalMilliseconds + wait);
                    channel.Writer.TryWrite((due, buffer.AsSpan(0, n).ToArray()));
                }
            }
            catch (Exception) { }
            channel.Writer.Complete();
            await writing;
        }

        private async Task Deliver(ChannelReader<(double Due, byte[] Data)> reader, TcpClient to)
        {
            try
            {
                await foreach ((double due, byte[] data) in reader.ReadAllAsync())
                {
                    int wait = (int)(due - watch.Elapsed.TotalMilliseconds);
                    if (wait > 0) await Task.Delay(wait);
                    await to.GetStream().WriteAsync(data);
                }
                to.Close();
            }
            catch (Exception) { }
        }

        public void Dispose()
        {
            Cut();
            listener.Stop();
        }
    }
}
