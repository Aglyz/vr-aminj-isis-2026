using NUnit.Framework;
using Projet.EditorTools;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Tests
{
    public class SceneBuilderTests
    {
        [Test]
        public void LaSceneGenereeContientToutesLesPieces()
        {
            DissectionSceneBuilder.Build(false);

            var scenario = Object.FindAnyObjectByType<ScenarioManager>();
            Assert.IsNotNull(scenario, "ScenarioManager manquant");
            CollectionAssert.AreEqual(new[] { "gants", "epingler", "incision-peau", "rabats", "identifier" },
                scenario.Steps.ConvertAll(s => s.id));

            Assert.AreEqual(6, Object.FindObjectsByType<IncisionCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Points d'incision");
            Assert.AreEqual(6, Object.FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Organes");
            Assert.AreEqual(4, Object.FindObjectsByType<PinSocket>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Emplacements d'épingles");
            Assert.AreEqual(4, Object.FindObjectsByType<Pin>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Épingles");
            Assert.AreEqual(2, Object.FindObjectsByType<FlapOpener>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Rabats");
            Assert.IsNotNull(Object.FindAnyObjectByType<ScalpelTip>(), "Pointe du scalpel");

            var swap = Object.FindAnyObjectByType<ModelSwap>();
            Assert.IsTrue(swap.closedModel.activeSelf, "Le modèle fermé doit être visible au départ");
            Assert.IsFalse(swap.openModel.activeSelf, "Le modèle ouvert doit être caché au départ");
            Assert.AreEqual(1, Object.FindAnyObjectByType<IncisionPath>(FindObjectsInactive.Include).onCompleted.GetPersistentEventCount(),
                "La fin de l'incision doit ouvrir la grenouille");
        }
    }
}
