# Sunjunk, état au 2026-12-28

RPG coop de chasse au monstre à trois, parties d'environ cinq minutes, pour le catalogue Play Store de Léïa. Unity 6000.0.85f2, URP, Android. Projet dans `jeu/`, serveur dans `serveur/`.

## Décisions de Léïa
- Nom : Sunjunk (`docs/noms.md`). Identifiant `com.altaxia.sunjunk`, qui ne change plus après la première mise en ligne.
- Style : 3D propre et illustrée (Fading Echo, Palia), énergie pop et « scrappy », sans contour noir ni marron. Champions jeunes, jamais déprimés, sans cliché.
- Univers : désert très coloré sur les ruines d'une civilisation solarpunk. Au soleil les monstres se rechargent, à l'ombre ils deviennent fragiles.
- Le jeu ne tourne pas autour du lézard : plusieurs monstres, modes et niveaux.
- Les armes restent telles quelles. Les objets fabriqués sont des gadgets à part.
- Les tenues sont modelées ici, près du corps, sans génération 3D. Les corps des champions, eux, partent des images validées passées en 3D : le modelage par code a été refusé.
- Interface et parcours à la Brawl Stars. Roblox seulement après la version Play Store.
- Étapes à enchaîner sans demander de feu vert.
- Supers combinés entre champions : refusés, trop durs à utiliser avec des bots. Une nouveauté doit marcher en solo, sans dépendre du moment où un bot agit.
- Vibrations du téléphone : refusées.
- Effets : jamais de formes plates unies face caméra (« SVG collé », refusé). Volumes éclairés, lumière, fumée, liquide. Les zones de danger au sol restent nettes, pour la lecture.
- Les monstres d'origine plaisent tels quels (« nickel »), ne pas les retoucher. De près, un visage figé ou des yeux écarquillés sont rejetés.

## Ce que contient le jeu
- 8 champions jouables, deux par classe (`docs/heros/equipe.md`). Tenues en collections : « Spectacle de l'école » et « Jour de lessive ».
- 7 monstres : lézard, crabe-tram, autruche, Matelas, Chenille, Pieuvre, Taupe. 9 petites bêtes. 4 arènes, 15 modes, 40 niveaux avec huit aléas, quatre combats à deux grands monstres et un coffre tous les cinq niveaux (`docs/niveaux.md`), 1v1 et 3v3 (`docs/duels.md`).
- Écrans : chargement, accueil, camp, boutique, classes, succès, Traversée, Parties, salle en ligne, bilan.
- Musique par arène, pour les monstres et pour les duels ; cris propres à chaque monstre.
- Combat : traînées et éclats de couleur, gel d'image au coup, chiffres, compteur de coups d'affilée avec encouragements, son des coups qui monte avec la série, ralenti de victoire. Tout respecte le réglage « moins de mouvements ».
- Supers : un effet propre à chaque champion (`Scripts/Game/Supers.cs`), visible en partie et dans la fiche avec « Essayer ». Matières d'effet : `Glow` (halos et traits), `Energy`, `Smoke`, `Liquid`, `Puddle`, `Wave`, `Scorch`, `Trail`.
- Bricolages : 24 trouvailles, trois par champion, choisies à 25 % et à 60 % de la partie et perdues à la fin, renforçables une fois (`docs/bricolages.md`). En solo la partie attend le choix.
- Tuto : une partie guidée en sept étapes au premier « Jouer » d'une sauvegarde neuve, puis dans Réglages (`docs/tuto.md`).
- 1v1 : deux champions identiques reçoivent des tenues différentes ; le rival a le nom, la barre, la peinture et l'anneau à crocs rouges.
- Champions de près : relief et textures refaits, yeux dessinés par le jeu, regard, clignements, sourcils et bouche, souffle, tête qui suit la caméra, gestes de joie sur l'accueil.
- Multijoueur : serveur .NET autoritaire, salles à code, bots pour les places vides, reprise après coupure (`docs/multi.md`, protocole 8).

