using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Un point de la ligne d'incision (petite sphère "Is Trigger").
    /// Prévient son IncisionPath quand la pointe du scalpel le traverse.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class IncisionCheckpoint : MonoBehaviour
    {
        public IncisionPath path;
        public int index;

        [SerializeField] private Color doneColor = new Color(0.3f, 0.9f, 0.4f);

        [SerializeField] private float pulseAmount = 0.35f;

        private Renderer cachedRenderer;
        private Vector3 baseScale;

        /// <summary>Vrai quand c'est le prochain point à toucher : il pulse pour guider le joueur.</summary>
        public bool IsNextTarget { get; set; }

        private void Awake()
        {
            cachedRenderer = GetComponent<Renderer>();
            baseScale = transform.localScale;
        }

        private void Update()
        {
            float factor = IsNextTarget ? 1f + pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : 1f;
            transform.localScale = baseScale * factor;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (path == null) return;
            if (other.GetComponentInParent<ScalpelTip>() == null) return;
            path.Touch(index);
        }

        public void MarkDone()
        {
            if (cachedRenderer != null) cachedRenderer.material.color = doneColor;
        }
    }
}
