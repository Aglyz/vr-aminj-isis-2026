using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Objet tenu qui colle à la main : déplacé par la physique (Velocity Tracking, pour ne pas traverser la table),
    /// il était limité par Unity à 7 rad/s de rotation, donc il traînait derrière un poignet qui tourne vite
    /// et « glissait » dans la main. On relève cette limite, et on adoucit la sortie d'un objet coincé
    /// contre la table (il ne saute plus).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TenueStable : MonoBehaviour
    {
        [Tooltip("Vitesse de rotation maximale (rad/s). Unity : 7 par défaut.")]
        public float vitesseRotationMax = 50f;
        [Tooltip("Vitesse maximale pour sortir d'une table (m/s) : un objet enfoncé ne saute plus.")]
        public float vitesseDegagementMax = 1f;

        private void Awake()
        {
            var body = GetComponent<Rigidbody>();
            body.maxAngularVelocity = vitesseRotationMax;
            body.maxDepenetrationVelocity = vitesseDegagementMax;
        }
    }
}
