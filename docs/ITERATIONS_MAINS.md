# Journal des itérations : mains et prise des objets

Même boucle que `docs/ITERATIONS.md` (« boucle Ralph ») : une seule petite amélioration par itération,
avec au moins un test, gardée seulement si tous les tests EditMode et PlayMode passent dans Unity sur le PC de l'équipe.
Fil conducteur : **gameplay d'abord**. Ce qui compte, c'est ce que le joueur ressent quand il attrape,
tient et utilise le scalpel, les ciseaux, la pince, les épingles, la grenouille et les organes.

Tests de ces itérations : `Tests/EditMode/MainsSceneTests.cs` (scène générée) et `Tests/PlayMode/MainsTests.cs`.

## Note de départ (commit 165c6bb)

| Critère | Note | Commentaire |
|---|---|---|
| Prise naturelle | 4 | Les instruments se calent par leur centre dans la main, dans l'axe de la manette |
| Pose de la main | 3 | La main se ferme en poing quel que soit l'objet tenu, les doigts traversent l'outil |
| Retour haptique | 4 | Vibrations seulement pour une étape réussie ou une erreur, sur les deux manettes |
| Précision du geste | 5 | Pointe du scalpel cachée dans les doigts, rotations rapides du poignet en retard |
| Stabilité des objets | 6 | Plus de traversée de la table, mais la grenouille tenue peut se retourner |
| **Total** | **22 / 50** | |

## Itérations

| # | Changement | Tests | Note avant → après | Commit |
|---|---|---|---|---|
| 1 | Point de prise sur le scalpel, les ciseaux et la pince : tenus par le manche (ou les anneaux), pointe 10 cm devant la main et inclinée de 15° vers le bas | EditMode 23/24 + 1 ignoré, PlayMode 75/75 | Prise 4 → 6, Précision 5 → 6 ; 22 → 25 | aa5a5ee + scène cffd204 |
| 2 | Pose de main par objet : scalpel en crayon (index tendu sur la lame), pince et épingles en pincée, ciseaux par les anneaux, grenouille main posée à plat, organes du bout des doigts ; la pose remplace les boutons tant que l'objet est tenu | EditMode 24/25 + 1 ignoré, PlayMode 78/78 | Pose 3 → 7 ; 25 → 29 | 7c9dd54 + scène ea5b8a9 |
| 3 | Retour haptique de la prise : petit « tac » à la prise et tic au lâcher, sur la seule manette de la main qui tient (pas sur les boutons ni la téléportation) | EditMode 24/25 + 1 ignoré, PlayMode 78/78 | Haptique 4 → 6 ; 29 → 31 | f756540 + scène ea5b8a9 |
| 4 | Retour haptique de l'outil : la main qui tient le scalpel sent chaque point de la ligne coupé, et un coup plus franc quand un organe est sectionné (scalpel ou ciseaux) ; la main qui tient la grenouille ne vibre pas | EditMode 26/27 + 1 ignoré, PlayMode 84/84 (2 tests corrigés au 1er essai) | Haptique 6 → 8, Précision 6 → 6,5 ; 31 → 33,5 | jusqu'à 4cd507f + scène 0507e7d |
| 5 | Grenouille tenue d'une main : elle reste à plat, ventre en haut, près de la planche (glisser, tourner, soulever de 12 cm au plus) ; elle ne se retourne plus quand on tourne le poignet | EditMode 26/27 + 1 ignoré, PlayMode 84/84 (2 tests corrigés au 1er essai) | Stabilité 6 → 7,5, Prise 6 → 6,5 ; 33,5 → 35,5 | jusqu'à 4cd507f + scène 0507e7d |
| 6 | Objets tenus qui collent à la main : arrivée dans la main en 0,05 s au lieu de 0,15 s, rotation maximale garantie à 50 rad/s (Unity 6 la met déjà par défaut : pas de gain de ce côté, le test le vérifie seulement), plus de saut quand un outil est enfoncé dans la table | EditMode 26/27 + 1 ignoré, PlayMode 84/84 (2 tests corrigés au 1er essai) | Stabilité 7,5 → 8,5, Précision 6,5 → 7 ; 35,5 → 37 | jusqu'à 4cd507f + scène 0507e7d |
| 7 | Lâcher en douceur : un outil reposé garde 60 % de l'élan de la main au lieu de 150 %, tournoie trois fois moins et ne roule plus hors de la table (épingles comprises) ; on peut toujours le lancer | EditMode 26/27 + 1 ignoré, PlayMode 84/84 (2 tests corrigés au 1er essai) | Stabilité 8,5 → 9, Prise 6,5 → 7 ; 37 → 38 | jusqu'à 4cd507f + scène 0507e7d |
| 8 | Organes détachés tenus là où on les attrape (prise dynamique), sans se recentrer dans la main, et qui suivent les rotations du poignet | EditMode 26/27 + 1 ignoré, PlayMode 84/84 (2 tests corrigés au 1er essai) | Précision 7 → 7,5, Prise 7 → 7,5 ; 38 → 39 | jusqu'à 4cd507f + scène 0507e7d |
| 9 | Ciseaux et pince articulés : les lames se croisent et les mors se rejoignent quand on serre la gâchette de la main qui les tient ; posés ou tenus sans serrer, ils restent ouverts | EditMode 26/27 + 1 ignoré, PlayMode 84/84 (2 tests corrigés au 1er essai) | Retour 8 → 8,5, Pose 7 → 7,5 ; 39 → 40 | jusqu'à 4cd507f + scène 0507e7d |
| 10 | Effleurement : la main vibre très légèrement quand elle arrive à portée d'un objet à saisir (moins de 15 cm), sans regarder ; rien pour le rayon de loin, et au plus une fois par quart de seconde | EditMode 26/27 + 1 ignoré, PlayMode 84/84 (2 tests corrigés au 1er essai) | Retour 8,5 → 9 ; 40 → 40,5 | jusqu'à 4cd507f + scène 0507e7d |

