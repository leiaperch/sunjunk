# La Traversée : niveaux, missions et monstres

Demande de Léïa : le jeu ne doit plus tourner autour du lézard, avec plus de modes, des monstres différents et des niveaux.

## Parcours

40 niveaux, dix par arène (Dunes roses, Mares bleues, La Casse, La Fête), sur une route qui traverse le désert. Chaque niveau fixe une arène, une mission, un aléa éventuel, une force (`Power`, `Grit`) et l'exploit de la troisième étoile. Deux niveaux qui se suivent n'ont jamais la même mission, et une arène ne répète jamais la même combinaison de mission, d'aléa et de second monstre (test `TheRoadNeverRepeatsItself`).

Étoiles : gagner, trois chutes au plus dans l'équipe, puis l'exploit du niveau. Quinze étoiles ouvrent l'arène suivante.

| Exploit (`Feat`) | Ce qu'il demande |
|---|---|
| `Time` | Finir sous un temps |
| `Core` | Garder le tacot ou la borne au-dessus de 60 % |
| `Calm` | Ne pas dépasser un nombre de chutes |
| `Shades` | Mettre des monstres à l'ombre |
| `Booms` | Faire sauter des bidons |
| `Stuns` | Étourdir le monstre |

Un coffre attend tous les cinq niveaux, soit huit sur la route.

## Aléas

| Aléa (`Hazard`) | Effet |
|---|---|
| Nuit noire (`Night`) | L'arène est sombre et les bêtes courent plus vite |
| Tempête (`Storm`) | Des rafales poussent les champions et les petites bêtes |
| Braises (`Embers`) | Des braises annoncées au sol tombent près des champions et brûlent aussi les bêtes |
| Bidons (`Kegs`) | Jusqu'à six bidons de plus autour de la place |
| Canicule (`Heat`) | Les supers se chargent plus vite |
| Ressorts (`Springs`) | La troupe compte des Sauteuses |
| Pétards (`Fuses`) | La troupe compte des Pétards |
| Boucliers (`Shields`) | La troupe compte des Boucliers |

Quatre niveaux opposent deux grands monstres à la fois (`Guest`) : 20 Autruche et Crabe, 25 Crabe et Taupe, 36 Matelas et Autruche, 40 Pieuvre et Taupe.

## Missions

| Mission | But | Décision |
|---|---|---|
| Convoi | Pousser le tacot solaire jusqu'au bout de la piste. Il avance si un champion est à côté, plus vite à trois. | Coller au tacot (il soigne un peu) ou aller casser l'embuscade devant. |
| Récolte | Rapporter 14 batteries à la borne. Une seule en main, elle ralentit. | Porter ou protéger : les chapardeurs volent les batteries et filent au bord. |
| Veille | Garder la borne en marche deux minutes. | Rabattre la fleur la met à l'abri, mais le compte à rebours s'arrête. |
| Ruée | Survivre aux vagues. | Existait déjà. |
| Les Nids | Détruire les nids qui lâchent des bêtes. | Les nids ne bougent pas et deviennent fragiles à l'ombre d'une fleur. |
| Terminus | Battre le crabe-tram. | Le faire rouler dans un rocher, une mare ou un bidon ; à l'ombre, ses portes s'ouvrent. |
| Tête dans le sable | Battre l'Autruche. | Frapper la tête quand elle sort, ou l'endormir à l'ombre et frapper le corps. |
| Sieste | Battre Matelas, le chat géant. Il reprend des forces en ronflant au soleil. | Lui faire de l'ombre pour qu'il boude, et gâcher son atterrissage avec une mare, un bidon ou la portière. |
| La Pieuvre | Battre un manège à six bras posé sur un nid. | Passer entre les bras annoncés, et mettre son moteur solaire à l'ombre pour le caler. |
| La Taupe | Battre une bête qui creuse et sort parmi des leurres. | Reconnaître le bon trou, puis la cogner assez fort pendant qu'elle est sortie pour l'étourdir. |
| Manège | Battre la Chenille et ses wagons. | Mettre un wagon à l'ombre pour qu'il se décroche, et sortir de sa ronde par la queue. |

Les quinze modes du menu Parties : Le Lézard, Lézard enragé, La Ruée, Duel, Plein soleil, Le Tacot, La Récolte, La Veille, Le Crabe-tram, L'Autruche, Matelas, La Chenille, La Pieuvre, La Taupe, Les Nids.

## Petites bêtes

Chapardeur (vole une batterie), Cracheur (reste loin et crache), Pétard (court, gonfle, explose, y compris sur les autres bêtes). Bouclier (pare de face, à contourner), Lampion (fuit et soigne ses voisines, à abattre en premier), Sauteuse (bondit et repousse). Elles s'ajoutent aux trois premières.

## Règle commune

Le soleil nourrit les monstres, l'ombre les rend fragiles. Toute attaque lourde s'annonce au sol (`Blow`) avant de tomber.

## Équilibre mesuré

Six parties par niveau, bots seuls (partie `equilibre` des tests du serveur) : les 40 niveaux se gagnent. Les plus durs sont le 40 (2 sur 6) et le 25 (3 sur 6) ; les 16, 26, 34 et 37 se gagnent 5 fois sur 6.

Une sauvegarde de l'ancienne route à 24 niveaux garde ses étoiles : elles suivent leur niveau, et les six nouveaux restent à faire (`Progress.Spread`, testé).
