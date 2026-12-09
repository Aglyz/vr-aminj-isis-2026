using System.Linq;
using NUnit.Framework;
using Projet.EditorTools;
using Projet.Interactions;
using UnityEditor;
using UnityEngine;

namespace Projet.Tests
{
    /// <summary>
    /// Boucle « modèle grenouille / organes / liaisons / découpe » : un test (ou plus) par itération (Org01, Org02...).
    /// </summary>
    public class GrenouilleOrganesTests
    {
        /// <summary>Les 6 organes principaux (avec liaison, bague et modèle détaché), sans les organes profonds.</summary>
        private static OrganeDetachable[] Principaux(Transform racine) =>
            racine.GetComponentsInChildren<OrganeDetachable>(true).Where(o => !OrganesProfonds.EstProfond(o)).ToArray();

        /// <summary>Modèle FBX d'origine (avant que les organes profonds en soient sortis).</summary>
        private static Mesh Fbx(string nom) => AssetDatabase.LoadAssetAtPath<Mesh>($"{GrenouilleModeles.DossierModeles}/{nom}.fbx");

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
            var organes = Principaux(ouvert);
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
            Mesh mesh = Fbx("Foie");  // modèle d'origine : l'organe en est sorti (OrganesProfonds)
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

        [Test]
        public void Org03_LeFondDeLaCaviteMontreLesCorpsGrasEtLesReins()
        {
            GameObject grenouille = ConstruireScene();
            Transform cavite = grenouille.transform.Find("Modele_Ouvert/Cavite");
            Mesh mesh = Fbx("Cavite");  // modèle d'origine : l'organe en est sorti (OrganesProfonds)
            Assert.GreaterOrEqual(mesh.subMeshCount, 5, "Peau, intérieur, yeux, corps gras, reins (+ rate, itération 11)");
            Material[] mats = cavite.GetComponent<Renderer>().sharedMaterials;
            Assert.AreEqual(mesh.subMeshCount, mats.Length);
            Assert.AreEqual("Corps_Gras", mats[3].name);
            Assert.AreEqual("Rein", mats[4].name);

            // Au fond, à l'arrière (sous l'intestin) et sous la peau des rabats (pas de pièce qui dépasse).
            Transform intestin = grenouille.transform.Find("Modele_Ouvert/Intestin");
            for (int i = 3; i <= 4; i++)
            {
                Bounds b = mesh.GetSubMesh(i).bounds;
                Assert.Less(b.center.z, 0f, $"Sous-maillage {i} : à l'arrière de la cavité");
                Assert.Less(b.max.y, intestin.localPosition.y, $"Sous-maillage {i} : sous l'intestin");
                Assert.Less(b.max.y, 0.012f, $"Sous-maillage {i} : au fond, sous la peau");
            }
            Assert.Less(mesh.GetSubMesh(4).bounds.size.x, mesh.GetSubMesh(3).bounds.size.x, "Reins près de la colonne, corps gras sur les côtés");
        }

        [Test]
        public void Org04_LePointDAttacheEstUneBagueRougeAutourDeLaLiaison_MemeZoneDeCoupe()
        {
            GameObject grenouille = ConstruireScene();
            foreach (OrganeDetachable organe in Principaux(grenouille.transform))
            {
                GameObject point = organe.pointSection;
                Mesh bague = point.GetComponent<MeshFilter>().sharedMesh;
                StringAssert.StartsWith("Repere_Coupe_", bague.name, $"{organe.name} : bague à la place de la boule");
                Assert.AreEqual(Vector3.one, point.transform.localScale, organe.name);
                var zone = (SphereCollider)point.GetComponent<Collider>();
                Assert.IsTrue(zone.isTrigger);
                Assert.AreEqual(GrenouilleModeles.RayonZoneCoupe, zone.radius, 1e-5f, $"{organe.name} : zone de coupe inchangée");
                // Bague centrée sur le point d'attache, plus fine qu'un doigt, et creuse (la liaison passe au milieu).
                Assert.Less(bague.bounds.center.magnitude, 0.002f, $"{organe.name} : bague centrée sur le point");
                Assert.Less(bague.bounds.size.magnitude, 0.03f, organe.name);
                float creux = bague.vertices.Min(v => v.magnitude);
                Assert.Greater(creux, 0.001f, $"{organe.name} : la liaison passe dans la bague");
            }
        }

        [Test]
        public void Org06_LesTroisCavitesDuCoeurOntChacuneLeurCouleur()
        {
            GameObject grenouille = ConstruireScene();
            Transform coeur = grenouille.transform.Find("Modele_Ouvert/Coeur");
            Mesh mesh = coeur.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(3, mesh.subMeshCount, "Ventricule, oreillettes, bulbe artériel");
            Material[] mats = coeur.GetComponent<Renderer>().sharedMaterials;
            Assert.AreEqual(3, mats.Length);
            Assert.AreEqual("Oreillettes", mats[1].name);
            Assert.AreEqual("Bulbe_Arteriel", mats[2].name);
            Assert.Less(mats[1].color.r, mats[0].color.r, "Oreillettes plus sombres que le ventricule");
            Assert.Greater(mats[2].color.g, mats[0].color.g, "Bulbe plus clair que le ventricule");

            Bounds ventricule = mesh.GetSubMesh(0).bounds, oreillettes = mesh.GetSubMesh(1).bounds;
            Assert.Greater(oreillettes.center.z, ventricule.center.z, "Oreillettes en avant (vers la tête)");
            Assert.Greater(oreillettes.size.x, ventricule.size.x, "Deux oreillettes côte à côte, plus larges que le ventricule");
        }

        [Test]
        public void Org07_LesAnsesDeLIntestinSontTenuesParLeMesentereEtSesVaisseaux()
        {
            GameObject grenouille = ConstruireScene();
            Transform intestin = grenouille.transform.Find("Modele_Ouvert/Intestin");
            Mesh mesh = intestin.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(3, mesh.subMeshCount, "Anses, mésentère, vaisseaux");
            Material[] mats = intestin.GetComponent<Renderer>().sharedMaterials;
            Assert.AreEqual("Mesentere", mats[1].name);
            Assert.AreEqual("Liaison_Vaisseau", mats[2].name, "Mêmes vaisseaux que le cœur");

            Bounds anses = mesh.GetSubMesh(0).bounds, membrane = mesh.GetSubMesh(1).bounds;
            Assert.Less(membrane.size.y, 0.002f, "Membrane fine");
            Assert.Less(membrane.center.y, anses.center.y, "Sous les anses");
            Assert.Greater(membrane.size.x, anses.size.x * 0.7f, "Elle relie les anses d'un bord à l'autre");
            Vector3 vaisseaux = mesh.GetSubMesh(2).bounds.center;
            Assert.IsTrue(membrane.min.x < vaisseaux.x && vaisseaux.x < membrane.max.x
                && membrane.min.z < vaisseaux.z && vaisseaux.z < membrane.max.z, "Vaisseaux sur la membrane");
            Assert.Less(Mathf.Abs(vaisseaux.y - membrane.max.y), 0.003f, "Vaisseaux posés sur la membrane");
        }

