using System.Collections.Generic;
using Projet.Interactions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Outil de debug : saute les premières étapes (tutoriel, gants, épingles) jusqu'à la découpe,
    /// en mettant la scène dans l'état réel (gants enfilés, épingles plantées dans les pattes).
    /// - En VR : viser le bouton rouge « DEBUG » et serrer le bouton de saisie.
    /// - Au clavier (éditeur) : F1 = aller à la découpe, F2 = valider l'étape en cours.
    /// Pour la démo : désactiver l'objet « Bouton_Debug » dans la Hierarchy (ou décocher « actif »).
    /// </summary>
    public class DebugSauterEtapes : MonoBehaviour
    {
        public bool actif = true;
        public string etapeCible = "incision-peau";
        public Key toucheAllerALaCible = Key.F1;
        public Key toucheEtapeSuivante = Key.F2;

        private void Start()
        {
            if (!actif) { gameObject.SetActive(false); return; }
            XRBindings.BindSelect(gameObject, _ => SauterJusquA(etapeCible));
        }

        private void Update()
        {
            if (!actif) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard[toucheAllerALaCible].wasPressedThisFrame) SauterJusquA(etapeCible);
            if (keyboard[toucheEtapeSuivante].wasPressedThisFrame) EtapeSuivante();
        }

        /// <summary>Valide les étapes une à une jusqu'à ce que l'étape cible commence. Renvoie le nombre d'étapes sautées.</summary>
        public int SauterJusquA(string stepId)
        {
            ScenarioManager manager = ScenarioManager.Instance;
            if (manager == null) return 0;
            int sautees = 0;
            while (manager.IsAhead(stepId) && sautees < 50)
            {
                manager.CompleteCurrentStep();
                sautees++;
            }
            if (sautees > 0) PoserEpinglesDesEtapesPassees();
            if (sautees > 0) Debug.Log($"[Debug] {sautees} étape(s) sautée(s) : étape en cours « {manager.CurrentStep?.id} ».");
            return sautees;
        }

        /// <summary>Valide l'étape en cours, quelle qu'elle soit.</summary>
        public void EtapeSuivante()
        {
            ScenarioManager manager = ScenarioManager.Instance;
            if (manager == null || !manager.IsRunning) return;
            string id = manager.CurrentStep.id;
            manager.CompleteCurrentStep();
            PoserEpinglesDesEtapesPassees();
            Debug.Log($"[Debug] Étape « {id} » validée.");
        }

        /// <summary>
        /// Met la scène dans l'état réel après les étapes sautées : une épingle libre est plantée
        /// dans chaque emplacement vide dont l'étape est déjà passée (pattes, puis rabats de peau).
        /// Fait après les sauts : les épingles ne comptent donc jamais comme posées en avance.
        /// Renvoie le nombre d'épingles posées.
        /// </summary>
        public int PoserEpinglesDesEtapesPassees()
        {
            ScenarioManager manager = ScenarioManager.Instance;
            if (manager == null) return 0;
            var libres = new Queue<Pin>();
            foreach (Pin pin in FindObjectsByType<Pin>(FindObjectsSortMode.InstanceID))
                if (!XRBindings.IsHeldOrPlaced(pin.gameObject)) libres.Enqueue(pin);

            int posees = 0;
            foreach (PinSocket socket in FindObjectsByType<PinSocket>(FindObjectsSortMode.InstanceID))
            {
                if (socket.counter == null || libres.Count == 0) continue;
                string id = socket.counter.StepId;
                if (manager.IsAhead(id) || ScenarioManager.IsCurrentStep(id)) continue; // étape pas encore passée
                var xrSocket = socket.GetComponent<XRSocketInteractor>();
                if (xrSocket != null && xrSocket.hasSelection) continue;

                Pin pin = libres.Dequeue();
                Transform attach = xrSocket != null && xrSocket.attachTransform != null ? xrSocket.attachTransform : socket.transform;
                pin.transform.SetPositionAndRotation(attach.position, attach.rotation);
                var rb = pin.GetComponent<Rigidbody>();
                if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                var grab = pin.GetComponent<XRGrabInteractable>();
                if (xrSocket != null && grab != null && xrSocket.interactionManager != null && xrSocket.isActiveAndEnabled)
                    xrSocket.interactionManager.SelectEnter((IXRSelectInteractor)xrSocket, (IXRSelectInteractable)grab);
                posees++;
            }
            if (posees > 0) Debug.Log($"[Debug] {posees} épingle(s) plantée(s) pour les étapes sautées.");
            return posees;
        }
    }
}
