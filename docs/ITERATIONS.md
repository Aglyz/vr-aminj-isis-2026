# Journal des itérations autonomes

Boucle d'amélioration inspirée de la « boucle Ralph » : la consigne est fixe, la mémoire est le dépôt
(ce journal + l'historique git), et c'est la vérification exécutable (tous les tests EditMode et PlayMode
dans Unity 6.3) qui décide si une itération est gardée, pas l'agent.

Cycle de chaque itération :
1. Évaluer l'état actuel (8 critères notés sur 10, comme le rapport game design ; total /80 ramené sur 20).
2. Choisir l'amélioration la plus utile et de petite taille (une seule par itération).
3. L'implémenter avec au moins un test.
4. Lancer tous les tests dans Unity (PC de l'équipe).
5. Garder si tout est vert, sinon corriger ou annuler.
6. Noter le résultat ici.

Arrêt : 20 itérations, ou 3 itérations de suite sans gain de note.
Le quiz d'identification des organes est exclu (refusé par l'équipe).

## Note de départ (commit 3925fc5)

| Critère | Note | Commentaire |
|---|---|---|
| Boucle de jeu | 6,5 | Bug des gants corrigé depuis le rapport ; organes détachables sans usage |
| Apprentissage | 5 | Pas de bilan par étape |
| Ergonomie et confort VR | 7 | Déplacement continu désactivé ; fiche organe loin de l'organe |
| Feedback | 7,5 | « Bravo ! » identique partout, message effacé après 4 s, repères rouge → vert |
| Rejouabilité | 3,5 | Partie identique, pas de record |
| Accessibilité | 4 | Repères rouge/vert, pas de mode assis ni gaucher |
| Qualité technique | 7,5 | Tests « joueur novice » sur la vraie scène |
| Adéquation serious game | 6,5 | La note mesure surtout les gestes |
| **Total** | **47,5 / 80 = 11,9 / 20** | |

## Itérations

| # | Changement | Tests | Note avant → après | Commit |
|---|---|---|---|---|
| 1 | Message de réussite propre à chaque étape (« Grenouille bien fixée ! ») au lieu de « Bravo ! » partout | EditMode 10/10, PlayMode 52/52 | Feedback 7,5 → 8 ; 11,9 → 12,0 | 5657b32 + scène 1336ed5 |
| 2 | Bilan des erreurs par étape à la fin (« À revoir : Incision (2 erreurs) ») | EditMode 10/10, PlayMode 53/53 | Apprentissage 5 → 6 ; 12,0 → 12,3 | c090356 + scène 4919f82 |
