using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Projet.Core;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Projet.Tests
{
    /// <summary>
    /// Itération 19 : joue la VRAIE scène générée (Dissection_Proto.unity) de la première à la dernière étape,
    /// sans erreur, en passant par les composants de jeu (boutons, compteurs, ligne d'incision, rabats, organes,
    /// collecteur). Vérifie qu'aucune étape n'est bloquée et que le bilan est parfait.
    /// Prérequis : régénérer la scène avant de lancer.
    /// </summary>
    public class PartieCompleteTests
    {
        private const string ScenePath = "Assets/_Projet/Scenes/Dissection_Proto.unity";
        private readonly List<string> exceptions = new List<string>();
        private readonly List<string> mistakes = new List<string>();

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception) exceptions.Add(condition);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (ScenarioManager.Instance != null) Object.Destroy(ScenarioManager.Instance.gameObject);
            yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        private static T[] All<T>() where T : Object =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        [UnityTest]
        public IEnumerator Iter19_PartieComplete_SansFaute_DeLaPremiereALaDerniereEtape()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true; // pas de casque : XR peut se plaindre
            GameEvents.ClearAllListeners();
            OrganInfo.ClearListeners();
            BonusPetri.ClearListeners();
            ScenarioManager.ExamModeNextRun = false;
            exceptions.Clear();
            mistakes.Clear();
            Application.logMessageReceived += OnLog;

            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;

            ScenarioManager scenario = ScenarioManager.Instance;
            Assert.IsNotNull(scenario, "ScenarioManager introuvable : régénère la scène");
            var evaluation = Object.FindFirstObjectByType<EvaluationManager>();
            evaluation.recordKey = "Test_Record_PartieComplete"; // ne touche pas au vrai record
            evaluation.ClearRecord();
            var export = Object.FindFirstObjectByType<ExportResultats>();
            string csv = System.IO.Path.Combine(Application.temporaryCachePath, "test_partie_complete.csv");
            if (System.IO.File.Exists(csv)) System.IO.File.Delete(csv);
            if (export != null) export.filePath = csv; // ni le vrai resultats.csv
            GameEvents.MistakeMade += m => mistakes.Add(m);

            try
            {
                StepAction Action(string id) => All<StepAction>().First(a => a.StepId == id);

                // Tutoriel
                Assert.AreEqual("tuto-bouton", scenario.CurrentStep.id);
                Action("tuto-bouton").Validate();
                Assert.AreEqual("tuto-saisir", scenario.CurrentStep.id);
                Action("tuto-saisir").Validate();
                yield return null;

                // Hygiène
                Assert.AreEqual("gants", scenario.CurrentStep.id);
                GameObject glovesOnTable = GameObject.Find("Gants");
                Action("gants").Validate();
                Assert.IsFalse(glovesOnTable != null && glovesOnTable.activeInHierarchy, "Gants enfilés : plus sur la table");

                // Épingles
                Assert.AreEqual("epingler", scenario.CurrentStep.id);
                CounterStep pins = All<CounterStep>().First(c => c.StepId == "epingler");
                for (int i = 0; i < pins.Target; i++) pins.Increment();

                // Incision
                Assert.AreEqual("incision-peau", scenario.CurrentStep.id);
                IncisionPath incision = All<IncisionPath>().Single();
                for (int i = 0; i < incision.CheckpointCount; i++) incision.Touch(i);
                yield return null;

                // Rabats
                Assert.AreEqual("rabats", scenario.CurrentStep.id);
                foreach (FlapOpener flap in All<FlapOpener>()) flap.Open();
                yield return new WaitForSeconds(1.5f);

                // Peau épinglée sur la planche
                Assert.AreEqual("epingler-peau", scenario.CurrentStep.id);
                CounterStep skinPins = All<CounterStep>().First(c => c.StepId == "epingler-peau");
                for (int i = 0; i < skinPins.Target; i++) skinPins.Increment();

                // Organes
                Assert.AreEqual("identifier", scenario.CurrentStep.id);
                foreach (OrganInfo organ in All<OrganInfo>()) organ.Identify();
                yield return null;

                // Rangement
                Assert.AreEqual("ranger", scenario.CurrentStep.id);
                All<DepotCollecteur>().Single().Deposer();
                yield return null;

                Assert.IsTrue(scenario.IsFinished, "Partie terminée");
                CollectionAssert.IsEmpty(mistakes, "Aucune erreur sur un parcours parfait");
                Assert.AreEqual(scenario.MaxScore, evaluation.Score);
                Assert.AreEqual("Excellent", evaluation.Grade);
                StringAssert.Contains("Sans faute", evaluation.GetSummary());
                CollectionAssert.IsEmpty(exceptions, "Aucune exception pendant la partie");
                Assert.IsTrue(System.IO.File.Exists(csv), "Résultats exportés");
                var restart = Object.FindObjectsByType<RestartButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.IsTrue(restart.All(b => b.gameObject.activeInHierarchy), "Boutons de fin affichés");
            }
            finally
            {
                evaluation.ClearRecord();
                if (System.IO.File.Exists(csv)) System.IO.File.Delete(csv);
            }
#else
            Assert.Ignore("Test réservé à l'éditeur");
            yield break;
#endif
        }
    }
}
