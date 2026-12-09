using Projet.Interactions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Outil de debug : saute les premières étapes (tutoriel, gants, épingles) jusqu'à la découpe.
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
            Debug.Log($"[Debug] Étape « {id} » validée.");
        }
    }
}
