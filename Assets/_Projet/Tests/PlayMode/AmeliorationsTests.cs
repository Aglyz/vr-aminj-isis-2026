using System.Collections;
using NUnit.Framework;
using Projet.Interactions;
using Projet.Pedagogie;
using Projet.UI;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Projet.Tests
{
    /// <summary>Tests des améliorations de la boucle d'itérations (docs/ITERATIONS.md).</summary>
    public class AmeliorationsTests
    {
        private TestScene scene;

        [TearDown] public void TearDown() => scene.Dispose();

        private InstructionPanel CreatePanel()
        {
            GameObject go = scene.Create("Panneau");
            go.SetActive(false);
            var panel = go.AddComponent<InstructionPanel>();
            panel.titleText = scene.Create("Titre").AddComponent<TextMeshPro>();
            panel.instructionText = scene.Create("Consigne").AddComponent<TextMeshPro>();
            panel.feedbackText = scene.Create("Retour").AddComponent<TextMeshPro>();
            panel.progressText = scene.Create("Progression").AddComponent<TextMeshPro>();
            panel.evaluation = scene.Evaluation;
            go.SetActive(true);
            return panel;
        }

        // Itération 1 : message de réussite propre à chaque étape
        [UnityTest]
        public IEnumerator Iter01_MessageDeReussite_PropreALEtape()
        {
            scene = new TestScene("a", "b", "fin"); // « fin » : la dernière étape ajoute l'anecdote de fin (itération 14)
            scene.Scenario.Steps[0].successMessage = "Grenouille bien fixée !";
            InstructionPanel panel = CreatePanel();
            yield return null;

            scene.Scenario.TryCompleteStep("a");
            Assert.AreEqual("Grenouille bien fixée !", panel.feedbackText.text);
            scene.Scenario.TryCompleteStep("b");
            Assert.AreEqual(ScenarioStep.DefaultSuccess, panel.feedbackText.text, "Sans message : « Bravo ! »");
        }

        // Itération 2 : bilan des erreurs par étape à la fin
        [UnityTest]
        public IEnumerator Iter02_BilanDesErreursParEtape()
        {
            scene = new TestScene("tuto", "a", "b", "c");
            scene.Scenario.Steps[0].isTutorial = true;
            scene.Scenario.Steps[1].title = "Fixer";
            scene.Scenario.Steps[3].title = "Incision";
            yield return null;

            scene.Scenario.TryCompleteStep("x"); // tutoriel : non compté
            scene.Scenario.TryCompleteStep("tuto");
            scene.Scenario.TryCompleteStep("x");
            scene.Scenario.TryCompleteStep("a");
            scene.Scenario.TryCompleteStep("b");
            scene.Scenario.TryCompleteStep("x");
            scene.Scenario.TryCompleteStep("x");
            scene.Scenario.TryCompleteStep("c");

            Assert.AreEqual(0, scene.Evaluation.MistakesForStep("tuto"));
            Assert.AreEqual(1, scene.Evaluation.MistakesForStep("a"));
            Assert.AreEqual(0, scene.Evaluation.MistakesForStep("b"));
            Assert.AreEqual(2, scene.Evaluation.MistakesForStep("c"));
            Assert.AreEqual("À revoir : Fixer (1 erreur), Incision (2 erreurs)", scene.Evaluation.GetStepReview());
            StringAssert.Contains("À revoir", scene.Evaluation.GetSummary());

            scene.Scenario.StartScenario();
            Assert.AreEqual("Sans faute à toutes les étapes !", scene.Evaluation.GetStepReview(), "Remis à zéro en recommençant");
        }

        // Itération 3 : repères d'incision jaune → bleu, et le point validé rétrécit
        [UnityTest]
        public IEnumerator Iter03_PointValide_DevientBleuEtRetrecit()
        {
            scene = new TestScene("a");
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.transform.SetParent(scene.Create("Ligne").transform);
            dot.transform.localScale = Vector3.one * 0.02f;
            var checkpoint = dot.AddComponent<IncisionCheckpoint>();
            yield return null;

            Assert.IsFalse(checkpoint.IsDone);
            checkpoint.MarkDone();
            yield return null;
            Assert.IsTrue(checkpoint.IsDone);
            Assert.AreEqual(IncisionCheckpoint.DoneColor, dot.GetComponent<Renderer>().material.color);
            Assert.AreEqual(0.02f * IncisionCheckpoint.DoneScale, dot.transform.localScale.x, 1e-5f, "Repère de forme, pas seulement de couleur");
            // Jaune et bleu diffèrent nettement en luminosité (lisible même sans voir les couleurs)
            Assert.Greater(IncisionCheckpoint.TodoColor.grayscale - IncisionCheckpoint.DoneColor.grayscale, 0.3f);
        }

        // Itération 4 : record gardé entre les parties
        [UnityTest]
        public IEnumerator Iter04_Record_BattuPuisAffiche()
        {
            scene = new TestScene("a", "b");
            scene.Evaluation.recordKey = "Test_Record";
            scene.Evaluation.ClearRecord();
            try
            {
                yield return null;
                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("x"); // -2
                scene.Scenario.TryCompleteStep("b");
                Assert.IsTrue(scene.Evaluation.NewRecord, "Première partie = record");
                Assert.AreEqual(18, scene.Evaluation.BestScore);
                StringAssert.Contains("Nouveau record", scene.Evaluation.GetSummary());

                scene.Scenario.StartScenario();
                Assert.IsFalse(scene.Evaluation.NewRecord);
                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("x");
                scene.Scenario.TryCompleteStep("x"); // -4 : moins bien
                scene.Scenario.TryCompleteStep("b");
                Assert.IsFalse(scene.Evaluation.NewRecord);
                Assert.AreEqual(18, scene.Evaluation.BestScore, "Le record reste");
                StringAssert.Contains("Record à battre : 18 pts", scene.Evaluation.GetSummary());

                scene.Scenario.StartScenario();
                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("b"); // 20 : meilleur
                Assert.IsTrue(scene.Evaluation.NewRecord);
                Assert.AreEqual(20, scene.Evaluation.BestScore);
            }
            finally { scene.Evaluation.ClearRecord(); }
        }

        // Itération 5 : la lame du scalpel entre dans le collecteur → étape « ranger » validée (vraie physique)
        [UnityTest]
        public IEnumerator Iter05_LameDansLeCollecteur_ValideRanger_SeulementAuBonMoment()
        {
            scene = new TestScene("identifier", "ranger");
            GameObject deposit = scene.Create("Depot");
            deposit.transform.position = new Vector3(10f, 0f, 0f);
            var box = deposit.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = Vector3.one * 0.15f;
            var depot = deposit.AddComponent<DepotCollecteur>();

            GameObject scalpel = scene.Create("Scalpel");
            scalpel.transform.position = new Vector3(10f, 1f, 0f);
            var body = scalpel.AddComponent<Rigidbody>();
            body.isKinematic = true;
            GameObject tip = scene.Create("Pointe");
            tip.transform.SetParent(scalpel.transform, false);
            var sphere = tip.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.008f;
            tip.AddComponent<ScalpelTip>();
            yield return null;

            // Trop tôt : rien ne se passe, pas d'erreur
            body.MovePosition(deposit.transform.position);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(depot.Depose);
            Assert.IsEmpty(scene.Mistakes);

            body.MovePosition(new Vector3(10f, 1f, 0f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            scene.Scenario.TryCompleteStep("identifier");

            body.MovePosition(deposit.transform.position);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(depot.Depose);
            Assert.IsTrue(scene.ScenarioFinished);
            Assert.IsEmpty(scene.Mistakes);
        }

        // Itération 6 : fiche organe flottante au-dessus de l'organe survolé
        [UnityTest]
        public IEnumerator Iter06_FicheFlottante_AuDessusDeLOrganeSurvole()
        {
            scene = new TestScene("identifier");
            GameObject heart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            heart.transform.SetParent(scene.Create("Grenouille").transform);
            heart.transform.position = new Vector3(0f, 1f, 0.5f);
            heart.transform.localScale = Vector3.one * 0.1f;
            var organ = heart.AddComponent<OrganInfo>();
            organ.organName = "Cœur";
            organ.function = "Pompe le sang.";
            GameObject liver = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            liver.transform.SetParent(heart.transform.parent);
            var other = liver.AddComponent<OrganInfo>();

            GameObject cardGo = scene.Create("Fiche");
            cardGo.SetActive(false);
            var card = cardGo.AddComponent<FicheOrganeFlottante>();
            GameObject textGo = scene.Create("Texte");
            textGo.transform.SetParent(cardGo.transform);
            card.text = textGo.AddComponent<TextMeshPro>();
            GameObject viewer = scene.Create("Joueur");
            viewer.transform.position = new Vector3(0f, 1.6f, 0f);
            card.viewer = viewer.transform;
            cardGo.SetActive(true);
            yield return null;
            Assert.IsFalse(card.IsVisible, "Cachée au départ");

            organ.SetHover(true);
            yield return null;
            Assert.IsTrue(card.IsVisible);
            Assert.AreEqual(organ, card.Current);
            StringAssert.Contains("Cœur", card.text.text);
            Assert.Greater(cardGo.transform.position.y, 1.05f, "Au-dessus du haut de l'organe");
            Assert.Less(cardGo.transform.position.y, 1.2f, "Mais tout près");
            Assert.Greater(Vector3.Dot(cardGo.transform.forward, cardGo.transform.position - viewer.transform.position), 0f, "Lisible de face par le joueur");

            other.SetHover(false); // un autre organe qu'on quitte ne cache pas la fiche
            Assert.IsTrue(card.IsVisible);
            organ.SetHover(false);
            Assert.IsFalse(card.IsVisible);
        }

        // Itération 7 : mode examen (sans tutoriel ni aide visuelle, record séparé)
        [UnityTest]
        public IEnumerator Iter07_ModeExamen_SansTutorielNiSurbrillance_RecordSepare()
        {
            scene = new TestScene("tuto", "a", "b");
            scene.Scenario.Steps[0].isTutorial = true;
            scene.Evaluation.recordKey = "Test_Record";
            scene.Evaluation.ClearRecord();
            ScenarioManager.ExamModeNextRun = true;

            GameObject tool = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tool.transform.SetParent(scene.Create("Outils").transform);
            var highlight = tool.AddComponent<StepHighlight>();
            highlight.stepIds.Add("a");
            GameObject corner = scene.Create("Coin_Tutoriel");
            corner.AddComponent<Projet.Core.HideAfterStep>().stepId = "tuto";
            try
            {
                yield return null;
                Assert.IsTrue(scene.Scenario.ExamMode);
                Assert.AreEqual("a", scene.Scenario.CurrentStep.id, "Le tutoriel est sauté");
                Assert.IsFalse(highlight.IsHighlighted, "Pas de surbrillance en examen");
                Assert.IsFalse(corner.activeSelf, "Coin tutoriel caché");

                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("b");
                Assert.IsTrue(scene.ScenarioFinished);
                StringAssert.Contains("(examen)", scene.Evaluation.GetSummary());
                Assert.AreEqual(20, scene.Evaluation.BestScore);

                ScenarioManager.ExamModeNextRun = false;
                scene.Scenario.StartScenario();
                Assert.AreEqual("tuto", scene.Scenario.CurrentStep.id, "Mode normal : tutoriel");
                Assert.AreEqual(-1, scene.Evaluation.BestScore, "Le record normal est séparé de celui de l'examen");
                scene.Scenario.TryCompleteStep("tuto");
                Assert.IsTrue(highlight.IsHighlighted, "Surbrillance de retour en mode normal");
            }
            finally { scene.Evaluation.ClearRecord(); }
        }

        // Itération 8 : lame trop enfoncée pendant l'incision = veine abdominale touchée = erreur
        [UnityTest]
        public IEnumerator Iter08_VeineAbdominale_ToucheeAuScalpel_EstUneErreur()
        {
            scene = new TestScene("epingler", "incision-peau", "rabats");
            GameObject veinGo = scene.Create("Veine");
            veinGo.transform.position = new Vector3(20f, 0f, 0f);
            var box = veinGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.012f, 0.006f, 0.18f);
            var vein = veinGo.AddComponent<VeineAbdominale>();

            GameObject scalpel = scene.Create("Scalpel");
            Vector3 away = new Vector3(20f, 0.5f, 0f);
            scalpel.transform.position = away;
            var body = scalpel.AddComponent<Rigidbody>();
            body.isKinematic = true;
            GameObject tip = scene.Create("Pointe");
            tip.transform.SetParent(scalpel.transform, false);
            var sphere = tip.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.008f;
            tip.AddComponent<ScalpelTip>();
            yield return null;

            IEnumerator Plonger()
            {
                body.MovePosition(veinGo.transform.position);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                body.MovePosition(away);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
            }

            yield return Plonger(); // étape « épingler » : la veine n'est pas en jeu
            Assert.AreEqual(0, vein.Touches);
            Assert.IsEmpty(scene.Mistakes);

            scene.Scenario.TryCompleteStep("epingler");
            yield return Plonger();
            Assert.AreEqual(1, vein.Touches);
            Assert.AreEqual(1, scene.Evaluation.Mistakes);
            Assert.AreEqual(VeineAbdominale.Message, scene.Mistakes[0]);
            Assert.AreEqual("incision-peau", scene.Scenario.CurrentStep.id, "L'erreur ne fait pas avancer l'étape");

            yield return Plonger(); // même geste, dans le délai : pas de double reproche
            Assert.AreEqual(1, vein.Touches);
        }

        // Itération 9 : bouton « Hauteur » pour jouer assis
        [UnityTest]
        public IEnumerator Iter09_RecalibrerHauteur_MetLesYeuxAuNiveauDeLaTable()
        {
            scene = new TestScene("a");
            GameObject origin = scene.Create("XR Origin");
            GameObject head = scene.Create("Camera");
            head.transform.SetParent(origin.transform);
            head.transform.localPosition = new Vector3(0.1f, 1.1f, 0f); // joueur assis
            var button = scene.Create("Bouton").AddComponent<RecalibrerHauteur>();
            button.origin = origin.transform;
            button.head = head.transform;
            yield return null;

            Assert.AreEqual(0.4f, button.Recalibrer(), 1e-4f);
            Assert.AreEqual(1.5f, head.transform.position.y, 1e-4f);
            Assert.AreEqual(0.1f, head.transform.position.x, 1e-4f, "Seule la hauteur change");

            head.transform.localPosition = new Vector3(0f, 1.9f, 0f); // le joueur se lève
            button.Recalibrer();
            Assert.AreEqual(1.5f, head.transform.position.y, 1e-4f, "On peut redescendre");
            Assert.IsEmpty(scene.Mistakes, "Ajuster la hauteur n'est jamais une erreur");
        }

        // Itération 11 : mode gaucher, les instruments passent de l'autre côté de la grenouille
        [UnityTest]
        public IEnumerator Iter11_ModeGaucher_InstrumentsEnMiroir_EtPlaceDeRetourSuit()
        {
            scene = new TestScene("a");
            GameObject scalpel = scene.Create("Scalpel");
            scalpel.transform.position = new Vector3(1.35f, 0.86f, 0.47f);
            scalpel.AddComponent<Rigidbody>().isKinematic = true;
            var home = scalpel.AddComponent<Reapparition>();
            var mode = scene.Create("Bouton_Gaucher").AddComponent<ModeGaucher>();
            mode.axeX = 1f;
            mode.objets.Add(scalpel.transform);
            yield return null;

            mode.Basculer();
            Assert.IsTrue(mode.Gaucher);
            Assert.AreEqual(0.65f, scalpel.transform.position.x, 1e-4f, "Symétrique par rapport à la grenouille");
            Assert.AreEqual(0.47f, scalpel.transform.position.z, 1e-4f);
            Assert.AreEqual(0.65f, home.HomePosition.x, 1e-4f, "S'il tombe, il revient du bon côté");

            scalpel.transform.position = new Vector3(5f, 0f, 5f);
            home.Respawn();
            Assert.AreEqual(0.65f, scalpel.transform.position.x, 1e-4f);

            mode.Basculer();
            Assert.IsFalse(mode.Gaucher);
            Assert.AreEqual(1.35f, scalpel.transform.position.x, 1e-4f, "Retour en mode droitier");
            Assert.IsEmpty(scene.Mistakes);
        }

        // Itération 12 : l'aide s'affiche seule si le joueur est bloqué, sans pénalité, jamais en examen
        [UnityTest]
        public IEnumerator Iter12_AideAutomatique_ApresUnBlocage_SansPenalite()
        {
            scene = new TestScene("a", "b");
            var aide = scene.Scenario.gameObject.AddComponent<AideAutomatique>();
            aide.delay = 0.3f;
            aide.repeatDelay = 0.3f;
            var infos = new System.Collections.Generic.List<string>();
            Projet.Core.GameEvents.InfoShown += (title, body) => { if (title == AideAutomatique.Title) infos.Add(body); };
            yield return null;

            yield return new WaitForSeconds(0.15f);
            Assert.IsEmpty(infos, "Pas tout de suite");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, infos.Count);
            Assert.AreEqual("aide-a", infos[0]);
            Assert.AreEqual(0, scene.Evaluation.Mistakes, "Aucune pénalité");

            scene.Scenario.TryCompleteStep("a"); // le progrès relance le délai
            int before = infos.Count;
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(before, infos.Count);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("aide-b", infos[infos.Count - 1]);

            ScenarioManager.ExamModeNextRun = true;
            scene.Scenario.StartScenario();
            before = infos.Count;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(before, infos.Count, "Pas d'aide en mode examen");
        }

        // Itération 13 : résultats exportés dans un CSV pour le professeur
        [UnityTest]
        public IEnumerator Iter13_ExportResultats_UneLigneParPartie()
        {
            scene = new TestScene("tuto", "a", "b");
            scene.Scenario.Steps[0].isTutorial = true;
            scene.Scenario.Steps[1].title = "Fixer";
            scene.Evaluation.recordKey = "Test_Record";
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "test_resultats.csv");
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            var export = scene.Scenario.gameObject.AddComponent<ExportResultats>();
            export.evaluation = scene.Evaluation;
            export.filePath = path;
            try
            {
                yield return null;
                scene.Scenario.TryCompleteStep("tuto");
                scene.Scenario.TryCompleteStep("x");
                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("b");
                scene.Scenario.StartScenario();
                scene.Scenario.TryCompleteStep("tuto");
                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("b");

                string[] lines = System.IO.File.ReadAllLines(path);
                Assert.AreEqual(3, lines.Length, "En-tête + 2 parties");
                StringAssert.Contains("Erreurs Fixer", lines[0]);
                string[] first = lines[1].Split(';');
                Assert.AreEqual("Entraînement", first[1]);
                Assert.AreEqual("20", first[2], "Erreur à 0 point : le score ne descend pas sous 0");
                Assert.AreEqual("20", first[3]);
                Assert.AreEqual("1", first[5]);
                Assert.AreEqual("1", first[7], "Erreur comptée à l'étape « Fixer »");
                Assert.AreEqual("0", first[8]);
                Assert.AreEqual("20", lines[2].Split(';')[2]);
            }
            finally
            {
                scene.Evaluation.ClearRecord();
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        // Itération 14 : anecdote « Le savais-tu ? » en fin de partie, différente à chaque partie
        [UnityTest]
        public IEnumerator Iter14_LeSavaisTu_EnFinDePartie_DifferentDUnePartieALAutre()
        {
            scene = new TestScene("a");
            scene.Evaluation.recordKey = "Test_Record";
            InstructionPanel panel = CreatePanel();
            try
            {
                yield return null;
                scene.Scenario.TryCompleteStep("a");
                string first = panel.LastFact;
                CollectionAssert.Contains(LeSavaisTu.Faits, first);
                StringAssert.Contains("Le savais-tu ?", panel.feedbackText.text);
                StringAssert.Contains(first, panel.feedbackText.text);
                StringAssert.Contains(ScenarioStep.DefaultSuccess, panel.feedbackText.text, "Le message de réussite reste");

                scene.Scenario.StartScenario();
                scene.Scenario.TryCompleteStep("a");
                Assert.AreNotEqual(first, panel.LastFact, "Une nouvelle anecdote à chaque partie");
                Assert.GreaterOrEqual(LeSavaisTu.Faits.Length, 6);
            }
            finally { scene.Evaluation.ClearRecord(); }
        }

        // Itération 15 : une remédiation reste affichée plus longtemps qu'un « bravo »
        [UnityTest]
        public IEnumerator Iter15_Remediation_ResteAfficheePlusLongtempsQueLaReussite()
        {
            scene = new TestScene("a", "b", "c");
            InstructionPanel panel = CreatePanel();
            Assert.Greater(panel.errorDuration, panel.feedbackDuration, "Réglages par défaut");
            panel.feedbackDuration = 0.2f;
            panel.errorDuration = 0.8f;
            yield return null;

            scene.Scenario.TryCompleteStep("a");
            yield return new WaitForSeconds(0.4f);
            Assert.IsEmpty(panel.feedbackText.text, "Réussite effacée");

            scene.Scenario.TryCompleteStep("c"); // erreur
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("aide-b", panel.feedbackText.text, "Remédiation encore lisible");
            yield return new WaitForSeconds(0.6f);
            Assert.IsEmpty(panel.feedbackText.text);
        }

        // Itération 16 : médaille chrono (or / argent) pour donner envie de rejouer plus vite
        [UnityTest]
        public IEnumerator Iter16_MedailleChrono_OrArgentEtObjectifSuivant()
        {
            scene = new TestScene("a", "b");
            scene.Evaluation.recordKey = "Test_Record";
            try
            {
                yield return null;
                scene.Evaluation.goldTime = 0.3f;
                scene.Evaluation.silverTime = 10f;
                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("b");
                Assert.AreEqual("or", scene.Evaluation.TimeMedal);
                StringAssert.Contains("OR", scene.Evaluation.GetSummary());

                scene.Scenario.StartScenario();
                yield return new WaitForSeconds(0.5f);
                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("b");
                Assert.AreEqual("argent", scene.Evaluation.TimeMedal);
                StringAssert.Contains("Vise l'or", scene.Evaluation.GetTimeMedalLine());

                scene.Scenario.StartScenario();
                scene.Scenario.TryCompleteStep("a");
                for (int i = 0; i < 5; i++) scene.Scenario.TryCompleteStep("x"); // 10 - 10 + 10 = 10 / 20 : pas réussi
                scene.Scenario.TryCompleteStep("b");
                Assert.IsFalse(scene.Evaluation.Passed);
                Assert.AreEqual(string.Empty, scene.Evaluation.TimeMedal, "Pas de médaille si la dissection est ratée, même vite");
            }
            finally { scene.Evaluation.ClearRecord(); }
        }

        // Itération 17 : défi bonus, un organe détaché déposé dans la boîte de Petri (vraie physique)
        [UnityTest]
        public IEnumerator Iter17_BonusPetri_OrganeDetacheDepose_UneFoisParOrgane()
        {
            scene = new TestScene("identifier", "ranger");
            scene.Evaluation.recordKey = "Test_Record";
            GameObject dish = scene.Create("Petri");
            dish.transform.position = new Vector3(30f, 1f, 0f);
            var box = dish.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = Vector3.one * 0.14f;
            var bonus = dish.AddComponent<BonusPetri>();

            GameObject heart = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            heart.transform.SetParent(scene.Create("Grenouille").transform);
            heart.transform.position = new Vector3(30f, 2f, 0f);
            heart.transform.localScale = Vector3.one * 0.03f;
            heart.AddComponent<Rigidbody>();
            heart.AddComponent<OrganInfo>().organName = "Cœur";
            var organ = heart.AddComponent<OrganeDetachable>();
            try
            {
                yield return null;
                var body = heart.GetComponent<Rigidbody>();

                body.MovePosition(dish.transform.position); // encore attaché : pas de bonus
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(0, bonus.Count);

                body.MovePosition(new Vector3(30f, 2f, 0f));
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                organ.Couper();
                body.isKinematic = true; // tenu en main
                body.MovePosition(dish.transform.position);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(1, bonus.Count);
                CollectionAssert.AreEqual(new[] { "Cœur" }, scene.Evaluation.Bonuses);
                Assert.IsFalse(bonus.Deposer(organ), "Le même organe ne compte qu'une fois");

                scene.Scenario.TryCompleteStep("identifier");
                scene.Scenario.TryCompleteStep("ranger");
                StringAssert.Contains("Bonus : Cœur extrait", scene.Evaluation.GetSummary());
                Assert.AreEqual(20, scene.Evaluation.Score, "Le bonus ne change pas la note sur 20 points");
                Assert.IsEmpty(scene.Mistakes);
            }
            finally { scene.Evaluation.ClearRecord(); }
        }

        // Itération 18 : bilan de fin compact (6 lignes au plus, aucune ligne vide)
        [UnityTest]
        public IEnumerator Iter18_BilanCompact_SixLignesAuPlus()
        {
            scene = new TestScene("a", "b");
            scene.Evaluation.recordKey = "Test_Record";
            scene.Evaluation.ClearRecord();
            try
            {
                yield return null;
                scene.Scenario.TryCompleteStep("a");
                scene.Scenario.TryCompleteStep("x");
                scene.Scenario.TryCompleteStep("b");
                string[] lines = scene.Evaluation.GetSummary().Split('\n');
                Assert.LessOrEqual(lines.Length, 6, scene.Evaluation.GetSummary());
                foreach (string line in lines) Assert.IsFalse(string.IsNullOrWhiteSpace(line), "Pas de ligne vide");
                StringAssert.Contains("Erreurs : 1", lines[1]);
                StringAssert.Contains("Temps :", lines[1]);
            }
            finally { scene.Evaluation.ClearRecord(); }
        }
    }
}
