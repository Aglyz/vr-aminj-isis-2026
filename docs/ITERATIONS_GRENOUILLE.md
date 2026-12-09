# Itérations : modèle de la grenouille, organes, liaisons et découpe

Branche séparée `claude/project-thread-u1neh0`, pas encore intégrée au jeu (décision de L).
Même méthode que `ITERATIONS.md` : un petit changement par itération, gardé seulement si tous les tests
Unity passent (copie séparée du projet sur le PC de L, Unity 6000.3.5f1 en batchmode).
Point avec L toutes les 10 itérations pour décider de continuer.

Les modèles sont générés par `Outils/Blender/generer_grenouille.py` (bpy 5.3) ; les tests de cette boucle
sont `GrenouilleOrganesTests` (EditMode) et `GrenouilleOrganesPlayTests` (PlayMode), un par itération (OrgNN).

| # | Changement | Tests | Commit |
|---|---|---|---|
| 1 | Liaisons visibles : crosses aortiques du cœur, bronches, œsophage, cholédoque du foie, rectum vers le cloaque. Elles partent du point d'attache ; couper l'organe tranche la liaison et laisse un moignon côté corps. Cachées sous la peau comme les organes. | EditMode 22/24 (+1 ignoré, 1 échec connu hors boucle, corrigé ensuite), PlayMode 76/76 | ebb2bb5 + scène 397b22a |
| 2 | Foie : lobes en feuille (bords fins, effilés vers l'arrière) et vésicule biliaire verte entre les lobes | EditMode 27/28 +1 ignoré, PlayMode 77/77 | 65263da + scène 28042ca |
| 3 | Fond de la cavité : corps gras jaune-orangé en doigts et deux reins rouge sombre le long de la colonne, découverts quand on retire l'intestin | idem | 094f0cb + scène 28042ca |
| 4 | Point d'attache : bague rouge « coupe ici » autour de la liaison au lieu d'une boule (même zone de coupe de 5,4 mm) | idem | 08dddff + scène 28042ca |
| 5 | Section d'un organe : son de découpe à l'endroit coupé (comme l'incision) et courte vibration des manettes | idem | 6352b48 + scène 28042ca |
| 6 | Cœur : ventricule en cône avec sillon, oreillettes plissées rouge sombre, bulbe artériel rose clair (les 3 cavités se distinguent) | idem | 4fae6e1 + scène 28042ca |
| 7 | Intestin : mésentère (membrane pâle sous les anses de l'iléon) parcouru de petits vaisseaux | EditMode 30/31 +1 ignoré, PlayMode 77/77 | 32fa250, ee6d08a + scène fc473cd |
| 8 | Poumons : surface spongieuse en petites alvéoles (596 triangles par poumon) | idem | db10bcc + scène fc473cd |
| 9 | Estomac : paroi à plis longitudinaux et pylore (anneau) qui le ferme contre le duodénum | idem | dd288e9 + scène fc473cd |
| 10 | Section : l'organe fait un petit sursaut (grossit de 10 % puis revient) pour montrer qu'il est libre | EditMode 30/31 +1 ignoré, PlayMode 78/78 | 2080104 + scène fce9fb5 |

Le test ignoré est Iter10 (module Android absent), comme dans `ITERATIONS.md`. Triangles : 9 422 → 14 728 (Quest : OK).

## Itérations 11 à 20

| # | Changement | Tests | Commit |
|---|---|---|---|
| 11 | Rate rouge sombre dans le mésentère, sous l'intestin | EditMode 33/34 +1 ignoré, PlayMode 79/79 | adc9fe4 + scène 2c0a8e4 |
| 12 | Pancréas : bande pâle et aplatie le long du duodénum, juste après le pylore (part avec l'estomac) | idem | a9f8988 + scène 2c0a8e4 |
| 13 | Moignon : tranche rouge sombre au bout coupé de la liaison | idem | 831d52b + scène 2c0a8e4 |
| 14 | L'organe coupé garde un bout de sa liaison (modèle « _Detache » montré à la section, collider inchangé) | EditMode 34/35 +1 ignoré, PlayMode 81/81 | 71a5196 + scène 924e476 |
| 15 | La bague « coupe ici » bat doucement quand on a le droit de couper (étape d'identification atteinte, organe attaché) | idem | 3238eb4 + scène 924e476 |
| 16 | Bronches : anneaux de cartilage réguliers (gardés sur le moignon) | EditMode 36/37 +1 ignoré, PlayMode 81/81 | 05ed4e9 + scène 9567bb6 |
| 17 | Larynx et pharynx à l'avant de la cavité, là où aboutissent les bronches et l'œsophage | idem | c4e79da + scène 9567bb6 |
| 18 | Cloaque au bout du rectum et vessie à deux lobes juste devant | EditMode 38/39 +1 ignoré, PlayMode 81/81 | 02e4246 + scène 9cd4c66 |
| 19 | Test de budget : grenouille ouverte sous 20 000 triangles, chaque pièce sous 3 000 (la cavité en fait 2 844), et chaque FBX du dossier utilisé | idem | 7b26b4b, 6b5e463 + scène 9cd4c66 |
| 20 | Documentation : README des modèles à jour (liaisons, moignons, bagues, organes détachés, fond de la cavité) et rendus de contrôle | idem | fba9210 + scène 9cd4c66 |

## Itérations 21 à 30 : corps de la grenouille et cavité creuse

| # | Changement | Tests | Commit |
|---|---|---|---|
| 21 | Cavité vraiment creuse : fond descendu sous le milieu du corps (paroi dorsale de 7 mm), parois plus raides ; organes et liaisons enfoncés de 1,9 cm dedans | EditMode 39/40 +1 ignoré, PlayMode 81/81 | cc6ad8e + scène 062c627 |
| 22 | Bord de la cavité : la paroi coupée (muscle rouge sombre) fait le tour, entre la peau et le fond | 1er essai : 6 échecs (ordre des sous-maillages à l'import), corrigé par 922cb38 ; puis EditMode 42/43 +1 ignoré, PlayMode 81/81 | b095ca6 + scène bd6e367 |
| 23 | Colonne vertébrale au fond de la cavité : 9 vertèbres et l'urostyle entre les reins (seuil par pièce du test de budget passé à 4 000, cavité 3 420 ; total toujours sous 20 000) | idem | 9b8788a + scène bd6e367 |
| 24 | Loges : le fond de la cavité est creusé sous les poumons, le foie et l'estomac (pas sous la colonne ni les reins) | idem | 045d852 + scène bd6e367 |
| 25 | Yeux : iris doré et pupille noire horizontale tournée vers l'extérieur ; bouche sombre bien marquée | EditMode 44/45 +1 ignoré, PlayMode 81/81 | ed5e65e + scène f10e4ea |
| 26 | Pattes : cuisses plus musclées, genou et talon marqués, dessous pâle comme le ventre (tourné vers le haut) | idem | d030d32 + scène f10e4ea |
| 27 | Cloaque : petit orifice sombre au bout du corps, entre les cuisses (corps fermé et ouvert) | EditMode 46/47 +1 ignoré, PlayMode 81/81 | 7cb8143 + scène 7ecfb27 |
| 28 | Pieds arrière : palmures au bord festonné en arc entre les orteils, jusqu'au bout des doigts | idem | ef26609 + scène 7ecfb27 |
| 29 | Peau du ventre et gorge (un peu plus jaune) pâles aussi sur le modèle ouvert, comme sur le corps fermé | EditMode 48/49 +1 ignoré, PlayMode 81/81 | 7316f64 + scène 6effa30 |
| 30 | Rabats de peau : dessus pâle comme le ventre (rabat fermé), face interne musculaire (rabat ouvert) ; README à jour | idem | 2848c44 + scène 6effa30 |

## Itérations 31 à 40 : corps de la grenouille

| # | Changement | Tests | Commit |
|---|---|---|---|
| 31 | Taches sombres (nouveau matériau Taches_Grenouille) sur les flancs et les pattes, collées à la courbure de la peau | EditMode 49/50 +1 ignoré, PlayMode 81/81 | dc70e84 + scène e1d94a0 |
| 32 | Plis dorso-latéraux : deux bourrelets pâles du tympan jusqu'aux hanches (limite par pièce du test de budget passée à 5 000 : la cavité en fait 4 152 ; total ouvert toujours sous 20 000) | EditMode 52/53 +1 ignoré, PlayMode 81/81 | f303030 + scène 57a9e00 |
| 33 | Deux narines sombres en haut du museau | idem | 45a1d67 + scène 57a9e00 |
| 34 | Tympan sombre cerclé d'un bourrelet de peau, bien visible derrière l'œil | idem | 42638a8 + scène 57a9e00 |
| 35 | Dégradé : bande vert pâle (nouveau matériau Flanc_Grenouille) entre le dos vert et le ventre crème | EditMode 55/56 +1 ignoré, PlayMode 81/81 | dc63c19 + scène 7c1b72d |
| 36 | Silhouette : léger creux de la taille devant les hanches (corps, cavité et rabats) | idem | 58e2685 + scène 7c1b72d |
| 37 | Taches des pattes en pièces courbes collées au tube du membre (plus de boutons) : aucun sommet à plus de 2 mm de la peau | idem | 9317aa4 + scène 7c1b72d |
| 38 | Liseré pâle de la lèvre supérieure, juste au-dessus de la bouche | EditMode 57/58 +1 ignoré, PlayMode 81/81 | 09dfc2e + scène 6d51b1a |
| 39 | Tubercules pâles sous les jointures des doigts et des orteils | idem | b3f522e + scène 6d51b1a |
| 40 | Documentation : README à jour, rendus de contrôle, journal | idem | 394a0fd + scène 6d51b1a |

Triangles : cavité 4 416, corps fermé 2 476, grenouille ouverte 18 222 (budget Quest 20 000).

## Itérations 41 à 50 : liaison entre les pattes et le corps

| # | Changement | Tests | Commit |
|---|---|---|---|
| 41 | Racine des pattes enfoncée sous la peau (plus de jour à la hanche), évasée là où elle entre dans le corps et arrondie en dôme au lieu d'un disque plat | 1er essai : Org37 à 2,05 mm (limite 2 mm), corrigé par df2bae6 (taches qui suivent le rayon du membre) ; puis EditMode 58/59 +1 ignoré, PlayMode 81/81 | 4c44087, df2bae6 + scène 7eb1016 |
| 42 | Hanches marquées là où les cuisses s'attachent ; le creux de la taille passe devant elles | EditMode 60/61 +1 ignoré, PlayMode 81/81 | 027776e + scène ec3ab96 |
| 43 | Congé de peau : une collerette part du corps à plat et se relève pour épouser chaque patte | idem | a86d895 + scène ec3ab96 |
| 44 | Congé aux couleurs du corps côté corps, tangentes modérées ; rendus en gros plan de la hanche et de l'épaule | EditMode 62/63 +1 ignoré, PlayMode 81/81 | 6de6919 + scène 0df291d |
| 45 | Épaules reculées derrière le tympan : les bras ne passent plus devant les yeux | idem | 492d3bf + scène 0df291d |
| 46 | Congé arrêté sur un seul anneau du membre : plus d'éclats de facettes ni de manchon vert à l'épaule | EditMode 64/65 +1 ignoré, PlayMode 81/81 | 062a786 + scène 52e03d0 |
| 47 | Le congé ne s'étale plus au-dessus du trou de la cavité (modèle ouvert) | idem | 3cb3a3c + scène 52e03d0 |
| 48 | Pattes allégées (taches des cuisses, anneaux du membre) : grenouille ouverte à 18 574 triangles | EditMode 66/67 +1 ignoré, PlayMode 81/81 | e12338c + scène cfcb4b3 |
| 49 | Congé soudé à l'anneau du membre (mêmes sommets, donc plus de couture d'ombrage) | idem | 616432a + scène cfcb4b3 |
| 50 | Documentation : README, journal, rendus `6_hanche.png` et `7_epaule.png` | idem | 8637a99 + scène cfcb4b3 |

## Itérations 51 à 60 : ouverture du corps (les deux rabats de peau)

| # | Changement | Tests | Commit |
|---|---|---|---|
| 51 | Rabat ouvert couché sur la planche (charnière relevée de 6 mm, ouverture à 168°) au lieu de la traverser | EditMode vert, PlayMode 81/81 | 6a8b0cd + scène a0df372 |
| 52 | Contour des rabats calé sur l'ouverture de la cavité (bouts arrondis), qui la recouvrent entièrement une fois fermés ; rendu `8_rabats_fermes.png` | EditMode 71/72 +1 ignoré, PlayMode 81/81 | 5b86edb + scène 840513d |
| 53 | Vaisseaux sur la face interne de la peau (matériau `Vaisseaux_Peau`) | 1er essai : Org53 mal posé (centres de boîtes), corrigé dans 5fe83e2 ; puis idem | 2e78e76 + scène 840513d |
| 54 | La peau s'amincit vers le bord de l'incision (1,2 mm au bord coupé) | idem | c4554d7 + scène 840513d |
| 55 | Tranche des rabats couleur peau : plus de liseré rouge autour des rabats fermés | idem | 5fe83e2 + scène 840513d |
| 56 | Les bords de l'incision s'écartent en une fente de 2,4 mm entre les rabats fermés | EditMode 75/76 +1 ignoré, PlayMode 81/81 | b4aa575 + scène b101a45 |
| 57 | Genou relevé et jambe écartée : les rabats ouverts ne rentrent plus dans les cuisses (de 9,8 mm à moins de 0,1 mm) | EditMode 75/76 +1 ignoré, PlayMode 81/81 | b93a6d0 + scène b101a45 |
| 58 | Bout arrière des rabats élargi (12,7 → 22 mm) : la tranche rouge de la cavité ne dépasse plus sur les côtés | EditMode 75/76 +1 ignoré, PlayMode 81/81 | 27ae709 + scène b101a45 |
| 59 | Garde-fou : les deux rabats ouverts sont symétriques et restent sous 1 000 triangles chacun (test seul) | EditMode 75/76 +1 ignoré, PlayMode 81/81 | 47e5d91 + scène b101a45 |
| 60 | Documentation : README, journal, rendus | EditMode 75/76 +1 ignoré, PlayMode 81/81 | 035f450 + scène b101a45 |

Limite connue : juste derrière le bout des rabats fermés, une fine bande rouge de la cavité reste visible de la
caméra arrière. Allonger les rabats vers l'arrière les refait rentrer dans les cuisses une fois ouverts.

## Itérations 61 à 70 : combler le vide entre le flanc et les rabats ouverts

Demande : sur le rendu `iter60_2_ouverte`, deux zones dessinées en vert, de chaque côté, entre le bord de la
cavité et la charnière des rabats rabattus (de sous les bras jusqu'aux cuisses) : on y voyait la planche.

| # | Changement | Tests | Commit |
|---|---|---|---|
| 61 | Pli de peau (`Pli_G` / `Pli_D`) : ruban épais comme le rabat, du flanc jusqu'au bord du rabat couché ; caché rabat fermé, sans collider | EditMode 76/77 +1 ignoré, PlayMode 81/81 | 1eafb59 + scène c2afe7c |
| 62 | Lèvre du pli posée sur le ventre : plus de bande de peau verte entre la cavité et le pli | EditMode 78/79 +1 ignoré, PlayMode 81/81 | cf88908 + scène 1fb7951 |
| 63 | Près des cuisses, le pli part du vrai bord de la cavité et reste au-dessus de la peau du flanc (plus de liseré pâle) | idem | f3862e8 + scène 1fb7951 |
| 64 | Veine musculo-cutanée continue du rabat à la paroi par le pli ; pli sans creux, allégé (19 550 triangles sur 20 000) | EditMode 79/80 +1 ignoré, PlayMode 81/81 | 1956b78 + scène 7d297e7 |
| 65 | À l'aisselle aussi, le pli part du bord de la cavité (plus de fente sombre sous le bras) | EditMode 81/82 +1 ignoré, PlayMode 81/81 | dcb19c6 + scène 5f6180d |
| 66 | Rendu rasant du flanc `9_pli_rasant.png` ; garde-fou : le pli ne passe au-dessus d'aucun organe | idem | a8a2937 + scène 5f6180d |
| 67 | Lèvre fine (0,9 mm) qui s'épaissit vers le rabat : plus de marche sur le ventre | EditMode 82/83 +1 ignoré, PlayMode 82/82 | e949e01 + scène fe36464 |
| 68 | Le pli apparaît quand le rabat est presque couché (`FlapOpener.activateNearEnd`), plus d'un coup à la fin | idem | b482898 + scène fe36464 |
| 69 | Garde-fou : le pli reste couché entre la planche et le ventre | EditMode 83/84 +1 ignoré, PlayMode 82/82 | c49b8c1 + scène fe36464 |
| 70 | Documentation : README, journal, rendus | idem | 0c2902c + scène fe36464 |

Limite connue : le pli est figé. Pendant l'ouverture (0,6 s), le vide reste visible jusqu'à ce que le rabat soit
presque couché ; le pli ne se déforme pas avec le rabat.
