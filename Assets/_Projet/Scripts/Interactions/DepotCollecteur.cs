using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Ouverture du collecteur OPCT (objets piquants, coupants, tranchants) : y glisser la lame du scalpel
    /// valide l'étape de rangement. Avant cette étape, rien ne se passe (le joueur peut s'en approcher sans erreur).
    /// Le Collider de cet objet doit être en "Is Trigger".
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class DepotCollecteur : MonoBehaviour
    {
        [SerializeField] private string stepId = "ranger";

        public string StepId { get => stepId; set => stepId = value; }

        /// <summary>Vrai une fois la lame déposée.</summary>
        public bool Depose { get; private set; }

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnEnable() => Core.GameEvents.ScenarioStarted += OnScenarioStarted;
        private void OnDisable() => Core.GameEvents.ScenarioStarted -= OnScenarioStarted;
        private void OnScenarioStarted() => Depose = false;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<ScalpelTip>() == null) return;
            Deposer();
        }

        /// <summary>La lame entre dans le collecteur.</summary>
        public void Deposer()
        {
            if (Depose || !ScenarioManager.IsCurrentStep(stepId)) return;
            Depose = true;
            ScenarioManager.Instance.TryCompleteStep(stepId);
        }
    }
}
