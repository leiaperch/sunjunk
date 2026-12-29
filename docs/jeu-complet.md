# Sunjunk, le jeu complet

Référence de parcours : Brawl Stars (tout part de l'accueil, un seul gros bouton Jouer, une page par sujet, retour en haut à gauche). Style : 3D illustrée, couleurs vives, héros insolents. Aucun achat réel n'est branché.

## Boucle

Choisir arène et mode → jouer 3 à 5 minutes → rapporter pièces, ferraille et écrous → fabriquer un gadget ou acheter une tenue → atteindre un succès → rejouer.

## Contenu

| Sujet | Règle | Code |
|---|---|---|
| Arènes | Dunes roses, Mares bleues (l'eau embourbe le lézard), La Casse (bidons explosifs) | `Sim/Map.cs` (`Name`, `Twist`) |
| Modes | Chasse, Enragé (après une victoire, écrous doublés), Ruée (10 vagues, sans lézard) | `Sim/Rules.cs` |
| Chasse du jour | même combinaison pour tous, 60 écrous une fois par jour | `Game/Daily.cs` |
| Gadgets | deux par champion, un seul porté, l'arme ne change jamais d'aspect | `Sim/Gear.cs` |
| Tenues | quatre par champion, achetées en écrous : trois jeux de couleurs et un costume modelé de la collection « Spectacle de l'école », aucun effet en jeu | `Game/Skins.cs` |
| Succès | seize, chacun donne des écrous à encaisser | `Game/Trophies.cs` |
| Classes | Rempart, Casseur, Tireur, Réparateur ; deux champions par classe, le second à venir | page Classes |

## Pages de `Menu`

Chaque page suit `RosterScreen` et `SheetScreen` : même entête (retour à gauche, titre en Bungee, solde d'écrous à droite), marges de zone sûre, portrait et paysage.

1. **Accueil.** Champion au centre avec ses alliés (existant). En haut : écrous et ferraille, réglages. À gauche, trois boutons à icône et libellé : Champions, Boutique, Succès. À droite : Camp, Classes, En ligne. En bas : carte de la partie choisie (arène, mode, record) qui ouvre Parties, puis le gros bouton Jouer. Une pastille de couleur avec un point signale un gadget fabricable (Camp) ou un succès à encaisser (Succès).
2. **Parties.** En tête, la carte Chasse du jour (combinaison, temps restant en heures, « Faite » si réussie). Dessous, trois cartes d'arène, puis trois boutons de mode avec leur phrase. Enragé fermé affiche « Gagne une partie pour l'ouvrir ». Un bouton Jouer en bas. Le choix est gardé par `Progress.Choose`.
3. **Camp.** Le champion en 3D sur le plateau, flèches pour changer de champion, réserves (cornes, queue, machine, ferraille), deux cartes de gadget : icône, nom, effet, coût avec ce qui manque écrit en toutes lettres (« Il te manque 2 cornes »), bouton Fabriquer, Porter ou Enlever.
4. **Boutique.** Le champion en 3D, flèches, quatre tenues en pastilles de quatre couleurs. Toucher une tenue l'essaie (`Showcase.Try`), le bouton dit le prix, Porter ou Portée. Quitter la page remet la tenue réellement portée. En bas, une ligne « L'extension arrive plus tard » sans prix ni bouton d'achat.
5. **Succès.** Liste défilante : icône, nom, texte, barre de progression avec chiffres (`3 / 10`), bouton Encaisser et son nombre d'écrous, ou « Encaissé ». Les succès à encaisser passent en premier.
6. **Classes.** Quatre bandes : icône, nom, rôle en une phrase, ce que la classe apporte à l'équipe, champion présent (portrait, touche pour sa fiche) et silhouette du champion à venir (nom et « Bientôt »).
   - Rempart : encaisse et assomme. Roz, Bumper à venir.
   - Casseur : casse les morceaux et rapporte plus. Magpie, Lido à venir.
   - Tireur : rabat les fleurs et touche de loin. Carom, Glare à venir.
   - Réparateur : soigne et relève. Drip, Mizzle à venir.
7. **En ligne.** Créer une salle ou saisir un code de cinq lettres, trois places, chacun prend un champion différent, prêt, départ.

## Règles d'interface

Cibles d'au moins 44 unités, contraste 4,5:1, information jamais portée par la seule couleur, vrai `Button` navigable au clavier et à la manette, `Ui.ReduceMotion` respecté. Tutoiement, phrases courtes. Pas de boutons en pilule, pas de numéros de section.
