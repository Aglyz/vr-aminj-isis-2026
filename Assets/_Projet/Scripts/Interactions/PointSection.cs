using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Point d'attache d'un organe (petite sphère « Is Trigger », enfant de l'organe).
    /// Quand le scalpel (ScalpelTip) ou les ciseaux (LameCoupante) le traversent, l'organe est détaché,
    /// seulement à partir de l'étape de découpe de l'organe (OrganeDetachable.etapeDecoupe).
    /// Placé à côté de l'organe (pas en enfant) : il n'est ni surligné ni saisi avec lui.
    /// Rien n'est coupé en avance : ni avant l'étape de découpe, ni tant que l'organe est sous la peau
    /// ou caché sous un autre organe (OrganeDetachable.PeutEtreCoupe).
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
            if (organe == null || organe.EstDetache || !organe.PeutEtreCoupe) return;
            if (other.GetComponentInParent<ScalpelTip>() == null && other.GetComponentInParent<LameCoupante>() == null) return;
            organe.Couper();
            RetourHaptique.Section(other.gameObject);
        }
    }

}
