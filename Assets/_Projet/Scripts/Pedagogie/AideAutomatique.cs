using Projet.Core;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Si le joueur reste bloqué sur une étape (aucune réussite ni erreur depuis un moment),
    /// l'aide de l'étape s'affiche toute seule, sans pénalité. Rien en mode examen.
    /// </summary>
    public class AideAutomatique : MonoBehaviour
    {
        public const string Title = "Besoin d'aide ?";

        [Tooltip("Secondes sans progrès avant d'afficher l'aide.")]
        public float delay = 20f;
        [Tooltip("Secondes entre deux rappels si le joueur reste bloqué.")]
        public float repeatDelay = 30f;

        /// <summary>Nombre d'aides affichées depuis le début de la partie.</summary>
        public int HintsShown { get; private set; }

        private float nextHintTime = float.PositiveInfinity;

        private void OnEnable()
        {
            GameEvents.StepStarted += OnStepStarted;
            GameEvents.MistakeMade += OnMistake;
            GameEvents.ScenarioCompleted += OnScenarioCompleted;
            GameEvents.ScenarioStarted += OnScenarioStarted;
        }

        private void OnDisable()
        {
            GameEvents.StepStarted -= OnStepStarted;
            GameEvents.MistakeMade -= OnMistake;
            GameEvents.ScenarioCompleted -= OnScenarioCompleted;
            GameEvents.ScenarioStarted -= OnScenarioStarted;
        }

        private void OnScenarioStarted() => HintsShown = 0;
        private void OnStepStarted(int index, ScenarioStep step) => nextHintTime = Time.time + delay;
        private void OnMistake(string _) => nextHintTime = Time.time + delay; // l'erreur affiche déjà la remédiation
        private void OnScenarioCompleted() => nextHintTime = float.PositiveInfinity;

        private void Update()
        {
            if (Time.time < nextHintTime) return;
            ScenarioManager manager = ScenarioManager.Instance;
            ScenarioStep step = manager != null ? manager.CurrentStep : null;
            if (step == null || manager.ExamMode || string.IsNullOrEmpty(step.hint))
            {
                nextHintTime = float.PositiveInfinity;
                return;
            }
            HintsShown++;
            GameEvents.RaiseInfo(Title, step.hint);
            nextHintTime = Time.time + repeatDelay;
        }
    }
}
