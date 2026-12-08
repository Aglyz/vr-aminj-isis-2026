using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Core
{
    /// <summary>Cache cet objet quand une étape donnée est validée (ex. le coin tutoriel après le tutoriel).</summary>
    public class HideAfterStep : MonoBehaviour
    {
        public string stepId;

        private void Awake() => GameEvents.StepCompleted += OnStepCompleted;
        private void OnDestroy() => GameEvents.StepCompleted -= OnStepCompleted;

        private void OnStepCompleted(int index, ScenarioStep step)
        {
            if (step.id == stepId && this != null) gameObject.SetActive(false);
        }
    }
}
