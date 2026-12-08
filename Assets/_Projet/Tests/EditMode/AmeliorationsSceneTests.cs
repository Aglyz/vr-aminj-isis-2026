using NUnit.Framework;
using Projet.EditorTools;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Tests
{
    /// <summary>Vérifications de la scène générée pour les améliorations de docs/ITERATIONS.md.</summary>
    public class AmeliorationsSceneTests
    {
        private static ScenarioManager BuildScene()
        {
            DissectionSceneBuilder.Build(false);
            return Object.FindAnyObjectByType<ScenarioManager>();
        }

        // Itération 1
        [Test]
        public void Iter01_ChaqueEtapeASonMessageDeReussite()
        {
            ScenarioManager scenario = BuildScene();
            foreach (ScenarioStep step in scenario.Steps)
                Assert.IsFalse(string.IsNullOrEmpty(step.successMessage), $"Étape {step.id} sans message de réussite");
        }

        // Itération 3
        [Test]
        public void Iter03_PointsDIncisionJaunes_EtConsigneAJour()
        {
            ScenarioManager scenario = BuildScene();
            var dots = Object.FindObjectsByType<IncisionCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.IsNotEmpty(dots);
            foreach (var dot in dots)
                Assert.AreEqual(IncisionCheckpoint.TodoColor, dot.GetComponent<Renderer>().sharedMaterial.color, dot.name);
            ScenarioStep incision = scenario.Steps.Find(s => s.id == "incision-peau");
            StringAssert.Contains("jaunes", incision.instruction);
            StringAssert.DoesNotContain("rouge", incision.instruction + incision.hint);
        }

        // Itération 4 : le bilan de fin, plus long, ne déborde pas du panneau
        [Test]
        public void Iter04_TextesDuPanneau_RetrecissentAuLieuDeDeborder()
        {
            BuildScene();
            var panel = Object.FindAnyObjectByType<Projet.UI.InstructionPanel>();
            foreach (var text in new[] { panel.titleText, panel.instructionText, panel.feedbackText, panel.progressText })
            {
                Assert.IsTrue(text.enableAutoSizing, text.name);
                Assert.Less(text.fontSizeMin, text.fontSizeMax, text.name);
            }
        }

        // Itération 5 : étape finale « ranger » (lame dans le collecteur OPCT)
        [Test]
        public void Iter05_EtapeRanger_AvecZoneSurLeCollecteur()
        {
            ScenarioManager scenario = BuildScene();
            Assert.AreEqual("ranger", scenario.Steps[scenario.Steps.Count - 1].id, "Le TP se termine par le rangement");
            var deposit = Object.FindAnyObjectByType<DepotCollecteur>();
            Assert.IsNotNull(deposit, "Zone de dépôt manquante");
            Assert.AreEqual("ranger", deposit.StepId);
            Assert.IsTrue(deposit.GetComponent<Collider>().isTrigger);
            var collector = GameObject.Find("Collecteur_OPCT");
            Assert.IsNotNull(collector);
            Assert.Less(Vector3.Distance(collector.transform.position, deposit.transform.position), 0.2f, "Zone juste au-dessus du collecteur");
            Assert.Contains("ranger", collector.GetComponent<StepHighlight>().stepIds);
            Assert.Contains("ranger", GameObject.Find("Scalpel").GetComponent<StepHighlight>().stepIds);
        }

        // Itération 6
        [Test]
        public void Iter06_FicheOrganeFlottante_PresenteEtSansCollider()
        {
            BuildScene();
            var card = Object.FindAnyObjectByType<Projet.UI.FicheOrganeFlottante>();
            Assert.IsNotNull(card, "Fiche flottante manquante");
            Assert.IsNotNull(card.text);
            Assert.IsNotNull(card.root);
            Assert.IsEmpty(card.GetComponentsInChildren<Collider>(true), "La fiche ne doit bloquer ni le rayon ni le scalpel");
        }

        // Itération 7
        [Test]
        public void Iter07_DeuxBoutonsDeFin_RecommencerEtExamen()
        {
            BuildScene();
            var buttons = Object.FindObjectsByType<RestartButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(2, buttons.Length);
            Assert.AreEqual(1, System.Array.FindAll(buttons, b => b.examMode).Length, "Un seul bouton « Mode examen »");
            var show = Object.FindAnyObjectByType<Projet.Core.ShowWhenFinished>();
            foreach (var b in buttons)
                Assert.IsTrue(b.transform.IsChildOf(show.target.transform), $"{b.name} apparaît en fin de partie");
        }
    }
}
