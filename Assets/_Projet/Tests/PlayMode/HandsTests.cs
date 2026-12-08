using System.Collections;
using NUnit.Framework;
using Projet.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Projet.Tests
{
    public class HandsTests
    {
        private TestScene scene;
        private GameObject leftVisual, rightVisual;

        [TearDown] public void TearDown() => scene.Dispose();

        /// <summary>Deux fausses manettes comme celles du XR Origin, avec leur modèle visible.</summary>
        private PlayerHands CreateRig()
        {
            scene = new TestScene("gants");
            leftVisual = new GameObject("Left Controller Visual");
            leftVisual.transform.SetParent(scene.Create("Left Controller").transform);
            var poke = new GameObject("Poke Point", typeof(MeshRenderer));
            poke.transform.SetParent(leftVisual.transform.parent);
            rightVisual = new GameObject("Right Controller Visual");
            rightVisual.transform.SetParent(scene.Create("Right Controller").transform);
            return scene.Create("Mains").AddComponent<PlayerHands>();
        }

        [UnityTest]
        public IEnumerator Mains_RemplacentLesManettes_SansCollider()
        {
            PlayerHands hands = CreateRig();
            yield return null;

            Assert.AreEqual(2, hands.Hands.Count);
            Assert.IsFalse(leftVisual.activeSelf, "Modèle de manette gauche caché");
            Assert.IsFalse(rightVisual.activeSelf, "Modèle de manette droite caché");
            Assert.IsFalse(GameObject.Find("Left Controller/Poke Point").GetComponent<Renderer>().enabled, "Pointe de poke cachée");
            Assert.AreEqual("Left Controller", hands.Hands[0].transform.parent.name);
            Assert.AreEqual(HandSide.Right, hands.Hands[1].side);
            foreach (HandVisual hand in hands.Hands)
            {
                Assert.Greater(hand.Renderers.Count, 15, "Paume, poignet et 15 phalanges");
                Assert.AreEqual(0, hand.GetComponentsInChildren<Collider>(true).Length, "Une main ne doit pas pousser les objets");
            }
        }

        [UnityTest]
        public IEnumerator Grip_FermeLesDoigts_GachetteFermeLIndex()
        {
            PlayerHands hands = CreateRig();
            yield return null;
            HandVisual hand = hands.Hands[0];
            Quaternion openMiddle = hand.MiddleBase.localRotation;
            Quaternion openIndex = hand.IndexBase.localRotation;

            hand.SetInput(1f, 0f);
            hand.SnapToInput();
            Assert.Greater(Quaternion.Angle(openMiddle, hand.MiddleBase.localRotation), 45f, "Le majeur se plie avec le grip");
            Assert.Less(Quaternion.Angle(openIndex, hand.IndexBase.localRotation), 1f, "L'index reste tendu");

            hand.SetInput(0f, 1f);
            hand.SnapToInput();
            Assert.Greater(Quaternion.Angle(openIndex, hand.IndexBase.localRotation), 45f, "L'index se plie avec la gâchette");

            // Lissage : sans SnapToInput, les doigts rejoignent la position en une fraction de seconde
            // (en temps réel : en batchmode les frames sont trop rapides pour compter en frames).
            hand.SetInput(0f, 0f);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(hand.IndexCurl, 0.1f);
        }

        [UnityTest]
        public IEnumerator Gants_ChangentLeMateriauDesMains()
        {
            PlayerHands hands = CreateRig();
            hands.skinMaterial = new Material(Shader.Find("Hidden/InternalErrorShader"));
            var glove = new Material(hands.skinMaterial) { name = "Gant" };
            var swap = scene.Create("Gants").AddComponent<GloveSwap>();
            swap.gloveMaterial = glove;
            yield return null;

            Assert.AreSame(hands.skinMaterial, hands.Hands[0].Renderers[0].sharedMaterial, "Peau avant l'étape Hygiène");
            swap.Apply();
            foreach (HandVisual hand in hands.Hands)
                foreach (Renderer r in hand.Renderers)
                    Assert.AreSame(glove, r.sharedMaterial);
        }
    }
}
