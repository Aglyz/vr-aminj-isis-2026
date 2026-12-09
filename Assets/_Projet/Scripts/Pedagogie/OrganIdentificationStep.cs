using System.Collections.Generic;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Étape « identifier les organes » : validée quand chaque organe de la liste a été identifié
    /// (sélectionné) pendant cette étape. Les doublons de nom comptent une seule fois.
    /// Pendant l'étape, les organes restant à identifier sont en bleu (sauf en examen).
    /// </summary>
    public class OrganIdentificationStep : MonoBehaviour
    {
        [SerializeField] private string stepId = "identifier";
        [Tooltip("Noms des organes à identifier (doivent correspondre à OrganInfo.organName).")]
        [SerializeField] private List<string> requiredOrgans = new List<string> { "Cœur", "Foie", "Poumons", "Estomac", "Intestin" };

        private readonly HashSet<string> found = new HashSet<string>();

        public int FoundCount => found.Count;
        public int RequiredCount => requiredOrgans.Count;
        public string StepId { get => stepId; set => stepId = value; }
        public List<string> RequiredOrgans => requiredOrgans;

        private void OnEnable()
        {
            OrganInfo.Identified += OnIdentified;
            Core.GameEvents.StepStarted += OnStepStarted;
            Core.GameEvents.StepCompleted += OnStepCompleted;
        }

        private void OnDisable()
        {
            OrganInfo.Identified -= OnIdentified;
            Core.GameEvents.StepStarted -= OnStepStarted;
            Core.GameEvents.StepCompleted -= OnStepCompleted;
        }

        private void OnStepStarted(int index, ScenarioStep step)
        {
            if (step == null || step.id != stepId) return;
            bool aide = !ScenarioManager.InExam;
            foreach (OrganInfo organ in FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                organ.SetAIdentifier(aide && requiredOrgans.Contains(organ.organName) && !found.Contains(organ.organName));
        }

        private void OnStepCompleted(int index, ScenarioStep step)
        {
            if (step == null || step.id != stepId) return;
            foreach (OrganInfo organ in FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                organ.SetAIdentifier(false);
        }

        private void OnIdentified(OrganInfo organ)
        {
            ScenarioManager manager = ScenarioManager.Instance;
            if (manager == null || !manager.IsCurrent(stepId)) return;
            if (!requiredOrgans.Contains(organ.organName)) return;
            if (!found.Add(organ.organName)) return;
            foreach (OrganInfo same in FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (same.organName == organ.organName) same.SetAIdentifier(false); // les deux poumons ensemble

            if (found.Count >= requiredOrgans.Count)
                manager.TryCompleteStep(stepId);
            else
                Core.GameEvents.RaiseInfo($"{organ.organName} identifié", $"{found.Count} / {requiredOrgans.Count} organes");
        }
    }
}
