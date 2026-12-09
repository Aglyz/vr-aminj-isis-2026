using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Interactions
{
    /// <summary>
    /// Branche du code sur les événements du XR Interaction Toolkit (3.x) sans passer par l'Inspector.
    /// Seul fichier du projet qui dépend directement des classes XRI : si une version change l'API,
    /// c'est ici qu'il faut corriger.
    /// </summary>
    public static class XRBindings
    {
        /// <summary>
        /// Appelle onSelect quand l'objet est saisi / sélectionné.
        /// Sur un interactable, l'argument est l'objet qui sélectionne (main, rayon).
        /// Sur un interactor (ex. socket), l'argument est l'objet sélectionné (ex. épingle posée).
        /// </summary>
        public static bool BindSelect(GameObject go, Action<GameObject> onSelect, Action<GameObject> onDeselect = null)
        {
            var interactable = go.GetComponent<XRBaseInteractable>();
            if (interactable != null)
            {
                interactable.selectEntered.AddListener(args => onSelect?.Invoke(args.interactorObject.transform.gameObject));
                if (onDeselect != null)
                    interactable.selectExited.AddListener(args => onDeselect(args.interactorObject.transform.gameObject));
                return true;
            }

            var interactor = go.GetComponent<XRBaseInteractor>();
            if (interactor != null)
            {
                interactor.selectEntered.AddListener(args => onSelect?.Invoke(args.interactableObject.transform.gameObject));
                if (onDeselect != null)
                    interactor.selectExited.AddListener(args => onDeselect(args.interactableObject.transform.gameObject));
                return true;
            }

            Debug.LogWarning($"[XRBindings] Aucun interactable ni interactor XR sur {go.name}.", go);
            return false;
        }

        /// <summary>
        /// Appelle onSelect / onDeselect quand un des interacteurs (saisie, rayon, poke) d'une manette
        /// prend ou lâche un objet. Les sockets sont ignorés. Renvoie le nombre d'interacteurs branchés.
        /// </summary>
        public static int BindInteractorsSelect(GameObject controller, Action<GameObject> onSelect, Action<GameObject> onDeselect)
        {
            int count = 0;
            foreach (XRBaseInteractor interactor in controller.GetComponentsInChildren<XRBaseInteractor>(true))
            {
                if (interactor is XRSocketInteractor) continue;
                interactor.selectEntered.AddListener(args => onSelect?.Invoke(args.interactableObject.transform.gameObject));
                interactor.selectExited.AddListener(args => onDeselect?.Invoke(args.interactableObject.transform.gameObject));
                count++;
            }
            return count;
        }

        /// <summary>Appelle onHover quand un des interacteurs d'une manette commence à survoler un objet (sockets exclus).</summary>
        public static int BindInteractorsHover(GameObject controller, Action<GameObject> onHover)
        {
            int count = 0;
            foreach (XRBaseInteractor interactor in controller.GetComponentsInChildren<XRBaseInteractor>(true))
            {
                if (interactor is XRSocketInteractor) continue;
                interactor.hoverEntered.AddListener(args => onHover?.Invoke(args.interactableObject.transform.gameObject));
                count++;
            }
            return count;
        }

        /// <summary>
        /// Fait vibrer toutes les manettes. Renvoie le nombre de manettes sollicitées (actives).
        /// SendHapticImpulse renvoie false sans casque branché : on compte donc les demandes, pas les réussites.
        /// </summary>
        public static int PulseControllers(float amplitude, float duration)
        {
            int count = 0;
            foreach (HapticImpulsePlayer player in UnityEngine.Object.FindObjectsByType<HapticImpulsePlayer>(FindObjectsSortMode.None))
            {
                if (!player.isActiveAndEnabled) continue;
                player.SendHapticImpulse(amplitude, duration);
                count++;
            }
            return count;
        }

        /// <summary>
        /// Fait vibrer seulement la manette qui porte cet interacteur (la main qui tient l'objet).
        /// Renvoie vrai si une manette a été sollicitée (sans casque, la vibration elle-même ne part pas).
        /// </summary>
        public static bool PulseInteractor(GameObject interactorOrController, float amplitude, float duration)
        {
            if (interactorOrController == null) return false;
            HapticImpulsePlayer player = interactorOrController.GetComponentInParent<HapticImpulsePlayer>();
            if (player == null) player = interactorOrController.GetComponentInChildren<HapticImpulsePlayer>();
            if (player == null || !player.isActiveAndEnabled) return false;
            player.SendHapticImpulse(amplitude, duration);
            return true;
        }

        /// <summary>Vrai si l'objet se saisit et se déplace à la main (instrument, épingle, organe, grenouille).</summary>
        public static bool IsGrabbable(GameObject go) => go != null && go.GetComponent<XRGrabInteractable>() != null;

        /// <summary>Interacteurs (saisie, rayon) qui tiennent cet objet en ce moment, sockets exclus.</summary>
        public static System.Collections.Generic.List<GameObject> HoldingInteractors(GameObject go)
        {
            var list = new System.Collections.Generic.List<GameObject>();
            var interactable = go != null ? go.GetComponentInParent<XRBaseInteractable>() : null;
            if (interactable == null) return list;
            foreach (var interactor in interactable.interactorsSelecting)
                if (!(interactor is XRSocketInteractor)) list.Add(interactor.transform.gameObject);
            return list;
        }

        /// <summary>Appelle onActivate quand on appuie sur la gâchette en visant / tenant l'objet.</summary>
        public static bool BindActivate(GameObject go, Action onActivate)
        {
            var interactable = go.GetComponent<XRBaseInteractable>();
            if (interactable == null) return false;
            interactable.activated.AddListener(_ => onActivate?.Invoke());
            return true;
        }

        /// <summary>Vrai si l'interactable est sélectionné par n'importe quoi (main, rayon ou socket).</summary>
        public static bool IsHeldOrPlaced(GameObject go)
        {
            var interactable = go.GetComponent<XRBaseInteractable>();
            return interactable != null && interactable.isSelected;
        }

        /// <summary>Vrai si cet objet est un socket (emplacement) et pas une main ou un rayon.</summary>
        public static bool IsSocket(GameObject go) => go != null && go.GetComponent<XRSocketInteractor>() != null;

        /// <summary>
        /// Vrai si l'objet est sélectionné en ce moment : interactable tenu par une main ou un rayon (pas un socket),
        /// ou socket qui contient un objet.
        /// </summary>
        public static bool IsSelectedNow(GameObject go)
        {
            var interactable = go.GetComponent<XRBaseInteractable>();
            if (interactable != null)
            {
                if (!interactable.isSelected) return false;
                foreach (var interactor in interactable.interactorsSelecting)
                    if (!(interactor is XRSocketInteractor)) return true;
                return false;
            }
            var socket = go.GetComponent<XRSocketInteractor>();
            return socket != null && socket.hasSelection;
        }

        /// <summary>Appelle onEnter / onExit quand un rayon ou une main survole l'objet.</summary>
        public static bool BindHover(GameObject go, Action onEnter, Action onExit)
        {
            var interactable = go.GetComponent<XRBaseInteractable>();
            if (interactable == null) return false;
            interactable.hoverEntered.AddListener(_ => onEnter?.Invoke());
            interactable.hoverExited.AddListener(_ => onExit?.Invoke());
            return true;
        }
    }
}
