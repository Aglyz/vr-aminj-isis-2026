using System.Collections;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.Events;

namespace Projet.Interactions
{
    /// <summary>
    /// Rabat de peau. À mettre sur un pivot (le bord extérieur du rabat), avec un XR Simple Interactable.
    /// Une sélection l'ouvre en le faisant tourner jusqu'à le rabattre à plat sur la planche, puis incrémente le CounterStep.
    /// Les objets de activateWhenOpen (emplacements d'épingle au bord du rabat) n'apparaissent qu'une fois le rabat ouvert.
    /// </summary>
    public class FlapOpener : MonoBehaviour
    {
        public string stepId = "rabats";
        public CounterStep counter;
        public Vector3 axis = Vector3.forward;
        [Tooltip("Angle d'ouverture. Vers 160-180°, le rabat (charnière au ras de la planche) se couche à plat, comme dans une vraie dissection.")]
        public float openAngle = 162f;
        public float duration = 0.6f;

        [Tooltip("Activés à l'ouverture (ex. : emplacements d'épingle pour fixer le rabat).")]
        public GameObject[] activateWhenOpen;

        [Tooltip("Activés quand le rabat est presque couché (ex. : pli de peau entre le flanc et le rabat), pour qu'ils n'apparaissent pas d'un coup à la fin.")]
        public GameObject[] activateNearEnd;
        [Range(0f, 1f)] public float nearEndProgress = 0.85f;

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
            // Angle interpolé (et pas Slerp) : au-delà de 180°, Slerp prendrait le chemin court, à travers la grenouille.
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                transform.localRotation = closedRotation * Quaternion.AngleAxis(openAngle * progress, axis);
                if (progress >= nearEndProgress) Activate(activateNearEnd);
                yield return null;
            }
            transform.localRotation = closedRotation * Quaternion.AngleAxis(openAngle, axis);
            Activate(activateNearEnd);
            opening = false;
            IsOpen = true;
            if (activateWhenOpen != null)
                foreach (GameObject go in activateWhenOpen) if (go != null) go.SetActive(true);
            onOpened?.Invoke();
            if (counter != null) counter.Increment();
        }

        private static void Activate(GameObject[] objects)
        {
            if (objects == null) return;
            foreach (GameObject go in objects) if (go != null && !go.activeSelf) go.SetActive(true);
        }
    }
}
