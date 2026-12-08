using UnityEngine;

namespace Projet.Core
{
    /// <summary>Cache la cible au démarrage et l'affiche quand le scénario est terminé (ex. bouton Recommencer).</summary>
    public class ShowWhenFinished : MonoBehaviour
    {
        public GameObject target;

        private void Awake()
        {
            if (target != null) target.SetActive(false);
            GameEvents.ScenarioCompleted += OnCompleted;
        }

        private void OnDestroy() => GameEvents.ScenarioCompleted -= OnCompleted;

        private void OnCompleted()
        {
            if (target != null) target.SetActive(true);
        }
    }
}
