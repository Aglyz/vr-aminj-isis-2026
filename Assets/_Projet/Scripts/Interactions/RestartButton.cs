using UnityEngine;
using UnityEngine.SceneManagement;

namespace Projet.Interactions
{
    /// <summary>Bouton 3D (XR Simple Interactable) qui recharge la scène pour rejouer.</summary>
    public class RestartButton : MonoBehaviour
    {
        private void Start() => XRBindings.BindSelect(gameObject, _ => Restart());

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
