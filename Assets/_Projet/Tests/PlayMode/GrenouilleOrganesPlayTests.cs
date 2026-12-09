using System.Collections;
using NUnit.Framework;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Tests
{
    /// <summary>Boucle « modèle grenouille / organes / liaisons / découpe » : tests en jeu (Org01, Org02...).</summary>
    public class GrenouilleOrganesPlayTests
    {
        private TestScene scene;

        [TearDown] public void TearDown()
        {
            scene.Dispose();
            OrganeDetachable.ClearListeners();
        }

        private OrganeDetachable CreerOrgane(Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.SetActive(false);
            go.name = "Organe";
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 0.03f;
            go.AddComponent<Rigidbody>();
            go.AddComponent<XRGrabInteractable>();
            go.AddComponent<OrganInfo>();
            var detachable = go.AddComponent<OrganeDetachable>();
            go.SetActive(true);
            return detachable;
        }

        private static LiaisonOrgane CreerLiaison(Transform parent, OrganeDetachable organe, out Mesh entiere, out Mesh coupee)
        {
            var go = new GameObject("Liaison_Organe");
            go.transform.SetParent(parent, false);
            entiere = new Mesh { name = "entiere" };
            coupee = new Mesh { name = "coupee" };
            go.AddComponent<MeshFilter>().sharedMesh = entiere;
            go.AddComponent<MeshRenderer>();
            var liaison = go.AddComponent<LiaisonOrgane>();
            liaison.organe = organe;
            liaison.maillageCoupe = coupee;
            return liaison;
        }

        [UnityTest]
        public IEnumerator Org01_CouperLOrgane_TrancheSaLiaison_EtLaLiaisonEstCacheeSousLaPeau()
        {
            scene = new TestScene("rabats", "identifier");
            GameObject frog = scene.Create("Grenouille");
            var open = new GameObject("Modele_Ouvert");
            open.transform.SetParent(frog.transform, false);
            OrganeDetachable organe = CreerOrgane(open.transform);
            LiaisonOrgane liaison = CreerLiaison(open.transform, organe, out Mesh entiere, out Mesh coupee);
            var hider = frog.AddComponent<OrganesSousLaPeau>();
            hider.openModel = open.transform;
            hider.flaps = new FlapOpener[0];
            yield return null;

            Assert.IsFalse(liaison.GetComponent<Renderer>().enabled, "Liaison cachée sous la peau, comme les organes");
            hider.Reveal();
            Assert.IsTrue(liaison.GetComponent<Renderer>().enabled, "Liaison visible avec les organes");
            Assert.AreSame(entiere, liaison.GetComponent<MeshFilter>().sharedMesh);
            Assert.IsFalse(liaison.EstCoupee);

            organe.Couper();
            yield return null;
            Assert.IsFalse(organe.EstDetache, "Pendant les rabats : aucune coupe en avance");
            Assert.IsFalse(liaison.EstCoupee, "Pendant les rabats : liaison intacte");

            scene.Scenario.TryCompleteStep("rabats");
            organe.Couper();
            yield return null;
            Assert.IsTrue(liaison.EstCoupee, "Organe détaché : liaison tranchée");
            Assert.AreSame(coupee, liaison.GetComponent<MeshFilter>().sharedMesh, "Il ne reste que le moignon");
            Assert.AreEqual(1, liaison.GetComponent<Renderer>().sharedMaterials.Length, "Sans materiauxCoupe : matériaux inchangés");

            organe.RemettreEnPlace();
            yield return null;
            Assert.AreSame(coupee, liaison.GetComponent<MeshFilter>().sharedMesh, "Un organe remis en place reste détaché");
            Object.Destroy(entiere);
            Object.Destroy(coupee);
        }

        [UnityTest]
        public IEnumerator Org05_CouperLOrgane_JoueUnSonDeDecoupe()
        {
            scene = new TestScene("identifier");
            GameObject frog = scene.Create("Grenouille");
            OrganeDetachable organe = CreerOrgane(frog.transform);
            yield return null;
            Assert.IsNull(organe.DernierSonCoupe);

            organe.Couper();
            Assert.IsNotNull(organe.DernierSonCoupe, "Son de section joué");
            StringAssert.StartsWith("Decoupe_", organe.DernierSonCoupe.name, "Même famille de sons que l'incision");
            Assert.GreaterOrEqual(organe.DernieresVibrations, 0, "Pas de manette en test : aucune vibration, sans erreur");

            var clip = AudioClip.Create("Snip", 10, 1, 44100, false);
            OrganeDetachable autre = CreerOrgane(frog.transform);
            autre.sonCoupe = clip;
            autre.Couper();
            Assert.AreSame(clip, autre.DernierSonCoupe, "Son personnalisable");
            yield return null;
            Object.Destroy(clip);
        }

        [UnityTest]
        public IEnumerator Org10_LOrganeCoupeFaitUnPetitSursautPuisRetrouveSaTaille()
        {
            scene = new TestScene("identifier");
            GameObject frog = scene.Create("Grenouille");
            OrganeDetachable organe = CreerOrgane(frog.transform);
            Vector3 taille = organe.transform.localScale;
            yield return null;

            organe.Couper();
            Assert.IsTrue(organe.EnSursaut);
            float max = 0f;
            for (float t = 0f; t < organe.dureeSursaut + 0.3f; t += Time.deltaTime)
            {
                max = Mathf.Max(max, organe.transform.localScale.x);
                yield return null;
            }
            Assert.Greater(max, taille.x * 1.03f, "L'organe grossit un instant");
            Assert.IsFalse(organe.EnSursaut);
            Assert.AreEqual(taille, organe.transform.localScale, "Puis retrouve exactement sa taille");
        }

        [UnityTest]
        public IEnumerator Org13_LeMoignonPrendSesMateriauxAvecLaTranche()
        {
            scene = new TestScene("identifier");
            GameObject frog = scene.Create("Grenouille");
            OrganeDetachable organe = CreerOrgane(frog.transform);
            LiaisonOrgane liaison = CreerLiaison(frog.transform, organe, out Mesh entiere, out Mesh coupee);
            var paroi = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            var tranche = new Material(paroi);
            liaison.materiauxCoupe = new[] { paroi, tranche };
            yield return null;

            organe.Couper();
            Material[] mats = liaison.GetComponent<Renderer>().sharedMaterials;
            Assert.AreEqual(2, mats.Length);
            Assert.AreSame(tranche, mats[1], "Tranche du moignon");
            Object.Destroy(entiere); Object.Destroy(coupee); Object.Destroy(paroi); Object.Destroy(tranche);
        }

        [UnityTest]
        public IEnumerator Org14_CouperMontreLOrganeAvecSonBoutDeLiaison()
        {
            scene = new TestScene("identifier");
            GameObject frog = scene.Create("Grenouille");
            OrganeDetachable organe = CreerOrgane(frog.transform);
            var detache = new Mesh { name = "Organe_Detache" };
            Material propre = organe.GetComponent<Renderer>().sharedMaterial;
            var bout = new Material(propre);
            organe.maillageDetache = detache;
            organe.materiauxDetache = new[] { propre, bout };
            Mesh collider = organe.GetComponent<MeshFilter>().sharedMesh;
            yield return null;

            organe.Couper();
            Assert.AreSame(detache, organe.GetComponent<MeshFilter>().sharedMesh, "Organe + bout de liaison");
            Assert.AreSame(bout, organe.GetComponent<Renderer>().sharedMaterials[1]);
            Assert.IsNotNull(organe.GetComponent<Collider>(), "Toujours saisissable");
            yield return null;
            Object.Destroy(detache); Object.Destroy(bout);
            Assert.IsNotNull(collider);
        }

        [UnityTest]
        public IEnumerator Org15_LaBagueBatSeulementQuandOnPeutCouper()
        {
            scene = new TestScene("incision", "identifier");
            GameObject frog = scene.Create("Grenouille");
            OrganeDetachable organe = CreerOrgane(frog.transform);
            var bague = new GameObject("Point_Section_Organe");
            bague.transform.SetParent(frog.transform, false);
            var pulsation = bague.AddComponent<PulsationRepere>();
            pulsation.organe = organe;
            organe.pointSection = bague;
            yield return null;
            yield return null;

            Assert.IsFalse(pulsation.Bat, "Pendant l'incision : la bague ne bat pas");
            Assert.AreEqual(Vector3.one, bague.transform.localScale);

            scene.Scenario.TryCompleteStep("incision");
            float max = 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime) { max = Mathf.Max(max, bague.transform.localScale.x); yield return null; }
            Assert.IsTrue(pulsation.Bat, "Étape de découpe : elle bat");
            Assert.Greater(max, 1.05f, "Elle grossit");

            organe.Couper();
            yield return null;
            Assert.IsFalse(pulsation.Bat, "Organe détaché : plus de battement");
        }
    }
}
