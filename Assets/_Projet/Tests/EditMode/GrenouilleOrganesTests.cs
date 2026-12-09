using System.Linq;
using NUnit.Framework;
using Projet.EditorTools;
using Projet.Interactions;
using UnityEngine;

namespace Projet.Tests
{
    /// <summary>
    /// Boucle « modèle grenouille / organes / liaisons / découpe » : un test (ou plus) par itération (Org01, Org02...).
    /// </summary>
    public class GrenouilleOrganesTests
    {
        private static GameObject ConstruireScene()
        {
            DissectionSceneBuilder.Build(false); // appelle déjà GrenouilleModeles.Appliquer
            GameObject grenouille = GameObject.Find("Grenouille");
            Assert.IsNotNull(grenouille);
            return grenouille;
        }

        [Test]
        public void Org01_ChaqueOrganeEstRelieAuCorpsParUneLiaisonPartantDeSonPointDAttache()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            var organes = ouvert.GetComponentsInChildren<OrganeDetachable>(true);
            Assert.AreEqual(6, organes.Length);
            foreach (OrganeDetachable organe in organes)
            {
                Transform t = ouvert.Find($"Liaison_{organe.name}");
                Assert.IsNotNull(t, $"{organe.name} : liaison");
                var liaison = t.GetComponent<LiaisonOrgane>();
                Assert.IsNotNull(liaison, organe.name);
                Assert.AreSame(organe, liaison.organe, organe.name);
                Assert.IsNull(t.GetComponent<Collider>(), $"{organe.name} : liaison sans collider (ni saisie ni surlignée)");

                Mesh entiere = t.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(entiere, organe.name);
                Assert.IsNotNull(liaison.maillageCoupe, $"{organe.name} : moignon");
                Assert.Less(liaison.maillageCoupe.vertexCount, entiere.vertexCount, $"{organe.name} : le moignon est plus court");

                // La liaison part du point d'attache (là où on coupe)...
                Vector3 point = t.InverseTransformPoint(organe.pointSection.transform.position);
                float depart = entiere.vertices.Min(v => Vector3.Distance(v, point));
                Assert.Less(depart, 0.006f, $"{organe.name} : liaison à {depart * 100f:0.0} cm du point d'attache");
                // ... et sort de l'organe pour rejoindre le corps.
                Vector3 centre = t.InverseTransformPoint(organe.transform.position);
                float loin = entiere.vertices.Max(v => Vector3.Distance(v, centre));
                Assert.Greater(loin, 0.03f, $"{organe.name} : la liaison sort de l'organe");
                // Le moignon reste côté corps : il ne touche plus le point d'attache.
                float moignon = liaison.maillageCoupe.vertices.Min(v => Vector3.Distance(v, point));
                Assert.Greater(moignon, 0.006f, $"{organe.name} : le moignon s'arrête avant le point d'attache");
            }

            // Réappliquer ne crée pas de doublon.
            GrenouilleModeles.Appliquer(grenouille);
            Assert.AreEqual(6, ouvert.GetComponentsInChildren<LiaisonOrgane>(true).Length);
        }

        [Test]
        public void Org02_LeFoieALaVesiculeBiliaireVerteEntreSesLobes()
        {
            GameObject grenouille = ConstruireScene();
            Transform foie = grenouille.transform.Find("Modele_Ouvert/Foie");
            Mesh mesh = foie.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(2, mesh.subMeshCount, "Lobes + vésicule biliaire");
            Material[] mats = foie.GetComponent<Renderer>().sharedMaterials;
            Assert.AreEqual(2, mats.Length);
            Assert.AreNotSame(mats[0], mats[1]);
            Color vesicule = mats[1].color;
            Assert.Greater(vesicule.g, vesicule.r, "Vésicule verte");
            Assert.Greater(vesicule.g, vesicule.b, "Vésicule verte");

            // Petite (moins d'un dixième du foie) et nichée dans le foie, pas à côté.
            Bounds b = mesh.GetSubMesh(1).bounds;
            Assert.Less(b.size.magnitude, mesh.bounds.size.magnitude / 3f, "Vésicule plus petite que le foie");
            Assert.IsTrue(mesh.bounds.Contains(b.center), "Vésicule dans l'emprise du foie");
        }
    }
}
