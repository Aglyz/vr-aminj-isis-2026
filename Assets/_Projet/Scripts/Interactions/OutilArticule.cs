using Projet.Core;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Ciseaux et pince qui se ferment avec la gâchette de la main qui les tient : on voit les lames se croiser
    /// ou les mors se rejoindre quand on serre, comme en vrai. Posés ou tenus sans serrer, ils restent ouverts.
    /// Les deux branches tournent autour de l'axe vertical de l'outil (Y local), en miroir.
    /// </summary>
    public class OutilArticule : MonoBehaviour
    {
        public Transform brancheA;
        public Transform brancheB;
        [Tooltip("Angle de chaque branche quand l'outil est ouvert (degrés, la branche B prend l'opposé).")]
        public float angleOuvert = 8f;
        [Tooltip("Angle de chaque branche quand on serre la gâchette à fond.")]
        public float angleFerme = 0.5f;
        [Tooltip("Vitesse de fermeture (1/s).")]
        public float vitesse = 20f;

        /// <summary>Fermeture actuelle (0 = ouvert, 1 = fermé).</summary>
        public float Fermeture { get; private set; }

        /// <summary>Fermeture voulue par la main qui tient l'outil (0 si personne ne le tient).</summary>
        public float FermetureVoulue()
        {
            float voulue = 0f;
            foreach (GameObject interacteur in XRBindings.HoldingInteractors(gameObject))
            {
                HandVisual main = HandVisual.DeLInteracteur(interacteur);
                if (main != null) voulue = Mathf.Max(voulue, main.Gachette);
            }
            return voulue;
        }

        private void Update() => Appliquer(FermetureVoulue(), Time.deltaTime);

        /// <summary>Met les branches à la fermeture voulue (deltaTime infini : tout de suite, pour les tests).</summary>
        public void Appliquer(float voulue, float deltaTime)
        {
            float pas = float.IsInfinity(deltaTime) ? 1f : 1f - Mathf.Exp(-vitesse * deltaTime);
            Fermeture = Mathf.Lerp(Fermeture, Mathf.Clamp01(voulue), pas);
            float angle = Mathf.Lerp(angleOuvert, angleFerme, Fermeture);
            if (brancheA != null) brancheA.localRotation = Quaternion.Euler(0f, -angle, 0f);
            if (brancheB != null) brancheB.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
