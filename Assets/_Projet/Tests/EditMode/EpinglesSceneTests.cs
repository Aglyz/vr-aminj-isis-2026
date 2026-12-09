using NUnit.Framework;
using Projet.EditorTools;
using Projet.Interactions;
using UnityEngine;

namespace Projet.Tests
{
    /// <summary>Vérifications de la scène générée pour les itérations sur les épingles (docs/ITERATIONS_EPINGLES.md).</summary>
    public class EpinglesSceneTests
    {
        private static Pin[] BuildPins()
        {
            DissectionSceneBuilder.Build(false);
            return Object.FindObjectsByType<Pin>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        }

        // Itération 1
        [Test]
        public void Ep01_EpingleATete_TigeFineTeteRondeEtPriseLarge()
        {
            Pin[] pins = BuildPins();
            Assert.AreEqual(6, pins.Length);
            foreach (Pin pin in pins)
            {
                Transform shaft = pin.transform.Find("Tige");
                Transform head = pin.transform.Find("Tete");
                Assert.IsNotNull(shaft, $"{pin.name} sans tige");
                Assert.IsNotNull(head, $"{pin.name} sans tête");
                Assert.IsNotNull(pin.transform.Find("Pointe"), $"{pin.name} sans pointe");
                Assert.LessOrEqual(shaft.localScale.x, 0.0025f, "Tige fine (pas un gros cylindre)");
                Assert.Greater(head.localScale.x, shaft.localScale.x * 2.5f, "Tête nettement plus large que la tige");
                Assert.Greater(head.localPosition.y, 0f, "Tête en haut de l'axe (+y), pointe en bas");
                Assert.AreEqual(1, pin.GetComponentsInChildren<Collider>().Length, "Une seule zone de prise (pas de collider sur la tige ou la tête)");
                var capsule = pin.GetComponent<CapsuleCollider>();
                Assert.IsNotNull(capsule, "Zone de prise en capsule");
                Assert.GreaterOrEqual(capsule.radius, 0.005f, "Assez large pour être attrapée à la manette");
                Assert.GreaterOrEqual(capsule.height, DissectionSceneBuilder.PinLength, "Couvre toute l'épingle");
                Assert.AreEqual(1f, shaft.GetComponent<Renderer>().sharedMaterial.GetFloat("_Metallic"), 1e-3f, "Tige en acier (métallique)");
            }
        }
    }
}
