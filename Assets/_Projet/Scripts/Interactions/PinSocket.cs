using Projet.Core;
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

        [Header("Geste de plantage")]
        [Tooltip("Point d'attache du socket : l'épingle y arrive un peu haute puis s'enfonce (on la voit se planter).")]
        public Transform attach;
        [Tooltip("Hauteur (m, le long de l'épingle) d'où part l'enfoncement.")]
        public float plantLift = 0.015f;
        [Tooltip("Durée (s) de l'enfoncement.")]
        public float plantDuration = 0.15f;

        [Header("Retour")]
        [Tooltip("Son joué quand l'épingle se plante (vide = son généré par ProceduralAudio).")]
        public AudioClip plantClip;

        [Tooltip("Vibration courte et sèche quand la pointe traverse la patte.")]
        public float hapticAmplitude = 0.6f;
        public float hapticDuration = 0.05f;

        /// <summary>Nombre de manettes qui ont vibré au dernier plantage (tests).</summary>
        public int LastPulseCount { get; private set; }

        /// <summary>Nombre de fois où le son de plantage a été joué (tests).</summary>
        public int PlantSoundCount { get; private set; }

        private AudioSource audioSource;
        private Vector3 restLocal;
        private float plantStart = -1f;

        /// <summary>Distance (m) qu'il reste à enfoncer : 0 quand l'épingle est plantée à fond.</summary>
        public float LiftRemaining => attach != null ? Vector3.Distance(attach.localPosition, restLocal) : 0f;

        [Header("Pédagogie")]
        [Tooltip("Retirer l'épingle après son étape et avant celle-ci affiche un rappel (sans pénalité). Vide = jusqu'à la fin.")]
        public string keepUntilStepId = "ranger";

        public const string MessageRetrait = "Laisse les épingles en place jusqu'au rangement : sans elles, la grenouille et la peau bougent pendant la dissection. Replante-la.";

        /// <summary>Vrai si le retrait d'une épingle maintenant mérite un rappel : son étape est passée, le rangement pas encore commencé.</summary>
        public bool RemovalNeedsReminder()
        {
            ScenarioManager manager = ScenarioManager.Instance;
            if (manager == null || !manager.IsRunning || counter == null) return false;
            string id = counter.StepId;
            bool stepDone = !manager.IsAhead(id) && !manager.IsCurrent(id) && manager.Steps.Exists(st => st.id == id);
            bool beforeCleanup = string.IsNullOrEmpty(keepUntilStepId) || manager.IsAhead(keepUntilStepId);
            return stepDone && beforeCleanup;
        }

        /// <summary>Nombre d'épingles plantées ici en ce moment.</summary>
        public int Planted { get; private set; }

        public bool GuideVisible => guide != null && guide.activeSelf;

        private void Awake() => RememberRestPose();

        /// <summary>Enregistre la position « plantée à fond » du point d'attache (à rappeler si on change attach).</summary>
        public void RememberRestPose()
        {
            if (attach != null) restLocal = attach.localPosition;
        }

        private void Start()
        {
            XRBindings.BindSelect(gameObject, OnPinPlaced, OnPinRemoved);
            UpdateGuide();
        }

        private void Update()
        {
            UpdateGuide();
            if (plantStart < 0f || attach == null) return;
            float k = plantDuration > 0f ? Mathf.Clamp01((Time.time - plantStart) / plantDuration) : 1f;
            SetLift(plantLift * (1f - k * k)); // accélère comme une poussée du pouce
            if (k >= 1f) plantStart = -1f;
        }

        private void SetLift(float lift) => attach.localPosition = restLocal + attach.localRotation * Vector3.up * lift;

        public void OnPinPlaced(GameObject placed)
        {
            if (placed == null || placed.GetComponent<Pin>() == null) return;
            Planted++;
            if (attach != null)
            {
                SetLift(plantLift); // l'épingle arrive posée sur la peau...
                plantStart = Time.time; // ... et s'enfonce
            }
            PlayPlantSound();
            LastPulseCount = XRBindings.PulseControllers(hapticAmplitude, hapticDuration);
            if (counter != null) counter.Increment();
            UpdateGuide();
        }

        public void OnPinRemoved(GameObject removed)
        {
            if (removed == null || removed.GetComponent<Pin>() == null) return;
            Planted = Mathf.Max(0, Planted - 1);
            if (attach != null) { plantStart = -1f; SetLift(0f); }
            if (RemovalNeedsReminder()) GameEvents.RaiseInfo("Épingle retirée", MessageRetrait);
            if (counter != null) counter.Decrement();
            UpdateGuide();
        }

        private void PlayPlantSound()
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f; // le son vient de la patte
                audioSource.minDistance = 0.3f;
            }
            AudioClip clip = plantClip != null ? plantClip : ProceduralAudio.PinPlant;
            if (clip != null) audioSource.PlayOneShot(clip, 0.8f);
            PlantSoundCount++;
        }

        private void UpdateGuide()
        {
            if (guide == null) return;
            bool show = Planted == 0 && counter != null && ScenarioManager.IsCurrentStep(counter.StepId) && !ScenarioManager.InExam;
            if (guide.activeSelf != show) guide.SetActive(show);
        }
    }
}
