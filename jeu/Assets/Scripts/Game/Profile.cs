using Coop.Sim;
using Coop.UI;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Classe, textes et teinte de chaque champion pour les menus.</summary>
    internal sealed class Profile
    {
        public string Role, Hit, Super;
        /// <summary>Teinte lisible sur fond nuit.</summary>
        public Color Tint;

        private static readonly Profile[] All =
        {
            new Profile { Role = "Rempart", Tint = Ui.Hex(0xff9a45), Hit = "Cogne avec sa portière et arrête les crachats de face.", Super = "Plante la portière. Le monstre qui fonce dedans est assommé." },
            new Profile { Role = "Casseur", Tint = Ui.Hex(0x8aa2ff), Hit = "Chaque coup colle de la ferraille à son aimant : plus fort, mais plus lent.", Super = "Lâche toute la ferraille d’un coup." },
            new Profile { Role = "Tireur", Tint = Ui.Hex(0xff6fae), Hit = "Tire des billes qui font plus mal à chaque rebond.", Super = "Double les dégâts si la bille rebondit avant de toucher le point visé, sinon rien." },
            new Profile { Role = "Réparateur", Tint = Ui.Hex(0x3ae0a4), Hit = "Peint le sable. Marcher dedans soigne toute l’équipe.", Super = "Un grand rond qui soigne et relève les alliés à terre." },
            new Profile { Role = "Rempart", Tint = Ui.Hex(0xffd84a), Hit = "Chaque coup encaissé gonfle ses airbags et renforce le suivant.", Super = "Se dégonfle d’un coup, s’excuse et repousse tout autour de lui." },
            new Profile { Role = "Casseur", Tint = Ui.Hex(0xff8f78), Hit = "Fouette avec son aileron, de très près.", Super = "Nage sous le sable, puis surgit sous le monstre." },
            new Profile { Role = "Tireur", Tint = Ui.Hex(0xb48aff), Hit = "Son miroir brûle de plus en plus fort s’il reste sur la même cible.", Super = "Un grand rayon qui traverse tout devant lui." },
            new Profile { Role = "Réparateur", Tint = Ui.Hex(0x7df0cc), Hit = "Son nuage soigne là où il pleut et part mordre le monstre.", Super = "Une grosse averse qui soigne, relève et fait de l’ombre." },
        };

        public static int Count => All.Length;
        public static Profile Of(HeroId id) => All[(int)id];
    }
}
