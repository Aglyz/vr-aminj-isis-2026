using System.Collections.Generic;
using System.Text;
using Projet.Core;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Évaluation du joueur : points, erreurs et temps.
    /// Écoute les GameEvents, aucun lien à faire dans l'Inspector.
    /// </summary>
    public class EvaluationManager : MonoBehaviour
    {
        [Tooltip("Points retirés à chaque erreur.")]
        [SerializeField] private int penaltyPerMistake = 2;

        [Tooltip("Pourcentage des points à atteindre pour réussir.")]
        [SerializeField] private float passPercent = 75f;

        public int Score { get; private set; }
        public int Mistakes { get; private set; }
        public float ElapsedTime => started ? (finished ? endTime : Time.time) - startTime : 0f;
        public bool Finished => finished;

        /// <summary>Score en pourcentage des points possibles (0 à 100).</summary>
        public float Percent
        {
            get
            {
                int max = ScenarioManager.Instance != null ? ScenarioManager.Instance.MaxScore : 0;
                return max > 0 ? 100f * Score / max : 0f;
            }
        }

        public bool Passed => Percent >= passPercent;

        /// <summary>Nombre d'étoiles (0 à 3) selon le pourcentage.</summary>
        public int Stars => Percent >= 90f ? 3 : Percent >= passPercent ? 2 : Percent >= 50f ? 1 : 0;

        [Tooltip("Temps (s) pour la médaille chrono d'or et d'argent (sans compter le tutoriel).")]
        public float goldTime = 180f, silverTime = 300f;

        /// <summary>Médaille chrono : « or », « argent » ou vide. Il faut au moins réussir (2 étoiles) pour l'avoir.</summary>
        public string TimeMedal => !Passed ? string.Empty : ElapsedTime <= goldTime ? "or" : ElapsedTime <= silverTime ? "argent" : string.Empty;

        /// <summary>Ligne chrono de l'écran de fin : médaille gagnée, ou temps à battre pour la suivante.</summary>
        public string GetTimeMedalLine()
        {
            string medal = TimeMedal;
            if (medal == "or") return "Médaille chrono : OR !";
            float target = medal == "argent" ? goldTime : silverTime;
            string next = medal == "argent" ? "l'or" : "l'argent";
            string prefix = medal == "argent" ? "Médaille chrono : argent. " : string.Empty;
            return $"{prefix}Vise {next} : réussis la dissection en moins de {Mathf.FloorToInt(target / 60f)} min.";
        }

        /// <summary>Mention affichée en fin de partie.</summary>
        public string Grade => Percent >= 90f ? "Excellent" : Percent >= passPercent ? "Réussi" : Percent >= 50f ? "À revoir" : "Insuffisant";

        // Erreurs par étape (id → nombre), dans l'ordre où elles sont faites : sert au bilan de fin.
        private readonly Dictionary<string, int> mistakesByStep = new Dictionary<string, int>();
        private readonly List<ScenarioStep> stepsWithMistakes = new List<ScenarioStep>();

        /// <summary>Nombre d'erreurs commises pendant l'étape portant cet identifiant.</summary>
        public int MistakesForStep(string stepId) => mistakesByStep.TryGetValue(stepId, out int n) ? n : 0;

        // --- Record (meilleure partie), gardé entre les sessions --------------------------------

        [Tooltip("Clé PlayerPrefs du record (les tests utilisent une autre clé).")]
        public string recordKey = "Dissection_Record";

        /// <summary>Meilleur score enregistré (-1 si aucune partie terminée).</summary>
        public int BestScore => PlayerPrefs.GetInt(RecordKey + "_Score", -1);

        // Le mode examen a son propre record.
        private string RecordKey => ScenarioManager.InExam ? recordKey + "_Examen" : recordKey;

        /// <summary>Meilleur temps (en secondes) pour le meilleur score.</summary>
        public float BestTime => PlayerPrefs.GetFloat(RecordKey + "_Temps", 0f);

        /// <summary>Vrai si la partie qui vient de finir bat le record (meilleur score, ou même score plus vite).</summary>
        public bool NewRecord { get; private set; }

        /// <summary>Efface le record (bouton prof, tests).</summary>
        public void ClearRecord()
        {
            foreach (string key in new[] { recordKey, recordKey + "_Examen" })
            {
                PlayerPrefs.DeleteKey(key + "_Score");
                PlayerPrefs.DeleteKey(key + "_Temps");
            }
        }

        private void SaveRecordIfBetter()
        {
            int best = BestScore;
            NewRecord = best < 0 || Score > best || (Score == best && ElapsedTime < BestTime);
            if (!NewRecord) return;
            PlayerPrefs.SetInt(RecordKey + "_Score", Score);
            PlayerPrefs.SetFloat(RecordKey + "_Temps", ElapsedTime);
            PlayerPrefs.Save();
        }

        /// <summary>Organes extraits dans la boîte de Petri (défi bonus facultatif).</summary>
        public List<string> Bonuses { get; } = new List<string>();

        private void OnBonus(string organ) { if (!finished) Bonuses.Add(organ); }

        /// <summary>Fiches consultées au poste d'observation pendant la partie.</summary>
        public List<string> FichesConsultees { get; } = new List<string>();

        private void OnFiche(string id) { if (!finished) FichesConsultees.Add(id); }

        /// <summary>Ligne bonus de l'écran de fin (vide si aucun bonus).</summary>
        public string GetBonusLine()
        {
            string bonus = Bonuses.Count == 0 ? "Défi bonus : extrais un organe et pose-le dans la boîte de Petri."
                                              : $"Bonus : {string.Join(", ", Bonuses)} extrait{(Bonuses.Count > 1 ? "s" : "")} proprement !";
            // Sur la même ligne que le bonus : le bilan reste à 6 lignes au plus.
            return FichesConsultees.Count == 0 ? bonus
                : $"{bonus} · Observation : {FichesConsultees.Count} fiche{(FichesConsultees.Count > 1 ? "s" : "")} lue{(FichesConsultees.Count > 1 ? "s" : "")}";
        }

        private float startTime;
        private float endTime;
        private bool finished;
        private bool started;

        private void OnEnable()
        {
            GameEvents.ScenarioStarted += OnScenarioStarted;
            GameEvents.StepStarted += OnStepStarted;
            GameEvents.StepCompleted += OnStepCompleted;
            GameEvents.MistakeMade += OnMistake;
            GameEvents.ScenarioCompleted += OnScenarioCompleted;
            BonusPetri.BonusGagne += OnBonus;
            ZoneExamen.FicheDecouverte += OnFiche;
        }

        private void OnDisable()
        {
            GameEvents.ScenarioStarted -= OnScenarioStarted;
            GameEvents.StepStarted -= OnStepStarted;
            GameEvents.StepCompleted -= OnStepCompleted;
            GameEvents.MistakeMade -= OnMistake;
            GameEvents.ScenarioCompleted -= OnScenarioCompleted;
            BonusPetri.BonusGagne -= OnBonus;
            ZoneExamen.FicheDecouverte -= OnFiche;
        }

        private void OnScenarioStarted()
        {
            Score = 0;
            Mistakes = 0;
            NewRecord = false;
            Bonuses.Clear();
            FichesConsultees.Clear();
            mistakesByStep.Clear();
            stepsWithMistakes.Clear();
            finished = false;
            started = false;
        }

        // Le chrono démarre à la première étape hors tutoriel.
        private void OnStepStarted(int index, ScenarioStep step)
        {
            if (started || step.isTutorial) return;
            started = true;
            startTime = Time.time;
        }

        private void OnStepCompleted(int index, ScenarioStep step)
        {
            if (!step.isTutorial) Score += step.points;
        }

        private void OnMistake(string _)
        {
            if (ScenarioManager.Instance != null && ScenarioManager.Instance.InTutorial) return; // on a le droit de se tromper en tutoriel
            Mistakes++;
            ScenarioStep step = ScenarioManager.Instance != null ? ScenarioManager.Instance.CurrentStep : null;
            if (step != null)
            {
                if (!mistakesByStep.ContainsKey(step.id)) { mistakesByStep[step.id] = 0; stepsWithMistakes.Add(step); }
                mistakesByStep[step.id]++;
            }
            Score = Mathf.Max(0, Score - penaltyPerMistake);
        }

        private void OnScenarioCompleted()
        {
            finished = true;
            endTime = Time.time;
            SaveRecordIfBetter();
            Debug.Log($"[Evaluation] Score : {Score} ({Percent:0} %, {Grade}) | Erreurs : {Mistakes} | Temps : {ElapsedTime:0}s");
        }

        /// <summary>Résumé lisible, utilisé par l'écran de fin.</summary>
        public string GetSummary()
        {
            int minutes = Mathf.FloorToInt(ElapsedTime / 60f);
            int seconds = Mathf.FloorToInt(ElapsedTime % 60f);
            string stars = new string('★', Stars) + new string('☆', 3 - Stars);
            string mode = ScenarioManager.InExam ? "  (examen)" : string.Empty;
            // Une information par ligne au plus, lignes vides retirées : le bilan reste lisible sur le panneau.
            var lines = new List<string>
            {
                $"{stars}  {Grade}{mode}",
                $"Score : {Score} / {(ScenarioManager.Instance != null ? ScenarioManager.Instance.MaxScore : 0)} ({Percent:0} %) · Erreurs : {Mistakes} · Temps : {minutes:00}:{seconds:00}",
                GetTimeMedalLine(),
                GetRecordLine(),
                GetStepReview(),
                GetBonusLine(),
            };
            lines.RemoveAll(string.IsNullOrEmpty);
            return string.Join("\n", lines);
        }

        /// <summary>Ligne du record pour l'écran de fin.</summary>
        public string GetRecordLine()
        {
            if (NewRecord) return "Nouveau record !";
            int best = BestScore;
            if (best < 0) return string.Empty;
            return $"Record à battre : {best} pts en {Mathf.FloorToInt(BestTime / 60f):00}:{Mathf.FloorToInt(BestTime % 60f):00}";
        }

        /// <summary>Bilan par étape : les étapes à revoir avec leur nombre d'erreurs, ou « Sans faute ».</summary>
        public string GetStepReview()
        {
            if (stepsWithMistakes.Count == 0) return "Sans faute à toutes les étapes !";
            var text = new StringBuilder("À revoir : ");
            for (int i = 0; i < stepsWithMistakes.Count; i++)
            {
                ScenarioStep step = stepsWithMistakes[i];
                int n = mistakesByStep[step.id];
                if (i > 0) text.Append(", ");
                text.Append($"{step.title} ({n} erreur{(n > 1 ? "s" : "")})");
            }
            return text.ToString();
        }
    }
}
