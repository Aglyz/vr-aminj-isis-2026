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

        /// <summary>Le rayon (ou la main) commence ou arrête de survoler un organe (organe, survolé ?).</summary>
        public static event Action<OrganInfo, bool> Hovered;

        public string organName = "Organe";
        [TextArea(2, 4)] public string function = "Fonction de l'organe.";
        public string system = "Système";
        public Color highlightColor = new Color(1f, 0.95f, 0.4f);
        [Tooltip("Couleur des organes restant à identifier pendant l'étape d'identification.")]
        public Color toIdentifyColor = new Color(0.25f, 0.55f, 1f);

        public bool IsHighlighted { get; private set; }
        /// <summary>Vrai tant que l'organe est à identifier (affiché en bleu).</summary>
        public bool AIdentifier { get; private set; }

        private Renderer[] renderers;
        private MaterialPropertyBlock highlightBlock;
        private MaterialPropertyBlock toIdentifyBlock;
        private MaterialPropertyBlock emptyBlock;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            highlightBlock = new MaterialPropertyBlock();
            highlightBlock.SetColor("_BaseColor", highlightColor); // URP
            highlightBlock.SetColor("_Color", highlightColor);     // Built-in
            toIdentifyBlock = new MaterialPropertyBlock();
            toIdentifyBlock.SetColor("_BaseColor", toIdentifyColor);
            toIdentifyBlock.SetColor("_Color", toIdentifyColor);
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
            ApplyColor();
            Hovered?.Invoke(this, hovered);
            if (hovered) GameEvents.RaiseInfo(organName, $"{function}\n<size=80%>{system}</size>");
        }

        /// <summary>Bleu tant que l'organe est à identifier, couleur normale ensuite (le survol reste jaune).</summary>
        public void SetAIdentifier(bool value)
        {
            AIdentifier = value;
            ApplyColor();
        }

        private void ApplyColor()
        {
            if (renderers == null) return;
            MaterialPropertyBlock block = IsHighlighted ? highlightBlock : AIdentifier ? toIdentifyBlock : emptyBlock;
            foreach (Renderer r in renderers) if (r != null) r.SetPropertyBlock(block);
        }

        public void Identify()
        {
            Identified?.Invoke(this);
        }

        /// <summary>Retire les abonnés (tests automatiques).</summary>
        public static void ClearListeners() { Identified = null; Hovered = null; }
    }
}
