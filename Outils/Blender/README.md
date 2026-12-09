# Modèles de la grenouille (générés par script)

`generer_grenouille.py` fabrique les modèles low poly de la grenouille de dissection et les exporte en FBX
dans `Assets/_Projet/Models/Grenouille/` : corps fermé, cavité ouverte, 4 pattes, 2 rabats de peau et
6 organes (Coeur, Poumon_G, Poumon_D, Foie, Estomac, Intestin), et pour chaque organe : sa liaison au corps
(`Liaison_*`), le moignon qui reste après la coupe (`Liaison_*_Coupee`), la bague « coupe ici » (`Repere_Coupe_*`)
et l'organe avec son bout de liaison une fois coupé (`*_Detache`). Grenouille ouverte : environ 14 000 triangles, adapté au Quest.

Les modèles sont 100 % générés par le script : aucune licence tierce.

## Régénérer

    pip install bpy                     # ou utiliser Blender 4.x / 5.x
    python Outils/Blender/generer_grenouille.py --rendus rendus/
    # ou : blender --background --python Outils/Blender/generer_grenouille.py -- --rendus rendus/

`--rendus` est facultatif : il produit 3 images de contrôle (grenouille fermée, ouverte, organes).

## Dans Unity

Menu **Dissection > Appliquer les modèles de grenouille** sur la scène générée, ou
`GrenouilleModeles.Appliquer(grenouille)` à la fin de `DissectionSceneBuilder`.
Chaque objet garde son nom, sa position, ses scripts et son matériau ; seuls le maillage, l'échelle (remise à 1)
et le collider (MeshCollider convexe) changent.

Toutes les cotes du script sont dans le repère local Unity des objets du générateur de scène
(mètres, Y en haut, +Z vers la tête, grenouille sur le dos, échelle x3).

## Anatomie

La grenouille est **sur le dos**, tête vers +Z : sa **gauche est en X positif** (à droite du joueur).
Les suffixes `_G` / `_D` des fichiers désignent le côté de l'animal ; l'outil Unity choisit le bon modèle
d'après la position en X, pas d'après le nom de l'objet.

Disposition (fiches de dissection classiques et relecture SVT du projet) : cœur à 3 cavités (2 oreillettes,
1 ventricule, bulbe artériel) entre les lobes du foie ; foie à 3 lobes (droit, gauche antérieur, gauche
postérieur) ; poumons en retrait sur les côtés ; estomac en J à gauche ; duodénum, iléon enroulé puis gros
intestin vers le cloaque. L'outil Unity place les organes à ces positions.

Ajouts des itérations grenouille (voir `docs/ITERATIONS_GRENOUILLE.md`) :

- **Liaisons** : crosses aortiques (cœur), bronches à anneaux de cartilage (poumons), œsophage (estomac),
  cholédoque (foie), rectum (intestin). Bronches et œsophage aboutissent au larynx, le rectum au cloaque.
- **Cœur** : ventricule, oreillettes et bulbe artériel en 3 couleurs. **Foie** : 3 lobes en feuille et vésicule
  biliaire. **Estomac** : plis, pylore et pancréas. **Intestin** : mésentère et ses vaisseaux. **Poumons** : alvéoles.
- **Fond de la cavité** (non détachable) : corps gras, reins, rate, larynx, vessie à deux lobes, cloaque.

Sous-maillages : chaque couleur est un sous-maillage ; `GrenouilleModeles.Materiaux` crée le matériau
correspondant dans `Assets/_Projet/Materials/Grenouille`. `--rendus` produit aussi `4_fond.png` (fond de la cavité).

Itérations 21 à 30 (corps et cavité creuse) :

- **Cavité creuse** : le fond descend sous le milieu du corps (`FOND_CAVITE`), les organes et leurs liaisons y sont
  enfoncés (`ENFONCEMENT`). Bord de la cavité en muscle coupé, loges creusées sous les poumons, le foie et l'estomac,
  colonne vertébrale et urostyle au fond.
