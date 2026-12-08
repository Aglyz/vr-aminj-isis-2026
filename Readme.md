# Projet VR – AMINJ ISIS 2026

Prototype de **serious game en réalité virtuelle** réalisé en équipe sur deux jours (8 et 9 décembre 2026),
à présenter comme une jeune startup devant de « probables investisseurs ».

- **Moteur :** Unity 6 LTS (template **VR** de Unity Hub)
- **VR :** XR Interaction Toolkit 3.x + OpenXR (casque Meta Quest ou autre casque OpenXR)
- **Soutenance (9/12, 15h30) :** 20 min par groupe, PowerPoint + démo/vidéo
- **À rendre par mail :** Game Design Document, scénario, assets (photos) → voir [`docs/GDD.md`](docs/GDD.md)

---

## 1. Installer et ouvrir le projet (une seule personne de l'équipe)

Ce dépôt contient déjà les scripts, l'arborescence et la config Git. Le projet Unity lui-même
(`ProjectSettings/`, `Packages/`, scène XR de base) est généré par Unity Hub :

1. **Unity Hub → Installs** : installer **Unity 6 LTS** (la plus récente proposée, ex. 6000.3.x)
   avec le module **Android Build Support** (+ OpenJDK et Android SDK & NDK) si vous visez un Quest en autonome.
2. **Unity Hub → New project → template « VR »** (télécharger le template si besoin).
   - Nom : `vr-aminj-isis-2026-tmp`, dans un dossier temporaire.
   - Le template installe **XR Interaction Toolkit**, **OpenXR**, l'URP, et une scène avec XR Origin,
     téléportation, déplacement au joystick et objets à attraper.
3. Fermer Unity, puis dans un terminal :
   ```bash
   git lfs install
   git clone https://github.com/Aglyz/vr-aminj-isis-2026.git
   ```
4. **Copier le contenu** du projet temporaire (`Assets/`, `Packages/`, `ProjectSettings/`) dans le dossier cloné.
   Ne pas copier `Library/`, `Temp/`, `Logs/`, `UserSettings/` (ignorés par Git de toute façon).
5. Unity Hub → **Add project from disk** → choisir le dossier cloné → l'ouvrir.
6. Vérifier que tout compile (console vide), puis :
   ```bash
   git add .
   git commit -m "Projet Unity VR initial (template VR)"
   git push
   ```

Les autres membres font ensuite simplement `git clone` + **Add project from disk** (même version d'Unity !).

## 2. Réglages XR à vérifier

**Edit → Project Settings → XR Plug-in Management**
- Onglet **Windows** (test sur PC avec Quest Link / Air Link, SteamVR...) : cocher **OpenXR**.
- Onglet **Android** (Quest en autonome) : cocher **OpenXR** + groupe de features **Meta Quest**.
- **OpenXR → Enabled Interaction Profiles** : ajouter **Oculus Touch Controller Profile**
  (et **Meta Quest Touch Plus** pour Quest 3) ; sur PC ajouter aussi les profils de vos manettes.
- Lancer **Project Validation** (icône d'avertissement) et cliquer **Fix All**.

**Test sans casque :** XR Interaction Toolkit fournit le **XR Device Simulator**
(Package Manager → XR Interaction Toolkit → Samples → *XR Device Simulator*) : le glisser dans la scène.

**Build Quest :** File → Build Profiles → Android → *Switch Platform* → brancher le casque (mode développeur) → *Build And Run*.

## 3. Organisation du dossier `Assets/_Projet`

Tout ce que l'équipe crée va dans `Assets/_Projet` (les assets du template et de l'Asset Store restent à part).

```
Assets/_Projet/
├── Scenes/        une scène par niveau + scène Managers (voir §4)
├── Prefabs/       objets réutilisables (outils, PNJ, panneaux UI...)
├── Scripts/
│   ├── Core/          GameEvents (bus d'événements), AudioFeedback, GloveSwap
│   ├── Pedagogie/     ScenarioManager, ScenarioStep, EvaluationManager, OrganInfo, OrganIdentificationStep
│   ├── Interactions/  StepAction, ZoneTrigger, CounterStep, Pin, PinSocket, ScalpelTip,
│   │                  IncisionCheckpoint, IncisionPath, ModelSwap, FlapOpener, XRBindings
│   └── UI/            InstructionPanel
├── Editor/        DissectionSceneBuilder (menu « Dissection »)
├── Tests/         PlayMode/ et EditMode/ (Unity Test Runner)
├── Materials/  Models/  Textures/  Animations/
├── Audio/Musique/  Audio/SFX/
└── UI/
```

## 4. Scripts fournis : la boucle pédagogique

Les scripts suivent l'approche du cours (événements / pattern Observateur, prototypage rapide sans
« drag & drop » partout) et couvrent ce qu'un serious game doit montrer : **consigne → action →
évaluation → remédiation**.

