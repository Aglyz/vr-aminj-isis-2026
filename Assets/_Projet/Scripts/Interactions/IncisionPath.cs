using System.Collections.Generic;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.Events;

namespace Projet.Interactions
{
    /// <summary>
    /// Incision simulée : la pointe du scalpel doit traverser les points dans l'ordre.
    /// Sauter un point = erreur. Couper avant la bonne étape = erreur.
    /// À la fin, onCompleted (ex. ModelSwap.Swap) puis validation de l'étape.
    /// </summary>
    public class IncisionPath : MonoBehaviour
    {
        [SerializeField] private string stepId = "incision-peau";
        [Tooltip("Points dans l'ordre de coupe. Vide = les IncisionCheckpoint enfants, dans l'ordre de la hiérarchie.")]
        [SerializeField] private List<IncisionCheckpoint> checkpoints = new List<IncisionCheckpoint>();
        [SerializeField] private string skipMessage = "Tu as sauté un point : reprends la ligne dans l'ordre.";
        [SerializeField] private float mistakeCooldown = 1.5f;
        [Tooltip("Son de découpe (vide = son généré). Joué à chaque point coupé.")]
        [SerializeField] private AudioClip cutClip;
        [SerializeField] private float cutVolume = 0.9f;

        public UnityEvent onCompleted = new UnityEvent();

        public int NextIndex { get; private set; }
        public bool IsCompleted { get; private set; }
        public int CheckpointCount => checkpoints.Count;
        public string StepId { get => stepId; set => stepId = value; }

        private float lastMistakeTime = float.NegativeInfinity;

        private void Awake()
        {
            if (checkpoints.Count == 0) checkpoints.AddRange(GetComponentsInChildren<IncisionCheckpoint>());
            for (int i = 0; i < checkpoints.Count; i++)
            {
                checkpoints[i].path = this;
                checkpoints[i].index = i;
            }
        }

        private void OnEnable() => Core.GameEvents.StepStarted += OnStepStarted;
        private void OnDisable() => Core.GameEvents.StepStarted -= OnStepStarted;

        private void OnStepStarted(int index, ScenarioStep step) => UpdateTarget();

        // Seul le prochain point pulse, et seulement pendant l'étape d'incision.
        private void UpdateTarget()
        {
            bool active = ScenarioManager.IsCurrentStep(stepId) && !IsCompleted && !ScenarioManager.InExam;
            for (int i = 0; i < checkpoints.Count; i++)
                checkpoints[i].IsNextTarget = active && i == NextIndex;
        }

        /// <summary>Appelé par un IncisionCheckpoint touché par le scalpel.</summary>
        public void Touch(int index)
        {
            if (IsCompleted || index < NextIndex) return;

            if (!ScenarioManager.IsCurrentStep(stepId))
            {
                Mistake(null);
                return;
            }

            if (index > NextIndex)
            {
                Mistake(skipMessage);
                return;
            }

            checkpoints[index].MarkDone();
            AudioSource.PlayClipAtPoint(cutClip != null ? cutClip : Core.ProceduralAudio.Cut(index), checkpoints[index].transform.position, cutVolume);
            NextIndex++;
            UpdateTarget();

            if (NextIndex >= checkpoints.Count)
            {
                IsCompleted = true;
                UpdateTarget();
                onCompleted?.Invoke();
                ScenarioManager.Instance.TryCompleteStep(stepId);
            }
        }

        private void Mistake(string message)
        {
            // Le scalpel peut toucher plusieurs points d'un coup : une seule erreur par geste.
            if (Time.time - lastMistakeTime < mistakeCooldown) return;
            lastMistakeTime = Time.time;
            if (ScenarioManager.Instance != null) ScenarioManager.Instance.RegisterMistake(message);
        }
    }
}
