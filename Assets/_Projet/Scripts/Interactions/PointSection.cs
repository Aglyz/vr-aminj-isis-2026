using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Point d'attache d'un organe (petite sphère « Is Trigger », enfant de l'organe).
    /// Quand le scalpel (ScalpelTip) ou les ciseaux (LameCoupante) le traversent, l'organe est détaché.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PointSection : MonoBehaviour
    {
        public OrganeDetachable organe;

        private void Awake()
        {
            if (organe == null) organe = GetComponentInParent<OrganeDetachable>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (organe == null || organe.EstDetache) return;
            if (other.GetComponentInParent<ScalpelTip>() == null && other.GetComponentInParent<LameCoupante>() == null) return;
            organe.Couper();
        }
    }

}
