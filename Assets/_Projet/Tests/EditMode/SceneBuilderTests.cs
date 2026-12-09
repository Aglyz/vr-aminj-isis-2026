using System.Linq;
using NUnit.Framework;
using Projet.Core;
using Projet.EditorTools;
using Projet.Interactions;
using Projet.Pedagogie;
using UnityEngine;

namespace Projet.Tests
{
    public class SceneBuilderTests
    {
        [Test]
        public void LaSceneGenereeContientToutesLesPieces()
        {
            DissectionSceneBuilder.Build(false);

            var scenario = Object.FindAnyObjectByType<ScenarioManager>();
            Assert.IsNotNull(scenario, "ScenarioManager manquant");
            CollectionAssert.AreEqual(new[] { "tuto-bouton", "tuto-saisir", "gants", "epingler", "incision-peau", "rabats", "epingler-peau", "identifier", "ranger" },
                scenario.Steps.ConvertAll(s => s.id));

            Assert.AreEqual(6, Object.FindObjectsByType<IncisionCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Points d'incision");
            Assert.AreEqual(6 + OrganesProfonds.Organes.Length, Object.FindObjectsByType<OrganInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Organes (6 principaux + organes profonds)");
            Assert.AreEqual(6, Object.FindObjectsByType<PinSocket>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Emplacements d'épingles (4 pattes + 2 rabats)");
            Assert.AreEqual(6, Object.FindObjectsByType<Pin>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Épingles");
            foreach (var flap in Object.FindObjectsByType<FlapOpener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Assert.Greater(Mathf.Abs(flap.openAngle), 150f, "Rabat rabattu à plat sur la planche, pas à la verticale");
                Assert.Less(flap.transform.localPosition.y, 0.01f, "Charnière au ras de la planche (sinon le rabat retourné reste en l'air)");
                // Une fois ouvert, toute la peau est couchée entre la planche et 2 cm au-dessus
                Quaternion closed = flap.transform.localRotation;
                flap.transform.localRotation = closed * Quaternion.AngleAxis(flap.openAngle, flap.axis);
                // (sommets du maillage : le modèle ouvert est inactif, Renderer.bounds serait vide)
                MeshFilter skinMesh = flap.GetComponentInChildren<MeshFilter>(true);
                float minY = float.MaxValue, maxY = float.MinValue;
                foreach (Vector3 v in skinMesh.sharedMesh.vertices)
                {
                    float y = skinMesh.transform.TransformPoint(v).y;
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                }
                float board = flap.transform.parent.position.y - 0.005f;
                Assert.Less(maxY - board, 0.03f, $"{flap.name} : rabat couché sur la planche");
                Assert.Greater(minY - board, -0.01f, $"{flap.name} : rabat pas enfoncé dans la planche");
                flap.transform.localRotation = closed;
                Assert.AreEqual(1, flap.activateWhenOpen.Length, "Un emplacement d'épingle par rabat");
                Assert.AreEqual(1, flap.activateNearEnd.Length, "Un pli de peau par rabat (itérations 61 et 68)");
                Assert.IsFalse(flap.activateNearEnd[0].activeSelf, "Pli de peau caché tant que le rabat est fermé");
                Assert.IsFalse(flap.activateWhenOpen[0].activeSelf, "Emplacement caché tant que le rabat est fermé");
                Assert.AreEqual("epingler-peau", flap.activateWhenOpen[0].GetComponent<PinSocket>().counter.StepId);
            }
            Assert.AreEqual(2, Object.FindObjectsByType<FlapOpener>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Rabats");
            Assert.IsNotNull(Object.FindAnyObjectByType<ScalpelTip>(), "Pointe du scalpel");

            Assert.IsTrue(scenario.Steps[0].isTutorial && scenario.Steps[1].isTutorial, "Les 2 premières étapes sont le tutoriel");
            Assert.IsFalse(scenario.Steps[2].isTutorial, "La dissection n'est pas du tutoriel");
            Assert.AreEqual(70, scenario.MaxScore, "7 étapes notées x 10 points");

            // Les gants ne disparaissent qu'à la fin de l'étape « gants », jamais pendant le tutoriel
            foreach (var step in scenario.Steps)
                Assert.AreEqual(step.id == "gants" ? 1 : 0, step.onComplete.GetPersistentEventCount(),
                    $"Étape {step.id} : seule l'étape « gants » enfile les gants");
            Assert.AreEqual("Apply", scenario.Steps.Find(st => st.id == "gants").onComplete.GetPersistentMethodName(0));

            // Hygiène : épingler avant les gants compte comme une erreur
            var pinCounter = Object.FindObjectsByType<CounterStep>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(c => c.StepId == "epingler");
            Assert.IsFalse(string.IsNullOrEmpty(pinCounter.EarlyMistakeMessage), "Épingler avant les gants doit être une erreur");

            // Tenir la grenouille d'une main : saisie uniquement par les zones de prise (tête, pattes arrière)
            var frogGo = GameObject.Find("Grenouille");
            Assert.IsNotNull(frogGo.GetComponent<FrogHolder>(), "Grenouille saisissable d'une main");
            var frogGrab = frogGo.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            Assert.IsNotNull(frogGrab);
            Assert.IsTrue(frogGo.GetComponent<Rigidbody>().isKinematic, "La grenouille ne tombe pas");
            Assert.AreEqual(2, frogGrab.colliders.Count, "Seulement les 2 zones de prise (sinon elle vole la saisie des organes)");
            foreach (var c in frogGrab.colliders)
                Assert.IsTrue(c.isTrigger && (c.name == "Prise_Tete" || c.name == "Prise_Pattes"), c.name);
            Assert.IsFalse(frogGrab.throwOnDetach);
            Assert.IsTrue(frogGrab.useDynamicAttach, "Tenue à l'endroit saisi, sans glisser vers le centre");

            // Test « joueur novice » : seul le cube va dans le cercle, seules les épingles dans les pattes,
            // objets perdus récupérables, sol où se téléporter
            var cubeGrab = GameObject.Find("Coin_Tutoriel/Cube_Entrainement").GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            var circle = GameObject.Find("Coin_Tutoriel/Emplacement_Cube").GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor>();
            var glovesGrab = GameObject.Find("Gants").GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            var scalpelGrab = GameObject.Find("Scalpel").GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            Assert.AreNotEqual(0, circle.interactionLayers.value & cubeGrab.interactionLayers.value, "Le cercle accepte le cube");
            Assert.AreEqual(0, circle.interactionLayers.value & glovesGrab.interactionLayers.value, "Le cercle refuse les gants");
            Assert.AreEqual(0, circle.interactionLayers.value & scalpelGrab.interactionLayers.value, "Le cercle refuse le scalpel");
            var pinGrab = Object.FindObjectsByType<Pin>(FindObjectsInactive.Include, FindObjectsSortMode.None)[0].GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            foreach (var pinSocket in Object.FindObjectsByType<PinSocket>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                int mask = pinSocket.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor>().interactionLayers.value;
                Assert.AreNotEqual(0, mask & pinGrab.interactionLayers.value, "Les pattes acceptent les épingles");
                Assert.AreEqual(0, mask & scalpelGrab.interactionLayers.value, "Les pattes refusent le scalpel");
                Assert.AreEqual(0, mask & cubeGrab.interactionLayers.value, "Les pattes refusent le cube");
            }
            foreach (string tool in new[] { "Scalpel", "Gants", "Pince", "Ciseaux", "Epingle_1" })
            {
                var g = GameObject.Find(tool).GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
                Assert.AreEqual(UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable.MovementType.VelocityTracking, g.movementType, $"{tool} ne traverse pas la table");
                Assert.IsNotNull(g.GetComponent<IgnorerCollisionsGrenouille>(), $"{tool} passe quand même à travers la grenouille");
            }
            foreach (string lost in new[] { "Coin_Tutoriel/Cube_Entrainement", "Gants", "Scalpel" })
                Assert.IsNotNull(GameObject.Find(lost).GetComponent<Reapparition>(), $"{lost} réapparaît s'il est perdu");
            Assert.IsNotNull(GameObject.Find("Sol").GetComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>(), "Sol : zone de téléportation");

            // Organes sous la peau jusqu'à l'ouverture d'un rabat
            var underSkin = GameObject.Find("Grenouille").GetComponent<OrganesSousLaPeau>();
            Assert.IsNotNull(underSkin, "Organes cachés avant l'ouverture");
            Assert.AreEqual(2, underSkin.flaps.Length, "Les deux rabats révèlent les organes");

                        var debugButton = GameObject.Find("Bouton_Debug");
            Assert.IsNotNull(debugButton?.GetComponent<DebugSauterEtapes>(), "Outil de debug présent");
            Assert.AreEqual("incision-peau", debugButton.GetComponent<DebugSauterEtapes>().etapeCible);

                        // Tutoriel, fin de partie, sons
            Assert.IsNotNull(GameObject.Find("Coin_Tutoriel/Bouton_Vert"), "Bouton du tutoriel");
            Assert.IsNotNull(GameObject.Find("Coin_Tutoriel/Cube_Entrainement"), "Cube du tutoriel");
            Assert.IsNotNull(Object.FindAnyObjectByType<ShowWhenFinished>().target, "Bouton Recommencer relié");
            Assert.IsNotNull(Object.FindAnyObjectByType<Projet.Core.MusicPlayer>(), "Musique");
            Assert.IsNotNull(Object.FindAnyObjectByType<Projet.Core.Haptics>(), "Vibrations");
            Assert.IsNotNull(Object.FindAnyObjectByType<PlayerHands>()?.skinMaterial, "Mains virtuelles avec matériau de peau");
            Assert.GreaterOrEqual(Object.FindObjectsByType<StepHighlight>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, 10, "Objets mis en évidence");

            // Salle médicale : 4 murs, table au centre, lampe, instruments
            Assert.IsNotNull(GameObject.Find("Salle_Medicale"), "Salle médicale");
            Assert.AreEqual(4, GameObject.Find("Murs").transform.childCount, "Murs");
            Assert.IsNotNull(GameObject.Find("Table_Dissection"), "Table de dissection");
            Assert.IsNotNull(GameObject.Find("Lampe_Operatoire"), "Lampe opératoire");
            Assert.LessOrEqual(GameObject.Find("Spot_Operatoire").GetComponent<Light>().intensity, 1f, "Spot doux : pas d'auréole blanche autour de la grenouille");
            Assert.IsNotNull(GameObject.Find("Plateau_Instruments"), "Plateau d'instruments");

            // Salle vue par un expert : hygiène, déchets et sécurité à portée de main
            foreach (string item in new[] { "Rince_Oeil", "Extincteur", "Panneau_Sortie", "Trousse_Secours", "Levier_Coude",
                         "Essuie_Mains_Papier", "Armoire_Securite_Ventilee", "Affiche_Consignes", "Poster_Anatomie" })
                Assert.IsNotNull(GameObject.Find(item), item);
            Vector3 frogPos = GameObject.Find("Grenouille").transform.position;
            Assert.Less(Vector3.Distance(GameObject.Find("Collecteur_OPCT").transform.position, frogPos), 0.8f, "Collecteur OPCT sur la table");
            Assert.Less(Vector3.Distance(GameObject.Find("Poubelle_DASRI").transform.position, frogPos), 1.5f, "Poubelle DASRI à portée");
            Assert.AreEqual(6, GameObject.Find("Salle_Medicale/Sol").transform.childCount, "Sol continu (1 objet) + 4 plinthes + tapis, plus de damier");
            foreach (var hood in new[] { "Hotte_Aspiration", "Tube_Aspiration" })
                Assert.IsNull(GameObject.Find(hood).GetComponent<Collider>(), $"{hood} ne doit pas bloquer le rayon des manettes");
            foreach (string tool in new[] { "Scalpel", "Pince", "Ciseaux", "Gants" })
                Assert.IsNotNull(GameObject.Find(tool)?.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(), $"{tool} saisissable");

            var table = GameObject.Find("Table_Dissection/Plateau_Inox").transform.position;
            var frog = GameObject.Find("Grenouille").transform.position;
            Assert.AreEqual(table.x, frog.x, 0.01f, "Grenouille centrée sur la table (x)");
            Assert.AreEqual(table.z, frog.z, 0.01f, "Grenouille centrée sur la table (z)");

            var swap = Object.FindAnyObjectByType<ModelSwap>();
            Assert.IsTrue(swap.closedModel.activeSelf, "Le modèle fermé doit être visible au départ");
            Assert.IsFalse(swap.openModel.activeSelf, "Le modèle ouvert doit être caché au départ");
            Assert.AreEqual(1, Object.FindAnyObjectByType<IncisionPath>(FindObjectsInactive.Include).onCompleted.GetPersistentEventCount(),
                "La fin de l'incision doit ouvrir la grenouille");
        }

        [Test]
        public void ConfortVR_DeplacementEtRotationContinusCoupes()
        {
            var origin = new GameObject("XR Origin");
            try
            {
                var move = new GameObject("Move"); move.transform.SetParent(origin.transform);
                var turn = new GameObject("Turn"); turn.transform.SetParent(origin.transform);
                var left = new GameObject("Left Controller"); left.transform.SetParent(origin.transform);
                var moveProvider = move.AddComponent<FakeDynamicMoveProvider>();
                var smoothTurn = turn.AddComponent<ContinuousTurnProvider>();
                var snapTurn = turn.AddComponent<SnapTurnProvider>();
                var manager = left.AddComponent<ControllerInputActionManager>();
                var jump = move.AddComponent<JumpProvider>();

                int changed = DissectionSceneBuilder.DisableContinuousLocomotion(origin);

                Assert.IsFalse(moveProvider.enabled, "Déplacement continu (classe dérivée) coupé");
                Assert.IsFalse(smoothTurn.enabled, "Rotation continue coupée");
                Assert.IsTrue(snapTurn.enabled, "La rotation par crans reste");
                Assert.IsFalse(manager.SmoothMotion, "Le stick gauche passe en téléportation");
                Assert.IsFalse(manager.SmoothTurn);
                Assert.IsFalse(jump.enabled, "Pas de saut : A ramène l'objet tenu à distance");
                Assert.AreEqual(5, changed);
                Assert.AreEqual(0, DissectionSceneBuilder.DisableContinuousLocomotion(origin), "Deuxième passage : rien à changer");
            }
            finally { Object.DestroyImmediate(origin); }
        }

        // Faux composants nommés comme ceux de XRI / Starter Assets (le générateur les reconnaît par leur nom).
        private class ContinuousMoveProvider : MonoBehaviour { }
        private class FakeDynamicMoveProvider : ContinuousMoveProvider { }
        private class ContinuousTurnProvider : MonoBehaviour { }
        private class SnapTurnProvider : MonoBehaviour { }
        private class JumpProvider : MonoBehaviour { }
        private class ControllerInputActionManager : MonoBehaviour
        {
            [SerializeField] private bool m_SmoothMotionEnabled = true;
            [SerializeField] private bool m_SmoothTurnEnabled = true;
            public bool SmoothMotion => m_SmoothMotionEnabled;
            public bool SmoothTurn => m_SmoothTurnEnabled;
        }
    }
}
