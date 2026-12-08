using System;
using Projet.Core;
using Projet.Interactions;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Fiche d'un organe. À mettre sur l'organe avec un XR Simple (ou Grab) Interactable.
    /// Survol : surbrillance + fiche affichée. Sélection : l'organe est identifié.
    /// Plusieurs objets peuvent porter le même nom (les deux poumons comptent pour un organe).
    /// </summary>
    public class OrganInfo : MonoBehaviour
    {
        /// <summary>Un organe vient d'être identifié par le joueur.</summary>
        public static event Action<OrganInfo> Identified;

        public string organName = "Organe";
        [TextArea(2, 4)] public string function = "Fonction de l'organe.";
        public string system = "Système";
        public Color highlightColor = new Color(1f, 0.95f, 0.4f);

        public bool IsHighlighted { get; private set; }

        private Renderer[] renderers;
        private MaterialPropertyBlock highlightBlock;
        private MaterialPropertyBlock emptyBlock;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            highlightBlock = new MaterialPropertyBlock();
            highlightBlock.SetColor("_BaseColor", highlightColor); // URP
            highlightBlock.SetColor("_Color", highlightColor);     // Built-in
            emptyBlock = new MaterialPropertyBlock();
        }

        private void Start()
        {
            XRBindings.BindHover(gameObject, () => SetHover(true), () => SetHover(false));
            XRBindings.BindSelect(gameObject, _ => Identify());
        }

        public void SetHover(bool hovered)
        {
            IsHighlighted = hovered;
            foreach (Renderer r in renderers) r.SetPropertyBlock(hovered ? highlightBlock : emptyBlock);
            if (hovered) GameEvents.RaiseInfo(organName, $"{function}\n<size=80%>{system}</size>");
        }

        public void Identify()
        {
            Identified?.Invoke(this);
        }

        /// <summary>Retire les abonnés (tests automatiques).</summary>
        public static void ClearListeners() => Identified = null;
    }
}
