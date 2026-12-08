using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Projet.Core;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Tests
{
    /// <summary>
    /// « Joueur novice » : rejoue le tutoriel sur la VRAIE scène générée (Dissection_Proto.unity),
    /// avec les vrais composants XRI, en faisant ce qu'un débutant fait : mauvais ordre, mauvais objet,
    /// bouton martelé, objet gardé en main, objet perdu...
    ///
    /// Les tests de la catégorie « BugConnu » décrivent le comportement ATTENDU et échouent tant que
    /// le correctif n'est pas fait (voir le rapport du test joueur novice).
    /// Prérequis : régénérer la scène (Dissection > Créer la scène prototype) avant de lancer.
    /// </summary>
    public class TutorielJoueurNoviceTests
    {
        private const string ScenePath = "Assets/_Projet/Scenes/Dissection_Proto.unity";

        private ScenarioManager scenario;
        private EvaluationManager evaluation;
        private XRInteractionManager manager;
        private MainTest main1, main2;
        private readonly List<string> exceptions = new List<string>();
        private readonly List<string> messages = new List<string>();

        /// <summary>Main de test : serre le bouton de saisie quand on le lui dit.</summary>
        private class MainTest : XRDirectInteractor
        {
            public bool Serre;
            public override bool isSelectActive => Serre;
        }

        // --- Mise en place ------------------------------------------------------------------

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true; // pas de casque : XR peut se plaindre
            GameEvents.ClearAllListeners();
            OrganInfo.ClearListeners();
            exceptions.Clear();
            messages.Clear();
            Application.logMessageReceived += OnLog;

            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;

            scenario = ScenarioManager.Instance;
            Assert.IsNotNull(scenario, "ScenarioManager introuvable : régénère la scène");
            evaluation = Object.FindFirstObjectByType<EvaluationManager>();
            GameEvents.MistakeMade += m => messages.Add(m);

            main1 = CreerMain("Main_Test_1");
            main2 = CreerMain("Main_Test_2");
            yield return null;
            manager = main1.interactionManager;
            Assert.IsNotNull(manager, "XRInteractionManager");
            Assert.AreEqual("tuto-bouton", scenario.CurrentStep.id);
#else
            Assert.Ignore("Tests réservés à l'éditeur");
            yield break;
#endif
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (ScenarioManager.Instance != null) Object.Destroy(ScenarioManager.Instance.gameObject);
            yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception) exceptions.Add(condition);
        }

        private static MainTest CreerMain(string nom)
        {
            var go = new GameObject(nom);
            go.SetActive(false);
            go.transform.position = new Vector3(0f, -50f, 0f); // loin de tout tant qu'elle ne saisit rien
            go.AddComponent<SphereCollider>().isTrigger = true;
            go.GetComponent<SphereCollider>().radius = 0.005f;
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<MainTest>();
            go.SetActive(true);
            return go.GetComponent<MainTest>();
        }

        // --- Gestes du joueur ----------------------------------------------------------------

        private static T Trouver<T>(string chemin) where T : Component
        {
            GameObject go = GameObject.Find(chemin);
            Assert.IsNotNull(go, $"Objet introuvable : {chemin}");
            T c = go.GetComponent<T>();
            Assert.IsNotNull(c, $"{chemin} : composant {typeof(T).Name} manquant");
            return c;
        }

        private XRGrabInteractable Cube => Trouver<XRGrabInteractable>("Coin_Tutoriel/Cube_Entrainement");
        private XRSimpleInteractable BoutonVert => Trouver<XRSimpleInteractable>("Coin_Tutoriel/Bouton_Vert");
        private XRSocketInteractor Cercle => Trouver<XRSocketInteractor>("Coin_Tutoriel/Emplacement_Cube");
        private XRGrabInteractable Gants => Trouver<XRGrabInteractable>("Gants");
        private XRGrabInteractable Scalpel => Trouver<XRGrabInteractable>("Scalpel");

        private void Saisir(MainTest main, XRBaseInteractable objet)
        {
            main.transform.position = objet.transform.position;
            main.Serre = true;
            manager.SelectEnter((IXRSelectInteractor)main, (IXRSelectInteractable)objet);
        }

        private void Lacher(MainTest main, XRBaseInteractable objet)
        {
            main.Serre = false;
            if (main.IsSelecting((IXRSelectInteractable)objet)) manager.SelectExit((IXRSelectInteractor)main, (IXRSelectInteractable)objet);
            main.transform.position = new Vector3(0f, -50f, 0f);
        }

        private void Viser(MainTest main, XRBaseInteractable objet)
        {
            Saisir(main, objet);
            Lacher(main, objet);
        }

        /// <summary>Lâche l'objet au-dessus du socket : il s'y enclenche seulement si le socket l'accepte (calques, filtres).</summary>
        private bool PoserDans(MainTest main, XRBaseInteractable objet, XRSocketInteractor socket)
        {
            Lacher(main, objet);
            bool accepte = socket.isActiveAndEnabled
                           && (socket.interactionLayers.value & objet.interactionLayers.value) != 0
                           && socket.CanSelect((IXRSelectInteractable)objet)
                           && objet.IsSelectableBy((IXRSelectInteractor)socket);
            if (accepte) manager.SelectEnter((IXRSelectInteractor)socket, (IXRSelectInteractable)objet);
            return accepte;
        }

        private IEnumerator FinirLeTutoriel()
        {
            Viser(main1, BoutonVert);
            yield return null;
            XRGrabInteractable cube = Cube;
            Saisir(main1, cube);
            yield return null;
            PoserDans(main1, cube, Cercle);
            yield return null;
        }

        // --- Parcours sans faute (contrôle) -----------------------------------------------------

        [UnityTest]
        public IEnumerator ParcoursNormal_BoutonPuisCube_ArriveAuxGants()
        {
            Viser(main1, BoutonVert);
            yield return null;
            Assert.AreEqual("tuto-saisir", scenario.CurrentStep.id);
            XRGrabInteractable cube = Cube;
            Saisir(main1, cube);
            yield return null;
            Assert.IsTrue(PoserDans(main1, cube, Cercle), "Le cercle accepte le cube");
            yield return null;
            Assert.AreEqual("gants", scenario.CurrentStep.id);
            Assert.IsFalse(GameObject.Find("Coin_Tutoriel"), "Le coin tutoriel disparaît");
            Assert.IsEmpty(exceptions, "Aucune exception en cachant le coin pendant la pose du cube");
        }

        [UnityTest]
        public IEnumerator BoutonMartele_PasDePenalite_EtResteSurEtape2()
        {
            for (int i = 0; i < 5; i++) Viser(main1, BoutonVert);
            yield return null;
            Assert.AreEqual("tuto-saisir", scenario.CurrentStep.id, "Marteler le bouton ne saute pas l'étape du cube");
            Assert.AreEqual(0, evaluation.Mistakes, "Pas de pénalité au tutoriel");
        }

        [UnityTest]
        public IEnumerator ToucheATout_PendantLeTutoriel_AucunePenaliteNiPoint()
        {
            Viser(main1, Gants);                                     // gants trop tôt
            yield return null;
            Saisir(main1, Scalpel);                                  // scalpel trop tôt
            yield return null;
            Lacher(main1, Scalpel);
            var grenouille = GameObject.Find("Grenouille")?.GetComponent<XRGrabInteractable>();
            if (grenouille != null) Viser(main1, grenouille);        // grenouille sans gants
            yield return null;

            yield return FinirLeTutoriel();
            Assert.AreEqual("gants", scenario.CurrentStep.id);
            Assert.AreEqual(0, evaluation.Mistakes, "Les bêtises du tutoriel ne comptent pas");
            Assert.AreEqual(0, evaluation.Score);
        }

        // --- Bugs trouvés ----------------------------------------------------------------------------

        [UnityTest, Category("BugConnu")]
        public IEnumerator CubePoseAvantLeBouton_PuisBouton_LeTutorielSeTermine()
        {
            // Le novice voit le cube avant de lire la consigne : il le pose tout de suite dans le cercle.
            XRGrabInteractable cube = Cube;
            Saisir(main1, cube);
            yield return null;
            PoserDans(main1, cube, Cercle);
            yield return null;
            Assert.AreEqual("tuto-bouton", scenario.CurrentStep.id);

            Viser(main1, BoutonVert);
            yield return null;
            yield return null;
            Assert.AreEqual("gants", scenario.CurrentStep.id,
                "Le cube est déjà dans le cercle : l'étape 2 doit se valider seule (sinon il faut le ressortir et le reposer, sans que rien ne le dise)");
        }

        [UnityTest, Category("BugConnu")]
        public IEnumerator GantsPosesDansLeCercle_NeValidentRien()
        {
            // « Attrape le cube bleu » : les gants sont aussi une boîte bleue, posée juste à côté.
            Viser(main1, BoutonVert);
            yield return null;
            XRGrabInteractable gants = Gants;
            Saisir(main1, gants);
            yield return null;
            PoserDans(main1, gants, Cercle);
            yield return null;

            Assert.AreEqual("tuto-saisir", scenario.CurrentStep.id, "Les gants dans le cercle ne doivent pas finir le tutoriel (ni l'étape gants)");
            Assert.IsTrue(gants.gameObject.activeInHierarchy, "Les gants sont toujours là");
        }

        [UnityTest, Category("BugConnu")]
        public IEnumerator ScalpelPoseDansLeCercle_NeValidePasLeTutoriel()
        {
            Viser(main1, BoutonVert);
            yield return null;
            XRGrabInteractable scalpel = Scalpel;
            Saisir(main1, scalpel);
            yield return null;
            PoserDans(main1, scalpel, Cercle);
            yield return null;
            Assert.AreEqual("tuto-saisir", scenario.CurrentStep.id, "Seul le cube valide l'étape 2");
        }

        [UnityTest, Category("BugConnu")]
        public IEnumerator GantsGardesEnMain_ValidentDesQueLEtapeGantsCommence()
        {
            // Le novice attrape les gants pendant le tutoriel et ne les lâche plus.
            XRGrabInteractable gants = Gants;
            Saisir(main2, gants);
            yield return null;
            yield return FinirLeTutoriel();
            yield return null;
            Assert.AreNotEqual("gants", scenario.CurrentStep.id,
                "Il tient déjà les gants : l'étape doit se valider (sinon il doit les lâcher et les reprendre sans le savoir)");
        }

        [UnityTest, Category("BugConnu")]
        public IEnumerator CubeTombeHorsDePortee_RevientSurLeGueridon()
        {
            // Lancé trop fort : le cube traverse le sol ou part loin. Sans déplacement, impossible de le récupérer.
            Viser(main1, BoutonVert);
            yield return null;
            XRGrabInteractable cube = Cube;
            Vector3 depart = cube.transform.position;
            cube.transform.position = new Vector3(depart.x, -3f, depart.z);
            yield return new WaitForSeconds(3f);
            Assert.Greater(cube.transform.position.y, 0.5f, "Un objet indispensable perdu doit réapparaître à sa place");
            Assert.Less(Vector3.Distance(cube.transform.position, depart), 0.3f);
        }
    }
}
