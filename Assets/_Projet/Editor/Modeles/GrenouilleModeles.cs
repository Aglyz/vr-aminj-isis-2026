using Projet.Interactions;
using Projet.Pedagogie;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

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

        /// <summary>
        /// Chemin de l'objet sous « Grenouille » -> nom du fichier FBX. Un nom qui finit par « _ » reçoit le suffixe
        /// du côté de l'animal, déduit de la position en X et non du nom de l'objet : la grenouille est sur le dos,
        /// tête vers +Z, donc sa GAUCHE (G) est en X positif et sa DROITE (D) en X négatif.
        /// </summary>
        public static readonly (string chemin, string modele)[] Pieces =
        {
            ("Modele_Ferme/Corps", "Corps"),
            ("Modele_Ouvert/Cavite", "Cavite"),
            ("Modele_Ouvert/Rabat_Gauche/Peau", "Rabat_"),
            ("Modele_Ouvert/Rabat_Droit/Peau", "Rabat_"),
            ("Modele_Ouvert/Pli_Rabat_Gauche", "Pli_"),
            ("Modele_Ouvert/Pli_Rabat_Droit", "Pli_"),
            ("Patte_ArriereG", "Patte_Arriere_"),
            ("Patte_ArriereD", "Patte_Arriere_"),
            ("Patte_AvantG", "Patte_Avant_"),
            ("Patte_AvantD", "Patte_Avant_"),
            ("Modele_Ouvert/Coeur", "Coeur"),
            ("Modele_Ouvert/Poumon_G", "Poumon_"),
            ("Modele_Ouvert/Poumon_D", "Poumon_"),
            ("Modele_Ouvert/Foie", "Foie"),
            ("Modele_Ouvert/Estomac", "Estomac"),
            ("Modele_Ouvert/Intestin", "Intestin"),
        };

        /// <summary>
        /// Disposition anatomique des organes (repère Grenouille), identique à POSITIONS dans generer_grenouille.py.
        /// Estomac à gauche de l'animal (X+), cœur entre les lobes du foie, poumons en retrait sur les côtés.
        /// Pour les poumons, seul le signe de X d'origine est gardé.
        /// </summary>
        public static readonly (string organe, Vector3 position)[] Positions =
        {
            // Y : enfoncés dans la cavité creuse (itération 21 de la boucle grenouille).
            ("Coeur", new Vector3(0f, 0.021f, 0.078f)),
            ("Foie", new Vector3(0f, 0.011f, 0.045f)),
            ("Poumon_", new Vector3(0.044f, 0.006f, 0.09f)),
            ("Estomac", new Vector3(0.034f, 0.009f, -0.012f)),
            ("Intestin", new Vector3(-0.006f, 0.006f, -0.072f)),
        };

        /// <summary>
        /// Point d'attache de chaque organe (repère de l'organe, côté gauche de l'animal pour le poumon) :
        /// c'est là qu'il faut couper au scalpel ou aux ciseaux pour détacher l'organe.
        /// </summary>
        public static readonly (string organe, Vector3 point)[] PointsSection =
        {
            ("Coeur", new Vector3(0f, 0.009f, 0.018f)),        // bulbe artériel
            ("Poumon_", new Vector3(-0.007f, 0.002f, 0.029f)), // bronche
            ("Foie", new Vector3(0f, 0.006f, 0.0f)),           // pont entre les lobes
            ("Estomac", new Vector3(-0.022f, 0.005f, 0.05f)),  // œsophage
            ("Intestin", new Vector3(0f, 0.003f, -0.05f)),     // gros intestin, vers le cloaque
        };

        /// <summary>Rayon (m) de la zone de coupe autour du point d'attache (comme l'ancienne boule de 9 mm x 1,2).</summary>
        public const float RayonZoneCoupe = 0.0054f;

        /// <summary>Nom du FBX pour une pièce : ajoute G ou D selon le côté de l'animal où elle se trouve.</summary>
        public static string ModelePour(Transform piece, string modele)
        {
            if (!modele.EndsWith("_")) return modele;
            float x = piece.localPosition.x;
            if (piece.name == "Peau" && piece.parent != null) x = piece.parent.localPosition.x; // rabat : côté du pivot
            return modele + (x >= 0f ? "G" : "D");
        }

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
                if (piece == null) continue;
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{DossierModeles}/{ModelePour(piece, modele)}.fbx");
                if (mesh == null) continue;

                var filtre = piece.GetComponent<MeshFilter>();
                var rendu = piece.GetComponent<MeshRenderer>();
                if (filtre == null || rendu == null) continue;

                piece.localScale = Vector3.one;
                PlacerOrgane(piece, modele);
                RendreDetachable(piece, modele);
                filtre.sharedMesh = mesh;
                rendu.sharedMaterials = Materiaux(modele, rendu.sharedMaterial, peau, mesh.subMeshCount);
                RemplacerCollider(piece.gameObject, mesh);
                if (modele == "Cavite") ColliderCavite(piece.gameObject, mesh);
                AjouterLiaison(piece, modele); // après les matériaux : l'organe détaché les reprend
                appliquees++;
            }
            AjouterLameAuxCiseaux();
            // Corps gras, reins, rate, vessie, vésicule biliaire, pancréas : sortis de leur modèle, détachables à leur tour.
            OrganesProfonds.Creer(grenouille);
            return appliquees;
        }

        /// <summary>
        /// Organe : l'interactable simple devient un XRGrabInteractable (OrganInfo l'identifie toujours à la saisie),
        /// avec OrganeDetachable et un point d'attache à couper. Sans effet sur les autres pièces.
        /// </summary>
        private static void RendreDetachable(Transform piece, string modele)
        {
            if (piece.GetComponent<OrganInfo>() == null) return;
            Vector3? point = null;
            foreach (var (organe, p) in PointsSection)
                if (organe == modele) point = p;
            if (point == null) return;

            GameObject go = piece.gameObject;
            var simple = go.GetComponent<XRSimpleInteractable>();
            if (simple != null) Object.DestroyImmediate(simple);
            var body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            body.mass = 0.05f;
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            if (go.GetComponent<XRGrabInteractable>() == null) go.AddComponent<XRGrabInteractable>();
            var detachable = go.GetComponent<OrganeDetachable>();
            if (detachable == null) detachable = go.AddComponent<OrganeDetachable>();

            // Le point d'attache est placé à côté de l'organe (même parent), pas en enfant :
            // OrganInfo ne le surligne pas et XRI ne le saisit pas avec l'organe.
            string nomMarque = $"Point_Section_{piece.name}";
            Transform ancien = piece.Find("Point_Section"); // ancienne version (enfant)
            if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            ancien = piece.parent.Find(nomMarque);
            if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            GameObject marque = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marque.name = nomMarque;
            marque.transform.SetParent(piece.parent, false);
            Vector3 local = point.Value;
            if (modele.EndsWith("_") && piece.localPosition.x < 0f) local.x = -local.x; // poumon droit : en miroir
            marque.transform.localPosition = piece.localPosition + piece.localRotation * local;
            marque.transform.localScale = Vector3.one * 0.009f;
            marque.GetComponent<Renderer>().sharedMaterial = Mat("Point_Section", new Color(0.9f, 0.15f, 0.15f));
            var sphere = (SphereCollider)marque.GetComponent<Collider>();
            sphere.isTrigger = true;
            sphere.radius = 1.2f; // un peu plus large que la marque : plus facile à couper en VR
            // Bague rouge « coupe ici » autour de la liaison, à la place de la boule (même zone de coupe).
            Mesh bague = AssetDatabase.LoadAssetAtPath<Mesh>($"{DossierModeles}/Repere_Coupe_{ModelePour(piece, modele)}.fbx");
            if (bague != null)
            {
                marque.GetComponent<MeshFilter>().sharedMesh = bague;
                marque.transform.localScale = Vector3.one;
                sphere.radius = RayonZoneCoupe;
            }
            marque.AddComponent<PointSection>().organe = detachable;
            marque.AddComponent<PulsationRepere>().organe = detachable; // la bague bat quand on peut couper
            detachable.pointSection = marque;
        }

        /// <summary>
        /// Liaison visible de l'organe (vaisseaux, bronche, œsophage...) : modèle « Liaison_&lt;organe&gt; » dans le
        /// repère de Modele_Ouvert, placée à côté de l'organe. Une fois l'organe détaché, elle devient le moignon
        /// « Liaison_&lt;organe&gt;_Coupee ».
        /// </summary>
        private static void AjouterLiaison(Transform piece, string modele)
        {
            var detachable = piece.GetComponent<OrganeDetachable>();
            if (detachable == null) return;
            string nomModele = "Liaison_" + ModelePour(piece, modele);
            Mesh entiere = AssetDatabase.LoadAssetAtPath<Mesh>($"{DossierModeles}/{nomModele}.fbx");
            Mesh coupee = AssetDatabase.LoadAssetAtPath<Mesh>($"{DossierModeles}/{nomModele}_Coupee.fbx");
            if (entiere == null) return;

            string nom = $"Liaison_{piece.name}";
            Transform ancienne = piece.parent.Find(nom);
            if (ancienne != null) Object.DestroyImmediate(ancienne.gameObject);
            var go = new GameObject(nom);
            go.transform.SetParent(piece.parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = entiere;
            Color couleur = modele == "Coeur" ? new Color(0.7f, 0.12f, 0.18f) : new Color(0.92f, 0.75f, 0.7f);
            Material materiau = Mat(modele == "Coeur" ? "Liaison_Vaisseau" : "Liaison_Conduit", couleur);
            go.AddComponent<MeshRenderer>().sharedMaterial = materiau;
            var liaison = go.AddComponent<LiaisonOrgane>();
            liaison.organe = detachable;
            liaison.maillageCoupe = coupee;
            // Côté organe : modèle « <organe>_Detache » avec le bout de liaison, montré une fois coupé.
            Mesh detache = AssetDatabase.LoadAssetAtPath<Mesh>($"{DossierModeles}/{ModelePour(piece, modele)}_Detache.fbx");
            if (detache != null)
            {
                Material[] actuels = piece.GetComponent<Renderer>().sharedMaterials;
                var mats = new Material[actuels.Length + 1];
                actuels.CopyTo(mats, 0);
                mats[actuels.Length] = materiau;
                detachable.maillageDetache = detache;
                detachable.materiauxDetache = mats;
            }
            // Tranche du moignon plus sombre (sous-maillage 1 du moignon).
            if (coupee != null && coupee.subMeshCount > 1)
                liaison.materiauxCoupe = new[] { materiau, Mat("Section_Moignon", new Color(0.4f, 0.04f, 0.08f)) };
        }

        /// <summary>Les ciseaux de la scène coupent aussi les points d'attache.</summary>
        private static void AjouterLameAuxCiseaux()
        {
            GameObject ciseaux = GameObject.Find("Ciseaux");
            if (ciseaux != null && ciseaux.GetComponent<LameCoupante>() == null) ciseaux.AddComponent<LameCoupante>();
        }

        private static void PlacerOrgane(Transform piece, string modele)
        {
            foreach (var (organe, position) in Positions)
            {
                if (organe != modele) continue;
                Vector3 p = position;
                if (modele.EndsWith("_") && piece.localPosition.x < 0f) p.x = -p.x;
                piece.localPosition = p;
            }
        }

        private static Material[] Materiaux(string modele, Material actuel, Material peau, int sousMaillages)
        {
            if (sousMaillages < 2) return new[] { actuel };
            Material oeil = Mat("Iris_Grenouille", new Color(0.78f, 0.58f, 0.16f)); // iris doré
            Material pupille = Mat("Pupille_Grenouille", new Color(0.02f, 0.02f, 0.02f));
            Material ventre = Mat("Ventre_Grenouille", new Color(0.86f, 0.85f, 0.66f));
            Material gorge = Mat("Gorge_Grenouille", new Color(0.9f, 0.86f, 0.55f)); // un peu plus jaune que le ventre
            Material tache = Mat("Taches_Grenouille", new Color(0.12f, 0.25f, 0.1f));  // taches sombres de la peau
            Material flanc = Mat("Flanc_Grenouille", new Color(0.6f, 0.72f, 0.45f));   // dégradé vert -> crème sur les flancs
            switch (modele)
            {
                // Sous-maillages : 0 peau, 1 ventre (ou intérieur de la cavité), 2 yeux et bouche
                case "Corps": return new[] { actuel, ventre, oeil, pupille, gorge, tache, flanc };
                // Cavité : 0 peau, 1 intérieur, 2 yeux, 3 corps gras, 4 reins, 5 rate (au fond, visibles sous l'intestin), 6 larynx et cloaque, 7 vessie, 8 paroi coupée (muscle), 9 colonne vertébrale, 10 pupilles, 11 ventre et 12 gorge (peau restée autour), 13 taches, 14 flancs
                case "Cavite": return new[] { peau != null ? peau : actuel, actuel, oeil,
                    Mat("Corps_Gras", new Color(0.98f, 0.72f, 0.25f)), Mat("Rein", new Color(0.45f, 0.1f, 0.1f)),
                    Mat("Rate", new Color(0.55f, 0.08f, 0.2f)), Mat("Larynx", new Color(0.93f, 0.72f, 0.72f)),
                    Mat("Vessie", new Color(0.95f, 0.92f, 0.7f)), Mat("Muscle_Paroi", new Color(0.62f, 0.18f, 0.2f)),
                    Mat("Os", new Color(0.93f, 0.9f, 0.8f)), pupille, ventre, gorge, tache, flanc };
                // Rabats de peau : 0 dessus (peau pâle du ventre), 1 face interne musculaire (visible rabat ouvert)
                // 2 : vaisseaux de la face interne de la peau (itération 53), visibles rabat ouvert
                // Pli entre le flanc et le rabat couché (itération 61) : 0 peau (dessous), 1 face interne (dessus)
                // 2 : veine musculo-cutanée qui passe du rabat à la paroi du corps (itération 64)
                case "Pli_": return new[] { ventre, Mat("Muscle_Paroi", new Color(0.62f, 0.18f, 0.2f)), Mat("Vaisseaux_Peau", new Color(0.45f, 0.05f, 0.12f)) };
                case "Rabat_": return new[] { ventre, Mat("Muscle_Paroi", new Color(0.62f, 0.18f, 0.2f)), Mat("Vaisseaux_Peau", new Color(0.45f, 0.05f, 0.12f)) };
                // Pattes : 0 peau du dessus, 1 dessous pâle (tourné vers le haut, grenouille sur le dos)
                case "Patte_Arriere_":
                case "Patte_Avant_": return new[] { actuel, ventre, tache };
                // Cœur : 0 ventricule, 1 oreillettes (rouge sombre), 2 bulbe artériel et troncs (rose clair)
                case "Coeur": return new[] { actuel, Mat("Oreillettes", new Color(0.45f, 0.05f, 0.12f)), Mat("Bulbe_Arteriel", new Color(0.95f, 0.55f, 0.6f)) };
                // Intestin : 0 anses, 1 mésentère (membrane pâle), 2 vaisseaux du mésentère
                case "Intestin": return new[] { actuel, Mat("Mesentere", new Color(0.96f, 0.82f, 0.78f)), Mat("Liaison_Vaisseau", new Color(0.7f, 0.12f, 0.18f)) };
                // Estomac : 0 paroi plissée, 1 pylore (anneau vers le duodénum), 2 pancréas le long du duodénum
                case "Estomac": return new[] { actuel, Mat("Pylore", new Color(0.85f, 0.6f, 0.45f)), Mat("Pancreas", new Color(0.97f, 0.88f, 0.75f)) };
                // Foie : 0 lobes, 1 vésicule biliaire (verte, stocke la bile)
                case "Foie": return new[] { actuel, Mat("Vesicule_Biliaire", new Color(0.25f, 0.55f, 0.2f)) };
                default: return new[] { actuel, actuel };
            }
        }

        /// <summary>
        /// Fond de la cavité solide (MeshCollider non convexe) : un organe détaché qu'on lâche au-dessus
        /// s'y pose au lieu de tomber à travers la grenouille. Le modèle fermé reste sans collider (incision).
        /// </summary>
        private static void ColliderCavite(GameObject cavite, Mesh mesh)
        {
            var collider = cavite.GetComponent<MeshCollider>();
            if (collider == null) collider = cavite.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = false;
            collider.isTrigger = false;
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

        internal static Material Mat(string nom, Color couleur)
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
