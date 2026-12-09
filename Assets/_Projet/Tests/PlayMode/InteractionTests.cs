using System.Collections;
using NUnit.Framework;
using Projet.Core;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;
using UnityEngine.TestTools;

namespace Projet.Tests
{
    public class InteractionTests
    {
        private TestScene scene;

        [TearDown] public void TearDown() => scene.Dispose();

        // --- Épingles ----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Compteur_ActionsFaitesEnAvance_ValidentQuandLEtapeCommence()
        {
            scene = new TestScene("gants", "epingler");
            var counter = scene.Create("Compteur").AddComponent<CounterStep>();
            counter.StepId = "epingler";
            counter.Target = 2;
            yield return null;

            counter.Increment();
            counter.Increment();
            Assert.AreEqual("gants", scene.Scenario.CurrentStep.id, "Ne doit pas sauter l'étape gants");

            scene.Scenario.TryCompleteStep("gants");
            CollectionAssert.AreEqual(new[] { "gants", "epingler" }, scene.Completed);
        }

        [UnityTest]
        public IEnumerator EmplacementEpingle_NeCompteQueLesEpingles()
        {
            scene = new TestScene("epingler");
            var counter = scene.Create("Compteur").AddComponent<CounterStep>();
            counter.StepId = "epingler";
            counter.Target = 1;
            var socket = scene.Create("Emplacement").AddComponent<PinSocket>();
            socket.counter = counter;
            GameObject scalpel = scene.Create("Scalpel");
            GameObject pin = scene.Create("Epingle");
            pin.AddComponent<Pin>();
            yield return null;

            socket.OnPinPlaced(scalpel);
            Assert.AreEqual(0, counter.Count);
            socket.OnPinPlaced(pin);
            Assert.AreEqual(1, counter.Count);
            Assert.IsTrue(scene.ScenarioFinished);
        }

        [UnityTest]
        public IEnumerator Epingle_PoseeAvantLesGants_CompteUneErreurMaisResteComptee()
        {
            scene = new TestScene("gants", "epingler");
            var counter = scene.Create("Compteur").AddComponent<CounterStep>();
            counter.StepId = "epingler";
            counter.Target = 1;
            counter.EarlyMistakeMessage = "Mets tes gants !";
            yield return null;

            counter.Increment();
            CollectionAssert.AreEqual(new[] { "Mets tes gants !" }, scene.Mistakes, "Épingler avant les gants = erreur");
            Assert.AreEqual(1, scene.Evaluation.Mistakes);

            scene.Scenario.TryCompleteStep("gants");
            CollectionAssert.AreEqual(new[] { "gants", "epingler" }, scene.Completed, "L'épingle posée reste comptée");
        }

        [UnityTest]
        public IEnumerator Epingle_PoseePendantSonEtape_PasDErreur()
        {
            scene = new TestScene("epingler", "suite");
            var counter = scene.Create("Compteur").AddComponent<CounterStep>();
            counter.StepId = "epingler";
            counter.Target = 2;
            counter.EarlyMistakeMessage = "Mets tes gants !";
            yield return null;

            counter.Increment();
            counter.Increment();
            Assert.IsEmpty(scene.Mistakes);
            CollectionAssert.AreEqual(new[] { "epingler" }, scene.Completed);
        }

        // --- Objets perdus ----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator ObjetPerdu_PasTenu_RevientASaPlace()
        {
            scene = new TestScene("a");
            GameObject cube = scene.Create("Cube");
            cube.transform.position = new Vector3(-0.9f, 0.91f, 0.35f);
            var respawn = cube.AddComponent<Reapparition>();
            respawn.delay = 0.2f;
            yield return null;

            cube.transform.position = new Vector3(-0.9f, -3f, 0.35f); // tombé à travers le sol
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(0, respawn.RespawnCount, "Pas tout de suite");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, respawn.RespawnCount);
            Assert.AreEqual(0f, Vector3.Distance(cube.transform.position, new Vector3(-0.9f, 0.91f, 0.35f)), 0.001f, "Revenu sur le guéridon");
        }

