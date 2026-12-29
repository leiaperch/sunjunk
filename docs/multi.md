# Multijoueur

Trois personnes dans une chasse ou une mission, deux en Duel, six en Plein soleil, réunies par un code de cinq lettres. Les places vides et les absents sont tenus par des bots.

## Décisions

1. **Le serveur joue la partie.** Il exécute les mêmes fichiers C# que le téléphone (`jeu/Assets/Scripts/Sim`), à 60 pas par seconde. Les téléphones envoient leurs commandes et reçoivent l'état. Écartés : un téléphone hôte (la partie meurt s'il coupe) et le calcul identique partout (les réels diffèrent d'un processeur à l'autre).
2. **WebSocket, messages binaires.** Passe partout en Wi-Fi et en 4G, sans compte ni service tiers. Un seul port, `wss://` en ligne.
3. **Son propre champion réagit tout de suite.** Le téléphone avance son champion sans attendre, puis corrige en douceur l'écart avec le serveur. Tout le reste est affiché avec 100 ms de retard, entre deux états reçus.
4. **Un champion par personne, sans doublon** dans une équipe : premier arrivé, premier servi.
5. **Départ ou coupure :** un bot reprend le champion aussitôt ; la personne le récupère si elle revient avec son jeton avant la fin.
6. **Le butin** est celui de la chasse, identique pour tous, rangé sur chaque téléphone.
7. **Aucun texte libre** entre joueurs : ni pseudo ni discussion. Rien à modérer, aucune donnée personnelle.

## Coupures, départs et retours (version 2 du protocole)

- Une personne coupée est remplacée par un bot après 2,5 s de silence et reprend son champion à son retour.
- Un jeu fermé en pleine partie peut y revenir pendant 10 minutes côté téléphone, tant que le serveur garde la place : `Online.Ticket` est gardé dans PlayerPrefs, `Online.Return` le rejoue.
- Une personne coupée au moment de la fin reçoit l'état final et son butin en revenant.
- L'hôte prêt lance un compte à rebours de 15 s ; la chasse part avec des bots aux places non prêtes. Changer un réglage l'annule.
- Un hôte coupé plus de 4 s passe la main. Une salle sans personne se ferme tout de suite.
- Limite par adresse : IPv4 telle quelle, IPv6 par bloc /64.
- Adresse saisie : un nom de domaine passe en `wss://`, une adresse locale en `ws://` port 8080.

## Équipes, modes et niveaux (depuis la version 3 du protocole)

- Une salle a six places ; `Rules.Seats` dit combien sont ouvertes. En affrontement, les places se partagent par équipes de `Rules.SideSize`, et `Online.Switch` fait passer dans l'autre équipe.
- L'hôte choisit une arène et un mode (`Online.Setup(arena, mode)`) ou un niveau de la Traversée (`Online.Setup(level)`).
- Un mode trop petit pour le nombre de personnes présentes est refusé (`Refusal.TooMany`).

## Versions 6 à 8 du protocole

- Le numéro vit dans `Net/Protocol.cs`. Un téléphone et un serveur de versions différentes refusent de se parler : les deux se mettent à jour ensemble.
- La version 6 transporte les huit champions et leurs états propres (dont `HeroData.Under` pour Lido sous le sable), les sept monstres et les neuf petites bêtes et jusqu'à seize tenues par champion (`Limits.Skins`).
- Le serveur refuse un champion au-delà de `Config.Playable`.
- La version 7 ajoute les nids (`CritterKind.Nest`) et les missions à deux grands monstres : un grand monstre absent de l'état reçu est battu.
- La version 8 ajoute les bricolages (`docs/bricolages.md`) : le choix du joueur, les niveaux portés et le temps restant pour choisir.

Tests : `dotnet run --project serveur/tests -c Release -- <partie>`, avec `codec Dunes`, `codec Pools`, `codec Yard`, `codec Fair`, `reseau`, `modes`, `salles`, `bricolages` ou `equilibre`, lançables en même temps. `reseau` mesure des délais : à lancer seule, une machine chargée la fait échouer.
