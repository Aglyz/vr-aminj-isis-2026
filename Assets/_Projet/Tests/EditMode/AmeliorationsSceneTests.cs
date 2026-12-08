using NUnit.Framework;
using Projet.EditorTools;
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
    }
}
