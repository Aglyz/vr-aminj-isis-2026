using System.Collections;
using NUnit.Framework;
using Projet.Core;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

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

        // Itération 6
        [UnityTest]
        public IEnumerator Ep06_EpinglePlantee_FaitToc_SeulementPourUneEpingle()
        {
            scene = new TestScene("epingler", "suite");
            PinSocket socket = Socket("epingler", out _);
            yield return null;

            float[] samples = ProceduralAudio.PinPlantSamples();
            float seconds = samples.Length / (float)ProceduralAudio.SampleRate;
            Assert.That(seconds, Is.InRange(0.05f, 0.2f), "Son court");
            float peak = 0f;
            foreach (float v in samples) { Assert.IsFalse(float.IsNaN(v)); peak = Mathf.Max(peak, Mathf.Abs(v)); }
            Assert.That(peak, Is.InRange(0.3f, 0.95f), "Audible sans saturer");

            socket.OnPinPlaced(scene.Create("Scalpel"));
            Assert.AreEqual(0, socket.PlantSoundCount, "Rien pour un objet qui n'est pas une épingle");
            socket.OnPinPlaced(NewPin());
            Assert.AreEqual(1, socket.PlantSoundCount);
            var source = socket.GetComponent<AudioSource>();
            Assert.IsNotNull(source);
            Assert.AreEqual(1f, source.spatialBlend, "Son placé sur la patte");
        }

        // Itération 7
        [UnityTest]
        public IEnumerator Ep07_EpinglePlantee_VibrationCourte()
        {
            scene = new TestScene("epingler", "suite");
            PinSocket socket = Socket("epingler", out _);
            scene.Create("Manette").AddComponent<HapticImpulsePlayer>();
            yield return null;

            socket.OnPinPlaced(scene.Create("Scalpel"));
            Assert.AreEqual(0, socket.LastPulseCount, "Pas de vibration pour un autre objet");
            socket.OnPinPlaced(NewPin());
            Assert.AreEqual(1, socket.LastPulseCount, "La manette vibre quand l'épingle se plante");
            Assert.LessOrEqual(socket.hapticDuration, 0.1f, "Vibration sèche, plus courte que celle d'une erreur");
        }

        // Itération 8
        [Test]
        public void Ep08_SeulementPointeVersLaPlanche()
        {
            Vector3 attendu = Quaternion.Euler(0f, 0f, -45f) * Vector3.up; // tête penchée vers l'extérieur
            Assert.IsTrue(SocketEpingle.PointeVersLaPlanche(attendu, attendu, 80f), "Bon angle");
            Assert.IsTrue(SocketEpingle.PointeVersLaPlanche(Vector3.up, attendu, 80f), "Tenue droite : acceptée (l'emplacement la penche)");
            Assert.IsFalse(SocketEpingle.PointeVersLaPlanche(Vector3.down, attendu, 80f), "Tête en bas : refusée");
            Assert.IsFalse(SocketEpingle.PointeVersLaPlanche(-attendu, attendu, 80f), "À l'envers : refusée");
        }

        [UnityTest]
        public IEnumerator Ep08_EpingleALEnvers_ConseilSansPenalite_PasEnBoucle()
        {
            scene = new TestScene("epingler");
            var infos = new System.Collections.Generic.List<string>();
            GameEvents.InfoShown += (title, body) => infos.Add(body);
            GameObject go = scene.Create("Emplacement");
            go.AddComponent<SphereCollider>().isTrigger = true;
            var socket = go.AddComponent<SocketEpingle>();
            Transform attach = scene.Create("Attache").transform;
            attach.SetParent(go.transform, false);
            attach.localRotation = Quaternion.Euler(0f, 0f, -45f);
            socket.attachTransform = attach;
            yield return null;

            GameObject pin = NewPin();
            pin.transform.rotation = Quaternion.Euler(180f, 0f, 0f); // tête en bas
            Assert.IsFalse(socket.BienOrientee(pin.transform));
            pin.transform.rotation = Quaternion.Euler(0f, 0f, -30f);
            Assert.IsTrue(socket.BienOrientee(pin.transform));
            Assert.IsTrue(socket.BienOrientee(scene.Create("Autre").transform), "Les autres objets ne sont pas concernés");

            Assert.IsTrue(socket.SignalerMauvaisSens());
            Assert.IsFalse(socket.SignalerMauvaisSens(), "Pas de conseil répété à chaque image");
            CollectionAssert.AreEqual(new[] { SocketEpingle.MessageMauvaisSens }, infos);
            Assert.IsEmpty(scene.Mistakes, "Un conseil, pas une erreur");
        }

        // Itération 9
        [UnityTest]
        public IEnumerator Ep09_EpingleRetireeTropTot_Rappel_SansPenalite()
        {
            scene = new TestScene("epingler", "incision-peau", "ranger");
            var infos = new System.Collections.Generic.List<string>();
            GameEvents.InfoShown += (title, body) => infos.Add(body);
            PinSocket socket = Socket("epingler", out _);
            socket.counter.Target = 2; // 4 pattes en vrai : une seule épingle ne finit pas l'étape
            GameObject pin = NewPin();
            yield return null;

            socket.OnPinPlaced(pin);
            socket.OnPinRemoved(pin);
            Assert.IsEmpty(infos, "Pendant l'étape, on peut replacer son épingle librement");

            socket.OnPinPlaced(pin);
            scene.Scenario.TryCompleteStep("epingler");
            Assert.AreEqual("incision-peau", scene.Scenario.CurrentStep.id);
            socket.OnPinRemoved(pin);
            CollectionAssert.AreEqual(new[] { PinSocket.MessageRetrait }, infos, "Rappel pendant la dissection");
            Assert.IsEmpty(scene.Mistakes, "Un rappel, pas une erreur");

            socket.OnPinPlaced(pin);
            scene.Scenario.TryCompleteStep("incision-peau");
            Assert.AreEqual("ranger", scene.Scenario.CurrentStep.id);
            socket.OnPinRemoved(pin);
            Assert.AreEqual(1, infos.Count, "Au rangement, on retire les épingles sans rappel");
        }
    }
}
