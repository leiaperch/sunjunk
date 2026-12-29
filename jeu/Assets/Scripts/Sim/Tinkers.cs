using System;

namespace Coop.Sim
{
    /// <summary>Un bricolage : une trouvaille gardée jusqu'à la fin de la partie. L'arme du champion ne change pas.</summary>
    public sealed class TinkerSpec
    {
        public HeroId Hero;
        /// <summary>Rang parmi les trois du champion.</summary>
        public int Slot;
        public string Name, Effect;
        /// <summary>Ce que change le même bricolage pris une seconde fois.</summary>
        public string Stronger;
        /// <summary>Nom de l'icône dans IconPaths.</summary>
        public string Icon;
    }

    /// <summary>Les vingt-quatre bricolages et les moments où ils sont proposés.</summary>
    public static class Tinkers
    {
        public const int PerHero = 3, Top = 2;
        /// <summary>Temps laissé pour choisir en ligne, et réflexion d'un bot.</summary>
        public const double Patience = 9, BotDelay = 0.8;
        /// <summary>Avancement de la partie à chaque proposition.</summary>
        public static readonly double[] Moments = { 0.25, 0.6 };

        private static readonly TinkerSpec[] All =
        {
            Make(HeroId.Roz, 0, "Carillon", "bell", "Un coup de portière sur trois sonne et repousse tout devant elle.", "L’onde frappe deux fois plus fort."),
            Make(HeroId.Roz, 1, "Pleins phares", "headlight", "Plantée, la portière allume ses phares et brûle ce qui passe devant.", "Les phares brûlent deux fois plus fort."),
            Make(HeroId.Roz, 2, "Airbag", "airbag", "Sous la moitié de sa vie, il se déclenche, repousse les bêtes et la protège 1,5 s.", "Il se regonfle presque deux fois plus vite."),
            Make(HeroId.Magpie, 0, "Ferraille piégée", "trap", "Un coup sur quatre lâche une ferraille qui explose. Celles de son super aussi.", "Les explosions font deux fois plus mal."),
            Make(HeroId.Magpie, 1, "Tourniquet", "orbit", "De la ferraille tourne autour d’elle et blesse ce qui l’approche.", "Elle tourne plus vite et blesse deux fois plus."),
            Make(HeroId.Magpie, 2, "Cuirasse", "plate", "Chaque ferraille portée arrête 7 % des coups reçus.", "Chaque ferraille en arrête 12 %."),
            Make(HeroId.Carom, 0, "Bille jumelle", "twin", "Au premier rebond, sa bille se dédouble, et la jumelle vise toute seule.", "Elle se dédouble aux deux premiers rebonds."),
            Make(HeroId.Carom, 1, "Bille pétard", "firework", "Sa bille explose sur ce qu’elle touche.", "L’explosion est plus large et deux fois plus forte."),
            Make(HeroId.Carom, 2, "Bille boomerang", "return", "Après avoir touché, sa bille fait demi-tour et frappe encore.", "Elle revient deux fois."),
            Make(HeroId.Drip, 0, "Trampoline", "trampoline", "Ses flaques font sauter les bêtes qui marchent dedans.", "Elles sautent plus loin et deux fois plus mal."),
            Make(HeroId.Drip, 1, "Glu", "glue", "Dans sa peinture, les bêtes ralentissent et prennent des coups 15 % plus forts.", "Les coups y sont 30 % plus forts."),
            Make(HeroId.Drip, 2, "Séchage éclatant", "burst", "En séchant, chaque flaque éclate : elle blesse les bêtes et soigne les alliés.", "L’éclat est deux fois plus fort."),
            Make(HeroId.Bumper, 0, "Renvoi", "bounce", "Chaque coup encaissé repart en onde autour de lui.", "L’onde frappe deux fois plus fort."),
            Make(HeroId.Bumper, 1, "Auto tamponneuse", "bumpercar", "Plus il est gonflé, plus il court vite, et il bouscule ce qu’il touche.", "Il court encore plus vite et cogne deux fois plus."),
            Make(HeroId.Bumper, 2, "Deuxième souffle", "gust", "Son super revient plus vite et souffle une seconde fois juste après.", "Le second souffle est aussi fort que le premier."),
            Make(HeroId.Lido, 0, "Sillage", "wake", "Sous le sable, il blesse tout ce qu’il traverse.", "Le sillage blesse deux fois plus."),
            Make(HeroId.Lido, 1, "Flair", "nose", "Il frappe 35 % plus fort les bêtes à moins de la moitié de leur vie.", "Il les frappe 70 % plus fort."),
            Make(HeroId.Lido, 2, "Casse-croûte", "bite", "Il reprend de la vie quand une bête éclate, et à chaque coup sur un grand monstre.", "Il en reprend deux fois plus."),
            Make(HeroId.Glare, 0, "Prisme", "prism", "Chaud, son rayon se divise vers une autre cible. S’il n’y en a pas, il frappe plus fort.", "Il se divise vers deux autres cibles."),
            Make(HeroId.Glare, 1, "Braises", "ember", "À pleine chaleur, le sol s’embrase sous sa cible.", "Les braises brûlent deux fois plus."),
            Make(HeroId.Glare, 2, "Thermos", "thermos", "Son rayon garde la moitié de sa chaleur quand elle change de cible.", "Il garde toute sa chaleur."),
            Make(HeroId.Mizzle, 0, "Parapluie", "umbrella", "Son nuage fait de l’ombre. Dessous, les alliés prennent des coups 20 % moins forts.", "Les coups y sont 40 % moins forts."),
            Make(HeroId.Mizzle, 1, "Orage", "storm", "Le nuage lance un éclair toutes les 2 s sur la bête la plus proche.", "Un éclair par seconde."),
            Make(HeroId.Mizzle, 2, "Grêle", "hail", "Un coup sur trois tombe en grêle et gèle les petites bêtes.", "La grêle fait deux fois plus mal et gèle plus longtemps."),
        };

        public static TinkerSpec Of(HeroId hero, int slot) => All[(int)hero * PerHero + slot];

        /// <summary>Niveau d'un bricolage dans la valeur condensée d'un champion, deux bits par bricolage.</summary>
        public static int Level(int tricks, int slot) => tricks >> slot * 2 & 3;

        private static TinkerSpec Make(HeroId hero, int slot, string name, string icon, string effect, string stronger) =>
            new TinkerSpec { Hero = hero, Slot = slot, Name = name, Icon = icon, Effect = effect, Stronger = stronger };
    }
}
