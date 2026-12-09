using NUnit.Framework;
using Projet.EditorTools;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Tests
{
    /// <summary>Vérifications de la scène générée pour les itérations « mains et prise des objets » (docs/ITERATIONS_MAINS.md).</summary>
    public class MainsSceneTests
    {
        private static readonly string[] Instruments = { "Scalpel", "Ciseaux", "Pince" };

        private static void BuildScene() => DissectionSceneBuilder.Build(false);

        private static XRGrabInteractable Grab(string name)
        {
            GameObject go = GameObject.Find(name);
            Assert.IsNotNull(go, name);
            var grab = go.GetComponent<XRGrabInteractable>();
            Assert.IsNotNull(grab, $"{name} saisissable");
            return grab;
        }

        // Mains itération 1 : les instruments se tiennent par le manche, pointe devant la main et un peu vers le bas
        [Test]
        public void Mains01_Instruments_TenusParLeManche_PointeDevantLaMain()
        {
            BuildScene();
            foreach (string name in Instruments)
            {
                XRGrabInteractable grab = Grab(name);
                Transform attach = grab.attachTransform;
                Assert.IsNotNull(attach, $"{name} : point de prise");
                Assert.AreNotSame(grab.transform, attach, $"{name} : point de prise dédié");

                // La partie qui travaille (lame, pointe) doit être devant la main, à plus de 6 cm.
                Vector3 front = attach.InverseTransformPoint(grab.transform.TransformPoint(new Vector3(0f, 0f, 0.07f)));
                Assert.Greater(front.z, 0.06f, $"{name} : le bout de l'outil dépasse devant la main");

                // Incliné vers le bas : dans le repère du point de prise, l'avant de l'outil descend.
                Vector3 toolForward = attach.InverseTransformDirection(grab.transform.forward);
                Assert.Less(toolForward.y, -0.15f, $"{name} : pointe un peu vers le bas");
                Assert.Greater(toolForward.z, 0.9f, $"{name} : outil dans l'axe de la main");
            }

            Transform tip = GameObject.Find("Scalpel/Pointe").transform;
            Vector3 tipInHand = Grab("Scalpel").attachTransform.InverseTransformPoint(tip.position);
            Assert.Greater(tipInHand.z, 0.1f, "Pointe du scalpel à plus de 10 cm du manche tenu");
        }
    }
}
