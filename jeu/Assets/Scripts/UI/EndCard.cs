using System;
using Coop.Sim;

namespace Coop.UI
{
    /// <summary>Contenu de l'écran de fin.</summary>
    public sealed class EndCard
    {
        public string Title, Text;
        public bool Won;
        /// <summary>Vrai à la fin de la partie guidée.</summary>
        public bool Lesson;
        /// <summary>Étoiles du niveau, ou -1 hors de la Traversée.</summary>
        public int Stars = -1;
        public Loot Loot;
        /// <summary>Montre les pièces, et pas seulement les écrous.</summary>
        public bool Pieces;
        public int Daily;
        public string[] Trophies = Array.Empty<string>();
        public string NextLabel, AgainLabel, QuitLabel;
        /// <summary>Nul s'il n'y a pas de suite à proposer.</summary>
        public Action OnNext;
        public Action OnAgain, OnQuit;
    }
}
