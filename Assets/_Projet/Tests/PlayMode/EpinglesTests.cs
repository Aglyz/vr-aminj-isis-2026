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

        // Itération 5
        [UnityTest]
        public IEnumerator Ep05_EpinglePlantee_SEnfonceJusquAuFond()
        {
            scene = new TestScene("epingler", "suite");
            PinSocket socket = Socket("epingler", out _);
            Transform attach = scene.Create("Attache").transform;
            attach.SetParent(socket.transform, false);
            attach.localPosition = new Vector3(0.01f, 0.02f, 0f);
            attach.localRotation = Quaternion.Euler(0f, 0f, -45f);
            socket.attach = attach;
            socket.plantDuration = 0.2f;
            socket.RememberRestPose(); // attach donné après l'AddComponent (donc après Awake)
            Vector3 rest = attach.localPosition;
            yield return null;

            socket.OnPinPlaced(NewPin());
            Assert.AreEqual(socket.plantLift, socket.LiftRemaining, 1e-4f, "L'épingle arrive posée, pas encore enfoncée");
            Vector3 raised = attach.localPosition - rest;
            Assert.Greater(Vector3.Dot(raised.normalized, attach.localRotation * Vector3.up), 0.99f, "Relevée le long de son axe (pas à la verticale)");
            yield return new WaitForSeconds(0.08f);
            Assert.Greater(socket.LiftRemaining, 0f, "Pas encore au fond");
            Assert.Less(socket.LiftRemaining, socket.plantLift, "En train de s'enfoncer");
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(0f, socket.LiftRemaining, 1e-5f, "Plantée à fond");
        }
    }
}
