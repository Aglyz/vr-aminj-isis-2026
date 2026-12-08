using UnityEngine;
using UnityEngine.Events;

namespace Projet.Interactions
{
    /// <summary>
    /// Zone qui déclenche un événement quand un objet (ou le joueur) y entre.
    /// Exemple : poser un outil sur l'établi, entrer dans une pièce.
    /// Le Collider de cet objet doit être en "Is Trigger", et l'objet qui entre doit avoir un Rigidbody.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ZoneTrigger : MonoBehaviour
    {
        [Tooltip("Tag attendu (vide = n'importe quel objet). Ex : \"Player\", \"Outil\".")]
        [SerializeField] private string requiredTag;

        [Tooltip("Ne se déclenche qu'une seule fois.")]
        [SerializeField] private bool triggerOnce = true;

        public UnityEvent onEnter = new UnityEvent();
        public UnityEvent onExit = new UnityEvent();

        private bool triggered;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggerOnce && triggered) return;
            if (!Matches(other)) return;
            triggered = true;
            onEnter?.Invoke();
        }

        private void OnTriggerExit(Collider other)
        {
            if (Matches(other)) onExit?.Invoke();
        }

        private bool Matches(Collider other)
        {
            if (string.IsNullOrEmpty(requiredTag)) return true;
            // Le collider peut être sur un enfant (mains, XR Origin) : on regarde aussi le Rigidbody parent.
            if (other.CompareTag(requiredTag)) return true;
            return other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(requiredTag);
        }
    }
}
