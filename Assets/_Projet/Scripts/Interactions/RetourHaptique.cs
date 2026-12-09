using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Vibrations de l'outil en action : la main qui tient le scalpel sent chaque point de la ligne coupé,
    /// et la main qui tient le scalpel ou les ciseaux sent un coup plus franc quand un organe est sectionné.
    /// Seule la manette de la main qui tient l'outil vibre (pas celle qui tient la grenouille).
    /// </summary>
    public static class RetourHaptique
    {
        public static float IncisionAmplitude = 0.45f;
        public static float IncisionDuree = 0.06f;
        public static float SectionAmplitude = 0.65f;
        public static float SectionDuree = 0.12f;

        /// <summary>Nombre de vibrations d'outil demandées depuis le lancement (tests).</summary>
        public static int Compteur { get; private set; }

        /// <summary>Un point de la ligne d'incision vient d'être coupé par cette partie d'outil (pointe du scalpel).</summary>
        public static int Incision(GameObject partieOutil) => Outil(partieOutil, IncisionAmplitude, IncisionDuree);

        /// <summary>Un organe vient d'être détaché par cette partie d'outil (pointe du scalpel, lame des ciseaux).</summary>
        public static int Section(GameObject partieOutil) => Outil(partieOutil, SectionAmplitude, SectionDuree);

        /// <summary>Fait vibrer les mains qui tiennent l'outil dont fait partie cet objet. Renvoie le nombre de mains.</summary>
        public static int Outil(GameObject partieOutil, float amplitude, float duree)
        {
            int n = 0;
            foreach (GameObject main in XRBindings.HoldingInteractors(partieOutil))
                if (XRBindings.PulseInteractor(main, amplitude, duree)) n++;
            Compteur += n;
            return n;
        }
    }
}
