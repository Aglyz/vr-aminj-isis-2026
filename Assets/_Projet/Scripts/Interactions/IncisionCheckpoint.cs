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

        private Renderer cachedRenderer;

        private void Awake()
        {
            cachedRenderer = GetComponent<Renderer>();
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
