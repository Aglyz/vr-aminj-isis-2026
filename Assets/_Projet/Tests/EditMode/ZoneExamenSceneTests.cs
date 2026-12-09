using System.Collections.Generic;
using NUnit.Framework;
using Projet.EditorTools;
using Projet.Pedagogie;
using Projet.UI;
using UnityEngine;

namespace Projet.Tests
{
    /// <summary>Poste d'observation : zone sur la table, fenêtre de fiche, et une fiche pour chaque organe et objet du TP.</summary>
    public class ZoneExamenSceneTests
    {
        [Test]
        public void PosteObservation_ZoneSurLaTable_AvecSaFenetre()
        {
            DissectionSceneBuilder.Build(false);
            var zone = Object.FindAnyObjectByType<ZoneExamen>();
            Assert.IsNotNull(zone, "Zone d'examen manquante");
            Assert.IsTrue(zone.GetComponent<Collider>().isTrigger);
            Assert.AreEqual(2, zone.gameObject.layer, "Ignore Raycast : ne gêne pas le rayon");
            Assert.IsNotNull(zone.fenetre, "Fenêtre non reliée à la zone");
            Assert.IsNotNull(zone.fenetre.titre);
            Assert.IsNotNull(zone.fenetre.corps);
            Assert.IsNotNull(zone.fenetre.root);
            Assert.IsTrue(zone.fenetre.corps.enableAutoSizing, "Le texte rétrécit au lieu de déborder");
            Assert.IsEmpty(zone.fenetre.GetComponentsInChildren<Collider>(true), "La fenêtre ne bloque ni le rayon ni les objets");

            Vector3 p = zone.transform.position;
            Assert.Greater(p.y, 0.8f, "Sur la table");
            Assert.Less(Mathf.Abs(p.x), 0.65f, "Sur le plateau de la table");
            Assert.Less(Vector3.Distance(new Vector3(p.x, 0f, p.z), Vector3.zero), 0.7f, "À portée de main du joueur");
            Assert.Greater(zone.fenetre.transform.position.y, p.y + 0.25f, "Fenêtre au-dessus du plateau");

            // Ne chevauche ni la planche de la grenouille ni les objets posés sur la table (dans les deux modes)
            var box = zone.GetComponent<BoxCollider>();
            var zoneBounds = new Bounds(zone.transform.TransformPoint(box.center), Vector3.Scale(box.size, zone.transform.lossyScale));
            Assert.IsFalse(zoneBounds.Intersects(GameObject.Find("Planche_Liege").GetComponent<Renderer>().bounds), "Hors de la planche");
            foreach (ObjetExaminable o in Object.FindObjectsByType<ObjetExaminable>(FindObjectsSortMode.None))
            {
                Vector3 miroir = new Vector3(-o.transform.position.x, o.transform.position.y, o.transform.position.z);
                if (o.GetComponentInParent<Projet.Interactions.Reapparition>() == null) continue; // organes
                Assert.IsFalse(zoneBounds.Contains(o.transform.position), $"{o.name} est déjà dans la zone");
                Assert.IsFalse(zoneBounds.Contains(miroir), $"{o.name} tombe dans la zone en mode gaucher");
            }
        }

        [Test]
        public void ChaqueOrganeEtInstrument_ASaFiche()
        {
            DissectionSceneBuilder.Build(false);
            var ids = new HashSet<string>();
            foreach (ObjetExaminable o in Object.FindObjectsByType<ObjetExaminable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Assert.IsNotNull(o.Fiche, $"{o.name} : fiche « {o.ficheId} » inconnue");
                ids.Add(o.ficheId);
            }
            foreach (OrganInfo organ in Object.FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.IsNotNull(organ.GetComponent<ObjetExaminable>(), $"Organe {organ.organName} sans fiche");
            foreach (string name in new[] { "Scalpel", "Pince", "Ciseaux", "Epingle_1", "Gants", "Boite_Gants" })
                Assert.IsNotNull(GameObject.Find(name).GetComponent<ObjetExaminable>(), $"{name} sans fiche");
            Assert.IsNotNull(GameObject.Find("Boite_Gants").GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(),
                "La boîte de gants se prend en main pour être examinée");
            foreach (FicheExamen fiche in FichesExamen.Toutes)
                Assert.IsTrue(ids.Contains(fiche.id), $"Fiche {fiche.id} : aucun objet de la scène ne l'ouvre");
        }

        [Test]
        public void Fiches_CompletesEtEnFrancais()
        {
            var ids = new HashSet<string>();
            foreach (FicheExamen fiche in FichesExamen.Toutes)
            {
                Assert.IsTrue(ids.Add(fiche.id), $"Identifiant en double : {fiche.id}");
                Assert.IsFalse(string.IsNullOrEmpty(fiche.titre));
                Assert.IsFalse(string.IsNullOrEmpty(fiche.categorie));
                Assert.GreaterOrEqual(fiche.rubriques.Length, 3, fiche.id);
                string corps = FichesExamen.Corps(fiche);
                Assert.LessOrEqual(corps.Length, 1100, $"{fiche.id} : trop long pour être lu en VR");
                if (fiche.categorie.StartsWith("Organe"))
                {
                    StringAssert.Contains("Chez la grenouille", corps, fiche.id);
                    StringAssert.Contains("Chez l'humain", corps, fiche.id);
                }
                else
                {
                    StringAssert.Contains("À quoi ça sert", corps, fiche.id);
                }
            }
        }
    }
}
