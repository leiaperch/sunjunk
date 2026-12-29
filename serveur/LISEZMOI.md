# Serveur Sunjunk

Il joue les parties avec les fichiers de `jeu/Assets/Scripts/Sim` et parle aux téléphones avec ceux de `Scripts/Net`. Il faut le SDK .NET 10.

## Lancer

Depuis la racine du projet :

```sh
dotnet run --project serveur -c Release
dotnet run --project serveur/demo -c Release -- ws://127.0.0.1:8080
dotnet run --project serveur/tests -c Release
```

La démo crée une salle et joue une chasse avec un bot. Ses arguments sont l'adresse, le code d'une salle à rejoindre (`-` pour en créer une), l'arène et le mode. `http://127.0.0.1:8080/sante` répond `ok` suivi du nombre de salles.

Les tests ouvrent les ports 5290 à 5293. `-- codec` (suivi au besoin d’une arène), `-- reseau`, `-- modes`, `-- salles` et `-- equilibre` lancent une seule famille.

## Héberger

```sh
docker build -f serveur/Dockerfile -t sunjunk-serveur .
docker run -d -p 8080:8080 sunjunk-serveur
```

Pour servir en `wss`, placez un relais HTTPS devant et mettez `COOP_PROXY=1`, seulement si le port n'est joignable que par ce relais. Les salles vivent en mémoire : une seule instance, et un redémarrage les ferme.

## Réglages

| Variable | Défaut | Rôle |
|---|---|---|
| `COOP_PORT` | 8080 | Port d'écoute |
| `COOP_MAX_SALLES` | 200 | Salles ouvertes en même temps |
| `COOP_MAX_CONNEXIONS` | 600 | Connexions en même temps |
| `COOP_MAX_PAR_ADRESSE` | 8 | Connexions par adresse |
| `COOP_OUVERTURES_PAR_MINUTE` | 30 | Nouvelles connexions par adresse et par minute |
| `COOP_MESSAGES_PAR_SECONDE` | 120 | Messages acceptés par connexion |
| `COOP_PROXY` | 0 | À 1, lit l'adresse transmise par le relais |

Des joueurs derrière la même box ou le même opérateur partagent une adresse : relevez les deux plafonds par adresse si des connexions sont refusées.