| Script | Rôle |
|---|---|
| `GameEvents` | Bus d'événements statique : `ScenarioStarted`, `StepStarted`, `StepCompleted`, `MistakeMade`, `ScenarioCompleted`. |
| `ScenarioManager` | Liste des étapes à remplir **dans l'Inspector** (id, titre, consigne, aide, points, événements). Les enchaîne dans l'ordre. |
| `EvaluationManager` | Compte les points, les erreurs (pénalité) et le temps. `GetSummary()` donne le bilan. |
| `StepAction` | Sur un objet interactif : `Validate()` valide l'étape si c'est la bonne, sinon compte une erreur et affiche l'aide. |
| `ZoneTrigger` | Zone « Is Trigger » qui lance un événement quand un objet (filtré par tag) y entre. |
| `InstructionPanel` | Canvas **World Space** : consigne, progression, message de réussite/erreur, bilan final (TextMeshPro). |
| `AudioFeedback` | Sons de réussite / d'erreur / de fin. |

### Mise en place dans une scène (5 minutes)
1. Créer un GameObject vide `Managers` → ajouter **ScenarioManager**, **EvaluationManager**, **AudioSource** + **AudioFeedback**.
2. Dans **ScenarioManager → Steps**, ajouter les étapes. Exemple (atelier auto) :
   - `id: gants` – « Mets tes gants » – aide : « Les gants sont sur l'établi à ta gauche. »
   - `id: cric` – « Lève la voiture avec le cric »
   - `id: roue` – « Dévisse la roue »
