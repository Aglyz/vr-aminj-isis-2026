using System;
using UnityEngine;
using UnityEngine.Events;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Une étape du scénario pédagogique, réglée directement dans l'Inspector
    /// du ScenarioManager (pas besoin de coder une nouvelle classe par étape).
    /// </summary>
    [Serializable]
    public class ScenarioStep
    {
        [Tooltip("Identifiant unique, utilisé par les StepAction pour valider l'étape (ex : \"enfiler-gants\").")]
        public string id;

        [Tooltip("Titre court affiché au joueur.")]
        public string title;

        [TextArea(2, 4)]
        [Tooltip("Consigne affichée au joueur pendant l'étape.")]
        public string instruction;

        [TextArea(2, 4)]
        [Tooltip("Remédiation : aide affichée quand le joueur se trompe pendant cette étape.")]
        public string hint;

        [Tooltip("Message de réussite propre à l'étape (ex : « Grenouille bien fixée ! »). Vide = « Bravo ! ».")]
        public string successMessage;

        /// <summary>Message affiché quand l'étape est validée.</summary>
        public string SuccessText => string.IsNullOrEmpty(successMessage) ? DefaultSuccess : successMessage;

        public const string DefaultSuccess = "Bravo !";

        [Tooltip("Points gagnés quand l'étape est validée.")]
        public int points = 10;

        [Tooltip("Étape de tutoriel : pas de points, pas de pénalité, pas de chrono.")]
        public bool isTutorial;

        [Tooltip("Appelé au début de l'étape (activer un objet, jouer un son, surligner une cible...).")]
        public UnityEvent onStart = new UnityEvent();

        [Tooltip("Appelé quand l'étape est validée.")]
        public UnityEvent onComplete = new UnityEvent();
    }
}
