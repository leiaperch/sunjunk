using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Costume modelé porté par une tenue ; chaque valeur est une collection.</summary>
    public enum Outfit { None, School, Laundry }

    /// <summary>Tenue : quatre couleurs du champion remplacées par quatre autres, avec ou sans costume par-dessus. L'arme ne change jamais.</summary>
    public sealed class Skin
    {
        public readonly string Name;
        public readonly int Cost;
        /// <summary>Costume modelé : il se pose sur le corps, visage et cheveux gardent leurs couleurs.</summary>
        public readonly Outfit Outfit;
        public bool Costume => Outfit != Outfit.None;
        public readonly Color[] From, To;

        public Skin(string name, int cost, Color[] from, params string[] to) : this(name, cost, Outfit.None, from, to) { }

        public Skin(string name, int cost, Outfit outfit, Color[] from, params string[] to)
        {
            Name = name;
            Cost = cost;
            Outfit = outfit;
            From = from;
            To = System.Array.ConvertAll(to, Hex);
        }
    }

    public static class Skins
    {
        /// <summary>Le plus grand nombre de tenues d'un champion.</summary>
        public const int PerHero = 5;
        private const int Cheap = 250, Dear = 450, Grand = 900;
        private static readonly string[] Collections = { "", "Spectacle de l'école", "Jour de lessive" };
        private const string Keyword = "COOP_SKIN";
        private static readonly int[] FromIds = Ids("_SkinFrom"), ToIds = Ids("_SkinTo");
        private static readonly int HairId = Shader.PropertyToID("_SkinHair");

        private static readonly Color[] Roz = Set("#f38a1e", "#2daa9e", "#f5c62b", "#f15097");
        private static readonly Color[] Magpie = Set("#2958c4", "#272b6e", "#f5ca2e", "#1dbfd7");
        private static readonly Color[] Carom = Set("#453a97", "#f55da0", "#5d3057", "#64509b");
        private static readonly Color[] Drip = Set("#eb3641", "#38d5a6", "#f9d530", "#4e42b4");

        private static readonly Color[] Bumper = Set("#f4ca28", "#55c9f1", "#cda1f2", "#5fb6d0");
        private static readonly Color[] Lido = Set("#f36862", "#445bdc", "#a6ed2e", "#f5ca2a");
        private static readonly Color[] Glare = Set("#9258ec", "#343fac", "#f0c329", "#23d3bb");
        private static readonly Color[] Mizzle = Set("#f9cd18", "#48ecb7", "#8f57e7", "#f44295");

        private static readonly Skin[][] All =
        {
            new[] { new Skin("Tôle", 0, Roz), new Skin("Pastèque", Cheap, Roz, "#2fbf5b", "#e8354f", "#fff0d0", "#1d7a3c"), new Skin("Minuit", Dear, Roz, "#4b36c9", "#1c1240", "#ff5fc4", "#29d6ff"), new Skin("Cactus", Grand, Outfit.School, Roz, "#1f7d45", "#239a52", "#1f7d45", "#ffcf1f"), new Skin("Pique-nique", Grand, Outfit.Laundry, Roz, "#ffd23a", "#2f6fe0", "#2f6fe0", "#ff5a4f") },
            new[] { new Skin("Pie", 0, Magpie), new Skin("Flamant", Cheap, Magpie, "#ff5f8f", "#7a1f4d", "#fff0d0", "#ff9a5c"), new Skin("Citron vert", Dear, Magpie, "#8fd62a", "#12604a", "#ff7a1f", "#fff27a"), new Skin("Homard", Grand, Outfit.School, Magpie, "#ff6a5e", "#ff5a55", "#d32f3a", "#17b3a6"), new Skin("Chaussettes", Grand, Outfit.Laundry, Magpie, "#ffd84a", "#7a49d8", "#ff7ab8", "#1dbfd7") },
            new[] { new Skin("Bille", 0, Carom), new Skin("Sorbet", Cheap, Carom, "#35c9e8", "#ffc13a", "#c2543a", "#7ae0f0"), new Skin("Braise", Dear, Carom, "#e0322a", "#ffb01f", "#6a1230", "#ff6a3a"), new Skin("Lune", Grand, Outfit.School, Carom, "#2440a8", "#2440a8", "#1b2f85", "#8a5cf0"), new Skin("Canard", Grand, Outfit.Laundry, Carom, "#ff7fb0", "#ffd23a", "#f07fb4", "#ff96c6") },
            new[] { new Skin("Gouache", 0, Drip), new Skin("Lagon", Cheap, Drip, "#17c3d6", "#1f58d6", "#fff0a0", "#ff6f61"), new Skin("Guimauve", Dear, Drip, "#ffb3e0", "#9d7bff", "#b6ffe0", "#ff5f9e"), new Skin("Tournesol", Grand, Outfit.School, Drip, "#ff7a1f", "#35cfa4", "#ffd21f", "#3aa7ff"), new Skin("Serviette", Grand, Outfit.Laundry, Drip, "#2f8fe8", "#ffd23a", "#ff7a3a", "#35cfa4") },
            new[] { new Skin("Coussin", 0, Bumper), new Skin("Guimauve", Cheap, Bumper, "#ff6fae", "#fff0d0", "#5fe3b8", "#e6d3b0"), new Skin("Klaxon", Dear, Bumper, "#ff4a2e", "#2f2f8c", "#ffd21f", "#1f1f5e") },
            new[] { new Skin("Maillot", 0, Lido), new Skin("Bouée", Cheap, Lido, "#ff8a1f", "#f4f0ff", "#ff3d7f", "#29c7ff"), new Skin("Méduse", Dear, Lido, "#c45cff", "#1f2a8a", "#5ff0e0", "#ff8ad8") },
            new[] { new Skin("Zénith", 0, Glare), new Skin("Grenade", Cheap, Glare, "#e0324a", "#5a1230", "#ffd9a0", "#ff8a5c"), new Skin("Glacier", Dear, Glare, "#25c9a8", "#0e4a5e", "#fff6d8", "#ff6fae") },
            new[] { new Skin("Averse", 0, Mizzle), new Skin("Coquelicot", Cheap, Mizzle, "#f2384a", "#ffb01f", "#2c3a9a", "#ffd21f"), new Skin("Orage", Dear, Mizzle, "#3b3fd0", "#c7b4ff", "#ff5fa8", "#ffe14a") },
        };

        public static int Count(HeroId hero) => All[(int)hero].Length;

        /// <summary>Une tenue inconnue, envoyée par une version plus récente, devient la tenue d'origine.</summary>
        public static Skin Of(HeroId hero, int index) => All[(int)hero][index >= 0 && index < All[(int)hero].Length ? index : 0];

        /// <summary>Tenue du champion dont les couleurs s'éloignent le plus de la tenue donnée.</summary>
        public static int Apart(HeroId hero, int index)
        {
            Skin worn = Of(hero, index);
            int best = 0;
            float most = -1;
            for (int i = 0; i < Count(hero); i++)
            {
                float gap = Gap(worn, All[(int)hero][i]);
                if (gap <= most) continue;
                most = gap;
                best = i;
            }
            return best;
        }

        private static float Gap(Skin a, Skin b)
        {
            Color[] one = a.To.Length == 0 ? a.From : a.To, two = b.To.Length == 0 ? b.From : b.To;
            float gap = 0;
            for (int i = 0; i < one.Length; i++) gap += ((Vector4)(one[i] - two[i])).magnitude;
            return gap;
        }

        /// <summary>Nom de la collection du costume ; vide pour une simple recoloration.</summary>
        public static string Collection(Skin skin) => Collections[(int)skin.Outfit];

        /// <summary>Habille la matière du corps ; 0 rend la tenue d'origine.</summary>
        public static void Dress(Material body, HeroId hero, int index)
        {
            Skin skin = Of(hero, index);
            if (skin.To.Length == 0)
            {
                body.DisableKeyword(Keyword);
                return;
            }
            for (int i = 0; i < FromIds.Length; i++)
            {
                body.SetColor(FromIds[i], skin.From[i]);
                body.SetColor(ToIds[i], skin.To[i]);
            }
            body.SetFloat(HairId, skin.Costume ? 0 : 1);
            body.EnableKeyword(Keyword);
        }

        private static Color[] Set(params string[] colours) => System.Array.ConvertAll(colours, Hex);

        private static int[] Ids(string name)
        {
            var ids = new int[4];
            for (int i = 0; i < ids.Length; i++) ids[i] = Shader.PropertyToID(name + i);
            return ids;
        }
    }
}
