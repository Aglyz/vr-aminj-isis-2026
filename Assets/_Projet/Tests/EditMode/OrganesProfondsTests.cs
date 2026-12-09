using System.Linq;
using NUnit.Framework;
using Projet.Core;
using Projet.EditorTools;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Tests
{
    /// <summary>
    /// Tous les organes sont détachables : corps gras, reins, rate, vessie, vésicule biliaire et pancréas
    /// sont sortis de leur modèle d'origine (OrganesProfonds), et chacun sait quels organes le recouvrent.
    /// </summary>
    public class OrganesProfondsTests
    {
        private static Transform Construire()
        {
            DissectionSceneBuilder.Build(false);
            GameObject grenouille = GameObject.Find("Grenouille");
            Assert.IsNotNull(grenouille);
            return grenouille.transform.Find("Modele_Ouvert");
        }

        private static Bounds BoiteDans(Transform ouvert, Transform t)
        {
            Bounds b = t.GetComponent<MeshFilter>().sharedMesh.bounds;
            b.center = ouvert.InverseTransformPoint(t.TransformPoint(b.center));
            return b;
        }

        [Test]
        public void ChaqueOrganeProfondEstUnOrganeDetachableComplet()
        {
            Transform ouvert = Construire();
            foreach (OrganesProfonds.Spec s in OrganesProfonds.Organes)
            {
                Transform t = ouvert.Find(s.nom);
                Assert.IsNotNull(t, $"{s.nom} : créé dans Modele_Ouvert");
                GameObject go = t.gameObject;
                var info = go.GetComponent<OrganInfo>();
                Assert.IsNotNull(info, s.nom);
                Assert.AreEqual(s.organName, info.organName);
                Assert.IsNotNull(go.GetComponent<ObjetExaminable>().Fiche, $"{s.nom} : fiche du poste d'observation");
                Assert.IsNotNull(go.GetComponent<XRGrabInteractable>(), s.nom);
                Assert.IsTrue(go.GetComponent<Rigidbody>().isKinematic, $"{s.nom} : immobile tant qu'il est attaché");
                var collider = go.GetComponent<MeshCollider>();
                Assert.IsTrue(collider.convex && !collider.isTrigger, s.nom);
                Assert.AreEqual(1, go.GetComponentsInChildren<Collider>(true).Length, s.nom);
                Assert.AreEqual(1, go.GetComponentsInChildren<Renderer>(true).Length, s.nom);

                Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
                Assert.Greater(mesh.triangles.Length, 30, $"{s.nom} : modèle non vide");
                Assert.Less(mesh.bounds.center.magnitude, 0.001f, $"{s.nom} : centré sur lui-même (se tient et tourne bien en main)");
                Assert.IsTrue(AssetDatabase.Contains(mesh), $"{s.nom} : maillage enregistré (sinon perdu dans la scène)");

                // Même couleur qu'avant, quand il faisait partie de sa source.
                Material avant = ouvert.Find(s.source).GetComponent<Renderer>().sharedMaterials[s.sousMaillage];
                Assert.AreSame(avant, go.GetComponent<Renderer>().sharedMaterial, s.nom);

                var detachable = go.GetComponent<OrganeDetachable>();
                Assert.AreEqual("identifier", detachable.etapeDecoupe);
                Assert.IsNotNull(detachable.pointSection, $"{s.nom} : bague de coupe");
                Assert.AreEqual(ouvert, detachable.pointSection.transform.parent);
                Assert.AreSame(detachable, detachable.pointSection.GetComponent<PointSection>().organe);
                Assert.IsTrue(detachable.pointSection.GetComponent<Collider>().isTrigger);
                Vector3 local = t.InverseTransformPoint(detachable.pointSection.transform.position);
                Assert.Less(mesh.vertices.Min(v => Vector3.Distance(v, local)), 0.002f, $"{s.nom} : bague sur l'organe");

                Assert.IsNotNull(go.GetComponent<Telekinesie>(), $"{s.nom} : attirable une fois détaché, comme les autres");
                Assert.IsNotNull(go.GetComponent<PoseDeMain>(), s.nom);
            }
        }

        [Test]
        public void LesOrganesSortisNApparaissentPlusDansLeurModeleDOrigine()
        {
            Transform ouvert = Construire();
            foreach (OrganesProfonds.Spec s in OrganesProfonds.Organes)
            {
                Transform source = ouvert.Find(s.source);
                Mesh mesh = source.GetComponent<MeshFilter>().sharedMesh;
                Mesh fbx = AssetDatabase.LoadAssetAtPath<Mesh>($"{GrenouilleModeles.DossierModeles}/{s.source}.fbx");
                Assert.AreEqual(fbx.subMeshCount, mesh.subMeshCount, $"{s.source} : mêmes sous-maillages (couleurs alignées)");
                Assert.AreEqual(mesh.subMeshCount, source.GetComponent<Renderer>().sharedMaterials.Length, s.source);
                Assert.AreEqual(0, mesh.GetIndices(s.sousMaillage).Length, $"{s.nom} n'est plus dans {s.source} (pas de double)");
                Assert.Greater(fbx.GetIndices(s.sousMaillage).Length, 0, s.source);
                if (source.TryGetComponent(out MeshCollider c)) Assert.AreSame(mesh, c.sharedMesh, $"{s.source} : collider sans l'organe sorti");
                if (source.TryGetComponent(out OrganeDetachable d))
                    Assert.AreEqual(0, d.maillageDetache.GetIndices(s.sousMaillage).Length, $"{s.source} coupé : sans {s.nom}");
            }
            Assert.AreEqual("Cavite", ouvert.Find("Cavite").GetComponent<MeshFilter>().sharedMesh.name);
        }

        [Test]
        public void ChaqueOrganeProfondEstSousLesOrganesQuiLeCachent()
        {
            Transform ouvert = Construire();
            foreach (OrganesProfonds.Spec s in OrganesProfonds.Organes)
            {
                Transform t = ouvert.Find(s.nom);
                var recouvert = t.GetComponent<OrganeRecouvert>();
                Assert.IsNotNull(recouvert, s.nom);
                Assert.AreEqual(s.recouvertPar.Length, recouvert.recouvertPar.Length, s.nom);
                Bounds moi = BoiteDans(ouvert, t);
                foreach (OrganeDetachable dessus in recouvert.recouvertPar)
                {
                    Assert.IsNotNull(dessus, s.nom);
                    Assert.IsFalse(OrganesProfonds.EstProfond(dessus), $"{s.nom} : caché par un organe principal");
                    Bounds b = BoiteDans(ouvert, dessus.transform);
                    Assert.Greater(b.center.y, moi.center.y, $"{s.nom} est sous {dessus.name}");
                    bool chevauche = b.min.x < moi.max.x && moi.min.x < b.max.x && b.min.z < moi.max.z && moi.min.z < b.max.z;
                    Assert.IsTrue(chevauche, $"{dessus.name} passe au-dessus de {s.nom}");
                }
            }
            // Côté de l'animal : sa gauche est en X positif.
            Assert.Greater(ouvert.Find("Rein_G").localPosition.x, 0f);
            Assert.Less(ouvert.Find("Rein_D").localPosition.x, 0f);
            Assert.Greater(ouvert.Find("Corps_Gras_G").localPosition.x, 0f);
            Assert.Less(ouvert.Find("Corps_Gras_D").localPosition.x, 0f);
            // La vésicule est sous le foie (on la découvre en retirant le foie), pas posée dessus.
            Bounds foie = BoiteDans(ouvert, ouvert.Find("Foie")), vesicule = BoiteDans(ouvert, ouvert.Find("Vesicule_Biliaire"));
            Assert.Less(vesicule.max.y, foie.center.y, "Vésicule sous le foie");
        }

        [Test]
        public void LIdentificationDemandeToujoursLes5OrganesVisibles()
        {
            Construire();
            var etape = Object.FindFirstObjectByType<OrganIdentificationStep>(FindObjectsInactive.Include);
            Assert.AreEqual(5, etape.RequiredCount, "Les organes cachés ne bloquent pas l'étape");
            foreach (OrganesProfonds.Spec s in OrganesProfonds.Organes)
                CollectionAssert.DoesNotContain(etape.RequiredOrgans, s.organName, s.nom);
        }

        [Test]
        public void ReappliquerNeCreeAucunDoublon_EtGardeLesMemesFichiers()
        {
            Transform ouvert = Construire();
            GameObject grenouille = ouvert.parent.gameObject;
            Mesh rein = ouvert.Find("Rein_G").GetComponent<MeshFilter>().sharedMesh;
            string chemin = AssetDatabase.GetAssetPath(rein);
            string guid = AssetDatabase.AssetPathToGUID(chemin);

            GrenouilleModeles.Appliquer(grenouille);
            GrenouilleModeles.Appliquer(grenouille);

            foreach (OrganesProfonds.Spec s in OrganesProfonds.Organes)
            {
                int n = 0, points = 0;
                foreach (Transform enfant in ouvert)
                {
                    if (enfant.name == s.nom) n++;
                    if (enfant.name == $"Point_Section_{s.nom}") points++;
                }
                Assert.AreEqual(1, n, s.nom);
                Assert.AreEqual(1, points, $"Point_Section_{s.nom}");
                Assert.AreEqual(s.recouvertPar.Length, ouvert.Find(s.nom).GetComponent<OrganeRecouvert>().recouvertPar.Count(o => o != null));
            }
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(ouvert.Find("Rein_G").GetComponent<MeshFilter>().sharedMesh)),
                "Même fichier réutilisé (pas de changement inutile dans git)");
            Assert.AreEqual(0, ouvert.Find("Cavite").GetComponent<MeshFilter>().sharedMesh.GetIndices(4).Length, "Reins toujours sortis de la cavité");
        }
    }
}
