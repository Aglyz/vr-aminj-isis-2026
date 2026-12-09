using System.Collections;
using Projet.Core;
using Projet.Pedagogie;
using TMPro;
using UnityEngine;

namespace Projet.UI
{
    /// <summary>
    /// Panneau de consignes en World Space (Canvas en mode "World Space", conseillé en VR).
    /// Affiche la consigne de l'étape, la remédiation en cas d'erreur, puis le bilan final.
    /// </summary>
    public class InstructionPanel : MonoBehaviour
    {
        public TMP_Text titleText;
        public TMP_Text instructionText;
        public TMP_Text feedbackText;
        public TMP_Text progressText;

        [Tooltip("Optionnel : pour afficher le score en fin de scénario.")]
        public EvaluationManager evaluation;

        [SerializeField] private Color errorColor = new Color(1f, 0.45f, 0.35f);
        [SerializeField] private Color successColor = new Color(0.45f, 1f, 0.55f);
        [SerializeField] private Color infoColor = Color.white;
        [Tooltip("Durée d'affichage d'une réussite ou d'une information (s).")]
        public float feedbackDuration = 4f;
        [Tooltip("Durée d'affichage d'une erreur (s) : plus longue, le joueur doit avoir le temps de lire la remédiation.")]
        public float errorDuration = 8f;

        private Coroutine feedbackRoutine;
        private string lastSuccess;

        /// <summary>Anecdote « Le savais-tu ? » affichée à la fin de la dernière partie.</summary>
        public string LastFact { get; private set; }

        private void OnEnable()
        {
            GameEvents.StepStarted += OnStepStarted;
            GameEvents.StepCompleted += OnStepCompleted;
            GameEvents.MistakeMade += OnMistake;
            GameEvents.ScenarioCompleted += OnScenarioCompleted;
            GameEvents.InfoShown += OnInfo;
        }

        private void OnDisable()
        {
            GameEvents.StepStarted -= OnStepStarted;
            GameEvents.StepCompleted -= OnStepCompleted;
            GameEvents.MistakeMade -= OnMistake;
            GameEvents.ScenarioCompleted -= OnScenarioCompleted;
            GameEvents.InfoShown -= OnInfo;
        }

        private void OnStepStarted(int index, ScenarioStep step)
        {
            SetText(titleText, step.title);
            SetText(instructionText, step.instruction);
            if (progressText != null && ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.GetProgress(index, out bool tutorial, out int number, out int total);
                progressText.text = $"{(ScenarioManager.InExam ? "Examen – " : "")}{(tutorial ? "Tutoriel" : "Étape")} {number} / {total}";
            }
        }

        private void OnStepCompleted(int index, ScenarioStep step)
        {
            lastSuccess = step.SuccessText;
            ShowFeedback(lastSuccess, successColor);
        }

        private void OnMistake(string remediation) => ShowFeedback(remediation, errorColor, errorDuration);

        private void OnInfo(string title, string body) => ShowFeedback($"<b>{title}</b>\n{body}", infoColor);

        private void OnScenarioCompleted()
        {
            SetText(titleText, evaluation != null && evaluation.Passed ? "Dissection réussie !" : "Dissection terminée");
            SetText(instructionText, evaluation != null ? evaluation.GetSummary() : "Bravo, tu as terminé !");
            SetText(progressText, "Appuie sur « Recommencer » pour rejouer");
            // Reste affiché jusqu'à la partie suivante : on a le temps de le lire.
            LastFact = LeSavaisTu.Suivant();
            ShowFeedback($"{lastSuccess}\n<b>Le savais-tu ?</b> {LastFact}", infoColor, float.PositiveInfinity);
        }

        private void ShowFeedback(string message, Color color) => ShowFeedback(message, color, feedbackDuration);

        private void ShowFeedback(string message, Color color, float duration)
        {
            if (feedbackText == null) return;
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = StartCoroutine(FeedbackRoutine(message, color, duration));
        }

        private IEnumerator FeedbackRoutine(string message, Color color, float duration)
        {
            feedbackText.text = message;
            feedbackText.color = color;
            if (float.IsPositiveInfinity(duration)) yield break;
            yield return new WaitForSeconds(duration);
            feedbackText.text = string.Empty;
            feedbackRoutine = null;
        }

        private static void SetText(TMP_Text target, string value)
        {
            if (target != null) target.text = value;
        }
    }
}
