using System;
using System.Collections.Generic;
using Coop.Sim;
using Coop.UI;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Textes partagés par les pages : modes, records et pièces.</summary>
    internal static class Wording
    {
        private static readonly string[] ModeNames = { "Le Lézard", "Lézard enragé", "La Ruée", "Duel", "Plein soleil", "Le Tacot", "La Récolte", "La Veille", "Le Crabe-tram", "L’Autruche", "Matelas", "La Chenille", "La Pieuvre", "La Taupe", "Les Nids" };
        private static readonly string[] ModeIcons = { "lizard", "rage", "swarm", "duel", "sunfight", "cart", "battery", "beacon", "crab", "ostrich", "cat", "train", "octopus", "mole", "nest" };
        private static readonly string[] ModeStories =
        {
            "Traque le lézard, casse ses cornes et sa queue.",
            "Lézard plus rapide et plus coriace. Écrous doublés.",
            "Repousse dix vagues de petites bêtes.",
            "Un contre un, deux manches gagnantes.",
            "Trois contre trois : tenez la machine du centre jusqu’à 100 %.",
            "Pousse le tacot jusqu’à l’arche et protège-le.",
            "Rapporte 14 batteries à la machine avant la fin.",
            "Garde la borne debout pendant 2 minutes.",
            "Esquive ses pinces, puis frappe-le quand il est sonné.",
            "Sa tête surgit du sable : tape dessus dès qu’elle est coincée.",
            "Prive ce gros chat de soleil, ou fais-le atterrir dans l’eau.",
            "Mets un wagon à l’ombre, décroche-le, puis attaque la tête.",
            "Saute entre les bras du manège et cale son moteur à l’ombre.",
            "Guette sa sortie, évite les leurres et tape fort avant qu’elle replonge.",
            "Casse tous les nids. À l’ombre d’une fleur, ils cèdent deux fois plus vite.",
        };
        private static readonly uint[] Tints = { 0x8fe01e, 0xff5470, 0xff8fd0, 0xff8a1f, 0xffd21f, 0x3fd0e0, 0xc9f53a, 0xb59cff, 0xff4f9a, 0x6fa0ff, 0xff7ac0, 0xffb21f, 0xff6ad5, 0xc98a4b, 0x7ce0a8 };
        private static readonly uint[] ArenaTints = { 0xff8fb8, 0x3fd0e0, 0xb59cff, 0x7a5cff };

        public static string Mode(ModeId mode) => ModeNames[(int)mode];
        public static string ModeIcon(ModeId mode) => ModeIcons[(int)mode];
        public static Color Tint(ModeId mode) => Ui.Hex((int)Tints[(int)mode]);
        public static Color Tint(ArenaId arena) => Ui.Hex((int)ArenaTints[(int)arena]);

        /// <summary>Condition de la troisième étoile d'un niveau.</summary>
        public static string Feat(int level)
        {
            Level at = Levels.At(level);
            switch (at.Feat)
            {
                case Coop.Sim.Feat.Core: return (at.Mode == ModeId.Convoy ? "Garde le tacot" : "Garde la borne") + " à plus de " + (int)Math.Round(Levels.SoundCore * 100) + " %";
                case Coop.Sim.Feat.Calm: return at.Need == 0 ? "Aucune chute dans l’équipe" : "Une seule chute au plus dans l’équipe";
                case Coop.Sim.Feat.Shades: return "Fais éclore " + at.Need + " fleurs";
                case Coop.Sim.Feat.Booms: return "Fais sauter " + at.Need + " bidons";
                case Coop.Sim.Feat.Stuns: return "Étourdis le monstre " + at.Need + " fois";
                default: return "Finis en moins de " + Ui.Minutes(at.Need);
            }
        }

        public static string Stars(int stars) => stars == 0 ? "Pas encore d’étoile" : stars + (stars > 1 ? " étoiles" : " étoile") + " sur 3";

        /// <summary>Consigne d'un niveau, avec son propre nombre de vagues en Ruée.</summary>
        public static string Story(int level)
        {
            Level at = Levels.At(level);
            if (at.Guest is ModeId guest) return Mode(at.Mode) + " et " + Lower(Mode(guest)) + " t’attendent ensemble.";
            return at.Mode == ModeId.Swarm ? "Repousse " + at.Waves + " vagues de petites bêtes." : ModeStory(at.Mode);
        }

        /// <summary>Nom court d'un niveau, sous son numéro.</summary>
        public static string Name(int level) => Levels.At(level).Guest != null ? "Duo de monstres" : Mode(Levels.At(level).Mode);

        private static string Lower(string name) => char.ToLowerInvariant(name[0]) + name.Substring(1);

        public static string ModeStory(ModeId mode) => ModeStories[(int)mode];

        public static string Record(Progress progress, ArenaId arena, ModeId mode)
        {
            if (!Progress.Timed(mode)) return "";
            int best = progress.Record(arena, mode);
            if (best <= 0) return "Pas encore de record";
            return mode == ModeId.Swarm ? "Record : vague " + best : "Record " + Ui.Minutes(best);
        }

        /// <summary>« 2 pointes, 1 panache et 3 ferrailles ». Les quantités nulles sont omises.</summary>
        public static string Parts(int horns, int tail, int machine, int scrap)
        {
            var parts = new List<string>(4);
            Add(parts, horns, "pointe");
            Add(parts, tail, "panache");
            Add(parts, machine, "machine");
            Add(parts, scrap, "ferraille");
            if (parts.Count < 2) return parts.Count == 0 ? "" : parts[0];
            string last = parts[parts.Count - 1];
            parts.RemoveAt(parts.Count - 1);
            return string.Join(", ", parts) + " et " + last;
        }

        private static void Add(List<string> parts, int count, string word)
        {
            if (count > 0) parts.Add(count + " " + word + (count > 1 ? "s" : ""));
        }
    }
}
