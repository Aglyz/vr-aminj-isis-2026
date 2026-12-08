using Projet.Core;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Évaluation du joueur : points, erreurs et temps.
    /// Écoute les GameEvents, aucun lien à faire dans l'Inspector.
    /// </summary>
    public class EvaluationManager : MonoBehaviour
    {
        [Tooltip("Points retirés à chaque erreur.")]
        [SerializeField] private int penaltyPerMistake = 2;

        [Tooltip("Pourcentage des points à atteindre pour réussir.")]
        [SerializeField] private float passPercent = 75f;

        public int Score { get; private set; }
        public int Mistakes { get; private set; }
        public float ElapsedTime => started ? (finished ? endTime : Time.time) - startTime : 0f;
        public bool Finished => finished;

        /// <summary>Score en pourcentage des points possibles (0 à 100).</summary>
        public float Percent
        {
            get
            {
                int max = ScenarioManager.Instance != null ? ScenarioManager.Instance.MaxScore : 0;
                return max > 0 ? 100f * Score / max : 0f;
            }
        }

        public bool Passed => Percent >= passPercent;

        /// <summary>Nombre d'étoiles (0 à 3) selon le pourcentage.</summary>
        public int Stars => Percent >= 90f ? 3 : Percent >= passPercent ? 2 : Percent >= 50f ? 1 : 0;

        /// <summary>Mention affichée en fin de partie.</summary>
        public string Grade => Percent >= 90f ? "Excellent" : Percent >= passPercent ? "Réussi" : Percent >= 50f ? "À revoir" : "Insuffisant";

        private float startTime;
        private float endTime;
        private bool finished;
        private bool started;

        private void OnEnable()
        {
            GameEvents.ScenarioStarted += OnScenarioStarted;
            GameEvents.StepStarted += OnStepStarted;
            GameEvents.StepCompleted += OnStepCompleted;
            GameEvents.MistakeMade += OnMistake;
            GameEvents.ScenarioCompleted += OnScenarioCompleted;
        }

        private void OnDisable()
        {
            GameEvents.ScenarioStarted -= OnScenarioStarted;
            GameEvents.StepStarted -= OnStepStarted;
            GameEvents.StepCompleted -= OnStepCompleted;
            GameEvents.MistakeMade -= OnMistake;
            GameEvents.ScenarioCompleted -= OnScenarioCompleted;
        }

        private void OnScenarioStarted()
        {
            Score = 0;
            Mistakes = 0;
            finished = false;
            started = false;
        }

        // Le chrono démarre à la première étape hors tutoriel.
        private void OnStepStarted(int index, ScenarioStep step)
        {
            if (started || step.isTutorial) return;
            started = true;
            startTime = Time.time;
        }

        private void OnStepCompleted(int index, ScenarioStep step)
        {
            if (!step.isTutorial) Score += step.points;
        }

        private void OnMistake(string _)
        {
            if (ScenarioManager.Instance != null && ScenarioManager.Instance.InTutorial) return; // on a le droit de se tromper en tutoriel
            Mistakes++;
            Score = Mathf.Max(0, Score - penaltyPerMistake);
        }

        private void OnScenarioCompleted()
        {
            finished = true;
            endTime = Time.time;
            Debug.Log($"[Evaluation] Score : {Score} ({Percent:0} %, {Grade}) | Erreurs : {Mistakes} | Temps : {ElapsedTime:0}s");
        }

        /// <summary>Résumé lisible, utilisé par l'écran de fin.</summary>
        public string GetSummary()
        {
            int minutes = Mathf.FloorToInt(ElapsedTime / 60f);
            int seconds = Mathf.FloorToInt(ElapsedTime % 60f);
            string stars = new string('★', Stars) + new string('☆', 3 - Stars);
            return $"{stars}  {Grade}\nScore : {Score} / {(ScenarioManager.Instance != null ? ScenarioManager.Instance.MaxScore : 0)} ({Percent:0} %)\nErreurs : {Mistakes}\nTemps : {minutes:00}:{seconds:00}";
        }
    }
}
