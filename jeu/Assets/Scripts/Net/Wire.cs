using System;

namespace Coop.Net
{
    /// <summary>Message tronqué ou absurde.</summary>
    public sealed class WireException : Exception
    {
        public WireException(string message) : base(message) { }
    }

    /// <summary>Écriture binaire petit-boutiste dans un tampon réutilisé.</summary>
    public sealed class WireWriter
    {
        public const double PosScale = 256, TimeScale = 100;
        private const double Turn = Math.PI * 2, AngleSteps = 65536;

        public readonly byte[] Buffer;
        public int Length { get; private set; }

        public WireWriter(int capacity = Limits.MaxServerMessage) => Buffer = new byte[capacity];

        public void Reset() => Length = 0;

        public void Byte(int v)
        {
            if (Length >= Buffer.Length) throw new WireException("tampon plein");
            Buffer[Length++] = (byte)v;
        }

        public void Bool(bool v) => Byte(v ? 1 : 0);

        public void UShort(int v)
        {
            Byte(v);
            Byte(v >> 8);
        }

        public void UInt(uint v)
        {
            UShort((int)(v & 0xffff));
            UShort((int)(v >> 16));
        }

        public void Float(double v) => UInt(unchecked((uint)BitConverter.SingleToInt32Bits((float)v)));

        /// <summary>Position ou vitesse au 1/256, entre -128 et 128.</summary>
        public void Fixed(double v) => UShort(unchecked((ushort)(short)Clamp(Math.Round(v * PosScale), short.MinValue, short.MaxValue)));

        public void Angle(double v)
        {
            double turns = v / Turn;
            UShort((int)Math.Round((turns - Math.Floor(turns)) * AngleSteps) & 0xffff);
        }

        /// <summary>Durée au centième. Une durée positive reste positive.</summary>
        public void Time(double v)
        {
            int n = (int)Clamp(Math.Round(v * TimeScale), 0, ushort.MaxValue);
            UShort(n == 0 && v > 0 ? 1 : n);
        }

        public void Bytes(byte[] data, int count)
        {
            for (int i = 0; i < count; i++) Byte(data[i]);
        }

        public byte[] ToArray()
        {
            var copy = new byte[Length];
            Array.Copy(Buffer, copy, Length);
            return copy;
        }

        private static double Clamp(double v, double lo, double hi) => double.IsNaN(v) ? 0 : Math.Min(hi, Math.Max(lo, v));
    }

    /// <summary>Lecture bornée d'un message. Toute anomalie lève <see cref="WireException"/>.</summary>
    public sealed class WireReader
    {
        private byte[] data;
        private int length, at;

        public int Remaining => length - at;

        public void Reset(byte[] message, int count)
        {
            if (message == null || count < 0 || count > message.Length) throw new WireException("longueur");
            data = message;
            length = count;
            at = 0;
        }

        public int Byte()
        {
            if (at >= length) throw new WireException("message tronqué");
            return data[at++];
        }

        public bool Bool()
        {
            int v = Byte();
            if (v > 1) throw new WireException("booléen");
            return v == 1;
        }

        /// <summary>Octet strictement inférieur à <paramref name="limit"/>.</summary>
        public int Below(int limit)
        {
            int v = Byte();
            if (v >= limit) throw new WireException("valeur hors limites");
            return v;
        }

        public int UShort()
        {
            int low = Byte();
            return low | Byte() << 8;
        }

        public uint UInt()
        {
            uint low = (uint)UShort();
            return low | (uint)UShort() << 16;
        }

        public float Float()
        {
            float v = BitConverter.Int32BitsToSingle(unchecked((int)UInt()));
            if (float.IsNaN(v) || float.IsInfinity(v)) throw new WireException("réel non fini");
            return v;
        }

        public float Fixed() => (float)(unchecked((short)UShort()) / WireWriter.PosScale);

        public float Angle()
        {
            double v = UShort() / 65536.0 * Math.PI * 2;
            return (float)(v > Math.PI ? v - Math.PI * 2 : v);
        }

        public float Time() => (float)(UShort() / WireWriter.TimeScale);

        public void Bytes(byte[] into, int count)
        {
            for (int i = 0; i < count; i++) into[i] = (byte)Byte();
        }

        public void End()
        {
            if (at != length) throw new WireException("octets en trop");
        }
    }
}
