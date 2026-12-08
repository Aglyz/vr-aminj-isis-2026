using System.Collections.Generic;
using Projet.Core;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Enchaîne les étapes du serious game dans l'ordre.
    /// Mettre un seul ScenarioManager dans la scène et remplir la liste "steps" dans l'Inspector.
    /// Les objets interactifs valident les étapes via le composant StepAction.
    /// </summary>
    public class ScenarioManager : MonoBehaviour
    {
        public static ScenarioManager Instance { get; private set; }

        [SerializeField] private List<ScenarioStep> steps = new List<ScenarioStep>();
        [SerializeField] private bool startOnPlay = true;

        [Tooltip("Message par défaut si l'étape courante n'a pas de remédiation.")]
        [SerializeField] private string defaultHint = "Ce n'est pas la bonne action. Relis la consigne.";

        private int currentIndex = -1;

        public ScenarioStep CurrentStep =>
            currentIndex >= 0 && currentIndex < steps.Count ? steps[currentIndex] : null;
        public int CurrentIndex => currentIndex;
        public int StepCount => steps.Count;
        public bool IsRunning => CurrentStep != null;
        public bool IsFinished => steps.Count > 0 && currentIndex >= steps.Count;

        /// <summary>Liste des étapes (modifiable par l'outil de génération de scène et les tests).</summary>
        public List<ScenarioStep> Steps => steps;

        /// <summary>Vrai si l'étape en cours porte cet identifiant.</summary>
        public bool IsCurrent(string stepId) => CurrentStep != null && CurrentStep.id == stepId;

        /// <summary>Raccourci : vrai si un ScenarioManager existe et que l'étape en cours porte cet identifiant.</summary>
        public static bool IsCurrentStep(string stepId) => Instance != null && Instance.IsCurrent(stepId);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Plusieurs ScenarioManager dans la scène : un seul est conservé.");
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (startOnPlay) StartScenario();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Lance (ou relance) le scénario depuis la première étape.</summary>
        public void StartScenario()
        {
            currentIndex = -1;
            GameEvents.RaiseScenarioStarted();
            GoToNextStep();
        }

        /// <summary>
        /// Tente de valider l'étape portant cet identifiant.
        /// Si ce n'est pas l'étape en cours, compte une erreur et affiche la remédiation.
        /// </summary>
        public bool TryCompleteStep(string stepId)
        {
            ScenarioStep step = CurrentStep;
            if (step == null) return false;

            if (step.id != stepId)
            {
                RegisterMistake(null);
                return false;
            }

            step.onComplete?.Invoke();
            GameEvents.RaiseStepCompleted(currentIndex, step);
            GoToNextStep();
            return true;
        }

        /// <summary>Valide l'étape en cours quelle qu'elle soit (bouton "Suivant", debug...).</summary>
        public void CompleteCurrentStep()
        {
            if (CurrentStep != null) TryCompleteStep(CurrentStep.id);
        }

        /// <summary>Signale une erreur. Sans message, utilise la remédiation de l'étape en cours.</summary>
        public void RegisterMistake(string customMessage)
        {
            string message = customMessage;
            if (string.IsNullOrEmpty(message))
                message = CurrentStep != null && !string.IsNullOrEmpty(CurrentStep.hint) ? CurrentStep.hint : defaultHint;
            GameEvents.RaiseMistake(message);
        }

        private void GoToNextStep()
        {
            currentIndex++;
            if (currentIndex >= steps.Count)
            {
                currentIndex = steps.Count;
                GameEvents.RaiseScenarioCompleted();
                return;
            }

            ScenarioStep step = steps[currentIndex];
            step.onStart?.Invoke();
            GameEvents.RaiseStepStarted(currentIndex, step);
        }
    }
}
