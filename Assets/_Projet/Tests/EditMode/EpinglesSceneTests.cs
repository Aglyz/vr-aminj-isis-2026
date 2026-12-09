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

        // Itération 2
        [Test]
        public void Ep02_EpinglesCoucheesDansLeurBoite_QuiSuitLeModeGaucher()
        {
            Pin[] pins = BuildPins();
            GameObject box = GameObject.Find("Boite_Epingles");
            Assert.IsNotNull(box, "Boîte d'épingles manquante");
            Physics.SyncTransforms();
            Bounds inside = new Bounds(DissectionSceneBuilder.PinBoxCenter + Vector3.up * 0.01f, DissectionSceneBuilder.PinBoxInnerSize + Vector3.up * 0.02f);
            float floorTop = box.transform.Find("Fond").GetComponent<Collider>().bounds.max.y;
            foreach (Pin pin in pins)
            {
                Assert.IsTrue(inside.Contains(pin.transform.position), $"{pin.name} dans la boîte");
                Assert.Less(Mathf.Abs(Vector3.Dot(pin.transform.up, Vector3.up)), 0.1f, $"{pin.name} couchée (ne tombe pas)");
                Assert.Less(pin.transform.up.z, -0.9f, $"{pin.name} tête vers le joueur");
                Assert.GreaterOrEqual(pin.GetComponent<Collider>().bounds.min.y, floorTop - 1e-4f, $"{pin.name} posée sur le fond, pas dedans");
                foreach (Pin other in pins)
                    if (other != pin) Assert.GreaterOrEqual(Vector3.Distance(pin.transform.position, other.transform.position), DissectionSceneBuilder.PinGrabRadius * 2f, "Épingles qui se chevauchent");
            }
            var mode = Object.FindAnyObjectByType<ModeGaucher>();
            Assert.Contains(box.transform, mode.objets, "La boîte passe de l'autre côté avec les épingles en mode gaucher");
        }
    }
}
