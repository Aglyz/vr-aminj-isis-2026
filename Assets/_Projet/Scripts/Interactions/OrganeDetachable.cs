using System;
using System.Collections;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Interactions
{
    /// <summary>
    /// Organe qu'on peut détacher puis saisir, un par un.
    ///
    /// Tant qu'il est attaché : il ne bouge pas. Le saisir (grip) l'identifie seulement (OrganInfo),
    /// et il reprend sa place exacte au lâcher, même si la grenouille a bougé entre-temps.
    /// Couper son point d'attache (PointSection) avec le scalpel ou les ciseaux le libère, à partir de
    /// l'étape « etapeDecoupe » : il suit alors la main, et retombe quand on le lâche. S'il est perdu
    /// (tombé par terre ou trop loin), il revient à sa place dans la grenouille.
    ///
    /// À mettre sur l'organe avec un XRGrabInteractable et un Rigidbody.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class OrganeDetachable : MonoBehaviour
    {
        /// <summary>Un organe vient d'être détaché.</summary>
        public static event Action<OrganeDetachable> Detache;

        [Tooltip("Point d'attache à couper (objet avec un PointSection). Désactivé une fois coupé.")]
        public GameObject pointSection;

        [Tooltip("Étape à partir de laquelle on peut couper (évite une découpe par accident pendant l'incision).")]
        public string etapeDecoupe = "identifier";

        [Tooltip("En dessous de cette hauteur (m), l'organe lâché est considéré comme perdu.")]
        public float hauteurMin = 0.5f;
        [Tooltip("Au-delà de cette distance de sa place (m), l'organe lâché est considéré comme perdu.")]
        public float distanceMax = 1.5f;
        [Tooltip("Temps (s) avant que l'organe perdu revienne à sa place.")]
        public float delaiRetour = 2f;

        [Tooltip("Modèle montré une fois coupé : l'organe avec le bout de liaison qui lui reste (vide : inchangé).")]
        public Mesh maillageDetache;
        [Tooltip("Matériaux de maillageDetache (ceux de l'organe + celui du bout de liaison).")]
        public Material[] materiauxDetache;

        [Tooltip("Son de la section (vide : son de découpe procédural, comme l'incision).")]
        public AudioClip sonCoupe;
        [Tooltip("Petite vibration des manettes quand la liaison cède.")]
        public float vibrationCoupe = 0.45f;

        [Tooltip("Petit sursaut de l'organe quand sa liaison cède (grossit puis revient), pour montrer qu'il est libre.")]
        public float sursaut = 0.1f;
        public float dureeSursaut = 0.3f;

        public UnityEvent onDetache = new UnityEvent();

        /// <summary>Son joué à la dernière section (tests).</summary>
        public AudioClip DernierSonCoupe { get; private set; }
        /// <summary>Nombre de manettes qui ont vibré à la dernière section (tests).</summary>
        public int DernieresVibrations { get; private set; }

        public bool EstDetache { get; private set; }
        public int Retours { get; private set; }

        private Rigidbody body;
        private XRGrabInteractable grab;
        private Transform parentInitial;
        private Vector3 positionInitiale;
        private Quaternion rotationInitiale;
        private float perduDepuis = -1f;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            grab = GetComponent<XRGrabInteractable>();
            parentInitial = transform.parent;
            positionInitiale = transform.localPosition;
            rotationInitiale = transform.localRotation;
            Fixer();
            if (grab != null)
            {
                grab.throwOnDetach = false;
                grab.movementType = XRBaseInteractable.MovementType.Kinematic;
                // Tenu là où on l'attrape (un lobe du foie, le bout de l'intestin), sans se recentrer dans la main.
                grab.useDynamicAttach = true;
                grab.attachEaseInTime = 0.05f;
            }
        }

        private void Start()
        {
            if (grab != null)
            {
                grab.selectEntered.AddListener(_ => { if (EstDetache) IgnorerGrenouille(true); });
                // Lâché parce que l'organe est désactivé ou détruit (fin de scène) : plus rien à reposer.
                // (isActiveAndEnabled reste vrai pendant la désactivation : on lit l'objet lui-même.)
                grab.selectExited.AddListener(_ => { if (enabled && gameObject.activeInHierarchy) StartCoroutine(ApresLacher()); });
            }
        }

        /// <summary>
        /// Organe détaché tenu en main : il passe à travers la grenouille (pour sortir de la cavité)
        /// mais bute sur la table, la planche et le sol. Au lâcher, il retrouve ses collisions avec la grenouille
        /// pour se poser sur la cavité.
        /// </summary>
        private void IgnorerGrenouille(bool ignorer)
        {
            Transform racine = parentInitial;
            while (racine != null && racine.parent != null) racine = racine.parent; // la grenouille
            if (racine == null) return;
            Collider[] miens = GetComponentsInChildren<Collider>(true);
            foreach (Collider sien in racine.GetComponentsInChildren<Collider>(true))
            {
                if (sien.isTrigger || sien.transform.IsChildOf(transform)) continue;
                foreach (Collider mien in miens)
                    if (!mien.isTrigger) Physics.IgnoreCollision(mien, sien, ignorer);
            }
        }

        /// <summary>
        /// Vrai si on peut couper maintenant : étape de découpe atteinte (ou pas de scénario), organe visible
        /// (sorti de sous la peau) et pas caché sous un autre organe (OrganeRecouvert).
        /// </summary>
        public bool PeutEtreCoupe
        {
            get
            {
                ScenarioManager manager = ScenarioManager.Instance;
                if (manager != null && !string.IsNullOrEmpty(etapeDecoupe) && manager.IsAhead(etapeDecoupe)) return false;
                if (TryGetComponent(out OrganeRecouvert recouvert) && !recouvert.EstDecouvert) return false;
                // Encore sous la peau (OrganesSousLaPeau) : invisible, il ne se coupe pas.
                if (TryGetComponent(out Renderer rendu) && !rendu.enabled) return false;
                return true;
            }
        }

        /// <summary>Place de l'organe dans la grenouille (position monde actuelle de sa place d'origine).</summary>
        public Vector3 PositionMaison => parentInitial != null ? parentInitial.TransformPoint(positionInitiale) : positionInitiale;

        /// <summary>
        /// Coupe le point d'attache : l'organe devient libre et suit la main quand on le saisit.
        /// Sans effet avant l'étape de découpe (ou sur un organe encore caché) : rien n'est coupé en avance.
        /// </summary>
        public void Couper()
        {
            if (EstDetache || !PeutEtreCoupe) return;
            EstDetache = true;
            Vector3 ou = pointSection != null ? pointSection.transform.position : transform.position;
            if (pointSection != null) pointSection.SetActive(false);
            // Retour de la section : petit « clac » de découpe à l'endroit coupé et vibration courte.
            DernierSonCoupe = sonCoupe != null ? sonCoupe : Core.ProceduralAudio.Cut(name.GetHashCode());
            AudioSource.PlayClipAtPoint(DernierSonCoupe, ou, 0.8f);
            DernieresVibrations = XRBindings.PulseControllers(vibrationCoupe, 0.08f);
            if (maillageDetache != null && TryGetComponent(out MeshFilter filtre))
            {
                filtre.sharedMesh = maillageDetache; // le collider garde la forme de l'organe seul
                if (materiauxDetache != null && materiauxDetache.Length > 0 && TryGetComponent(out Renderer rendu))
                    rendu.sharedMaterials = materiauxDetache;
            }
            if (isActiveAndEnabled && sursaut > 0f && dureeSursaut > 0f) StartCoroutine(Sursaut());
            if (grab != null)
            {
                grab.trackPosition = true;
                grab.trackRotation = true;
                // Déplacé par la physique : ne traverse plus la table quand on le tient.
                grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            }
            body.maxAngularVelocity = 50f; // suit les rotations rapides du poignet (Unity : 7 rad/s)
            var telekinesie = GetComponent<Telekinesie>();
            if (telekinesie != null) telekinesie.MettreAJour(); // détaché : on peut l'attirer à la main de loin
            ReprendreEnMain();
            onDetache.Invoke();
            Detache?.Invoke(this);
            Core.GameEvents.RaiseInfo("Organe détaché", "Saisis-le pour le sortir et l'observer.");
        }

        /// <summary>
        /// Organe coupé pendant qu'une main le tenait encore attaché (pour l'identifier) : XRI garde les réglages
        /// de la prise d'avant (immobile), et l'organe coupé ne suivait pas la main. On relâche et on reprend
        /// aussitôt avec la même main, cette fois avec les réglages d'un organe libre.
        /// </summary>
        private void ReprendreEnMain()
        {
            if (grab == null || !grab.isSelected || grab.interactionManager == null) return;
            var mains = new System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor>(grab.interactorsSelecting);
            foreach (var main in mains)
            {
                if (main is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) continue;
                var objet = (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab;
                grab.interactionManager.SelectExit(main, objet);
                if (main.isSelectActive) grab.interactionManager.SelectEnter(main, objet);
            }
        }

        /// <summary>Vrai pendant le sursaut qui suit la section (tests).</summary>
        public bool EnSursaut { get; private set; }

        /// <summary>L'organe grossit un instant puis revient exactement à sa taille : « il est libre ».</summary>
        private IEnumerator Sursaut()
        {
            EnSursaut = true;
            Vector3 taille = transform.localScale;
            Transform parent = transform.parent;
            float facteur = 1f;
            for (float t = 0f; t < dureeSursaut; t += Time.deltaTime)
            {
                // Lâché pendant le sursaut (changement de parent) : on repart de la taille actuelle sans le sursaut.
                if (transform.parent != parent) { taille = transform.localScale / facteur; parent = transform.parent; }
                facteur = 1f + sursaut * Mathf.Sin(Mathf.PI * t / dureeSursaut);
                transform.localScale = taille * facteur;
                yield return null;
            }
            if (transform.parent != parent) taille = transform.localScale / facteur;
            transform.localScale = taille;
            EnSursaut = false;
        }

        /// <summary>Remet l'organe à sa place dans la grenouille, immobile (reste détaché).</summary>
        public void RemettreEnPlace()
        {
            perduDepuis = -1f;
            Fixer();
            if (EstDetache && grab != null) { grab.trackPosition = true; grab.trackRotation = true; }
            transform.SetParent(parentInitial, false);
            transform.localPosition = positionInitiale;
            transform.localRotation = rotationInitiale;
        }

        private void Fixer()
        {
            body.collisionDetectionMode = CollisionDetectionMode.Discrete; // le continu n'existe pas en cinématique
            body.isKinematic = true;
            body.useGravity = false;
            if (grab != null && !EstDetache)
            {
                grab.trackPosition = false; // attaché : la saisie identifie sans déplacer
                grab.trackRotation = false;
            }
        }

        // XRI remet le Rigidbody dans son état d'avant la saisie au lâcher : on attend un pas de physique.
        private IEnumerator ApresLacher()
        {
            yield return new WaitForFixedUpdate();
            if (grab != null && grab.isSelected) yield break;
            if (!EstDetache)
            {
                // Attaché : XRI a pu le sortir de la grenouille pendant la saisie ; il reprend sa place exacte.
                RemettreEnPlace();
                yield break;
            }
            // Détaché : il ne suit plus la grenouille, et retombe (sur la cavité, la planche ou la table).
            IgnorerGrenouille(false);
            transform.SetParent(null, true);
            if (body.isKinematic) body.isKinematic = false;
            body.useGravity = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void Update()
        {
            if (!EstDetache || body.isKinematic || (grab != null && grab.isSelected) || !EstPerdu())
            {
                perduDepuis = -1f;
                return;
            }
            if (perduDepuis < 0f) perduDepuis = Time.time;
            else if (Time.time - perduDepuis >= delaiRetour)
            {
                Retours++;
                RemettreEnPlace();
            }
        }

        private bool EstPerdu()
        {
            return transform.position.y < hauteurMin || Vector3.Distance(transform.position, PositionMaison) > distanceMax;
        }

        /// <summary>Retire les abonnés (tests automatiques).</summary>
        public static void ClearListeners() => Detache = null;
    }
}
