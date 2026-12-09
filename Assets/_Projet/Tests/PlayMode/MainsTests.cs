using System.Collections;
using NUnit.Framework;
using Projet.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Tests
{
    /// <summary>Itérations « mains et prise des objets » (docs/ITERATIONS_MAINS.md) : comportement en jeu.</summary>
    public class MainsTests
    {
        private TestScene scene;
        private PlayerHands hands;
        private MainTest main;

        /// <summary>Main de test : serre le bouton de saisie quand on le lui dit.</summary>
        private class MainTest : XRDirectInteractor
        {
            public bool Serre;
            public override bool isSelectActive => Serre;
        }

        [TearDown] public void TearDown() => scene.Dispose();

        /// <summary>Une manette gauche avec un interacteur de saisie, et les mains virtuelles.</summary>
        private IEnumerator CreerRig()
        {
            scene = new TestScene("gants");
            GameObject controller = scene.Create("Left Controller");
            controller.transform.position = new Vector3(0f, -50f, 0f);
            var interactorGo = new GameObject("Direct Interactor");
            interactorGo.SetActive(false);
            interactorGo.transform.SetParent(controller.transform, false);
            var sphere = interactorGo.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.005f;
            interactorGo.AddComponent<Rigidbody>().isKinematic = true;
            main = interactorGo.AddComponent<MainTest>();
            interactorGo.SetActive(true);
            hands = scene.Create("Mains").AddComponent<PlayerHands>();
            yield return null;
            Assert.AreEqual(1, hands.Hands.Count);
        }

        private XRGrabInteractable CreerObjet(string nom)
        {
            GameObject go = scene.Create(nom);
            go.transform.position = new Vector3(3f, 1f, 0f);
            go.AddComponent<BoxCollider>().size = Vector3.one * 0.05f;
            go.AddComponent<Rigidbody>().isKinematic = true;
            return go.AddComponent<XRGrabInteractable>();
        }

        private void Saisir(XRGrabInteractable objet)
        {
            main.Serre = true;
            main.interactionManager.SelectEnter((IXRSelectInteractor)main, (IXRSelectInteractable)objet);
        }

        private void Lacher(XRGrabInteractable objet)
        {
            main.Serre = false;
            if (main.IsSelecting((IXRSelectInteractable)objet))
                main.interactionManager.SelectExit((IXRSelectInteractor)main, (IXRSelectInteractable)objet);
        }

        // Mains itération 2
        [UnityTest]
        public IEnumerator Mains02_ObjetTenu_LaMainPrendSaPose_PuisSuitLesBoutonsAuLacher()
        {
            yield return CreerRig();
            HandVisual hand = hands.Hands[0];
            XRGrabInteractable scalpel = CreerObjet("Scalpel_Test");
            scalpel.gameObject.AddComponent<PoseDeMain>().Regler(0.7f, 0.25f, 0.55f);

            // Le joueur serre grip et gâchette à fond : sans pose, la main ferait un poing.
            hand.SetInput(1f, 1f);
            Saisir(scalpel);
            yield return null;
            Assert.AreSame(scalpel.GetComponent<PoseDeMain>(), hand.PoseTenue, "La main tient le scalpel");
            hand.SnapToInput();
            Assert.AreEqual(0.7f, hand.GripCurl, 0.01f, "Doigts serrés sur le manche");
            Assert.AreEqual(0.25f, hand.IndexCurl, 0.01f, "Index presque tendu, posé sur la lame");
            Assert.AreEqual(0.55f, hand.ThumbCurl, 0.01f);

            Lacher(scalpel);
            yield return null;
            Assert.IsNull(hand.PoseTenue);
            hand.SnapToInput();
            Assert.AreEqual(1f, hand.IndexCurl, 0.01f, "Après le lâcher, la main suit de nouveau la gâchette");

            // Un objet sans pose ne change rien : la main suit les boutons.
            XRGrabInteractable cube = CreerObjet("Cube_Sans_Pose");
            hand.SetInput(0.3f, 0f);
            Saisir(cube);
            yield return null;
            hand.SnapToInput();
            Assert.IsNull(hand.PoseTenue);
            Assert.AreEqual(0.3f, hand.GripCurl, 0.01f);
            Lacher(cube);
        }
    }
}
