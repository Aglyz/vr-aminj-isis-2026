using System.Collections;
using NUnit.Framework;
using Projet.Interactions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Tests
{
    public class OrganeDetachableTests
    {
        private TestScene scene;

        [TearDown] public void TearDown()
        {
            scene.Dispose();
            OrganeDetachable.ClearListeners();
        }

        private (OrganeDetachable organe, XRGrabInteractable grab, GameObject point) CreerOrgane()
        {
            GameObject go = scene.Create("Organe");
            go.AddComponent<SphereCollider>().radius = 0.02f;
            go.AddComponent<Rigidbody>();
            var grab = go.AddComponent<XRGrabInteractable>();
            var organe = go.AddComponent<OrganeDetachable>();

            var point = new GameObject("Point_Section");
            point.transform.SetParent(go.transform, false);
            point.transform.localPosition = new Vector3(0, 0, 0.03f);
            var sphere = point.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.01f;
            point.AddComponent<PointSection>().organe = organe;
            organe.pointSection = point;
            return (organe, grab, point);
        }

        /// <summary>Petit objet (pointe d'outil ou main) avec un trigger de 5 mm, posé loin de l'organe.</summary>
        private GameObject CreerOutil(string nom, System.Type marqueur)
        {
            GameObject outil = scene.Create(nom);
            outil.transform.position = new Vector3(5, 0, 0);
            var sphere = outil.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.005f;
            outil.AddComponent<Rigidbody>().isKinematic = true;
            if (marqueur != null) outil.AddComponent(marqueur);
            return outil;
        }

        [UnityTest]
        public IEnumerator Organe_Attache_NeSuitPasLaMain()
        {
            scene = new TestScene("identifier");
            var (organe, grab, point) = CreerOrgane();
            yield return null;

            Assert.IsFalse(organe.EstDetache);
            Assert.IsFalse(grab.trackPosition, "Attaché : la saisie identifie sans déplacer");
            Assert.IsTrue(organe.GetComponent<Rigidbody>().isKinematic);
            Assert.IsTrue(point.activeSelf);
        }

        [UnityTest]
        public IEnumerator Organe_CoupeAuScalpel_DevientSaisissable()
        {
            scene = new TestScene("identifier");
            var (organe, grab, point) = CreerOrgane();
            OrganeDetachable detache = null;
            OrganeDetachable.Detache += o => detache = o;
            GameObject scalpel = CreerOutil("Scalpel", typeof(ScalpelTip));
            yield return new WaitForFixedUpdate();

            scalpel.transform.position = point.transform.position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(organe.EstDetache, "Le scalpel coupe le point d'attache");
            Assert.AreSame(organe, detache);
            Assert.IsTrue(grab.trackPosition && grab.trackRotation, "Détaché : l'organe suit la main");
            Assert.IsFalse(point.activeSelf, "Le point d'attache disparaît");
        }

        [UnityTest]
        public IEnumerator Organe_LesCiseauxCoupentAussi_EtUnAutreObjetNon()
        {
            scene = new TestScene("identifier");
            var (organe, _, point) = CreerOrgane();
            GameObject main = CreerOutil("Main", null);
            yield return new WaitForFixedUpdate();

            main.transform.position = point.transform.position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(organe.EstDetache, "Toucher sans outil coupant ne détache pas");

            main.transform.position = new Vector3(5, 0, 0);
            GameObject ciseaux = CreerOutil("Ciseaux", typeof(LameCoupante));
            yield return new WaitForFixedUpdate();
            ciseaux.transform.position = point.transform.position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(organe.EstDetache, "Les ciseaux coupent");
        }

        [UnityTest]
        public IEnumerator Organes_SeDetachentUnParUn()
        {
            scene = new TestScene("identifier");
            var a = CreerOrgane();
            var b = CreerOrgane();
            b.organe.transform.position = new Vector3(1, 0, 0);
            yield return null;

            a.organe.Couper();
            Assert.IsTrue(a.organe.EstDetache);
            Assert.IsFalse(b.organe.EstDetache, "Couper un organe ne détache pas les autres");
            Assert.IsFalse(b.grab.trackPosition);
        }
    }
}
