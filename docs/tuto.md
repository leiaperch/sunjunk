# Première partie guidée

Une minute, seul, avec le champion choisi. On apprend en jouant : une consigne courte à la fois, et la suite n'arrive que quand le geste est fait.

| Étape | Ce qu'on fait | Ce qu'on apprend |
|---|---|---|
| 1 | Rejoindre le cercle | Se déplacer |
| 2 | Battre deux bêtes | Frapper |
| 3 | Frapper trois fois le lézard au soleil | Il est blindé, les coups ne font presque rien |
| 4 | Frapper trois fois le pied de la fleur | On peut faire de l'ombre |
| 5 | Casser une corne à l'ombre | L'armure lâche, les gros dégâts passent |
| 6 | Lancer le super | Le gros bouton |
| 7 | Achever le lézard | Finir une chasse |

## Règles
- Le lézard n'attaque pas et la vie du champion ne descend pas sous la moitié : on ne peut pas perdre.
- Aucun chrono. Un joueur qui ne fait rien reste à la même étape.
- « Passer » est toujours visible. Il lance la partie si le tuto venait du bouton Jouer, sinon il ramène à l'accueil.
- Il s'ouvre au premier appui sur Jouer d'une sauvegarde neuve. Une sauvegarde qui a déjà une partie ne le voit pas ; il reste dans Réglages, « Jouer le tuto ».
- 30 écrous la première fois qu'on le finit, rien ensuite. Il ne compte ni dans les succès ni dans les records.

## Code
`Sim/Lesson.cs` (étapes et garde-fous), `UI/Coach.cs` (consigne, avancement, halo, bouton Passer), `Game/Pointers.cs` (cercle et flèche), `Game/Game.cs` (`StartLesson`, `SkipLesson`, `Graduation`). La consigne est en haut au centre sur un écran debout, en colonne à gauche sur un écran couché pour ne pas cacher le combat.
