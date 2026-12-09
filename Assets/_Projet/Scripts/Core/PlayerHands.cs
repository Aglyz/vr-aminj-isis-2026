using System.Collections.Generic;
using Projet.Interactions;
using UnityEngine;

namespace Projet.Core
{
    /// <summary>
    /// Remplace les manettes visibles par des mains virtuelles animées (voir HandVisual).
    /// Au démarrage, cherche « Left Controller » et « Right Controller » du XR Origin (Starter Assets XRI),
    /// cache leur modèle de manette (« … Controller Visual ») et y accroche une main.
    /// Les interacteurs XRI (rayon, saisie directe, poke) ne sont pas touchés : seule l'apparence change.
    /// </summary>
    public class PlayerHands : MonoBehaviour
    {
        public Material skinMaterial;
        public bool hideControllerModels = true;
        public string leftControllerName = "Left Controller";
        public string rightControllerName = "Right Controller";

        [Header("Placement de la main par rapport à la manette (main gauche ; la droite est en miroir)")]
        [Tooltip("Décalage du poignet dans le repère de la manette (m). Ajuste si la main flotte à côté de la manette.")]
        public Vector3 positionOffset = new Vector3(-0.025f, 0f, -0.055f);
        [Tooltip("Rotation de la main dans le repère de la manette. Z = 90 : paume tournée vers l'intérieur.")]
        public Vector3 rotationOffset = new Vector3(0f, 0f, 90f);

        [Header("Retour haptique de la prise (seulement la main concernée)")]
        [Tooltip("Petit « tac » quand la main attrape un objet.")]
        public float grabPulseAmplitude = 0.3f;
        public float grabPulseDuration = 0.05f;
        [Tooltip("Tic plus léger quand la main lâche l'objet.")]
        public float releasePulseAmplitude = 0.12f;
        public float releasePulseDuration = 0.03f;

        [Tooltip("Effleurement quand la main arrive à portée d'un objet à saisir (pas au rayon, de loin).")]
        public float hoverPulseAmplitude = 0.08f;
        public float hoverPulseDuration = 0.02f;
        [Tooltip("Distance (m) entre la main et l'objet en dessous de laquelle on sent qu'il est à portée.")]
        public float hoverPulseRange = 0.15f;
        [Tooltip("Délai minimal entre deux effleurements d'une même main (s).")]
        public float hoverPulseCooldown = 0.25f;

        /// <summary>Nombre d'effleurements « à portée » demandés (tests).</summary>
        public int HoverPulseCount { get; private set; }

        /// <summary>Nombre de vibrations de prise / lâcher demandées (tests).</summary>
        public int GrabPulseCount { get; private set; }
        public int ReleasePulseCount { get; private set; }

        private readonly List<HandVisual> hands = new List<HandVisual>();
        public IReadOnlyList<HandVisual> Hands => hands;

        private void Start() => Setup();

        /// <summary>Crée les mains si ce n'est pas déjà fait. Renvoie le nombre de mains présentes.</summary>
        public int Setup()
        {
            if (hands.Count > 0) return hands.Count;
            AddHand(leftControllerName, HandSide.Left);
            AddHand(rightControllerName, HandSide.Right);
            if (hands.Count == 0)
                Debug.LogWarning($"[PlayerHands] Aucune manette « {leftControllerName} » / « {rightControllerName} » trouvée : pas de mains virtuelles.", this);
            return hands.Count;
        }

        /// <summary>Change le matériau des deux mains (appelé par GloveSwap à l'étape Hygiène).</summary>
        public void SetMaterial(Material material)
        {
            skinMaterial = material;
            foreach (HandVisual hand in hands) hand.SetMaterial(material);
        }

        /// <summary>Distance entre la manette et le point le plus proche de l'objet (ses colliders), sinon son centre.</summary>
        public static float DistanceMainObjet(Transform manette, GameObject objet)
        {
            float best = float.PositiveInfinity;
            foreach (Collider c in objet.GetComponentsInChildren<Collider>())
            {
                if (!c.enabled || c.isTrigger) continue;
                best = Mathf.Min(best, Vector3.Distance(manette.position, c.ClosestPoint(manette.position)));
            }
            return float.IsInfinity(best) ? Vector3.Distance(manette.position, objet.transform.position) : best;
        }

        private static bool IsUnder(Transform t, string name, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name.Contains(name)) return true;
            return false;
        }

        private void AddHand(string controllerName, HandSide side)
        {
            GameObject controller = GameObject.Find(controllerName);
            if (controller == null) return;

            if (hideControllerModels)
                foreach (Transform child in controller.GetComponentsInChildren<Transform>(true))
                    if (child.name.Contains("Controller Visual")) child.gameObject.SetActive(false);
            if (hideControllerModels)
                // La sphère grise du poke (« Poke Point ») tomberait au creux de la paume : on cache son rendu
                // mais on garde l'objet, qui sert de point d'attache à l'interacteur.
                foreach (Renderer r in controller.GetComponentsInChildren<Renderer>(true))
                    if (r.GetComponentInParent<HandVisual>(true) == null && IsUnder(r.transform, "Poke Point", controller.transform))
                        r.enabled = false;

            float s = side == HandSide.Left ? 1f : -1f;
            var go = new GameObject(side == HandSide.Left ? "Main_Gauche" : "Main_Droite");
            go.SetActive(false); // configure avant Awake/OnEnable
            go.transform.SetParent(controller.transform, false);
            go.transform.localPosition = new Vector3(positionOffset.x * s, positionOffset.y, positionOffset.z);
            go.transform.localRotation = Quaternion.Euler(rotationOffset.x, rotationOffset.y * s, rotationOffset.z * s);

            var hand = go.AddComponent<HandVisual>();
            hand.side = side;
            hand.material = skinMaterial;
            go.SetActive(true);
            hands.Add(hand);

            // La main prend la pose de l'objet qu'elle tient (scalpel en crayon, pince en pincée…).
            // et la manette de cette main seulement vibre un peu à la prise et au lâcher.
            GameObject controllerGo = controller;
            XRBindings.BindInteractorsSelect(controller,
                objet =>
                {
                    hand.Tenir(objet);
                    if (XRBindings.IsGrabbable(objet) && XRBindings.PulseInteractor(controllerGo, grabPulseAmplitude, grabPulseDuration))
                        GrabPulseCount++;
                },
                objet =>
                {
                    hand.Lacher(objet);
                    if (XRBindings.IsGrabbable(objet) && XRBindings.PulseInteractor(controllerGo, releasePulseAmplitude, releasePulseDuration))
                        ReleasePulseCount++;
                });

            // Effleurement : la main sent qu'un objet est à portée de saisie, sans regarder (pas pour le rayon, de loin).
            float lastHover = float.NegativeInfinity;
            XRBindings.BindInteractorsHover(controller, objet =>
            {
                if (!XRBindings.IsGrabbable(objet) || XRBindings.IsSelectedNow(objet)) return;
                if (Time.time - lastHover < hoverPulseCooldown) return;
                if (DistanceMainObjet(hand.transform.parent, objet) > hoverPulseRange) return;
                if (XRBindings.PulseInteractor(controllerGo, hoverPulseAmplitude, hoverPulseDuration))
                {
                    lastHover = Time.time;
                    HoverPulseCount++;
                }
            });
        }
    }
}
