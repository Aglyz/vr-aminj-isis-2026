using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Interactions
{
    /// <summary>
    /// Télékinésie : viser un objet au rayon et serrer le grip le fait venir dans la main,
    /// au lieu de le laisser au bout du rayon. Pour les instruments, les épingles, les gants
    /// et les organes une fois détachés. La grenouille, elle, ne vole pas.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Telekinesie : MonoBehaviour, IXRSelectFilter
    {
        [Tooltip("Au-delà de cette distance entre la main et l'objet (m), la saisie est une saisie à distance.")]
        public float distanceTelekinesie = 0.3f;

        [Tooltip("Durée du vol vers la main par mètre de distance (s/m), bornée entre 0,15 et 0,45 s.")]
        public float dureeParMetre = 0.35f;
        [Tooltip("Vibration de la main qui attire l'objet.")]
        public float amplitudeAttraction = 0.25f;
        public float dureeVibration = 0.15f;

        /// <summary>Vrai si la dernière saisie préparée se fait à distance (l'objet vole vers la main).</summary>
        public bool SaisieADistance { get; private set; }
        /// <summary>Nombre d'objets attirés à la main (tests).</summary>
        public int Attractions { get; private set; }

        [Tooltip("Couleur de la lueur sur l'objet visé de loin.")]
        public Color couleurLueur = new Color(0.3f, 0.85f, 1f);

        [Tooltip("Intensité de la lueur : faible pour un simple repère, sans halo éblouissant autour de l'objet.")]
        public float intensiteLueur = 0.5f;

        [Tooltip("Portée de la lueur (m) : reste collée à l'objet, n'éclaire pas la table autour.")]
        public float porteeLueur = 0.1f;

        /// <summary>Lueur allumée sur l'objet quand une main le vise de loin (créée au premier besoin).</summary>
        public Light Lueur { get; private set; }
        public bool LueurAllumee => Lueur != null && Lueur.enabled;

        private XRGrabInteractable grab;
        private float attacheProche;
        private readonly System.Collections.Generic.HashSet<Transform> mainsQuiVisent = new System.Collections.Generic.HashSet<Transform>();

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            attacheProche = grab.attachEaseInTime;
            MettreAJour();
            grab.selectFilters.Add(this); // une épingle plantée ne s'arrache pas à distance
            // Le survol précède toujours la saisie : on règle la durée du vol à ce moment-là.
            grab.hoverEntered.AddListener(args =>
            {
                if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) return;
                PreparerSaisie(args.interactorObject.transform);
                DebutVisee(args.interactorObject.transform);
            });
            grab.hoverExited.AddListener(args => FinVisee(args.interactorObject.transform));
            grab.selectEntered.AddListener(args =>
            {
                if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) return;
                PreparerSaisie(args.interactorObject.transform);
                mainsQuiVisent.Clear();
                AllumerLueur(false); // l'objet est pris : plus besoin de la lueur
                if (!SaisieADistance) return;
                Attractions++;
                XRBindings.PulseInteractor(args.interactorObject.transform.gameObject, amplitudeAttraction, dureeVibration);
            });
        }

        // --- Filtre de saisie : un objet posé dans un emplacement (épingle plantée) ne se prend qu'à la main ---

        public bool canProcess => isActiveAndEnabled;

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
            => interactor is XRSocketInteractor || PeutEtrePris(interactor.transform);

        /// <summary>
        /// Faux si l'objet est planté dans un emplacement et que la main est loin : on ne défait pas
        /// le travail (épingle plantée, organe dans la boîte de Petri) d'un geste au rayon par erreur.
        /// </summary>
        public bool PeutEtrePris(Transform main)
        {
            if (main == null || grab == null || !grab.isSelected) return true;
            bool dansUnEmplacement = false;
            foreach (var selecteur in grab.interactorsSelecting)
                if (selecteur is XRSocketInteractor) dansUnEmplacement = true;
            return !dansUnEmplacement || Vector3.Distance(main.position, transform.position) <= distanceTelekinesie;
        }

        /// <summary>Une main commence à viser l'objet : lueur s'il est attirable et loin.</summary>
        public void DebutVisee(Transform main)
        {
            if (main == null || !Attirable || XRBindings.IsSelectedNow(gameObject) || !PeutEtrePris(main)) return;
            if (Vector3.Distance(main.position, transform.position) <= distanceTelekinesie) return;
            mainsQuiVisent.Add(main);
            AllumerLueur(true);
        }

        /// <summary>La main ne vise plus l'objet : la lueur s'éteint quand plus personne ne le vise.</summary>
        public void FinVisee(Transform main)
        {
            mainsQuiVisent.Remove(main);
            if (mainsQuiVisent.Count == 0) AllumerLueur(false);
        }

        private void AllumerLueur(bool allumer)
        {
            if (Lueur == null)
            {
                if (!allumer) return;
                var go = new GameObject("Lueur_Telekinesie");
                go.transform.SetParent(transform, false);
                Lueur = go.AddComponent<Light>();
                Lueur.type = LightType.Point;
                Lueur.range = porteeLueur;
                Lueur.intensity = intensiteLueur;
                Lueur.color = couleurLueur;
                Lueur.shadows = LightShadows.None;
            }
            Lueur.enabled = allumer;
        }

        /// <summary>
        /// Saisie depuis cette main : de près, l'objet arrive tout de suite ; de loin, il vole vers la main
        /// en un temps qui dépend de la distance (on le voit venir, sans téléportation brutale).
        /// </summary>
        public void PreparerSaisie(Transform main)
        {
            if (grab == null || main == null) return;
            float distance = Vector3.Distance(main.position, transform.position);
            SaisieADistance = Attirable && distance > distanceTelekinesie;
            grab.attachEaseInTime = SaisieADistance ? Mathf.Clamp(distance * dureeParMetre, 0.15f, 0.45f) : attacheProche;
        }

        /// <summary>Vrai si l'objet peut être attiré à la main maintenant (un organe encore attaché ne vole pas).</summary>
        public bool Attirable
        {
            get
            {
                var organe = GetComponent<OrganeDetachable>();
                return organe == null || organe.EstDetache;
            }
        }

        /// <summary>Applique le mode de saisie à distance : vers la main si attirable, sinon il reste où il est.</summary>
        public void MettreAJour()
        {
            if (grab == null) grab = GetComponent<XRGrabInteractable>();
            grab.farAttachMode = Attirable ? InteractableFarAttachMode.Near : InteractableFarAttachMode.Far;
        }
    }
}
