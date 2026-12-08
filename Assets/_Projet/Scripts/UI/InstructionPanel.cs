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
        [SerializeField] private float feedbackDuration = 4f;

        private Coroutine feedbackRoutine;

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

        private void OnStepCompleted(int index, ScenarioStep step) => ShowFeedback(step.SuccessText, successColor);

        private void OnMistake(string remediation) => ShowFeedback(remediation, errorColor);

        private void OnInfo(string title, string body) => ShowFeedback($"<b>{title}</b>\n{body}", infoColor);

        private void OnScenarioCompleted()
        {
            SetText(titleText, evaluation != null && evaluation.Passed ? "Dissection réussie !" : "Dissection terminée");
            SetText(instructionText, evaluation != null ? evaluation.GetSummary() : "Bravo, tu as terminé !");
            SetText(progressText, "Appuie sur « Recommencer » pour rejouer");
        }

        private void ShowFeedback(string message, Color color)
        {
            if (feedbackText == null) return;
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = StartCoroutine(FeedbackRoutine(message, color));
        }

        private IEnumerator FeedbackRoutine(string message, Color color)
        {
            feedbackText.text = message;
            feedbackText.color = color;
            yield return new WaitForSeconds(feedbackDuration);
            feedbackText.text = string.Empty;
            feedbackRoutine = null;
        }

        private static void SetText(TMP_Text target, string value)
        {
            if (target != null) target.text = value;
        }
    }
}