## Note après les 10 itérations

| Critère | Départ | Fin |
|---|---|---|
| Prise naturelle | 4 | 7,5 |
| Pose de la main | 3 | 7,5 |
| Retour haptique | 4 | 9 |
| Précision du geste | 5 | 7,5 |
| Stabilité des objets | 6 | 9 |
| **Total** | **22 / 50** | **40,5 / 50** |

Reste à vérifier au casque : l'inclinaison de 15° des instruments et les poses de main sont réglées à l'œil
(constantes `InclinaisonPrise` et `PosesDeMain` dans `DissectionSceneBuilder.cs`), à ajuster après un essai réel.

## Itérations 11 à 15 : télékinésie (demande de L)

Viser un objet au rayon et serrer le grip pour l'attirer dans la main, y compris les organes détachés.

| # | Changement | Tests | Commit |
|---|---|---|---|
| 11 | Un instrument, une épingle ou les gants visés au rayon viennent dans la main au lieu de rester au bout du rayon ; la grenouille ne vole pas | EditMode 28/29 + 1 ignoré, PlayMode 88/88 (1 correctif au 1er essai) | jusqu'à 4a60a22 + scène 978655d |
| 12 | Vol vers la main : de près l'objet arrive tout de suite, de loin il vole en 0,15 à 0,45 s selon la distance (on le voit venir), et la main qui attire vibre | EditMode 28/29 + 1 ignoré, PlayMode 88/88 (1 correctif au 1er essai) | jusqu'à 4a60a22 + scène 978655d |
| 13 | Organes : un organe détaché visé au rayon vient dans la main comme un instrument ; un organe encore attaché reste en place (le viser l'identifie seulement) | EditMode 28/29 + 1 ignoré, PlayMode 88/88 (1 correctif au 1er essai) | jusqu'à 4a60a22 + scène 978655d |
| 14 | Lueur : l'objet visé de loin s'allume d'une lueur bleu clair (seulement s'il peut être attiré), et s'éteint quand on ne le vise plus ou qu'on l'a attrapé | EditMode 28/29 + 1 ignoré, PlayMode 88/88 (1 correctif au 1er essai) | jusqu'à 4a60a22 + scène 978655d |
| 15 | Une épingle plantée (ou un organe posé dans la boîte de Petri) ne s'arrache pas au rayon par erreur : il faut aller la retirer à la main ; pas de lueur dessus | EditMode 28/29 + 1 ignoré, PlayMode 88/88 (1 correctif au 1er essai) | jusqu'à 4a60a22 + scène 978655d |
