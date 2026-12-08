using System.Collections;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.Events;

namespace Projet.Interactions
{
    /// <summary>
    /// Rabat de peau. À mettre sur un pivot (le bord extérieur du rabat), avec un XR Simple Interactable.
    /// Une sélection l'ouvre en le faisant tourner, puis incrémente le CounterStep.
    /// </summary>
    public class FlapOpener : MonoBehaviour
    {
        public string stepId = "rabats";
        public CounterStep counter;
        public Vector3 axis = Vector3.forward;
        public float openAngle = 110f;
        public float duration = 0.6f;

        public UnityEvent onOpened = new UnityEvent();
        [Tooltip("Son d'ouverture (vide = son généré).")]
        public AudioClip peelClip;

        public bool IsOpen { get; private set; }
        private bool opening;
        private Quaternion closedRotation;

        private void Awake() => closedRotation = transform.localRotation;

        private void Start() => XRBindings.BindSelect(gameObject, _ => Open());

        public void Open()
        {
            if (IsOpen || opening) return;
            if (!ScenarioManager.IsCurrentStep(stepId))
            {
                if (ScenarioManager.Instance != null) ScenarioManager.Instance.RegisterMistake(null);
                return;
            }
            StartCoroutine(OpenRoutine());
        }

        private IEnumerator OpenRoutine()
        {
            opening = true;
            AudioSource.PlayClipAtPoint(peelClip != null ? peelClip : Core.ProceduralAudio.Peel, transform.position, 0.8f);
            Quaternion openRotation = closedRotation * Quaternion.AngleAxis(openAngle, axis);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(closedRotation, openRotation, Mathf.Clamp01(t / duration));
                yield return null;
            }
            transform.localRotation = openRotation;
            opening = false;
            IsOpen = true;
            onOpened?.Invoke();
            if (counter != null) counter.Increment();
        }
    }
}
