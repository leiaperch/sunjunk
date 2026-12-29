# Le camp

Rôle : donner une raison de repartir chasser. Les pièces du lézard servent à fabriquer des gadgets portés à part. L'arme du champion garde toujours son aspect et ses réglages : c'est une décision de Léïa, rien ne se fixe dessus. Un gadget change une décision du joueur ; il n'ajoute ni vie ni dégâts. Rien de tout cela ne se vend.

## Gadgets (un seul porté à la fois par champion)

| Champion | Premier : 2 cornes, 3 ferrailles | Second : 1 queue, 1 machine, 4 ferrailles |
|---|---|---|
| Roz | Klaxon : lézard sonné 6 s au lieu de 4 par la portière plantée | Parasol : ombre de 3,6 m à côté de la portière plantée |
| Magpie | Aimant : ramasse la ferraille à 4,5 m au lieu de 1,5 | Ressorts : court 14 % plus vite |
| Carom | Porte-bonheur : super rechargé un tiers plus vite | Gourde : récupère sa vie après 1,5 s de calme au lieu de 4 |
| Drip | Réveil : relève un allié deux fois plus vite | Bottes : ni brûlure dans le venin, ni ralentissement dans l'eau |

Règles dans `jeu/Assets/Scripts/Sim/Gear.cs`, réserves et gadgets portés dans `Game/Progress.cs`.

## Pourquoi ces prix

- Une chasse gagnée rapporte en moyenne 1,8 corne sans Casseur et 2,8 avec, 1 à 2 queues, 1 machine et 6 ferrailles (40 parties de bots par équipe). Un premier gadget vaut donc une chasse.
- Le second demande la machine, qui ne tombe que sur une victoire.
- Les huit gadgets demandent 8 cornes, 4 queues, 4 machines et 28 ferrailles, soit 5 chasses gagnées environ. La ferraille est le frein.
- Première chasse, même ratée : la réserve est complétée à 2 cornes et 3 ferrailles.

## Équilibre mesuré (40 parties de bots par ligne)

- Chasse : 34 à 40 victoires, 193 à 267 s. Enragé : 23 à 40 victoires, 201 à 341 s.
- Ruée aux Dunes : 36 à 40 victoires, 127 à 175 s. Chaque vague rend 55 % de la vie, la peinture de Drip soigne deux fois moins et les morsures font 20 % de dégâts en moins que pendant une chasse.
- Avec un gadget : 32 à 40 victoires. Gourde, Réveil et Bottes ne changent presque rien chez les bots, à juger en jouant.

## Cas limites

- Portière plantée par un bot équipé : le gadget du champion suit, joueur ou bot.
- Portière cassée : l'ombre du Parasol disparaît avec elle.
- Gadget porté puis retiré : il reste fabriqué.
- Une réserve abîmée est remise à zéro ligne par ligne à la lecture.
