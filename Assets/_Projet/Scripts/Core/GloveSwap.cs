using UnityEngine;

namespace Projet.Core
{
    /// <summary>
    /// Met les gants : change le matériau des mains virtuelles (PlayerHands ou modèles nommés « Hand »)
    /// et cache les gants posés sur la table.
    /// À appeler depuis l'événement onComplete de l'étape « gants ».
    /// </summary>
    public class GloveSwap : MonoBehaviour
    {
        public Material gloveMaterial;
        [Tooltip("Renderers des mains. Vide = cherche automatiquement les objets dont le nom contient \"Hand\".")]
        public Renderer[] handRenderers;
        [Tooltip("Objet gants posé sur la table, caché une fois enfilé.")]
        public GameObject glovesOnTable;

        public bool Applied { get; private set; }

        public void Apply()
        {
            if (handRenderers == null || handRenderers.Length == 0)
                handRenderers = FindHandRenderers();

            if (gloveMaterial != null)
            {
                foreach (Renderer r in handRenderers) r.sharedMaterial = gloveMaterial;
                // Mains virtuelles (PlayerHands) : retient aussi le matériau pour les mains créées plus tard.
                foreach (PlayerHands hands in FindObjectsByType<PlayerHands>(FindObjectsSortMode.None))
                    hands.SetMaterial(gloveMaterial);
            }

            if (glovesOnTable != null) glovesOnTable.SetActive(false);
            Applied = true;
        }

        private static Renderer[] FindHandRenderers()
        {
            var result = new System.Collections.Generic.List<Renderer>();
            foreach (SkinnedMeshRenderer r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
                if (r.name.Contains("Hand")) result.Add(r);
            return result.ToArray();
        }
    }
}
