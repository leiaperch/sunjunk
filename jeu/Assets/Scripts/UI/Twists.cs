using Coop.Sim;

namespace Coop.UI
{
    /// <summary>Nom, consigne et icône des aléas de la Traversée, dans l'ordre de <see cref="Hazard"/>.</summary>
    public static class Twists
    {
        private static readonly string[] Names = { "", "Nuit noire", "Tempête", "Braises", "Bidons", "Canicule", "Ressorts", "Pétards", "Boucliers" };
        private static readonly string[] Stories =
        {
            "",
            "Les bêtes courent plus vite.",
            "Les rafales poussent tout le monde.",
            "Attire les bêtes dessous.",
            "Six bidons de plus à faire sauter.",
            "Les supers se chargent plus vite.",
            "Guette leurs bonds.",
            "Fais-les sauter loin de toi.",
            "Frappe-les dans le dos.",
        };
        private static readonly string[] Icons = { "", "moon", "gust", "ember", "barrel", "sun", "spring", "bomb", "shield" };

        public static string Name(Hazard hazard) => Names[(int)hazard];
        public static string Story(Hazard hazard) => Stories[(int)hazard];
        public static string Icon(Hazard hazard) => Icons[(int)hazard];
    }
}
