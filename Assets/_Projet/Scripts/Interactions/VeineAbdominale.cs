using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Veine abdominale, juste sous la ligne d'incision. Pendant l'incision, la toucher avec la pointe
    /// du scalpel (lame trop enfoncée) est une erreur : on coupe la peau, pas ce qu'il y a dessous.
    /// Le Collider de cet objet doit être en "Is Trigger".
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class VeineAbdominale : MonoBehaviour
    {
        public const string Message = "Trop profond ! Tu as touché la veine abdominale : la lame doit rester juste sous la peau.";

        [SerializeField] private string stepId = "incision-peau";
        [SerializeField] private float mistakeCooldown = 1.5f;

        public string StepId { get => stepId; set => stepId = value; }

        /// <summary>Nombre de fois où la veine a été touchée pendant l'incision.</summary>
        public int Touches { get; private set; }

        private float lastTouch = float.NegativeInfinity;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<ScalpelTip>() == null) return;
            Toucher();
        }

        /// <summary>La pointe du scalpel touche la veine.</summary>
        public void Toucher()
        {
            if (!ScenarioManager.IsCurrentStep(stepId)) return;
            if (Time.time - lastTouch < mistakeCooldown) return; // un seul reproche par geste
            lastTouch = Time.time;
            Touches++;
            ScenarioManager.Instance.RegisterMistake(Message);
        }
    }
}
