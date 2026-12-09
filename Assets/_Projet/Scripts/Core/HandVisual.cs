using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Projet.Core
{
    public enum HandSide { Left, Right }

    /// <summary>
    /// Main virtuelle construite avec des formes simples (paume, 5 doigts articulés, poignet), sans modèle 3D externe.
    /// Les doigts se plient avec la manette : bouton de saisie (grip) = majeur, annulaire, auriculaire ;
    /// gâchette = index ; le pouce suit le plus fort des deux.
    /// Repère local : doigts vers +Z, dos de la main vers +Y, paume vers -Y, poignet à l'origine.
    /// À remplacer plus tard par un vrai modèle (SkinnedMeshRenderer) si besoin : GloveSwap marche avec les deux.
    /// </summary>
    public class HandVisual : MonoBehaviour
    {
        public HandSide side = HandSide.Left;
        [Tooltip("Matériau de la peau (remplacé par celui des gants à l'étape Hygiène).")]
        public Material material;
        [Tooltip("Lit le grip et la gâchette de la manette (désactivé dans les tests).")]
        public bool readControllerInput = true;
        [Tooltip("Vitesse de fermeture des doigts (1/s).")]
        public float curlSpeed = 14f;

        /// <summary>Fermeture actuelle (0 = main ouverte, 1 = poing) : majeur/annulaire/auriculaire.</summary>
        public float GripCurl { get; private set; }
        /// <summary>Fermeture actuelle de l'index.</summary>
        public float IndexCurl { get; private set; }
        public IReadOnlyList<Renderer> Renderers => renderers;
        /// <summary>Pose de l'objet tenu (null : la main suit les boutons de la manette).</summary>
        public PoseDeMain PoseTenue { get; private set; }
        /// <summary>Gâchette pressée par le joueur (0 à 1), même quand la main a la pose d'un objet tenu.</summary>
        public float Gachette => targetTrigger;

        /// <summary>
        /// Main virtuelle de la manette qui porte cet interacteur (l'interacteur et la main sont tous deux sous la manette).
        /// </summary>
        public static HandVisual DeLInteracteur(GameObject interacteur)
        {
            for (Transform t = interacteur != null ? interacteur.transform : null; t != null; t = t.parent)
                foreach (Transform enfant in t)
                {
                    var main = enfant.GetComponent<HandVisual>();
                    if (main != null) return main;
                }
            return null;
        }

        /// <summary>Fermeture actuelle du pouce.</summary>
        public float ThumbCurl { get; private set; }
        public bool IsBuilt => palm != null;

        private const float FingerThickness = 0.018f;
        private static readonly Vector3 MaxPhalanxAngles = new Vector3(65f, 95f, 70f);

        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<Transform[]> gripFingers = new List<Transform[]>();
        private Transform[] indexFinger;
        private Transform[] thumb;
        private Transform palm;
        private float targetGrip, targetTrigger;
        private InputAction gripAction, triggerAction;

        /// <summary>Joints de l'index (base → bout), exposé pour les tests.</summary>
        public Transform IndexBase => indexFinger?[0];
        /// <summary>Joint de base du majeur, exposé pour les tests.</summary>
        public Transform MiddleBase => gripFingers.Count > 0 ? gripFingers[0][0] : null;

        private void Awake() => Build();

        private void OnEnable()
        {
            if (!readControllerInput) return;
            string hand = side == HandSide.Left ? "LeftHand" : "RightHand";
            // Mêmes chemins que les actions par défaut de XRI : marche avec OpenXR (Quest, PC) et le simulateur XR.
            gripAction = new InputAction($"Grip {hand}", InputActionType.Value, $"<XRController>{{{hand}}}/{{Grip}}");
            triggerAction = new InputAction($"Trigger {hand}", InputActionType.Value, $"<XRController>{{{hand}}}/{{Trigger}}");
            gripAction.Enable();
            triggerAction.Enable();
        }

        private void OnDisable()
        {
            gripAction?.Dispose();
            triggerAction?.Dispose();
            gripAction = triggerAction = null;
        }

        private void Update()
        {
            // Ne lit que si une manette est branchée : sinon SetInput (tests, scripts) garde la main.
            if (gripAction != null && gripAction.controls.Count > 0) targetGrip = gripAction.ReadValue<float>();
            if (triggerAction != null && triggerAction.controls.Count > 0) targetTrigger = triggerAction.ReadValue<float>();
            Animate(Time.deltaTime);
        }

        /// <summary>Force les valeurs d'entrée (tests, ou script qui pilote la main).</summary>
        public void SetInput(float grip, float trigger)
        {
            targetGrip = Mathf.Clamp01(grip);
            targetTrigger = Mathf.Clamp01(trigger);
        }

        /// <summary>La main tient un objet : elle prend sa pose (si l'objet en a une).</summary>
        public void Tenir(GameObject objet)
        {
            PoseDeMain pose = objet != null ? objet.GetComponentInParent<PoseDeMain>() : null;
            if (pose != null) PoseTenue = pose;
        }

        /// <summary>La main lâche l'objet : elle suit à nouveau les boutons.</summary>
        public void Lacher(GameObject objet)
        {
            PoseDeMain pose = objet != null ? objet.GetComponentInParent<PoseDeMain>() : null;
            if (pose == null || pose == PoseTenue) PoseTenue = null;
        }

        /// <summary>Applique les valeurs d'entrée tout de suite, sans lissage (tests).</summary>
        public void SnapToInput() => Animate(float.PositiveInfinity);

        public void SetMaterial(Material newMaterial)
        {
            material = newMaterial;
            foreach (Renderer r in renderers) r.sharedMaterial = newMaterial;
        }

        private void Animate(float deltaTime)
        {
            if (!IsBuilt) return;
            float step = float.IsInfinity(deltaTime) ? 1f : 1f - Mathf.Exp(-curlSpeed * deltaTime);
            if (PoseTenue == null && !ReferenceEquals(PoseTenue, null)) PoseTenue = null; // objet détruit
            float grip = PoseTenue != null ? PoseTenue.grip : targetGrip;
            float trigger = PoseTenue != null ? PoseTenue.index : targetTrigger;
            float thumbTarget = PoseTenue != null ? PoseTenue.pouce : Mathf.Max(targetGrip, targetTrigger) * 0.8f;
            GripCurl = Mathf.Lerp(GripCurl, grip, step);
            IndexCurl = Mathf.Lerp(IndexCurl, trigger, step);
            ThumbCurl = Mathf.Lerp(ThumbCurl, thumbTarget, step);

            foreach (Transform[] finger in gripFingers) Curl(finger, GripCurl);
            Curl(indexFinger, IndexCurl);

            float thumbCurl = ThumbCurl;
            float s = side == HandSide.Left ? 1f : -1f;
            thumb[0].localRotation = Quaternion.Euler(thumbCurl * 15f, -s * thumbCurl * 35f, 0f);
            thumb[1].localRotation = Quaternion.Euler(thumbCurl * 35f, 0f, 0f);
            thumb[2].localRotation = Quaternion.Euler(thumbCurl * 50f, 0f, 0f);
        }

        private static void Curl(Transform[] joints, float curl)
        {
            for (int i = 0; i < joints.Length; i++)
                joints[i].localRotation = Quaternion.Euler(curl * MaxPhalanxAngles[i], 0f, 0f);
        }

        // --- Construction -------------------------------------------------------------------

        public void Build()
        {
            if (IsBuilt) return;
            float s = side == HandSide.Left ? 1f : -1f; // côté du pouce : +X pour la main gauche

            palm = Part(PrimitiveType.Sphere, "Paume", transform, new Vector3(0, 0, 0.05f), new Vector3(0.085f, 0.03f, 0.1f));
            Part(PrimitiveType.Sphere, "Poignet", transform, new Vector3(0, 0, 0.0f), new Vector3(0.062f, 0.034f, 0.06f));

            // Index, majeur, annulaire, auriculaire : position de la base (x, z) et longueur des 3 phalanges.
            indexFinger = Finger("Index", new Vector3(s * 0.029f, 0, 0.092f), 0f, new[] { 0.040f, 0.025f, 0.020f }, 1f);
            gripFingers.Add(Finger("Majeur", new Vector3(s * 0.009f, 0, 0.097f), 0f, new[] { 0.045f, 0.028f, 0.022f }, 1f));
            gripFingers.Add(Finger("Annulaire", new Vector3(-s * 0.011f, 0, 0.093f), -s * 4f, new[] { 0.042f, 0.026f, 0.020f }, 0.95f));
            gripFingers.Add(Finger("Auriculaire", new Vector3(-s * 0.029f, 0, 0.083f), -s * 9f, new[] { 0.032f, 0.020f, 0.018f }, 0.85f));

            // Pouce : part du bas de la paume, vers l'avant et vers l'extérieur, un peu sous la paume.
            thumb = Finger("Pouce", new Vector3(s * 0.033f, -0.008f, 0.03f), s * 50f, new[] { 0.038f, 0.032f, 0.026f }, 1.15f);
            thumb[0].parent.localRotation *= Quaternion.Euler(12f, 0, s * -35f);

            if (material != null) SetMaterial(material);
            Animate(float.PositiveInfinity);
        }

        private Transform[] Finger(string name, Vector3 basePosition, float yaw, float[] lengths, float thicknessScale)
        {
            // Pivot d'écart : oriente le doigt (vers l'extérieur pour l'auriculaire, le pouce…) ;
            // les phalanges dessous ne tournent que sur X pour se plier.
            var spread = new GameObject($"{name}_Ecart").transform;
            spread.SetParent(transform, false);
            spread.localPosition = basePosition;
            spread.localRotation = Quaternion.Euler(0, yaw, 0);

            var joints = new Transform[lengths.Length];
            Transform parent = spread;
            float thickness = FingerThickness * thicknessScale;
            for (int i = 0; i < lengths.Length; i++)
            {
                var joint = new GameObject($"{name}_{i + 1}").transform;
                joint.SetParent(parent, false);
                joint.localPosition = i == 0 ? Vector3.zero : new Vector3(0, 0, lengths[i - 1]);
                float t = thickness * (1f - 0.08f * i);
                // Capsule Unity : axe Y, hauteur 2, rayon 0.5 → couchée sur Z et mise à la bonne longueur.
                Part(PrimitiveType.Capsule, "Phalange", joint, new Vector3(0, 0, lengths[i] * 0.5f),
                    new Vector3(t, (lengths[i] + t * 0.5f) * 0.5f, t), Quaternion.Euler(90, 0, 0));
                joints[i] = joint;
                parent = joint;
            }
            return joints;
        }

        private Transform Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Quaternion? rotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            // Pas de collider : la main ne doit pas pousser la grenouille ni gêner les interacteurs XRI.
            Collider c = go.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderers.Add(r);
            return go.transform;
        }
    }
}
