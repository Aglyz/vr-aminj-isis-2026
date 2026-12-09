using System.Collections.Generic;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.EditorTools
{
    /// <summary>
    /// Rend détachables les organes qui faisaient partie d'un autre modèle : corps gras, reins, rate et vessie
    /// (au fond de la cavité), vésicule biliaire (sous le foie) et pancréas (le long du duodénum, sous l'estomac).
    ///
    /// Leurs triangles sont sortis du modèle d'origine (sous-maillage de leur couleur, coupé en deux par la ligne
    /// médiane pour les organes pairs) et deviennent des organes à part, centrés sur eux-mêmes : OrganInfo, saisie,
    /// OrganeDetachable avec une bague de coupe. Le sous-maillage reste dans le modèle d'origine mais vide
    /// (mêmes matériaux, mêmes indices). Les maillages produits sont enregistrés dans DossierGeneres.
    ///
    /// Un organe peut en cacher un autre : chacun reçoit un OrganeRecouvert avec les organes posés dessus.
    /// Il n'est visable (fiche, identification, coupe) qu'une fois ceux-ci détachés et écartés.
    ///
    /// Appelé à la fin de GrenouilleModeles.Appliquer. Réappliquer ne crée aucun doublon.
    /// </summary>
    public static class OrganesProfonds
    {
        public const string DossierGeneres = "Assets/_Projet/Models/OrganesGeneres";
        /// <summary>Modèles d'origine sans les organes sortis (même nom que le FBX : Cavite, Foie, Foie_Detache...).</summary>
        public const string DossierSources = DossierGeneres + "/Sources";

        /// <summary>Un organe profond à sortir d'un modèle.</summary>
        public class Spec
        {
            public string nom;            // nom de l'objet (Modele_Ouvert/<nom>)
            public string source;         // objet qui le portait (Modele_Ouvert/<source>)
            public int sousMaillage;      // sous-maillage de la source
            public int cote;              // +1 : X > 0 (gauche de l'animal), -1 : X < 0, 0 : tout
            public string organName, function, system, fiche;
            public Vector3 directionAttache; // le point d'attache est le sommet le plus loin dans cette direction
            public Vector3 decalage;      // déplacement du modèle (repère de la source)
            public string[] recouvertPar;
        }

        private const string Digestif = "Système digestif", Urinaire = "Système urinaire", Reserves = "Réserves", Immunitaire = "Système immunitaire";

        public static readonly Spec[] Organes =
        {
            new Spec { nom = "Vesicule_Biliaire", source = "Foie", sousMaillage = 1, cote = 0,
                organName = "Vésicule biliaire", system = Digestif, fiche = "vesicule",
                function = "Petit sac vert sous le foie : stocke la bile fabriquée par le foie et la verse dans l'intestin.",
                directionAttache = new Vector3(0f, 1f, 0.3f),
                // Sous les lobes du foie (et plus entre eux) : on la découvre en retirant le foie.
                decalage = new Vector3(0f, -0.018f, 0f), recouvertPar = new[] { "Foie" } },
            new Spec { nom = "Pancreas", source = "Estomac", sousMaillage = 2, cote = 0,
                organName = "Pancréas", system = Digestif, fiche = "pancreas",
                function = "Glande pâle le long du duodénum : fabrique le suc pancréatique qui digère les aliments dans l'intestin.",
                directionAttache = new Vector3(1f, 0f, 0f), recouvertPar = new[] { "Estomac", "Intestin" } },
            new Spec { nom = "Rate", source = "Cavite", sousMaillage = 5, cote = 0,
                organName = "Rate", system = Immunitaire, fiche = "rate",
                function = "Petite boule rouge sombre dans le mésentère : stocke et recycle les globules rouges, participe à la défense de l'organisme.",
                directionAttache = new Vector3(0f, 0f, 1f), recouvertPar = new[] { "Intestin" } },
            new Spec { nom = "Rein_G", source = "Cavite", sousMaillage = 4, cote = 1,
                organName = "Reins", system = Urinaire, fiche = "reins",
                function = "Deux organes allongés rouge sombre contre le dos : filtrent le sang et fabriquent l'urine.",
                directionAttache = new Vector3(0f, 0f, 1f), recouvertPar = new[] { "Intestin" } },
            new Spec { nom = "Rein_D", source = "Cavite", sousMaillage = 4, cote = -1,
                organName = "Reins", system = Urinaire, fiche = "reins",
                function = "Deux organes allongés rouge sombre contre le dos : filtrent le sang et fabriquent l'urine.",
                directionAttache = new Vector3(0f, 0f, 1f), recouvertPar = new[] { "Intestin" } },
            new Spec { nom = "Corps_Gras_G", source = "Cavite", sousMaillage = 3, cote = 1,
                organName = "Corps gras", system = Reserves, fiche = "corps-gras",
                function = "Doigts jaune-orangé : réserves de graisse pour l'hiver (hibernation) et la reproduction.",
                directionAttache = new Vector3(-0.5f, 0f, 1f), recouvertPar = new[] { "Estomac", "Intestin" } },
            new Spec { nom = "Corps_Gras_D", source = "Cavite", sousMaillage = 3, cote = -1,
                organName = "Corps gras", system = Reserves, fiche = "corps-gras",
                function = "Doigts jaune-orangé : réserves de graisse pour l'hiver (hibernation) et la reproduction.",
                directionAttache = new Vector3(0.5f, 0f, 1f), recouvertPar = new[] { "Intestin" } },
            new Spec { nom = "Vessie", source = "Cavite", sousMaillage = 7, cote = 0,
                organName = "Vessie", system = Urinaire, fiche = "vessie",
                function = "Poche à deux lobes devant le cloaque : stocke l'urine. La grenouille y garde aussi une réserve d'eau.",
                directionAttache = new Vector3(0f, 0f, -1f), recouvertPar = new[] { "Intestin" } },
        };

        /// <summary>Sous-maillages vidés dans chaque modèle source (y compris sa version « _Detache »).</summary>
        private static Dictionary<string, HashSet<int>> SousMaillagesRetires()
        {
            var d = new Dictionary<string, HashSet<int>>();
            foreach (Spec s in Organes)
            {
                if (!d.TryGetValue(s.source, out var set)) d[s.source] = set = new HashSet<int>();
                set.Add(s.sousMaillage);
            }
            return d;
        }

        /// <summary>Crée (ou recrée) les organes profonds. Retourne le nombre d'organes créés.</summary>
        public static int Creer(GameObject grenouille)
        {
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            if (ouvert == null) return 0;

            // Les maillages d'origine (FBX) : la source a pu déjà être vidée par une application précédente,
            // mais GrenouilleModeles.Appliquer vient de remettre le FBX.
            var originaux = new Dictionary<string, Mesh>();
            foreach (Spec s in Organes)
            {
                if (originaux.ContainsKey(s.source)) continue;
                Transform t = ouvert.Find(s.source);
                Mesh m = t != null && t.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                if (m != null && m.isReadable) originaux[s.source] = m;
            }

            int crees = 0;
            foreach (Spec s in Organes)
            {
                Transform ancien = ouvert.Find(s.nom);
                if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
                ancien = ouvert.Find($"Point_Section_{s.nom}");
                if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
                if (!originaux.TryGetValue(s.source, out Mesh origine)) continue;
                Transform source = ouvert.Find(s.source);
                if (CreerOrgane(ouvert, source, origine, s) != null) crees++;
            }

            // Retire les organes sortis de leur modèle d'origine (et de sa version détachée).
            foreach (var paire in SousMaillagesRetires())
            {
                Transform t = ouvert.Find(paire.Key);
                if (t == null || !originaux.TryGetValue(paire.Key, out Mesh origine)) continue;
                Mesh vide = SansSousMaillages(origine, paire.Value, origine.name);
                t.GetComponent<MeshFilter>().sharedMesh = vide;
                if (t.TryGetComponent(out MeshCollider collider)) collider.sharedMesh = vide;
                // maillageDetache vient d'être remis au FBX « _Detache » par GrenouilleModeles.AjouterLiaison.
                if (t.TryGetComponent(out OrganeDetachable detachable) && detachable.maillageDetache != null && detachable.maillageDetache.isReadable)
                    detachable.maillageDetache = SansSousMaillages(detachable.maillageDetache, paire.Value, detachable.maillageDetache.name);
            }

            // Organes du dessus (après coup : un organe profond peut aussi en couvrir un autre).
            foreach (Spec s in Organes)
            {
                Transform t = ouvert.Find(s.nom);
                if (t == null) continue;
                var liste = new List<OrganeDetachable>();
                foreach (string nom in s.recouvertPar)
                {
                    Transform dessus = ouvert.Find(nom);
                    if (dessus != null && dessus.TryGetComponent(out OrganeDetachable d)) liste.Add(d);
                }
                t.GetComponent<OrganeRecouvert>().recouvertPar = liste.ToArray();
            }
            return crees;
        }

        /// <summary>Vrai pour un organe profond (sorti d'un autre modèle).</summary>
        public static bool EstProfond(Component organe) => organe != null && organe.GetComponent<OrganeRecouvert>() != null;

        private static GameObject CreerOrgane(Transform ouvert, Transform source, Mesh origine, Spec s)
        {
            Mesh mesh = Extraire(origine, s, out Vector3 centre);
            if (mesh == null) return null;
            mesh = Enregistrer(mesh, DossierGeneres);

            var go = new GameObject(s.nom);
            go.transform.SetParent(ouvert, false);
            go.transform.localPosition = source.localPosition + source.localRotation * centre;
            go.transform.localRotation = source.localRotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Material[] mats = source.GetComponent<Renderer>().sharedMaterials;
            Material mat = s.sousMaillage < mats.Length ? mats[s.sousMaillage] : mats[0];
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;

            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            go.AddComponent<XRGrabInteractable>();

            var info = go.AddComponent<OrganInfo>();
            info.organName = s.organName;
            info.function = s.function;
            info.system = s.system;
            go.AddComponent<ObjetExaminable>().ficheId = s.fiche;

            var detachable = go.AddComponent<OrganeDetachable>();
            detachable.etapeDecoupe = "identifier";
            detachable.pointSection = PointDAttache(ouvert, go.transform, mesh, s, detachable);
            go.AddComponent<OrganeRecouvert>();
            return go;
        }

        /// <summary>Bague de coupe : petite boule rouge sur le sommet de l'organe le plus loin dans directionAttache.</summary>
        private static GameObject PointDAttache(Transform ouvert, Transform organe, Mesh mesh, Spec s, OrganeDetachable detachable)
        {
            Vector3 dir = s.directionAttache.normalized;
            Vector3 meilleur = Vector3.zero;
            float max = float.NegativeInfinity;
            foreach (Vector3 v in mesh.vertices)
            {
                float d = Vector3.Dot(v, dir);
                if (d > max) { max = d; meilleur = v; }
            }
            GameObject marque = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marque.name = $"Point_Section_{s.nom}";
            marque.transform.SetParent(ouvert, false);
            marque.transform.localPosition = organe.localPosition + organe.localRotation * meilleur;
            marque.transform.localScale = Vector3.one * 0.006f;
            // La sphère par défaut compte 768 triangles : huit bagues dépasseraient le budget Quest de la grenouille.
            marque.GetComponent<MeshFilter>().sharedMesh = BagueLegere();
            marque.GetComponent<Renderer>().sharedMaterial = GrenouilleModeles.Mat("Point_Section", new Color(0.9f, 0.15f, 0.15f));
            var sphere = (SphereCollider)marque.GetComponent<Collider>();
            sphere.isTrigger = true;
            sphere.radius = 1.5f; // zone de coupe d'environ 4,5 mm autour de la marque, comme les bagues des gros organes
            marque.AddComponent<PointSection>().organe = detachable;
            marque.AddComponent<PulsationRepere>().organe = detachable;
            return marque;
        }

        /// <summary>
        /// Boule de 20 triangles (icosaèdre, normales lissées, rayon 0,5 comme la sphère de Unity), partagée par
        /// toutes les bagues des organes profonds : à 6 mm, elle se lit comme une boule.
        /// </summary>
        private static Mesh BagueLegere()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var sommets = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var normales = new List<Vector3>();
            for (int i = 0; i < sommets.Count; i++)
            {
                normales.Add(sommets[i].normalized);
                sommets[i] = sommets[i].normalized * 0.5f;
            }
            int[] triangles =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            // Faces tournées vers l'extérieur dans la convention de Unity.
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = sommets[triangles[i]], b = sommets[triangles[i + 1]], c = sommets[triangles[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                    (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            }
            var mesh = new Mesh { name = "Bague_Organe_Profond" };
            mesh.SetVertices(sommets);
            mesh.SetNormals(normales);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return Enregistrer(mesh, DossierGeneres);
        }

        /// <summary>Triangles du sous-maillage (du bon côté), recentrés sur leur boîte. centre : dans le repère de la source.</summary>
        private static Mesh Extraire(Mesh origine, Spec s, out Vector3 centre)
        {
            centre = Vector3.zero;
            if (s.sousMaillage >= origine.subMeshCount) return null;
            Vector3[] v = origine.vertices;
            Vector3[] n = origine.normals;
            Vector2[] uv = origine.uv;
            int[] tri = origine.GetTriangles(s.sousMaillage);

            var remap = new Dictionary<int, int>();
            var sommets = new List<Vector3>();
            var normales = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                if (s.cote != 0)
                {
                    float x = (v[tri[i]].x + v[tri[i + 1]].x + v[tri[i + 2]].x) / 3f;
                    if (Mathf.Sign(x) != Mathf.Sign(s.cote)) continue;
                }
                for (int k = 0; k < 3; k++)
                {
                    int ancien = tri[i + k];
                    if (!remap.TryGetValue(ancien, out int nouveau))
                    {
                        nouveau = sommets.Count;
                        remap[ancien] = nouveau;
                        sommets.Add(v[ancien] + s.decalage);
                        if (n != null && n.Length == v.Length) normales.Add(n[ancien]);
                        if (uv != null && uv.Length == v.Length) uvs.Add(uv[ancien]);
                    }
                    triangles.Add(nouveau);
                }
            }
            if (triangles.Count == 0) return null;

            var boite = new Bounds(sommets[0], Vector3.zero);
            foreach (Vector3 p in sommets) boite.Encapsulate(p);
            centre = boite.center;
            for (int i = 0; i < sommets.Count; i++) sommets[i] -= centre;

            var mesh = new Mesh { name = s.nom };
            mesh.SetVertices(sommets);
            if (normales.Count == sommets.Count) mesh.SetNormals(normales);
            if (uvs.Count == sommets.Count) mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            if (normales.Count != sommets.Count) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Copie du maillage avec ces sous-maillages vidés (même nombre de sous-maillages : les matériaux restent alignés).</summary>
        private static Mesh SansSousMaillages(Mesh origine, HashSet<int> retires, string nom)
        {
            var mesh = new Mesh { name = nom, indexFormat = origine.indexFormat };
            mesh.vertices = origine.vertices;
            if (origine.normals != null && origine.normals.Length == origine.vertexCount) mesh.normals = origine.normals;
            if (origine.uv != null && origine.uv.Length == origine.vertexCount) mesh.uv = origine.uv;
            if (origine.tangents != null && origine.tangents.Length == origine.vertexCount) mesh.tangents = origine.tangents;
            if (origine.colors != null && origine.colors.Length == origine.vertexCount) mesh.colors = origine.colors;
            mesh.subMeshCount = origine.subMeshCount;
            for (int i = 0; i < origine.subMeshCount; i++)
                mesh.SetTriangles(retires.Contains(i) ? new int[0] : origine.GetTriangles(i), i, false);
            mesh.RecalculateBounds();
            return Enregistrer(mesh, DossierSources);
        }

        /// <summary>
        /// Enregistre le maillage dans ce dossier, sous son nom (le même fichier est mis à jour à chaque génération :
        /// même GUID, la scène et git ne changent pas pour rien).
        /// </summary>
        private static Mesh Enregistrer(Mesh mesh, string dossier)
        {
            CreerDossier(dossier);
            string chemin = $"{dossier}/{mesh.name}.asset";
            var existant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (existant == null)
            {
                AssetDatabase.CreateAsset(mesh, chemin);
                return mesh;
            }
            existant.Clear();
            existant.indexFormat = mesh.indexFormat;
            existant.vertices = mesh.vertices;
            if (mesh.normals.Length == mesh.vertexCount) existant.normals = mesh.normals;
            if (mesh.uv.Length == mesh.vertexCount) existant.uv = mesh.uv;
            if (mesh.tangents.Length == mesh.vertexCount) existant.tangents = mesh.tangents;
            if (mesh.colors.Length == mesh.vertexCount) existant.colors = mesh.colors;
            existant.subMeshCount = mesh.subMeshCount;
            for (int i = 0; i < mesh.subMeshCount; i++) existant.SetTriangles(mesh.GetTriangles(i), i, false);
            existant.RecalculateBounds();
            EditorUtility.SetDirty(existant);
            Object.DestroyImmediate(mesh);
            return existant;
        }

        private static void CreerDossier(string chemin)
        {
            if (AssetDatabase.IsValidFolder(chemin)) return;
            string parent = System.IO.Path.GetDirectoryName(chemin).Replace('\\', '/');
            CreerDossier(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(chemin));
        }
    }
}
