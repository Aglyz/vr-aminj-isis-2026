using NUnit.Framework;
using Projet.EditorTools;
using Projet.Pedagogie;
using UnityEditor;
using UnityEngine;

namespace Projet.Tests
{
    public class GrenouilleModelesTests
    {
        [Test]
        public void ChaquePieceAUnModeleFbx()
        {
            foreach (var (_, modele) in GrenouilleModeles.Pieces)
                foreach (string nom in modele.EndsWith("_") ? new[] { modele + "G", modele + "D" } : new[] { modele })
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Mesh>($"{GrenouilleModeles.DossierModeles}/{nom}.fbx"), $"Modèle manquant : {nom}");
        }

        [Test]
        public void LesModelesRemplacentLesPrimitivesSansPerdreLesScripts()
        {
            DissectionSceneBuilder.Build(false);
            GameObject grenouille = GameObject.Find("Grenouille");

            Assert.AreEqual(GrenouilleModeles.Pieces.Length, GrenouilleModeles.Appliquer(grenouille), "Toutes les pièces sont remplacées");

            var organes = Object.FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(6, organes.Length, "Organes");
            foreach (OrganInfo organe in organes)
            {
                StringAssert.StartsWith(organe.name.Split('_')[0], organe.GetComponent<MeshFilter>().sharedMesh.name, $"Maillage de {organe.name}");
                var collider = organe.GetComponent<MeshCollider>();
                Assert.IsNotNull(collider, $"{organe.name} reste sélectionnable");
                Assert.IsTrue(collider.convex);
                Assert.AreEqual(Vector3.one, organe.transform.localScale);
                Assert.IsNull(organe.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>(), $"{organe.name} : plus d'interactable simple");
                Assert.IsNotNull(organe.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(), $"{organe.name} saisissable");
                var detachable = organe.GetComponent<Projet.Interactions.OrganeDetachable>();
                Assert.IsNotNull(detachable, $"{organe.name} détachable");
                Assert.IsNotNull(detachable.pointSection, $"{organe.name} : point d'attache");
                Assert.IsTrue(detachable.pointSection.GetComponent<Collider>().isTrigger);
                Assert.IsNotNull(detachable.pointSection.GetComponent<Projet.Interactions.PointSection>());
                Bounds b = collider.sharedMesh.bounds;
                Assert.Less(b.size.magnitude, 0.2f, $"{organe.name} : taille plausible (unités en mètres)");
                Assert.Greater(b.size.magnitude, 0.02f, $"{organe.name} : taille plausible (unités en mètres)");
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

            Assert.IsNotNull(GameObject.Find("Ciseaux").GetComponent<Projet.Interactions.LameCoupante>(), "Les ciseaux coupent");
            Assert.AreEqual(1, GrenouilleModeles.Appliquer(grenouille) / GrenouilleModeles.Pieces.Length, "Réappliquer ne casse rien");
            Assert.AreEqual(1, ouvert.Find("Coeur").GetComponentsInChildren<Projet.Interactions.PointSection>(true).Length, "Un seul point d'attache après 2 applications");

            Mesh corps = grenouille.transform.Find("Modele_Ferme/Corps").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(0.17f, corps.bounds.size.x, 0.02f, "Largeur du corps");
            Assert.AreEqual(0.30f, corps.bounds.size.z, 0.02f, "Longueur du corps (axe Z, tête vers +Z)");
            Assert.Less(corps.bounds.size.y, 0.06f, "Le corps est couché à plat");
        }
    }
}