## En attente
- Hébergement public du serveur, compte Play et signature de sortie : décisions de Léïa.
- Marque : Sunjunk et les noms des champions n'ont eu qu'une recherche rapide. INPI et EUIPO à faire avant la sortie.
- À la sortie (demande de Léïa, 28 déc.) : promo croisée « More from Altaxia » dans les réglages de Sunjunk, et mise à jour de Relicat et Lullbreakers pour annoncer Sunjunk. Détail dans la mémoire `project_promo_croisee_jeux.md`.

## Construire et vérifier
- Mise en place : `-executeMethod Coop.EditorTools.Setup.Run`, à relancer après l'ajout d'un champ dans `Library`.
- Appli : `-buildTarget Android -executeMethod Coop.EditorTools.BuildApk.Run`, sortie `jeu/Builds/Sunjunk.apk`, environ 12 minutes. Elle doit rester sous 30 Mio, limite d'envoi vers le téléphone de Léïa.
- Tests Unity : `-runTests -testPlatform EditMode`.
- Serveur : `dotnet run --project serveur -c Release` (port 8080, `/sante`). Tests : `serveur/tests`, parties `codec Dunes`, `codec Pools`, `codec Yard`, `codec Fair`, `modes`, `salles`, `bricolages`, `tuto`, `equilibre`, et `reseau` seule (elle mesure des délais).
- Visages de face : `-executeMethod Coop.EditorTools.FaceBoard.Run -coopEyes -coopOut <dossier>`. Portraits : `Coop.EditorTools.Portraits.Run`, à relancer après un changement de visage.
- Matières seules, sans réimporter les modèles : `Coop.EditorTools.Setup.Looks`, à lancer après l'ajout d'une matière dans `Library`.
- Voir un super en partie : `Shots.Run` avec le plan `combat:<Champion>:1280x720:0.4,0.9:3:0`, instants comptés depuis le départ du super.
- Voir un bricolage en partie : plans `choix:`, `bricolage:` et `porte:` de `Shots.cs`. Le dernier champ donne les niveaux, deux bits par bricolage (2, 8 ou 32 pour un bricolage renforcé). Pour les phares de Roz, prendre `combat:Roz:1000x800:0.5,0.9:3:3:1::8`.
- Voir le tuto : plans `tuto:<Champion>:540x1170:<instants>` (dix par étape plus les secondes, `:pc` à la fin pour le clavier) et `premier:` (première ouverture, Passer).
- Un seul Unity à la fois sur `jeu/`.

