using System.Collections;
using NUnit.Framework;
using Projet.Pedagogie;
using Projet.UI;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Projet.Tests
{
    /// <summary>Poste d'observation : poser un objet ouvre sa fiche, le reprendre la ferme (vraie physique).</summary>
    public class ZoneExamenTests
    {
        private TestScene scene;

        [TearDown] public void TearDown() => scene.Dispose();

        private ZoneExamen CreateZone(Vector3 position)
        {
            GameObject zoneGo = scene.Create("Zone_Examen");
            zoneGo.SetActive(false);
            zoneGo.transform.position = position;
            var box = zoneGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.22f, 0.09f, 0.18f);
            var zone = zoneGo.AddComponent<ZoneExamen>();

            GameObject windowGo = scene.Create("Fenetre");
            windowGo.SetActive(false);
            var fenetre = windowGo.AddComponent<FenetreExamen>();
            GameObject content = scene.Create("Contenu");
            content.transform.SetParent(windowGo.transform);
            fenetre.root = content;
            fenetre.titre = scene.Create("Titre").AddComponent<TextMeshPro>();
            fenetre.categorie = scene.Create("Categorie").AddComponent<TextMeshPro>();
            fenetre.corps = scene.Create("Corps").AddComponent<TextMeshPro>();
            fenetre.compteur = scene.Create("Compteur").AddComponent<TextMeshPro>();
            windowGo.SetActive(true);
            zone.fenetre = fenetre;
            zoneGo.SetActive(true);
            return zone;
        }

        private GameObject CreateObject(string name, string ficheId, Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(scene.Create(name + "_Racine").transform);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.03f;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true; // tenu en main
            go.AddComponent<ObjetExaminable>().ficheId = ficheId;
            return go;
        }

        private static IEnumerator Move(GameObject go, Vector3 position)
        {
            go.GetComponent<Rigidbody>().MovePosition(position);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        [UnityTest]
        public IEnumerator PoserUnObjet_OuvreSaFiche_LeReprendre_LaFerme()
        {
            scene = new TestScene("identifier", "ranger");
            scene.Evaluation.recordKey = "Test_Record";
            Vector3 center = new Vector3(40f, 1f, 0f);
            ZoneExamen zone = CreateZone(center);
            GameObject scalpel = CreateObject("Scalpel", "scalpel", center + Vector3.up);
            GameObject heart = CreateObject("Coeur", "coeur", center + new Vector3(1f, 1f, 0f));
            try
            {
                yield return null;
                Assert.IsFalse(zone.fenetre.IsVisible, "Fermée au départ");
                Assert.GreaterOrEqual(zone.Total, 2, "Le scalpel et le cœur comptent"); // une scène chargée par un autre test peut en ajouter

                yield return Move(scalpel, center);
                Assert.IsTrue(zone.fenetre.IsVisible, "Le scalpel posé ouvre la fenêtre");
                Assert.AreEqual("Le scalpel", zone.fenetre.titre.text);
                StringAssert.Contains("OPCT", zone.fenetre.corps.text);
                StringAssert.Contains($"1 / {zone.Total}", zone.fenetre.compteur.text);

                yield return Move(heart, center + new Vector3(0.05f, 0f, 0f));
                Assert.AreEqual("Le cœur", zone.fenetre.titre.text, "Le dernier objet posé s'affiche");
                StringAssert.Contains("Chez l'humain", zone.fenetre.corps.text);
                Assert.AreEqual(2, zone.Decouvertes);

                yield return Move(heart, center + new Vector3(1f, 1f, 0f));
                Assert.AreEqual("Le scalpel", zone.fenetre.titre.text, "Retour à la fiche de l'objet resté dans la zone");

                yield return Move(scalpel, center + Vector3.up);
                Assert.IsFalse(zone.fenetre.IsVisible, "Zone vide : fenêtre fermée");

                yield return Move(scalpel, center);
                Assert.AreEqual(2, zone.Decouvertes, "Une fiche déjà lue ne compte qu'une fois");

                // Objet caché pendant qu'il est dans la zone (gants enfilés) : la fenêtre se ferme
                scalpel.SetActive(false);
                yield return null;
                yield return null;
                Assert.IsFalse(zone.fenetre.IsVisible);

                scene.Scenario.TryCompleteStep("identifier");
                scene.Scenario.TryCompleteStep("ranger");
                StringAssert.Contains("Observation : 2 fiches lues", scene.Evaluation.GetSummary());
                Assert.LessOrEqual(scene.Evaluation.GetSummary().Split('\n').Length, 6, "Bilan toujours compact");
                Assert.AreEqual(20, scene.Evaluation.Score, "Observer ne change pas la note");
                Assert.IsEmpty(scene.Mistakes);
            }
            finally { scene.Evaluation.ClearRecord(); }
        }

        [UnityTest]
        public IEnumerator ObjetSansFiche_NOuvreRien()
        {
            scene = new TestScene("a");
            Vector3 center = new Vector3(45f, 1f, 0f);
            ZoneExamen zone = CreateZone(center);
            GameObject cube = CreateObject("Cube", "inconnu", center + Vector3.up);
            yield return null;
            yield return Move(cube, center);
            Assert.IsFalse(zone.fenetre.IsVisible);
            Assert.AreEqual(0, zone.Decouvertes);
        }
    }
}
