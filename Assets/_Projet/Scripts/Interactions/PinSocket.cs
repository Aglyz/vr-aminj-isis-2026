using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Emplacement d'épingle (sur une patte ou un rabat de peau). À mettre sur un objet avec un XR Socket Interactor.
    /// Chaque épingle posée incrémente le CounterStep, chaque épingle retirée le décrémente.
    /// </summary>
    public class PinSocket : MonoBehaviour
    {
        public CounterStep counter;

        [Tooltip("Épingle fantôme qui montre où et avec quel angle planter (pendant l'étape, emplacement vide, hors examen).")]
        public GameObject guide;

        /// <summary>Nombre d'épingles plantées ici en ce moment.</summary>
        public int Planted { get; private set; }

        public bool GuideVisible => guide != null && guide.activeSelf;

        private void Start()
        {
            XRBindings.BindSelect(gameObject, OnPinPlaced, OnPinRemoved);
            UpdateGuide();
        }

        private void Update() => UpdateGuide();

        public void OnPinPlaced(GameObject placed)
        {
            if (placed == null || placed.GetComponent<Pin>() == null) return;
            Planted++;
            if (counter != null) counter.Increment();
            UpdateGuide();
        }

        public void OnPinRemoved(GameObject removed)
        {
            if (removed == null || removed.GetComponent<Pin>() == null) return;
            Planted = Mathf.Max(0, Planted - 1);
            if (counter != null) counter.Decrement();
            UpdateGuide();
        }

        private void UpdateGuide()
        {
            if (guide == null) return;
            bool show = Planted == 0 && counter != null && ScenarioManager.IsCurrentStep(counter.StepId) && !ScenarioManager.InExam;
            if (guide.activeSelf != show) guide.SetActive(show);
        }
    }
}
