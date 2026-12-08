using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Projet.EditorTools
{
    /// <summary>
    /// Remplace les primitives de la grenouille (générée par DissectionSceneBuilder) par les modèles
    /// low poly de Assets/_Projet/Models/Grenouille, produits par Outils/Blender/generer_grenouille.py.
    ///
    /// Chaque objet garde son nom, sa position, ses scripts (OrganInfo, FlapOpener, XR...) et son matériau :
    /// seuls le maillage, l'échelle (remise à 1, les cotes sont dans le modèle) et le collider changent.
    /// Le collider d'origine (sphère ou boîte) devient un MeshCollider convexe qui épouse le modèle.
    ///
    /// Menu « Dissection > Appliquer les modèles de grenouille », ou GrenouilleModeles.Appliquer(grenouille)
    /// à la fin de la génération de la scène.
    /// </summary>
    public static class GrenouilleModeles
    {
        public const string DossierModeles = "Assets/_Projet/Models/Grenouille";
        private const string DossierMateriaux = "Assets/_Projet/Materials/Grenouille";

        /// <summary>Chemin de l'objet sous « Grenouille » -> nom du fichier FBX.</summary>
        public static readonly (string chemin, string modele)[] Pieces =
        {
            ("Modele_Ferme/Corps", "Corps"),
            ("Modele_Ouvert/Cavite", "Cavite"),
            ("Modele_Ouvert/Rabat_Gauche/Peau", "Rabat_Gauche"),
            ("Modele_Ouvert/Rabat_Droit/Peau", "Rabat_Droit"),
            ("Patte_ArriereG", "Patte_ArriereG"),
            ("Patte_ArriereD", "Patte_ArriereD"),
            ("Patte_AvantG", "Patte_AvantG"),
            ("Patte_AvantD", "Patte_AvantD"),
            ("Modele_Ouvert/Coeur", "Coeur"),
            ("Modele_Ouvert/Poumon_G", "Poumon_G"),
            ("Modele_Ouvert/Poumon_D", "Poumon_D"),
            ("Modele_Ouvert/Foie", "Foie"),
            ("Modele_Ouvert/Estomac", "Estomac"),
            ("Modele_Ouvert/Intestin", "Intestin"),
        };

        [MenuItem("Dissection/Appliquer les modèles de grenouille")]
        public static void AppliquerDepuisMenu()
        {
            GameObject grenouille = GameObject.Find("Grenouille");
            if (grenouille == null)
            {
                EditorUtility.DisplayDialog("Modèles de grenouille", "Aucun objet « Grenouille » dans la scène ouverte. Génère d'abord la scène prototype.", "OK");
                return;
            }
            int n = Appliquer(grenouille);
            EditorSceneManager.MarkSceneDirty(grenouille.scene);
            Debug.Log($"[Grenouille] {n}/{Pieces.Length} modèles appliqués.");
        }

        /// <summary>Applique les modèles disponibles. Retourne le nombre de pièces remplacées.</summary>
        public static int Appliquer(GameObject grenouille)
        {
            Material peau = null;
            Transform corps = grenouille.transform.Find("Modele_Ferme/Corps");
            if (corps != null && corps.TryGetComponent(out Renderer r)) peau = r.sharedMaterial;

            int appliquees = 0;
            foreach (var (chemin, modele) in Pieces)
            {
                Transform piece = grenouille.transform.Find(chemin);
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{DossierModeles}/{modele}.fbx");
                if (piece == null || mesh == null) continue;

                var filtre = piece.GetComponent<MeshFilter>();
                var rendu = piece.GetComponent<MeshRenderer>();
                if (filtre == null || rendu == null) continue;

                piece.localScale = Vector3.one;
                filtre.sharedMesh = mesh;
                rendu.sharedMaterials = Materiaux(modele, rendu.sharedMaterial, peau, mesh.subMeshCount);
                RemplacerCollider(piece.gameObject, mesh);
                appliquees++;
            }
            return appliquees;
        }

        private static Material[] Materiaux(string modele, Material actuel, Material peau, int sousMaillages)
        {
            if (sousMaillages < 2) return new[] { actuel };
            switch (modele)
            {
                case "Corps": return new[] { actuel, Mat("Ventre_Grenouille", new Color(0.7f, 0.78f, 0.48f)) };
                case "Cavite": return new[] { peau != null ? peau : actuel, actuel };
                default: return new[] { actuel, actuel };
            }
        }

        private static void RemplacerCollider(GameObject go, Mesh mesh)
        {
            var ancien = go.GetComponent<Collider>();
            if (ancien == null) return; // corps, cavité, pattes : pas de collider (voulu par le générateur)
            bool declencheur = ancien.isTrigger;
            if (!(ancien is MeshCollider)) Object.DestroyImmediate(ancien);
            var collider = go.GetComponent<MeshCollider>();
            if (collider == null) collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            collider.isTrigger = declencheur;
        }

        private static Material Mat(string nom, Color couleur)
        {
            if (!AssetDatabase.IsValidFolder(DossierMateriaux))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Projet/Materials")) AssetDatabase.CreateFolder("Assets/_Projet", "Materials");
                AssetDatabase.CreateFolder("Assets/_Projet/Materials", "Grenouille");
            }
            string chemin = $"{DossierMateriaux}/{nom}.mat";
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant != null) return existant;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var materiau = new Material(shader) { color = couleur, enableInstancing = true };
            AssetDatabase.CreateAsset(materiau, chemin);
            return materiau;
        }
    }

    /// <summary>Réglages d'import des FBX de la grenouille : pas de matériaux, pas d'animation, échelle 1.</summary>
    public class GrenouilleImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(GrenouilleModeles.DossierModeles)) return;
            var importeur = (ModelImporter)assetImporter;
            importeur.globalScale = 1f;
            importeur.useFileScale = true;
            importeur.materialImportMode = ModelImporterMaterialImportMode.None;
            importeur.importAnimation = false;
            importeur.animationType = ModelImporterAnimationType.None;
            importeur.importCameras = false;
            importeur.importLights = false;
            importeur.importBlendShapes = false;
            importeur.isReadable = true; // MeshCollider convexe
            importeur.meshCompression = ModelImporterMeshCompression.Off;
            importeur.importNormals = ModelImporterNormals.Import;
        }
    }
}
