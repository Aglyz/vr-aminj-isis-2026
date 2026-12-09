using System.Collections;
using NUnit.Framework;
using Projet.Interactions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Tests
{
    /// <summary>Objet tenu : le joystick de la main qui le tient le fait tourner, et ne téléporte / tourne plus le joueur.</summary>
    public class RotationAuJoystickTests
    {
        private TestScene scene;
        private MainTest main;
        private InputActionMap locoGauche, locoDroite;

        private class MainTest : XRDirectInteractor
        {
            public bool Serre;
            public override bool isSelectActive => Serre;
        }

        [TearDown]
        public void TearDown()
        {
            RotationAuJoystick.Joystick.Forcer(RotationAuJoystick.Main.Gauche, null);
            RotationAuJoystick.Joystick.Forcer(RotationAuJoystick.Main.Droite, null);
            scene?.Dispose();
            locoGauche?.Dispose();
            locoDroite?.Dispose();
            locoGauche = locoDroite = null;
        }

        // --- Calcul --------------------------------------------------------------------------

        [Test]
        public void Tourner_StickADroite_FaitPivoterAutourDeLaVerticale_AutourDuPointDePrise()
        {
            Quaternion main = Quaternion.Euler(20f, 35f, -10f); // poignet tourné : le résultat ne doit pas en dépendre
            Quaternion ajout = RotationAuJoystick.Tourner(Quaternion.identity, main, new Vector2(1f, 0f), 90f, Vector3.right);
            var pivot = new Vector3(0.1f, 1f, 0.2f);
            var objet = new Pose(pivot + Vector3.forward * 0.1f, Quaternion.identity);
            Pose tourne = RotationAuJoystick.Appliquer(objet, pivot, main, ajout);
            AssertProche(Vector3.right, tourne.rotation * Vector3.forward, "L'avant de l'objet part vers la droite");
            AssertProche(pivot + Vector3.right * 0.1f, tourne.position, "Il tourne autour du point de prise");
        }

        [Test]
        public void Tourner_StickVersLeHaut_BasculeLeHautDeLObjetLoinDuJoueur()
        {
            Quaternion ajout = RotationAuJoystick.Tourner(Quaternion.identity, Quaternion.identity, new Vector2(0f, 1f), 90f, Vector3.right);
            Pose tourne = RotationAuJoystick.Appliquer(new Pose(Vector3.zero, Quaternion.identity), Vector3.zero, Quaternion.identity, ajout);
            AssertProche(Vector3.forward, tourne.rotation * Vector3.up, "Le haut de l'objet bascule vers l'avant");
        }

        [Test]
        public void ZoneMorte_StickAuRepos_NeTournePas()
        {
            Assert.AreEqual(Vector2.zero, RotationAuJoystick.AppliquerZoneMorte(new Vector2(0.1f, 0.1f), 0.2f));
            Assert.AreEqual(1f, RotationAuJoystick.AppliquerZoneMorte(Vector2.right, 0.2f).x, 1e-4f);
        }

        // --- En jeu --------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator ObjetTenu_StickPousse_LObjetTourneDansLaMain_PuisRotationOublieeAuLacher()
        {
            yield return CreerRig();
            XRGrabInteractable objet = CreerObjet();
            var rotation = objet.GetComponent<RotationAuJoystick>();
            Assert.IsNotNull(rotation, "Ajouté avec la télékinésie");

            Saisir(objet);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(RotationAuJoystick.Main.Gauche, rotation.MainQuiTient);
            Quaternion avant = objet.transform.rotation;
            Vector3 prise = main.GetAttachTransform(objet).position;

            RotationAuJoystick.Joystick.Forcer(RotationAuJoystick.Main.Gauche, Vector2.right);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) yield return null;
            RotationAuJoystick.Joystick.Forcer(RotationAuJoystick.Main.Gauche, Vector2.zero);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.Greater(Quaternion.Angle(Quaternion.identity, rotation.RotationAjoutee), 10f, "Le stick a fait tourner l'objet");
            Assert.Greater(Quaternion.Angle(avant, objet.transform.rotation), 10f, "L'objet a tourné à l'écran");
            Assert.Less(Vector3.Distance(prise, main.GetAttachTransform(objet).position), 0.01f, "La main n'a pas bougé");

            Lacher(objet);
            yield return null;
            yield return null;
            Assert.AreEqual(RotationAuJoystick.Main.Aucune, rotation.MainQuiTient);
            Assert.AreEqual(Quaternion.identity, rotation.RotationAjoutee, "Rotation oubliée au lâcher");
        }

        [UnityTest]
        public IEnumerator ObjetTenu_CoupeTeleportationEtRotationDeCetteMainSeulement_RenduesStickRelache()
        {
            yield return CreerRig();
            InputAction crans = locoGauche.FindAction("Snap Turn");
            InputAction teleport = locoGauche.FindAction("Teleport Mode");
            InputAction cransDroite = locoDroite.FindAction("Snap Turn");
            XRGrabInteractable objet = CreerObjet();
            yield return null;
            Assert.IsTrue(crans.enabled && teleport.enabled && cransDroite.enabled);

            Saisir(objet);
            yield return null;
            yield return null;
            Assert.IsFalse(crans.enabled, "Main gauche : plus de rotation par crans");
            Assert.IsFalse(teleport.enabled, "Main gauche : plus de téléportation");
            Assert.IsTrue(cransDroite.enabled, "La main droite garde sa locomotion");

            // Le gestionnaire de manette XRI peut rallumer l'action : on la recoupe.
            crans.Enable();
            yield return null;
            Assert.IsFalse(crans.enabled, "Recoupée à l'image suivante");

            // Lâché, stick encore poussé : on ne rend pas la main (sinon demi-tour immédiat).
            RotationAuJoystick.Joystick.Forcer(RotationAuJoystick.Main.Gauche, Vector2.right);
            Lacher(objet);
            yield return null;
            yield return null;
            Assert.IsFalse(crans.enabled, "Toujours coupée tant que le stick est poussé");

            RotationAuJoystick.Joystick.Forcer(RotationAuJoystick.Main.Gauche, Vector2.zero);
            yield return null;
            yield return null;
            Assert.IsTrue(crans.enabled && teleport.enabled, "Locomotion rendue, stick relâché");
        }

        // --- Mise en place -------------------------------------------------------------------

        private IEnumerator CreerRig()
        {
            scene = new TestScene("gants");
            RotationAuJoystick.Joystick.Forcer(RotationAuJoystick.Main.Gauche, Vector2.zero);
            RotationAuJoystick.Joystick.Forcer(RotationAuJoystick.Main.Droite, Vector2.zero);
            locoGauche = CarteLocomotion("XRI Left Locomotion", "LeftHand");
            locoDroite = CarteLocomotion("XRI Right Locomotion", "RightHand");

            GameObject manette = scene.Create("Left Controller");
            manette.transform.position = new Vector3(0f, -50f, 0f);
            var go = new GameObject("Direct Interactor");
            go.SetActive(false);
            go.transform.SetParent(manette.transform, false);
            go.AddComponent<SphereCollider>().isTrigger = true;
            go.AddComponent<Rigidbody>().isKinematic = true;
            main = go.AddComponent<MainTest>();
            go.SetActive(true);
            yield return null;
        }

        private static InputActionMap CarteLocomotion(string nom, string main)
        {
            var carte = new InputActionMap(nom);
            carte.AddAction("Snap Turn", InputActionType.Value, $"<XRController>{{{main}}}/{{Primary2DAxis}}");
            carte.AddAction("Teleport Mode", InputActionType.Value, $"<XRController>{{{main}}}/{{Primary2DAxis}}");
            carte.Enable();
            return carte;
        }

        private XRGrabInteractable CreerObjet()
        {
            GameObject go = scene.Create("Organe_Test");
            go.SetActive(false);
            go.transform.position = new Vector3(0.05f, -50f, 0.05f);
            go.AddComponent<BoxCollider>().size = Vector3.one * 0.05f;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.attachEaseInTime = 0f;
            go.AddComponent<Telekinesie>();
            go.SetActive(true);
            return grab;
        }

        private void Saisir(XRGrabInteractable objet)
        {
            main.Serre = true;
            main.interactionManager.SelectEnter((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)main,
                (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)objet);
        }

        private void Lacher(XRGrabInteractable objet)
        {
            main.Serre = false;
            if (main.IsSelecting((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)objet))
                main.interactionManager.SelectExit((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)main,
                    (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)objet);
        }

        private static void AssertProche(Vector3 attendu, Vector3 obtenu, string message)
            => Assert.Less(Vector3.Distance(attendu, obtenu), 1e-3f, $"{message} : attendu {attendu}, obtenu {obtenu}");
    }
}
