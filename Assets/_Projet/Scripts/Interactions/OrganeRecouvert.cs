using System.Collections.Generic;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Organe profond (reins, rate, corps gras, vessie, vésicule biliaire, pancréas), caché sous d'autres organes.
    ///
    /// Tant qu'un organe du dessus est en place (encore attaché, ou détaché mais remis à moins de
    /// « distanceEcartement » de sa place), l'organe profond reste visible mais ne réagit pas :
    /// ni fiche au survol, ni identification, ni saisie, et sa bague de coupe est cachée et ne coupe pas.
    /// Le rayon passe donc à l'organe du dessus, celui qu'on voit vraiment.
    /// Dès que tous les organes du dessus ont été détachés et écartés, il est « découvert » pour de bon :
    /// on peut le viser, l'identifier, puis le couper et le sortir comme les autres.
    ///
    /// Les organes profonds ne font pas partie des 5 organes à identifier : l'étape n'est jamais bloquée.
    /// À mettre sur l'organe, avec OrganeDetachable.
    /// </summary>
    [DefaultExecutionOrder(100)] // après OrganesSousLaPeau (qui rallume les colliders en révélant les organes)
    public class OrganeRecouvert : MonoBehaviour
    {
        [Tooltip("Organes posés au-dessus de celui-ci. Il est découvert quand ils sont tous détachés et écartés.")]
        public OrganeDetachable[] recouvertPar;

        [Tooltip("Distance (m) dont un organe du dessus doit être écarté de sa place pour découvrir celui-ci.")]
        public float distanceEcartement = 0.04f;

        /// <summary>Vrai une fois l'organe découvert (définitif, même si l'organe du dessus revient à sa place).</summary>
        public bool EstDecouvert { get; private set; }

        /// <summary>Vrai tant que l'organe peut être visé (découvert et déjà révélé sous la peau).</summary>
        public bool EstVisable { get; private set; }

        private OrganeDetachable organe;
        private Collider[] colliders;
        private OrganesSousLaPeau sousLaPeau;

        private void Awake()
        {
            organe = GetComponent<OrganeDetachable>();
            colliders = GetComponentsInChildren<Collider>(true);
            sousLaPeau = GetComponentInParent<OrganesSousLaPeau>(true);
        }

        private void LateUpdate() => MettreAJour();

        /// <summary>Recalcule l'état découvert / visable et l'applique aux colliders et à la bague de coupe.</summary>
        public void MettreAJour()
        {
            bool etaitDecouvert = EstDecouvert;
            if (!EstDecouvert && ((organe != null && organe.EstDetache) || TousEcartes())) EstDecouvert = true;

            // Avant la révélation, OrganesSousLaPeau cache déjà tout (organe et bague) : on n'y touche pas.
            bool revele = sousLaPeau == null || sousLaPeau.Revealed;
            EstVisable = EstDecouvert && revele;
            if (!revele) return;

            bool rallume = false;
            foreach (Collider c in colliders)
            {
                if (c == null || c.enabled == EstVisable) continue;
                c.enabled = EstVisable;
                rallume |= EstVisable;
            }
            if (rallume) ReappliquerIgnorerCollisions();

            // La bague « coupe ici » n'apparaît (et ne coupe) que sur un organe visable.
            if (organe != null && organe.pointSection != null && !organe.EstDetache)
            {
                foreach (Renderer r in organe.pointSection.GetComponentsInChildren<Renderer>(true)) r.enabled = EstVisable;
                foreach (Collider c in organe.pointSection.GetComponentsInChildren<Collider>(true)) c.enabled = EstVisable;
            }

            if (!etaitDecouvert && EstDecouvert && organe != null && !organe.EstDetache)
                Core.GameEvents.RaiseInfo("Organe découvert", "Un organe était caché dessous : vise-le pour l'identifier.");
        }

        private bool TousEcartes()
        {
            if (recouvertPar == null) return true;
            foreach (OrganeDetachable dessus in recouvertPar)
            {
                if (dessus == null) continue;
                if (!dessus.EstDetache) return false;
                if (Vector3.Distance(dessus.transform.position, dessus.PositionMaison) < distanceEcartement) return false;
            }
            return true;
        }

        // Unity oublie IgnoreCollision quand un collider est désactivé : les instruments doivent encore passer à travers.
        private static void ReappliquerIgnorerCollisions()
        {
            foreach (IgnorerCollisionsGrenouille outil in FindObjectsByType<IgnorerCollisionsGrenouille>(FindObjectsSortMode.None))
                outil.Appliquer();
        }

        /// <summary>Organes du dessus encore en place (tests, consignes).</summary>
        public List<OrganeDetachable> EncoreEnPlace()
        {
            var liste = new List<OrganeDetachable>();
            if (recouvertPar == null) return liste;
            foreach (OrganeDetachable dessus in recouvertPar)
                if (dessus != null && (!dessus.EstDetache || Vector3.Distance(dessus.transform.position, dessus.PositionMaison) < distanceEcartement))
                    liste.Add(dessus);
            return liste;
        }
    }
}
