using System.Collections.Generic;
using UnityEngine;

namespace Projet.Interactions
{
    /// <summary>
    /// Bouton « Gaucher / Droitier » : passe les instruments (et les gants) de l'autre côté de la grenouille,
    /// par symétrie autour de son axe. Leur place de retour (Reapparition) suit.
    /// À mettre sur un objet avec un XR Simple Interactable.
    /// </summary>
    public class ModeGaucher : MonoBehaviour
    {
        [Tooltip("Objets à passer de l'autre côté.")]
        public List<Transform> objets = new List<Transform>();
        [Tooltip("Position x de l'axe de symétrie (centre de la grenouille).")]
        public float axeX;

        /// <summary>Vrai quand les instruments sont disposés pour un gaucher.</summary>
        public bool Gaucher { get; private set; }

        private void Start() => XRBindings.BindSelect(gameObject, _ => Basculer());

        /// <summary>Change de côté. Un objet tenu en main ne bouge pas, mais sa place de retour change.</summary>
        public void Basculer()
        {
            Gaucher = !Gaucher;
            foreach (Transform t in objets)
            {
                if (t == null) continue;
                var home = t.GetComponent<Reapparition>();
                if (home != null) home.SetHome(Miroir(home.HomePosition), Miroir(home.HomeRotation));
                if (XRBindings.IsHeldOrPlaced(t.gameObject)) continue;

                Vector3 position = Miroir(t.position);
                Quaternion rotation = Miroir(t.rotation);
                var body = t.GetComponent<Rigidbody>();
                if (body != null)
                {
                    if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                    body.position = position;
                    body.rotation = rotation;
                }
                t.SetPositionAndRotation(position, rotation);
            }
            Core.GameEvents.RaiseInfo(Gaucher ? "Mode gaucher" : "Mode droitier",
                Gaucher ? "Les instruments sont maintenant à gauche de la grenouille." : "Les instruments sont revenus à droite de la grenouille.");
        }

        private Vector3 Miroir(Vector3 p) => new Vector3(2f * axeX - p.x, p.y, p.z);

        // Symétrie par rapport au plan x = axeX : on garde la forme de l'objet, vue dans un miroir.
        private static Quaternion Miroir(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);
    }
}
