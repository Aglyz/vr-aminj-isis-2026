# Modèles de la grenouille (générés par script)

`generer_grenouille.py` fabrique les modèles low poly de la grenouille de dissection et les exporte en FBX
dans `Assets/_Projet/Models/Grenouille/` : corps fermé, cavité ouverte, 4 pattes, 2 rabats de peau et
6 organes (Coeur, Poumon_G, Poumon_D, Foie, Estomac, Intestin). Environ 6 000 triangles en tout, adapté au Quest.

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
