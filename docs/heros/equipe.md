# Classes et champions

Statut au 2026-12-27 : les huit champions sont dans le jeu, avec corps, armes et mouvements. Bumper et Glare sont validés par Léïa (« J'aime bien »). Lido et Mizzle remplacent Coil et Splice, jugés pas assez originaux ; elle a accepté leurs modèles 3D sans se prononcer sur leur idée.

Consignes de Léïa : les premiers champions doivent faire vendre, donc des jeunes originaux dans l'esprit de Valorant. Des classes, avec plus d'un représentant par classe. Pas de cliché (Towboy, le cow-boy frimeur, est retiré, comme le petit vieux à la tronçonneuse).

Règles : une silhouette reconnaissable de loin, une seule idée forte par champion, une attitude, une région d'origine. Aucun personnage, nom ni pouvoir repris d'un jeu existant.

## Les quatre classes

On chasse à trois pour quatre classes, donc il en manque toujours une. Les doublons sont permis, et chaque monstre doit rester battable sans une classe précise.

| Classe | Ce que toute la classe sait faire |
|---|---|
| Rempart | Attire le monstre sur soi |
| Casseur | Arrache plus de pièces au monstre, donc plus de butin |
| Tireur | Fait plus mal sur les points faibles |
| Réparateur | Relève un allié plus vite |

## Les huit champions

| Classe | Champion | Pouvoir | Attitude |
|---|---|---|---|
| Rempart | Roz, 24 ans | Une portière en bouclier, qu'elle peut planter | Bruyante, de mauvaise foi |
| Rempart | Bumper, 19 ans | Tout maigre, en combinaison d'airbags : il encaisse, gonfle, puis renvoie le choc | Très poli, s'excuse après avoir fait voler un monstre |
| Casseur | Magpie, 22 ans | Un aimant de casse au bout d'une perche : la ferraille s'y colle, ça tape plus fort mais plus lentement, puis elle relâche tout d'un coup | Ramasse tout, trouve une valeur à n'importe quel déchet |
| Casseur | Lido, 21 ans | Il nage dans le sable : on ne voit que son aileron bricolé, puis il jaillit sous le monstre, même enfoui | Nageur qui n'a jamais vu la mer, sûr d'être le meilleur |
| Tireur | Carom, 21 ans | Des billes qui font plus mal à chaque rebond | Calme, annonce ses coups et parie dessus |
| Tireur | Glare, 20 ans | Un miroir de centrale solaire : plus le rayon reste sur la cible, plus il brûle | Parle peu, juge beaucoup |
| Réparateur | Drip, 20 ans | Peint le sable à la bombe, marcher dans la peinture soigne | Perfectionniste, vexé dès qu'on marche dessus |
| Réparateur | Mizzle, 22 ans | Promène en laisse le dernier nuage du désert : sa pluie soigne, son ombre fragilise le monstre | Malicieuse, parle au nuage comme à un chien grognon |

Quatre filles (Roz, Magpie, Carom, Mizzle) et quatre garçons (Bumper, Lido, Glare, Drip).

## Réglages des quatre derniers champions

| Champion | Vie | Attaque | Super |
|---|---|---|---|
| Bumper | 162 | coup toutes les 0,7 s, portée 2,5 ; charge de 0 à 5, 7 avec le gadget Rustine | « Mille excuses », rayon 4,6 |
| Lido | 115 | portée 2,9 | « Plongeon », 2,2 s sous le sable (3,4 s avec Tuba), sortie sur 3,4 |
| Glare | 95 | rayon toutes les 0,2 s, portée 11, chaleur jusqu'à 10 | « Coup de soleil », portée 16 |
| Mizzle | 105 | coup toutes les 0,72 s, portée 4,8 | « Gros grain », rayon 4,2 pendant 6,5 s, lancé à 8 |

Petits défauts connus de Glare : une marque claire au-dessus de la visière, une pastille bleue sur le serre-tête, un liseré bleu aux emmanchures.

## Tenues « Spectacle de l'école »

Costumes en carton ratés, peints à la gouache : cactus (Roz), homard (Magpie), lune (Carom), tournesol (Drip). Modelés par code dans Blender sur les corps existants (`art/modeles/carton.py`, `art/modeles/spectacle.py`), sans modèle généré : demande de Léïa. L'arme, le visage et les cheveux ne changent pas.

## Ordre de production

1. Prototype : Roz, Magpie, Carom, Drip, soit un par classe.
2. Sortie : les huit.

## Vérifications rapides du 2026-12-27

- Aucun champion trouvé sous les noms Bumper, Magpie et Glare dans un jeu du même genre. À revérifier sérieusement avant de les adopter.
- Lido et Mizzle : noms pas vérifiés dans les jeux de héros. Nage dans le sable jouable : proches trouvés, *Sword of the Sea* et *Shark Rain*, aucun équivalent exact.
- Illari (Overwatch) utilise l'énergie solaire, sans miroir trouvé dans la recherche.
- Violet (Deadlock) est peintre. Aucun soin par peinture au sol trouvé.
- Skate comme arme : pris par Skaterboy (Deadlock), écarté. « Fresco » : pris par une idée de fan, écarté.