3. Créer un Canvas en **World Space** (échelle ~0.001) devant le joueur, avec 4 textes TextMeshPro, et ajouter **InstructionPanel** (relier les textes + l'EvaluationManager).
4. Sur chaque objet interactif (ex. les gants avec **XR Grab Interactable**) ajouter **StepAction** avec `Step Id = gants`, puis
   *XR Grab Interactable → Interactable Events → Select Entered → +* → glisser l'objet → `StepAction.Validate`.
5. Pour « poser un objet au bon endroit » : un **XR Socket Interactor** (événement *Select Entered*) ou un **ZoneTrigger**, relié à `StepAction.Validate`.

## 5. Prototype : dissection de grenouille

Une fois le projet ouvert dans Unity (avec les Starter Assets de XR Interaction Toolkit importés) :

1. Menu **Dissection → Créer la scène prototype**.
   La scène `Assets/_Projet/Scenes/Dissection_Proto.unity` est générée avec des formes simples à remplacer
   par les vrais modèles : paillasse, grenouille agrandie ×3, gants, 4 épingles, scalpel, 6 organes,
   2 rabats de peau, panneau de consignes et les 5 étapes du scénario déjà branchées.
2. **Play** avec le casque (Quest Link) ou le **XR Device Simulator**.

| Étape (id) | Ce que fait le joueur | Script |
|---|---|---|
| `gants` | Attrape les gants bleus | `StepAction` (validation à la saisie) + `GloveSwap` |
| `epingler` | Pose les 4 épingles sur les pattes | `Pin`, `PinSocket` (XR Socket Interactor), `CounterStep` |
| `incision-peau` | Passe la pointe du scalpel sur les 6 points rouges dans l'ordre | `ScalpelTip`, `IncisionCheckpoint`, `IncisionPath`, puis `ModelSwap` |
| `rabats` | Vise les 2 rabats de peau et serre le grip : ils s'ouvrent | `FlapOpener`, `CounterStep` |
| `identifier` | Survole un organe (fiche affichée) puis le sélectionne, pour les 5 organes | `OrganInfo`, `OrganIdentificationStep` |

**Déroulé d'une partie :**
1. **Tutoriel** (non noté) dans le coin à gauche : viser le bouton vert et serrer le bouton de saisie (grip : avec XRI 3, c'est lui qui sélectionne, la gâchette sert à « activer »), puis attraper le cube bleu et le poser dans le cercle vert.
2. **Dissection** en 5 étapes, sur 50 points (−2 par erreur, chrono lancé après le tutoriel).
3. **Bilan** sur le panneau : étoiles, mention (Excellent ≥ 90 %, Réussi ≥ 75 %, À revoir ≥ 50 %), score, erreurs, temps, puis bouton **Recommencer**.

**Guidage et retours :** l'objet à utiliser pulse en jaune pendant son étape, le prochain point d'incision grossit, les manettes
vibrent (doucement si c'est réussi, fort si c'est une erreur). Il y a un son à chaque coupe (3 variantes), à l'ouverture
des rabats, à chaque réussite, à chaque erreur et à la fin, plus une musique d'ambiance en boucle. Tous ces sons sont **générés par le code**
(`ProceduralAudio`) : pas de fichier, pas de licence. Pour mettre un vrai son, glisse un AudioClip dans le champ
correspondant (`AudioFeedback`, `IncisionPath`, `FlapOpener`, `MusicPlayer`).

Pour remplacer une forme par un vrai modèle : glisser le modèle comme enfant de l'objet, désactiver le
`MeshRenderer` de la forme, et garder ses composants (collider, scripts XR).

Toutes les liaisons avec le XR Interaction Toolkit 3.x passent par `Scripts/Interactions/XRBindings.cs`.

## 6. Tests automatiques

**Window → General → Test Runner** :
- **PlayMode** (23 tests) : déroulé du scénario, score et erreurs, compteur d'épingles, incision dans l'ordre / point sauté /
  mauvais moment, incision par la vraie physique (trigger), rabats, organes, gants, tutoriel non noté, mentions,
  mise en évidence, vibrations, bouton Recommencer, sons générés (durée, saturation, boucle sans clic).
- **EditMode** (1 test) : la scène générée contient toutes les pièces et le bon scénario.

Ces tests vérifient la logique. Le ressenti VR (prise en main, hauteur de la table, lisibilité, FPS) se teste
au casque, avec la checklist ci-dessous.

**Checklist de test au casque (à chaque étape ajoutée) :**
- [ ] La console Unity est vide (aucune erreur rouge) à l'ouverture et pendant le Play.
- [ ] Les 23 + 1 tests du Test Runner sont verts.
- [ ] Gants, épingles et scalpel s'attrapent sans traverser la table.
- [ ] Les épingles s'aimantent sur les pattes, l'étape passe à 4/4.
- [ ] L'incision avance point par point ; sauter un point affiche l'aide.
- [ ] La grenouille s'ouvre, les rabats pivotent, les organes s'illuminent au survol.
- [ ] Le panneau est lisible sans plisser les yeux, à environ 1 m.
- [ ] Au moins 72 FPS sur Quest (OVR Metrics Tool ou Profiler), 90 sur PC.

## 7. Travailler à plusieurs sans casser le projet

- **Une scène = une personne à la fois.** Les conflits Git sur les `.unity` sont quasi impossibles à fusionner.
  Travaillez dans des **prefabs** ou dans votre propre scène de test (`Scenes/Test_Prenom.unity`), puis intégrez.
- Toujours `git pull` avant d'ouvrir Unity, commit souvent, messages clairs.
- **Git LFS** est configuré (`.gitattributes`) pour les modèles, textures, sons et vidéos : lancer `git lfs install` une fois par machine.
- Ne jamais versionner `Library/` (déjà dans `.gitignore`).
- Toujours commit les fichiers `.meta` avec leurs assets.

## 8. Rappels VR du cours

- ≥ 90 FPS, low poly, pas d'effets stroboscopiques, pas de vide, pas de déplacement brusque (cinétose).
- Déplacement : room scale, téléportation, joystick (proposer la téléportation par défaut).
- Immersion : petits détails (fumée, sons d'ambiance, PNJ).
- Optimisation : matériaux partagés + **GPU Instancing**, objets statiques en **Static**, lumières **Baked**, retirer les `Debug.Log` avant le build.

## Ressources
- [XR Interaction Toolkit 3.2 – manuel](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.2/manual/index.html)
- [XRI Examples](https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples) · [Valem Tutorials](https://www.youtube.com/@ValemTutorials/videos) · [Unity Learn VR](https://learn.unity.com/pathway/vr-development)
- Assets : [Mixamo](https://www.mixamo.com) (persos + anims), Unity Asset Store, [Freesound](https://freesound.org) (SFX), Bfxr (SFX 8 bits)
