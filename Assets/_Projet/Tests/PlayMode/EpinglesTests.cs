using System.Collections;
using NUnit.Framework;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.TestTools;

namespace Projet.Tests
{
    /// <summary>Gameplay des épingles (docs/ITERATIONS_EPINGLES.md).</summary>
    public class EpinglesTests
    {
        private TestScene scene;

        [TearDown] public void TearDown() => scene.Dispose();

        private PinSocket Socket(string stepId, out GameObject guide)
        {
            var counter = scene.Create("Compteur").AddComponent<CounterStep>();
            counter.StepId = stepId;
            counter.Target = 1;
            var socket = scene.Create("Emplacement").AddComponent<PinSocket>();
            socket.counter = counter;
            guide = scene.Create("Guide");
            guide.SetActive(false);
            socket.guide = guide;
            return socket;
        }

        private GameObject NewPin()
        {
            GameObject pin = scene.Create("Epingle");
            pin.AddComponent<Pin>();
            return pin;
        }

        // Itération 4
        [UnityTest]
        public IEnumerator Ep04_EpingleFantome_PendantLEtape_TantQueLEmplacementEstVide()
        {
            scene = new TestScene("gants", "epingler", "suite");
            PinSocket socket = Socket("epingler", out GameObject guide);
            yield return null;
            yield return null;
            Assert.IsFalse(guide.activeSelf, "Pas de fantôme avant l'étape");

            scene.Scenario.TryCompleteStep("gants");
            yield return null;
            Assert.IsTrue(socket.GuideVisible, "Fantôme pendant l'étape : montre l'angle");

            GameObject pin = NewPin();
            socket.OnPinPlaced(pin);
            yield return null;
            Assert.IsFalse(guide.activeSelf, "Plus de fantôme une fois l'épingle plantée");
            Assert.AreEqual(1, socket.Planted);
        }

        [UnityTest]
        public IEnumerator Ep04_EpingleFantome_JamaisEnExamen()
        {
            scene = new TestScene("epingler");
            ScenarioManager.ExamModeNextRun = true;
            PinSocket socket = Socket("epingler", out GameObject guide);
            yield return null;
            yield return null;
            Assert.IsTrue(ScenarioManager.InExam);
            Assert.IsFalse(socket.GuideVisible, "En examen, aucune aide visuelle");
        }
    }
}
