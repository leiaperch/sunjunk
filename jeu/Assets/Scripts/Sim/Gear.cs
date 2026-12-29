using System;

namespace Coop.Sim
{
    /// <summary>Gadget porté à la ceinture. L'arme du champion garde son aspect et ses réglages.</summary>
    public enum Gear { None, Horned, Tailed }

    /// <summary>Un gadget du camp : son prix et ce qu'il change pour son champion.</summary>
    public sealed class GearSpec
    {
        public HeroId Hero;
        public Gear Gear;
        public string Name, Effect;
        /// <summary>Nom de l'icône dans IconPaths.</summary>
        public string Icon;
        public Loot Cost;
        public Action<HeroSpec> Change;
    }

    /// <summary>Gadgets du camp. Les réglages des champions restent intacts : chaque gadget travaille sur une copie.</summary>
    public static class Gears
    {
        /// <summary>Le prix d'un gadget en corne est ce que rapporte une chasse où les deux cornes cassent.</summary>
        public static readonly Loot HornedCost = new Loot { Horns = 2, Scrap = 3 };
        /// <summary>La machine n'est ramassée que sur une chasse gagnée.</summary>
        public static readonly Loot TailedCost = new Loot { Tail = 1, Machine = 1, Scrap = 4 };

        private static readonly GearSpec[] All =
        {
            Horned(HeroId.Roz, "Klaxon", "klaxon", "Il hurle quand un monstre percute la portière plantée. Le monstre reste sonné 6 s au lieu de 4.", s => s.Super.DoorStun = 6),
            Tailed(HeroId.Roz, "Parasol", "parasol", "Il s’ouvre à côté de la portière plantée et fait de l’ombre.", s => s.Super.Shade = 3.6),
            Horned(HeroId.Magpie, "Aimant", "magnet", "Il attire la ferraille à 4,5 m au lieu de 1,5 m.", s => s.PickRange = 4.5),
            Tailed(HeroId.Magpie, "Ressorts", "spring", "Sous ses semelles, ils la font courir 14 % plus vite.", s => s.Speed *= 1.14),
            Horned(HeroId.Carom, "Porte-bonheur", "dice", "Son super se recharge un tiers plus vite.", s => s.Super.Need *= 0.75),
            Tailed(HeroId.Carom, "Gourde", "flask", "Elle récupère sa vie après 1,5 s sans prendre de coup, au lieu de 4 s.", s => s.RestDelay = 1.5),
            Horned(HeroId.Drip, "Réveil", "alarm", "Il relève un allié à terre deux fois plus vite.", s => s.ReviveSpeed = 2),
            Tailed(HeroId.Drip, "Bottes", "boots", "Il marche dans le venin sans se brûler et dans l’eau sans ralentir.", s => s.Boots = true),
            Horned(HeroId.Bumper, "Rustine", "patch", "Il gonfle jusqu’à 7 coups encaissés au lieu de 5.", s => s.Attack.MaxScrap = 7),
            Tailed(HeroId.Bumper, "Coussin péteur", "cushion", "Son super sonne le monstre une seconde de plus.", s => s.Super.Stun += 1),
            Horned(HeroId.Lido, "Tuba", "snorkel", "Il reste sous le sable 3,4 s au lieu de 2,2.", s => s.Super.Duration = 3.4),
            Tailed(HeroId.Lido, "Bouée", "buoy", "Elle amortit les coups : 140 points de vie au lieu de 115.", s => s.Hp = 140),
            Horned(HeroId.Glare, "Loupe", "lens", "Son rayon chauffe deux fois plus vite.", s => s.HeatStep = 2),
            Tailed(HeroId.Glare, "Lunettes", "shades", "Son miroir garde toute sa force à l’ombre.", s => s.Dim = 1),
            Horned(HeroId.Mizzle, "Arrosoir", "can", "Il pleut 4 m autour du nuage au lieu de 3.", s => s.Paint.Radius = 4),
            Tailed(HeroId.Mizzle, "Laisse à enrouleur", "leash", "Le nuage frappe à 6,5 m au lieu de 4,8.", s => s.Attack.Range = 6.5),
        };

        public static readonly int Count = Enum.GetValues(typeof(Gear)).Length;

        public static GearSpec Of(HeroId hero, Gear gear)
        {
            foreach (GearSpec g in All)
                if (g.Hero == hero && g.Gear == gear) return g;
            return null;
        }

        public static HeroSpec Equip(HeroId hero, Gear gear)
        {
            HeroSpec spec = Config.Hero(hero);
            GearSpec item = Of(hero, gear);
            if (item == null) return spec;
            spec = spec.Copy();
            item.Change(spec);
            return spec;
        }

        private static GearSpec Horned(HeroId hero, string name, string icon, string effect, Action<HeroSpec> change) =>
            new GearSpec { Hero = hero, Gear = Gear.Horned, Name = name, Icon = icon, Effect = effect, Cost = HornedCost, Change = change };

        private static GearSpec Tailed(HeroId hero, string name, string icon, string effect, Action<HeroSpec> change) =>
            new GearSpec { Hero = hero, Gear = Gear.Tailed, Name = name, Icon = icon, Effect = effect, Cost = TailedCost, Change = change };
    }
}
