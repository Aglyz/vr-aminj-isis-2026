using System.Collections;
using NUnit.Framework;
using Projet.Interactions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Tests
{
    /// <summary>
    /// Un organe peut en cacher un autre (OrganeRecouvert), et rien ne se coupe en avance :
    /// ni avant l'étape de découpe, ni sous la peau, ni sous un autre organe.
    /// Un organe coupé pendant qu'on le tient suit aussitôt la main.
    /// </summary>
    public class OrganesProfondsPlayTests
    {
        private TestScene scene;
        private GameObject grenouille;
        private MainTest main;
        private readonly System.Collections.Generic.List<GameObject> crees = new System.Collections.Generic.List<GameObject>();

        private class MainTest : XRDirectInteractor
        {
            public bool Serre;
            public override bool isSelectActive => Serre;
        }

        private struct Organe
        {
            public OrganeDetachable detachable;
            public XRGrabInteractable grab;
            public GameObject point;
        }

        [TearDown] public void TearDown()
        {
            foreach (GameObject go in crees) if (go != null) Object.DestroyImmediate(go);
            crees.Clear();
            scene.Dispose();
            OrganeDetachable.ClearListeners();
        }

        private void Preparer(params string[] etapes)
        {
            scene = new TestScene(etapes);
            grenouille = scene.Create("Modele_Ouvert");
            grenouille.transform.position = new Vector3(0, 1f, 0);
        }

        private Organe CreerOrgane(string nom, Vector3 position, OrganeDetachable recouvertPar = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = nom;
            crees.Add(go);
            go.SetActive(false);
            go.transform.SetParent(grenouille.transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * 0.03f;
            go.AddComponent<Rigidbody>();
            var grab = go.AddComponent<XRGrabInteractable>();
            var detachable = go.AddComponent<OrganeDetachable>();

            var point = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            point.name = $"Point_Section_{nom}";
            point.transform.SetParent(grenouille.transform, false);
            point.transform.localPosition = position + new Vector3(0, 0, 0.03f);
            point.transform.localScale = Vector3.one * 0.01f;
            point.GetComponent<Collider>().isTrigger = true;
            point.AddComponent<PointSection>().organe = detachable;
            detachable.pointSection = point;
            if (recouvertPar != null) go.AddComponent<OrganeRecouvert>().recouvertPar = new[] { recouvertPar };
            go.SetActive(true);
            return new Organe { detachable = detachable, grab = grab, point = point };
        }

        private GameObject CreerScalpel()
        {
            GameObject outil = scene.Create("Scalpel");
            outil.transform.position = new Vector3(5, 0, 0);
            var sphere = outil.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.005f;
            outil.AddComponent<Rigidbody>().isKinematic = true;
            outil.AddComponent<ScalpelTip>();
            return outil;
        }

        private static IEnumerator Toucher(GameObject outil, GameObject cible)
        {
            outil.transform.position = new Vector3(5, 0, 0);
            yield return new WaitForFixedUpdate();
            outil.transform.position = cible.transform.position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        private MainTest CreerMain()
        {
            GameObject go = scene.Create("Main_Test");
            go.SetActive(false);
            go.transform.position = new Vector3(0f, -50f, 0f);
            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.005f;
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<MainTest>();
            go.SetActive(true);
            return go.GetComponent<MainTest>();
        }

        private void Saisir(XRGrabInteractable objet)
        {
            main.transform.position = objet.transform.position;
            main.Serre = true;
            main.interactionManager.SelectEnter((IXRSelectInteractor)main, (IXRSelectInteractable)objet);
        }

        private static IEnumerator Physique(int pas)
        {
            for (int i = 0; i < pas; i++) yield return new WaitForFixedUpdate();
            yield return null;
        }

        [UnityTest]
        public IEnumerator OrganeCache_NiVisableNiCoupable_TantQueLOrganeDuDessusEstEnPlace()
        {
            Preparer("identifier");
            Organe dessus = CreerOrgane("Intestin", Vector3.zero);
            Organe profond = CreerOrgane("Rein", new Vector3(0f, -0.02f, 0f), dessus.detachable);
            var recouvert = profond.grab.GetComponent<OrganeRecouvert>();
            GameObject scalpel = CreerScalpel();
            main = CreerMain();
            yield return null;

            Assert.IsFalse(recouvert.EstDecouvert);
            Assert.IsFalse(profond.grab.GetComponent<Collider>().enabled, "Caché : ni fiche au survol ni saisie");
            Assert.IsFalse(profond.point.GetComponent<Collider>().enabled, "Caché : sa bague ne coupe pas");
            Assert.IsFalse(profond.point.GetComponent<Renderer>().enabled, "Caché : sa bague n'est pas montrée");
            Assert.IsFalse(profond.detachable.PeutEtreCoupe);
            profond.detachable.Couper();
            Assert.IsFalse(profond.detachable.EstDetache, "Rien ne se coupe sous un autre organe");

            // L'organe du dessus est coupé mais encore en place : l'organe profond reste caché.
            dessus.detachable.Couper();
            yield return null;
            Assert.IsFalse(recouvert.EstDecouvert, "Coupé mais pas encore écarté");

            // On le sort : l'organe profond est découvert.
            Saisir(dessus.grab);
            main.transform.position += new Vector3(0.15f, 0.1f, 0f);
            yield return Physique(4);
            Assert.IsTrue(recouvert.EstDecouvert, "Organe du dessus écarté : découvert");
            Assert.IsTrue(profond.grab.GetComponent<Collider>().enabled, "Découvert : on peut le viser");
            Assert.IsTrue(profond.point.GetComponent<Collider>().enabled);
            Assert.IsTrue(profond.point.GetComponent<Renderer>().enabled);

            yield return Toucher(scalpel, profond.point);
            Assert.IsTrue(profond.detachable.EstDetache, "Découvert : il se coupe comme les autres");
        }

        [UnityTest]
        public IEnumerator OrganeDecouvert_LeResteMemeSiLOrganeDuDessusRevient()
        {
            Preparer("identifier");
            Organe dessus = CreerOrgane("Intestin", Vector3.zero);
            Organe profond = CreerOrgane("Rate", new Vector3(0f, -0.02f, 0f), dessus.detachable);
            var recouvert = profond.grab.GetComponent<OrganeRecouvert>();
            yield return null;

            dessus.detachable.Couper();
            dessus.grab.transform.position += new Vector3(0.2f, 0f, 0f);
            yield return null;
            Assert.IsTrue(recouvert.EstDecouvert);

            dessus.detachable.RemettreEnPlace(); // perdu, il revient à sa place
            yield return null;
            Assert.IsTrue(recouvert.EstDecouvert, "Une fois découvert, l'organe le reste (l'étape n'est jamais bloquée)");
            Assert.IsTrue(profond.grab.GetComponent<Collider>().enabled);
        }

        [UnityTest]
        public IEnumerator RienNeSeCoupeAvantLEtape_MemeEnAppelantCouper()
        {
            Preparer("gants", "epingler", "incision-peau", "rabats", "epingler-peau", "identifier");
            Organe o = CreerOrgane("Coeur", Vector3.zero);
            var maillage = o.grab.GetComponent<MeshFilter>().sharedMesh;
            o.detachable.maillageDetache = new Mesh { name = "Coeur_Detache" };
            GameObject scalpel = CreerScalpel();
            yield return null;

            for (int i = 0; i < 5; i++)
            {
                yield return Toucher(scalpel, o.point);
                o.detachable.Couper();
                Assert.IsFalse(o.detachable.EstDetache, $"Étape {scene.Scenario.CurrentStep.id} : pas de coupe en avance");
                Assert.AreSame(maillage, o.grab.GetComponent<MeshFilter>().sharedMesh, "Pas de moignon montré");
                Assert.IsTrue(o.point.activeSelf, "La bague reste en place");
                scene.Scenario.CompleteCurrentStep();
            }
            Assert.AreEqual("identifier", scene.Scenario.CurrentStep.id);
            yield return Toucher(scalpel, o.point);
            Assert.IsTrue(o.detachable.EstDetache, "À l'étape prévue, la coupe marche");
        }

        [UnityTest]
        public IEnumerator OrganeSousLaPeau_NeSeCoupePas()
        {
            Preparer("identifier");
            Organe o = CreerOrgane("Foie", Vector3.zero);
            yield return null;
            o.grab.GetComponent<Renderer>().enabled = false; // caché par OrganesSousLaPeau
            o.detachable.Couper();
            Assert.IsFalse(o.detachable.EstDetache, "Invisible sous la peau : pas de coupe");
            o.grab.GetComponent<Renderer>().enabled = true;
            o.detachable.Couper();
            Assert.IsTrue(o.detachable.EstDetache);
        }

        [UnityTest]
        public IEnumerator OrganeCoupePendantQuOnLeTient_SuitAussitotLaMain()
        {
            Preparer("identifier");
            Organe o = CreerOrgane("Estomac", Vector3.zero);
            main = CreerMain();
            yield return null;

            Saisir(o.grab); // tenu pour l'identifier, encore attaché : il ne bouge pas
            yield return Physique(2);
            o.detachable.Couper(); // l'autre main coupe la bague
            Assert.IsTrue(o.detachable.EstDetache);
            Assert.IsTrue(main.IsSelecting((IXRSelectInteractable)o.grab), "Toujours dans la main");

            main.transform.position += new Vector3(0.15f, 0.1f, 0f);
            yield return Physique(5);
            Assert.Less(Vector3.Distance(main.transform.position, o.grab.transform.position), 0.01f,
                "Coupé pendant qu'on le tient : il suit la main, sans avoir à le relâcher");
        }
    }
}
