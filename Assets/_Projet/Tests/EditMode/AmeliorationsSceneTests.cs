using NUnit.Framework;
using Projet.EditorTools;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Tests
{
    /// <summary>Vérifications de la scène générée pour les améliorations de docs/ITERATIONS.md.</summary>
    public class AmeliorationsSceneTests
    {
        private static ScenarioManager BuildScene()
        {
            DissectionSceneBuilder.Build(false);
            return Object.FindAnyObjectByType<ScenarioManager>();
        }

        // Itération 1
        [Test]
        public void Iter01_ChaqueEtapeASonMessageDeReussite()
        {
            ScenarioManager scenario = BuildScene();
            foreach (ScenarioStep step in scenario.Steps)
                Assert.IsFalse(string.IsNullOrEmpty(step.successMessage), $"Étape {step.id} sans message de réussite");
        }

        // Itération 3
        [Test]
        public void Iter03_PointsDIncisionJaunes_EtConsigneAJour()
        {
            ScenarioManager scenario = BuildScene();
            var dots = Object.FindObjectsByType<IncisionCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.IsNotEmpty(dots);
            foreach (var dot in dots)
                Assert.AreEqual(IncisionCheckpoint.TodoColor, dot.GetComponent<Renderer>().sharedMaterial.color, dot.name);
            ScenarioStep incision = scenario.Steps.Find(s => s.id == "incision-peau");
            StringAssert.Contains("jaunes", incision.instruction);
            StringAssert.DoesNotContain("rouge", incision.instruction + incision.hint);
        }

        // Itération 4 : le bilan de fin, plus long, ne déborde pas du panneau
        [Test]
        public void Iter04_TextesDuPanneau_RetrecissentAuLieuDeDeborder()
        {
            BuildScene();
            var panel = Object.FindAnyObjectByType<Projet.UI.InstructionPanel>();
            foreach (var text in new[] { panel.titleText, panel.instructionText, panel.feedbackText, panel.progressText })
            {
                Assert.IsTrue(text.enableAutoSizing, text.name);
                Assert.Less(text.fontSizeMin, text.fontSizeMax, text.name);
            }
        }

        // Itération 5 : étape finale « ranger » (lame dans le collecteur OPCT)
        [Test]
        public void Iter05_EtapeRanger_AvecZoneSurLeCollecteur()
        {
            ScenarioManager scenario = BuildScene();
            Assert.AreEqual("ranger", scenario.Steps[scenario.Steps.Count - 1].id, "Le TP se termine par le rangement");
            var deposit = Object.FindAnyObjectByType<DepotCollecteur>();
            Assert.IsNotNull(deposit, "Zone de dépôt manquante");
            Assert.AreEqual("ranger", deposit.StepId);
            Assert.IsTrue(deposit.GetComponent<Collider>().isTrigger);
            var collector = GameObject.Find("Collecteur_OPCT");
            Assert.IsNotNull(collector);
            Assert.Less(Vector3.Distance(collector.transform.position, deposit.transform.position), 0.2f, "Zone juste au-dessus du collecteur");
            Assert.Contains("ranger", collector.GetComponent<StepHighlight>().stepIds);
            Assert.Contains("ranger", GameObject.Find("Scalpel").GetComponent<StepHighlight>().stepIds);
        }

        // Itération 6
        [Test]
        public void Iter06_FicheOrganeFlottante_PresenteEtSansCollider()
        {
            BuildScene();
            var card = Object.FindAnyObjectByType<Projet.UI.FicheOrganeFlottante>();
            Assert.IsNotNull(card, "Fiche flottante manquante");
            Assert.IsNotNull(card.text);
            Assert.IsNotNull(card.root);
            Assert.IsEmpty(card.GetComponentsInChildren<Collider>(true), "La fiche ne doit bloquer ni le rayon ni le scalpel");
        }

        // Itération 7
        [Test]
        public void Iter07_DeuxBoutonsDeFin_RecommencerEtExamen()
        {
            BuildScene();
            var buttons = Object.FindObjectsByType<RestartButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(2, buttons.Length);
            Assert.AreEqual(1, System.Array.FindAll(buttons, b => b.examMode).Length, "Un seul bouton « Mode examen »");
            var show = Object.FindAnyObjectByType<Projet.Core.ShowWhenFinished>();
            foreach (var b in buttons)
                Assert.IsTrue(b.transform.IsChildOf(show.target.transform), $"{b.name} apparaît en fin de partie");
        }

        // Itération 8 : la veine est sous la ligne d'incision, assez bas pour ne pas être touchée en suivant les points
        [Test]
        public void Iter08_VeineSousLaLigne_SansGenerLeGesteNormal()
        {
            ScenarioManager scenario = BuildScene();
            var vein = Object.FindAnyObjectByType<VeineAbdominale>();
            Assert.IsNotNull(vein, "Veine abdominale manquante");
            Assert.AreEqual("incision-peau", vein.StepId);
            Physics.SyncTransforms();
            Bounds veinBounds = vein.GetComponent<Collider>().bounds;
            float tipRadius = Object.FindAnyObjectByType<ScalpelTip>().GetComponent<SphereCollider>().radius
                * Object.FindAnyObjectByType<ScalpelTip>().transform.lossyScale.x;
            foreach (var dot in Object.FindObjectsByType<IncisionCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Vector3 p = dot.transform.position;
                Assert.Greater(p.y - tipRadius - veinBounds.max.y, 0.005f, $"{dot.name} : la pointe posée sur le point ne touche pas la veine");
                Assert.IsTrue(p.z >= veinBounds.min.z - 0.03f && p.z <= veinBounds.max.z + 0.03f, $"{dot.name} : la veine suit la ligne");
            }
            StringAssert.Contains("veine abdominale", scenario.Steps.Find(s => s.id == "incision-peau").instruction);
        }

        // Itération 9
        [Test]
        public void Iter09_BoutonHauteur_ToujoursVisibleEtAViser()
        {
            BuildScene();
            var button = Object.FindAnyObjectByType<RecalibrerHauteur>();
            Assert.IsNotNull(button, "Bouton Hauteur manquant");
            Assert.IsTrue(button.gameObject.activeInHierarchy, "Disponible dès le début");
            Assert.IsNotNull(button.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>());
            Assert.IsNull(button.GetComponentInParent<Projet.Core.HideAfterStep>(), "Pas caché après le tutoriel");
        }

        // Itération 10 : build Quest autonome (Android) correctement configuré dans OpenXR
        [Test]
        public void Iter10_OpenXRAndroid_MetaQuestEtManettesActives()
        {
            if (!UnityEditor.BuildPipeline.IsBuildTargetSupported(UnityEditor.BuildTargetGroup.Android, UnityEditor.BuildTarget.Android))
                Assert.Ignore("Module Android non installé sur ce PC : réglages Quest autonome non vérifiables.");
            var settings = UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(UnityEditor.BuildTargetGroup.Android);
            Assert.IsNotNull(settings, "Pas de réglages OpenXR pour Android : lancer Dissection > Configurer le projet");
            var quest = settings.GetFeature<UnityEngine.XR.OpenXR.Features.MetaQuestSupport.MetaQuestFeature>();
            Assert.IsNotNull(quest, "Feature Meta Quest Support absente");
            Assert.IsTrue(quest.enabled, "Meta Quest Support désactivée : l'APK ne démarre pas en VR");
            var touch = settings.GetFeature<UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile>();
            Assert.IsTrue(touch != null && touch.enabled, "Profil Oculus Touch désactivé sur Android");
        }

        // Itération 11
        [Test]
        public void Iter11_BoutonGaucher_DeplaceInstrumentsEtGants_PasLeCubeDuTutoriel()
        {
            ScenarioManager scenario = BuildScene();
            var mode = Object.FindAnyObjectByType<ModeGaucher>();
            Assert.IsNotNull(mode, "Bouton gaucher manquant");
            var names = mode.objets.ConvertAll(t => t.name);
            foreach (string expected in new[] { "Scalpel", "Gants", "Pince", "Epingle_1", "Epingle_4" })
                Assert.Contains(expected, names);
            Assert.IsFalse(names.Contains("Cube_Entrainement"), "Le cube du tutoriel ne bouge pas");
            Assert.AreEqual(GameObject.Find("Grenouille").transform.position.x, mode.axeX, 1e-4f);
            // Les consignes ne disent plus « à gauche » / « à droite » pour les objets qui changent de côté
            foreach (string id in new[] { "gants", "epingler" })
            {
                ScenarioStep step = scenario.Steps.Find(s => s.id == id);
                StringAssert.DoesNotContain("à gauche", step.instruction + step.hint, id);
                StringAssert.DoesNotContain("à droite", step.instruction + step.hint, id);
            }
        }

        // Itération 12
        [Test]
        public void Iter12_AideAutomatique_PresenteEtChaqueEtapeASonAide()
        {
            ScenarioManager scenario = BuildScene();
            Assert.IsNotNull(scenario.GetComponent<AideAutomatique>());
            foreach (ScenarioStep step in scenario.Steps)
                Assert.IsFalse(string.IsNullOrEmpty(step.hint), $"Étape {step.id} sans aide");
        }

        // Itération 13
        [Test]
        public void Iter13_ExportResultats_RelieALEvaluation()
        {
            ScenarioManager scenario = BuildScene();
            var export = scenario.GetComponent<ExportResultats>();
            Assert.IsNotNull(export, "Export des résultats manquant");
            Assert.AreEqual(scenario.GetComponent<EvaluationManager>(), export.evaluation);
            Assert.IsTrue(string.IsNullOrEmpty(export.filePath), "Fichier par défaut dans persistentDataPath");
        }

        // Itération 17
        [Test]
        public void Iter17_BoitePetriBonus_SurLaTablePresDeLaGrenouille()
        {
            BuildScene();
            var bonus = Object.FindAnyObjectByType<BonusPetri>();
            Assert.IsNotNull(bonus, "Boîte de Petri bonus manquante");
            Assert.IsTrue(bonus.GetComponent<Collider>().isTrigger);
            Vector3 frog = GameObject.Find("Grenouille").transform.position;
            Assert.Less(Vector3.Distance(frog, bonus.transform.position), 0.5f, "À portée de main");
            Assert.Greater(bonus.transform.position.y, 0.8f, "Sur la table");
        }

        // Itération 20 : le tutoriel fait découvrir les boutons d'accessibilité
        [Test]
        public void Iter20_PremiereConsigne_PresenteLesBoutonsDAccessibilite()
        {
            ScenarioManager scenario = BuildScene();
            string first = scenario.Steps[0].instruction;
            StringAssert.Contains("Ajuster la hauteur", first);
            StringAssert.Contains("Gaucher / Droitier", first);
            // Les libellés cités existent bien dans la scène
            Assert.IsNotNull(GameObject.Find("Bouton_Hauteur"));
            Assert.IsNotNull(GameObject.Find("Bouton_Gaucher"));
            Assert.Less(GameObject.Find("Bouton_Hauteur").transform.position.x, 0f, "À gauche du panneau");
        }
    }
}
