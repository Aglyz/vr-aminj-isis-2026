using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Interactions
{
    /// <summary>
    /// Télékinésie : viser un objet au rayon et serrer le grip le fait venir dans la main,
    /// au lieu de le laisser au bout du rayon. Pour les instruments, les épingles, les gants
    /// et les organes une fois détachés. La grenouille, elle, ne vole pas.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Telekinesie : MonoBehaviour
    {
        [Tooltip("Au-delà de cette distance entre la main et l'objet (m), la saisie est une saisie à distance.")]
        public float distanceTelekinesie = 0.3f;

        private XRGrabInteractable grab;

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            MettreAJour();
        }

        /// <summary>Vrai si l'objet peut être attiré à la main maintenant (un organe encore attaché ne vole pas).</summary>
        public bool Attirable
        {
            get
            {
                var organe = GetComponent<OrganeDetachable>();
                return organe == null || organe.EstDetache;
            }
        }

        /// <summary>Applique le mode de saisie à distance : vers la main si attirable, sinon il reste où il est.</summary>
        public void MettreAJour()
        {
            if (grab == null) grab = GetComponent<XRGrabInteractable>();
            grab.farAttachMode = Attirable ? InteractableFarAttachMode.Near : InteractableFarAttachMode.Far;
        }
    }
}
