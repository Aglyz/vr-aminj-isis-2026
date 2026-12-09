using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace Projet.Interactions
{
    /// <summary>
    /// Grenouille tenue d'une main : elle reste à plat, ventre vers le haut, sur sa planche.
    /// On peut la faire glisser et tourner (pour présenter la ligne d'incision sous un meilleur angle)
    /// et la soulever un peu, mais elle ne se retourne plus et ne part pas loin de la planche
    /// pendant que l'autre main coupe.
    /// Transformateur de saisie XRI : posé sur la grenouille, à côté de son XRGrabInteractable.
    /// </summary>
    public class GrenouilleAPlat : XRGeneralGrabTransformer
    {
        [Tooltip("Hauteur maximale au-dessus de sa place (m).")]
        public float hauteurMax = 0.12f;
        [Tooltip("Distance horizontale maximale de sa place (m).")]
        public float ecartMax = 0.15f;

        /// <summary>Place de la grenouille sur la planche (celle de FrogHolder, sinon sa position au premier usage).</summary>
        public Vector3 Maison
        {
            get
            {
                var holder = GetComponent<FrogHolder>();
                if (holder != null) return holder.HomePosition;
                if (!maisonConnue) { maison = transform.position; maisonConnue = true; }
                return maison;
            }
        }

        private Vector3 maison;
        private bool maisonConnue;

        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
        {
            base.Process(grabInteractable, updatePhase, ref targetPose, ref localScale);
            targetPose = Contraindre(targetPose);
        }

        /// <summary>Garde seulement la rotation autour de la verticale, et une position proche de la planche.</summary>
        public Pose Contraindre(Pose pose)
        {
            Vector3 avant = Vector3.ProjectOnPlane(pose.rotation * Vector3.forward, Vector3.up);
            if (avant.sqrMagnitude < 1e-4f) // grenouille tenue tête en bas ou en haut : on garde le sens de la planche
                avant = Vector3.ProjectOnPlane(pose.rotation * Vector3.up, Vector3.up);
            Quaternion rotation = avant.sqrMagnitude < 1e-4f ? transform.rotation : Quaternion.LookRotation(avant.normalized, Vector3.up);

            Vector3 ecart = pose.position - Maison;
            Vector3 horizontal = Vector3.ClampMagnitude(new Vector3(ecart.x, 0f, ecart.z), ecartMax);
            float hauteur = Mathf.Clamp(ecart.y, 0f, hauteurMax);
            return new Pose(Maison + horizontal + Vector3.up * hauteur, rotation);
        }
    }
}
