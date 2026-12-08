using System.Collections;
using NUnit.Framework;
using Projet.Pedagogie;
using Projet.UI;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Projet.Tests
{
    /// <summary>Tests des améliorations de la boucle d'itérations (docs/ITERATIONS.md).</summary>
    public class AmeliorationsTests
    {
        private TestScene scene;

        [TearDown] public void TearDown() => scene.Dispose();

        private InstructionPanel CreatePanel()
        {
            GameObject go = scene.Create("Panneau");
            go.SetActive(false);
            var panel = go.AddComponent<InstructionPanel>();
            panel.titleText = scene.Create("Titre").AddComponent<TextMeshPro>();
            panel.instructionText = scene.Create("Consigne").AddComponent<TextMeshPro>();
            panel.feedbackText = scene.Create("Retour").AddComponent<TextMeshPro>();
            panel.progressText = scene.Create("Progression").AddComponent<TextMeshPro>();
            panel.evaluation = scene.Evaluation;
            go.SetActive(true);
            return panel;
        }

        // Itération 1 : message de réussite propre à chaque étape
        [UnityTest]
        public IEnumerator Iter01_MessageDeReussite_PropreALEtape()
        {
            scene = new TestScene("a", "b");
            scene.Scenario.Steps[0].successMessage = "Grenouille bien fixée !";
            InstructionPanel panel = CreatePanel();
            yield return null;

            scene.Scenario.TryCompleteStep("a");
            Assert.AreEqual("Grenouille bien fixée !", panel.feedbackText.text);
            scene.Scenario.TryCompleteStep("b");
            Assert.AreEqual(ScenarioStep.DefaultSuccess, panel.feedbackText.text, "Sans message : « Bravo ! »");
        }

        // Itération 2 : bilan des erreurs par étape à la fin
        [UnityTest]
        public IEnumerator Iter02_BilanDesErreursParEtape()
        {
            scene = new TestScene("tuto", "a", "b", "c");
            scene.Scenario.Steps[0].isTutorial = true;
            scene.Scenario.Steps[1].title = "Fixer";
            scene.Scenario.Steps[3].title = "Incision";
            yield return null;

            scene.Scenario.TryCompleteStep("x"); // tutoriel : non compté
            scene.Scenario.TryCompleteStep("tuto");
            scene.Scenario.TryCompleteStep("x");
            scene.Scenario.TryCompleteStep("a");
            scene.Scenario.TryCompleteStep("b");
            scene.Scenario.TryCompleteStep("x");
            scene.Scenario.TryCompleteStep("x");
            scene.Scenario.TryCompleteStep("c");

            Assert.AreEqual(0, scene.Evaluation.MistakesForStep("tuto"));
            Assert.AreEqual(1, scene.Evaluation.MistakesForStep("a"));
            Assert.AreEqual(0, scene.Evaluation.MistakesForStep("b"));
            Assert.AreEqual(2, scene.Evaluation.MistakesForStep("c"));
            Assert.AreEqual("À revoir : Fixer (1 erreur), Incision (2 erreurs)", scene.Evaluation.GetStepReview());
            StringAssert.Contains("À revoir", scene.Evaluation.GetSummary());

            scene.Scenario.StartScenario();
            Assert.AreEqual("Sans faute à toutes les étapes !", scene.Evaluation.GetStepReview(), "Remis à zéro en recommençant");
        }
    }
}
