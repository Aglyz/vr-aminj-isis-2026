using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// La bague « coupe ici » d'un organe bat doucement (grossit et rétrécit) quand on a le droit de couper
    /// (étape de découpe atteinte, organe encore attaché), pour attirer l'œil. Immobile sinon.
    /// À mettre sur le point d'attache (PointSection).
    /// </summary>
    public class PulsationRepere : MonoBehaviour
    {
        public OrganeDetachable organe;
        [Tooltip("Amplitude du battement (0.15 = +15 %).")]
        public float amplitude = 0.15f;
        [Tooltip("Battements par seconde.")]
        public float frequence = 1.2f;

        public bool Bat { get; private set; }

        private Vector3 taille;

        private void Awake() => taille = transform.localScale;

        private void Update()
        {
            Bat = organe != null && !organe.EstDetache && organe.PeutEtreCoupe;
            float f = Bat ? 1f + amplitude * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * frequence * Time.time)) : 1f;
            transform.localScale = taille * f;
        }

        private void OnDisable()
        {
            Bat = false;
            transform.localScale = taille;
        }
    }
}