- **Corps** : yeux à iris doré et pupille horizontale, bouche sombre, cloaque au bout du corps, ventre et gorge pâles
  sur les deux modèles, pattes musclées au dessous pâle, palmures festonnées, rabats pâles dessus et musculaires dessous.
- **Export** : les faces sont triées par matériau, sinon Unity numérote les sous-maillages autrement que le script.
- `--rendus` produit aussi `5_profil.png` (vue de profil, pour juger la profondeur de la cavité).

Itérations 31 à 40 (peau et silhouette) :

- **Peau** : taches sombres sur les flancs et les pattes, reprojetées sur la peau pour épouser sa courbure
  (pas de boutons) ; bande vert pâle entre le dos et le ventre ; plis dorso-latéraux pâles du tympan aux hanches.
- **Tête** : tympan sombre cerclé de peau, narines en haut du museau, liseré pâle de la lèvre supérieure.
- **Silhouette** : léger creux à la taille devant les hanches. **Doigts** : tubercules pâles sous les jointures.
- **Budget** : le test limite chaque pièce à 5 000 triangles (la cavité, qui porte aussi tout le fond, en fait 4 416) ;
  le budget Quest qui compte reste le total de la grenouille ouverte, sous 20 000 (18 222).

Itérations 41 à 50 (liaison des pattes au corps) :

- **Racine** : chaque membre commence sous la peau (`RACINE_PATTE_*`), s'évase en traversant la peau
  (`EVASEMENT_RACINE`) et finit en dôme. Hanches marquées dans `largeur()`, épaules derrière le tympan.
- **Congé** (`conge()`) : collerette de peau de `LARGEUR_CONGE` qui part du corps à plat et rejoint un anneau du
  membre, soudée à ses sommets ; aux couleurs du corps côté corps, jamais au-dessus du trou de la cavité.
- `--rendus` produit aussi `6_hanche.png` et `7_epaule.png` (gros plans de la jonction).

Itérations 51 à 60 (ouverture du corps, les deux rabats de peau) :

- **Charnière** : `CHARNIERE_X/Y` et `ANGLE_OUVERTURE` recopient `DissectionSceneBuilder.FlapHingeX/Y` et
  `FlapOpenAngle` ; ouvert, le rabat se couche sur la planche, face musculaire et vaisseaux vers le haut.
- **Contour** (`rabat_x_positif()`) : calé sur l'ouverture de la cavité (`Z_RABAT`), bout arrière élargi,
  fente `FENTE_INCISION` au milieu, peau amincie vers l'incision (`epaisseur_rabat`), tranche couleur peau.
- **Vaisseaux** (`vaisseaux_cutanes()`) : veine cutanée et ses branches sur la face interne.
- La jambe arrière (genou, cheville) est écartée pour ne pas croiser les rabats ouverts.
- `--rendus` produit aussi `8_rabats_fermes.png`.

Itérations 61 à 70 (pli de peau entre le flanc et les rabats ouverts) :

- **Pli** (`pli_rabat_x_positif()`, FBX `Pli_G` / `Pli_D`, repère : la charnière) : ruban qui part d'une lèvre fine
  posée sur le ventre (au bord de la cavité près des cuisses et à l'aisselle, `LEVRE_PLI` ailleurs) et rejoint
  le bord du rabat couché ; jamais sous la peau du flanc. Dessus : face interne ; dessous : peau.
- **Veine musculo-cutanée** (`RANG_VEINE_PLI`) : de la veine du rabat jusqu'à la paroi, en passant par le pli.
- Dans Unity, `DissectionSceneBuilder` crée `Pli_Rabat_Gauche/Droit`, activés par `FlapOpener.activateNearEnd`.
- `--rendus` produit aussi `9_pli_rasant.png` (vue rasante du flanc).
