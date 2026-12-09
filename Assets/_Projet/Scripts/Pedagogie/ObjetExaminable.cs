using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Objet (organe, instrument, matériel) qui a une fiche détaillée au poste d'observation (ZoneExamen).
    /// ficheId = identifiant d'une fiche de FichesExamen.
    /// </summary>
    public class ObjetExaminable : MonoBehaviour
    {
        public string ficheId;

        public FicheExamen Fiche => FichesExamen.Get(ficheId);
    }
}
