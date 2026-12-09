using System.Collections.Generic;
using Projet.Core;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Fait « respirer » la couleur d'un objet tant que son étape est en cours :
    /// le joueur voit tout de suite quoi utiliser (gants, épingles, scalpel, rabats...).
    /// </summary>
    public class StepHighlight : MonoBehaviour
    {
        [Tooltip("Étapes pendant lesquelles l'objet est mis en évidence.")]
        public List<string> stepIds = new List<string>();
        public Color highlightColor = new Color(1f, 0.85f, 0.2f);
        [Tooltip("Pulsations par seconde.")]
        public float speed = 1.5f;

        public bool IsHighlighted { get; private set; }

        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private MaterialPropertyBlock emptyBlock;
        private Color[] baseColors;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                baseColors[i] = renderers[i].sharedMaterial != null ? renderers[i].sharedMaterial.color : Color.white;
            block = new MaterialPropertyBlock();
            emptyBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            GameEvents.StepStarted += OnStepStarted;
            GameEvents.StepCompleted += OnStepCompleted;
            if (ScenarioManager.Instance != null && ScenarioManager.Instance.CurrentStep != null)
                SetHighlighted(stepIds.Contains(ScenarioManager.Instance.CurrentStep.id));
        }

        private void OnDisable()
        {
            GameEvents.StepStarted -= OnStepStarted;
            GameEvents.StepCompleted -= OnStepCompleted;
            SetHighlighted(false);
        }

        private void OnStepStarted(int index, ScenarioStep step) => SetHighlighted(stepIds.Contains(step.id));
        private void OnStepCompleted(int index, ScenarioStep step) { if (stepIds.Contains(step.id)) SetHighlighted(false); }

        public void SetHighlighted(bool value)
        {
            if (ScenarioManager.InExam) value = false; // en examen, aucune aide visuelle
            IsHighlighted = value;
            if (!value && renderers != null)
                foreach (Renderer r in renderers) r.SetPropertyBlock(emptyBlock);
        }

        private void Update()
        {
            if (!IsHighlighted) return;
            float t = 0.5f + 0.5f * Mathf.Sin(Time.time * speed * Mathf.PI * 2f);
            for (int i = 0; i < renderers.Length; i++)
            {
                Color c = Color.Lerp(baseColors[i], highlightColor, t * 0.7f);
                block.SetColor("_BaseColor", c);
                block.SetColor("_Color", c);
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
