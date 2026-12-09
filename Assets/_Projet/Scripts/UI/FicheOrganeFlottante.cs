using Projet.Pedagogie;
using TMPro;
using UnityEngine;

namespace Projet.UI
{
    /// <summary>
    /// Petite fiche qui flotte juste au-dessus de l'organe survolé et se tourne vers le joueur :
    /// plus besoin de regarder le grand panneau à 1 m pendant qu'on vise l'organe.
    /// </summary>
    public class FicheOrganeFlottante : MonoBehaviour
    {
        public TMP_Text text;
        [Tooltip("Objet affiché/caché avec la fiche (texte + fond). Vide = le texte seul.")]
        public GameObject root;
        [Tooltip("Hauteur au-dessus du haut de l'organe (m).")]
        public float heightAboveOrgan = 0.06f;
        [Tooltip("Caméra du joueur (vide = Camera.main).")]
        public Transform viewer;

        /// <summary>Organe dont la fiche est affichée (null = fiche cachée).</summary>
        public OrganInfo Current { get; private set; }

        private void Awake() => Hide();
        private void OnEnable() => OrganInfo.Hovered += OnHovered;
        private void OnDisable() => OrganInfo.Hovered -= OnHovered;

        private void OnHovered(OrganInfo organ, bool hovered)
        {
            if (hovered) Show(organ);
            else if (organ == Current) Hide();
        }

        public void Show(OrganInfo organ)
        {
            Current = organ;
            if (text != null)
            {
                text.text = $"<b>{organ.organName}</b>\n<size=70%>{organ.function}</size>";
            }
            Visual(true);
            Place();
        }

        public void Hide()
        {
            Current = null;
            Visual(false);
        }

        /// <summary>Vrai si la fiche est visible.</summary>
        public bool IsVisible => (root != null ? root : text != null ? text.gameObject : null) is GameObject g && g.activeSelf;

        private void Visual(bool visible)
        {
            GameObject target = root != null ? root : text != null ? text.gameObject : null;
            if (target != null) target.SetActive(visible);
        }

        private void LateUpdate()
        {
            if (Current == null) return;
            if (!Current.isActiveAndEnabled) { Hide(); return; } // organe caché (changement de modèle)
            Place();
        }

        private void Place()
        {
            if (Current == null) return;
            Vector3 top = Current.transform.position;
            Renderer[] renderers = Current.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            }
            transform.position = top + Vector3.up * heightAboveOrgan;

            Transform cam = viewer != null ? viewer : (Camera.main != null ? Camera.main.transform : null);
            if (cam != null)
            {
                Vector3 away = transform.position - cam.position; // le texte TMP se lit de face quand son avant pointe à l'opposé du joueur
                away.y = 0f;
                if (away.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(away);
            }
        }
    }
}
