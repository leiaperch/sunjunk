# Images de départ des modèles 3D

Artlist, retouche d'image (groupe 604, 125 crédits l'image). Accord : 9 500 crédits au plus.
Dépensé : 11 images, 1 375 crédits. Reste prévu : 3 champions et le lézard à 1 200, 4 armes à 740, soit 7 760. Total prévu : 9 135.

| Fichier | Génération retenue | Références | Demande résumée |
|---|---|---|---|
| roz/roz-pose-a.png | 01a2b4e9-5e53-71bf-8cb5-f5c3d95cdfbd | image 18 | pose en A, mains vides (budget précédent) |
| magpie/magpie-pose-a.png | 01a2b4fb-7ff5-7243-bd98-41f74f9a3d7a | image 16 | petite et fine, veste courte, pose en A |
| carom/carom-pose-a.png | 01a2b4fb-8395-7e5d-be70-e236adf9d8ef | carom-1, image 17 | col montant, poche, pièce au coude, sourire en coin |
| drip/drip-pose-a.png | 01a2b4f9-ca0f-7327-80a1-19b7e6b48d49 | image 16, roz-pose-a | crête menthe, salopette rouge, pose en A |
| lezard/lezard-pose.png | 01a2b4f9-e134-7fd5-bc24-bcc1845d96e9 | image 14, roz-pose-a | cornes à segments solaires, machine dans le dos |
| armes/portiere.png | 01a2b4fb-876e-79fb-b861-007995d4d97c | portiere-1 | portière seule, sans marron |
| armes/aimant.png | 01a2b4f9-f395-783a-bc61-95563f5154ab | image 16 | perche droite, aimant et boule de ferraille |
| armes/lance-pierre.png | 01a2b4f9-fbb3-7085-a214-9cb37fe256b8 | image 17 | tubes soudés et peints |
| armes/peinture.png | 01a2b4fa-03c7-709b-980f-fdf196971cec | image 16 | bonbonne et pistolet côte à côte |

Écartées, dans `essais/` : magpie-1 (01a2b4f9-c09f-7973-a913-1802b0869680, corps copié sur Roz), carom-1 (01a2b4f9-d636-7786-98d1-2668c1bea5bb, trop sage), portiere-1 (01a2b4f9-ea56-78b6-a7a9-6835d03d288d, accessoires collés et taches marron).

À corriger sur les modèles : fin contour sombre restant (Carom, Drip, lézard), touches marron de la machine du lézard et de la poche du lance-pierre. Les épaulettes de Roz seront modelées à part, sans crédits.

## Modèles 3D (Tripo sur Artlist, accord du 2026-12-27)

| Modèle | Génération | Qualité | Crédits | Fichier |
|---|---|---|---|---|
| Magpie | 01a2b506-d2ba-727b-8e8a-9dde21c38268 | haute | 1 200 | magpie/source/magpie.glb |
| Carom | 01a2b507-7260-7bbe-91b6-3c530f1a7709 | haute | 1 200 | carom/source/carom.glb |
| Drip | 01a2b507-9a37-73ef-a7a3-dbae9a7f77d7 | haute | 1 200 | drip/source/drip.glb |
| Lézard | 01a2b508-cc49-71c2-bae3-3d7ab249268e | haute | 1 200 | lezard/source/lezard.glb |
| Portière | 01a2b509-1d6f-7a62-a310-1414a267e40f | moyenne | 740 | armes/source/portiere.glb |
| Perche à aimant | 01a2b50a-cf1f-754f-a253-782c009366b7 | moyenne | 740 | armes/source/aimant.glb |
| Lance-pierre | 01a2b50b-2623-777a-b5dd-1872b82e48a8 | moyenne | 740 | armes/source/lance-pierre.glb |
| Bonbonne + pistolet | 01a2b50c-3cb3-7805-881d-ea234072728c | moyenne | 740 | armes/source/peinture.glb |

Dépensé sur l'accord de 9 500 : 1 375 (images) + 7 760 (modèles 3D) = 9 135. Reste 365.

