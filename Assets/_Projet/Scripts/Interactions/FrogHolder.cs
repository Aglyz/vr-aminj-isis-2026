using System.Collections;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Permet de tenir la grenouille d'une main (grip sur la tête ou les pattes arrière) pendant que l'autre main coupe.
    /// La grenouille suit la main tant qu'on la tient, puis revient se poser à sa place sur la planche quand on la lâche.
    /// La saisir avant d'avoir mis les gants compte comme une faute d'hygiène.
    ///
    /// À mettre sur la racine de la grenouille, avec un Rigidbody cinématique et un XRGrabInteractable
    /// dont la liste Colliders ne contient que les zones de prise (sinon il volerait la saisie des organes).
    /// </summary>
    public class FrogHolder : MonoBehaviour
    {
        [Tooltip("Durée du retour sur la planche après le lâcher (secondes).")]
        public float returnDuration = 0.3f;

        [Tooltip("Étape d'hygiène : saisir la grenouille avant qu'elle soit terminée est une erreur.")]
        public string hygieneStepId = "gants";

        [TextArea(1, 3)]
        public string noGlovesMessage = "Hygiène d'abord : mets tes gants avant de toucher la grenouille !";

        /// <summary>Vrai tant qu'une main tient la grenouille.</summary>
        public bool Held { get; private set; }

        public Vector3 HomePosition { get; private set; }
        public Quaternion HomeRotation { get; private set; }

        private Coroutine returning;

        private void Awake()
        {
            HomePosition = transform.position;
            HomeRotation = transform.rotation;
        }

        private void Start()
        {
            XRBindings.BindSelect(gameObject, _ => OnGrab(), _ => OnRelease());
        }

        public void OnGrab()
        {
            Held = true;
            if (returning != null) { StopCoroutine(returning); returning = null; }

            ScenarioManager manager = ScenarioManager.Instance;
            if (manager != null && manager.IsRunning && !string.IsNullOrEmpty(hygieneStepId)
                && (manager.IsCurrent(hygieneStepId) || manager.IsAhead(hygieneStepId)))
                manager.RegisterMistake(noGlovesMessage);
        }

        public void OnRelease()
        {
            Held = false;
            if (returning != null) StopCoroutine(returning);
            returning = StartCoroutine(ReturnHome());
        }

        private IEnumerator ReturnHome()
        {
            Vector3 startPosition = transform.position;
            Quaternion startRotation = transform.rotation;
            for (float t = 0f; t < returnDuration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / returnDuration);
                transform.SetPositionAndRotation(Vector3.Lerp(startPosition, HomePosition, k), Quaternion.Slerp(startRotation, HomeRotation, k));
                yield return null;
            }
            transform.SetPositionAndRotation(HomePosition, HomeRotation);
            returning = null;
        }
    }
}
