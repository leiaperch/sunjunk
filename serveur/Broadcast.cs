using System;
using System.Collections.Generic;
using Coop.Net;
using Coop.Sim;

namespace Coop.Server
{
    /// <summary>Met en forme les événements et l'état d'une salle pour l'envoi.</summary>
    internal sealed class Broadcast
    {
        private readonly List<(uint Step, SimEvent Event)> events = new List<(uint, SimEvent)>();
        private readonly List<byte[]> packed = new List<byte[]>();
        private readonly WireWriter body = new WireWriter(), message = new WireWriter(), batch = new WireWriter();
        private readonly SnapshotState state = new SnapshotState();
        private SnapshotCapture capture = new SnapshotCapture();

        public void Clear()
        {
            capture = new SnapshotCapture();
            ClearEvents();
        }

        public void ClearEvents()
        {
            events.Clear();
            packed.Clear();
        }

        public void Collect(Hunt hunt, uint step)
        {
            foreach (SimEvent e in hunt.Events) events.Add((step, e));
            hunt.Events.Clear();
        }

        public void Capture(Hunt hunt)
        {
            capture.Capture(hunt, state);
            body.Reset();
            SnapshotCodec.WriteBody(body, state);
            packed.Clear();
            for (int from = 0; from < events.Count; from += Limits.MaxEvents) packed.Add(Pack(from));
        }

        private byte[] Pack(int from)
        {
            int n = Math.Min(Limits.MaxEvents, events.Count - from);
            batch.Reset();
            batch.Byte((int)ServerMessage.Events);
            batch.Byte(n);
            for (int i = from; i < from + n; i++) Messages.WriteEvent(batch, events[i].Step, events[i].Event);
            return batch.ToArray();
        }

        public void SendTo(Connection c, uint step, uint ack, int inputAge)
        {
            foreach (byte[] group in packed) c.Send(group);
            message.Reset();
            SnapshotCodec.WriteHeader(message, step, ack, inputAge);
            message.Bytes(body.Buffer, body.Length);
            c.SendState(message.ToArray());
        }
    }
}
