using System;

namespace Projet.Core
{
    /// <summary>
    /// Bus d'événements global (pattern Observateur vu en cours).
    /// Les managers s'abonnent dans OnEnable et se désabonnent dans OnDisable :
    ///     GameEvents.StepCompleted += OnStepCompleted;
    /// N'importe quel script peut ensuite déclencher un événement sans connaître les abonnés.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Le scénario démarre.</summary>
        public static event Action ScenarioStarted;

        /// <summary>Une étape commence (index, étape).</summary>
        public static event Action<int, Pedagogie.ScenarioStep> StepStarted;

        /// <summary>Une étape est validée (index, étape).</summary>
        public static event Action<int, Pedagogie.ScenarioStep> StepCompleted;

        /// <summary>Le joueur fait une erreur (message de remédiation à afficher).</summary>
        public static event Action<string> MistakeMade;

        /// <summary>Toutes les étapes sont terminées.</summary>
        public static event Action ScenarioCompleted;

        /// <summary>Une information à afficher (titre, texte), par exemple la fiche d'un organe survolé.</summary>
        public static event Action<string, string> InfoShown;

        public static void RaiseScenarioStarted() => ScenarioStarted?.Invoke();
        public static void RaiseStepStarted(int index, Pedagogie.ScenarioStep step) => StepStarted?.Invoke(index, step);
        public static void RaiseStepCompleted(int index, Pedagogie.ScenarioStep step) => StepCompleted?.Invoke(index, step);
        public static void RaiseMistake(string remediation) => MistakeMade?.Invoke(remediation);
        public static void RaiseScenarioCompleted() => ScenarioCompleted?.Invoke();
        public static void RaiseInfo(string title, string body) => InfoShown?.Invoke(title, body);

        /// <summary>Retire tous les abonnés. Utile entre deux tests automatiques.</summary>
        public static void ClearAllListeners()
        {
            ScenarioStarted = null;
            StepStarted = null;
            StepCompleted = null;
            MistakeMade = null;
            ScenarioCompleted = null;
            InfoShown = null;
        }
    }
}
