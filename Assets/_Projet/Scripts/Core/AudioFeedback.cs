using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Core
{
    /// <summary>
    /// Joue un son de réussite, d'erreur et de fin. Mettre sur un objet avec une AudioSource
    /// (Spatial Blend à 0 pour un son "interface", à 1 pour un son placé dans la scène).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioFeedback : MonoBehaviour
    {
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip mistakeClip;
        [SerializeField] private AudioClip completedClip;

        private AudioSource source;

        private void Awake() => source = GetComponent<AudioSource>();

        private void OnEnable()
        {
            GameEvents.StepCompleted += OnStepCompleted;
            GameEvents.MistakeMade += OnMistake;
            GameEvents.ScenarioCompleted += OnCompleted;
        }

        private void OnDisable()
        {
            GameEvents.StepCompleted -= OnStepCompleted;
            GameEvents.MistakeMade -= OnMistake;
            GameEvents.ScenarioCompleted -= OnCompleted;
        }

        private void OnStepCompleted(int index, ScenarioStep step) => Play(successClip);
        private void OnMistake(string _) => Play(mistakeClip);
        private void OnCompleted() => Play(completedClip);

        private void Play(AudioClip clip)
        {
            if (clip != null) source.PlayOneShot(clip);
        }
    }
}
