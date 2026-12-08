using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Interactions
{
    /// <summary>
    /// Organe qu'on peut détacher puis saisir, un par un.
    ///
    /// Tant qu'il est attaché : il ne bouge pas. Le saisir (grip) l'identifie seulement (OrganInfo),
    /// comme avant. Couper son point d'attache (PointSection) avec le scalpel ou les ciseaux le libère :
    /// il suit alors la main, et retombe sur la table quand on le lâche.
    ///
    /// À mettre sur l'organe avec un XRGrabInteractable et un Rigidbody.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class OrganeDetachable : MonoBehaviour
    {
        /// <summary>Un organe vient d'être détaché.</summary>
        public static event Action<OrganeDetachable> Detache;

        [Tooltip("Point d'attache à couper (enfant avec un PointSection). Désactivé une fois coupé.")]
        public GameObject pointSection;

        public UnityEvent onDetache = new UnityEvent();

        public bool EstDetache { get; private set; }

        private Rigidbody body;
        private XRGrabInteractable grab;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            grab = GetComponent<XRGrabInteractable>();
            body.isKinematic = true;
            body.useGravity = false;
            if (grab != null)
            {
                grab.trackPosition = false;   // attaché : la saisie ne déplace pas l'organe
                grab.trackRotation = false;
                grab.throwOnDetach = false;
                grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            }
        }

        private void Start()
        {
            if (grab != null) grab.selectExited.AddListener(_ => { if (EstDetache) StartCoroutine(ReposerApresLacher()); });
        }

        /// <summary>Coupe le point d'attache : l'organe devient libre et suit la main quand on le saisit.</summary>
        public void Couper()
        {
            if (EstDetache) return;
            EstDetache = true;
            if (pointSection != null) pointSection.SetActive(false);
            if (grab != null)
            {
                grab.trackPosition = true;
                grab.trackRotation = true;
            }
            onDetache.Invoke();
            Detache?.Invoke(this);
            Core.GameEvents.RaiseInfo("Organe détaché", "Saisis-le pour le sortir et l'observer.");
        }

        // XRI remet le Rigidbody dans son état d'avant la saisie (cinématique) au lâcher :
        // on attend un pas de physique avant de rendre la gravité, pour que l'organe retombe sur la table.
        private IEnumerator ReposerApresLacher()
        {
            yield return new WaitForFixedUpdate();
            if (grab != null && grab.isSelected) yield break;
            body.isKinematic = false;
            body.useGravity = true;
        }

        /// <summary>Retire les abonnés (tests automatiques).</summary>
        public static void ClearListeners() => Detache = null;
    }
}
