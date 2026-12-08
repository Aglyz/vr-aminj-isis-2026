using System.Collections;
using NUnit.Framework;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Tests
{
    /// <summary>
    /// Organes détachables : découpe du point d'attache (scalpel / ciseaux, seulement à partir de l'étape
    /// « identifier »), puis vraie saisie XRI, lâcher, retour si l'organe est perdu.
    /// </summary>
    public class OrganeDetachableTests
    {
        private TestScene scene;
        private GameObject grenouille;
        private MainTest main;
        private readonly System.Collections.Generic.List<GameObject> organes = new System.Collections.Generic.List<GameObject>();

        /// <summary>Main de test : serre le bouton de saisie quand on le lui dit.</summary>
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
            public Rigidbody body;
        }

        [TearDown] public void TearDown()
        {
            // Un organe lâché quitte la grenouille : on le détruit à part.
            foreach (GameObject go in organes)
                if (go != null) Object.DestroyImmediate(go);
            organes.Clear();
            scene.Dispose();
            OrganeDetachable.ClearListeners();
        }

        private void Preparer(params string[] etapes)
        {
            scene = new TestScene(etapes);
            grenouille = scene.Create("Modele_Ouvert");
            grenouille.transform.position = new Vector3(0, 1f, 0);
        }

        /// <summary>Organe comme dans la scène générée : point d'attache à côté de l'organe (même parent).</summary>
        private Organe CreerOrgane(string nom = "Organe", Vector3 position = default)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = nom;
            organes.Add(go);
            go.SetActive(false);
            go.transform.SetParent(grenouille.transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * 0.03f;
            var body = go.AddComponent<Rigidbody>();
            var grab = go.AddComponent<XRGrabInteractable>();
            var detachable = go.AddComponent<OrganeDetachable>();
            detachable.delaiRetour = 0.2f;

            var point = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            point.name = $"Point_Section_{nom}";
            point.transform.SetParent(grenouille.transform, false);
            point.transform.localPosition = position + new Vector3(0, 0, 0.03f);
            point.transform.localScale = Vector3.one * 0.01f;
            point.GetComponent<Collider>().isTrigger = true;
            point.AddComponent<PointSection>().organe = detachable;
            detachable.pointSection = point;
            go.SetActive(true);
            return new Organe { detachable = detachable, grab = grab, point = point, body = body };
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

        private IEnumerator Toucher(GameObject outil, GameObject cible)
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

        private void Lacher(XRGrabInteractable objet)
        {
            main.Serre = false;
            if (main.IsSelecting((IXRSelectInteractable)objet))
                main.interactionManager.SelectExit((IXRSelectInteractor)main, (IXRSelectInteractable)objet);
        }

        private static IEnumerator Physique(int pas)
        {
            for (int i = 0; i < pas; i++) yield return new WaitForFixedUpdate();
            yield return null;
        }

        // --- Découpe -------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Organe_Attache_NeSuitPasLaMain()
        {
            Preparer("identifier");
            Organe o = CreerOrgane();
            yield return null;

            Assert.IsFalse(o.detachable.EstDetache);
            Assert.IsFalse(o.grab.trackPosition, "Attaché : la saisie identifie sans déplacer");
            Assert.IsTrue(o.body.isKinematic);
            Assert.IsTrue(o.point.activeSelf);
        }

        [UnityTest]
        public IEnumerator Organe_CoupeAuScalpel_DevientSaisissable()
        {
            Preparer("identifier");
            Organe o = CreerOrgane();
            OrganeDetachable detache = null;
            OrganeDetachable.Detache += d => detache = d;
            GameObject scalpel = CreerOutil("Scalpel", typeof(ScalpelTip));
            yield return Toucher(scalpel, o.point);

            Assert.IsTrue(o.detachable.EstDetache, "Le scalpel coupe le point d'attache");
            Assert.AreSame(o.detachable, detache);
            Assert.IsTrue(o.grab.trackPosition && o.grab.trackRotation, "Détaché : l'organe suit la main");
            Assert.IsFalse(o.point.activeSelf, "Le point d'attache disparaît");
        }

        [UnityTest]
        public IEnumerator Organe_LesCiseauxCoupentAussi_EtUnAutreObjetNon()
        {
            Preparer("identifier");
            Organe o = CreerOrgane();
            GameObject autre = CreerOutil("Main", null);
            yield return Toucher(autre, o.point);
            Assert.IsFalse(o.detachable.EstDetache, "Toucher sans outil coupant ne détache pas");

            autre.transform.position = new Vector3(5, 0, 0);
            GameObject ciseaux = CreerOutil("Ciseaux", typeof(LameCoupante));
            yield return Toucher(ciseaux, o.point);
            Assert.IsTrue(o.detachable.EstDetache, "Les ciseaux coupent");
        }

        [UnityTest]
        public IEnumerator Organe_PasDeDecoupeAvantLEtapeIdentifier_NiAuChangementDeModele()
        {
            Preparer("incision-peau", "rabats", "identifier");
            yield return null; // le scénario démarre

            // Fin de l'incision : la pointe du scalpel est déjà sur le point d'attache quand le modèle ouvert apparaît.
            GameObject scalpel = CreerOutil("Scalpel", typeof(ScalpelTip));
            grenouille.SetActive(false);
            Organe o = CreerOrgane();
            scalpel.transform.position = o.point.transform.position;
            grenouille.SetActive(true);
            yield return Physique(2);
            Assert.IsFalse(o.detachable.EstDetache, "Pas de découpe au changement de modèle (étape incision)");

            scene.Scenario.TryCompleteStep("incision-peau");
            yield return Toucher(scalpel, o.point);
            Assert.IsFalse(o.detachable.EstDetache, "Pas de découpe pendant l'ouverture des rabats");

            scene.Scenario.TryCompleteStep("rabats");
            Assert.AreEqual("identifier", scene.Scenario.CurrentStep.id);
            yield return Toucher(scalpel, o.point);
            Assert.IsTrue(o.detachable.EstDetache, "Découpe possible à l'étape identifier");
        }

        [UnityTest]
        public IEnumerator Organes_SeDetachentUnParUn()
        {
            Preparer("identifier");
            Organe a = CreerOrgane("A");
            Organe b = CreerOrgane("B", new Vector3(0.3f, 0, 0));
            yield return null;

            a.detachable.Couper();
            Assert.IsTrue(a.detachable.EstDetache);
            Assert.IsFalse(b.detachable.EstDetache, "Couper un organe ne détache pas les autres");
            Assert.IsFalse(b.grab.trackPosition);
        }

        // --- Vraie saisie XRI ---------------------------------------------------------------

        [UnityTest]
        public IEnumerator Organe_Attache_LaSaisieLIdentifieSansLeDeplacer_EtIlReprendSaPlace()
        {
            Preparer("identifier");
            Organe o = CreerOrgane();
            var info = o.grab.gameObject.AddComponent<OrganInfo>();
            info.organName = "Cœur";
            OrganInfo identifie = null;
            OrganInfo.Identified += i => identifie = i;
            main = CreerMain();
            yield return null;
            Vector3 depart = o.grab.transform.position;
            Vector3 departLocal = o.grab.transform.localPosition;

            Saisir(o.grab);
            Assert.AreSame(info, identifie, "Saisir un organe l'identifie");
            main.transform.position += new Vector3(0.1f, 0.1f, 0f);
            yield return Physique(3);
            Assert.Less(Vector3.Distance(depart, o.grab.transform.position), 0.001f, "Attaché : il ne suit pas la main");

            grenouille.transform.position += new Vector3(0.2f, 0f, 0f); // l'autre main déplace la grenouille
            Lacher(o.grab);
            yield return Physique(2);
            Assert.AreEqual(grenouille.transform, o.grab.transform.parent, "Reste dans la grenouille");
            Assert.Less(Vector3.Distance(departLocal, o.grab.transform.localPosition), 0.001f, "Reprend sa place exacte");
            Assert.IsTrue(o.body.isKinematic);
        }

        [UnityTest]
        public IEnumerator Organe_Detache_SuitLaMain_RetombeAuLacher_RevientSIlEstPerdu_EtSeRessaisit()
        {
            Preparer("identifier");
            Organe o = CreerOrgane();
            main = CreerMain();
            yield return null;
            Vector3 departLocal = o.grab.transform.localPosition;
            o.detachable.Couper();

            Saisir(o.grab);
            main.transform.position += new Vector3(0.15f, 0.1f, 0f);
            yield return Physique(4);
            Assert.Less(Vector3.Distance(main.transform.position, o.grab.transform.position), 0.01f, "Détaché : il suit la main");

            Lacher(o.grab);
            yield return Physique(2);
            Assert.IsFalse(o.body.isKinematic, "Lâché : soumis à la physique");
            Assert.IsTrue(o.body.useGravity, "Lâché : il retombe");
            Assert.IsNull(o.grab.transform.parent, "Lâché : il ne suit plus la grenouille");

            // Rien en dessous dans ce test : il tombe sous 0,5 m, il est perdu et revient à sa place.
            float limite = Time.time + 3f;
            while (o.detachable.Retours == 0 && Time.time < limite) yield return null;
            Assert.AreEqual(1, o.detachable.Retours, "Un organe perdu revient");
            Assert.AreEqual(grenouille.transform, o.grab.transform.parent);
            Assert.Less(Vector3.Distance(departLocal, o.grab.transform.localPosition), 0.001f);
            Assert.IsTrue(o.body.isKinematic, "Remis en place : immobile");
            Assert.IsTrue(o.detachable.EstDetache && o.grab.trackPosition, "Il reste détaché et saisissable");

            // Deuxième saisie : il suit encore la main et retombe encore au lâcher.
            Saisir(o.grab);
            main.transform.position += new Vector3(0f, 0.1f, 0.1f);
            yield return Physique(4);
            Assert.Less(Vector3.Distance(main.transform.position, o.grab.transform.position), 0.01f);
            Lacher(o.grab);
            yield return Physique(2);
            Assert.IsFalse(o.body.isKinematic);
            Assert.IsTrue(o.body.useGravity);
        }

        [UnityTest]
        public IEnumerator Organe_Detache_SePoseSurUnFond()
        {
            Preparer("identifier");
            Organe o = CreerOrgane();
            GameObject fond = GameObject.CreatePrimitive(PrimitiveType.Cube); // comme le fond de la cavité
            organes.Add(fond);
            fond.transform.SetParent(grenouille.transform, false);
            fond.transform.localPosition = new Vector3(0, -0.1f, 0);
            fond.transform.localScale = new Vector3(0.5f, 0.02f, 0.5f);
            main = CreerMain();
            yield return null;
            o.detachable.Couper();

            Saisir(o.grab);
            yield return Physique(2);
            Lacher(o.grab);
            yield return new WaitForSeconds(1f);

            Assert.Greater(o.grab.transform.position.y, fond.transform.position.y, "Posé sur le fond, pas à travers");
            Assert.Less(o.body.linearVelocity.magnitude, 0.05f, "Immobile après la chute");
            Assert.AreEqual(0, o.detachable.Retours, "Pas considéré comme perdu");
        }

        [UnityTest]
        public IEnumerator Organe_Survol_NeSurlignePasLePointDAttache()
        {
            Preparer("identifier");
            Organe o = CreerOrgane();
            var info = o.grab.gameObject.AddComponent<OrganInfo>();
            yield return null;

            info.SetHover(true);
            Assert.IsTrue(info.IsHighlighted);
            Assert.IsTrue(o.grab.GetComponent<Renderer>().HasPropertyBlock(), "L'organe est surligné");
            Assert.IsFalse(o.point.GetComponent<Renderer>().HasPropertyBlock(), "La marque rouge reste rouge");
        }
    }
}
