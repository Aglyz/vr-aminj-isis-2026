using UnityEngine;

namespace Projet.Core
{
    /// <summary>
    /// Pose que prend la main virtuelle quand elle tient cet objet : la main ne se ferme plus en poing
    /// à travers l'outil, elle le tient comme il se tient en vrai (scalpel en crayon, pince en pincée…).
    /// Tant que l'objet est tenu, la pose remplace les boutons de la manette.
    /// </summary>
    public class PoseDeMain : MonoBehaviour
    {
        [Tooltip("Fermeture du majeur, de l'annulaire et de l'auriculaire (0 = ouverts, 1 = poing).")]
        [Range(0f, 1f)] public float grip = 0.9f;
        [Tooltip("Fermeture de l'index.")]
        [Range(0f, 1f)] public float index = 0.9f;
        [Tooltip("Fermeture du pouce.")]
        [Range(0f, 1f)] public float pouce = 0.7f;

        public void Regler(float grip, float index, float pouce)
        {
            this.grip = grip;
            this.index = index;
            this.pouce = pouce;
        }
    }
}
