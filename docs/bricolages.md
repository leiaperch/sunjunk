# Les bricolages

Demande de Léïa : le jeu était répétitif, deux parties avec le même champion se ressemblaient trop. Un bricolage est une trouvaille choisie pendant la partie et perdue à la fin. L'arme garde sa mécanique.

## Règles

- Chaque champion a trois bricolages, proposés tous les trois ensemble, à 25 % et à 60 % de la partie (`Tinkers.Moments`).
- Reprendre le même bricolage le renforce, jusqu'au niveau 2.
- En solo, la partie attend le choix. En ligne, il y a 9 secondes, puis le hasard décide. Les bots choisissent seuls.
- Pas de bricolages en 1v1 ni en 3v3 : les deux camps restent à égalité.
- Les bricolages portés s'affichent sous le chrono, avec un « + » quand ils sont renforcés.

## Les vingt-quatre

| Champion | Bricolage | Effet | Renforcé |
|---|---|---|---|
| Roz | Carillon | Un coup de portière sur trois sonne et repousse tout devant elle. | L’onde frappe deux fois plus fort. |
| Roz | Pleins phares | Plantée, la portière allume ses phares et brûle ce qui passe devant. | Les phares brûlent deux fois plus fort. |
| Roz | Airbag | Sous la moitié de sa vie, il se déclenche, repousse les bêtes et la protège 1,5 s. | Il se regonfle presque deux fois plus vite. |
| Magpie | Ferraille piégée | Un coup sur quatre lâche une ferraille qui explose. Celles de son super aussi. | Les explosions font deux fois plus mal. |
| Magpie | Tourniquet | De la ferraille tourne autour d’elle et blesse ce qui l’approche. | Elle tourne plus vite et blesse deux fois plus. |
| Magpie | Cuirasse | Chaque ferraille portée arrête 7 % des coups reçus. | Chaque ferraille en arrête 12 %. |
| Carom | Bille jumelle | Au premier rebond, sa bille se dédouble, et la jumelle vise toute seule. | Elle se dédouble aux deux premiers rebonds. |
| Carom | Bille pétard | Sa bille explose sur ce qu’elle touche. | L’explosion est plus large et deux fois plus forte. |
| Carom | Bille boomerang | Après avoir touché, sa bille fait demi-tour et frappe encore. | Elle revient deux fois. |
| Drip | Trampoline | Ses flaques font sauter les bêtes qui marchent dedans. | Elles sautent plus loin et deux fois plus mal. |
| Drip | Glu | Dans sa peinture, les bêtes ralentissent et prennent des coups 15 % plus forts. | Les coups y sont 30 % plus forts. |
| Drip | Séchage éclatant | En séchant, chaque flaque éclate : elle blesse les bêtes et soigne les alliés. | L’éclat est deux fois plus fort. |
| Bumper | Renvoi | Chaque coup encaissé repart en onde autour de lui. | L’onde frappe deux fois plus fort. |
| Bumper | Auto tamponneuse | Plus il est gonflé, plus il court vite, et il bouscule ce qu’il touche. | Il court encore plus vite et cogne deux fois plus. |
| Bumper | Deuxième souffle | Son super revient plus vite et souffle une seconde fois juste après. | Le second souffle est aussi fort que le premier. |
| Lido | Sillage | Sous le sable, il blesse tout ce qu’il traverse. | Le sillage blesse deux fois plus. |
| Lido | Flair | Il frappe 35 % plus fort les bêtes à moins de la moitié de leur vie. | Il les frappe 70 % plus fort. |
| Lido | Casse-croûte | Il reprend de la vie quand une bête éclate, et à chaque coup sur un grand monstre. | Il en reprend deux fois plus. |
| Glare | Prisme | Chaud, son rayon se divise vers une autre cible. S’il n’y en a pas, il frappe plus fort. | Il se divise vers deux autres cibles. |
| Glare | Braises | À pleine chaleur, le sol s’embrase sous sa cible. | Les braises brûlent deux fois plus. |
| Glare | Thermos | Son rayon garde la moitié de sa chaleur quand elle change de cible. | Il garde toute sa chaleur. |
| Mizzle | Parapluie | Son nuage fait de l’ombre. Dessous, les alliés prennent des coups 20 % moins forts. | Les coups y sont 40 % moins forts. |
| Mizzle | Orage | Le nuage lance un éclair toutes les 2 s sur la bête la plus proche. | Un éclair par seconde. |
| Mizzle | Grêle | Un coup sur trois tombe en grêle et gèle les petites bêtes. | La grêle fait deux fois plus mal et gèle plus longtemps. |

## Dans le code

- `Sim/Tinkers.cs` : textes, icônes et moments. `Sim/Tricks.cs` : effets dans la simulation. `Game/TinkerView.cs` : effets visibles. `UI/TinkerPicker.cs` : écran de choix et pastilles.
- `Hero.Tricks` range les niveaux sur deux bits par bricolage. `Hero.Offer` est le temps restant pour choisir.
- Réseau : version 8 du protocole. Le nuage du Parapluie se lit dans `hunt.Paints` (`Hero.Overhead`), car le champ privé `cloud` n'existe pas chez le joueur en ligne.
- Tests : `Tests/EditMode/TinkerTests.cs`, et la partie `bricolages` du serveur.
