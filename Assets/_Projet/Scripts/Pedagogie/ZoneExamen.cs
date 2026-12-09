using System;
using System.Collections.Generic;
using Projet.Core;
using Projet.UI;
using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Poste d'observation : poser un organe détaché ou un objet du TP (instrument, épingle, gants) dans la zone
    /// ouvre sa fiche détaillée (FenetreExamen). La fiche reste ouverte tant que l'objet est dans la zone ;
    /// avec plusieurs objets, c'est le dernier posé qui s'affiche. Chaque nouvelle fiche consultée compte
    /// dans « Fiches découvertes » (remis à zéro à chaque partie). Ne change jamais la note.
    /// Le Collider de cet objet doit être en "Is Trigger".
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ZoneExamen : MonoBehaviour
    {
        /// <summary>Une fiche est consultée pour la première fois de la partie (identifiant de la fiche).</summary>
        public static event Action<string> FicheDecouverte;

        public FenetreExamen fenetre;
        [Tooltip("Au-delà de cette distance du centre de la zone (m), un objet est considéré comme sorti (téléporté, réapparu...).")]
        public float distanceSortie = 0.4f;

        // Objets dans la zone, dans l'ordre d'arrivée, avec le nombre de leurs colliders dedans.
        private readonly List<ObjetExaminable> presents = new List<ObjetExaminable>();
        private readonly Dictionary<ObjetExaminable, int> colliders = new Dictionary<ObjetExaminable, int>();
        private readonly HashSet<string> decouvertes = new HashSet<string>();

        /// <summary>Objet dont la fiche est affichée (null = aucune).</summary>
        public ObjetExaminable Affiche { get; private set; }
        public int Decouvertes => decouvertes.Count;
        /// <summary>Nombre de fiches différentes qu'on peut découvrir dans la scène.</summary>
        public int Total { get; private set; }

        private void Reset() => GetComponent<Collider>().isTrigger = true;
        private void OnEnable() => GameEvents.ScenarioStarted += OnScenarioStarted;
        private void OnDisable() => GameEvents.ScenarioStarted -= OnScenarioStarted;
        private void OnScenarioStarted() => decouvertes.Clear();

        private void Start()
        {
            var ids = new HashSet<string>();
            foreach (ObjetExaminable o in FindObjectsByType<ObjetExaminable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (o.Fiche != null && o.gameObject.scene == gameObject.scene) ids.Add(o.ficheId); // pas ceux d'une autre scène chargée
            Total = ids.Count;
        }

        private void OnTriggerEnter(Collider other)
        {
            var objet = other.GetComponentInParent<ObjetExaminable>();
            if (objet == null || objet.Fiche == null) return;
            colliders.TryGetValue(objet, out int n);
            colliders[objet] = n + 1;
            if (n == 0) Entrer(objet);
        }

        private void OnTriggerExit(Collider other)
        {
            var objet = other.GetComponentInParent<ObjetExaminable>();
            if (objet == null || !colliders.TryGetValue(objet, out int n)) return;
            if (n > 1) colliders[objet] = n - 1;
            else Sortir(objet);
        }

        /// <summary>Un objet est posé dans la zone : sa fiche s'ouvre.</summary>
        public void Entrer(ObjetExaminable objet)
        {
            if (objet == null || objet.Fiche == null) return;
            if (!colliders.ContainsKey(objet)) colliders[objet] = 1;
            presents.Remove(objet);
            presents.Add(objet);
            if (decouvertes.Add(objet.ficheId))
            {
                FicheDecouverte?.Invoke(objet.ficheId);
                GameEvents.RaiseInfo("Nouvelle fiche !", $"{objet.Fiche.titre} : fiche {Decouvertes} / {Mathf.Max(Total, Decouvertes)} au poste d'observation.");
            }
            Afficher(objet);
        }

        /// <summary>Un objet quitte la zone : on revient à la fiche de l'objet précédent, ou on ferme.</summary>
        public void Sortir(ObjetExaminable objet)
        {
            colliders.Remove(objet);
            presents.Remove(objet);
            if (Affiche != objet) return;
            if (presents.Count > 0) Afficher(presents[presents.Count - 1]);
            else Fermer();
        }

        private void Afficher(ObjetExaminable objet)
        {
            Affiche = objet;
            if (fenetre != null) fenetre.Show(objet.Fiche, Decouvertes, Mathf.Max(Total, Decouvertes));
        }

        private void Fermer()
        {
            Affiche = null;
            if (fenetre != null) fenetre.Hide();
        }

        // OnTriggerExit n'arrive pas quand un objet est caché (gants enfilés) ou détruit : on vérifie à chaque frame.
        private void Update()
        {
            for (int i = presents.Count - 1; i >= 0; i--)
            {
                ObjetExaminable o = presents[i];
                if (o == null) { presents.RemoveAt(i); colliders.Remove(o); if (Affiche == o) Affiche = null; continue; }
                if (!o.isActiveAndEnabled || Vector3.Distance(o.transform.position, transform.position) > distanceSortie)
                    Sortir(o);
            }
            if (Affiche == null && presents.Count > 0) Afficher(presents[presents.Count - 1]);
            else if (Affiche == null && fenetre != null && fenetre.IsVisible) fenetre.Hide();
        }

        /// <summary>Retire les abonnés (tests automatiques).</summary>
        public static void ClearListeners() => FicheDecouverte = null;
    }
}
