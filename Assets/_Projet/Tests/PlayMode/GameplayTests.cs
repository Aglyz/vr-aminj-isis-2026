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
    public class GameplayTests
    {
        private TestScene scene;

        [TearDown] public void TearDown() => scene.Dispose();

        // --- Tutoriel ----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Tutoriel_NeCompteNiPointsNiErreurs()
        {
            scene = new TestScene("tuto", "a", "b");
            scene.Scenario.Steps[0].isTutorial = true;
            yield return null;

            scene.Scenario.TryCompleteStep("a");    // erreur pendant le tutoriel : pas de pénalité
            scene.Scenario.TryCompleteStep("tuto"); // pas de points
            Assert.AreEqual(0, scene.Evaluation.Score);
            Assert.AreEqual(0, scene.Evaluation.Mistakes);
            Assert.AreEqual(20, scene.Scenario.MaxScore);

            scene.Scenario.TryCompleteStep("a");
            scene.Scenario.TryCompleteStep("b");
            Assert.AreEqual(20, scene.Evaluation.Score);
            Assert.AreEqual(100f, scene.Evaluation.Percent, 0.01f);
            Assert.AreEqual("Excellent", scene.Evaluation.Grade);
            Assert.AreEqual(3, scene.Evaluation.Stars);
        }

        [UnityTest]
        public IEnumerator Tutoriel_MauvaiseAction_RameneALEntrainementSansGronder()
        {
            scene = new TestScene("tuto", "gants");
            scene.Scenario.Steps[0].isTutorial = true;
            yield return null;

            scene.Scenario.RegisterMistake("Hygiène d'abord : mets tes gants !");
            Assert.AreEqual(1, scene.Mistakes.Count);
            StringAssert.StartsWith("Pas encore ! Termine d'abord l'entraînement.", scene.Mistakes[0]);
            StringAssert.Contains("aide-tuto", scene.Mistakes[0], "Rappelle quoi faire");

            scene.Scenario.TryCompleteStep("tuto");
            scene.Scenario.RegisterMistake("Hygiène d'abord : mets tes gants !");
            Assert.AreEqual("Hygiène d'abord : mets tes gants !", scene.Mistakes[1], "Hors tutoriel : message normal");
        }

        [UnityTest]
        public IEnumerator Debug_SauteJusquALaDecoupe_EtPasPlusLoin()
        {
            scene = new TestScene("tuto", "gants", "epingler", "incision-peau", "rabats");
            scene.Scenario.Steps[0].isTutorial = true;
            var debug = scene.Create("Bouton_Debug").AddComponent<DebugSauterEtapes>();
            yield return null;

            Assert.AreEqual(3, debug.SauterJusquA("incision-peau"));
            Assert.AreEqual("incision-peau", scene.Scenario.CurrentStep.id);
            CollectionAssert.AreEqual(new[] { "tuto", "gants", "epingler" }, scene.Completed);
            Assert.AreEqual(0, debug.SauterJusquA("incision-peau"), "Déjà à la découpe : rien à sauter");
            Assert.AreEqual(0, debug.SauterJusquA("gants"), "Ne revient jamais en arrière");
            debug.EtapeSuivante();
            Assert.AreEqual("rabats", scene.Scenario.CurrentStep.id);
            Assert.IsEmpty(scene.Mistakes, "Sauter n'est pas une erreur");
        }

        [UnityTest]
        public IEnumerator Debug_PlanteLesEpinglesDesEtapesSautees()
        {
            scene = new TestScene("gants", "epingler", "incision-peau", "rabats", "epingler-peau");
            var legs = scene.Create("Compteur_Pattes").AddComponent<CounterStep>();
            legs.StepId = "epingler";
            var skin = scene.Create("Compteur_Peau").AddComponent<CounterStep>();
            skin.StepId = "epingler-peau";
            var legSocket = scene.Create("Emplacement_Patte").AddComponent<PinSocket>();
            legSocket.counter = legs;
            legSocket.transform.position = new Vector3(1f, 2f, 3f);
            var skinSocket = scene.Create("Emplacement_Rabat").AddComponent<PinSocket>();
            skinSocket.counter = skin;
            skinSocket.transform.position = new Vector3(-1f, 2f, 3f);
            GameObject pinA = scene.Create("Epingle_A"); pinA.AddComponent<Pin>();
            GameObject pinB = scene.Create("Epingle_B"); pinB.AddComponent<Pin>();
            var debug = scene.Create("Bouton_Debug").AddComponent<DebugSauterEtapes>();
            yield return null;

            debug.SauterJusquA("incision-peau");
            Assert.IsTrue(pinA.transform.position == legSocket.transform.position || pinB.transform.position == legSocket.transform.position,
                "Une épingle est plantée dans la patte après le saut");
            Assert.IsFalse(pinA.transform.position == skinSocket.transform.position || pinB.transform.position == skinSocket.transform.position,
                "Pas d'épingle sur la peau : cette étape n'est pas encore passée");
            Assert.IsEmpty(scene.Mistakes, "Les épingles posées par le debug ne sont pas des erreurs");
        }

        [UnityTest]
        public IEnumerator Progression_TutorielEtDissectionComptesSeparement()
        {
            scene = new TestScene("t1", "t2", "a", "b", "c");
            scene.Scenario.Steps[0].isTutorial = true;
            scene.Scenario.Steps[1].isTutorial = true;
            yield return null;

            scene.Scenario.GetProgress(1, out bool tuto, out int number, out int total);
            Assert.IsTrue(tuto); Assert.AreEqual(2, number); Assert.AreEqual(2, total);
            scene.Scenario.GetProgress(3, out tuto, out number, out total);
            Assert.IsFalse(tuto); Assert.AreEqual(2, number); Assert.AreEqual(3, total);
        }

        [UnityTest]
        public IEnumerator Note_AvecErreurs_MentionAdaptee()
        {
            scene = new TestScene("a", "b");
            yield return null;
            scene.Scenario.TryCompleteStep("a");
            for (int i = 0; i < 3; i++) scene.Scenario.TryCompleteStep("x"); // 3 erreurs : -6
            scene.Scenario.TryCompleteStep("b");
            Assert.AreEqual(14, scene.Evaluation.Score);
            Assert.AreEqual("À revoir", scene.Evaluation.Grade); // 70 %
            Assert.IsFalse(scene.Evaluation.Passed);
        }

        [UnityTest]
        public IEnumerator CoinTutoriel_DisparaitALaFinDuTutoriel()
        {
            scene = new TestScene("tuto", "a");
            GameObject corner = scene.Create("Coin");
            corner.AddComponent<HideAfterStep>().stepId = "tuto";
            yield return null;
            Assert.IsTrue(corner.activeSelf);
            scene.Scenario.TryCompleteStep("tuto");
            Assert.IsFalse(corner.activeSelf);
        }

        [UnityTest]
        public IEnumerator BoutonRecommencer_ApparaitSeulementALaFin()
        {
            scene = new TestScene("a");
            GameObject button = scene.Create("Bouton");
            var show = scene.Create("Fin").AddComponent<ShowWhenFinished>();
            show.target = button;
            // Awake a déjà tourné avant l'assignation : on rejoue la logique comme dans la scène générée
            button.SetActive(false);
            yield return null;
            Assert.IsFalse(button.activeSelf);
            scene.Scenario.TryCompleteStep("a");
            Assert.IsTrue(button.activeSelf);
        }

        // --- Guidage ----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator MiseEnEvidence_SeulementPendantSonEtape()
        {
            scene = new TestScene("gants", "epingler");
            var gloves = scene.Create("Gants").AddComponent<StepHighlight>();
            gloves.stepIds.Add("gants");
            var pin = scene.Create("Epingle").AddComponent<StepHighlight>();
            pin.stepIds.Add("epingler");
            yield return null;

            Assert.IsTrue(gloves.IsHighlighted);
            Assert.IsFalse(pin.IsHighlighted);
            scene.Scenario.TryCompleteStep("gants");
            Assert.IsFalse(gloves.IsHighlighted);
            Assert.IsTrue(pin.IsHighlighted);
        }

        [UnityTest]
        public IEnumerator Incision_LeProchainPointPulse_EtChaqueCoupeFaitUnSon()
        {
            scene = new TestScene("avant", "incision");
            GameObject root = scene.Create("Ligne");
            var points = new IncisionCheckpoint[3];
            for (int i = 0; i < 3; i++)
            {
                var p = new GameObject($"P{i}");
                p.transform.SetParent(root.transform);
                p.AddComponent<SphereCollider>().isTrigger = true;
                points[i] = p.AddComponent<IncisionCheckpoint>();
            }
            var path = root.AddComponent<IncisionPath>();
            path.StepId = "incision";
            yield return null;

            Assert.IsFalse(points[0].IsNextTarget, "Rien ne pulse avant l'étape d'incision");
            scene.Scenario.TryCompleteStep("avant");
            Assert.IsTrue(points[0].IsNextTarget);
            path.Touch(0);
            Assert.IsFalse(points[0].IsNextTarget);
            Assert.IsTrue(points[1].IsNextTarget);
            path.Touch(1);
            path.Touch(2);
            Assert.IsFalse(points[2].IsNextTarget, "Plus rien ne pulse une fois l'incision finie");
        }

        // --- Vibrations -------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Vibrations_SurReussiteEtErreur()
        {
            scene = new TestScene("a", "b");
            var haptics = scene.Create("Haptics").AddComponent<Haptics>();
            scene.Create("Manette").AddComponent<HapticImpulsePlayer>();
            yield return null;

            scene.Scenario.TryCompleteStep("a");
            Assert.AreEqual(1, haptics.LastPulseCount, "Une manette a vibré à la réussite");
            haptics.LastPulseCountReset();
            scene.Scenario.TryCompleteStep("x");
            Assert.AreEqual(1, haptics.LastPulseCount, "Une manette a vibré à l'erreur");
        }

        // --- Sons -------------------------------------------------------------------------

        [Test]
        public void SonsGeneres_ValidesEtSansSaturation()
        {
            scene = new TestScene();
            AssertSound(ProceduralAudio.CutSamples(1), 0.2f, 0.4f, "découpe");
            AssertSound(ProceduralAudio.PeelSamples(7), 0.4f, 0.7f, "rabat");
            AssertSound(ProceduralAudio.SuccessSamples(), 0.2f, 1f, "réussite");
            AssertSound(ProceduralAudio.MistakeSamples(), 0.2f, 1f, "erreur");
            AssertSound(ProceduralAudio.CompleteSamples(), 0.5f, 2f, "fin");
            float[] music = ProceduralAudio.MusicSamples();
            AssertSound(music, ProceduralAudio.MusicLength - 0.01f, ProceduralAudio.MusicLength + 0.01f, "musique");
            // Boucle sans clic : début et fin de la musique proches de zéro
            Assert.Less(Mathf.Abs(music[0]), 0.05f, "début de boucle");
            Assert.Less(Mathf.Abs(music[music.Length - 1]), 0.05f, "fin de boucle");
            CollectionAssert.AreNotEqual(ProceduralAudio.CutSamples(1), ProceduralAudio.CutSamples(2), "les découpes varient");
        }

        private static void AssertSound(float[] samples, float minSeconds, float maxSeconds, string label)
        {
            float seconds = samples.Length / (float)ProceduralAudio.SampleRate;
            Assert.GreaterOrEqual(seconds, minSeconds, $"{label} : durée");
            Assert.LessOrEqual(seconds, maxSeconds, $"{label} : durée");
            float peak = 0f;
            foreach (float v in samples)
            {
                Assert.IsFalse(float.IsNaN(v), $"{label} : NaN");
                peak = Mathf.Max(peak, Mathf.Abs(v));
            }
            Assert.LessOrEqual(peak, 1f, $"{label} : saturation");
            Assert.Greater(peak, 0.1f, $"{label} : silence");
        }
    }
}
