using NUnit.Framework;
using Projet.Core;
using Projet.EditorTools;
using Projet.Interactions;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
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

        // Mains itération 2 : chaque objet saisissable a sa pose de main
        [Test]
        public void Mains02_ChaqueObjetTenuASaPoseDeMain()
        {
            BuildScene();
            foreach (string name in new[] { "Scalpel", "Ciseaux", "Pince", "Gants", "Grenouille", "Epingle_1" })
                Assert.IsNotNull(Grab(name).GetComponent<PoseDeMain>(), $"{name} : pose de main");

            var organes = Object.FindObjectsByType<OrganeDetachable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.IsNotEmpty(organes);
            foreach (OrganeDetachable organe in organes)
                Assert.IsNotNull(organe.GetComponent<PoseDeMain>(), $"{organe.name} : pose de main");

            // Scalpel en crayon : l'index reste presque tendu (sur le dos de la lame), les autres doigts serrent le manche.
            PoseDeMain scalpel = GameObject.Find("Scalpel").GetComponent<PoseDeMain>();
            Assert.Less(scalpel.index, 0.4f);
            Assert.Greater(scalpel.grip, scalpel.index);
            // Grenouille : main posée dessus, pas un poing qui l'écrase.
            Assert.Less(GameObject.Find("Grenouille").GetComponent<PoseDeMain>().grip, 0.5f);
        }

        // Mains itération 6 : les objets tenus collent à la main
        [Test]
        public void Mains06_ObjetsTenus_ArriventVite_EtSuiventLePoignet()
        {
            BuildScene();
            foreach (string name in new[] { "Scalpel", "Ciseaux", "Pince", "Gants", "Epingle_1" })
            {
                XRGrabInteractable grab = Grab(name);
                Assert.LessOrEqual(grab.attachEaseInTime, 0.06f, $"{name} : rejoint la main sans glisser");
                Assert.IsNotNull(grab.GetComponent<TenueStable>(), $"{name} : suit les rotations rapides");
            }
        }

        // Mains itération 7 : lâcher en douceur
        [Test]
        public void Mains07_OutilLache_NePartPasEnVol_NiNeRoule()
        {
            BuildScene();
            foreach (string name in new[] { "Scalpel", "Ciseaux", "Pince", "Epingle_1" })
            {
                XRGrabInteractable grab = Grab(name);
                Assert.IsTrue(grab.throwOnDetach, $"{name} : on peut toujours le lancer dans le collecteur");
                Assert.LessOrEqual(grab.throwVelocityScale, 0.8f, $"{name} : pas projeté en le reposant");
                Assert.LessOrEqual(grab.throwAngularVelocityScale, 0.5f, $"{name} : ne tournoie pas");
                Assert.GreaterOrEqual(grab.GetComponent<Rigidbody>().angularDamping, 1f, $"{name} : ne roule pas hors de la table");
            }
        }

        // Mains itération 11 (télékinésie à deux boutons) : un objet saisi au rayon reste au bout du rayon
        [Test]
        public void Mains11_ObjetsVisesAuRayon_RestentAuBoutDuRayon_PasDeTelekinesiePourLaGrenouille()
        {
            BuildScene();
            foreach (string name in new[] { "Scalpel", "Ciseaux", "Pince", "Gants", "Epingle_1" })
            {
                XRGrabInteractable grab = Grab(name);
                Assert.IsNotNull(grab.GetComponent<Telekinesie>(), name);
                Assert.AreEqual(InteractableFarAttachMode.Far, grab.farAttachMode, $"{name} : tenu au bout du rayon, A / X le ramène");
            }
            Assert.AreEqual(InteractableFarAttachMode.Far, Grab("Grenouille").farAttachMode, "La grenouille ne vole pas");
            Assert.IsNull(Grab("Grenouille").GetComponent<Telekinesie>(), "La grenouille ne se ramène pas à la main");
        }

        // Mains itération 13 : organes attirables une fois détachés
        [Test]
        public void Mains13_Organes_AttirablesSeulementUneFoisDetaches()
        {
            BuildScene();
            var organes = Object.FindObjectsByType<OrganeDetachable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.IsNotEmpty(organes);
            foreach (OrganeDetachable organe in organes)
                Assert.IsNotNull(organe.GetComponent<Telekinesie>(), $"{organe.name} : télékinésie");
        }
    }
}
