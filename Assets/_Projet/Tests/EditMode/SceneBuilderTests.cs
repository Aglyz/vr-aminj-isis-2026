using NUnit.Framework;
using Projet.Core;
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
            CollectionAssert.AreEqual(new[] { "tuto-bouton", "tuto-saisir", "gants", "epingler", "incision-peau", "rabats", "identifier" },
                scenario.Steps.ConvertAll(s => s.id));

            Assert.AreEqual(6, Object.FindObjectsByType<IncisionCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Points d'incision");
            Assert.AreEqual(6, Object.FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Organes");
            Assert.AreEqual(4, Object.FindObjectsByType<PinSocket>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Emplacements d'épingles");
            Assert.AreEqual(4, Object.FindObjectsByType<Pin>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Épingles");
            Assert.AreEqual(2, Object.FindObjectsByType<FlapOpener>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Rabats");
            Assert.IsNotNull(Object.FindAnyObjectByType<ScalpelTip>(), "Pointe du scalpel");

            Assert.IsTrue(scenario.Steps[0].isTutorial && scenario.Steps[1].isTutorial, "Les 2 premières étapes sont le tutoriel");
            Assert.IsFalse(scenario.Steps[2].isTutorial, "La dissection n'est pas du tutoriel");
            Assert.AreEqual(50, scenario.MaxScore, "5 étapes notées x 10 points");

            // Les gants ne disparaissent qu'à la fin de l'étape « gants », jamais pendant le tutoriel
            foreach (var step in scenario.Steps)
                Assert.AreEqual(step.id == "gants" ? 1 : 0, step.onComplete.GetPersistentEventCount(),
                    $"Étape {step.id} : seule l'étape « gants » enfile les gants");
            Assert.AreEqual("Apply", scenario.Steps.Find(st => st.id == "gants").onComplete.GetPersistentMethodName(0));

            // Tutoriel, fin de partie, sons
            Assert.IsNotNull(GameObject.Find("Coin_Tutoriel/Bouton_Vert"), "Bouton du tutoriel");
            Assert.IsNotNull(GameObject.Find("Coin_Tutoriel/Cube_Entrainement"), "Cube du tutoriel");
            Assert.IsNotNull(Object.FindAnyObjectByType<ShowWhenFinished>().target, "Bouton Recommencer relié");
            Assert.IsNotNull(Object.FindAnyObjectByType<Projet.Core.MusicPlayer>(), "Musique");
            Assert.IsNotNull(Object.FindAnyObjectByType<Projet.Core.Haptics>(), "Vibrations");
            Assert.GreaterOrEqual(Object.FindObjectsByType<StepHighlight>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, 10, "Objets mis en évidence");

            // Salle médicale : 4 murs, table au centre, lampe, instruments
            Assert.IsNotNull(GameObject.Find("Salle_Medicale"), "Salle médicale");
            Assert.AreEqual(4, GameObject.Find("Murs").transform.childCount, "Murs");
            Assert.IsNotNull(GameObject.Find("Table_Dissection"), "Table de dissection");
            Assert.IsNotNull(GameObject.Find("Lampe_Operatoire"), "Lampe opératoire");
            Assert.IsNotNull(GameObject.Find("Plateau_Instruments"), "Plateau d'instruments");
            foreach (string tool in new[] { "Scalpel", "Pince", "Ciseaux", "Gants" })
                Assert.IsNotNull(GameObject.Find(tool)?.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(), $"{tool} saisissable");

            var table = GameObject.Find("Table_Dissection/Plateau_Inox").transform.position;
            var frog = GameObject.Find("Grenouille").transform.position;
            Assert.AreEqual(table.x, frog.x, 0.01f, "Grenouille centrée sur la table (x)");
            Assert.AreEqual(table.z, frog.z, 0.01f, "Grenouille centrée sur la table (z)");

            var swap = Object.FindAnyObjectByType<ModelSwap>();
            Assert.IsTrue(swap.closedModel.activeSelf, "Le modèle fermé doit être visible au départ");
            Assert.IsFalse(swap.openModel.activeSelf, "Le modèle ouvert doit être caché au départ");
            Assert.AreEqual(1, Object.FindAnyObjectByType<IncisionPath>(FindObjectsInactive.Include).onCompleted.GetPersistentEventCount(),
                "La fin de l'incision doit ouvrir la grenouille");
        }
    }
}
