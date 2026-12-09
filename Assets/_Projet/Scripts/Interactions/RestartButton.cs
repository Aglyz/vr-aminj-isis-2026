using UnityEngine;
using UnityEngine.SceneManagement;

namespace Projet.Interactions
{
    /// <summary>Bouton 3D (XR Simple Interactable) qui recharge la scène pour rejouer, en mode normal ou en mode examen.</summary>
    public class RestartButton : MonoBehaviour
    {
        [Tooltip("Coché : la partie suivante est en mode examen (sans tutoriel ni aide visuelle).")]
        public bool examMode;

        private void Start() => XRBindings.BindSelect(gameObject, _ => Restart());

        public void Restart()
        {
            Pedagogie.ScenarioManager.ExamModeNextRun = examMode;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
