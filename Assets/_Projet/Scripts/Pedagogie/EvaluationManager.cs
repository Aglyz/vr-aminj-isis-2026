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

        public int Score { get; private set; }
        public int Mistakes { get; private set; }
        public float ElapsedTime => (finished ? endTime : Time.time) - startTime;

        private float startTime;
        private float endTime;
        private bool finished;

        private void OnEnable()
        {
            GameEvents.ScenarioStarted += OnScenarioStarted;
            GameEvents.StepCompleted += OnStepCompleted;
            GameEvents.MistakeMade += OnMistake;
            GameEvents.ScenarioCompleted += OnScenarioCompleted;
        }

        private void OnDisable()
        {
            GameEvents.ScenarioStarted -= OnScenarioStarted;
            GameEvents.StepCompleted -= OnStepCompleted;
            GameEvents.MistakeMade -= OnMistake;
            GameEvents.ScenarioCompleted -= OnScenarioCompleted;
        }

        private void OnScenarioStarted()
        {
            Score = 0;
            Mistakes = 0;
            finished = false;
            startTime = Time.time;
        }

        private void OnStepCompleted(int index, ScenarioStep step) => Score += step.points;

        private void OnMistake(string _)
        {
            Mistakes++;
            Score = Mathf.Max(0, Score - penaltyPerMistake);
        }

        private void OnScenarioCompleted()
        {
            finished = true;
            endTime = Time.time;
            Debug.Log($"[Evaluation] Score : {Score} | Erreurs : {Mistakes} | Temps : {ElapsedTime:0}s");
        }

        /// <summary>Résumé lisible, utilisé par l'écran de fin.</summary>
        public string GetSummary()
        {
            int minutes = Mathf.FloorToInt(ElapsedTime / 60f);
            int seconds = Mathf.FloorToInt(ElapsedTime % 60f);
            return $"Score : {Score}\nErreurs : {Mistakes}\nTemps : {minutes:00}:{seconds:00}";
        }
    }
}
