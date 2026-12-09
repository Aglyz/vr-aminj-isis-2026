using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Objet indispensable (cube du tutoriel, gants, épingles, instruments) : s'il est perdu
    /// (tombé par terre, à travers le sol, ou lancé trop loin) et que personne ne le tient,
    /// il revient à sa place de départ au bout de quelques secondes.
    /// </summary>
    public class Reapparition : MonoBehaviour
    {
        [Tooltip("En dessous de cette hauteur (m), l'objet est considéré comme tombé.")]
        public float minHeight = 0.5f;
        [Tooltip("Au-delà de cette distance de sa place (m), l'objet est considéré comme perdu.")]
        public float maxDistance = 1.5f;
        [Tooltip("Temps (s) avant le retour à sa place.")]
        public float delay = 2f;

        public Vector3 HomePosition { get; private set; }
        public Quaternion HomeRotation { get; private set; }
        public int RespawnCount { get; private set; }

        private Rigidbody body;
        private float lostSince = -1f;

        private void Awake()
        {
            HomePosition = transform.position;
            HomeRotation = transform.rotation;
            body = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            if (XRBindings.IsHeldOrPlaced(gameObject) || !IsLost()) { lostSince = -1f; return; }
            if (lostSince < 0f) lostSince = Time.time;
            else if (Time.time - lostSince >= delay) Respawn();
        }

        /// <summary>Change la place de retour (mode gaucher).</summary>
        public void SetHome(Vector3 position, Quaternion rotation)
        {
            HomePosition = position;
            HomeRotation = rotation;
        }

        public bool IsLost() =>
            transform.position.y < minHeight || Vector3.Distance(transform.position, HomePosition) > maxDistance;

        public void Respawn()
        {
            lostSince = -1f;
            RespawnCount++;
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = HomePosition;
                body.rotation = HomeRotation;
            }
            transform.SetPositionAndRotation(HomePosition, HomeRotation);
        }
    }
}
