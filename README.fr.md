<p align="center"><img src="docs/images/banner.jpg" alt="Sunjunk et ses huit champions côte à côte" width="100%"></p>

<h1 align="center">Sunjunk</h1>

<p align="center">Trois amis, un monstre géant, cinq minutes.<br>
Une chasse au monstre en coopération pour Android, faite avec Unity. <a href="README.md">Read in English</a></p>

Sunjunk se passe dans un désert très coloré, sur les ruines d'une civilisation solaire. Les monstres se rechargent au soleil et deviennent fragiles à l'ombre. Des fleurs solaires entourent l'arène : en rabattre une fait tomber l'ombre dont on a besoin.

On joue un champion dans une équipe de trois. Des bots prennent les places vides, donc on peut chasser seul ou entre amis.

| | |
|---|---|
| ![Drip encadre le sable avec son chef-d'œuvre](docs/images/drip.jpg) | ![Le nuage de Mizzle inonde le sol sous un arc-en-ciel](docs/images/mizzle.jpg) |
| **Drip** soigne ceux qui marchent dans sa peinture. | **Mizzle** promène en laisse le dernier nuage du désert. |

## Ce que contient le jeu

- Huit champions répartis en quatre classes
- Sept monstres géants, dont un crabe fait d'un tramway et une pieuvre qui est aussi un manège
- Quatre arènes et quinze modes, dont des duels et des combats à trois contre trois
- Une traversée de 40 niveaux, avec des aléas comme la nuit, la tempête ou les braises
- 24 bricolages, des trouvailles choisies en pleine chasse et perdues à la fin

| Classe | Champions | Ce que fait la classe |
|---|---|---|
| Rempart | Roz, Bumper | Attire le monstre |
| Casseur | Magpie, Lido | Arrache plus de pièces au monstre, donc plus de butin |
| Tireur | Carom, Glare | Fait plus mal sur les points faibles |
| Réparateur | Drip, Mizzle | Relève plus vite un allié tombé |

<p align="center">
<img src="docs/images/home.jpg" alt="Accueil avec une équipe de trois" width="31%">
<img src="docs/images/champion.jpg" alt="Roz et sa portière en bouclier" width="31%">
<img src="docs/images/journey.jpg" alt="Premiers niveaux de la traversée" width="31%">
</p>

Au quart de la chasse, puis un peu après la moitié, chaque champion choisit un bricolage parmi trois. Reprendre le même le renforce.

![Choix entre trois bricolages pour Glare](docs/images/tinkers.jpg)

![La Pieuvre, un manège aux bras rayés](docs/images/octopus.jpg)

## Commandes

| Action | Tactile | Clavier et souris |
|---|---|---|
| Se déplacer | Glisser sur la moitié gauche | Flèches, ou Z, Q, S, D |
| Attaquer | Toucher la moitié droite, ou glisser pour viser | Clic pour viser, J ou Entrée pour une visée automatique |
| Super | Toucher son bouton, ou glisser depuis lui pour viser | Clic droit ou Espace |

Le jeu se joue en portrait et en paysage.

## Fonctionnement

Les règles du jeu tiennent dans un dossier de C# sans Unity, [`Scripts/Sim`](jeu/Assets/Scripts/Sim). Le téléphone et le serveur compilent les mêmes fichiers.

```mermaid
flowchart LR
    S["Scripts/Sim<br>règles, monstres, bots"] --> P["Téléphone<br>Unity"]
    S --> V["Serveur<br>.NET"]
    P -- "commandes du joueur" --> V
    V -- "état de la chasse" --> P
```

- En ligne, le serveur joue la chasse à 60 pas par seconde. Le téléphone n'envoie que ses commandes.
- Son propre champion bouge tout de suite. Le téléphone rejoue les commandes que le serveur n'a pas encore vues, puis lisse l'écart.
- Une salle s'ouvre avec un code de cinq lettres. Si quelqu'un est coupé, un bot prend sa place jusqu'à son retour.
- Il n'y a ni discussion ni pseudo, donc les joueurs n'échangent aucune donnée personnelle.
- Des bots jouent chaque niveau plusieurs fois pour en mesurer la difficulté.
- Les yeux, les clignements et le regard sont dessinés par un shader par-dessus la texture de chaque champion.
- Les bruitages sont synthétisés par le jeu.

## Lancer le projet

**Le jeu.** Ouvrir le dossier `jeu` avec Unity 6000.0.85f2 et le module Android, puis lancer la scène `Assets/Scenes/Jeu.unity`. Pour construire l'application Android dans `jeu/Builds` :

```bash
Unity -batchmode -quit -projectPath jeu -buildTarget Android -executeMethod Coop.EditorTools.BuildApk.Run
```

**Le serveur.** Il demande le SDK .NET 10 et écoute sur le port 8080.

```bash
dotnet run --project serveur -c Release
```

L'hébergement, les réglages et les tests sont décrits dans le [guide du serveur](serveur/LISEZMOI.md).

| Dossier | Contenu |
|---|---|
| `jeu` | Projet Unity |
| `serveur` | Serveur multijoueur, client de démonstration et tests |
| `art` | Sources des champions et des monstres, scripts Blender, musique |
| `docs` | Conception du jeu |
| `prototype` | Première version jouable, dans le navigateur |

## État

Sunjunk est en développement, en version 1.4. Il n'est pas encore sur Google Play et n'a pas de serveur public : pour jouer en ligne, il faut lancer le sien.

## Crédits et droits

- Conception et code : Altaxia
- Polices : Bungee et Barlow, SIL Open Font License

Ce dépôt n'a pas de licence libre. Le code peut être lu ; pour réutiliser quelque chose, images et musique comprises, merci de demander.
