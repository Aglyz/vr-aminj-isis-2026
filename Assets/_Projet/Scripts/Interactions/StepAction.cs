using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// À mettre sur un objet interactif. Relie une interaction XR à une étape du scénario.
    ///
    /// Branchement sans code, dans l'Inspector de l'objet XR (XR Grab Interactable,
    /// XR Simple Interactable, XR Socket Interactor...) :
    ///   Interactable Events > Select Entered (ou Activated) > + > glisser cet objet > StepAction.Validate
    /// </summary>
    public class StepAction : MonoBehaviour
    {
        [Tooltip("Identifiant de l'étape que cette action valide (doit correspondre à ScenarioStep.id).")]
        [SerializeField] private string stepId;

        [Tooltip("Si coché, faire cette action au mauvais moment compte comme une erreur.")]
        [SerializeField] private bool wrongTimingIsMistake = true;

        [Tooltip("Message d'erreur spécifique (sinon : remédiation de l'étape en cours).")]
        [TextArea(1, 3)]
        [SerializeField] private string mistakeMessage;

        [Tooltip("Si coché, Validate() est appelé automatiquement quand l'objet est saisi (XR Grab / Simple Interactable).")]
        [SerializeField] private bool validateOnSelect;

        public string StepId { get => stepId; set => stepId = value; }
        public bool ValidateOnSelect { get => validateOnSelect; set => validateOnSelect = value; }

        private void Start()
        {
            if (validateOnSelect) XRBindings.BindSelect(gameObject, _ => Validate());
        }

        /// <summary>Valide l'étape si c'est la bonne, sinon signale une erreur.</summary>
        public void Validate()
        {
            ScenarioManager manager = ScenarioManager.Instance;
            if (manager == null || !manager.IsRunning) return;

            if (manager.CurrentStep.id == stepId)
            {
                manager.TryCompleteStep(stepId);
            }
            else if (wrongTimingIsMistake)
            {
                manager.RegisterMistake(mistakeMessage);
            }
        }

        /// <summary>Signale toujours une erreur (pour un objet qu'il ne faut pas utiliser).</summary>
        public void Mistake()
        {
            if (ScenarioManager.Instance != null) ScenarioManager.Instance.RegisterMistake(mistakeMessage);
        }
    }
}
