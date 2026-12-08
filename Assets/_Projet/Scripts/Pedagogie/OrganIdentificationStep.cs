using System.Collections.Generic;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Étape « identifier les organes » : validée quand chaque organe de la liste a été identifié
    /// (sélectionné) pendant cette étape. Les doublons de nom comptent une seule fois.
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

        private void OnEnable() => OrganInfo.Identified += OnIdentified;
        private void OnDisable() => OrganInfo.Identified -= OnIdentified;

        private void OnIdentified(OrganInfo organ)
        {
            ScenarioManager manager = ScenarioManager.Instance;
            if (manager == null || !manager.IsCurrent(stepId)) return;
            if (!requiredOrgans.Contains(organ.organName)) return;
            if (!found.Add(organ.organName)) return;

            if (found.Count >= requiredOrgans.Count)
                manager.TryCompleteStep(stepId);
            else
                Core.GameEvents.RaiseInfo($"{organ.organName} identifié", $"{found.Count} / {requiredOrgans.Count} organes");
        }
    }
}
