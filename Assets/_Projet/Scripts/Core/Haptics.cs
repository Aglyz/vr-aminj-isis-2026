using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Core
{
    /// <summary>
    /// Vibrations des manettes : courte et douce pour une étape réussie, longue et forte pour une erreur.
    /// Fonctionne avec les manettes du XR Origin des Starter Assets (composant Haptic Impulse Player).
    /// </summary>
    public class Haptics : MonoBehaviour
    {
        public float successAmplitude = 0.35f;
        public float successDuration = 0.12f;
        public float mistakeAmplitude = 0.8f;
        public float mistakeDuration = 0.35f;

        public int LastPulseCount { get; private set; }

        /// <summary>Remet le compteur à zéro (tests).</summary>
        public void LastPulseCountReset() => LastPulseCount = 0;

        private void OnEnable()
        {
            GameEvents.StepCompleted += OnStepCompleted;
            GameEvents.MistakeMade += OnMistake;
        }

        private void OnDisable()
        {
            GameEvents.StepCompleted -= OnStepCompleted;
            GameEvents.MistakeMade -= OnMistake;
        }

        private void OnStepCompleted(int index, ScenarioStep step) => LastPulseCount = XRBindings.PulseControllers(successAmplitude, successDuration);
        private void OnMistake(string _) => LastPulseCount = XRBindings.PulseControllers(mistakeAmplitude, mistakeDuration);
    }
}