        [UnityTest]
        public IEnumerator ObjetPose_AuBonEndroit_NeBougePas()
        {
            scene = new TestScene("a");
            GameObject pin = scene.Create("Epingle");
            pin.transform.position = new Vector3(0.34f, 0.86f, 0.7f);
            var respawn = pin.AddComponent<Reapparition>();
            respawn.delay = 0.1f;
            yield return null;
            pin.transform.position = new Vector3(0.1f, 0.87f, 0.45f); // posée sur la grenouille
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, respawn.RespawnCount);
        }

        // --- Tenir la grenouille d'une main --------------------------------------------------

        [UnityTest]
        public IEnumerator Grenouille_TenueEtLachee_RevientSurLaPlanche()
        {
            scene = new TestScene("gants", "incision-peau");
            GameObject frog = scene.Create("Grenouille");
            frog.transform.position = new Vector3(0f, 0.85f, 0.55f);
            var holder = frog.AddComponent<FrogHolder>();
            holder.returnDuration = 0.1f;
            yield return null;
            scene.Scenario.TryCompleteStep("gants");

            holder.OnGrab();
            Assert.IsTrue(holder.Held);
            frog.transform.position = new Vector3(0.2f, 1.2f, 0.3f); // la main soulève la grenouille
            Assert.IsEmpty(scene.Mistakes, "Tenir la grenouille gants mis n'est pas une erreur");

            holder.OnRelease();
            Assert.IsFalse(holder.Held);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, Vector3.Distance(frog.transform.position, new Vector3(0f, 0.85f, 0.55f)), 0.001f, "Revenue sur la planche");
        }

        [UnityTest]
        public IEnumerator Grenouille_TenueAvantLesGants_FauteDHygiene()
        {
            scene = new TestScene("gants", "incision-peau");
            var holder = scene.Create("Grenouille").AddComponent<FrogHolder>();
            yield return null;

            holder.OnGrab();
            Assert.AreEqual(1, scene.Mistakes.Count, "Toucher la grenouille sans gants = erreur");
        }

        // --- Incision ----------------------------------------------------------------------

        private IncisionPath CreatePath(int points)
        {
            GameObject root = scene.Create("Ligne");
            for (int i = 0; i < points; i++)
            {
                var point = new GameObject($"Point_{i}");
                point.transform.SetParent(root.transform);
                point.transform.localPosition = new Vector3(0, 0, i * 0.1f);
                var sphere = point.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 0.02f;
                point.AddComponent<IncisionCheckpoint>();
            }
            var path = root.AddComponent<IncisionPath>();
            path.StepId = "incision";
            return path;
        }

        [UnityTest]
        public IEnumerator Incision_DansLOrdre_TermineEtAppelleOnCompleted()
        {
            scene = new TestScene("incision");
            IncisionPath path = CreatePath(3);
            bool called = false;
            path.onCompleted.AddListener(() => called = true);
            yield return null;

            path.Touch(0);
            path.Touch(0); // retoucher un point déjà fait ne change rien
            path.Touch(1);
            path.Touch(2);
            Assert.IsTrue(path.IsCompleted);
            Assert.IsTrue(called);
            Assert.AreEqual(0, scene.Mistakes.Count);
            Assert.IsTrue(scene.ScenarioFinished);
        }

        [UnityTest]
        public IEnumerator Incision_SauterUnPoint_EstUneErreur()
        {
            scene = new TestScene("incision");
            IncisionPath path = CreatePath(3);
            yield return null;

            path.Touch(0);
            path.Touch(2);
            Assert.AreEqual(1, path.NextIndex);
            Assert.AreEqual(1, scene.Mistakes.Count);
        }

        [UnityTest]
        public IEnumerator Incision_AvantSonEtape_EstUneErreurSansProgresser()
        {
            scene = new TestScene("epingler", "incision");
            IncisionPath path = CreatePath(3);
            yield return null;

            path.Touch(0);
            Assert.AreEqual(0, path.NextIndex);
            Assert.AreEqual(1, scene.Mistakes.Count);
            Assert.AreEqual("aide-epingler", scene.Mistakes[0]);
        }

        [UnityTest]
        public IEnumerator Incision_PhysiqueReelle_LaPointeDuScalpelFaitAvancerLaLigne()
        {
            scene = new TestScene("incision");
            IncisionPath path = CreatePath(2);
            yield return null;

            GameObject tip = scene.Create("Pointe");
            tip.transform.position = new Vector3(0, 1, 0); // loin
            tip.AddComponent<SphereCollider>().radius = 0.01f;
            tip.GetComponent<SphereCollider>().isTrigger = true;
            tip.AddComponent<Rigidbody>().isKinematic = true;
            tip.AddComponent<ScalpelTip>();
            yield return new WaitForFixedUpdate();

            tip.transform.position = Vector3.zero; // sur le point 0
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1, path.NextIndex, "Le trigger du point 0 aurait dû détecter la pointe");
        }

        [UnityTest]
        public IEnumerator Incision_PhysiqueGrenouilleTenueEnMain_LaPointeCoupeToujours()
        {
            scene = new TestScene("incision");
            IncisionPath path = CreatePath(2);
            // La grenouille tenue : Rigidbody cinématique sur la racine, déplacée par la main
            Transform frog = path.transform.parent != null ? path.transform.parent : path.transform;
            frog.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            yield return null;
            frog.position = new Vector3(0.3f, 1.2f, 0.4f);

            GameObject tip = scene.Create("Pointe");
            tip.transform.position = new Vector3(0, 3, 0); // loin
            tip.AddComponent<SphereCollider>().radius = 0.01f;
            tip.GetComponent<SphereCollider>().isTrigger = true;
            tip.AddComponent<Rigidbody>().isKinematic = true;
            tip.AddComponent<ScalpelTip>();
            yield return new WaitForFixedUpdate();

            tip.transform.position = path.transform.GetChild(0).position; // sur le point 0, là où la main a mis la grenouille
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1, path.NextIndex, "La pointe doit couper aussi quand la grenouille est tenue en main");
        }

        // --- Organes sous la peau (retour au casque : fiche au survol pendant l'ouverture) -----

        [UnityTest]
        public IEnumerator Organes_CachesTantQueLesDeuxRabatsNeSontPasOuverts()
        {
            scene = new TestScene("rabats", "identifier");
            GameObject frog = scene.Create("Grenouille");
            var open = new GameObject("Modele_Ouvert");
            open.transform.SetParent(frog.transform, false);
            var heart = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            heart.transform.SetParent(open.transform, false);
            heart.AddComponent<OrganInfo>();
            FlapOpener NewFlap(string name)
            {
                var go = new GameObject(name);
                go.transform.SetParent(open.transform, false);
                var f = go.AddComponent<FlapOpener>();
                f.duration = 0.05f;
                return f;
            }
            FlapOpener left = NewFlap("Rabat_G"), right = NewFlap("Rabat_D");
            var hider = frog.AddComponent<OrganesSousLaPeau>();
            hider.openModel = open.transform;
            hider.flaps = new[] { left, right };
            yield return null;

            Assert.IsFalse(heart.GetComponent<Renderer>().enabled, "Organe invisible avant l'ouverture");
            Assert.IsFalse(heart.GetComponent<Collider>().enabled, "Pas de survol ni de saisie avant l'ouverture");

            left.Open();
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(hider.Revealed, "Un seul rabat ouvert : organes encore cachés");
            Assert.IsFalse(heart.GetComponent<Renderer>().enabled);

            right.Open();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(hider.Revealed);
            Assert.IsTrue(heart.GetComponent<Renderer>().enabled, "Organes visibles une fois les deux rabats ouverts");
            Assert.IsTrue(heart.GetComponent<Collider>().enabled);
        }

        [UnityTest]
        public IEnumerator Instrument_IgnoreLaGrenouilleMaisPasLaTable()
        {
            scene = new TestScene("x");
            GameObject frog = scene.Create("Grenouille");
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(frog.transform, false);
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.transform.SetParent(scene.Create("Table").transform, false);
            var tool = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tool.transform.SetParent(scene.Create("Outil").transform, false);
            var ignore = tool.transform.parent.gameObject.AddComponent<IgnorerCollisionsGrenouille>();
            ignore.grenouille = frog.transform;
            yield return null;

            Assert.IsTrue(Physics.GetIgnoreCollision(tool.GetComponent<Collider>(), body.GetComponent<Collider>()), "Passe à travers la grenouille");
            Assert.IsFalse(Physics.GetIgnoreCollision(tool.GetComponent<Collider>(), table.GetComponent<Collider>()), "Bute sur la table");
        }

        [UnityTest]
        public IEnumerator Rabat_SeRabatAPlat_EtFaitApparaitreSonEmplacementDEpingle()
        {
            scene = new TestScene("rabats");
            var flap = scene.Create("Rabat").AddComponent<FlapOpener>();
            flap.duration = 0.1f;
            flap.openAngle = 195f;
            GameObject socket = scene.Create("Emplacement_Rabat");
            socket.SetActive(false);
            flap.activateWhenOpen = new[] { socket };
            yield return null;

            flap.Open();
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(flap.IsOpen);
            Assert.Less(flap.transform.up.y, -0.9f, "Rabat retourné à plat");
            Assert.IsTrue(socket.activeSelf, "Emplacement d'épingle visible une fois le rabat ouvert");
        }

        [UnityTest]
        public IEnumerator Rabat_LePliDePeauApparaitQuandLeRabatEstPresqueCouche()
        {
            // Itération 68 de la grenouille : le pli entre le flanc et le rabat n'apparaît plus d'un coup à la fin.
            scene = new TestScene("rabats");
            var flap = scene.Create("Rabat").AddComponent<FlapOpener>();
            flap.duration = 0.5f;
            flap.openAngle = 168f;
            GameObject pli = scene.Create("Pli_Rabat");
            pli.SetActive(false);
            flap.activateNearEnd = new[] { pli };
            yield return null;

            flap.Open();
            bool avantLaFin = false, tropTot = false;
            float debut = Time.time;
            while (!flap.IsOpen && Time.time - debut < 3f)
            {
                if (pli.activeSelf)
                {
                    avantLaFin = true;
                    if (Quaternion.Angle(Quaternion.identity, flap.transform.localRotation) < 120f) tropTot = true;
                }
                yield return null;
            }
            Assert.IsTrue(flap.IsOpen);
            Assert.IsTrue(pli.activeSelf, "Pli visible rabat ouvert");
            Assert.IsTrue(avantLaFin, "Pli déjà visible pendant la fin de l'ouverture");
            Assert.IsFalse(tropTot, "Pas de pli tant que le rabat est encore loin de la planche");
        }

        // --- Rabats ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Rabat_SOuvre_TourneEtCompte()
        {
            scene = new TestScene("rabats");
            var counter = scene.Create("Compteur").AddComponent<CounterStep>();
            counter.StepId = "rabats";
            counter.Target = 1;
            var flap = scene.Create("Rabat").AddComponent<FlapOpener>();
            flap.counter = counter;
            flap.duration = 0.1f;
            flap.openAngle = 90f;
            yield return null;

            flap.Open();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(flap.IsOpen);
            Assert.AreEqual(90f, Quaternion.Angle(Quaternion.identity, flap.transform.localRotation), 0.5f);
            Assert.IsTrue(scene.ScenarioFinished);
        }

        [UnityTest]
        public IEnumerator Rabat_AuMauvaisMoment_EstUneErreur()
        {
            scene = new TestScene("incision", "rabats");
            var flap = scene.Create("Rabat").AddComponent<FlapOpener>();
            yield return null;

            flap.Open();
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(flap.IsOpen);
            Assert.AreEqual(1, scene.Mistakes.Count);
        }

        // --- Organes -----------------------------------------------------------------------

        private OrganInfo Organ(string name)
        {
            var info = scene.Create(name).AddComponent<OrganInfo>();
            info.organName = name;
            return info;
        }

        [UnityTest]
        public IEnumerator Organes_LesDoublonsComptentUneFois_EtLEtapeSeValideALaFin()
        {
            scene = new TestScene("identifier");
            var step = scene.Create("Identification").AddComponent<OrganIdentificationStep>();
            step.RequiredOrgans.Clear();
            step.RequiredOrgans.AddRange(new[] { "Cœur", "Poumons" });

            OrganInfo coeur = Organ("Cœur");
            OrganInfo poumonG = Organ("Poumons");
            OrganInfo poumonD = Organ("Poumons");
            yield return null;

            poumonG.Identify();
            poumonD.Identify();
            Assert.AreEqual(1, step.FoundCount);
            Assert.IsFalse(scene.ScenarioFinished);
            coeur.Identify();
            Assert.IsTrue(scene.ScenarioFinished);
        }

        [UnityTest]
        public IEnumerator Organes_EnBleuTantQuIlsNeSontPasIdentifies()
        {
            scene = new TestScene("avant", "identifier");
            var step = scene.Create("Identification").AddComponent<OrganIdentificationStep>();
            step.RequiredOrgans.Clear();
            step.RequiredOrgans.AddRange(new[] { "Cœur", "Poumons" });
            OrganInfo coeur = Organ("Cœur");
            OrganInfo poumonG = Organ("Poumons");
            OrganInfo poumonD = Organ("Poumons");
            yield return null;

            Assert.IsFalse(coeur.AIdentifier, "Pas de bleu avant l'étape d'identification");
            scene.Scenario.TryCompleteStep("avant");
            Assert.IsTrue(coeur.AIdentifier && poumonG.AIdentifier && poumonD.AIdentifier, "Tous en bleu au début de l'étape");

            poumonG.Identify();
            Assert.IsFalse(poumonG.AIdentifier || poumonD.AIdentifier, "Les deux poumons reprennent leur couleur");
            Assert.IsTrue(coeur.AIdentifier, "Le cœur reste bleu");
            coeur.Identify();
            Assert.IsFalse(coeur.AIdentifier);
        }

        [UnityTest]
        public IEnumerator Organe_Survol_AfficheSaFiche()
        {
            scene = new TestScene("identifier");
            var info = scene.Create("Foie").AddComponent<OrganInfo>();
            info.organName = "Foie";
            string shown = null;
            GameEvents.InfoShown += (title, body) => shown = title;
            yield return null;

            info.SetHover(true);
            Assert.AreEqual("Foie", shown);
            Assert.IsTrue(info.IsHighlighted);
        }

        // --- Gants -------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Gants_EtapeValideeALaSaisie_EtGantsCaches()
        {
            scene = new TestScene("gants", "epingler");
            GameObject gloves = scene.Create("Gants");
            var action = gloves.AddComponent<StepAction>();
            action.StepId = "gants";
            var swap = scene.Create("Swap").AddComponent<GloveSwap>();
            swap.glovesOnTable = gloves;
            swap.handRenderers = new Renderer[0];
            yield return null;
            scene.Scenario.Steps[0].onComplete.AddListener(swap.Apply);

            action.Validate();
            Assert.AreEqual("epingler", scene.Scenario.CurrentStep.id);
            Assert.IsTrue(swap.Applied);
            Assert.IsFalse(gloves.activeSelf);
        }
    }
}
