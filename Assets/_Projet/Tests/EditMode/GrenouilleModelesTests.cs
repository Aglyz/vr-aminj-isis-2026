using System.Linq;
using NUnit.Framework;
using Projet.EditorTools;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Tests
{
    public class GrenouilleModelesTests
    {
        private static string[] Fichiers =>
            GrenouilleModeles.Pieces
                .SelectMany(p => p.modele.EndsWith("_") ? new[] { p.modele + "G", p.modele + "D" } : new[] { p.modele })
                .Distinct().ToArray();

        private static GameObject ConstruireScene()
        {
            DissectionSceneBuilder.Build(false); // appelle déjà GrenouilleModeles.Appliquer
            GameObject grenouille = GameObject.Find("Grenouille");
            Assert.IsNotNull(grenouille);
            return grenouille;
        }

        [Test]
        public void ChaquePieceAUnModeleFbx()
        {
            foreach (string nom in Fichiers)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Mesh>($"{GrenouilleModeles.DossierModeles}/{nom}.fbx"), $"Modèle manquant : {nom}");
        }

        [Test]
        public void LesFbxSontImportesSansMateriauxAEchelle1EtLisibles()
        {
            foreach (string nom in Fichiers)
            {
                var importeur = (ModelImporter)AssetImporter.GetAtPath($"{GrenouilleModeles.DossierModeles}/{nom}.fbx");
                Assert.IsNotNull(importeur, nom);
                Assert.AreEqual(1f, importeur.globalScale, nom);
                Assert.IsTrue(importeur.useFileScale, nom);
                Assert.AreEqual(ModelImporterMaterialImportMode.None, importeur.materialImportMode, nom);
                Assert.IsTrue(importeur.isReadable, $"{nom} : lisible (MeshCollider convexe)");
                Assert.IsFalse(importeur.importAnimation, nom);
            }
        }

        [Test]
        public void LesModelesRemplacentLesPrimitivesSansPerdreLesScripts()
        {
            GameObject grenouille = ConstruireScene();
            Assert.AreEqual(GrenouilleModeles.Pieces.Length, GrenouilleModeles.Appliquer(grenouille), "Toutes les pièces sont remplacées");

            var organes = Object.FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(6 + OrganesProfonds.Organes.Length, organes.Length, "Organes (6 principaux + organes profonds)");
            foreach (OrganInfo organe in organes)
            {
                StringAssert.StartsWith(organe.name.Split('_')[0], organe.GetComponent<MeshFilter>().sharedMesh.name, $"Maillage de {organe.name}");
                var collider = organe.GetComponent<MeshCollider>();
                Assert.IsNotNull(collider, $"{organe.name} reste sélectionnable");
                Assert.IsTrue(collider.convex);
                Assert.IsFalse(collider.isTrigger);
                Assert.AreEqual(Vector3.one, organe.transform.localScale);
                Assert.IsNull(organe.GetComponent<XRSimpleInteractable>(), $"{organe.name} : plus d'interactable simple");
                Assert.IsNotNull(organe.GetComponent<XRGrabInteractable>(), $"{organe.name} saisissable");
                Assert.IsTrue(organe.GetComponent<Rigidbody>().isKinematic, $"{organe.name} : immobile tant qu'il est attaché");
                Bounds b = collider.sharedMesh.bounds;
                Assert.Less(b.size.magnitude, 0.2f, $"{organe.name} : taille plausible (unités en mètres)");
                Assert.Greater(b.size.magnitude, OrganesProfonds.EstProfond(organe) ? 0.01f : 0.02f, $"{organe.name} : taille plausible (unités en mètres)");
            }

            // Grenouille sur le dos, tête vers +Z : la gauche de l'animal est en X positif.
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            Assert.Greater(ouvert.Find("Estomac").localPosition.x, 0f, "L'estomac est à gauche de l'animal (X+)");
            Assert.Greater(ouvert.Find("Coeur").localPosition.z, ouvert.Find("Foie").localPosition.z, "Le cœur est en avant du foie");
            foreach (string nom in new[] { "Poumon_G", "Poumon_D" })
            {
                Transform poumon = ouvert.Find(nom);
                string attendu = poumon.localPosition.x >= 0f ? "Poumon_G" : "Poumon_D";
                Assert.AreEqual(attendu, poumon.GetComponent<MeshFilter>().sharedMesh.name, $"Modèle du bon côté pour {nom}");
            }
            Assert.IsNotNull(GameObject.Find("Ciseaux").GetComponent<LameCoupante>(), "Les ciseaux coupent");

            Mesh corps = grenouille.transform.Find("Modele_Ferme/Corps").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(0.17f, corps.bounds.size.x, 0.02f, "Largeur du corps");
            Assert.AreEqual(0.30f, corps.bounds.size.z, 0.02f, "Longueur du corps (axe Z, tête vers +Z)");
            Assert.Less(corps.bounds.size.y, 0.06f, "Le corps est couché à plat");
        }

        [Test]
        public void ChaqueOrganeAUnPointDAttacheSurSaSurface_HorsDeSesEnfants()
        {
            GameObject grenouille = ConstruireScene();
            var organes = grenouille.GetComponentsInChildren<OrganeDetachable>(true);
            Assert.AreEqual(6 + OrganesProfonds.Organes.Length, organes.Length);
            foreach (OrganeDetachable organe in organes)
            {
                GameObject point = organe.pointSection;
                Assert.IsNotNull(point, $"{organe.name} : point d'attache");
                Assert.AreEqual(organe.transform.parent, point.transform.parent, $"{organe.name} : le point est à côté de l'organe, pas dedans");
                Assert.AreEqual(1, organe.GetComponentsInChildren<Renderer>(true).Length, $"{organe.name} : seul l'organe est surligné au survol");
                Assert.AreEqual(1, organe.GetComponentsInChildren<Collider>(true).Length, $"{organe.name} : XRI ne saisit que l'organe");
                Assert.IsTrue(point.GetComponent<Collider>().isTrigger);
                Assert.AreSame(organe, point.GetComponent<PointSection>().organe);
                Assert.AreEqual("identifier", organe.etapeDecoupe);

                // Le point est collé au modèle : protège l'orientation / le miroir des FBX et la table PointsSection.
                Mesh mesh = organe.GetComponent<MeshFilter>().sharedMesh;
                Vector3 local = organe.transform.InverseTransformPoint(point.transform.position);
                float plusProche = mesh.vertices.Min(v => Vector3.Distance(v, local));
                Assert.Less(plusProche, 0.01f, $"{organe.name} : point d'attache à {plusProche * 100f:0.0} cm du modèle");
            }
        }

        [Test]
        public void ReappliquerNeCreeAucunDoublon()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            var avant = ouvert.GetComponentsInChildren<OrganeDetachable>(true)
                .ToDictionary(o => o.name, o => (o.transform.localPosition, o.GetComponent<Renderer>().sharedMaterials.Length));

            Assert.AreEqual(GrenouilleModeles.Pieces.Length, GrenouilleModeles.Appliquer(grenouille));
            Assert.AreEqual(GrenouilleModeles.Pieces.Length, GrenouilleModeles.Appliquer(grenouille));

            Assert.AreEqual(6 + OrganesProfonds.Organes.Length, ouvert.GetComponentsInChildren<PointSection>(true).Length, "Un point d'attache par organe");
            foreach (OrganeDetachable organe in ouvert.GetComponentsInChildren<OrganeDetachable>(true))
            {
                GameObject go = organe.gameObject;
                Assert.AreEqual(1, go.GetComponents<Rigidbody>().Length, go.name);
                Assert.AreEqual(1, go.GetComponents<XRGrabInteractable>().Length, go.name);
                Assert.AreEqual(1, go.GetComponents<OrganeDetachable>().Length, go.name);
                Assert.AreEqual(1, go.GetComponents<Collider>().Length, go.name);
                Assert.AreEqual(avant[go.name].localPosition, organe.transform.localPosition, go.name);
                Assert.AreEqual(avant[go.name].Item2, go.GetComponent<Renderer>().sharedMaterials.Length, go.name);
                Assert.IsNotNull(organe.pointSection, go.name);
                Assert.AreEqual(ouvert, organe.pointSection.transform.parent, go.name);
            }
            Assert.AreEqual(1, GameObject.Find("Ciseaux").GetComponents<LameCoupante>().Length);
        }

        [Test]
        public void LesAutresPiecesGardentLeurComportement()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string chemin in new[] { "Modele_Ferme/Corps", "Patte_ArriereG", "Patte_ArriereD", "Patte_AvantG", "Patte_AvantD" })
            {
                Transform t = grenouille.transform.Find(chemin);
                Assert.IsNotNull(t, chemin);
                Assert.IsNull(t.GetComponent<Collider>(), $"{chemin} : pas de collider (le scalpel passe sans trembler)");
                Assert.IsNull(t.GetComponent<Rigidbody>(), chemin);
            }

            var cavite = grenouille.transform.Find("Modele_Ouvert/Cavite").GetComponent<MeshCollider>();
            Assert.IsNotNull(cavite, "Fond de la cavité solide : un organe lâché s'y pose");
            Assert.IsFalse(cavite.convex);
            Assert.IsFalse(cavite.isTrigger);

            foreach (string rabat in new[] { "Rabat_Gauche", "Rabat_Droit" })
            {
                Transform pivot = grenouille.transform.Find($"Modele_Ouvert/{rabat}");
                Assert.IsNotNull(pivot, rabat);
                Assert.IsNotNull(pivot.GetComponent<XRSimpleInteractable>(), rabat);
                Assert.IsNotNull(pivot.GetComponent<FlapOpener>(), rabat);
                var peau = pivot.Find("Peau").GetComponent<MeshCollider>();
                Assert.IsTrue(peau.convex && !peau.isTrigger, $"{rabat} : peau visable");
            }

            // La grenouille se saisit seulement par ses zones de prise, jamais par un organe.
            var prise = grenouille.GetComponent<XRGrabInteractable>();
            foreach (OrganeDetachable organe in grenouille.GetComponentsInChildren<OrganeDetachable>(true))
                CollectionAssert.DoesNotContain(prise.colliders, organe.GetComponent<Collider>(), organe.name);
        }
    }
}
