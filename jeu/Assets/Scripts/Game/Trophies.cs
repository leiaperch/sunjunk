using System;
using Coop.Sim;

namespace Coop.Game
{
    /// <summary>Compteurs gardés d'une partie à l'autre.</summary>
    [Serializable]
    public sealed class Stats
    {
        public int hunts, wins, horns, tails, stuns, shades, raised, booms, bogs, crushed, bestWave, rageWins, cleanWins, gadgets, dailies;
        /// <summary>Victoires par mission, et étoiles de la Traversée.</summary>
        public int crabs, ostriches, convoys, harvests, guards, duels, sunfights, stars, cats, trains, octopi, moles;
        /// <summary>Arènes gagnées, un bit chacune.</summary>
        public int arenas;

        public void Win(ModeId mode)
        {
            switch (mode)
            {
                case ModeId.Crab: crabs++; break;
                case ModeId.Ostrich: ostriches++; break;
                case ModeId.Cat: cats++; break;
                case ModeId.Caterpillar: trains++; break;
                case ModeId.Octopus: octopi++; break;
                case ModeId.Mole: moles++; break;
                case ModeId.Convoy: convoys++; break;
                case ModeId.Harvest: harvests++; break;
                case ModeId.Guard: guards++; break;
                case ModeId.Duel: duels++; break;
                case ModeId.Sunfight: sunfights++; break;
            }
        }

        public int ArenaCount
        {
            get
            {
                int n = 0;
                for (int bits = arenas; bits != 0; bits &= bits - 1) n++;
                return n;
            }
        }
    }

    public sealed class Trophy
    {
        public readonly string Name, Text, Icon;
        public readonly int Goal, Nuts;
        public readonly Func<Stats, int> Value;

        public Trophy(string name, string text, string icon, int goal, int nuts, Func<Stats, int> value)
        {
            Name = name;
            Text = text;
            Icon = icon;
            Goal = goal;
            Nuts = nuts;
            Value = value;
        }
    }

    /// <summary>Succès, dans l'ordre d'affichage. Leur rang est enregistré : en ajouter à la fin seulement.</summary>
    public static class Trophies
    {
        public static readonly Trophy[] All =
        {
            new Trophy("Premier sable", "Termine une partie", "clock", 1, 40, s => s.hunts),
            new Trophy("Belle prise", "Gagne une partie", "trophy", 1, 60, s => s.wins),
            new Trophy("Casse-cornes", "Casse 10 cornes", "horn", 10, 80, s => s.horns),
            new Trophy("Coupe-queue", "Coupe la queue 5 fois", "tail", 5, 80, s => s.tails),
            new Trophy("À l’ombre", "Rabats 20 fleurs", "flower", 20, 60, s => s.shades),
            new Trophy("Écrabouillé", "Fais tomber 5 fleurs sur le lézard", "flower", 5, 100, s => s.crushed),
            new Trophy("Porte close", "Assomme 5 bêtes sur la portière de Roz", "roz", 5, 100, s => s.stuns),
            new Trophy("Boum !", "Fais sauter 10 bidons", "barrel", 10, 80, s => s.booms),
            new Trophy("Les pieds dans l’eau", "Embourbe le lézard 5 fois", "water", 5, 80, s => s.bogs),
            new Trophy("Debout !", "Relève 10 alliés", "heart", 10, 80, s => s.raised),
            new Trophy("Touriste", "Gagne dans trois arènes différentes", "map", 3, 120, s => s.ArenaCount),
            new Trophy("Intouchables", "Gagne sans que personne tombe", "team", 1, 120, s => s.cleanWins),
            new Trophy("Même pas peur", "Bats le lézard enragé", "rage", 1, 150, s => s.rageWins),
            new Trophy("La ruée", "Atteins la vague 10", "swarm", 10, 150, s => s.bestWave),
            new Trophy("Bricole", "Fabrique 4 gadgets", "gear", 4, 120, s => s.gadgets),
            new Trophy("Tous les jours", "Réussis 5 défis du jour", "calendar", 5, 200, s => s.dailies),
            new Trophy("Pince-moi", "Bats le Crabe-tram 3 fois", "crab", 3, 120, s => s.crabs),
            new Trophy("Tête en l’air", "Bats l’Autruche 3 fois", "ostrich", 3, 120, s => s.ostriches),
            new Trophy("Covoiturage", "Amène le tacot à bon port 5 fois", "cart", 5, 120, s => s.convoys),
            new Trophy("Pleine charge", "Réussis 3 récoltes", "battery", 3, 80, s => s.harvests),
            new Trophy("Nuit blanche", "Tiens 3 veilles", "beacon", 3, 100, s => s.guards),
            new Trophy("Face à face", "Gagne 5 duels", "duel", 5, 120, s => s.duels),
            new Trophy("Coup de soleil", "Gagne 5 parties de Plein soleil", "sunfight", 5, 150, s => s.sunfights),
            new Trophy("En route", "Gagne 12 étoiles dans la Traversée", "star", 12, 100, s => s.stars),
            new Trophy("Bout du désert", "Gagne 60 étoiles dans la Traversée", "star", 60, 400, s => s.stars),
            new Trophy("Chat mouillé", "Bats Matelas 3 fois", "cat", 3, 120, s => s.cats),
            new Trophy("Terminus", "Bats la Chenille 3 fois", "train", 3, 120, s => s.trains),
            new Trophy("Tour de manège", "Bats la Pieuvre 3 fois", "octopus", 3, 120, s => s.octopi),
            new Trophy("Tape-taupe", "Bats la Taupe 3 fois", "mole", 3, 120, s => s.moles),
        };
    }
}
