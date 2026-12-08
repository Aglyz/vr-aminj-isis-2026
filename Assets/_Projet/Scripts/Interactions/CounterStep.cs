using Projet.Core;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.Events;

namespace Projet.Interactions
{
    /// <summary>
    /// Valide une étape quand une action a été faite N fois (4 épingles posées, 2 rabats ouverts...).
    /// Les actions faites en avance sont gardées : l'étape se valide dès qu'elle commence.
    /// </summary>
    public class CounterStep : MonoBehaviour
    {
        [SerializeField] private string stepId;
        [SerializeField] private int target = 4;

        [Tooltip("Si rempli, faire l'action avant que l'étape commence compte comme une erreur (avec ce message). L'action reste comptée.")]
        [TextArea(1, 3)]
        [SerializeField] private string earlyMistakeMessage;

        public UnityEvent onTargetReached = new UnityEvent();

        public int Count { get; private set; }
        public int Target { get => target; set => target = value; }
        public string StepId { get => stepId; set => stepId = value; }
        public string EarlyMistakeMessage { get => earlyMistakeMessage; set => earlyMistakeMessage = value; }

        private void OnEnable() => GameEvents.StepStarted += OnStepStarted;
        private void OnDisable() => GameEvents.StepStarted -= OnStepStarted;

        public void Increment()
        {
            Count++;
            ScenarioManager manager = ScenarioManager.Instance;
            if (!string.IsNullOrEmpty(earlyMistakeMessage) && manager != null && manager.IsAhead(stepId))
                manager.RegisterMistake(earlyMistakeMessage);
            TryComplete();
        }

        public void Decrement()
        {
            Count = Mathf.Max(0, Count - 1);
        }

        private void OnStepStarted(int index, ScenarioStep step)
        {
            if (step.id == stepId) TryComplete();
        }

        private void TryComplete()
        {
            if (Count < target || !ScenarioManager.IsCurrentStep(stepId)) return;
            onTargetReached?.Invoke();
            ScenarioManager.Instance.TryCompleteStep(stepId);
        }
    }
}
