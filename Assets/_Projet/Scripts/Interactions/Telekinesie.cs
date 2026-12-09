using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Interactions
{
    /// <summary>
    /// Télékinésie à deux boutons. 1) Viser un objet au rayon et serrer le grip l'attrape à distance :
    /// il reste tenu au bout du rayon. 2) Pendant cette prise à distance, le bouton principal de la même
    /// manette (A à droite, X à gauche) le ramène dans la main. Pour les instruments, les épingles, les gants
    /// et les organes une fois détachés. La grenouille, elle, ne vole pas (pas de télékinésie).
    /// La gâchette (ciseaux, pince, validation) et le joystick (rotation de l'objet tenu) ne sont pas utilisés ici.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Telekinesie : MonoBehaviour, IXRSelectFilter
    {
        [Tooltip("Au-delà de cette distance entre la main et l'objet (m), la saisie est une saisie à distance.")]
        public float distanceTelekinesie = 0.3f;

        [Tooltip("Durée du retour vers la main par mètre de distance (s/m), bornée entre 0,15 et 0,45 s.")]
        public float dureeParMetre = 0.35f;
        [Tooltip("Vibration de la main qui attire l'objet.")]
        public float amplitudeAttraction = 0.25f;
        public float dureeVibration = 0.15f;

        /// <summary>Vrai si la dernière saisie préparée se fait à distance (l'objet reste au bout du rayon).</summary>
        public bool SaisieADistance { get; private set; }
        /// <summary>Nombre de fois où l'objet a été ramené à la main (tests).</summary>
        public int Attractions { get; private set; }
        /// <summary>Vrai pendant que l'objet revient vers la main.</summary>
        public bool EnRetour => retour != null;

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
        private Coroutine retour;
        private IXRSelectInteractor interacteurDuRetour;
        private readonly System.Collections.Generic.HashSet<Transform> mainsQuiVisent = new System.Collections.Generic.HashSet<Transform>();

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            // Tenu (en main ou à distance), il tourne au joystick. Ajouté ici si la scène n'a pas été régénérée.
            if (GetComponent<UnityEngine.XR.Interaction.Toolkit.Transformers.IXRGrabTransformer>() == null)
                gameObject.AddComponent<RotationAuJoystick>();
            MettreAJour();
            grab.selectFilters.Add(this); // une épingle plantée ne s'arrache pas à distance
            // Le survol précède toujours la saisie : on règle la durée du vol à ce moment-là.
            grab.hoverEntered.AddListener(args =>
            {
                if (args.interactorObject is XRSocketInteractor) return;
                PreparerSaisie(args.interactorObject.transform);
                DebutVisee(args.interactorObject.transform);
            });
            grab.hoverExited.AddListener(args => FinVisee(args.interactorObject.transform));
            grab.selectEntered.AddListener(args =>
            {
                if (args.interactorObject is XRSocketInteractor) return;
                PreparerSaisie(args.interactorObject.transform);
                mainsQuiVisent.Clear();
                AllumerLueur(false); // l'objet est pris : plus besoin de la lueur
            });
            grab.selectExited.AddListener(args =>
            {
                if (args.interactorObject == interacteurDuRetour) ArreterRetour(); // grip relâché pendant le retour
            });
        }

        private void OnDisable() => ArreterRetour();

        // --- Second bouton : pendant une prise à distance, le bouton principal ramène l'objet dans la main ---

        private void Update()
        {
            if (grab == null || !grab.isSelected || retour != null) return;
            foreach (var interacteur in grab.interactorsSelecting)
            {
                if (interacteur is XRSocketInteractor) continue;
                if (BoutonRetour.PresseCetteImage(interacteur.handedness)) { Ramener(interacteur); return; }
            }
        }

        /// <summary>
        /// Vrai si cet interacteur (rayon / near-far) tient l'objet à distance, au bout du rayon,
        /// et qu'on peut le ramener (pas un organe encore attaché, pas déjà en train de revenir).
        /// </summary>
        public bool PeutRamener(IXRSelectInteractor interacteur)
        {
            if (interacteur == null || interacteur is XRSocketInteractor || !Attirable || retour != null) return false;
            if (grab == null || !grab.isSelected || !interacteur.IsSelecting(grab)) return false;
            var attache = interacteur.transform.GetComponent<IInteractionAttachController>();
            return attache != null && attache.hasOffset;
        }

        /// <summary>Ramène dans la main l'objet tenu à distance par cet interacteur. Faux si rien à ramener.</summary>
        public bool Ramener(IXRSelectInteractor interacteur)
        {
            if (!PeutRamener(interacteur)) return false;
            var attache = interacteur.transform.GetComponent<IInteractionAttachController>();
            interacteurDuRetour = interacteur;
            Attractions++;
            XRBindings.PulseInteractor(interacteur.transform.gameObject, amplitudeAttraction, dureeVibration);
            retour = StartCoroutine(Retour(attache));
            return true;
        }

        /// <summary>
        /// Le point d'attache du rayon glisse jusqu'à la main en suivant ses mouvements : on voit l'objet venir.
        /// La rotation donnée à l'objet pendant la prise à distance (joystick) est gardée.
        /// </summary>
        private IEnumerator Retour(IInteractionAttachController attache)
        {
            Transform ancre = attache.GetOrCreateAnchorTransform();
            Transform main = attache.transformToFollow != null ? attache.transformToFollow : ancre.parent;
            Vector3 depart = main.InverseTransformPoint(ancre.position);
            float duree = Mathf.Clamp(depart.magnitude * dureeParMetre, 0.15f, 0.45f);
            for (float t = 0f; t < duree; t += Time.deltaTime)
            {
                if (main == null || ancre == null) break;
                float s = Mathf.SmoothStep(0f, 1f, t / duree);
                attache.MoveTo(main.TransformPoint(depart * (1f - s)));
                yield return null;
            }
            if (ancre != null)
            {
                Quaternion rotation = ancre.localRotation;
                if (attache is InteractionAttachController controleur) controleur.ResetOffset();
                else attache.MoveTo(ancre.parent.position);
                ancre.localRotation = rotation;
            }
            retour = null;
            interacteurDuRetour = null;
        }

        private void ArreterRetour()
        {
            if (retour != null) StopCoroutine(retour);
            retour = null;
            interacteurDuRetour = null;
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

        /// <summary>Saisie depuis cette main : note si elle se fait à distance (l'objet restera au bout du rayon).</summary>
        public void PreparerSaisie(Transform main)
        {
            if (grab == null || main == null) return;
            SaisieADistance = Attirable && Vector3.Distance(main.position, transform.position) > distanceTelekinesie;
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

        /// <summary>
        /// Mode de saisie à distance : l'objet reste au bout du rayon (il ne vole plus tout seul vers la main,
        /// c'est le bouton principal qui le ramène).
        /// </summary>
        public void MettreAJour()
        {
            if (grab == null) grab = GetComponent<XRGrabInteractable>();
            grab.farAttachMode = InteractableFarAttachMode.Far;
        }
    }

    /// <summary>
    /// Bouton principal de chaque manette (A à droite, X à gauche) : ramène à la main l'objet tenu à distance.
    /// Mêmes chemins que les actions XRI : marche avec OpenXR (Quest, PC) et le simulateur XR.
    /// </summary>
    public static class BoutonRetour
    {
        private static InputAction gauche, droite;
        private static bool appuiSimule;
        private static InteractorHandedness mainSimulee;

        /// <summary>Simule un appui sur le bouton de cette main, lu à la prochaine image (tests).</summary>
        public static void Simuler(InteractorHandedness main)
        {
            mainSimulee = main;
            appuiSimule = true;
        }

        public static bool PresseCetteImage(InteractorHandedness main)
        {
            if (appuiSimule && mainSimulee == main) { appuiSimule = false; return true; }
            InputAction action = Action(main);
            return action != null && action.WasPressedThisFrame();
        }

        private static InputAction Action(InteractorHandedness main)
        {
            switch (main)
            {
                case InteractorHandedness.Left:
                    return gauche ??= Creer("LeftHand");
                case InteractorHandedness.Right:
                    return droite ??= Creer("RightHand");
                default:
                    return null;
            }
        }

        private static InputAction Creer(string main)
        {
            var action = new InputAction($"Retour télékinésie {main}", InputActionType.Button, $"<XRController>{{{main}}}/{{PrimaryButton}}");
            action.Enable();
            return action;
        }
    }
}