        [Test]
        public void Org08_LesPoumonsOntUneSurfaceSpongieuseEnAlveoles()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string nom in new[] { "Poumon_G", "Poumon_D" })
            {
                Transform poumon = grenouille.transform.Find($"Modele_Ouvert/{nom}");
                Mesh mesh = poumon.GetComponent<MeshFilter>().sharedMesh;
                Assert.Greater(mesh.vertexCount, 250, $"{nom} : assez de sommets pour les alvéoles");
                Assert.Less(mesh.triangles.Length / 3, 900, $"{nom} : reste léger pour le Quest");
                // Même gabarit qu'avant : 3 à 4 cm de long, 3 cm de large.
                Assert.AreEqual(0.034f, mesh.bounds.size.x, 0.008f, nom);
                Assert.Greater(mesh.bounds.size.z, 0.045f, nom);
                Assert.Less(mesh.bounds.size.z, 0.075f, nom);
                var collider = poumon.GetComponent<MeshCollider>();
                Assert.IsTrue(collider.convex, $"{nom} : toujours saisissable (collider convexe)");
            }
        }

        [Test]
        public void Org09_LEstomacSeFermeParLePyloreCoteIntestin()
        {
            GameObject grenouille = ConstruireScene();
            Transform estomac = grenouille.transform.Find("Modele_Ouvert/Estomac");
            Transform intestin = grenouille.transform.Find("Modele_Ouvert/Intestin");
            Mesh mesh = estomac.GetComponent<MeshFilter>().sharedMesh;
            Assert.GreaterOrEqual(mesh.subMeshCount, 2, "Paroi + pylore (+ pancréas, itération 12)");
            Assert.AreEqual("Pylore", estomac.GetComponent<Renderer>().sharedMaterials[1].name);

            Bounds pylore = mesh.GetSubMesh(1).bounds;
            Assert.Less(pylore.size.magnitude, 0.02f, "Petit anneau");
            // Le pylore est au bout de l'estomac, contre le début de l'intestin (duodénum).
            Vector3 pyloreGrenouille = estomac.localPosition + pylore.center;
            Mesh anses = intestin.GetComponent<MeshFilter>().sharedMesh;
            float distance = anses.vertices.Min(v => Vector3.Distance(intestin.localPosition + v, pyloreGrenouille));
            Assert.Less(distance, 0.01f, $"Pylore à {distance * 100f:0.0} cm du duodénum");
        }

        [Test]
        public void Org11_LaRateEstDansLeMesentereSousLIntestin()
        {
            GameObject grenouille = ConstruireScene();
            Transform cavite = grenouille.transform.Find("Modele_Ouvert/Cavite");
            Transform intestin = grenouille.transform.Find("Modele_Ouvert/Intestin");
            Mesh mesh = Fbx("Cavite");  // modèle d'origine : l'organe en est sorti (OrganesProfonds)
            Assert.GreaterOrEqual(mesh.subMeshCount, 6);
            Assert.AreEqual("Rate", cavite.GetComponent<Renderer>().sharedMaterials[5].name);
            Bounds rate = mesh.GetSubMesh(5).bounds;
            Assert.Less(rate.size.magnitude, 0.02f, "Petite");
            Assert.Less(rate.max.y, intestin.localPosition.y, "Sous l'intestin");
            Bounds anses = intestin.GetComponent<MeshFilter>().sharedMesh.bounds;
            anses.center += intestin.localPosition;
            Assert.IsTrue(anses.min.z < rate.center.z && rate.center.z < anses.max.z
                && anses.min.x < rate.center.x && rate.center.x < anses.max.x, "Cachée sous les anses : découverte en retirant l'intestin");
        }

        [Test]
        public void Org12_LePancreasLongeLeDuodenumApresLePylore()
        {
            GameObject grenouille = ConstruireScene();
            Transform estomac = grenouille.transform.Find("Modele_Ouvert/Estomac");
            Mesh mesh = Fbx("Estomac");  // modèle d'origine : l'organe en est sorti (OrganesProfonds)
            Assert.AreEqual(3, mesh.subMeshCount, "Paroi, pylore, pancréas");
            Assert.AreEqual("Pancreas", estomac.GetComponent<Renderer>().sharedMaterials[2].name);
            Bounds pancreas = mesh.GetSubMesh(2).bounds, pylore = mesh.GetSubMesh(1).bounds;
            Assert.Less(Vector3.Distance(pancreas.center, pylore.center), 0.03f, "Juste après le pylore");
            Assert.Less(pancreas.size.y, pancreas.size.x, "Bande aplatie");
            Assert.Less(pancreas.size.magnitude, 0.04f, "Petite glande");
        }

        [Test]
        public void Org13_LeMoignonMontreUneTrancheSombreCoteCoupe()
        {
            GameObject grenouille = ConstruireScene();
            foreach (LiaisonOrgane liaison in grenouille.GetComponentsInChildren<LiaisonOrgane>(true))
            {
                Mesh moignon = liaison.maillageCoupe;
                Assert.AreEqual(2, moignon.subMeshCount, $"{liaison.name} : moignon + tranche");
                Assert.AreEqual(2, liaison.materiauxCoupe.Length, liaison.name);
                Assert.AreEqual("Section_Moignon", liaison.materiauxCoupe[1].name, liaison.name);
                Assert.AreEqual(1, liaison.GetComponent<MeshFilter>().sharedMesh.subMeshCount, $"{liaison.name} : liaison entière d'un seul tenant");
                Assert.AreEqual(1, liaison.GetComponent<Renderer>().sharedMaterials.Length, $"{liaison.name} : un seul matériau avant la coupe");

                // La tranche est au bout coupé : du côté du point d'attache, pas au bout qui rejoint le corps.
                Vector3 point = liaison.transform.InverseTransformPoint(liaison.organe.pointSection.transform.position);
                Bounds tranche = moignon.GetSubMesh(1).bounds;
                float plusProche = moignon.vertices.Min(v => Vector3.Distance(v, point));
                Assert.Less(Vector3.Distance(tranche.center, point), plusProche + 0.006f, $"{liaison.name} : tranche côté coupe");
            }
        }

        [Test]
        public void Org14_UnOrganeCoupeGardeUnBoutDeSaLiaison()
        {
            GameObject grenouille = ConstruireScene();
            foreach (OrganeDetachable organe in Principaux(grenouille.transform))
            {
                Mesh avant = organe.GetComponent<MeshFilter>().sharedMesh;
                Mesh apres = organe.maillageDetache;
                Assert.IsNotNull(apres, organe.name);
                StringAssert.EndsWith("_Detache", apres.name, organe.name);
                Assert.AreEqual(avant.subMeshCount + 1, apres.subMeshCount, $"{organe.name} : organe + bout de liaison");
                Assert.AreEqual(apres.subMeshCount, organe.materiauxDetache.Length, organe.name);
                Material[] mats = organe.GetComponent<Renderer>().sharedMaterials;
                for (int i = 0; i < mats.Length; i++) Assert.AreSame(mats[i], organe.materiauxDetache[i], $"{organe.name} : mêmes couleurs");
                Assert.AreSame(organe.GetComponent<MeshCollider>().sharedMesh, avant, $"{organe.name} : collider de l'organe seul");

                // Le bout part du point d'attache.
                Vector3 point = organe.transform.InverseTransformPoint(organe.pointSection.transform.position);
                Bounds bout = apres.GetSubMesh(apres.subMeshCount - 1).bounds;
                Assert.Less(Vector3.Distance(bout.ClosestPoint(point), point), 0.004f, $"{organe.name} : bout au point d'attache");
                Assert.Less(bout.size.magnitude, 0.04f, $"{organe.name} : juste un bout");
            }
        }

        [Test]
        public void Org16_LesBronchesOntDesAnneauxDeCartilage()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            int foie = ouvert.Find("Liaison_Foie").GetComponent<MeshFilter>().sharedMesh.triangles.Length;
            foreach (string poumon in new[] { "Poumon_G", "Poumon_D" })
            {
                var liaison = ouvert.Find($"Liaison_{poumon}").GetComponent<LiaisonOrgane>();
                int bronche = liaison.GetComponent<MeshFilter>().sharedMesh.triangles.Length;
                Assert.Greater(bronche, foie * 2, $"{poumon} : tube + anneaux (le cholédoque, même longueur, n'en a pas)");
                Assert.Greater(liaison.maillageCoupe.triangles.Length, liaison.maillageCoupe.GetSubMesh(1).indexCount * 4,
                    $"{poumon} : le moignon garde ses anneaux");
            }
        }

        [Test]
        public void Org17_BronchesEtOesophageRejoignentLeLarynx()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            Mesh cavite = ouvert.Find("Cavite").GetComponent<MeshFilter>().sharedMesh;
            Assert.GreaterOrEqual(cavite.subMeshCount, 7);
            Assert.AreEqual("Larynx", ouvert.Find("Cavite").GetComponent<Renderer>().sharedMaterials[6].name);
            Bounds larynx = AvantDe(cavite, 6);
            larynx.Expand(0.006f);
            foreach (string nom in new[] { "Liaison_Poumon_G", "Liaison_Poumon_D", "Liaison_Estomac" })
            {
                Transform t = ouvert.Find(nom);
                Vector3[] v = t.GetComponent<MeshFilter>().sharedMesh.vertices;
                Assert.IsTrue(v.Any(p => larynx.Contains(t.localPosition + p)), $"{nom} aboutit au larynx");
            }
        }

        /// <summary>Boîte des sommets d'un sous-maillage situés à l'avant (z > 0) : le larynx, sans le cloaque.</summary>
        private static Bounds AvantDe(Mesh mesh, int sousMaillage)
        {
            Vector3[] v = mesh.vertices;
            int[] indices = mesh.GetIndices(sousMaillage);
            Bounds b = default;
            bool premier = true;
            foreach (int i in indices)
            {
                if (v[i].z <= 0f) continue;
                if (premier) { b = new Bounds(v[i], Vector3.zero); premier = false; }
                else b.Encapsulate(v[i]);
            }
            return b;
        }

        [Test]
        public void Org18_LeRectumAboutitAuCloaque_AvecLaVessieDevant()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            Mesh cavite = Fbx("Cavite");  // modèle d'origine : l'organe en est sorti (OrganesProfonds)
            Assert.GreaterOrEqual(cavite.subMeshCount, 8);
            Assert.AreEqual("Vessie", ouvert.Find("Cavite").GetComponent<Renderer>().sharedMaterials[7].name);

            Bounds vessie = cavite.GetSubMesh(7).bounds;
            Assert.Less(vessie.center.z, -0.1f, "Vessie à l'arrière");
            Assert.Greater(vessie.size.x, 0.02f, "Deux lobes, de part et d'autre");

            Vector3[] v = cavite.vertices;
            Vector3 cloaque = Vector3.zero; int n = 0;
            foreach (int i in cavite.GetIndices(6)) if (v[i].z < 0f) { cloaque += v[i]; n++; }
            Assert.Greater(n, 0, "Cloaque à l'arrière");
            cloaque /= n;
            Assert.Less(cloaque.z, vessie.min.z + 0.004f, "Le cloaque est derrière la vessie");
            Transform rectum = ouvert.Find("Liaison_Intestin");
            float d = rectum.GetComponent<MeshFilter>().sharedMesh.vertices.Min(p => Vector3.Distance(rectum.localPosition + p, cloaque));
            Assert.Less(d, 0.008f, $"Le rectum aboutit au cloaque ({d * 100f:0.0} cm)");
        }

        static bool EstGuideEpingle(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("Guide_Epingle")) return true;
            return false;
        }

        [Test]
        public void Org19_LaGrenouilleOuverteResteLegerePourLeQuest_EtChaqueModeleSert()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            ouvert.gameObject.SetActive(true);
            int total = 0;
            foreach (MeshFilter f in grenouille.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || f.transform.IsChildOf(grenouille.transform.Find("Modele_Ferme"))) continue;
                // Les guides d'épingle (branche épingles) sont des repères de pose, pas la grenouille : hors du budget du modèle.
                if (EstGuideEpingle(f.transform)) continue;
                int tris = f.sharedMesh.triangles.Length / 3;
                Assert.Less(tris, 5000, $"{f.name} : {tris} triangles");  // la cavité porte aussi le fond (colonne, reins...) : le vrai budget Quest est le total
                total += tris;
            }
            Assert.Less(total, 20000, $"Grenouille ouverte : {total} triangles (budget Quest)");

            // Chaque FBX du dossier est utilisé par la scène (pièce, liaison, moignon, bague ou organe détaché).
            var utilises = new System.Collections.Generic.HashSet<string>();
            foreach (MeshFilter f in grenouille.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) utilises.Add(f.sharedMesh.name);
            foreach (LiaisonOrgane l in grenouille.GetComponentsInChildren<LiaisonOrgane>(true)) utilises.Add(l.maillageCoupe.name);
            foreach (OrganeDetachable o in Principaux(grenouille.transform)) utilises.Add(o.maillageDetache.name);
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { GrenouilleModeles.DossierModeles }))
            {
                string nom = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsTrue(utilises.Contains(nom), $"{nom}.fbx n'est utilisé par aucune pièce");
            }
        }

        [Test]
        public void Org21_LesOrganesSontDansLaCaviteCreuse_PasPosesSurLeVentre()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            Mesh cavite = ouvert.Find("Cavite").GetComponent<MeshFilter>().sharedMesh;
            Mesh corps = grenouille.transform.Find("Modele_Ferme/Corps").GetComponent<MeshFilter>().sharedMesh;
            float ventre = corps.bounds.max.y;     // dessus du ventre fermé
            float dos = corps.bounds.min.y;
            Bounds interieur = cavite.GetSubMesh(1).bounds;
            Assert.Less(interieur.min.y, 0f, "Le fond de la cavité descend sous le milieu du corps");
            Assert.Greater(interieur.min.y, dos + 0.004f, "Mais garde une paroi dorsale");

            foreach (OrganeDetachable organe in ouvert.GetComponentsInChildren<OrganeDetachable>(true))
            {
                Bounds b = organe.GetComponent<MeshFilter>().sharedMesh.bounds;
                float centre = organe.transform.localPosition.y + b.center.y;
                float bas = organe.transform.localPosition.y + b.min.y;
                Assert.Less(centre, ventre, $"{organe.name} : enfoncé sous le niveau du ventre");
                Assert.Less(bas, ventre * 0.5f, $"{organe.name} : le bas de l'organe est dans la cavité");
                Assert.Greater(bas, interieur.min.y - 0.003f, $"{organe.name} : ne traverse pas le fond");
            }
        }

        [Test]
        public void Org22_LeBordDeLaCaviteMontreLaParoiMusculaireCoupee()
        {
            GameObject grenouille = ConstruireScene();
            Transform cavite = grenouille.transform.Find("Modele_Ouvert/Cavite");
            Mesh mesh = cavite.GetComponent<MeshFilter>().sharedMesh;
            Assert.GreaterOrEqual(mesh.subMeshCount, 9);
            Assert.AreEqual("Muscle_Paroi", cavite.GetComponent<Renderer>().sharedMaterials[8].name);
            Bounds paroi = mesh.GetSubMesh(8).bounds, fond = mesh.GetSubMesh(1).bounds;
            Assert.Greater(paroi.max.y, fond.max.y, "La paroi monte plus haut que le fond");
            Assert.Greater(paroi.size.x, fond.size.x, "Elle fait le tour du fond");
            Assert.Greater(paroi.size.z, fond.size.z * 0.9f, "Sur toute la longueur");
        }

        [Test]
        public void Org23_LaColonneVertebraleEstAuFondEntreLesReins()
        {
            GameObject grenouille = ConstruireScene();
            Transform cavite = grenouille.transform.Find("Modele_Ouvert/Cavite");
            Mesh mesh = Fbx("Cavite");  // modèle d'origine : l'organe en est sorti (OrganesProfonds)
            Assert.GreaterOrEqual(mesh.subMeshCount, 10);
            Assert.AreEqual("Os", cavite.GetComponent<Renderer>().sharedMaterials[9].name);
            Bounds colonne = mesh.GetSubMesh(9).bounds, reins = mesh.GetSubMesh(4).bounds;
            Assert.AreEqual(0f, colonne.center.x, 0.002f, "Sur la ligne médiane");
            Assert.Greater(colonne.size.z, 0.15f, "Du cœur jusqu'au cloaque");
            Assert.Less(colonne.max.y, reins.max.y + 0.002f, "Au fond, pas plus haute que les reins");
            Assert.Less(colonne.min.z, reins.min.z, "L'urostyle descend plus bas que les reins");
        }

        [Test]
        public void Org24_LeFondDeLaCaviteEstCreuseDeLogesSousLesOrganes()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            Mesh cavite = ouvert.Find("Cavite").GetComponent<MeshFilter>().sharedMesh;
            Vector3[] v = cavite.vertices;
            // Sans loges, le point le plus bas du fond serait au centre (sous la colonne).
            Vector3 plusBas = cavite.GetIndices(1).Select(i => v[i]).OrderBy(p => p.y).First();
            Assert.Greater(Mathf.Abs(plusBas.x), 0.01f, "Le point le plus bas n'est plus sur la ligne médiane");
            float distance = new[] { "Foie", "Poumon_G", "Poumon_D", "Estomac" }
                .Select(n => ouvert.Find(n).localPosition)
                .Min(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(plusBas.x, plusBas.z)));
            Assert.Less(distance, 0.04f, $"Le creux le plus profond est sous un organe ({distance * 100f:0.0} cm)");
        }

        [Test]
        public void Org25_LesYeuxOntUnIrisDoreEtUnePupilleNoireVersLExterieur()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, indice) in new[] { ("Modele_Ferme/Corps", 3), ("Modele_Ouvert/Cavite", 10) })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Material[] mats = t.GetComponent<Renderer>().sharedMaterials;
                Assert.Greater(mesh.subMeshCount, indice, chemin);
                Assert.AreEqual("Iris_Grenouille", mats[2].name, chemin);
                Assert.AreEqual("Pupille_Grenouille", mats[indice].name, chemin);
                Assert.Less(mats[indice].color.grayscale, 0.1f, "Pupille noire");
                Assert.Greater(mats[2].color.r, 0.5f, "Iris doré");

                Bounds yeux = mesh.GetSubMesh(2).bounds, pupilles = mesh.GetSubMesh(indice).bounds;
                Assert.Greater(pupilles.size.x, yeux.size.x, $"{chemin} : une pupille sur la face extérieure de chaque œil");
                Assert.Greater(pupilles.size.z, pupilles.size.y, $"{chemin} : pupille horizontale (allongée vers la tête)");
            }
        }

        [Test]
        public void Org26_LesPattesOntUnDessousPaleEtDesCuissesMusclees()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string nom in new[] { "Patte_ArriereG", "Patte_ArriereD", "Patte_AvantG", "Patte_AvantD" })
            {
                Transform patte = grenouille.transform.Find(nom);
                Mesh mesh = patte.GetComponent<MeshFilter>().sharedMesh;
                Assert.GreaterOrEqual(mesh.subMeshCount, 2, $"{nom} : peau + dessous pâle");
                Material[] mats = patte.GetComponent<Renderer>().sharedMaterials;
                Assert.AreEqual("Ventre_Grenouille", mats[1].name, nom);
                Assert.Greater(mesh.GetSubMesh(1).bounds.center.y, mesh.GetSubMesh(0).bounds.center.y,
                    $"{nom} : le dessous pâle est tourné vers le haut (grenouille sur le dos)");
            }
            Mesh arriere = grenouille.transform.Find("Patte_ArriereG").GetComponent<MeshFilter>().sharedMesh;
            Mesh avant = grenouille.transform.Find("Patte_AvantG").GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(arriere.bounds.size.y, avant.bounds.size.y * 1.3f, "Cuisses arrière bien plus épaisses que les bras");
        }

        [Test]
        public void Org27_LeCloaqueSOuvreAuBoutDuCorps()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, sombre) in new[] { ("Modele_Ferme/Corps", 3), ("Modele_Ouvert/Cavite", 10) })
            {
                Mesh mesh = grenouille.transform.Find(chemin).GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                float arriere = mesh.bounds.min.z;
                bool cloaque = mesh.GetIndices(sombre).Any(i => v[i].z < arriere + 0.006f && Mathf.Abs(v[i].x) < 0.005f);
                Assert.IsTrue(cloaque, $"{chemin} : orifice sombre au bout du corps");
            }
        }

        [Test]
        public void Org28_LesPiedsArrieresSontLargementPalmes()
        {
            GameObject grenouille = ConstruireScene();
            Mesh arriere = grenouille.transform.Find("Patte_ArriereG").GetComponent<MeshFilter>().sharedMesh;
            Vector3[] v = arriere.vertices;
            float bout = v.Min(p => p.z);
            var pied = v.Where(p => p.z < bout + 0.035f).ToArray();
            float largeur = pied.Max(p => p.x) - pied.Min(p => p.x);
            Assert.Greater(largeur, 0.035f, $"Pied arrière étalé ({largeur * 100f:0.0} cm)");
            // Palmure : beaucoup de sommets dans le plan du pied entre les orteils (plaques fines).
            Assert.Greater(pied.Length, 150, "Orteils + palmures festonnées");
        }

        [Test]
        public void Org29_LaPeauDuVentreEtDeLaGorgeEstPaleSurLesDeuxModeles()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, ventre, gorge) in new[] { ("Modele_Ferme/Corps", 1, 4), ("Modele_Ouvert/Cavite", 11, 12) })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Material[] mats = t.GetComponent<Renderer>().sharedMaterials;
                Assert.AreEqual(mesh.subMeshCount, mats.Length, chemin);
                Assert.AreEqual("Ventre_Grenouille", mats[ventre].name, chemin);
                Assert.AreEqual("Gorge_Grenouille", mats[gorge].name, chemin);
                Assert.Greater(mesh.GetSubMesh(gorge).bounds.center.z, mesh.GetSubMesh(ventre).bounds.center.z, $"{chemin} : la gorge est sous la tête");
                Assert.Greater(mesh.GetSubMesh(gorge).bounds.center.y, 0f, $"{chemin} : côté ventre (vers le haut)");
            }
        }

        [Test]
        public void Org30_LesRabatsOntLaPeauPaleDessusEtLeMuscleDessous()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string rabat in new[] { "Rabat_Gauche", "Rabat_Droit" })
            {
                Transform peau = grenouille.transform.Find($"Modele_Ouvert/{rabat}/Peau");
                Mesh mesh = peau.GetComponent<MeshFilter>().sharedMesh;
                Material[] mats = peau.GetComponent<Renderer>().sharedMaterials;
                Assert.GreaterOrEqual(mesh.subMeshCount, 2, rabat);  // itération 53 : + vaisseaux de la face interne
                Assert.AreEqual("Ventre_Grenouille", mats[0].name, $"{rabat} : même peau que le ventre du corps fermé");
                Assert.AreEqual("Muscle_Paroi", mats[1].name, $"{rabat} : face interne comme la paroi de la cavité");
                Vector3[] n = mesh.normals;
                float dessus = mesh.GetIndices(0).Average(i => n[i].y);
                Assert.Greater(dessus, 0.5f, $"{rabat} : la peau pâle est sur le dessus (rabat fermé)");
            }
        }

        [Test]
        public void Org31_LaPeauVerteEstTacheteeSurLesFlancsEtLesPattes()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, indice) in new[] { ("Modele_Ferme/Corps", 5), ("Modele_Ouvert/Cavite", 13),
                ("Patte_ArriereG", 2), ("Patte_ArriereD", 2), ("Patte_AvantG", 2), ("Patte_AvantD", 2) })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Material[] mats = t.GetComponent<Renderer>().sharedMaterials;
                Assert.AreEqual(mesh.subMeshCount, mats.Length, chemin);
                Assert.AreEqual("Taches_Grenouille", mats[indice].name, chemin);
                Assert.Greater(mesh.GetIndices(indice).Length / 3, 100, $"{chemin} : plusieurs taches");
            }
            Mesh corps = grenouille.transform.Find("Modele_Ferme/Corps").GetComponent<MeshFilter>().sharedMesh;
            Bounds taches = corps.GetSubMesh(5).bounds;
            Assert.Less(taches.min.x, -0.07f, "Taches sur le flanc droit");
            Assert.Greater(taches.max.x, 0.07f, "et sur le flanc gauche");
            Assert.Less(taches.max.y, corps.bounds.max.y * 0.6f, "Sur les flancs, pas sur le ventre pâle");
        }

        [Test]
        public void Org32_PlisDorsoLaterauxPalesDuTympanAuxHanches()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, indice) in new[] { ("Modele_Ferme/Corps", 1), ("Modele_Ouvert/Cavite", 11) })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual("Ventre_Grenouille", t.GetComponent<Renderer>().sharedMaterials[indice].name, chemin);
                Vector3[] v = mesh.vertices;
                var pli = new System.Collections.Generic.List<Vector3>();
                foreach (int i in mesh.GetIndices(indice)) if (v[i].y < -0.005f) pli.Add(v[i]);
                // Le ventre pâle est sur le dessus : sous y = -5 mm, la peau pâle ne peut être que les plis (côté dos).
                Assert.Greater(pli.Count, 60, $"{chemin} : plis dorso-latéraux");
                float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                foreach (Vector3 p in pli) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z); }
                Assert.Less(minX, -0.05f, $"{chemin} : pli à droite");
                Assert.Greater(maxX, 0.05f, $"{chemin} : pli à gauche");
                Assert.Greater(maxZ - minZ, 0.1f, $"{chemin} : du tympan jusqu'aux hanches");
            }
        }

        [Test]
        public void Org33_DeuxNarinesSombresEnHautDuMuseau()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, indice) in new[] { ("Modele_Ferme/Corps", 3), ("Modele_Ouvert/Cavite", 10) })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual("Pupille_Grenouille", t.GetComponent<Renderer>().sharedMaterials[indice].name, chemin);
                Vector3[] v = mesh.vertices;
                int gauche = 0, droite = 0;
                // Au bout du museau (z > 12,5 cm), côté dos (y < -1,5 mm) : la bouche est au bord (y ≈ 0), pas ici.
                foreach (int i in mesh.GetIndices(indice))
                    if (v[i].z > 0.125f && v[i].y < -0.0015f) { if (v[i].x > 0) gauche++; else droite++; }
                Assert.Greater(gauche, 10, $"{chemin} : narine gauche");
                Assert.Greater(droite, 10, $"{chemin} : narine droite");
            }
        }

        [Test]
        public void Org34_TympanSombreBienVisibleDerriereLOeil()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, indice) in new[] { ("Modele_Ferme/Corps", 5), ("Modele_Ouvert/Cavite", 13) })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                int gauche = 0, droite = 0;
                // Disque sombre (matériau des taches) centré derrière l'œil : (±6,2 cm, -2 mm, 7,5 cm), rayon 6 mm.
                foreach (int i in mesh.GetIndices(indice))
                {
                    float ax = Mathf.Abs(v[i].x);
                    if (ax < 0.05f || ax > 0.07f) continue;
                    if (new Vector2(v[i].y + 0.002f, v[i].z - 0.075f).magnitude > 0.007f) continue;
                    if (v[i].x > 0) gauche++; else droite++;
                }
                Assert.Greater(gauche, 20, $"{chemin} : tympan gauche");
                Assert.Greater(droite, 20, $"{chemin} : tympan droit");
            }
        }

        [Test]
        public void Org35_BandeVertPaleEntreLeDosEtLeVentre()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, indice) in new[] { ("Modele_Ferme/Corps", 6), ("Modele_Ouvert/Cavite", 14) })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Material[] mats = t.GetComponent<Renderer>().sharedMaterials;
                Assert.AreEqual(mesh.subMeshCount, mats.Length, chemin);
                Assert.AreEqual("Flanc_Grenouille", mats[indice].name, chemin);
                Assert.Greater(mesh.GetIndices(indice).Length / 3, 50, $"{chemin} : bande de dégradé");
                Bounds flanc = mesh.GetSubMesh(indice).bounds;
                Assert.Greater(flanc.min.y, -0.001f, $"{chemin} : sur la moitié ventrale, au-dessus du vert du dos");
                Assert.Less(flanc.min.x, -0.06f, $"{chemin} : flanc droit");
                Assert.Greater(flanc.max.x, 0.06f, $"{chemin} : flanc gauche");
            }
        }

        [Test]
        public void Org36_SilhouetteAvecUnCreuxALaTailleDevantLesHanches()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string chemin in new[] { "Modele_Ferme/Corps", "Modele_Ouvert/Cavite" })
            {
                Mesh mesh = grenouille.transform.Find(chemin).GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                int[] peau = mesh.GetIndices(0);
                float Largeur(float z)
                {
                    float l = 0f;
                    foreach (int i in peau) if (Mathf.Abs(v[i].z - z) < 0.003f) l = Mathf.Max(l, Mathf.Abs(v[i].x));
                    return l;
                }
                // Trois anneaux du maillage : sans creux, la largeur au milieu serait au-dessus de la moyenne (profil bombé).
                // Itération 42 : la taille est passée devant les hanches (anneau à -8,3 cm), les hanches sont à -10,6 cm.
                float avant = Largeur(-0.057f), taille = Largeur(-0.0834f), hanches = Largeur(-0.106f);
                Assert.Less(taille, (avant + hanches) / 2f - 0.001f, $"{chemin} : creux de la taille ({avant:F4} / {taille:F4} / {hanches:F4})");
            }
        }

        [Test]
        public void Org37_LesTachesDesPattesEpousentLaPeau()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string chemin in new[] { "Patte_ArriereG", "Patte_ArriereD", "Patte_AvantG", "Patte_AvantD" })
            {
                Mesh mesh = grenouille.transform.Find(chemin).GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                var peau = new System.Collections.Generic.List<int>(mesh.GetIndices(0));
                peau.AddRange(mesh.GetIndices(1));
                int[] taches = mesh.GetIndices(2);
                Assert.Greater(taches.Length / 3, 100, chemin);
                var vus = new System.Collections.Generic.HashSet<int>(taches);
                foreach (int i in vus)
                {
                    float d = float.MaxValue;
                    for (int k = 0; k < peau.Count; k += 3)
                        d = Mathf.Min(d, DistanceTriangle(v[i], v[peau[k]], v[peau[k + 1]], v[peau[k + 2]]));
                    // Pièce courbe collée au tube du membre : aucun sommet à plus de 2 mm de la peau (ni bouton, ni enfoncé).
                    Assert.Less(d, 0.002f, $"{chemin} : sommet de tache à {d * 1000f:F1} mm de la peau");
                }
            }
        }

        [Test]
        public void Org38_LevreSuperieurePaleAuDessusDeLaBouche()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, indice) in new[] { ("Modele_Ferme/Corps", 1), ("Modele_Ouvert/Cavite", 11) })
            {
                Mesh mesh = grenouille.transform.Find(chemin).GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                int gauche = 0, droite = 0;
                // Peau pâle juste côté dos de la bouche (y légèrement négatif), sur le museau : le liseré de la lèvre.
                foreach (int i in mesh.GetIndices(indice))
                    if (v[i].z > 0.1f && v[i].y < -0.0005f && v[i].y > -0.005f) { if (v[i].x > 0) gauche++; else droite++; }
                Assert.GreaterOrEqual(gauche, 4, $"{chemin} : lèvre gauche");
                Assert.GreaterOrEqual(droite, 4, $"{chemin} : lèvre droite");
            }
        }

        [Test]
        public void Org39_TuberculesPalesSousLesJointuresDesDoigts()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, avant) in new[] { ("Patte_ArriereG", false), ("Patte_ArriereD", false), ("Patte_AvantG", true), ("Patte_AvantD", true) })
            {
                Mesh mesh = grenouille.transform.Find(chemin).GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                var pales = new System.Collections.Generic.HashSet<int>();
                // Au-delà du poignet (z > 3,4 cm) ou de la cheville (z < -9,5 cm), la peau pâle ne peut venir que des tubercules.
                foreach (int i in mesh.GetIndices(1))
                    if (avant ? v[i].z > 0.034f : v[i].z < -0.095f) pales.Add(i);
                Assert.Greater(pales.Count, avant ? 30 : 45, $"{chemin} : un tubercule pâle par doigt");
            }
        }

        [Test]
        public void Org41_LaRacineDesPattesEntreSousLaPeauEnDomeArrondi()
        {
            GameObject grenouille = ConstruireScene();
            Transform tCorps = grenouille.transform.Find("Modele_Ferme/Corps");
            Mesh corps = tCorps.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vc = corps.vertices;
            var peauCorps = new System.Collections.Generic.List<Vector3>();
            foreach (int sm in new[] { 0, 1, 6 })
                foreach (int i in corps.GetIndices(sm)) peauCorps.Add(grenouille.transform.InverseTransformPoint(tCorps.TransformPoint(vc[i])));
            foreach (var (chemin, enfoncement) in new[] { ("Patte_ArriereG", 0.011f), ("Patte_ArriereD", 0.011f), ("Patte_AvantG", 0.015f), ("Patte_AvantD", 0.015f) })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                var patte = new System.Collections.Generic.List<Vector3>();
                foreach (int sm in new[] { 0, 1 })
                    foreach (int i in mesh.GetIndices(sm)) patte.Add(grenouille.transform.InverseTransformPoint(t.TransformPoint(v[i])));
                Vector3 racine = patte[0];
                foreach (Vector3 p in patte) if (Mathf.Abs(p.x) < Mathf.Abs(racine.x)) racine = p;
                float largeur = 0f;
                foreach (Vector3 p in peauCorps) if (Mathf.Abs(p.z - racine.z) < 0.006f) largeur = Mathf.Max(largeur, Mathf.Abs(p.x));
                // Pas de jour à la jonction : le bout du membre est bien caché sous la peau du corps.
                Assert.Greater(largeur - Mathf.Abs(racine.x), enfoncement, $"{chemin} : racine à {(largeur - Mathf.Abs(racine.x)) * 1000f:F1} mm sous la peau");
                // Bout en dôme, pas un disque plat : près du bout, la section est étroite.
                float zMin = float.MaxValue, zMax = float.MinValue;
                foreach (Vector3 p in patte)
                    if (Mathf.Abs(p.x) < Mathf.Abs(racine.x) + 0.002f) { zMin = Mathf.Min(zMin, p.z); zMax = Mathf.Max(zMax, p.z); }
                Assert.Less(zMax - zMin, 0.02f, $"{chemin} : bout arrondi ({(zMax - zMin) * 1000f:F1} mm de large)");
            }
        }

        [Test]
        public void Org42_HanchesMarqueesLaOuLesCuissesSAttachent()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string chemin in new[] { "Modele_Ferme/Corps", "Modele_Ouvert/Cavite" })
            {
                Mesh mesh = grenouille.transform.Find(chemin).GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                int[] peau = mesh.GetIndices(0);
                float Largeur(float z)
                {
                    float l = 0f;
                    foreach (int i in peau) if (Mathf.Abs(v[i].z - z) < 0.003f) l = Mathf.Max(l, Mathf.Abs(v[i].x));
                    return l;
                }
                // Hanches bombées : à l'attache des cuisses, le corps est plus large que la moyenne de ses voisins.
                float taille = Largeur(-0.0834f), hanches = Largeur(-0.106f), arriere = Largeur(-0.1247f);
                Assert.Greater(hanches, (taille + arriere) / 2f + 0.002f, $"{chemin} : hanches ({taille:F4} / {hanches:F4} / {arriere:F4})");
            }
            // Les cuisses partent bien des hanches : leur racine est à la hauteur (z) des hanches, à 1,5 cm près.
            foreach (string patte in new[] { "Patte_ArriereG", "Patte_ArriereD" })
            {
                Transform t = grenouille.transform.Find(patte);
                Vector3[] v = t.GetComponent<MeshFilter>().sharedMesh.vertices;
                Vector3 racine = grenouille.transform.InverseTransformPoint(t.TransformPoint(v[0]));
                foreach (Vector3 p in v)
                {
                    Vector3 q = grenouille.transform.InverseTransformPoint(t.TransformPoint(p));
                    if (Mathf.Abs(q.x) < Mathf.Abs(racine.x)) racine = q;
                }
                Assert.Less(Mathf.Abs(racine.z + 0.106f), 0.015f, $"{patte} : racine à z = {racine.z:F3}");
            }
        }

        [Test]
        public void Org43_UnCongeDePeauRaccordeChaquePatteAuCorps()
        {
            GameObject grenouille = ConstruireScene();
            Transform tCorps = grenouille.transform.Find("Modele_Ferme/Corps");
            Mesh corps = tCorps.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vc = corps.vertices;
            var tri = new System.Collections.Generic.List<Vector3>();
            foreach (int sm in new[] { 0, 1, 6 })
                foreach (int i in corps.GetIndices(sm)) tri.Add(grenouille.transform.InverseTransformPoint(tCorps.TransformPoint(vc[i])));
            foreach (var (chemin, minimum) in new[] { ("Patte_ArriereG", 26), ("Patte_ArriereD", 26), ("Patte_AvantG", 6), ("Patte_AvantD", 6) })
            {
                Transform t = grenouille.transform.Find(chemin);
                var patte = new System.Collections.Generic.List<Vector3>();
                foreach (Vector3 v in t.GetComponent<MeshFilter>().sharedMesh.vertices)
                    patte.Add(grenouille.transform.InverseTransformPoint(t.TransformPoint(v)));
                Vector3 racine = patte[0];
                foreach (Vector3 p in patte) if (Mathf.Abs(p.x) < Mathf.Abs(racine.x)) racine = p;
                var poses = new System.Collections.Generic.HashSet<Vector3Int>();
                foreach (Vector3 p in patte)
                {
                    if ((p - racine).magnitude > 0.03f) continue;
                    var cle = Vector3Int.RoundToInt(p * 10000f);  // sommets confondus (normales, couleurs) comptés une fois
                    if (poses.Contains(cle)) continue;
                    float d = float.MaxValue;
                    for (int k = 0; k < tri.Count; k += 3)
                        if (Mathf.Abs(tri[k].z - p.z) < 0.02f) d = Mathf.Min(d, DistanceTriangle(p, tri[k], tri[k + 1], tri[k + 2]));
                    if (d < 0.0008f) poses.Add(cle);
                }
                // Le bord du congé est posé à plat sur la peau du corps, tout autour de la racine.
                Assert.GreaterOrEqual(poses.Count, minimum, $"{chemin} : {poses.Count} sommets posés sur la peau du corps");
            }
        }

        [Test]
        public void Org44_LeCongePrendLaCouleurDuCorpsLaOuIlSePose()
        {
            GameObject grenouille = ConstruireScene();
            Transform tCorps = grenouille.transform.Find("Modele_Ferme/Corps");
            Mesh corps = tCorps.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vc = corps.vertices;
            var tri = new System.Collections.Generic.List<(Vector3 a, Vector3 b, Vector3 c, bool pale)>();
            foreach (int sm in new[] { 0, 1, 6 })
            {
                int[] idx = corps.GetIndices(sm);
                for (int k = 0; k < idx.Length; k += 3)
                    tri.Add((grenouille.transform.InverseTransformPoint(tCorps.TransformPoint(vc[idx[k]])),
                             grenouille.transform.InverseTransformPoint(tCorps.TransformPoint(vc[idx[k + 1]])),
                             grenouille.transform.InverseTransformPoint(tCorps.TransformPoint(vc[idx[k + 2]])), sm == 1));
            }
            foreach (string chemin in new[] { "Patte_ArriereG", "Patte_ArriereD", "Patte_AvantG", "Patte_AvantD" })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                // couleurs de chaque position (un sommet à la frontière vert / pâle est ignoré)
                var couleurs = new System.Collections.Generic.Dictionary<Vector3Int, (Vector3 p, int masque)>();
                foreach (int sm in new[] { 0, 1, 2 })
                    foreach (int i in mesh.GetIndices(sm))
                    {
                        Vector3 p = grenouille.transform.InverseTransformPoint(t.TransformPoint(v[i]));
                        var cle = Vector3Int.RoundToInt(p * 10000f);
                        couleurs[cle] = (p, (couleurs.TryGetValue(cle, out var e) ? e.masque : 0) | (1 << sm));
                    }
                int accord = 0, desaccord = 0;
                foreach (var (p, masque) in couleurs.Values)
                {
                    if (masque != 1 && masque != 2) continue;
                    float d = float.MaxValue; bool pale = false;
                    foreach (var tr in tri)
                    {
                        if (Mathf.Abs(tr.a.z - p.z) > 0.02f) continue;
                        float dt = DistanceTriangle(p, tr.a, tr.b, tr.c);
                        if (dt < d) { d = dt; pale = tr.pale; }
                    }
                    if (d > 0.0008f) continue;
                    if ((masque == 2) == pale) accord++; else desaccord++;
                }
                Assert.GreaterOrEqual(accord, 4, $"{chemin} : bord du congé posé sur le corps");
                Assert.LessOrEqual(desaccord, 2, $"{chemin} : {desaccord} sommets d'une autre couleur que le corps dessous");
            }
        }

        [Test]
        public void Org45_LesBrasPartentDerriereLaTeteSansCacherLesYeux()
        {
            GameObject grenouille = ConstruireScene();
            Transform tCorps = grenouille.transform.Find("Modele_Ferme/Corps");
            Mesh corps = tCorps.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vc = corps.vertices;
            foreach (string chemin in new[] { "Patte_AvantG", "Patte_AvantD" })
            {
                Transform t = grenouille.transform.Find(chemin);
                var bras = new System.Collections.Generic.List<Vector3>();
                foreach (Vector3 v in t.GetComponent<MeshFilter>().sharedMesh.vertices)
                    bras.Add(grenouille.transform.InverseTransformPoint(t.TransformPoint(v)));
                float cote = Mathf.Sign(bras[0].x);
                // centre de l'œil (iris, sous-maillage 2) du même côté
                Vector3 somme = Vector3.zero; int n = 0;
                foreach (int i in corps.GetIndices(2))
                {
                    Vector3 p = grenouille.transform.InverseTransformPoint(tCorps.TransformPoint(vc[i]));
                    if (Mathf.Sign(p.x) == cote) { somme += p; n++; }
                }
                Vector3 oeil = somme / n;
                float d = float.MaxValue;
                foreach (Vector3 p in bras) d = Mathf.Min(d, (p - oeil).magnitude);
                Assert.Greater(d, 0.015f, $"{chemin} : le bras passe à {d * 1000f:F0} mm de l'œil");
                Vector3 racine = bras[0];
                foreach (Vector3 p in bras) if (Mathf.Abs(p.x) < Mathf.Abs(racine.x)) racine = p;
                Assert.Less(racine.z, oeil.z - 0.02f, $"{chemin} : épaule derrière l'œil (z = {racine.z:F3})");
            }
        }

        [Test]
        public void Org46_LaJonctionNeFormePasDEclatsDeFacettes()
        {
            GameObject grenouille = ConstruireScene();
            float Angle(Vector3 a, Vector3 b, Vector3 c) => Vector3.Angle(b - a, c - a);
            foreach (string chemin in new[] { "Patte_ArriereG", "Patte_ArriereD", "Patte_AvantG", "Patte_AvantD" })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                Vector3 G(int i) => grenouille.transform.InverseTransformPoint(t.TransformPoint(v[i]));
                Vector3 racine = G(0);
                for (int i = 0; i < v.Length; i++) if (Mathf.Abs(G(i).x) < Mathf.Abs(racine.x)) racine = G(i);
                int eclats = 0, total = 0;
                foreach (int sm in new[] { 0, 1 })
                {
                    int[] idx = mesh.GetIndices(sm);
                    for (int k = 0; k < idx.Length; k += 3)
                    {
                        Vector3 a = G(idx[k]), b = G(idx[k + 1]), c = G(idx[k + 2]);
                        if (Mathf.Min((a - racine).magnitude, (b - racine).magnitude, (c - racine).magnitude) > 0.025f) continue;
                        total++;
                        if (Mathf.Min(Angle(a, b, c), Angle(b, c, a), Angle(c, a, b)) < 5f) eclats++;
                    }
                }
                // Congé froissé = triangles en éclats (un angle de moins de 5°) autour de la racine.
                Assert.Greater(total, 100, chemin);
                Assert.LessOrEqual(eclats, 6, $"{chemin} : {eclats} triangles en éclats sur {total} à la jonction");
            }
        }

        [Test]
        public void Org47_LeCongeNeCouvrePasLaCaviteOuverte()
        {
            GameObject grenouille = ConstruireScene();
            Transform tCav = grenouille.transform.Find("Modele_Ouvert/Cavite");
            Mesh cav = tCav.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vc = cav.vertices;
            var interieur = new System.Collections.Generic.HashSet<Vector3>();
            foreach (int sm in new[] { 1, 8 })   // intérieur de la cavité et paroi coupée
                foreach (int i in cav.GetIndices(sm)) interieur.Add(grenouille.transform.InverseTransformPoint(tCav.TransformPoint(vc[i])));
            foreach (string chemin in new[] { "Patte_ArriereG", "Patte_ArriereD", "Patte_AvantG", "Patte_AvantD" })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                var tri = new System.Collections.Generic.List<Vector3>();
                foreach (int sm in new[] { 0, 1 })
                    foreach (int i in mesh.GetIndices(sm)) tri.Add(grenouille.transform.InverseTransformPoint(t.TransformPoint(v[i])));
                int caches = 0;
                foreach (Vector3 p in interieur)
                {
                    for (int k = 0; k < tri.Count; k += 3)
                    {
                        Vector3 a = tri[k], b = tri[k + 1], c = tri[k + 2];
                        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                        if (Mathf.Abs(d) < 1e-12f) continue;
                        float l1 = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d;
                        float l2 = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
                        float l3 = 1f - l1 - l2;
                        if (l1 < 0 || l2 < 0 || l3 < 0) continue;
                        if (l1 * a.y + l2 * b.y + l3 * c.y > p.y + 0.001f) { caches++; break; }
                    }
                }
                // Le bord du congé reste hors du trou : seul le bout arrondi de la cuisse frôle le bord de la cavité.
                Assert.LessOrEqual(caches, 3, $"{chemin} : {caches} points de la cavité cachés sous la patte");
            }
        }

        [Test]
        public void Org48_LesPattesRestentLegeresMalgreLeConge()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, maximum) in new[] { ("Patte_ArriereG", 1900), ("Patte_ArriereD", 1900), ("Patte_AvantG", 1300), ("Patte_AvantD", 1300) })
            {
                int tris = grenouille.transform.Find(chemin).GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
                // Itération 48 : taches des cuisses et anneaux du membre allégés pour garder de la marge sous le budget Quest.
                Assert.Less(tris, maximum, $"{chemin} : {tris} triangles");
            }
        }

        [Test]
        public void Org49_LeCongeEstSoudeAuMembreSansCouture()
        {
            GameObject grenouille = ConstruireScene();
            foreach (var (chemin, cotes) in new[] { ("Patte_ArriereG", 12), ("Patte_ArriereD", 12), ("Patte_AvantG", 10), ("Patte_AvantD", 10) })
            {
                Mesh mesh = grenouille.transform.Find(chemin).GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                Vector3Int Cle(int i) => Vector3Int.RoundToInt(v[i] * 100000f);  // soudure par position (Unity duplique des sommets)
                var aretes = new System.Collections.Generic.Dictionary<(Vector3Int, Vector3Int), int>();
                void Arete(int a, int b)
                {
                    Vector3Int ka = Cle(a), kb = Cle(b);
                    if (ka == kb) return;
                    var k = (ka.x < kb.x || (ka.x == kb.x && (ka.y < kb.y || (ka.y == kb.y && ka.z < kb.z)))) ? (ka, kb) : (kb, ka);
                    aretes[k] = aretes.TryGetValue(k, out int n) ? n + 1 : 1;
                }
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    int[] idx = mesh.GetIndices(sm);
                    for (int k = 0; k < idx.Length; k += 3) { Arete(idx[k], idx[k + 1]); Arete(idx[k + 1], idx[k + 2]); Arete(idx[k + 2], idx[k]); }
                }
                int bords = 0;
                foreach (int n in aretes.Values) if (n == 1) bords++;
                // Seul le bord du congé posé sur le corps reste ouvert (un anneau) : côté membre, il est soudé au tube.
                Assert.LessOrEqual(bords, cotes, $"{chemin} : {bords} arêtes de bord");
            }
        }

        [Test]
        public void Org51_LeRabatOuvertSeCoucheSurLaPlancheSansLaTraverser()
        {
            GameObject grenouille = ConstruireScene();
            float planche = GameObject.Find("Planche_Liege").GetComponent<Renderer>().bounds.max.y;
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                rabat.transform.localRotation = rabat.transform.localRotation * Quaternion.AngleAxis(rabat.openAngle, rabat.axis);
                Transform peau = rabat.transform.Find("Peau");
                float bas = float.MaxValue, haut = float.MinValue;
                foreach (Vector3 v in peau.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    float y = peau.TransformPoint(v).y;
                    bas = Mathf.Min(bas, y); haut = Mathf.Max(haut, y);
                }
                Assert.Greater(bas, planche - 0.0005f, $"{rabat.name} : la peau traverse la planche de {(planche - bas) * 1000f:F1} mm");
                Assert.Less(haut - planche, 0.025f, $"{rabat.name} : rabat couché (au plus {(haut - planche) * 1000f:F0} mm de haut)");
            }
        }

        [Test]
        public void Org52_LesRabatsFermesRecouvrentToutLeTrouDeLaCavite()
        {
            GameObject grenouille = ConstruireScene();
            Transform tCav = grenouille.transform.Find("Modele_Ouvert/Cavite");
            Mesh cav = tCav.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vc = cav.vertices;
            var trou = new System.Collections.Generic.HashSet<Vector3>();
            foreach (int sm in new[] { 1, 8 })   // intérieur et paroi coupée : tout ce qui est rouge
                foreach (int i in cav.GetIndices(sm)) trou.Add(grenouille.transform.InverseTransformPoint(tCav.TransformPoint(vc[i])));
            var tri = new System.Collections.Generic.List<Vector3>();
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                Transform peau = rabat.transform.Find("Peau");
                Mesh m = peau.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = m.vertices;
                foreach (int i in m.triangles) tri.Add(grenouille.transform.InverseTransformPoint(peau.TransformPoint(v[i])));
            }
            int decouverts = 0;
            foreach (Vector3 p in trou)
            {
                bool couvert = false;
                for (int k = 0; k < tri.Count && !couvert; k += 3)
                {
                    Vector3 a = tri[k], b = tri[k + 1], c = tri[k + 2];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-12f) continue;
                    float l1 = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d;
                    float l2 = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
                    couvert = l1 >= -1e-4f && l2 >= -1e-4f && 1f - l1 - l2 >= -1e-4f;
                }
                if (!couvert && Mathf.Abs(p.x) > 0.0015f) decouverts++;   // sauf dans la fente de l'incision (itération 56)
            }
            // Vu d'au-dessus, rien de rouge ne dépasse des deux rabats fermés (avant, le bout de la cavité restait visible).
            Assert.AreEqual(0, decouverts, $"{decouverts} points de la cavité visibles entre ou autour des rabats fermés");
        }

        [Test]
        public void Org53_LaFaceInterneDeLaPeauMontreSesVaisseaux()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string rabat in new[] { "Rabat_Gauche", "Rabat_Droit" })
            {
                Transform peau = grenouille.transform.Find($"Modele_Ouvert/{rabat}/Peau");
                Mesh mesh = peau.GetComponent<MeshFilter>().sharedMesh;
                Material[] mats = peau.GetComponent<Renderer>().sharedMaterials;
                Assert.AreEqual(3, mesh.subMeshCount, rabat);
                Assert.AreEqual(mesh.subMeshCount, mats.Length, rabat);
                Assert.AreEqual("Vaisseaux_Peau", mats[2].name, rabat);
                Assert.Greater(mesh.GetIndices(2).Length / 3, 100, $"{rabat} : une veine et ses branches");
                // Contre la face interne : le sommet de peau le plus proche de chaque vaisseau appartient au dessous musculaire
                // (les centres de boîtes ne suffisent pas : la peau est bombée). Et étalés sur la longueur du rabat.
                Vector3[] v = mesh.vertices;
                var dessous = new System.Collections.Generic.HashSet<int>(mesh.GetIndices(1));
                var peauIdx = new System.Collections.Generic.HashSet<int>(mesh.GetIndices(0));
                peauIdx.UnionWith(dessous);
                int cotePale = 0;
                foreach (int i in new System.Collections.Generic.HashSet<int>(mesh.GetIndices(2)))
                {
                    // Itération 64 : au bord du rabat, un sommet du dessous et un sommet de la tranche sont au même
                    // endroit : à égalité, c'est le dessous qui compte.
                    float dDessous = float.MaxValue, dPale = float.MaxValue;
                    foreach (int j in peauIdx)
                    {
                        float dj = (v[j] - v[i]).sqrMagnitude;
                        if (dessous.Contains(j)) dDessous = Mathf.Min(dDessous, dj); else dPale = Mathf.Min(dPale, dj);
                    }
                    if (dPale + 1e-10f < dDessous) cotePale++;
                }
                Assert.AreEqual(0, cotePale, $"{rabat} : {cotePale} sommets de vaisseaux côté peau pâle");
                Bounds vaisseaux = mesh.GetSubMesh(2).bounds, pale = mesh.GetSubMesh(0).bounds;
                Assert.Greater(vaisseaux.size.z, pale.size.z * 0.6f, $"{rabat} : le long du rabat");
            }
        }

        [Test]
        public void Org54_LaPeauSAmincitVersLeBordDeLIncision()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string rabat in new[] { "Rabat_Gauche", "Rabat_Droit" })
            {
                Transform peau = grenouille.transform.Find($"Modele_Ouvert/{rabat}/Peau");
                Mesh mesh = peau.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                // épaisseur = écart en y entre les sommets du dessus et du dessous qui ont les mêmes (x, z)
                var colonnes = new System.Collections.Generic.Dictionary<Vector2Int, Vector2>();
                foreach (int sm in new[] { 0, 1 })
                    foreach (int i in mesh.GetIndices(sm))
                    {
                        Vector3 p = grenouille.transform.InverseTransformPoint(peau.TransformPoint(v[i]));
                        var cle = new Vector2Int(Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.z * 10000f));
                        colonnes[cle] = colonnes.TryGetValue(cle, out Vector2 e) ? new Vector2(Mathf.Min(e.x, p.y), Mathf.Max(e.y, p.y)) : new Vector2(p.y, p.y);
                    }
                float bord = 0f, flanc = 0f;
                foreach (var c in colonnes)
                {
                    float x = Mathf.Abs(c.Key.x) / 10000f, z = c.Key.y / 10000f, ep = c.Value.y - c.Value.x;
                    if (Mathf.Abs(z) > 0.02f || ep <= 0f) continue;
                    if (x < 0.002f) bord = Mathf.Max(bord, ep);
                    else if (x > 0.065f && x < 0.078f) flanc = Mathf.Max(flanc, ep);
                }
                Assert.Greater(bord, 0f, $"{rabat} : bord de l'incision trouvé");
                Assert.Less(bord, 0.0016f, $"{rabat} : peau fine au bord coupé ({bord * 1000f:F1} mm)");
                Assert.Greater(flanc, 0.0025f, $"{rabat} : peau pleine côté flanc ({flanc * 1000f:F1} mm)");
            }
        }

        [Test]
        public void Org55_LaTrancheDesRabatsEstCouleurPeauPasMuscle()
        {
            GameObject grenouille = ConstruireScene();
            foreach (string rabat in new[] { "Rabat_Gauche", "Rabat_Droit" })
            {
                Transform peau = grenouille.transform.Find($"Modele_Ouvert/{rabat}/Peau");
                Mesh mesh = peau.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                int[] muscle = mesh.GetIndices(1);
                int deTravers = 0;
                for (int k = 0; k < muscle.Length; k += 3)
                {
                    Vector3 n = Vector3.Cross(v[muscle[k + 1]] - v[muscle[k]], v[muscle[k + 2]] - v[muscle[k]]).normalized;
                    if (n.y > -0.5f) deTravers++;   // une face musculaire qui ne regarde pas vers le bas = la tranche
                }
                Assert.AreEqual(0, deTravers, $"{rabat} : {deTravers} faces musculaires sur la tranche (liseré rouge visible rabat fermé)");
            }
        }

        [Test]
        public void Org56_LesBordsDeLIncisionSEcartentEnUneFenteFine()
        {
            GameObject grenouille = ConstruireScene();
            float bordG = float.MaxValue, bordD = float.MaxValue;
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                Transform peau = rabat.transform.Find("Peau");
                foreach (Vector3 v in peau.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    Vector3 p = grenouille.transform.InverseTransformPoint(peau.TransformPoint(v));
                    if (p.x > 0) bordG = Mathf.Min(bordG, p.x); else bordD = Mathf.Min(bordD, -p.x);
                }
            }
            float fente = bordG + bordD;
            // Une fente visible (le trait de scalpel) mais fine : 2 à 4 mm entre les deux rabats fermés.
            Assert.Greater(fente, 0.002f, $"fente de {fente * 1000f:F1} mm");
            Assert.Less(fente, 0.004f, $"fente de {fente * 1000f:F1} mm");
        }

        [Test]
        public void Org57_LesRabatsOuvertsNeRentrentPasDansLesCuisses()
        {
            GameObject grenouille = ConstruireScene();
            Vector3 G(Transform t, Vector3 v) => grenouille.transform.InverseTransformPoint(t.TransformPoint(v));
            var pointsRabats = new System.Collections.Generic.List<Vector3>();
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                rabat.transform.localRotation = rabat.transform.localRotation * Quaternion.AngleAxis(rabat.openAngle, rabat.axis);
                Transform peau = rabat.transform.Find("Peau");
                foreach (Vector3 v in peau.GetComponent<MeshFilter>().sharedMesh.vertices) pointsRabats.Add(G(peau, v));
            }
            foreach (string chemin in new[] { "Patte_ArriereG", "Patte_ArriereD" })
            {
                Transform t = grenouille.transform.Find(chemin);
                Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = mesh.vertices;
                Vector3[] g = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) g[i] = G(t, v[i]);
                int[] tri = mesh.triangles;
                float pire = 0f;
                foreach (Vector3 p in pointsRabats)
                {
                    // Point du rabat dans la cuisse : la face de patte la plus proche le voit de dos (moins d'1 cm de la peau).
                    float meilleur = float.MaxValue; int face = -1;
                    for (int k = 0; k < tri.Length; k += 3)
                    {
                        float d = DistanceTriangle(p, g[tri[k]], g[tri[k + 1]], g[tri[k + 2]]);
                        if (d < meilleur) { meilleur = d; face = k; }
                    }
                    if (meilleur > 0.01f) continue;
                    Vector3 a = g[tri[face]], b = g[tri[face + 1]], c = g[tri[face + 2]];
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    Vector3 centre = (a + b + c) / 3f;
                    if (Vector3.Dot(n, p - centre) < 0f) pire = Mathf.Max(pire, meilleur);
                }
                // Avant l'itération 57, le bout des rabats ouverts s'enfonçait de près d'1 cm sous la jambe.
                Assert.Less(pire, 0.001f, $"{chemin} : un rabat ouvert entre de {pire * 1000f:F1} mm dans la patte");
            }
        }

        [Test]
        public void Org58_LeBoutArriereDesRabatsEstAssezLargePourCacherLaTranche()
        {
            GameObject grenouille = ConstruireScene();
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                Transform peau = rabat.transform.Find("Peau");
                var points = new System.Collections.Generic.List<Vector3>();
                float zMin = float.MaxValue;
                foreach (Vector3 v in peau.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    Vector3 p = grenouille.transform.InverseTransformPoint(peau.TransformPoint(v));
                    points.Add(p); zMin = Mathf.Min(zMin, p.z);
                }
                float largeur = 0f;
                foreach (Vector3 p in points) if (p.z < zMin + 0.001f) largeur = Mathf.Max(largeur, Mathf.Abs(p.x));
                // Avant l'itération 58 : bout arrière de 12,7 mm, la tranche rouge de la cavité dépassait sur les côtés.
                Assert.Greater(largeur, 0.018f, $"{rabat.name} : bout arrière large de {largeur * 1000f:F1} mm");
            }
        }

        [Test]
        public void Org59_LesDeuxRabatsOuvertsSontSymetriquesEtLegers()
        {
            GameObject grenouille = ConstruireScene();
            var boites = new System.Collections.Generic.List<Bounds>();
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                rabat.transform.localRotation = rabat.transform.localRotation * Quaternion.AngleAxis(rabat.openAngle, rabat.axis);
                Transform peau = rabat.transform.Find("Peau");
                Mesh mesh = peau.GetComponent<MeshFilter>().sharedMesh;
                // Budget VR : deux rabats peu coûteux.
                Assert.LessOrEqual(mesh.triangles.Length / 3, 1000, $"{rabat.name} : {mesh.triangles.Length / 3} triangles");
                Bounds b = new Bounds(grenouille.transform.InverseTransformPoint(peau.TransformPoint(mesh.vertices[0])), Vector3.zero);
                foreach (Vector3 v in mesh.vertices) b.Encapsulate(grenouille.transform.InverseTransformPoint(peau.TransformPoint(v)));
                boites.Add(b);
            }
            Assert.AreEqual(2, boites.Count);
            Bounds a = boites[0], c = boites[1];
            // Ouverts, les deux rabats sont le miroir l'un de l'autre (même hauteur, même étendue, de part et d'autre).
            Assert.Less(Mathf.Abs(a.center.x + c.center.x), 0.001f, "rabats ouverts symétriques en x");
            Assert.Less(Mathf.Abs(a.center.y - c.center.y), 0.001f, "rabats ouverts à la même hauteur");
            Assert.Less(Mathf.Abs(a.center.z - c.center.z), 0.001f, "rabats ouverts au même niveau");
            Assert.Less((a.size - c.size).magnitude, 0.001f, "rabats ouverts de même taille");
        }

        [Test]
        public void Org61_UnPliDePeauRelieLeFlancAuRabatOuvert()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                Transform pli = ouvert.Find($"Pli_{rabat.name}");
                Assert.IsNotNull(pli, $"Pli_{rabat.name}");
                Assert.IsFalse(pli.gameObject.activeSelf, "pli caché tant que le rabat est fermé");
                Assert.IsNull(pli.GetComponent<Collider>(), "le pli ne gêne pas la saisie des organes");
                Mesh mPli = pli.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(3, mPli.subMeshCount, "peau dessous, face interne dessus, veine (itération 64)");
                var pts = new System.Collections.Generic.List<Vector3>();
                foreach (Vector3 v in mPli.vertices) pts.Add(grenouille.transform.InverseTransformPoint(pli.TransformPoint(v)));

                Transform peau = rabat.transform.Find("Peau");
                Vector3[] vr = peau.GetComponent<MeshFilter>().sharedMesh.vertices;
                int Communs()
                {
                    var vus = new System.Collections.Generic.HashSet<int>();
                    for (int i = 0; i < vr.Length; i++)
                    {
                        Vector3 q = grenouille.transform.InverseTransformPoint(peau.TransformPoint(vr[i]));
                        foreach (Vector3 p in pts) if ((p - q).sqrMagnitude < 0.0003f * 0.0003f) { vus.Add(i); break; }
                    }
                    return vus.Count;
                }
                // Le pli part du flanc, là où le rabat fermé rejoint le ventre (à moins de 16 mm de chaque sommet du bord
                // extérieur du rabat fermé : depuis l'itération 64 il passe un peu au-dessus, sans creux)...
                var bordFerme = new System.Collections.Generic.Dictionary<int, Vector3>();
                foreach (int i in peau.GetComponent<MeshFilter>().sharedMesh.GetIndices(0))   // peau seule, sans les vaisseaux
                {
                    Vector3 q = grenouille.transform.InverseTransformPoint(peau.TransformPoint(vr[i]));
                    int cle = Mathf.RoundToInt(q.z * 10000f);
                    if (!bordFerme.TryGetValue(cle, out Vector3 b) || Mathf.Abs(q.x) > Mathf.Abs(b.x)) bordFerme[cle] = q;
                }
                float ecartMax = 0f;
                foreach (Vector3 b in bordFerme.Values)
                {
                    float d = float.MaxValue;
                    foreach (Vector3 p in pts) d = Mathf.Min(d, (p - b).magnitude);
                    ecartMax = Mathf.Max(ecartMax, d);
                }
                rabat.transform.localRotation = rabat.transform.localRotation * Quaternion.AngleAxis(rabat.openAngle, rabat.axis);
                // ... et arrive pile sur le bord du rabat couché : plus de vide entre le flanc et le rabat.
                int ouverts = Communs();
                Assert.Less(ecartMax, 0.016f, $"{rabat.name} : pli à {ecartMax * 1000f:F1} mm du bord du rabat fermé");
                Assert.GreaterOrEqual(ouverts, 30, $"{rabat.name} : pli raccordé au rabat ouvert ({ouverts} sommets communs)");
            }
        }

        [Test]
        public void Org62_LePliRecouvreLaBandeDePeauAuBordDeLaCavite()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                // Bord extérieur du rabat fermé, rangée par rangée (z arrondi au dixième de millimètre).
                Transform peau = rabat.transform.Find("Peau");
                var bord = new System.Collections.Generic.Dictionary<int, float>();
                foreach (Vector3 v in peau.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    Vector3 p = grenouille.transform.InverseTransformPoint(peau.TransformPoint(v));
                    int cle = Mathf.RoundToInt(p.z * 10000f);
                    bord[cle] = bord.TryGetValue(cle, out float x) ? Mathf.Max(x, Mathf.Abs(p.x)) : Mathf.Abs(p.x);
                }
                Transform pli = ouvert.Find($"Pli_{rabat.name}");
                int levre = 0;
                foreach (Vector3 v in pli.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    Vector3 p = grenouille.transform.InverseTransformPoint(pli.TransformPoint(v));
                    if (bord.TryGetValue(Mathf.RoundToInt(p.z * 10000f), out float x) && Mathf.Abs(p.x) < x - 0.004f) levre++;
                }
                // Une lèvre (dessus et dessous, 15 rangées) part de plus de 4 mm à l'intérieur du bord du rabat :
                // plus de bande de peau verte entre le bord de la cavité et le pli.
                Assert.GreaterOrEqual(levre, 30, $"Pli_{rabat.name} : {levre} sommets de lèvre");
            }
        }

        [Test]
        public void Org63_PresDesCuissesLePliPartDuBordDeLaCavite()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            Transform tCav = ouvert.Find("Cavite");
            Mesh cav = tCav.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vc = cav.vertices;
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                Transform pli = ouvert.Find($"Pli_{rabat.name}");
                var pts = new System.Collections.Generic.List<Vector3>();
                foreach (Vector3 v in pli.GetComponent<MeshFilter>().sharedMesh.vertices)
                    pts.Add(grenouille.transform.InverseTransformPoint(pli.TransformPoint(v)));
                float cote = Mathf.Sign(pts[0].x);
                // Bord de l'ouverture (haut de la paroi coupée, sous-maillage 8) par rangée, côté de ce pli.
                var bord = new System.Collections.Generic.Dictionary<int, Vector3>();
                foreach (int i in cav.GetIndices(8))
                {
                    Vector3 p = grenouille.transform.InverseTransformPoint(tCav.TransformPoint(vc[i]));
                    if (p.x * cote <= 0f || p.z < -0.11f || p.z > -0.06f) continue;
                    int cle = Mathf.RoundToInt(p.z * 1000f);
                    if (!bord.TryGetValue(cle, out Vector3 b) || Mathf.Abs(p.x) > Mathf.Abs(b.x)) bord[cle] = p;
                }
                Assert.Greater(bord.Count, 0, "rangées du bord de la cavité près des cuisses");
                foreach (Vector3 b in bord.Values)
                {
                    float plusProche = float.MaxValue;
                    foreach (Vector3 p in pts) if (Mathf.Abs(p.z - b.z) < 0.012f) plusProche = Mathf.Min(plusProche, Mathf.Abs(p.x));
                    // Avant l'itération 63, la peau pâle du flanc restait visible entre ce bord et le pli.
                    Assert.LessOrEqual(plusProche, Mathf.Abs(b.x), $"Pli_{rabat.name} à z = {b.z * 1000f:F0} mm : part à {plusProche * 1000f:F1} mm, bord à {Mathf.Abs(b.x) * 1000f:F1} mm");
                }
            }
        }

        [Test]
        public void Org64_LaVeineCutaneePasseDuRabatALaParoiParLePli()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                rabat.transform.localRotation = rabat.transform.localRotation * Quaternion.AngleAxis(rabat.openAngle, rabat.axis);
                Transform pli = ouvert.Find($"Pli_{rabat.name}");
                Mesh mPli = pli.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual("Vaisseaux_Peau", pli.GetComponent<Renderer>().sharedMaterials[2].name);
                Vector3[] vp = mPli.vertices;
                var veinePli = new System.Collections.Generic.List<Vector3>();
                foreach (int i in mPli.GetIndices(2)) veinePli.Add(grenouille.transform.InverseTransformPoint(pli.TransformPoint(vp[i])));
                Assert.Greater(veinePli.Count, 30, "veine sur le pli");
                Transform peau = rabat.transform.Find("Peau");
                Mesh mRabat = peau.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] vr = mRabat.vertices;
                float d = float.MaxValue;
                foreach (int i in mRabat.GetIndices(2))
                {
                    Vector3 q = grenouille.transform.InverseTransformPoint(peau.TransformPoint(vr[i]));
                    foreach (Vector3 p in veinePli) d = Mathf.Min(d, (p - q).magnitude);
                }
                // Rabat ouvert : la veine du rabat et celle du pli se rejoignent (moins de 2 mm), d'un seul trait.
                Assert.Less(d, 0.002f, $"{rabat.name} : veine coupée de {d * 1000f:F1} mm entre le rabat et le pli");
            }
        }

        [Test]
        public void Org65_ALAisselleLePliPartDuBordDeLaCavite()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            Transform tCav = ouvert.Find("Cavite");
            Mesh cav = tCav.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vc = cav.vertices;
            foreach (FlapOpener rabat in grenouille.GetComponentsInChildren<FlapOpener>(true))
            {
                Transform pli = ouvert.Find($"Pli_{rabat.name}");
                var pts = new System.Collections.Generic.List<Vector3>();
                foreach (Vector3 v in pli.GetComponent<MeshFilter>().sharedMesh.vertices)
                    pts.Add(grenouille.transform.InverseTransformPoint(pli.TransformPoint(v)));
                float cote = Mathf.Sign(pts[0].x);
                // Bord de l'ouverture (haut de la paroi coupée, sous-maillage 8) par rangée, côté de ce pli.
                var bord = new System.Collections.Generic.Dictionary<int, Vector3>();
                foreach (int i in cav.GetIndices(8))
                {
                    Vector3 p = grenouille.transform.InverseTransformPoint(tCav.TransformPoint(vc[i]));
                    if (p.x * cote <= 0f || p.z < 0.045f || p.z > 0.07f) continue;
                    int cle = Mathf.RoundToInt(p.z * 1000f);
                    if (!bord.TryGetValue(cle, out Vector3 b) || Mathf.Abs(p.x) > Mathf.Abs(b.x)) bord[cle] = p;
                }
                Assert.Greater(bord.Count, 0, "rangées du bord de la cavité à l'aisselle");
                foreach (Vector3 b in bord.Values)
                {
                    float plusProche = float.MaxValue;
                    foreach (Vector3 p in pts) if (Mathf.Abs(p.z - b.z) < 0.012f) plusProche = Mathf.Min(plusProche, Mathf.Abs(p.x));
                    // Avant l'itération 65, une fente sombre restait sous le bras entre ce bord et le pli.
                    Assert.LessOrEqual(plusProche, Mathf.Abs(b.x), $"Pli_{rabat.name} à z = {b.z * 1000f:F0} mm : part à {plusProche * 1000f:F1} mm, bord à {Mathf.Abs(b.x) * 1000f:F1} mm");
                }
            }
        }

        [Test]
        public void Org66_LePliNeRecouvreAucunOrgane()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            var pli = new System.Collections.Generic.List<Vector3>();
            foreach (string nom in new[] { "Pli_Rabat_Gauche", "Pli_Rabat_Droit" })
            {
                Transform t = ouvert.Find(nom);
                foreach (Vector3 v in t.GetComponent<MeshFilter>().sharedMesh.vertices) pli.Add(grenouille.transform.InverseTransformPoint(t.TransformPoint(v)));
            }
            foreach (string organe in new[] { "Coeur", "Poumon_G", "Poumon_D", "Foie", "Estomac", "Intestin" })
            {
                Transform t = ouvert.Find(organe);
                Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                foreach (Vector3 v in t.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    Vector3 p = grenouille.transform.InverseTransformPoint(t.TransformPoint(v));
                    min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                }
                int dessus = 0;
                foreach (Vector3 p in pli)
                    if (p.x > min.x && p.x < max.x && p.z > min.z && p.z < max.z && p.y > max.y) dessus++;
                // Le pli peut border un organe (poumons, intestin) mais jamais passer au-dessus : tout reste visible.
                Assert.AreEqual(0, dessus, $"{organe} : {dessus} sommets du pli au-dessus de l'organe");
            }
        }

        [Test]
        public void Org67_LaLevreDuPliEstFineSurLeVentre()
        {
            GameObject grenouille = ConstruireScene();
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            foreach (string nom in new[] { "Pli_Rabat_Gauche", "Pli_Rabat_Droit" })
            {
                Transform t = ouvert.Find(nom);
                Mesh m = t.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = m.vertices;
                // Rangées du ruban (pas la veine) : sommets des sous-maillages 0 et 1, groupés par z.
                var rangees = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<Vector3>>();
                foreach (int sm in new[] { 0, 1 })
                    foreach (int i in m.GetIndices(sm))
                    {
                        Vector3 p = grenouille.transform.InverseTransformPoint(t.TransformPoint(v[i]));
                        int cle = Mathf.RoundToInt(p.z * 10000f);
                        if (!rangees.TryGetValue(cle, out var l)) rangees[cle] = l = new System.Collections.Generic.List<Vector3>();
                        l.Add(p);
                    }
                float pire = 0f;
                foreach (var l in rangees.Values)
                {
                    float xMin = float.MaxValue;
                    foreach (Vector3 p in l) xMin = Mathf.Min(xMin, Mathf.Abs(p.x));
                    float bas = float.MaxValue, haut = float.MinValue;
                    foreach (Vector3 p in l) if (Mathf.Abs(p.x) < xMin + 0.0001f) { bas = Mathf.Min(bas, p.y); haut = Mathf.Max(haut, p.y); }
                    pire = Mathf.Max(pire, haut - bas);
                }
                // Avant l'itération 67 : 3 mm d'épaisseur dès la lèvre, une marche visible sur le ventre.
                Assert.Less(pire, 0.0012f, $"{nom} : lèvre de {pire * 1000f:F1} mm");
            }
        }

        [Test]
        public void Org69_LePliResteCoucheEntreLaPlancheEtLeVentre()
        {
            GameObject grenouille = ConstruireScene();
            float planche = GameObject.Find("Planche_Liege").GetComponent<Renderer>().bounds.max.y;
            Transform ouvert = grenouille.transform.Find("Modele_Ouvert");
            foreach (string nom in new[] { "Pli_Rabat_Gauche", "Pli_Rabat_Droit" })
            {
                Transform t = ouvert.Find(nom);
                float bas = float.MaxValue, haut = float.MinValue;
                foreach (Vector3 v in t.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    float y = t.TransformPoint(v).y;
                    bas = Mathf.Min(bas, y); haut = Mathf.Max(haut, y);
                }
                // Comme les rabats (Org51) : jamais dans la planche, et couché (pas de bourrelet dressé le long du flanc).
                Assert.Greater(bas, planche - 0.0005f, $"{nom} : traverse la planche de {(planche - bas) * 1000f:F1} mm");
                Assert.Less(haut - planche, 0.025f, $"{nom} : monte à {(haut - planche) * 1000f:F0} mm au-dessus de la planche");
            }
        }

        private static float DistanceTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0 && d2 <= 0) return (p - a).magnitude;
            Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0 && d4 <= d3) return (p - b).magnitude;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0) return (p - (a + ab * (d1 / (d1 - d3)))).magnitude;
            Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0 && d5 <= d6) return (p - c).magnitude;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0) return (p - (a + ac * (d2 / (d2 - d6)))).magnitude;
            float va = d3 * d6 - d5 * d4;
            if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return (p - (b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6))))).magnitude;
            float den = 1f / (va + vb + vc);
            return (p - (a + ab * (vb * den) + ac * (vc * den))).magnitude;
        }
    }
}
