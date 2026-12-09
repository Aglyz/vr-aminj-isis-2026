using System;
using System.Collections.Generic;
using Projet.Core;
using Projet.Interactions;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Défi bonus facultatif : déposer un organe détaché (coupé au scalpel ou aux ciseaux) dans la boîte de Petri.
    /// Chaque organe différent rapporte un bonus, affiché dans le bilan. Ne bloque jamais la partie.
    /// Le Collider de cet objet doit être en "Is Trigger".
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BonusPetri : MonoBehaviour
    {
        /// <summary>Un bonus est gagné (nom de l'organe).</summary>
        public static event Action<string> BonusGagne;

        private readonly HashSet<string> deposes = new HashSet<string>();

        public int Count => deposes.Count;

        private void Reset() => GetComponent<Collider>().isTrigger = true;
        private void OnEnable() => GameEvents.ScenarioStarted += OnScenarioStarted;
        private void OnDisable() => GameEvents.ScenarioStarted -= OnScenarioStarted;
        private void OnScenarioStarted() => deposes.Clear();

        private void OnTriggerEnter(Collider other)
        {
            var organe = other.GetComponentInParent<OrganeDetachable>();
            if (organe != null) Deposer(organe);
        }

        /// <summary>Un organe entre dans la boîte : bonus s'il est détaché, pas encore compté, et la partie en cours.</summary>
        public bool Deposer(OrganeDetachable organe)
        {
            if (organe == null || !organe.EstDetache) return false;
            if (ScenarioManager.Instance == null || !ScenarioManager.Instance.IsRunning) return false;
            var info = organe.GetComponent<OrganInfo>();
            string name = info != null ? info.organName : organe.name;
            if (!deposes.Add(name)) return false;
            BonusGagne?.Invoke(name);
            GameEvents.RaiseInfo("Bonus !", $"{name} extrait et déposé dans la boîte de Petri.");
            return true;
        }

        /// <summary>Retire les abonnés (tests automatiques).</summary>
        public static void ClearListeners() => BonusGagne = null;
    }
}
