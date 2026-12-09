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

        /// <summary>Couleur d'un point à toucher : jaune (paire jaune/bleu lisible par les daltoniens).</summary>
        public static readonly Color TodoColor = new Color(1f, 0.85f, 0.1f);

        /// <summary>Couleur d'un point validé : bleu.</summary>
        public static readonly Color DoneColor = new Color(0.15f, 0.4f, 1f);

        /// <summary>Taille d'un point validé par rapport à sa taille de départ (repère de forme en plus de la couleur).</summary>
        public const float DoneScale = 0.6f;

        public bool IsDone { get; private set; }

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
            float factor = IsDone ? DoneScale
                : IsNextTarget ? 1f + pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : 1f;
            transform.localScale = baseScale * factor;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (path == null) return;
            if (other.GetComponentInParent<ScalpelTip>() == null) return;
            bool dejaFait = IsDone;
            path.Touch(index);
            if (!dejaFait && IsDone) RetourHaptique.Incision(other.gameObject); // la main sent la peau céder
        }

        public void MarkDone()
        {
            IsDone = true;
            if (cachedRenderer != null) cachedRenderer.material.color = DoneColor;
        }
    }
}
