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
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Mesh>($"{GrenouilleModeles.DossierModeles}/{modele}.fbx"), $"Modèle manquant : {modele}");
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
                Assert.AreEqual(organe.name, organe.GetComponent<MeshFilter>().sharedMesh.name, $"Maillage de {organe.name}");
                var collider = organe.GetComponent<MeshCollider>();
                Assert.IsNotNull(collider, $"{organe.name} reste sélectionnable");
                Assert.IsTrue(collider.convex);
                Assert.AreEqual(Vector3.one, organe.transform.localScale);
                Bounds b = collider.sharedMesh.bounds;
                Assert.Less(b.size.magnitude, 0.2f, $"{organe.name} : taille plausible (unités en mètres)");
                Assert.Greater(b.size.magnitude, 0.02f, $"{organe.name} : taille plausible (unités en mètres)");
            }

            Mesh corps = grenouille.transform.Find("Modele_Ferme/Corps").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(0.17f, corps.bounds.size.x, 0.02f, "Largeur du corps");
            Assert.AreEqual(0.30f, corps.bounds.size.z, 0.02f, "Longueur du corps (axe Z, tête vers +Z)");
            Assert.Less(corps.bounds.size.y, 0.06f, "Le corps est couché à plat");
        }
    }
}
