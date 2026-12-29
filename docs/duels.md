# Duels et combats en équipe

Deux modes joueurs contre joueurs, dans les trois arènes, avec les champions et les commandes de la chasse. Les bots prennent les places vides.

## Duel (1 contre 1)

- Deux manches gagnantes, une à deux minutes en tout.
- Au bout de 30 secondes, le soleil brûle les deux joueurs, de plus en plus fort. L'ombre d'une fleur rabattue protège : le duel se termine autour d'elle.
- Une manche perdue par les deux joueurs en même temps se rejoue.

## Plein soleil (3 contre 3)

- Une machine solaire au centre se charge pour l'équipe la plus nombreuse à côté. La première à 100 % gagne.
- Une fleur rabattue sur la machine fait de l'ombre et coupe la charge pour tout le monde. On s'en sert pour arrêter l'équipe qui mène.
- Un champion à terre revient à son camp après 7 secondes, ou se fait relever sur place par un allié.
- Au bout de 3 minutes, l'équipe la plus chargée gagne. En cas d'égalité, on continue jusqu'au premier écart.

## Réglages propres à ces modes

| Réglage | Valeur de départ | Raison |
|---|---|---|
| Dégâts entre champions | `Config.Versus.Strength` | les armes sont réglées pour un lézard à 34 000 points de vie ; viser 4 à 6 coups pour une mise à terre |
| Dégâts par équipe | `Config.Versus.TeamStrength` | à trois sur une cible, la même force met à terre en deux secondes |
| Dégâts des supers | `Config.Versus.SuperStrength` | un super enlève la moitié d'une vie, jamais une vie entière |
| Soin | `Config.Versus.Heal` | sans baisse, Drip est imprenable |
| Gadgets | désactivés | un combat se gagne au doigté, pas à l'équipement |

Équilibre visé au banc : chaque champion gagne entre 40 et 60 % de ses duels contre l'ensemble des autres.

Mesuré : Roz 39 à 60 % selon l'arène, Magpie 45 à 54, Carom 51 à 59, Drip 46 à 64, en 50 à 54 s. En Plein soleil, les équipes de bots gagnent entre 37 et 57 %, en 156 à 172 s.