### Reprises sans crédits
- Portière : la génération a sorti une cabine à deux faces. `armes/couper-portiere.py` (coupe à x = 0.17) garde la face peinte et ferme le dos : `armes/portiere.glb`, 8 652 triangles.
- Contrôle visuel : `controle.py`. Planche : `modeles-3d.jpg`.
- Couleurs corrigées par `couleurs.py` : `*-couleur.jpg` à côté de chaque modèle (brun, rouille et coiffure de Magpie).
- Roz animée : `corps.py` (squelette commun), `roz/roz.py` (repères et tenue), `roz/clips.py` (repos, course, coup), `roz/construire.py` (écrit `roz/roz.blend`). Rendus par `scene.py`, contrôle des pieds par `pieds.py`.
- Magpie, Carom et Drip animés : `<nom>/<nom>.py` (repères, arme, mouvements), `gestes.py` (prises et foulée), `articuler.py` (bras dans les limites du corps), `assembler.py` (écrit `<nom>/<nom>.blend`).
- Reste : cornes du lézard à découper en segments et son squelette.

## Deuxième vague (2026-12-27, 125 crédits l'image)

| Image | Génération | Référence |
|---|---|---|
| bumper/bumper-pose-a.png | 01a2b70d-55db-7f78-9dfa-8613b7e86a40 | drip-pose-a, style seul |
| coil/coil-pose-a.png | 01a2b70d-6162-73bf-9afd-4b2c9875be95 | drip-pose-a, style seul |
| glare/glare-pose-a.png | 01a2b70d-6c3d-7802-a8c1-5700220f6080 | drip-pose-a, style seul |
| splice/splice-pose-a.png | 01a2b70d-76cd-7d01-ae51-d7d0688d7fb8 | carom-pose-a, style seul |
| fanfare/roz-fanfare.png | 01a2b70d-8087-75f5-aaed-3b16387e3dd7 | roz-pose-a |
| fanfare/magpie-fanfare.png | 01a2b70d-8977-7662-8fb8-0ce9e4009452 | magpie-pose-a |
| fanfare/carom-fanfare.png | 01a2b70d-9345-79bd-9ff3-897675136c05 | carom-pose-a |
| fanfare/drip-fanfare.png | 01a2b70d-9ebe-7aa8-a58e-7093b39d25f6 | drip-pose-a |
| phalene/phalene.png | 01a2b70d-a5ea-7efd-be96-002e500de13a | lézard, style seul |
| armes/miroir.png | 01a2b70d-af27-7151-98a9-c24dc1859cc7 | drip-pose-a, style seul |
| armes/pince-batterie.png | 01a2b70d-b74f-7ad3-b83f-d2a8e09722c7 | drip-pose-a, style seul |

Collection de tenues « Fanfare » : veste à brandebourgs, épaulettes à franges, shako à plumet. Le visage, les cheveux, la pose et l'arme restent ceux du champion.

## Remplaçants (2026-12-27)

Validés par Léïa : Bumper, Glare. Écartés, pas assez originaux : Coil, Splice, fanfare, phalène, pince-batterie.

Images de remplacement, 125 crédits chacune, pas encore validées :

| Image | Génération |
|---|---|
| Lido, premier essai (aileron raté, à refaire) | `01a2b713-122e-71eb-8409-df72c580c27f` |
| Mizzle pose A | `01a2b713-1b34-7233-a627-96ef34aa5dff` |
| Nuage de Mizzle | `01a2b713-2424-7b54-8127-59597fbbbd1c` |
| Autruche | `01a2b713-2d7f-7ee8-84cc-82cb05aadfaf` |
| Roz cactus | `01a2b713-3701-7c3e-b00b-9cbb2ed27481` |
| Magpie homard | `01a2b713-45b2-7da4-b193-1ff131178d2e` |
| Carom lune | `01a2b713-49fc-7cae-b06d-2cff2e594f76` |
| Drip tournesol | `01a2b713-525d-7588-bfe8-0c69a66a15e1` |
| Lido pose A (retenu) | `01a2b716-82e9-71c9-8593-b1e8dbe324ae` |
| Aileron de Lido | `01a2b716-8885-701f-a7a3-7e07504d34d7` |

## Champions 5 à 8, modèles 3D (Tripo haute qualité, 1 200 crédits chacun, 2026-12-27)

- Bumper `01a2b7dc-aa64-77fa-a1be-688a364cdd09`, depuis `bumper/bumper-pose-a.png`
- Glare `01a2b7db-70a3-78b2-9f58-a6a507b42835`, depuis `glare/glare-pose-a.png`
- Lido `01a2b7db-73f1-70e4-a842-22959d207d15`, depuis `lido/lido-pose-a.png`
- Mizzle `01a2b7db-76b6-780e-91ad-a5c861b4d39e`, depuis `mizzle/mizzle-pose-a.png`

Miroir, aileron et nuage sont modelés à la main dans Blender.
