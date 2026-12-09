using System;
using System.Globalization;
using System.IO;
using System.Text;
using Projet.Core;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// À chaque partie terminée, ajoute une ligne au fichier resultats.csv (séparateur « ; », lisible dans Excel) :
    /// date, mode, score, pourcentage, erreurs, temps, puis les erreurs de chaque étape notée.
    /// Le professeur récupère le fichier sur le casque (Android/data/.../files) ou sur le PC (persistentDataPath).
    /// </summary>
    public class ExportResultats : MonoBehaviour
    {
        public EvaluationManager evaluation;
        [Tooltip("Chemin complet du fichier (vide = persistentDataPath/resultats.csv).")]
        public string filePath;

        public string FilePath => string.IsNullOrEmpty(filePath) ? Path.Combine(Application.persistentDataPath, "resultats.csv") : filePath;

        private void OnEnable() => GameEvents.ScenarioCompleted += OnCompleted;
        private void OnDisable() => GameEvents.ScenarioCompleted -= OnCompleted;

        // Après EvaluationManager (abonné plus tôt), qui fige le score et le temps.
        private void OnCompleted()
        {
            try { Write(); }
            catch (Exception e) { Debug.LogWarning($"[Export] Résultats non enregistrés : {e.Message}"); }
        }

        public void Write()
        {
            EvaluationManager eval = evaluation != null ? evaluation : FindAnyObjectByType<EvaluationManager>();
            ScenarioManager manager = ScenarioManager.Instance;
            if (eval == null || manager == null) return;

            bool newFile = !File.Exists(FilePath);
            var line = new StringBuilder();
            if (newFile)
            {
                line.Append("Date;Mode;Score;Max;Pourcentage;Erreurs;Temps (s)");
                foreach (ScenarioStep s in manager.Steps) if (!s.isTutorial) line.Append(';').Append("Erreurs ").Append(s.title);
                line.AppendLine();
            }
            CultureInfo fr = CultureInfo.GetCultureInfo("fr-FR");
            line.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(';')
                .Append(manager.ExamMode ? "Examen" : "Entraînement").Append(';')
                .Append(eval.Score).Append(';').Append(manager.MaxScore).Append(';')
                .Append(eval.Percent.ToString("0", fr)).Append(';')
                .Append(eval.Mistakes).Append(';')
                .Append(Mathf.RoundToInt(eval.ElapsedTime));
            foreach (ScenarioStep s in manager.Steps) if (!s.isTutorial) line.Append(';').Append(eval.MistakesForStep(s.id));
            line.AppendLine();

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.AppendAllText(FilePath, line.ToString(), new UTF8Encoding(true)); // BOM : accents corrects dans Excel
            Debug.Log($"[Export] Résultats ajoutés à {FilePath}");
        }
    }
}
