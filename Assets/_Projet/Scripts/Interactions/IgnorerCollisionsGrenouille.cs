using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Interactions
{
    /// <summary>
    /// Sur un instrument saisissable (déplacé par la physique, « Velocity Tracking ») : il bute sur la table,
    /// la planche et le sol, mais passe à travers la grenouille, pour que le scalpel, les ciseaux et les épingles
    /// atteignent les points d'incision, de section et les emplacements comme avant.
    /// Unity oublie IgnoreCollision quand un collider est désactivé : on le réapplique à chaque saisie.
    /// </summary>
    public class IgnorerCollisionsGrenouille : MonoBehaviour
    {
        public string nomGrenouille = "Grenouille";
        public Transform grenouille;

        private void Start()
        {
            if (grenouille == null)
            {
                GameObject go = GameObject.Find(nomGrenouille);
                if (go != null) grenouille = go.transform;
            }
            Appliquer();
            var grab = GetComponent<XRGrabInteractable>();
            if (grab != null) grab.selectEntered.AddListener(_ => Appliquer());
        }

        /// <summary>Ignore les collisions entre cet objet et toutes les parties de la grenouille. Renvoie le nombre de paires.</summary>
        public int Appliquer()
        {
            if (grenouille == null) return 0;
            int paires = 0;
            Collider[] miens = GetComponentsInChildren<Collider>(true);
            foreach (Collider sien in grenouille.GetComponentsInChildren<Collider>(true))
            {
                if (sien.isTrigger) continue;
                foreach (Collider mien in miens)
                {
                    if (mien.isTrigger) continue;
                    Physics.IgnoreCollision(mien, sien, true);
                    paires++;
                }
            }
            return paires;
        }
    }
}
