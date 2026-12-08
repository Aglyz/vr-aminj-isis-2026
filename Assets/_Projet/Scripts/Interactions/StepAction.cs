using System.Collections;
using Projet.Core;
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
            if (!validateOnSelect) return;
            // Un objet posé dans un emplacement (socket) n'est pas « saisi par le joueur » : on l'ignore.
            XRBindings.BindSelect(gameObject, by => { if (!XRBindings.IsSocket(by)) Validate(); });
            // Gâchette en visant : même effet que le bouton de saisie (un novice essaie souvent la gâchette).
            XRBindings.BindActivate(gameObject, Validate);
        }

        private void OnEnable() => GameEvents.StepStarted += OnStepStarted;
        private void OnDisable() => GameEvents.StepStarted -= OnStepStarted;

        // Le joueur tient déjà l'objet (ou l'emplacement contient déjà le cube) quand l'étape commence :
        // l'étape se valide sans lui demander de lâcher et reprendre.
        private void OnStepStarted(int index, ScenarioStep step)
        {
            if (!validateOnSelect || step == null || step.id != stepId || !isActiveAndEnabled) return;
            StartCoroutine(ValidateIfAlreadySelected());
        }

        private IEnumerator ValidateIfAlreadySelected()
        {
            yield return null; // une frame : laisse les autres abonnés (panneau, sons) traiter le début d'étape
            if (ScenarioManager.IsCurrentStep(stepId) && XRBindings.IsSelectedNow(gameObject)) Validate();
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
