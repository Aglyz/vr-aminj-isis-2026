using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Emplacement d'épingle (sur une patte). À mettre sur un objet avec un XR Socket Interactor.
    /// Chaque épingle posée incrémente le CounterStep, chaque épingle retirée le décrémente.
    /// </summary>
    public class PinSocket : MonoBehaviour
    {
        public CounterStep counter;

        private void Start()
        {
            XRBindings.BindSelect(gameObject, OnPinPlaced, OnPinRemoved);
        }

        public void OnPinPlaced(GameObject placed)
        {
            if (counter != null && placed != null && placed.GetComponent<Pin>() != null) counter.Increment();
        }

        public void OnPinRemoved(GameObject removed)
        {
            if (counter != null && removed != null && removed.GetComponent<Pin>() != null) counter.Decrement();
        }
    }
}
