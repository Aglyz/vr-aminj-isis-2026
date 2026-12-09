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
| 3 | Repères d'incision jaune → bleu, le point validé rétrécit (lisible par les daltoniens) | EditMode 16/16, PlayMode 59/59 (testé avec 4 à 8) | Accessibilité 4 → 5 ; 12,3 → 12,5 | c8acaa8 |
| 4 | Record (meilleur score et temps) gardé entre les parties ; textes du panneau qui rétrécissent au lieu de déborder | idem | Rejouabilité 3,5 → 4,5 ; 12,5 → 12,8 | b79cacb |
| 5 | Étape finale « Rangement » : jeter la lame dans le collecteur OPCT jaune | idem | Boucle 6,5 → 7, Serious game 6,5 → 7 ; 12,8 → 13,0 | df81bee |
| 6 | Fiche organe flottante au-dessus de l'organe survolé | idem | Ergonomie 7 → 7,5 ; 13,0 → 13,1 | 0363218 |
| 7 | Mode examen : sans tutoriel ni aide visuelle, record séparé, bouton en fin de partie | idem | Rejouabilité 4,5 → 6 ; 13,1 → 13,5 | 44ddcda |
| 8 | Veine abdominale sous la ligne d'incision : lame trop enfoncée = erreur | EditMode 16/16, PlayMode 59/59 | Apprentissage 6 → 6,5, Boucle 7 → 7,5 ; 13,5 → 13,8 | e300a0d + scène f7c908d |
| 9 | Bouton « Ajuster la hauteur » à gauche du panneau (jouer assis ou petit gabarit) | EditMode 17/17, PlayMode 60/60 | Accessibilité 5 → 6, Ergonomie 7,5 → 8 ; 13,8 → 14,1 | ecbeba6 + scène e52144b |
| 10 | ProjectSetup active Meta Quest Support et les profils Touch pour Android ; test qui le vérifie | EditMode 17/17 + 1 ignoré, PlayMode 60/60 | Pas de gain : le module Android n'est pas installé sur le PC, le réglage reste à appliquer ; 14,1 → 14,1 | 96e211f + correctif asmdef 33d9161 |
| 11 | Bouton « Gaucher / Droitier » : instruments et gants en miroir autour de la grenouille, place de retour comprise | EditMode 18/18 + 1 ignoré, PlayMode 61/61 | Accessibilité 6 → 7 ; 14,1 → 14,4 | 3f9dcac + scène e6d1938 |
| 12 | Aide affichée automatiquement après 20 s sans progrès (sans pénalité, jamais en examen) | EditMode 19/19 + 1 ignoré, PlayMode 62/62 | Feedback 8 → 8,5, Apprentissage 6,5 → 7 ; 14,4 → 14,6 | d2c7c88 + scène 150beeb |
| 13 | Résultats de chaque partie ajoutés à resultats.csv (date, mode, score, erreurs par étape) pour le professeur | 1er essai : 1 test faux (attendu du test), corrigé ; EditMode 20/20 + 1 ignoré, PlayMode 63/63 | Serious game 7 → 8 ; 14,6 → 14,9 | 049d217 + 49d18fe + scène 170c765 |
| 14 | Anecdote « Le savais-tu ? » en fin de partie, différente à chaque partie | EditMode 20/20 + 1 ignoré, PlayMode 64/64 | Apprentissage 7 → 7,5, Rejouabilité 6 → 6,5 ; 14,9 → 15,1 | daba71d (f953fb3) + scène 3b0f825 |
| 15 | Remédiations affichées 8 s au lieu de 4 (le temps de lire) | EditMode 20/20 + 1 ignoré, PlayMode 65/65 | Feedback 8,5 → 9 ; 15,1 → 15,3 | de53acb + scène 89d8925 |
| 16 | Médaille chrono en fin de partie (or < 3 min, argent < 5 min, si la dissection est réussie) | EditMode 20/20 + 1 ignoré, PlayMode 66/66 | Rejouabilité 6,5 → 7 ; 15,3 → 15,4 | dae307a + scène 700930f |
| 17 | Défi bonus : déposer un organe détaché dans une boîte de Petri (les organes détachables servent enfin) | EditMode 21/21 + 1 ignoré, PlayMode 67/67 | Boucle 7,5 → 8,5, Rejouabilité 7 → 7,5 ; 15,4 → 15,8 | 26f6aa3 + scène 8e646e7 |
| 18 | Bilan de fin compact : score, erreurs et temps sur une ligne, pas de ligne vide | EditMode 21/21 + 1 ignoré, PlayMode 68/68 | Ergonomie 8 → 8,25 ; 15,8 → 15,8 (gain faible) | ed29afc + scène 6185c8f |
| 19 | Test PlayMode qui joue la vraie scène de bout en bout, sans faute (tutoriel → rangement) | EditMode 21/21 + 1 ignoré, PlayMode 69/69 | Qualité technique 7,5 → 8,5 ; 15,8 → 16,1 | bb758b4 + scène 6fbb589 |
| 20 | La première consigne du tutoriel présente les boutons « Ajuster la hauteur » et « Gaucher / Droitier » | En attente : tests mis en pause pendant que l'équipe teste au casque (la scène doit être régénérée) | Accessibilité 7 → 7,25 ; 16,1 → 16,1 | 0b7ad2e |

## Note finale (après l'itération 19, tous les tests verts)

| Critère | Départ | Fin |
|---|---|---|
| Boucle de jeu | 6,5 | 8,5 |
| Apprentissage | 5 | 7,5 |
| Ergonomie et confort VR | 7 | 8,25 |
| Feedback | 7,5 | 9 |
| Rejouabilité | 3,5 | 7,5 |
| Accessibilité | 4 | 7 |
| Qualité technique | 7,5 | 8,5 |
| Adéquation serious game | 6,5 | 8 |
| **Total** | **47,5 / 80 = 11,9 / 20** | **64,25 / 80 = 16,1 / 20** |

Reste à faire hors boucle : installer le module Android Build Support puis lancer « Dissection > Configurer le projet »
pour activer Meta Quest Support (test Iter10, aujourd'hui ignoré). Inutile tant que le jeu tourne en Quest Link.
