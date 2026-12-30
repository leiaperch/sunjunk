<p align="center"><img src="docs/images/banner.jpg" alt="Sunjunk, with its eight champions side by side" width="100%"></p>

<h1 align="center">Sunjunk</h1>

<p align="center">Three friends, one giant monster, five minutes.<br>
A co-op monster hunt for Android, made with Unity. <a href="README.fr.md">Lire en français</a></p>

Sunjunk is set in a bright desert, on the ruins of a solar civilisation. The monsters recharge in the sun and turn fragile in the shade. Solar flowers stand around the arena: knock one down and it casts the shadow you need.

You play one champion out of a team of three. Bots fill the empty seats, so you can hunt alone or with friends.

| | |
|---|---|
| ![Drip frames the sand with his masterpiece](docs/images/drip.jpg) | ![Mizzle's cloud floods the ground under a rainbow](docs/images/mizzle.jpg) |
| **Drip** heals whoever walks in his paint. | **Mizzle** walks the last cloud of the desert on a leash. |

## What is in the game

- Eight champions in four classes
- Seven giant monsters, among them a crab made from a tram and an octopus that is also a merry-go-round
- Four arenas and fifteen modes, including 1v1 duels and 3v3 battles
- A 40-level journey with hazards such as night, storms and embers
- 24 tinkers, small inventions picked in the middle of a hunt and lost when it ends

| Class | Champions | What the class does |
|---|---|---|
| Rampart | Roz, Bumper | Draws the monster's attention |
| Breaker | Magpie, Lido | Tears more parts off the monster, for more loot |
| Shooter | Carom, Glare | Hits weak points harder |
| Mender | Drip, Mizzle | Gets a fallen ally up faster |

<p align="center">
<img src="docs/images/home.jpg" alt="Home screen with a team of three" width="31%">
<img src="docs/images/champion.jpg" alt="Roz and her car door shield" width="31%">
<img src="docs/images/journey.jpg" alt="First levels of the journey" width="31%">
</p>

At a quarter of the hunt, and again a little past the middle, each champion picks one tinker out of three. Taking the same one twice makes it stronger.

![Choosing between three tinkers for Glare](docs/images/tinkers.jpg)

![The octopus, a merry-go-round with striped arms](docs/images/octopus.jpg)

## Controls

| Action | Touch | Keyboard and mouse |
|---|---|---|
| Move | Drag on the left half | Arrows or W, A, S, D |
| Attack | Tap on the right half, or drag to aim | Click to aim, J or Enter to aim automatically |
| Super | Tap its button, or drag from it to aim | Right click or Space |

The game plays in portrait and in landscape. Its interface is in French for now.

## How it works

The rules of the game live in one folder of plain C#, [`Scripts/Sim`](jeu/Assets/Scripts/Sim). The phone and the server compile the same files.

```mermaid
flowchart LR
    S["Scripts/Sim<br>rules, monsters, bots"] --> P["Phone<br>Unity"]
    S --> V["Server<br>.NET"]
    P -- "player input" --> V
    V -- "state of the hunt" --> P
```

- Online, the server runs the hunt at 60 steps per second. The phone only sends its input.
- Your own champion moves right away. The phone replays the input the server has not seen yet, then smooths the difference.
- Rooms open with a five-letter code. If someone drops out, a bot takes over until they come back.
- There is no chat and no username, so players share no personal data with each other.
- Bots play every level several times to measure its difficulty.
- Eyes, blinks and glances are drawn by a shader on top of each champion's texture.
- Sound effects are synthesised by the game.

## Run it

**The game.** Open the `jeu` folder with Unity 6000.0.85f2 and Android support, then play the `Assets/Scenes/Jeu.unity` scene. To build the Android app into `jeu/Builds`:

```bash
Unity -batchmode -quit -projectPath jeu -buildTarget Android -executeMethod Coop.EditorTools.BuildApk.Run
```

**The server.** It needs the .NET 10 SDK and listens on port 8080.

```bash
dotnet run --project serveur -c Release
```

Hosting, settings and tests are described in the [server guide](serveur/LISEZMOI.md) (in French).

| Folder | Content |
|---|---|
| `jeu` | Unity project |
| `serveur` | Multiplayer server, demo client and tests |
| `art` | Champion and monster sources, Blender scripts, music |
| `docs` | Game design, in French |
| `prototype` | First playable version, in the browser |

## Status

Sunjunk is in development, at version 1.4. It is not on Google Play yet, and there is no public server: playing online means running your own.

## Credits and rights

- Design and code: Altaxia
- Typefaces: Bungee and Barlow, SIL Open Font License

This repository has no open source licence. You are welcome to read the code; please ask before reusing anything, art and music included.
