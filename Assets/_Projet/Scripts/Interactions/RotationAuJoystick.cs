using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace Projet.Interactions
{
    /// <summary>
    /// Objet tenu (en main, ou attrapé à distance par télékinésie) : le joystick de la main qui le tient le fait tourner.
    /// Gauche / droite : il tourne sur lui-même autour de la verticale. Haut / bas : il bascule vers l'avant / l'arrière
    /// (axe horizontal vu depuis le casque). Il tourne autour du point par lequel on le tient, et la rotation suit
    /// ensuite le poignet. Elle est oubliée au lâcher.
    ///
    /// Tant que l'objet est tenu, le joystick de cette main ne sert plus qu'à ça : téléportation, rotation par crans
    /// et rapprochement / éloignement au rayon sont coupés pour cette main, puis rendus quand on a lâché l'objet ET
    /// relâché le joystick (sinon on se retournerait d'un coup en lâchant l'objet le stick poussé).
    ///
    /// Transformateur de saisie XRI : posé à côté du XRGrabInteractable (le remplace sans rien changer d'autre que
    /// la rotation au joystick). La grenouille n'en a pas : elle reste à plat (GrenouilleAPlat).
    /// </summary>
    public class RotationAuJoystick : XRGeneralGrabTransformer
    {
        public enum Main { Aucune = -1, Gauche = 0, Droite = 1 }

        [Tooltip("Vitesse de rotation joystick à fond (degrés par seconde).")]
        public float vitesse = 150f;
        [Tooltip("En dessous de cette poussée du joystick, rien ne tourne (évite la dérive d'un stick usé).")]
        [Range(0f, 0.9f)] public float zoneMorte = 0.2f;

        /// <summary>Rotation ajoutée au joystick, exprimée dans le repère de la main (suit le poignet).</summary>
        public Quaternion RotationAjoutee { get; private set; } = Quaternion.identity;
        /// <summary>Main qui tient l'objet en ce moment (Aucune s'il est posé, dans un emplacement ou tenu à deux mains).</summary>
        public Main MainQuiTient { get; private set; } = Main.Aucune;

        private Main mainVerrouillee = Main.Aucune;

        // --- Saisie XRI ----------------------------------------------------------------------

        public override void OnGrab(XRGrabInteractable grabInteractable)
        {
            base.OnGrab(grabInteractable);
            RotationAjoutee = Quaternion.identity;
        }

        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
        {
            base.Process(grabInteractable, updatePhase, ref targetPose, ref localScale);
            if (RotationAjoutee == Quaternion.identity) return;
            Transform main = AttacheDeLaMain(grabInteractable);
            if (main == null) return;
            targetPose = Appliquer(targetPose, main.position, main.rotation, RotationAjoutee);
        }

        /// <summary>Tourne la pose de l'objet autour du point de prise (pivot), de la rotation ajoutée exprimée dans le repère de la main.</summary>
        public static Pose Appliquer(Pose pose, Vector3 pivot, Quaternion repereMain, Quaternion rotationAjoutee)
        {
            Quaternion monde = repereMain * rotationAjoutee * Quaternion.Inverse(repereMain);
            return new Pose(pivot + monde * (pose.position - pivot), monde * pose.rotation);
        }

        // --- Joystick ------------------------------------------------------------------------

        private XRGrabInteractable grab;

        private void Awake() => grab = GetComponent<XRGrabInteractable>();

        private void Update()
        {
            MainQuiTient = grab != null ? MainDe(grab) : Main.Aucune;
            if (MainQuiTient == Main.Aucune) RotationAjoutee = Quaternion.identity;

            // Verrou de la locomotion : pris dès qu'une main tient l'objet, rendu une fois l'objet lâché ET le joystick relâché.
            if (MainQuiTient != Main.Aucune && MainQuiTient != mainVerrouillee)
            {
                if (mainVerrouillee != Main.Aucune) VerrouJoystick.Liberer(mainVerrouillee, this); // passé dans l'autre main
                mainVerrouillee = MainQuiTient;
                VerrouJoystick.Prendre(mainVerrouillee, this);
            }
            else if (MainQuiTient == Main.Aucune && mainVerrouillee != Main.Aucune && JoystickAuRepos(mainVerrouillee))
            {
                VerrouJoystick.Liberer(mainVerrouillee, this);
                mainVerrouillee = Main.Aucune;
            }
            if (mainVerrouillee != Main.Aucune) VerrouJoystick.Maintenir(mainVerrouillee);
            if (MainQuiTient == Main.Aucune) return;

            Vector2 stick = AppliquerZoneMorte(Joystick.Lire(MainQuiTient), zoneMorte);
            if (stick == Vector2.zero) return;
            Transform attache = AttacheDeLaMain(grab);
            if (attache == null) return;
            RotationAjoutee = Tourner(RotationAjoutee, attache.rotation, stick, vitesse * Time.deltaTime, AxeHorizontalDuJoueur());
        }

        private void OnDisable()
        {
            if (mainVerrouillee != Main.Aucune) VerrouJoystick.Liberer(mainVerrouillee, this);
            mainVerrouillee = Main.Aucune;
            RotationAjoutee = Quaternion.identity;
        }

        /// <summary>
        /// Ajoute un pas de rotation : stick X autour de la verticale, stick Y autour de l'axe horizontal du joueur.
        /// Le résultat reste exprimé dans le repère de la main.
        /// </summary>
        public static Quaternion Tourner(Quaternion rotationAjoutee, Quaternion repereMain, Vector2 stick, float degres, Vector3 axeHorizontal)
        {
            Quaternion pas = Quaternion.AngleAxis(stick.x * degres, Vector3.up) * Quaternion.AngleAxis(stick.y * degres, axeHorizontal);
            return Quaternion.Normalize(Quaternion.Inverse(repereMain) * pas * repereMain * rotationAjoutee);
        }

        /// <summary>Axe « droite » du casque, à plat (pousser le stick vers le haut bascule le haut de l'objet loin du joueur).</summary>
        private static Vector3 AxeHorizontalDuJoueur()
        {
            Camera tete = Camera.main;
            if (tete == null) return Vector3.right;
            Vector3 droite = Vector3.ProjectOnPlane(tete.transform.right, Vector3.up);
            return droite.sqrMagnitude < 1e-4f ? Vector3.right : droite.normalized;
        }

        public static Vector2 AppliquerZoneMorte(Vector2 stick, float zoneMorte)
        {
            float force = stick.magnitude;
            if (force <= zoneMorte) return Vector2.zero;
            return stick / force * Mathf.Clamp01((force - zoneMorte) / (1f - zoneMorte));
        }

        private bool JoystickAuRepos(Main main) => Joystick.Lire(main).magnitude <= Mathf.Max(zoneMorte, 0.3f);

        /// <summary>Point d'attache de la main qui tient l'objet seule (pas un emplacement, pas deux mains).</summary>
        private static Transform AttacheDeLaMain(XRGrabInteractable grab)
        {
            if (grab == null || grab.interactorsSelecting.Count != 1) return null;
            IXRSelectInteractor interactor = grab.interactorsSelecting[0];
            if (interactor is XRSocketInteractor) return null;
            return interactor.GetAttachTransform(grab);
        }

        /// <summary>Vrai si cette main a son joystick réservé à la rotation de l'objet tenu.</summary>
        public bool JoystickReserve => mainVerrouillee != Main.Aucune;

        /// <summary>Main (gauche / droite) qui tient l'objet seule, sinon Aucune.</summary>
        public static Main MainDe(XRGrabInteractable grab)
        {
            if (grab == null || grab.interactorsSelecting.Count != 1) return Main.Aucune;
            IXRSelectInteractor interactor = grab.interactorsSelecting[0];
            if (interactor is XRSocketInteractor) return Main.Aucune;
            switch (interactor.handedness)
            {
                case InteractorHandedness.Left: return Main.Gauche;
                case InteractorHandedness.Right: return Main.Droite;
            }
            // Interacteur sans côté déclaré (tests, rig maison) : on regarde le nom de la manette.
            for (Transform t = interactor.transform; t != null; t = t.parent)
            {
                if (t.name.Contains("Left") || t.name.Contains("Gauche")) return Main.Gauche;
                if (t.name.Contains("Right") || t.name.Contains("Droite")) return Main.Droite;
            }
            return Main.Aucune;
        }

        // --- Lecture du joystick -------------------------------------------------------------

        /// <summary>Joystick de chaque manette (mêmes chemins que XRI : OpenXR, Quest, simulateur XR).</summary>
        public static class Joystick
        {
            private static InputAction[] actions;
            private static readonly Vector2?[] forces = new Vector2?[2];

            /// <summary>Force la valeur lue (tests). null rend la main au vrai joystick.</summary>
            public static void Forcer(Main main, Vector2? valeur)
            {
                if (main != Main.Aucune) forces[(int)main] = valeur;
            }

            public static Vector2 Lire(Main main)
            {
                if (main == Main.Aucune) return Vector2.zero;
                int i = (int)main;
                if (forces[i].HasValue) return forces[i].Value;
                if (actions == null)
                {
                    actions = new[]
                    {
                        new InputAction("Rotation objet LeftHand", InputActionType.Value, "<XRController>{LeftHand}/{Primary2DAxis}"),
                        new InputAction("Rotation objet RightHand", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}"),
                    };
                    foreach (var action in actions) action.Enable();
                }
                return actions[i].controls.Count > 0 ? actions[i].ReadValue<Vector2>() : Vector2.zero;
            }
        }
    }

    /// <summary>
    /// Coupe, pour une main, toutes les actions XRI branchées sur son joystick (téléportation, rotation par crans,
    /// déplacement, rapprochement / rotation au rayon, défilement d'interface), puis rallume celles qui l'étaient.
    /// Le gestionnaire de manette des Starter Assets peut les rallumer de lui-même : on les recoupe à chaque image.
    /// </summary>
    public static class VerrouJoystick
    {
        private static readonly HashSet<Object>[] tenants = { new HashSet<Object>(), new HashSet<Object>() };
        private static readonly List<InputAction>[] coupees = { new List<InputAction>(), new List<InputAction>() };
        private static readonly List<InputAction> allumees = new List<InputAction>();

        public static bool EstVerrouillee(RotationAuJoystick.Main main) => main != RotationAuJoystick.Main.Aucune && tenants[(int)main].Count > 0;

        /// <summary>Actions coupées en ce moment pour cette main (tests).</summary>
        public static IReadOnlyList<InputAction> Coupees(RotationAuJoystick.Main main) => coupees[(int)main];

        public static void Prendre(RotationAuJoystick.Main main, Object tenant)
        {
            if (main == RotationAuJoystick.Main.Aucune || tenant == null) return;
            int i = (int)main;
            bool premier = tenants[i].Count == 0;
            tenants[i].Add(tenant);
            if (premier) Maintenir(main);
        }

        /// <summary>Coupe les actions du joystick de cette main encore allumées (à appeler à chaque image tant que l'objet est tenu).</summary>
        public static void Maintenir(RotationAuJoystick.Main main)
        {
            if (!EstVerrouillee(main)) return;
            int i = (int)main;
            allumees.Clear();
            InputSystem.ListEnabledActions(allumees);
            foreach (InputAction action in allumees)
            {
                if (!SurLeJoystick(action, main)) continue;
                action.Disable();
                if (!coupees[i].Contains(action)) coupees[i].Add(action);
            }
        }

        public static void Liberer(RotationAuJoystick.Main main, Object tenant)
        {
            if (main == RotationAuJoystick.Main.Aucune) return;
            int i = (int)main;
            tenants[i].Remove(tenant);
            tenants[i].RemoveWhere(t => t == null); // objets détruits pendant qu'ils étaient tenus
            if (tenants[i].Count > 0) return;
            foreach (InputAction action in coupees[i])
                action?.Enable();
            coupees[i].Clear();
        }

        /// <summary>
        /// Vrai pour une action XRI de locomotion ou d'interaction liée au joystick de cette main.
        /// Les actions de suivi de la manette (animation du stick) et les nôtres ne sont pas touchées.
        /// </summary>
        public static bool SurLeJoystick(InputAction action, RotationAuJoystick.Main main)
        {
            InputActionMap carte = action.actionMap;
            if (carte == null) return false; // action isolée (la nôtre, celles des mains virtuelles)
            if (!carte.name.Contains("Locomotion") && !carte.name.Contains("Interaction")) return false;
            string cote = main == RotationAuJoystick.Main.Gauche ? "LeftHand" : "RightHand";
            foreach (InputBinding binding in action.bindings)
            {
                string chemin = binding.effectivePath;
                if (string.IsNullOrEmpty(chemin) || !chemin.Contains(cote)) continue;
                if (chemin.Contains("Primary2DAxis") || chemin.Contains("thumbstick") || chemin.Contains("joystick")) return true;
            }
            return false;
        }
    }
}
