using System.Collections.Generic;
using Projet.Core;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Tests
{
    /// <summary>Petite scène de test : un ScenarioManager, un EvaluationManager et un journal des événements.</summary>
    public class TestScene
    {
        public ScenarioManager Scenario;
        public EvaluationManager Evaluation;
        public readonly List<string> Mistakes = new List<string>();
        public readonly List<string> Completed = new List<string>();
        public bool ScenarioFinished;

        private readonly List<GameObject> created = new List<GameObject>();

        /// <summary>Crée les managers. Le scénario démarre à la frame suivante (Start).</summary>
        public TestScene(params string[] stepIds)
        {
            GameEvents.ClearAllListeners();
            OrganInfo.ClearListeners();
            BonusPetri.ClearListeners();
            ZoneExamen.ClearListeners();
            ScenarioManager.ExamModeNextRun = false;

            GameObject managers = Create("Managers");
            Scenario = managers.AddComponent<ScenarioManager>();
            Evaluation = managers.AddComponent<EvaluationManager>();
            foreach (string id in stepIds)
                Scenario.Steps.Add(new ScenarioStep { id = id, title = id, instruction = id, hint = $"aide-{id}", points = 10 });

            GameEvents.MistakeMade += m => Mistakes.Add(m);
            GameEvents.StepCompleted += (i, s) => Completed.Add(s.id);
            GameEvents.ScenarioCompleted += () => ScenarioFinished = true;
        }

        public GameObject Create(string name)
        {
            var go = new GameObject(name);
            created.Add(go);
            return go;
        }

        public void Dispose()
        {
            foreach (GameObject go in created)
                if (go != null) Object.DestroyImmediate(go);
            GameEvents.ClearAllListeners();
            OrganInfo.ClearListeners();
            BonusPetri.ClearListeners();
            ZoneExamen.ClearListeners();
            ScenarioManager.ExamModeNextRun = false;
        }
    }
}
