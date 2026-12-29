# La chasse au lézard

Statut : règle du soleil et de l'ombre validée par Léïa le 2026-12-27, version test dans `prototype/`. Toutes les valeurs chiffrées sont des hypothèses, à régler en jouant.

## Ce que le joueur doit ressentir

« On l'a attiré là où on voulait, et on lui a pété la corne au bon moment. » La victoire vient du placement à trois, plus que des statistiques.

## La règle du monstre

Le lézard se recharge au soleil. Ses cornes se remplissent de lumière tant qu'il est en plein soleil, et se vident à l'ombre.

- **Cornes pleines :** il est dangereux, ses attaques sont plus larges et ses cornes ne cassent pas.
- **Cornes vides :** il est lent et ses cornes peuvent casser.
- **Où est l'ombre :** sous les grandes fleurs solaires en ruine. Une fleur se rabat quand on frappe son pied, et fait de l'ombre pendant 12 secondes. Elle se relève ensuite et ne resservira qu'après 20 secondes.
- **Lecture sans dépendre de la couleur :** les cornes s'allument par segments, de la base à la pointe, avec un son qui monte.

## Les commandes

Pouce gauche pour bouger, pouce droit pour viser et relâcher l'attaque, un bouton de super. Pas de bouton d'esquive : on évite en se déplaçant, donc chaque attaque du monstre s'annonce à l'avance.

## Ses trois attaques

| Attaque | Annonce | Comment on l'évite | Ce qu'on y gagne |
|---|---|---|---|
| Charge | Il gratte le sable, une bande apparaît au sol (1 s) | Sortir de la bande sur le côté | S'il percute une ruine ou la portière plantée, il est assommé 3 s |
| Coup de queue | Il se tourne, un arc apparaît au sol (0,8 s) | Reculer ou se coller à sa tête | Sa queue reste posée 2 s, on peut la couper |
| Crachat | Ses joues gonflent (1 s) | Bouger : trois flaques tombent là où sont les joueurs | Les flaques lui font peur aussi : il les contourne, on peut le guider avec |

Cornes pleines, la charge s'enchaîne deux fois. C'est la seule différence, pour rester lisible.

## La partie, du début à la fin

1. **0:00, l'arrivée.** Le camion lâche la bande au bord des dunes. Deux vagues de petites bêtes (trois, puis quatre), le temps de prendre ses marques. On voit déjà le lézard, au loin, en train de bronzer.
2. **0:30, premier combat, en plein soleil.** Une seule fleur solaire. On découvre qu'il s'allume au soleil et ralentit à l'ombre.
3. **1:45, il s'enfuit sous le sable.** On suit la bosse qu'il fait en creusant. En chemin, de la ferraille et de quoi se soigner.
4. **2:10, deuxième combat, dans les ruines.** Trois fleurs solaires, à rabattre l'une après l'autre. C'est là qu'on casse les cornes et la queue.
5. **3:40, dernier combat.** Son dos s'ouvre et montre la machine des anciens qui l'a fait muter. C'est le nouveau point faible. Il recharge deux fois plus vite.
6. **4:40, le butin.** Il s'écroule, la machine s'éteint. Chacun ramasse ses pièces.

## Le butin

- On récupère ce qu'on a cassé : cornes, queue ou plaques du dos.
- Chacun a son propre butin, personne ne peut voler celui des autres.
- Un Casseur dans l'équipe rapporte une pièce de plus par partie cassée.
- La première chasse donne toujours de quoi fabriquer un objet, visible sur le champion.
- Rien de ce qui rend plus fort ne se vend contre de l'argent.

## Si ça se passe mal

- Un allié à terre se relève quand on reste 3 s à côté de lui (2 s pour un Réparateur).
- Toute l'équipe à terre en même temps, ou sept minutes écoulées : le lézard s'en va.
- On garde les pièces déjà cassées, donc une chasse ratée n'est jamais du temps perdu.
- Un joueur qui part est remplacé par un bot.

## Ce que fait chaque champion

| Champion | Attaque | Super | Son grand moment contre le lézard |
|---|---|---|---|
| Roz | Coup de portière, repousse les petites bêtes, la portière bloque les crachats de face | Frein à main : portière plantée 5 s | Planter la portière dans la bande de la charge, pour l'assommer à l'ombre |
| Magpie | Chaque coup colle de la ferraille à l'aimant, jusqu'à cinq morceaux : plus fort et plus lent | Grand débarras : tout part d'un coup, les morceaux restent au sol pour recommencer | Garder ses cinq morceaux pour la corne vide |
| Carom | Une bille, plus forte à chaque rebond, trois rebonds au maximum | Quitte ou double : elle désigne une partie du monstre ; si la bille la touche après un rebond, dégâts doublés, sinon rien | Faire rebondir la bille sur la portière pour toucher la machine du dos |
| Drip | Jet de peinture : abîme un peu le monstre et laisse une trace qui soigne 6 s | Chef-d'œuvre : un grand rond qui soigne et relève les alliés à terre | Peindre à l'ombre de la fleur, là où toute l'équipe va se battre |

## Quand il manque une classe

- **Sans Rempart :** on utilise les ruines pour assommer le lézard pendant sa charge.
- **Sans Casseur :** la corne vide casse avec n'importe quelle attaque, mais il y a moins de butin.
- **Sans Tireur :** la machine du dos s'atteint au corps à corps quand il est assommé.
- **Sans Réparateur :** des cactus à eau sur la carte soignent une fois chacun.

## Durées mesurées dans la simulation

Le lézard a 34 000 points de vie. Quatre parties par équipe, jouées par trois bots, avec les quatre équipes de trois classes dans chaque ordre.

- **Résultat :** 46 victoires sur 48, durées médianes de 2:53 à 4:02 selon l'équipe.
- **Équipe la plus fragile :** Roz, Magpie et Carom (jusqu'à 5 mises à terre par partie), faute de Réparateur.
- **Joueuse débutante simulée** (avance, tape sans viser, n'évite rien, avec deux bots, six parties par champion) : 6 victoires sur 6 avec Magpie, Carom et Drip, 2 sur 6 avec Roz.
- **Joueuse immobile** (mesurée juste avant le dernier réglage) : 3 victoires sur 12, donc les bots ne gagnent pas la partie à sa place.

Un tap sans viser va vers le point faible du moment s'il est à portée. Magpie est proposée par défaut, parce que Roz demande d'avoir compris la règle : le lézard la suit, et c'est à elle de l'emmener à l'ombre.

Les parties sont plus courtes que les cinq minutes visées, à revoir après les premiers essais. Ces mesures règlent la difficulté, elles ne disent rien du plaisir de jeu.

## Ce que le prototype doit prouver

1. Un nouveau joueur comprend la règle du soleil et de l'ombre pendant le premier combat, sans texte.
2. Casser une corne fait réagir les trois joueurs.
3. On relance une partie de soi-même après la première.

Si le premier point échoue, on simplifie la règle avant d'ajouter quoi que ce soit.
