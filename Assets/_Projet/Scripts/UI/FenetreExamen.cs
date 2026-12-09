using Projet.Pedagogie;
using TMPro;
using UnityEngine;

namespace Projet.UI
{
    /// <summary>
    /// Fenêtre du poste d'observation : la fiche détaillée de l'objet posé dans la zone (ZoneExamen).
    /// Panneau 3D qui se tourne vers le joueur (à l'horizontale), comme la fiche organe flottante.
    /// </summary>
    public class FenetreExamen : MonoBehaviour
    {
        public TMP_Text titre;
        public TMP_Text categorie;
        public TMP_Text corps;
        public TMP_Text compteur;
        [Tooltip("Objet affiché/caché avec la fenêtre (fond + textes).")]
        public GameObject root;
        [Tooltip("Caméra du joueur (vide = Camera.main).")]
        public Transform viewer;

        /// <summary>Fiche affichée (null = fenêtre fermée).</summary>
        public FicheExamen Current { get; private set; }

        public bool IsVisible => root != null && root.activeSelf;

        private void Awake() => Hide();

        public void Show(FicheExamen fiche, int decouvertes, int total)
        {
            if (fiche == null) { Hide(); return; }
            Current = fiche;
            if (titre != null) titre.text = fiche.titre;
            if (categorie != null) categorie.text = fiche.categorie;
            if (corps != null) corps.text = FichesExamen.Corps(fiche);
            if (compteur != null) compteur.text = $"Fiches découvertes : {decouvertes} / {total}   ·   Reprends l'objet pour fermer";
            if (root != null) root.SetActive(true);
            Tourner();
        }

        public void Hide()
        {
            Current = null;
            if (root != null) root.SetActive(false);
        }

        private void LateUpdate()
        {
            if (Current != null) Tourner();
        }

        private void Tourner()
        {
            Transform cam = viewer != null ? viewer : (Camera.main != null ? Camera.main.transform : null);
            if (cam == null) return;
            Vector3 away = transform.position - cam.position; // le texte TMP se lit de face quand son avant pointe à l'opposé du joueur
            away.y = 0f;
            if (away.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(away);
        }
    }
}
