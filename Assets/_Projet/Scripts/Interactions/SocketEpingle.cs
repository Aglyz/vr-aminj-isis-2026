using Projet.Core;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Interactions
{
    /// <summary>
    /// Emplacement d'épingle qui n'accepte une épingle que pointe vers la planche, comme un vrai geste de plantage :
    /// une épingle tenue à l'envers (tête en bas) n'est pas aspirée, et un conseil s'affiche.
    /// </summary>
    public class SocketEpingle : XRSocketInteractor
    {
        public const string MessageMauvaisSens = "Tiens l'épingle par la tête, pointe vers la planche, puis plante-la en penchant la tête vers l'extérieur.";

        [Tooltip("Écart maximal (degrés) entre l'épingle tenue et l'angle attendu pour qu'elle soit acceptée.")]
        public float maxAngle = 80f;
        [Tooltip("Temps minimal (s) entre deux conseils « pointe vers la planche ».")]
        public float delaiConseil = 6f;

        private float dernierConseil = -100f;

        /// <summary>Vrai si l'épingle (axe tête → +y) pointe assez vers la planche par rapport à l'axe attendu.</summary>
        public static bool PointeVersLaPlanche(Vector3 axeEpingle, Vector3 axeAttendu, float maxAngle) =>
            Vector3.Angle(axeEpingle, axeAttendu) <= maxAngle;

        public bool BienOrientee(Transform objet)
        {
            if (objet == null || objet.GetComponent<Pin>() == null) return true; // les calques filtrent déjà le reste
            Transform cible = attachTransform != null ? attachTransform : transform;
            return PointeVersLaPlanche(objet.up, cible.up, maxAngle);
        }

        public override bool CanHover(IXRHoverInteractable interactable)
        {
            if (!base.CanHover(interactable)) return false;
            if (BienOrientee(interactable.transform)) return true;
            SignalerMauvaisSens();
            return false;
        }

        public override bool CanSelect(IXRSelectInteractable interactable) =>
            base.CanSelect(interactable) && (IsSelecting(interactable) || BienOrientee(interactable.transform));

        /// <summary>Affiche le conseil (pas une erreur, pas en examen), au plus une fois toutes les quelques secondes.</summary>
        public bool SignalerMauvaisSens()
        {
            if (ScenarioManager.InExam || Time.time - dernierConseil < delaiConseil) return false;
            dernierConseil = Time.time;
            GameEvents.RaiseInfo("Épingle à l'envers", MessageMauvaisSens);
            return true;
        }
    }
}
