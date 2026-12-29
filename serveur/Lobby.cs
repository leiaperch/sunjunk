using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Security.Cryptography;
using Coop.Net;

namespace Coop.Server
{
    /// <summary>Les salles ouvertes et les plafonds de connexion.</summary>
    public sealed class Lobby
    {
        private sealed class Address
        {
            public int Open, Recent;
            public long Since;
        }

        private const long Minute = 60000;

        public readonly Options Options;
        private readonly ConcurrentDictionary<string, Room> rooms = new ConcurrentDictionary<string, Room>();
        private readonly Dictionary<string, Address> addresses = new Dictionary<string, Address>();
        private int connections;

        public Lobby(Options options) => Options = options;

        public int RoomCount => rooms.Count;

        /// <summary>Compte une connexion ; faux si un plafond est atteint.</summary>
        public bool Admit(string address)
        {
            lock (addresses)
            {
                long now = Environment.TickCount64;
                if (!addresses.TryGetValue(address, out Address a)) addresses[address] = a = new Address { Since = now };
                if (now - a.Since > Minute)
                {
                    a.Since = now;
                    a.Recent = 0;
                }
                if (connections >= Options.MaxConnections || a.Open >= Options.MaxPerAddress || a.Recent >= Options.OpensPerMinute)
                    return false;
                a.Open++;
                a.Recent++;
                connections++;
                return true;
            }
        }

        public void Release(string address)
        {
            lock (addresses)
            {
                connections--;
                if (addresses.TryGetValue(address, out Address a)) a.Open--;
                Forget();
            }
        }

        private void Forget()
        {
            if (addresses.Count <= Options.MaxConnections) return;
            var old = new List<string>();
            foreach (var pair in addresses)
                if (pair.Value.Open == 0 && Environment.TickCount64 - pair.Value.Since > Minute) old.Add(pair.Key);
            foreach (string key in old) addresses.Remove(key);
        }

        /// <summary>Premier message d'une connexion : créer, rejoindre ou reprendre.</summary>
        public void Enter(Connection c, ClientMessage type, WireReader r)
        {
            if (type == ClientMessage.Leave)
            {
                c.Close();
                return;
            }
            if (type != ClientMessage.Create && type != ClientMessage.Join && type != ClientMessage.Resume)
                throw new WireException("premier message");
            if (r.Byte() != Limits.Version)
            {
                c.Refuse(Refusal.BadVersion);
                return;
            }
            if (type == ClientMessage.Create)
            {
                r.End();
                Create(c);
                return;
            }
            string code = Messages.ReadCode(r);
            byte[] token = null;
            if (type == ClientMessage.Resume) r.Bytes(token = new byte[Limits.TokenLength], Limits.TokenLength);
            r.End();
            if (!rooms.TryGetValue(code, out Room room)) c.Refuse(Refusal.UnknownCode);
            else if (token == null) room.Join(c);
            else room.Resume(c, token);
        }

        private void Create(Connection c)
        {
            Room room;
            lock (rooms)
            {
                if (rooms.Count >= Options.MaxRooms)
                {
                    c.Refuse(Refusal.ServerFull);
                    return;
                }
                do room = new Room(this, NewCode());
                while (!rooms.TryAdd(room.Code, room));
            }
            room.Join(c);
            room.Start();
            Log.Write("salle " + room.Code + " ouverte (" + rooms.Count + ")");
        }

        private static string NewCode()
        {
            var letters = new char[Limits.CodeLength];
            for (int i = 0; i < letters.Length; i++)
                letters[i] = Limits.CodeAlphabet[RandomNumberGenerator.GetInt32(Limits.CodeAlphabet.Length)];
            return new string(letters);
        }

        public void Remove(Room room)
        {
            if (rooms.TryRemove(room.Code, out _)) Log.Write("salle " + room.Code + " fermée (" + rooms.Count + ")");
        }
    }

    /// <summary>Journal sans adresse ni jeton.</summary>
    public static class Log
    {
        public static void Write(string line) => Console.WriteLine(DateTime.UtcNow.ToString("u") + " " + line);
    }
}
