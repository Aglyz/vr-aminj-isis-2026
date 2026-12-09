using System.Collections.Generic;
using Projet.Core;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Les organes restent sous la peau tant qu'aucun rabat n'est ouvert : invisibles, et sans collider
    /// (pas de fiche au survol, pas de saisie qui passerait devant les rabats).
    /// Ils apparaissent quand TOUS les rabats sont ouverts (ou, par sécurité, au début de l'étape d'identification).
    /// À mettre sur la grenouille, avec le modèle ouvert et ses rabats.
    /// </summary>
    public class OrganesSousLaPeau : MonoBehaviour
    {
        public Transform openModel;
        public FlapOpener[] flaps;
        public string revealAtStepId = "identifier";

        public bool Revealed { get; private set; }

        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        private readonly List<Collider> hiddenColliders = new List<Collider>();

        private void Start()
        {
            if (openModel != null && !Revealed)
            {
                foreach (OrganInfo organ in openModel.GetComponentsInChildren<OrganInfo>(true)) Hide(organ.gameObject);
                foreach (PointSection point in openModel.GetComponentsInChildren<PointSection>(true)) Hide(point.gameObject);
                foreach (LiaisonOrgane liaison in openModel.GetComponentsInChildren<LiaisonOrgane>(true)) Hide(liaison.gameObject);
            }
            if (flaps != null)
                foreach (FlapOpener flap in flaps)
                    if (flap != null) flap.onOpened.AddListener(RevealIfAllOpen);
        }

        private void OnEnable() => GameEvents.StepStarted += OnStepStarted;
        private void OnDisable() => GameEvents.StepStarted -= OnStepStarted;

        private void OnStepStarted(int index, ScenarioStep step)
        {
            if (step != null && step.id == revealAtStepId) Reveal();
        }

        private void Hide(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                if (c.enabled) { c.enabled = false; hiddenColliders.Add(c); }
        }

        private void RevealIfAllOpen()
        {
            foreach (FlapOpener flap in flaps)
                if (flap != null && !flap.IsOpen) return;
            Reveal();
        }

        /// <summary>Fait apparaître les organes (et leurs points d'attache).</summary>
        public void Reveal()
        {
            if (Revealed) return;
            Revealed = true;
            foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
            foreach (Collider c in hiddenColliders) if (c != null) c.enabled = true;
        }
    }
}
