using System;

namespace Coop.Server
{
    /// <summary>Réglages, lus dans l'environnement.</summary>
    public sealed class Options
    {
        public string Host = "0.0.0.0";
        public int Port = 8080;
        public int MaxRooms = 200, MaxConnections = 600, MaxPerAddress = 8, OpensPerMinute = 30, MessagesPerSecond = 120;
        /// <summary>Derrière un relais, l'adresse du téléphone est la dernière de X-Forwarded-For.</summary>
        public bool BehindProxy;
        public double EmptySeconds = 90, IdleSeconds = 600, SeatSeconds = 25;
        /// <summary>Vitesse de l'horloge de jeu, pour les tests.</summary>
        public double Speed = 1;

        public static Options FromEnvironment()
        {
            var o = new Options();
            o.Port = Read("COOP_PORT", o.Port);
            o.MaxRooms = Read("COOP_MAX_SALLES", o.MaxRooms);
            o.MaxConnections = Read("COOP_MAX_CONNEXIONS", o.MaxConnections);
            o.MaxPerAddress = Read("COOP_MAX_PAR_ADRESSE", o.MaxPerAddress);
            o.OpensPerMinute = Read("COOP_OUVERTURES_PAR_MINUTE", o.OpensPerMinute);
            o.MessagesPerSecond = Read("COOP_MESSAGES_PAR_SECONDE", o.MessagesPerSecond);
            o.BehindProxy = Environment.GetEnvironmentVariable("COOP_PROXY") == "1";
            return o;
        }

        private static int Read(string name, int fallback) =>
            int.TryParse(Environment.GetEnvironmentVariable(name), out int v) && v > 0 ? v : fallback;
    }
}
