using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>Remplace le modèle fermé par le modèle ouvert (fin de l'incision).</summary>
    public class ModelSwap : MonoBehaviour
    {
        public GameObject closedModel;
        public GameObject openModel;

        public void Swap()
        {
            if (closedModel != null) closedModel.SetActive(false);
            if (openModel != null) openModel.SetActive(true);
        }
    }
}
