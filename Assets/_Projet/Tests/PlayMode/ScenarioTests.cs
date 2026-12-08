using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Projet.Tests
{
    public class ScenarioTests
    {
        private TestScene scene;

        [TearDown] public void TearDown() => scene.Dispose();

        [UnityTest]
        public IEnumerator Scenario_DemarreSurLaPremiereEtape()
        {
            scene = new TestScene("a", "b");
            yield return null; // Start()
            Assert.AreEqual("a", scene.Scenario.CurrentStep.id);
        }

        [UnityTest]
        public IEnumerator MauvaiseEtape_CompteUneErreurAvecLAide()
        {
            scene = new TestScene("a", "b");
            yield return null;
            Assert.IsFalse(scene.Scenario.TryCompleteStep("b"));
            Assert.AreEqual(1, scene.Mistakes.Count);
            Assert.AreEqual("aide-a", scene.Mistakes[0]);
            Assert.AreEqual("a", scene.Scenario.CurrentStep.id);
        }

        [UnityTest]
        public IEnumerator ToutesLesEtapes_TermineLeScenario_EtCalculeLeScore()
        {
            scene = new TestScene("a", "b");
            yield return null;
            scene.Scenario.TryCompleteStep("a"); // +10
            scene.Scenario.TryCompleteStep("a"); // erreur : -2 (l'étape en cours est b)
            scene.Scenario.TryCompleteStep("b"); // +10
            Assert.IsTrue(scene.ScenarioFinished);
            Assert.IsTrue(scene.Scenario.IsFinished);
            Assert.AreEqual(18, scene.Evaluation.Score);
            Assert.AreEqual(1, scene.Evaluation.Mistakes);
            CollectionAssert.AreEqual(new[] { "a", "b" }, scene.Completed);
        }
    }
}
