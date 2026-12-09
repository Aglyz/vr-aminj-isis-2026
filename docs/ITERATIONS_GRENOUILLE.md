# Itérations : modèle de la grenouille, organes, liaisons et découpe

Branche séparée `claude/project-thread-u1neh0`, pas encore intégrée au jeu (décision de L).
Même méthode que `ITERATIONS.md` : un petit changement par itération, gardé seulement si tous les tests
Unity passent (copie séparée du projet sur le PC de L, Unity 6000.3.5f1 en batchmode).
Point avec L toutes les 10 itérations pour décider de continuer.

Les modèles sont générés par `Outils/Blender/generer_grenouille.py` (bpy 5.3) ; les tests de cette boucle
sont `GrenouilleOrganesTests` (EditMode) et `GrenouilleOrganesPlayTests` (PlayMode), un par itération (OrgNN).

| # | Changement | Tests | Commit |
|---|---|---|---|
| 1 | Liaisons visibles : crosses aortiques du cœur, bronches, œsophage, cholédoque du foie, rectum vers le cloaque. Elles partent du point d'attache ; couper l'organe tranche la liaison et laisse un moignon côté corps. Cachées sous la peau comme les organes. | en cours | |
| 2 | Foie : lobes en feuille (bords fins, effilés vers l'arrière) et vésicule biliaire verte entre les lobes | en cours | |
| 3 | Fond de la cavité : corps gras jaune-orangé en doigts et deux reins rouge sombre le long de la colonne, découverts quand on retire l'intestin | en cours | |
| 4 | Point d'attache : bague rouge « coupe ici » autour de la liaison au lieu d'une boule (même zone de coupe de 5,4 mm) | en cours | |
| 5 | Section d'un organe : son de découpe à l'endroit coupé (comme l'incision) et courte vibration des manettes | en cours | |
| 6 | Cœur : ventricule en cône avec sillon, oreillettes plissées rouge sombre, bulbe artériel rose clair (les 3 cavités se distinguent) | en cours | |
| 7 | Intestin : mésentère (membrane pâle sous les anses de l'iléon) parcouru de petits vaisseaux | en cours | |
| 8 | Poumons : surface spongieuse en petites alvéoles (596 triangles par poumon) | en cours | |
| 9 | Estomac : paroi à plis longitudinaux et pylore (anneau) qui le ferme contre le duodénum | en cours | |
| 10 | Section : l'organe fait un petit sursaut (grossit de 10 % puis revient) pour montrer qu'il est libre | en cours | |
