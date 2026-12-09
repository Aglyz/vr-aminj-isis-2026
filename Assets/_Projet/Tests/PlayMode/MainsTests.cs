using System.Collections;
using NUnit.Framework;
using Projet.Core;
using Projet.Interactions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.Tests
{
    /// <summary>Itérations « mains et prise des objets » (docs/ITERATIONS_MAINS.md) : comportement en jeu.</summary>
    public class MainsTests
    {
        private TestScene scene;
        private PlayerHands hands;
        private MainTest main;

        /// <summary>Main de test : serre le bouton de saisie quand on le lui dit.</summary>
        private class MainTest : XRDirectInteractor
        {
            public bool Serre;
            public override bool isSelectActive => Serre;
        }

        [TearDown] public void TearDown() => scene.Dispose();

        /// <summary>Une manette gauche avec un interacteur de saisie, et les mains virtuelles.</summary>
        private IEnumerator CreerRig(bool deuxMains = false, string etape = "gants")
        {
            scene = new TestScene(etape);
            GameObject controller = scene.Create("Left Controller");
            controller.transform.position = new Vector3(0f, -50f, 0f);
            controller.AddComponent<HapticImpulsePlayer>();
            if (deuxMains)
            {
                GameObject right = scene.Create("Right Controller");
                right.transform.position = new Vector3(1f, -50f, 0f);
                right.AddComponent<HapticImpulsePlayer>();
            }
            var interactorGo = new GameObject("Direct Interactor");
            interactorGo.SetActive(false);
            interactorGo.transform.SetParent(controller.transform, false);
            var sphere = interactorGo.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.005f;
            interactorGo.AddComponent<Rigidbody>().isKinematic = true;
            main = interactorGo.AddComponent<MainTest>();
            interactorGo.SetActive(true);
            hands = scene.Create("Mains").AddComponent<PlayerHands>();
            yield return null;
            Assert.AreEqual(deuxMains ? 2 : 1, hands.Hands.Count);
        }

        private XRGrabInteractable CreerObjet(string nom)
        {
            GameObject go = scene.Create(nom);
            go.transform.position = new Vector3(3f, 1f, 0f);
            go.AddComponent<BoxCollider>().size = Vector3.one * 0.05f;
            go.AddComponent<Rigidbody>().isKinematic = true;
            return go.AddComponent<XRGrabInteractable>();
        }

        private void Saisir(XRGrabInteractable objet)
        {
            main.Serre = true;
            main.interactionManager.SelectEnter((IXRSelectInteractor)main, (IXRSelectInteractable)objet);
        }

        private void Lacher(XRGrabInteractable objet)
        {
            main.Serre = false;
            if (main.IsSelecting((IXRSelectInteractable)objet))
                main.interactionManager.SelectExit((IXRSelectInteractor)main, (IXRSelectInteractable)objet);
        }

        // Mains itération 2
        [UnityTest]
        public IEnumerator Mains02_ObjetTenu_LaMainPrendSaPose_PuisSuitLesBoutonsAuLacher()
        {
            yield return CreerRig();
            HandVisual hand = hands.Hands[0];
            XRGrabInteractable scalpel = CreerObjet("Scalpel_Test");
            scalpel.gameObject.AddComponent<PoseDeMain>().Regler(0.7f, 0.25f, 0.55f);

            // Le joueur serre grip et gâchette à fond : sans pose, la main ferait un poing.
            hand.SetInput(1f, 1f);
            Saisir(scalpel);
            yield return null;
            Assert.AreSame(scalpel.GetComponent<PoseDeMain>(), hand.PoseTenue, "La main tient le scalpel");
            hand.SnapToInput();
            Assert.AreEqual(0.7f, hand.GripCurl, 0.01f, "Doigts serrés sur le manche");
            Assert.AreEqual(0.25f, hand.IndexCurl, 0.01f, "Index presque tendu, posé sur la lame");
            Assert.AreEqual(0.55f, hand.ThumbCurl, 0.01f);

            Lacher(scalpel);
            yield return null;
            Assert.IsNull(hand.PoseTenue);
            hand.SnapToInput();
            Assert.AreEqual(1f, hand.IndexCurl, 0.01f, "Après le lâcher, la main suit de nouveau la gâchette");

            // Un objet sans pose ne change rien : la main suit les boutons.
            XRGrabInteractable cube = CreerObjet("Cube_Sans_Pose");
            hand.SetInput(0.3f, 0f);
            Saisir(cube);
            yield return null;
            hand.SnapToInput();
            Assert.IsNull(hand.PoseTenue);
            Assert.AreEqual(0.3f, hand.GripCurl, 0.01f);
            Lacher(cube);
        }

        // Mains itération 3
        [UnityTest]
        public IEnumerator Mains03_PriseEtLacher_FontVibrerLaMainQuiTient()
        {
            yield return CreerRig();
            XRGrabInteractable pince = CreerObjet("Pince_Test");
            Saisir(pince);
            yield return null;
            Assert.AreEqual(1, hands.GrabPulseCount, "Petit tac à la prise");
            Assert.AreEqual(0, hands.ReleasePulseCount);
            Lacher(pince);
            yield return null;
            Assert.AreEqual(1, hands.ReleasePulseCount, "Tic au lâcher");

            // Un bouton (pas un objet à saisir) ne déclenche pas la vibration de prise.
            GameObject bouton = scene.Create("Bouton_Test");
            bouton.AddComponent<BoxCollider>();
            var simple = bouton.AddComponent<XRSimpleInteractable>();
            main.Serre = true;
            main.interactionManager.SelectEnter((IXRSelectInteractor)main, (IXRSelectInteractable)simple);
            yield return null;
            Assert.AreEqual(1, hands.GrabPulseCount);
        }

        [Test]
        public void Mains03_SeuleLaManetteDeLaMainQuiTientVibre()
        {
            scene = new TestScene();
            GameObject gauche = scene.Create("Gauche");
            var player = gauche.AddComponent<HapticImpulsePlayer>();
            var interactor = new GameObject("Interacteur");
            interactor.transform.SetParent(gauche.transform);
            Assert.IsTrue(Projet.Interactions.XRBindings.PulseInteractor(interactor, 0.3f, 0.05f), "Trouve la manette de cette main");
            Assert.IsFalse(Projet.Interactions.XRBindings.PulseInteractor(scene.Create("Sans_Manette"), 0.3f, 0.05f));
            Assert.IsNotNull(player);
        }

        // Mains itération 4
        [UnityTest]
        public IEnumerator Mains04_ChaquePointCoupe_FaitVibrerLaMainQuiTientLeScalpel()
        {
            yield return CreerRig(etape: "incision");

            // Ligne de 2 points
            GameObject ligne = scene.Create("Ligne");
            for (int i = 0; i < 2; i++)
            {
                var point = new GameObject($"Point_{i}");
                point.transform.SetParent(ligne.transform);
                point.transform.localPosition = new Vector3(0, 0, i * 0.1f);
                var sphere = point.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 0.02f;
                point.AddComponent<IncisionCheckpoint>();
            }
            var path = ligne.AddComponent<IncisionPath>();
            path.StepId = "incision";

            // Scalpel tenu (sans suivre la main, pour le déplacer à la main du test), pointe en enfant
            XRGrabInteractable scalpel = CreerObjet("Scalpel_Test");
            scalpel.trackPosition = false;
            scalpel.trackRotation = false;
            var tip = new GameObject("Pointe");
            tip.transform.SetParent(scalpel.transform, false);
            var tipSphere = tip.AddComponent<SphereCollider>();
            tipSphere.isTrigger = true;
            tipSphere.radius = 0.005f;
            tip.AddComponent<ScalpelTip>();
            yield return null;
            Assert.AreEqual("incision", scene.Scenario.CurrentStep.id);

            Saisir(scalpel);
            yield return new WaitForFixedUpdate();
            int avant = RetourHaptique.Compteur;

            scalpel.transform.position = ligne.transform.GetChild(0).position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1, path.NextIndex, "La pointe a coupé le point 0");
            Assert.AreEqual(avant + 1, RetourHaptique.Compteur, "La main qui tient le scalpel sent le point coupé");

            // Repasser sur un point déjà coupé ne vibre plus.
            scalpel.transform.position = new Vector3(3f, 1f, 0f);
            yield return new WaitForFixedUpdate();
            scalpel.transform.position = ligne.transform.GetChild(0).position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(avant + 1, RetourHaptique.Compteur);

            // Outil posé (personne ne le tient) : rien ne vibre.
            Lacher(scalpel);
            yield return null;
            Assert.AreEqual(0, RetourHaptique.Outil(tip, 0.5f, 0.1f));
        }

        // Mains itération 5
        [UnityTest]
        public IEnumerator Mains05_GrenouilleTenue_ResteAPlatPresDeLaPlanche()
        {
            yield return CreerRig(etape: "epingler");
            XRGrabInteractable grenouille = CreerObjet("Grenouille_Test");
            grenouille.movementType = XRBaseInteractable.MovementType.Kinematic;
            grenouille.useDynamicAttach = true;
            var aPlat = grenouille.gameObject.AddComponent<GrenouilleAPlat>();
            Vector3 maison = grenouille.transform.position;
            yield return null;

            // La main est 50 m plus bas et la manette fait une rotation de 90° (poignet tourné) :
            // sans contrainte, la grenouille tomberait sous la table, sur le flanc.
            main.transform.parent.rotation = Quaternion.Euler(30f, 40f, 90f);
            Saisir(grenouille);
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(grenouille.isSelected);
            Transform t = grenouille.transform;
            Assert.Less(Vector3.Angle(t.up, Vector3.up), 1f, "Ventre toujours vers le haut");
            Assert.GreaterOrEqual(t.position.y, maison.y - 0.001f, "Ne passe pas sous la planche");
            Assert.LessOrEqual(Vector3.Distance(new Vector3(t.position.x, 0, t.position.z), new Vector3(maison.x, 0, maison.z)), aPlat.ecartMax + 0.001f, "Reste près de sa place");

            // Contrainte seule : une pose retournée et lointaine revient à plat, à portée.
            Pose p = aPlat.Contraindre(new Pose(maison + new Vector3(1f, 1f, 0f), Quaternion.Euler(180f, 20f, 0f)));
            Assert.Less(Vector3.Angle(p.rotation * Vector3.up, Vector3.up), 1f);
            Assert.AreEqual(maison.y + aPlat.hauteurMax, p.position.y, 0.001f, "Soulevée d'au plus 12 cm");
            Lacher(grenouille);
        }

        // Mains itération 6
        [Test]
        public void Mains06_TenueStable_RelevelaLimiteDeRotation()
        {
            scene = new TestScene();
            GameObject outil = scene.Create("Outil");
            outil.SetActive(false);
            var body = outil.AddComponent<Rigidbody>();
            body.maxAngularVelocity = 7f; // ancienne limite Unity (Unity 6 met déjà 50) : TenueStable la garantit quoi qu'il arrive
            outil.AddComponent<TenueStable>();
            outil.SetActive(true);
            Assert.GreaterOrEqual(body.maxAngularVelocity, 30f, "Le poignet peut tourner vite sans que l'outil traîne");
            Assert.LessOrEqual(body.maxDepenetrationVelocity, 1f, "Un outil enfoncé dans la table ne saute pas");
        }

        // Mains itération 8
        [Test]
        public void Mains08_OrganeDetache_TenuLaOuOnLAttrape_EtSuitLePoignet()
        {
            scene = new TestScene();
            GameObject organe = scene.Create("Foie_Test");
            organe.SetActive(false);
            organe.AddComponent<SphereCollider>();
            var body = organe.AddComponent<Rigidbody>();
            var grab = organe.AddComponent<XRGrabInteractable>();
            var detachable = organe.AddComponent<OrganeDetachable>();
            organe.SetActive(true);

            Assert.IsTrue(grab.useDynamicAttach, "Tenu à l'endroit saisi, pas recentré dans la main");
            Assert.LessOrEqual(grab.attachEaseInTime, 0.06f);
            detachable.Couper();
            Assert.GreaterOrEqual(body.maxAngularVelocity, 30f);
            OrganeDetachable.ClearListeners();
        }

        // Mains itération 9
        [UnityTest]
        public IEnumerator Mains09_Ciseaux_SeFermentAvecLaGachetteDeLaMainQuiTient()
        {
            yield return CreerRig();
            HandVisual hand = hands.Hands[0];
            XRGrabInteractable ciseaux = CreerObjet("Ciseaux_Test");
            ciseaux.gameObject.AddComponent<PoseDeMain>().Regler(0.55f, 0.35f, 0.7f);
            var lameA = new GameObject("Lame_1").transform;
            var lameB = new GameObject("Lame_2").transform;
            lameA.SetParent(ciseaux.transform, false);
            lameB.SetParent(ciseaux.transform, false);
            var articule = ciseaux.gameObject.AddComponent<OutilArticule>();
            articule.brancheA = lameA;
            articule.brancheB = lameB;

            // Posés : ouverts, même si le joueur serre la gâchette en l'air.
            hand.SetInput(0f, 1f);
            articule.Appliquer(articule.FermetureVoulue(), float.PositiveInfinity);
            Assert.AreEqual(0f, articule.Fermeture, 0.01f);

            Saisir(ciseaux);
            yield return null;
            Assert.AreSame(hand, HandVisual.DeLInteracteur(main.gameObject), "Retrouve la main de la manette");
            articule.Appliquer(articule.FermetureVoulue(), float.PositiveInfinity);
            Assert.AreEqual(1f, articule.Fermeture, 0.01f, "Gâchette serrée : lames fermées (malgré la pose de main)");
            Assert.Less(Quaternion.Angle(lameA.localRotation, lameB.localRotation), 2f);

            hand.SetInput(0f, 0f);
            articule.Appliquer(articule.FermetureVoulue(), float.PositiveInfinity);
            Assert.AreEqual(0f, articule.Fermeture, 0.01f);
            Assert.AreEqual(2f * articule.angleOuvert, Quaternion.Angle(lameA.localRotation, lameB.localRotation), 0.5f, "Gâchette relâchée : lames ouvertes");
            Lacher(ciseaux);
        }

        private void FinSurvol(XRGrabInteractable objet)
        {
            // XRI a pu retirer le survol tout seul (objet hors des cibles valides de la main de test).
            if (((IXRHoverInteractor)main).IsHovering((IXRHoverInteractable)objet))
                main.interactionManager.HoverExit((IXRHoverInteractor)main, (IXRHoverInteractable)objet);
        }

        // Mains itération 10
        [UnityTest]
        public IEnumerator Mains10_ObjetAPortee_LaMainLeSentSansRegarder()
        {
            yield return CreerRig();
            Vector3 manette = main.transform.parent.position;

            // Objet à 30 cm (visé au rayon, de loin) : rien.
            XRGrabInteractable loin = CreerObjet("Loin");
            loin.transform.position = manette + new Vector3(0.3f, 0f, 0f);
            main.interactionManager.HoverEnter((IXRHoverInteractor)main, (IXRHoverInteractable)loin);
            yield return null;
            Assert.AreEqual(0, hands.HoverPulseCount, "Pas d'effleurement pour un objet hors de portée");
            FinSurvol(loin);

            // Objet à 5 cm : un effleurement.
            XRGrabInteractable proche = CreerObjet("Proche");
            proche.transform.position = manette + new Vector3(0.05f, 0f, 0f);
            Physics.SyncTransforms();
            main.interactionManager.HoverEnter((IXRHoverInteractor)main, (IXRHoverInteractable)proche);
            yield return null;
            Assert.AreEqual(1, hands.HoverPulseCount, "La main sent l'objet à portée");

            // Tout de suite après, un autre objet proche : pas de bourdonnement continu.
            FinSurvol(proche);
            main.interactionManager.HoverEnter((IXRHoverInteractor)main, (IXRHoverInteractable)proche);
            yield return null;
            Assert.AreEqual(1, hands.HoverPulseCount, "Délai entre deux effleurements");
            FinSurvol(proche);
        }

        /// <summary>Rayon de test (near-far comme celui des Starter Assets) : serre le grip quand on le lui dit.</summary>
        private class RayonTest : NearFarInteractor
        {
            public bool Serre;
            public override bool isSelectActive => Serre;
        }

        // Mains itération 12 (télékinésie à deux boutons)
        [UnityTest]
        public IEnumerator Mains12_GripAuRayon_TenuAuBoutDuRayon_PuisBoutonA_LeRameneDansLaMain()
        {
            yield return CreerRig();
            XRGrabInteractable scalpel = CreerObjet("Scalpel_Test");
            scalpel.movementType = XRBaseInteractable.MovementType.Instantaneous;
            scalpel.attachEaseInTime = 0f;
            scalpel.useDynamicAttach = false;
            var tele = scalpel.gameObject.AddComponent<Telekinesie>();
            Assert.AreEqual(InteractableFarAttachMode.Far, scalpel.farAttachMode, "Saisi au rayon : il reste au bout du rayon");

            GameObject manette = scene.Create("Manette_Rayon");
            manette.transform.position = scalpel.transform.position + new Vector3(0f, 0f, -2f);
            manette.AddComponent<HapticImpulsePlayer>();
            var rayonGo = new GameObject("Rayon");
            rayonGo.SetActive(false);
            rayonGo.transform.SetParent(manette.transform, false);
            var rayon = rayonGo.AddComponent<RayonTest>();
            rayon.handedness = InteractorHandedness.Right;
            rayonGo.SetActive(true);
            yield return null;

            // Grip au rayon : la prise se fait au point visé, à 2 m de la main.
            Vector3 vise = scalpel.transform.position;
            rayon.Serre = true;
            rayon.interactionManager.SelectEnter((IXRSelectInteractor)rayon, (IXRSelectInteractable)scalpel);
            var attache = rayonGo.GetComponent<IInteractionAttachController>();
            Assert.IsNotNull(attache);
            attache.MoveTo(vise);
            yield return null;
            yield return null;
            Assert.IsTrue(rayon.IsSelecting((IXRSelectInteractable)scalpel));
            Assert.Greater(Vector3.Distance(scalpel.transform.position, manette.transform.position), 1.5f, "Tenu à distance, au bout du rayon");
            Assert.AreEqual(0, tele.Attractions, "Le grip seul ne l'attire pas");
            Assert.IsTrue(tele.PeutRamener(rayon));
            Assert.IsFalse(tele.PeutRamener(main), "Une main qui ne le tient pas ne le ramène pas");

            // Second bouton (A à droite) : il revient dans la main, on le voit venir, la main vibre.
            BoutonRetour.Simuler(InteractorHandedness.Right);
            yield return null;
            Assert.IsTrue(tele.EnRetour);
            Assert.AreEqual(1, tele.Attractions);
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(tele.EnRetour);
            Assert.IsFalse(attache.hasOffset, "Plus de décalage : il est dans la main");
            Assert.Less(Vector3.Distance(scalpel.transform.position, manette.transform.position), 0.05f, "Ramené dans la main");
            Assert.IsTrue(rayon.IsSelecting((IXRSelectInteractable)scalpel), "Toujours tenu après le retour");
            Assert.IsFalse(tele.Ramener(rayon), "Déjà dans la main : rien à ramener");

            rayon.Serre = false;
            rayon.interactionManager.SelectExit((IXRSelectInteractor)rayon, (IXRSelectInteractable)scalpel);
        }

        // Mains itération 13
        [Test]
        public void Mains13_OrganeAttache_NeSeRamenePas_OrganeDetache_Attirable()
        {
            scene = new TestScene();
            GameObject organe = scene.Create("Coeur_Test");
            organe.SetActive(false);
            organe.AddComponent<SphereCollider>();
            organe.AddComponent<Rigidbody>();
            var grab = organe.AddComponent<XRGrabInteractable>();
            var detachable = organe.AddComponent<OrganeDetachable>();
            var tele = organe.AddComponent<Telekinesie>();
            organe.SetActive(true);

            Assert.IsFalse(tele.Attirable);
            Assert.AreEqual(InteractableFarAttachMode.Far, grab.farAttachMode, "Attaché : viser l'identifie sans l'arracher");
            var loin = scene.Create("Main_Loin").transform;
            loin.position = organe.transform.position + Vector3.forward;
            tele.PreparerSaisie(loin);
            Assert.IsFalse(tele.SaisieADistance);

            detachable.Couper();
            Assert.IsTrue(tele.Attirable, "Détaché : le bouton A / X peut le ramener");
            Assert.AreEqual(InteractableFarAttachMode.Far, grab.farAttachMode, "Saisi au rayon, il reste au bout du rayon");
            tele.PreparerSaisie(loin);
            Assert.IsTrue(tele.SaisieADistance);
            OrganeDetachable.ClearListeners();
        }

        // Mains itération 14
        [Test]
        public void Mains14_ObjetViseDeLoin_SAllume_PuisSEteint()
        {
            scene = new TestScene();
            XRGrabInteractable pince = CreerObjet("Pince_Test");
            var tele = pince.gameObject.AddComponent<Telekinesie>();
            var loin = scene.Create("Main_Loin").transform;
            loin.position = pince.transform.position + Vector3.forward;
            var proche = scene.Create("Main_Proche").transform;
            proche.position = pince.transform.position + new Vector3(0.1f, 0f, 0f);

            tele.DebutVisee(proche);
            Assert.IsFalse(tele.LueurAllumee, "Visé de près : pas de lueur (on le prend directement)");
            tele.DebutVisee(loin);
            Assert.IsTrue(tele.LueurAllumee, "Visé de loin : il s'allume, on sait ce qu'on va attirer");
            Assert.IsNull(tele.Lueur.GetComponent<Collider>());
            Assert.LessOrEqual(tele.Lueur.intensity, 1f, "Lueur discrète, pas un halo éblouissant");
            Assert.LessOrEqual(tele.Lueur.range, 0.15f, "La lueur reste collée à l'objet");
            tele.FinVisee(loin);
            Assert.IsFalse(tele.LueurAllumee, "Plus visé : la lueur s'éteint");
        }

        // Mains itération 15
        [UnityTest]
        public IEnumerator Mains15_EpinglePlantee_NeSArrachePasADistance()
        {
            yield return CreerRig(etape: "epingler");
            XRGrabInteractable epingle = CreerObjet("Epingle_Test");
            var tele = epingle.gameObject.AddComponent<Telekinesie>();
            GameObject emplacementGo = scene.Create("Emplacement_Test");
            emplacementGo.transform.position = epingle.transform.position;
            emplacementGo.AddComponent<SphereCollider>().isTrigger = true;
            var emplacement = emplacementGo.AddComponent<XRSocketInteractor>();
            yield return null;

            main.interactionManager.SelectEnter((IXRSelectInteractor)emplacement, (IXRSelectInteractable)epingle);
            yield return null;
            Assert.IsTrue(emplacement.IsSelecting((IXRSelectInteractable)epingle), "Épingle plantée");

            Assert.IsFalse(tele.PeutEtrePris(main.transform), "De loin (rayon) : on ne l'arrache pas");
            Assert.IsFalse(((IXRSelectFilter)tele).Process(main, epingle));
            var proche = scene.Create("Main_Proche").transform;
            proche.position = epingle.transform.position + new Vector3(0.05f, 0f, 0f);
            Assert.IsTrue(tele.PeutEtrePris(proche), "À la main, de près : on peut la retirer");
            tele.DebutVisee(main.transform);
            Assert.IsFalse(tele.LueurAllumee, "Pas de lueur sur une épingle plantée");
        }
    }
}