## Pièges
- La simulation (`Scripts/Sim`) avance en x, la gauche et la droite sont en z ; `Space3.cs` convertit vers Unity. Le serveur compile les mêmes fichiers.
- Changer l'état transmis impose de monter le numéro dans `Net/Protocol.cs` et de relancer les parties `codec`.
- Shaders en `float` : en `half`, des points parasites apparaissent. Pas de post-traitement.
- `Assets/link.xml` garde l'Input System, appelé par réflexion.
- Le joueur en ligne n'a que l'état transmis : un effet qui lit un champ privé de la simulation y reste invisible. Exemple corrigé : l'ombre du Parapluie, lue dans `hunt.Paints` par `Hero.Overhead`.
- `hunt.Scraps` change de taille en cours de partie.
- Dans une capture, un bot joue à la place du joueur : `hunt.Player` est nul, il faut suivre `hunt.Heroes[0]`.
- Visages : les textures `*-corps.jpg` n'ont plus d'yeux (`art/modeles/visages.py`). `Shaders/Visage.hlsl` les dessine, `Scripts/Game/Face.cs` porte les repères de chaque champion. Refaire une texture de champion oblige à repasser `visages.py`.
- Quelques sommets des modèles ont une normale nulle ; `Paint.shader` prend alors celle de la facette, sinon des éclats orange apparaissent.
- `Supple.cs` ajoute souffle, inertie et regard après l'animation, dans `LateUpdate`.
- Poids de l'APK : l'envoi vers le téléphone est limité à 30 Mio. Après la construction, `python jeu/Outils/serrer-apk.py <entrée> <sortie>` recompresse sans rien changer au contenu (1 Mo gagné, 45 s). `ModelImport.cs` réduit aussi les clés des os immobiles, les tangentes et le relief ; augmenter `GetVersion` à chaque changement de réglage.
- Le relief s'efface sur la peau du visage (`Skin` dans `Visage.hlsl`), sinon les coutures de la texture se voient.
- Peau des champions : les modèles générés soudent manches, cheveux et vêtement. `corps.py` a `unstick` (découpe une manche soudée au vêtement) et `melt` (adoucit les poids autour d'un point). Un triangle qui s'étire en pique pendant un coup vient de là, pas du geste.
- Texture de Magpie retouchée à la main (bande jaune de l'épaule), dans `art/modeles/magpie/magpie-couleur.jpg` et `jeu/Assets/Models/Magpie/Magpie-corps.jpg`. Un nouvel export du modèle peut l'écraser : garder ces deux fichiers. L'original est dans la sauvegarde `2026-12-28-avant-gestes/textures-magpie`.
- `magpie/magpie.py` et `glare/glare.py` sont en CRLF, les autres scripts en LF.
- Articulations : `art/modeles/articuler.py` borne coudes et mains (`LIMITS`). Regarder les mains de près avant d'envoyer une vidéo.

## Vérifié et non vérifié
- Version 1.4 : 48 tests Unity sur 48 ; serveur `tuto`, `modes`, `salles`, `bricolages`, `reseau` et les quatre `codec` réussis. `equilibre` relancé sur les niveaux 25 et 40 seulement, mêmes résultats qu’en 1.3.
- Tuto : les huit champions le finissent en 21 à 34 s avec un joueur automatique, sans tomber. Chaque étape regardée en portrait et en paysage. Aucune personne ne l'a encore joué.
- Les 24 bricolages et l'écran de choix (portrait et paysage) regardés en partie, ainsi que la pause ouverte pendant un choix.
- Les huit supers regardés dans la fiche et en partie, et le 1v1 Drip contre Drip en paysage et en portrait. Le pari gagné de Carom n'a été vu que dans la fiche.
- Le coût des nouveaux effets (fumée et halos transparents) n'a pas été mesuré sur téléphone.
- Captures regardées : les huit champions de près, l'accueil, les mouvements image par image, la fête foraine, la Pieuvre, la Taupe et les petites bêtes. Après la correction de la peau : Magpie, Glare, Carom et Mizzle en train de frapper, une nuit, les nids, le combat Crabe-tram et Taupe, la fiche du niveau 22.
- APK 1.4 (code 5) : 29,7 Mio après `serrer-apk.py`, signé avec la clé de test habituelle, donc installable par-dessus le précédent.
- Jamais essayé sur un vrai téléphone : fluidité, manches tactiles, sons, partie en ligne depuis Android. Le jeu vise la fréquence de l'écran (60 à 120 images par seconde) et baisse d'abord la cadence, puis la définition, si le téléphone peine.
- L'équilibre vient de parties entre bots, six par niveau. Avec les bricolages, les 40 niveaux se gagnent 6 fois sur 6, sauf le 25 (5 sur 6) et le 40 (2 sur 6).
- Glare : au plus fort de son super, de petits éclats restent au bout des mèches de devant, visibles seulement en gros plan.

## Retour en arrière
Copies hors du projet, dans `Documents/Projets/rpg-coop-sauvegardes/` : `2026-12-28-avant-passe-combat` (tout), `2026-12-28-avant-visages` (textures avec les yeux peints), `2026-12-28-avant-gestes` (modèles, scripts et peau avant la correction des coudes), `2026-12-28-appli-precedente` (APK du 27 décembre), `2026-12-28-appli-1.0` à `-1.4` (APK de chaque version), `2026-12-28-avant-bricolages` (code, serveur et docs avant les bricolages), `2026-12-28-avant-tuto` (idem avant le tuto).

## Suite
1. Retour de Léïa sur l'appli 1.4, sur un vrai téléphone : tuto, fluidité, choix des bricolages, difficulté du niveau 40.
2. Hébergement du serveur pour jouer entre amis.
