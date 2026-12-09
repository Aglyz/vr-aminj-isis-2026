using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Liaison visible d'un organe avec le reste du corps (vaisseaux, bronche, œsophage, cholédoque, rectum).
    /// Elle part du point d'attache de l'organe (là où on coupe). Quand l'organe est détaché, la liaison est
    /// tranchée : il ne reste que le moignon côté corps (maillageCoupe).
    /// Placée à côté de l'organe (même parent), sans collider : ni surlignée, ni saisie avec lui.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class LiaisonOrgane : MonoBehaviour
    {
        public OrganeDetachable organe;
        [Tooltip("Moignon qui reste une fois l'organe détaché.")]
        public Mesh maillageCoupe;
        [Tooltip("Matériaux du moignon (le 2e colore la tranche). Vide : on garde ceux de la liaison.")]
        public Material[] materiauxCoupe;

        public bool EstCoupee { get; private set; }

        private void Start()
        {
            if (organe == null) return;
            organe.onDetache.AddListener(Couper);
            if (organe.EstDetache) Couper();
        }

        private void OnDestroy()
        {
            if (organe != null) organe.onDetache.RemoveListener(Couper);
        }

        /// <summary>Tranche la liaison : seul le moignon reste.</summary>
        public void Couper()
        {
            if (EstCoupee) return;
            EstCoupee = true;
            var filtre = GetComponent<MeshFilter>();
            if (maillageCoupe != null) filtre.sharedMesh = maillageCoupe;
            if (maillageCoupe != null && materiauxCoupe != null && materiauxCoupe.Length > 0 && TryGetComponent(out Renderer rendu))
                rendu.sharedMaterials = materiauxCoupe;
            else gameObject.SetActive(false);
        }
    }
}
