# Itérations sur les épingles de fixation

Même méthode que `docs/ITERATIONS.md` (boucle « Ralph ») : un petit changement par itération, avec au moins
un test, gardé seulement si tous les tests EditMode et PlayMode passent dans Unity sur le PC de l'équipe
(copie séparée `vr-epingles`, Unity 6000.3.5f1 en batchmode).

Objectif : des épingles plus réalistes à voir et à utiliser, qui apprennent le bon geste de TP
(épingle à tête, pointe vers la planche, inclinée à 45° vers l'extérieur, laissée en place jusqu'au rangement).

| # | Changement | Graphique / gameplay | Tests |
|---|---|---|---|
| 1 | Vraie épingle à tête : tige en acier de 2 mm, pointe effilée, tête ronde rouge ; zone de prise en capsule de 12 mm pour l'attraper à la manette | Graphique | `Ep01` |
| 2 | Boîte d'épingles bleue sur le plateau ; épingles couchées tête vers le joueur (elles ne roulent plus) ; la boîte suit le mode gaucher | Graphique | `Ep02` |
| 3 | Emplacements inclinés à 45° vers l'extérieur ; la pointe traverse la patte ou la peau et s'enfonce de 6 mm dans le liège | Graphique + pédagogie | `Ep03` |
| 4 | Épingle fantôme transparente qui montre où et à quel angle planter (pendant l'étape, emplacement vide, jamais en examen) | Gameplay | `Ep04` (x2 + scène) |
| 5 | Geste de plantage : l'épingle arrive posée sur la peau puis s'enfonce le long de son axe (0,15 s) | Graphique | `Ep05` |
| 6 | Son « tic-toc » généré (pointe métallique puis liège), placé sur la patte | Retour sonore | `Ep06` |
| 7 | Vibration courte et sèche des manettes au plantage | Retour haptique | `Ep07` |
| 8 | L'emplacement n'accepte l'épingle que pointe vers la planche ; tenue à l'envers, conseil affiché (sans pénalité, pas en examen) | Gameplay + pédagogie | `Ep08` (x2 + scène) |
| 9 | Retirer une épingle pendant la dissection affiche un rappel (sans pénalité) ; libre pendant son étape et au rangement | Gameplay + pédagogie | `Ep09` |
| 10 | Consignes et aides qui expliquent le geste (pointe vers la planche, 45° vers l'extérieur, épingle transparente) ; anecdote « Le savais-tu ? » sur l'épinglage | Pédagogie | `Ep10` |

Fichiers : `Editor/DissectionSceneBuilder.Epingles.cs` (modèle, boîte, angle, fantôme),
`Scripts/Interactions/PinSocket.cs` (fantôme, plantage, son, vibration, rappel),
`Scripts/Interactions/SocketEpingle.cs` (pointe vers la planche), `Scripts/Core/ProceduralAudio.cs` (son),
tests `Tests/EditMode/EpinglesSceneTests.cs` et `Tests/PlayMode/EpinglesTests.cs`.

## Résultats des tests sur le PC

| Itérations | EditMode | PlayMode | Scène régénérée |
|---|---|---|---|
| Départ (165c6bb) | 22 réussis + 1 ignoré | 75/75 | |
| 1 à 3 (6ef131a) | 25 réussis + 1 ignoré | 75/75 | 5a92a1b |
| 4 à 8 (b287d32) | 26 réussis + 1 ignoré | 82/82 | 7e84ab6 |
| 9 et 10 (0eec19a) | 27 réussis + 1 ignoré | 83/83 | 57ce7ef |

Le test ignoré est `Iter10_OpenXRAndroid` (module Android absent du PC), comme dans `docs/ITERATIONS.md`.

## Pistes pour la suite (non faites)

- Vérifier au casque l'angle et la profondeur sur les vrais modèles de pattes (branche des modèles de grenouille).
- Laisser chaque main tenir l'épingle par la tête (point de prise fixe) au lieu de la prise libre actuelle.
- Ranger les épingles dans la boîte à l'étape « Rangement ».
