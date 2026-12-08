using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Bouton « Hauteur » : monte ou descend le joueur (XR Origin) pour que ses yeux soient à la hauteur prévue
    /// au-dessus de la table. Permet de jouer assis (fauteuil, élève fatigué) ou pour un petit gabarit.
    /// À mettre sur un objet avec un XR Simple Interactable.
    /// </summary>
    public class RecalibrerHauteur : MonoBehaviour
    {
        [Tooltip("Hauteur des yeux visée (m), pour une table à 0,825 m.")]
        public float targetEyeHeight = 1.5f;
        [Tooltip("Racine du joueur à déplacer (vide = racine de la caméra principale).")]
        public Transform origin;
        [Tooltip("Tête du joueur (vide = caméra principale).")]
        public Transform head;

        private void Start() => XRBindings.BindSelect(gameObject, _ => Recalibrer());

        /// <summary>Décale le joueur verticalement pour mettre ses yeux à targetEyeHeight. Retourne le décalage appliqué.</summary>
        public float Recalibrer()
        {
            Transform h = head != null ? head : (Camera.main != null ? Camera.main.transform : null);
            if (h == null) return 0f;
            Transform o = origin != null ? origin : h.root;
            float delta = targetEyeHeight - h.position.y;
            o.position += Vector3.up * delta;
            Core.GameEvents.RaiseInfo("Hauteur ajustée", delta > 0f ? "Tu es remonté au niveau de la table." : "Tu es descendu au niveau de la table.");
            return delta;
        }
    }
}
