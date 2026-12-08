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
    }
}
