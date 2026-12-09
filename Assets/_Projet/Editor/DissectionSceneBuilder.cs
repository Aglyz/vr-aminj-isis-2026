using System.Collections.Generic;
using System.IO;
using Projet.Core;
using Projet.Interactions;
using Projet.Pedagogie;
using Projet.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.EditorTools
{
    /// <summary>
    /// Menu Unity « Dissection > Créer la scène prototype ».
    /// Génère une scène jouable avec des formes simples (cubes, sphères) à remplacer ensuite
    /// par les vrais modèles 3D : paillasse, grenouille, gants, épingles, scalpel, organes,
    /// panneau de consignes, managers et 5 étapes de scénario déjà branchées.
    /// </summary>
    public static partial class DissectionSceneBuilder
    {
        public const string ScenePath = "Assets/_Projet/Scenes/Dissection_Proto.unity";
        private const string MaterialFolder = "Assets/_Projet/Materials/Proto";

        // Facteur d'agrandissement de la grenouille (maquette pédagogique, voir le plan).
        private const float FrogScale = 1f;

        // Calques d'interaction XRI (bits) : un emplacement n'accepte que les objets de son calque.
        // Les objets gardent aussi « Default » (bit 0) pour rester saisissables à la main.
        public const int LayerDefault = 1 << 0;
        public const int LayerTutorial = 1 << 1;   // cube d'entraînement <-> cercle vert
        public const int LayerPin = 1 << 2;        // épingles <-> emplacements des pattes
        public const int LayerTeleport = 1 << 31;  // calque « Teleport » réservé par XRI 3 // les dimensions ci-dessous sont déjà à l'échelle x3

        [MenuItem("Dissection/Créer la scène prototype")]
        public static void CreateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = Build(true);
            Debug.Log($"[Dissection] Scène créée : {scene.path}. Appuie sur Play (avec le casque ou le XR Device Simulator).");
        }

        /// <summary>Ligne de commande : Unity -batchmode -quit -executeMethod Projet.EditorTools.DissectionSceneBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            Scene scene = Build(true);
            Debug.Log($"[Dissection] Scène générée en ligne de commande : {scene.path}");
        }

        /// <summary>Construit la scène. save = false pour les tests automatiques.</summary>
        public static Scene Build(bool save)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateXROrigin();
            CreateMedicalRoom();
            AddTeleportFloor();

            // --- Managers ---------------------------------------------------------------
            var managers = new GameObject("Managers");
            var scenario = managers.AddComponent<ScenarioManager>();
            var evaluation = managers.AddComponent<EvaluationManager>();
            managers.AddComponent<ExportResultats>().evaluation = evaluation; // resultats.csv pour le professeur
            managers.AddComponent<AideAutomatique>(); // aide affichée seule après 20 s sans progrès
            managers.AddComponent<AudioSource>().playOnAwake = false;
            managers.AddComponent<AudioFeedback>();
            managers.AddComponent<Haptics>();
            var music = new GameObject("Musique", typeof(AudioSource));
            music.AddComponent<MusicPlayer>();
            var gloveSwap = managers.AddComponent<GloveSwap>();
            // Mains virtuelles à la place des manettes (les gants changent leur matériau à l'étape Hygiène).
            managers.AddComponent<PlayerHands>().skinMaterial = Mat("Peau_Main", new Color(0.88f, 0.72f, 0.6f));
            gloveSwap.gloveMaterial = Mat("Gant_Latex", new Color(0.35f, 0.6f, 1f));

            // --- Table de dissection au centre de la salle -------------------------------------
            CreateDissectionTable();

            // --- Grenouille -----------------------------------------------------------------
            var frog = new GameObject("Grenouille");
            frog.transform.position = new Vector3(0, 0.85f, 0.55f);
            frog.transform.localScale = Vector3.one * FrogScale;
            Material skin = Mat("Peau_Grenouille", new Color(0.35f, 0.6f, 0.25f));

            Vector3[] legPositions =
            {
                new Vector3(-0.12f, 0.005f, -0.13f), new Vector3(0.12f, 0.005f, -0.13f),
                new Vector3(-0.1f, 0.005f, 0.12f), new Vector3(0.1f, 0.005f, 0.12f),
            };
            string[] legNames = { "Patte_ArriereG", "Patte_ArriereD", "Patte_AvantG", "Patte_AvantD" };
            for (int i = 0; i < 4; i++)
                NoCollider(Prim(PrimitiveType.Sphere, legNames[i], frog.transform, legPositions[i], new Vector3(0.09f, 0.025f, 0.05f), skin, local: true));

            // Modèle fermé + ligne d'incision
            var closed = new GameObject("Modele_Ferme");
            closed.transform.SetParent(frog.transform, false);
            NoCollider(Prim(PrimitiveType.Sphere, "Corps", closed.transform, Vector3.zero, new Vector3(0.17f, 0.05f, 0.3f), skin, local: true));

            var incisionGo = new GameObject("Ligne_Incision");
            incisionGo.transform.SetParent(closed.transform, false);
            var incision = incisionGo.AddComponent<IncisionPath>();
            // Jaune → bleu (lisible par les daltoniens, contrairement à rouge → vert), et le point validé rétrécit.
            Material dot = Mat("Point_Incision_Jaune", IncisionCheckpoint.TodoColor);
            for (int i = 0; i < 6; i++)
            {
                float z = Mathf.Lerp(-0.1f, 0.1f, i / 5f); // du bas (vers le joueur) vers le haut
                GameObject point = Prim(PrimitiveType.Sphere, $"Point_{i + 1}", incisionGo.transform, new Vector3(0, 0.028f, z), Vector3.one * 0.022f, dot, local: true);
                point.GetComponent<Collider>().isTrigger = true;
                point.AddComponent<IncisionCheckpoint>();
            }

            // Veine abdominale sous la ligne médiane : lame trop enfoncée = erreur (sous la peau, donc invisible).
            var vein = new GameObject("Veine_Abdominale");
            vein.transform.SetParent(closed.transform, false);
            vein.transform.localPosition = new Vector3(0f, 0.005f, 0f);
            var veinBox = vein.AddComponent<BoxCollider>();
            veinBox.isTrigger = true;
            veinBox.size = new Vector3(0.012f, 0.006f, 0.18f);
            vein.AddComponent<VeineAbdominale>();

            // Modèle ouvert : organes + rabats
            var open = new GameObject("Modele_Ouvert");
            open.transform.SetParent(frog.transform, false);
            NoCollider(Prim(PrimitiveType.Sphere, "Cavite", open.transform, Vector3.zero, new Vector3(0.17f, 0.03f, 0.3f), Mat("Cavite", new Color(0.55f, 0.3f, 0.3f)), local: true));

            Organ(open.transform, "Coeur", "Cœur", "Pompe le sang dans tout le corps. Chez la grenouille, il a 3 cavités.", "Système circulatoire",
                new Vector3(0, 0.03f, 0.08f), Vector3.one * 0.035f, new Color(0.8f, 0.1f, 0.15f));
            Organ(open.transform, "Poumon_G", "Poumons", "Échanges de gaz : le sang y prend le dioxygène de l'air. La grenouille respire aussi par sa peau, qui doit rester humide.", "Système respiratoire",
                new Vector3(-0.045f, 0.028f, 0.075f), new Vector3(0.04f, 0.022f, 0.055f), new Color(0.95f, 0.6f, 0.65f));
            Organ(open.transform, "Poumon_D", "Poumons", "Échanges de gaz : le sang y prend le dioxygène de l'air. La grenouille respire aussi par sa peau, qui doit rester humide.", "Système respiratoire",
                new Vector3(0.045f, 0.028f, 0.075f), new Vector3(0.04f, 0.022f, 0.055f), new Color(0.95f, 0.6f, 0.65f));
            Organ(open.transform, "Foie", "Foie", "Le plus gros organe, en plusieurs lobes. Produit la bile (stockée dans la vésicule biliaire), stocke des réserves et élimine des déchets.", "Système digestif",
                new Vector3(0, 0.034f, 0.025f), new Vector3(0.11f, 0.02f, 0.06f), new Color(0.45f, 0.2f, 0.12f));
            // Grenouille sur le dos, tête vers le fond : son côté gauche est à droite du joueur (+x),
            // donc l'estomac est à droite et l'intestin passe à gauche.
            Organ(open.transform, "Estomac", "Estomac", "Commence la digestion des proies avalées.", "Système digestif",
                new Vector3(0.035f, 0.03f, -0.03f), new Vector3(0.04f, 0.024f, 0.07f), new Color(0.9f, 0.8f, 0.6f));
            Organ(open.transform, "Intestin", "Intestin", "Termine la digestion et absorbe les nutriments. Il aboutit au cloaque, sortie commune des voies digestive, urinaire et reproductrice.", "Système digestif",
                new Vector3(-0.025f, 0.028f, -0.075f), new Vector3(0.08f, 0.02f, 0.07f), new Color(0.95f, 0.85f, 0.45f));

            var flapCounterGo = new GameObject("Compteur_Rabats");
            flapCounterGo.transform.SetParent(open.transform, false);
            var flapCounter = flapCounterGo.AddComponent<CounterStep>();
            flapCounter.StepId = "rabats";
            flapCounter.Target = 2;
            // Rabats rabattus à plat sur la planche puis épinglés, comme en vrai TP (1 épingle au bord de chaque rabat).
            var skinPinCounterGo = new GameObject("Compteur_Epingles_Peau");
            skinPinCounterGo.transform.SetParent(open.transform, false);
            var skinPinCounter = skinPinCounterGo.AddComponent<CounterStep>();
            skinPinCounter.StepId = "epingler-peau";
            skinPinCounter.Target = 2;
            Flap(open.transform, "Rabat_Gauche", -0.085f, 0.0425f, FlapOpenAngle, skin, flapCounter, skinPinCounter);
            Flap(open.transform, "Rabat_Droit", 0.085f, -0.0425f, -FlapOpenAngle, skin, flapCounter, skinPinCounter);
            open.SetActive(false);

            var swap = frog.AddComponent<ModelSwap>();
            swap.closedModel = closed;
            swap.openModel = open;
            UnityEventTools.AddPersistentListener(incision.onCompleted, swap.Swap);
            MakeFrogHoldable(frog);

            // Épingles : 4 emplacements sur les pattes, 4 épingles sur le plateau
            var pinCounter = frog.AddComponent<CounterStep>();
            pinCounter.StepId = "epingler";
            pinCounter.Target = 4;
            pinCounter.EarlyMistakeMessage = "Hygiène d'abord : mets tes gants avant de toucher la grenouille !";
            for (int i = 0; i < 4; i++)
            {
                var socketGo = new GameObject($"Emplacement_{legNames[i]}");
                socketGo.transform.SetParent(frog.transform, false);
                socketGo.transform.localPosition = legPositions[i] + new Vector3(0, 0.03f, 0);
                var sphere = socketGo.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 0.04f;
                socketGo.AddComponent<SocketEpingle>().interactionLayers = LayerPin; // pointe vers la planche obligatoire
                socketGo.AddComponent<PinSocket>().counter = pinCounter;
                // Entre au-dessus de la patte, penchée vers l'extérieur (à l'opposé du centre de la grenouille)
                AddPinAttach(socketGo, legPositions[i] + new Vector3(0f, 0.0125f, 0f), legPositions[i]);
            }

            // --- Instruments sur le plateau, à droite de la grenouille -------------------------
            Material metal = Mat("Metal", new Color(0.75f, 0.77f, 0.8f));
            CreateInstrumentTray(metal);
            CreatePinBox();
            for (int i = 0; i < 6; i++)
            {
                // 4 épingles pour les pattes, puis 2 pour fixer les rabats de peau
                // Épingle à tête couchée dans sa boîte, tête vers le joueur (voir DissectionSceneBuilder.Epingles.cs)
                GameObject pin = CreatePin($"Epingle_{i + 1}", PinBoxSlot(i, 6), Quaternion.Euler(-90f, 0f, 0f));
                Grabbable(pin, LayerDefault | LayerPin);
                pin.AddComponent<Pin>();
                Highlight(pin, "epingler");
                pin.GetComponent<StepHighlight>().stepIds.Add("epingler-peau");
                Examinable(pin, "epingle");
            }

            // Gants, à gauche de la grenouille, devant leur boîte
            // La boîte se prend en main pour être examinée au poste d'observation (les gants, eux, s'enfilent dès qu'on les saisit).
            GameObject gloveBox = Prim(PrimitiveType.Cube, "Boite_Gants", null, new Vector3(-0.45f, 0.885f, 0.7f), new Vector3(0.2f, 0.12f, 0.1f), Mat("Carton_Blanc", new Color(0.95f, 0.95f, 0.97f)));
            Grabbable(gloveBox);
            Examinable(gloveBox, "gants");
            GameObject gloves = Prim(PrimitiveType.Cube, "Gants", null, new Vector3(-0.45f, 0.845f, 0.45f), new Vector3(0.12f, 0.03f, 0.09f), gloveSwap.gloveMaterial);
            Grabbable(gloves);
            Examinable(gloves, "gants");
            var glovesAction = gloves.AddComponent<StepAction>();
            glovesAction.StepId = "gants";
            glovesAction.ValidateOnSelect = true;
            Highlight(gloves, "gants");
            gloveSwap.glovesOnTable = gloves;

            // Scalpel avec pointe
            var scalpel = new GameObject("Scalpel");
            scalpel.transform.position = new Vector3(0.35f, 0.855f, 0.47f);
            Prim(PrimitiveType.Cube, "Manche", scalpel.transform, Vector3.zero, new Vector3(0.015f, 0.015f, 0.12f), Mat("Manche", new Color(0.2f, 0.25f, 0.3f)), local: true);
            Prim(PrimitiveType.Cube, "Lame", scalpel.transform, new Vector3(0, 0, 0.08f), new Vector3(0.004f, 0.015f, 0.04f), metal, local: true);
            var tip = new GameObject("Pointe");
            tip.transform.SetParent(scalpel.transform, false);
            tip.transform.localPosition = new Vector3(0, -0.005f, 0.1f);
            var tipCollider = tip.AddComponent<SphereCollider>();
            tipCollider.isTrigger = true;
            tipCollider.radius = 0.008f;
            tip.AddComponent<ScalpelTip>();
            Grabbable(scalpel);
            PointDePrise(scalpel, new Vector3(0f, 0f, -0.02f)); // manche tenu comme un crayon, lame devant les doigts
            Examinable(scalpel, "scalpel");
            Highlight(scalpel, "incision-peau");
            scalpel.GetComponent<StepHighlight>().stepIds.Add("ranger");
            CreateSharpsDeposit();

            CreateForceps(metal);
            CreateScissors(metal);

            // Vrais modèles 3D (low poly) à la place des formes simples, organes détachables.
            // Appelé après les ciseaux : l'outil leur ajoute une lame coupante.
            GrenouilleModeles.Appliquer(frog);

            // Organes cachés sous la peau jusqu'à l'ouverture d'un rabat (pas de fiche ni de saisie avant).
            var underSkin = frog.AddComponent<OrganesSousLaPeau>();
            underSkin.openModel = open.transform;
            underSkin.flaps = open.GetComponentsInChildren<FlapOpener>(true);

            // Organes : étape d'identification
            var identification = frog.AddComponent<OrganIdentificationStep>();
            identification.StepId = "identifier";

            // --- Coin tutoriel (à gauche du joueur) et bouton Recommencer ----------------------
            CreateTutorialCorner();
            CreateRestartButton();
            AppliquerPosesDeMain();

            // --- Panneau de consignes -------------------------------------------------------
            CreatePanel(evaluation);
            CreateFloatingOrganCard();
            CreateHeightButton();
            CreatePetriBonus(frog.transform.position);
            CreateObservationStation();
            CreateLeftHandedButton(frog.transform.position.x);
            CreateDebugButton();

            // --- Scénario ----------------------------------------------------------------------
            scenario.Steps.Clear();
            ScenarioStep tutoButton = Step("tuto-bouton", "Tutoriel : viser",
                "Bienvenue au labo ! À ta gauche, vise le gros bouton vert avec le rayon de ta manette, puis appuie sur le bouton de saisie (sur le côté, sous le majeur).\n<size=80%>Assis ou gaucher ? Vise les boutons bleus à gauche du panneau : « Ajuster la hauteur » et « Gaucher / Droitier ».</size>",
                "Pointe la manette vers le bouton vert : quand le rayon le touche, serre le bouton de saisie (sous le majeur).");
            tutoButton.isTutorial = true;
            scenario.Steps.Add(tutoButton);
            ScenarioStep tutoGrab = Step("tuto-saisir", "Tutoriel : attraper",
                "Même bouton de saisie, mais de près : attrape le cube orange avec la main, puis pose-le dans le cercle vert.",
                "Approche ta main du cube, serre le bouton de saisie, déplace le cube au-dessus du cercle vert et relâche.");
            tutoGrab.isTutorial = true;
            scenario.Steps.Add(tutoGrab);
            scenario.Steps.Add(Step("gants", "Hygiène", "Mets tes gants : attrape les gants bleus à côté de la grenouille.",
                "Les gants bleus sont posés à côté de la planche, du côté opposé aux instruments."));
            scenario.Steps.Add(Step("epingler", "Fixer la grenouille", "Plante une épingle dans chacune des 4 pattes, tête penchée vers l'extérieur.",
                "Prends une épingle par la tête dans la boîte bleue, pointe vers la planche, et plante-la sur la patte en suivant l'épingle transparente (45° vers l'extérieur)."));
            scenario.Steps.Add(Step("incision-peau", "Incision", "Prends le scalpel sur le plateau et passe sa pointe sur les points jaunes, du bas vers le haut, sans enfoncer la lame : la veine abdominale passe juste dessous. Tu peux tenir la grenouille par la tête de l'autre main.",
                "Suis les points jaunes dans l'ordre, en partant du plus proche de toi, en effleurant la peau."));
            scenario.Steps.Add(Step("rabats", "Ouverture", "Écarte les deux rabats de peau : vise chaque rabat et serre le bouton de saisie.",
                "Il faut ouvrir les deux rabats, à gauche et à droite."));
            scenario.Steps.Add(Step("epingler-peau", "Fixer la peau", "Comme en vrai TP, la peau ouverte se fixe sur la planche : plante une épingle au bord de chaque rabat, penchée vers l'extérieur.",
                "Prends une épingle dans la boîte bleue, pointe vers la planche, et plante-la au bord de chaque rabat en suivant l'épingle transparente."));
            scenario.Steps.Add(Step("identifier", "Anatomie", "Identifie les 5 organes : cœur, poumons, foie, estomac, intestin. Vise chacun et serre le bouton de saisie.",
                "Vise un organe pour lire sa fiche, puis serre le bouton de saisie pour l'identifier."));
            scenario.Steps.Add(Step("ranger", "Rangement", "Dernier geste de sécurité : jette la lame du scalpel dans le collecteur jaune (boîte OPCT, derrière le plateau d'outils).",
                "Le collecteur jaune est derrière le plateau d'outils : glisse la lame du scalpel dans son ouverture."));
            // Messages de réussite propres à chaque étape : ils rappellent ce qui vient d'être appris.
            SetSuccess(scenario, "tuto-bouton", "Bien visé ! Le rayon sert pour les objets loin de toi.");
            SetSuccess(scenario, "tuto-saisir", "Parfait, tu sais attraper. La dissection commence !");
            SetSuccess(scenario, "gants", "Gants enfilés : on se protège avant de toucher l'animal.");
            SetSuccess(scenario, "epingler", "Grenouille bien fixée, ventre vers le haut !");
            SetSuccess(scenario, "incision-peau", "Belle incision : la peau est ouverte le long de la ligne médiane.");
            SetSuccess(scenario, "rabats", "Rabats écartés : les organes sont visibles. Fixe maintenant la peau.");
            SetSuccess(scenario, "epingler-peau", "Peau épinglée : la cavité reste bien ouverte pour observer.");
            SetSuccess(scenario, "identifier", "Les 5 organes sont identifiés ! Dernière étape : ranger.");
            SetSuccess(scenario, "ranger", "Lame jetée dans le collecteur : poste sécurisé, TP terminé !");
            // Les gants s'enfilent à la fin de l'étape « gants » (et pas de la première étape : c'est le tutoriel).
            UnityEventTools.AddPersistentListener(scenario.Steps.Find(st => st.id == "gants").onComplete, gloveSwap.Apply);

            if (save)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddToBuildSettings(ScenePath);
            }
            return scene;
        }

        // --- Aides ------------------------------------------------------------------------------

        private static void SetSuccess(ScenarioManager scenario, string id, string message) =>
            scenario.Steps.Find(st => st.id == id).successMessage = message;

        private static ScenarioStep Step(string id, string title, string instruction, string hint) =>
            new ScenarioStep { id = id, title = title, instruction = instruction, hint = hint, points = 10 };

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool local = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            if (local || parent != null) go.transform.localPosition = position;
            else go.transform.position = position;
            go.transform.localScale = scale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        // Le corps ne bloque pas physiquement le scalpel (évite les tremblements pendant l'incision).
        private static void NoCollider(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
        }

        /// <summary>
        /// Tenir la grenouille d'une main et couper de l'autre : deux zones de prise (tête et pattes arrière),
        /// en dehors de la ligne d'incision et des organes. Seules ces zones déclenchent la saisie de la grenouille.
        /// </summary>
        private static void MakeFrogHoldable(GameObject frog)
        {
            var body = frog.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            var grab = frog.AddComponent<XRGrabInteractable>();
            grab.colliders.Clear();
            string[] names = { "Prise_Tete", "Prise_Pattes" };
            float[] depths = { 0.17f, -0.17f };
            for (int i = 0; i < names.Length; i++)
            {
                float z = depths[i];
                var zone = new GameObject(names[i]);
                zone.transform.SetParent(frog.transform, false);
                zone.transform.localPosition = new Vector3(0f, 0.02f, z);
                var box = zone.AddComponent<BoxCollider>();
                box.isTrigger = true; // ne bloque ni le scalpel ni les épingles
                box.size = new Vector3(0.26f, 0.06f, 0.07f);
                grab.colliders.Add(box);
            }
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.trackPosition = true;
            grab.trackRotation = true;
            grab.throwOnDetach = false;
            grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Far; // visée au rayon : elle ne vole pas vers la main
            grab.useDynamicAttach = true; // reste tenue à l'endroit saisi (sinon elle se cale par son centre dans la main)
            frog.AddComponent<FrogHolder>();
            frog.AddComponent<GrenouilleAPlat>(); // tenue, elle reste à plat près de la planche (ne se retourne pas)
        }

        /// <summary>Objet saisissable indispensable : ne traverse ni la table ni le sol (Velocity Tracking + ContinuousDynamic) et revient à sa place s'il est perdu.</summary>
        private static void Grabbable(GameObject go, int layers = LayerDefault)
        {
            var body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            body.mass = 0.1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.interactionLayers = layers;
            // Déplacé par la physique : un objet tenu bute sur la table au lieu de la traverser.
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.attachEaseInTime = AttacheRapide; // arrive dans la main presque tout de suite (0,15 s : il « glissait » vers la main)
            go.AddComponent<TenueStable>(); // suit les rotations rapides du poignet
            go.AddComponent<RotationAuJoystick>(); // tenu, il tourne au joystick de la main qui le tient
            go.AddComponent<Telekinesie>().MettreAJour(); // grip au rayon : tenu au bout du rayon ; A / X : ramené dans la main
            // Lâcher en douceur : un outil reposé près de la grenouille ne part pas en vol ni ne roule hors de la table.
            grab.throwVelocityScale = ElanAuLacher;
            grab.throwAngularVelocityScale = 0.3f;
            body.angularDamping = 1.5f;
            go.AddComponent<IgnorerCollisionsGrenouille>(); // ... mais pas sur la grenouille (incision, section, épingles)
            go.AddComponent<Reapparition>();
        }

        /// <summary>Le stick passe en téléportation (confort) : le sol de la salle doit être une zone de téléportation.</summary>
        private static void AddTeleportFloor()
        {
            GameObject floor = GameObject.Find("Sol");
            if (floor == null) { Debug.LogWarning("[Dissection] Sol introuvable : pas de zone de téléportation."); return; }
            var area = floor.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>();
            area.interactionLayers = LayerTeleport;
        }

        private static void Organ(Transform parent, string objectName, string organName, string function, string system, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = Prim(PrimitiveType.Sphere, objectName, parent, position, scale, Mat($"Organe_{objectName}", color), local: true);
            go.AddComponent<XRSimpleInteractable>();
            var info = go.AddComponent<OrganInfo>();
            info.organName = organName;
            info.function = function;
            info.system = system;
            Examinable(go, objectName.StartsWith("Poumon") ? "poumons" : objectName.ToLowerInvariant()); // Coeur → coeur
        }

        /// <summary>Fiche détaillée de l'objet au poste d'observation (identifiant d'une fiche de FichesExamen).</summary>
        private static void Examinable(GameObject go, string ficheId) => go.AddComponent<ObjetExaminable>().ficheId = ficheId;

        // Charnière des rabats (repère Grenouille) : bord du ventre, à 11 mm au-dessus de la planche (planche à y = -0,005).
        // Itération 51 : relevée de 6 mm et angle porté à 168° pour que le rabat retourné se couche SUR la planche (il la traversait de 5 mm).
        public const float FlapHingeX = 0.08f, FlapHingeY = 0.006f;
        // Moins de 180° : la peau épouse le ventre bombé, une fois retournée sa corde doit être à l'horizontale.
        public const float FlapOpenAngle = 168f;

        private static void Flap(Transform parent, string name, float pivotX, float childX, float angle, Material skin, CounterStep counter, CounterStep pinCounter)
        {
            // Charnière au bord extérieur de la peau, au ras de la planche : en tournant autour d'elle, le rabat
            // se retourne et se couche sur la planche, à côté de la grenouille (et pas debout en l'air).
            // La peau garde exactement sa place d'avant (les modèles 3D sont calés sur elle).
            float side = Mathf.Sign(pivotX);
            var hinge = new Vector3(side * FlapHingeX, FlapHingeY, 0f);
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = hinge;
            Prim(PrimitiveType.Cube, "Peau", pivot.transform, new Vector3(pivotX + childX - hinge.x, 0.048f - hinge.y, 0), new Vector3(0.085f, 0.006f, 0.27f), skin, local: true);
            pivot.AddComponent<XRSimpleInteractable>();
            var opener = pivot.AddComponent<FlapOpener>();
            opener.axis = Vector3.forward;
            opener.openAngle = angle;
            opener.counter = counter;
            Highlight(pivot, "rabats");

            // Emplacement d'épingle au bord libre du rabat, une fois rabattu sur la planche.
            // Frère du rabat (pas enfant) pour que son collider ne soit pas pris par le XRSimpleInteractable du rabat.
            // Caché jusqu'à l'ouverture : pas d'épingle possible sur la peau encore fermée.
            var socketGo = new GameObject($"Emplacement_{name}");
            socketGo.transform.SetParent(parent, false);
            socketGo.transform.localPosition = hinge + new Vector3(side * 0.06f, 0.015f, 0f); // sur la peau couchée
            var sphere = socketGo.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.035f;
            socketGo.AddComponent<SocketEpingle>().interactionLayers = LayerPin; // pointe vers la planche obligatoire
            socketGo.AddComponent<PinSocket>().counter = pinCounter;
            // Entre dans la peau couchée sur la planche, penchée vers l'extérieur
            AddPinAttach(socketGo, new Vector3(socketGo.transform.localPosition.x, 0.003f, 0f), new Vector3(side, 0f, 0f));
            socketGo.SetActive(false);

            // Pli de peau entre le flanc et le rabat couché (itération 61) : comble le vide entre le bord de la cavité
            // et la charnière. Modèle Pli_G / Pli_D (repère : la charnière), sans collider, visible quand le rabat est presque couché.
            var fold = Prim(PrimitiveType.Cube, $"Pli_{name}", parent, hinge, new Vector3(0.01f, 0.002f, 0.2f), skin, local: true);
            NoCollider(fold);
            fold.SetActive(false);
            opener.activateWhenOpen = new[] { socketGo };
            opener.activateNearEnd = new[] { fold }; // itération 68 : apparaît quand le rabat est presque couché
        }

        private static InstructionPanel CreatePanel(EvaluationManager evaluation)
        {
            var canvasGo = new GameObject("Panneau_Consignes", typeof(RectTransform), typeof(Canvas));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(700, 420);
            rect.position = new Vector3(0, 1.45f, 1.1f);
            rect.localScale = Vector3.one * 0.0015f;

            var background = new GameObject("Fond", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            background.transform.SetParent(canvasGo.transform, false);
            Stretch(background.GetComponent<RectTransform>(), 0, 1);
            background.GetComponent<UnityEngine.UI.Image>().color = new Color(0.08f, 0.1f, 0.14f, 0.92f);

            var panel = canvasGo.AddComponent<InstructionPanel>();
            panel.progressText = Text(canvasGo.transform, "Progression", 0.88f, 1f, 26, TextAlignmentOptions.TopRight);
            panel.titleText = Text(canvasGo.transform, "Titre", 0.75f, 0.92f, 44, TextAlignmentOptions.TopLeft);
            panel.instructionText = Text(canvasGo.transform, "Consigne", 0.38f, 0.75f, 32, TextAlignmentOptions.TopLeft);
            panel.feedbackText = Text(canvasGo.transform, "Retour", 0.02f, 0.36f, 30, TextAlignmentOptions.TopLeft);
            panel.evaluation = evaluation;
            return panel;
        }

        private static TMP_Text Text(Transform parent, string name, float yMin, float yMax, float size, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), yMin, yMax);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.fontSize = size;
            // Le bilan de fin (score, record, étapes à revoir) est plus long qu'une consigne : le texte rétrécit au lieu de déborder.
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Round(size * 0.55f);
            text.alignment = alignment;
            text.color = Color.white;
            text.text = string.Empty;
            return text;
        }

        private static void Stretch(RectTransform rect, float yMin, float yMax)
        {
            rect.anchorMin = new Vector2(0.04f, yMin);
            rect.anchorMax = new Vector2(0.96f, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void CreateDissectionTable()
        {
            var tableRoot = new GameObject("Table_Dissection");
            Transform t = tableRoot.transform;
            Material steel = Mat("Inox", new Color(0.7f, 0.72f, 0.75f));
            Prim(PrimitiveType.Cube, "Plateau_Inox", t, new Vector3(0, 0.8f, RoomCenterZ), new Vector3(1.4f, 0.05f, 0.8f), steel);
            Prim(PrimitiveType.Cube, "Rebord_Avant", t, new Vector3(0, 0.835f, RoomCenterZ - 0.39f), new Vector3(1.4f, 0.02f, 0.02f), steel);
            Prim(PrimitiveType.Cube, "Rebord_Arriere", t, new Vector3(0, 0.835f, RoomCenterZ + 0.39f), new Vector3(1.4f, 0.02f, 0.02f), steel);
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Cylinder, $"Pied_{i + 1}", t, new Vector3(i % 2 == 0 ? -0.62f : 0.62f, 0.39f, RoomCenterZ + (i < 2 ? -0.32f : 0.32f)), new Vector3(0.05f, 0.39f, 0.05f), steel);
            Prim(PrimitiveType.Cube, "Planche_Liege", t, new Vector3(0, 0.835f, RoomCenterZ), new Vector3(0.5f, 0.02f, 0.4f), Mat("Liege", new Color(0.75f, 0.6f, 0.4f)));

            // Lampe opératoire au-dessus de la table
            var lamp = new GameObject("Lampe_Operatoire");
            lamp.transform.SetParent(t, false);
            Prim(PrimitiveType.Cylinder, "Bras", lamp.transform, new Vector3(0, 2.5f, RoomCenterZ), new Vector3(0.04f, 0.5f, 0.04f), steel);
            Prim(PrimitiveType.Cylinder, "Coupole", lamp.transform, new Vector3(0, 1.98f, RoomCenterZ), new Vector3(0.5f, 0.04f, 0.5f), Mat("Blanc_Laque", new Color(0.96f, 0.97f, 0.98f)));
            Prim(PrimitiveType.Cylinder, "Diffuseur", lamp.transform, new Vector3(0, 1.95f, RoomCenterZ), new Vector3(0.4f, 0.01f, 0.4f), MatEmissive("Diffuseur_Lampe", new Color(1f, 0.98f, 0.92f), 2f));
            var spot = new GameObject("Spot_Operatoire", typeof(Light)).GetComponent<Light>();
            spot.transform.SetParent(lamp.transform, false);
            spot.transform.position = new Vector3(0, 1.9f, RoomCenterZ);
            spot.transform.rotation = Quaternion.Euler(90, 0, 0);
            spot.type = LightType.Spot;
            spot.spotAngle = 55f;
            spot.range = 3f;
            spot.intensity = 0.8f; // 1.6 faisait une auréole blanche autour de la grenouille (3 la rendait presque blanche)
            spot.color = new Color(1f, 0.98f, 0.93f);

            foreach (Transform child in tableRoot.GetComponentsInChildren<Transform>()) child.gameObject.isStatic = true;
        }

        private static void CreateInstrumentTray(Material metal)
        {
            var tray = new GameObject("Plateau_Instruments");
            Transform t = tray.transform;
            Prim(PrimitiveType.Cube, "Fond", t, new Vector3(0.45f, 0.83f, RoomCenterZ), new Vector3(0.32f, 0.01f, 0.45f), metal);
            Prim(PrimitiveType.Cube, "Bord_G", t, new Vector3(0.29f, 0.84f, RoomCenterZ), new Vector3(0.01f, 0.025f, 0.45f), metal);
            Prim(PrimitiveType.Cube, "Bord_D", t, new Vector3(0.61f, 0.84f, RoomCenterZ), new Vector3(0.01f, 0.025f, 0.45f), metal);
            Prim(PrimitiveType.Cube, "Bord_Av", t, new Vector3(0.45f, 0.84f, RoomCenterZ - 0.225f), new Vector3(0.32f, 0.025f, 0.01f), metal);
            Prim(PrimitiveType.Cube, "Bord_Ar", t, new Vector3(0.45f, 0.84f, RoomCenterZ + 0.225f), new Vector3(0.32f, 0.025f, 0.01f), metal);
            foreach (Transform child in tray.GetComponentsInChildren<Transform>()) child.gameObject.isStatic = true;
        }

        // Pince à dissection : deux branches en V, saisissable (accessoire, pas d'étape associée pour l'instant)
        private static void CreateForceps(Material metal)
        {
            var forceps = new GameObject("Pince");
            forceps.transform.position = new Vector3(0.46f, 0.85f, 0.5f);
            GameObject a = Prim(PrimitiveType.Cube, "Branche_1", forceps.transform, new Vector3(-0.006f, 0, 0), new Vector3(0.006f, 0.006f, 0.13f), metal, local: true);
            a.transform.localRotation = Quaternion.Euler(0, -3, 0);
            GameObject b = Prim(PrimitiveType.Cube, "Branche_2", forceps.transform, new Vector3(0.006f, 0, 0), new Vector3(0.006f, 0.006f, 0.13f), metal, local: true);
            b.transform.localRotation = Quaternion.Euler(0, 3, 0);
            Grabbable(forceps);
            PointDePrise(forceps, new Vector3(0f, 0f, -0.02f));
            Articuler(forceps, a.transform, b.transform, 3f, 0.3f); // mors qui se rejoignent avec la gâchette
            Examinable(forceps, "pince");
        }

        // Ciseaux : deux lames croisées et deux anneaux, saisissables
        private static void CreateScissors(Material metal)
        {
            var scissors = new GameObject("Ciseaux");
            scissors.transform.position = new Vector3(0.55f, 0.85f, 0.5f);
            GameObject a = Prim(PrimitiveType.Cube, "Lame_1", scissors.transform, new Vector3(0, 0, 0.03f), new Vector3(0.006f, 0.004f, 0.09f), metal, local: true);
            a.transform.localRotation = Quaternion.Euler(0, -8, 0);
            GameObject b = Prim(PrimitiveType.Cube, "Lame_2", scissors.transform, new Vector3(0, 0.004f, 0.03f), new Vector3(0.006f, 0.004f, 0.09f), metal, local: true);
            b.transform.localRotation = Quaternion.Euler(0, 8, 0);
            Material ring = Mat("Anneau_Ciseaux", new Color(0.15f, 0.35f, 0.6f));
            Prim(PrimitiveType.Cylinder, "Anneau_1", scissors.transform, new Vector3(-0.015f, 0, -0.035f), new Vector3(0.025f, 0.004f, 0.025f), ring, local: true);
            Prim(PrimitiveType.Cylinder, "Anneau_2", scissors.transform, new Vector3(0.015f, 0, -0.035f), new Vector3(0.025f, 0.004f, 0.025f), ring, local: true);
            Grabbable(scissors);
            Examinable(scissors, "ciseaux");
            PointDePrise(scissors, new Vector3(0f, 0f, -0.035f)); // doigts dans les anneaux
            Articuler(scissors, a.transform, b.transform, 8f, 0.5f); // lames qui se croisent avec la gâchette
        }

        /// <summary>
        /// Pose de la main pour chaque objet saisissable : (majeur-annulaire-auriculaire, index, pouce), 0 = ouvert, 1 = fermé.
        /// Le scalpel se tient comme un crayon (index tendu sur le dos de la lame), la pince et les épingles en pincée,
        /// les ciseaux par les anneaux, la grenouille main à plat posée dessus, les organes du bout des doigts.
        /// </summary>
        public static readonly Dictionary<string, Vector3> PosesDeMain = new Dictionary<string, Vector3>
        {
            { "Scalpel", new Vector3(0.7f, 0.25f, 0.55f) },
            { "Pince", new Vector3(0.65f, 0.45f, 0.6f) },
            { "Ciseaux", new Vector3(0.55f, 0.35f, 0.7f) },
            { "Epingle", new Vector3(0.85f, 0.6f, 0.75f) },
            { "Gants", new Vector3(0.8f, 0.7f, 0.7f) },
            { "Grenouille", new Vector3(0.4f, 0.3f, 0.35f) },
            { "Organe", new Vector3(0.5f, 0.5f, 0.5f) },
        };

        private static void AppliquerPosesDeMain()
        {
            foreach (XRGrabInteractable grab in Object.FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // Organes : télékinésie aussi, active seulement une fois l'organe détaché.
                if (grab.GetComponent<OrganeDetachable>() != null && grab.GetComponent<Telekinesie>() == null)
                {
                    if (grab.GetComponent<RotationAuJoystick>() == null) grab.gameObject.AddComponent<RotationAuJoystick>();
                    grab.gameObject.AddComponent<Telekinesie>().MettreAJour();
                }
                string cle = grab.GetComponent<OrganeDetachable>() != null ? "Organe"
                    : grab.name.StartsWith("Epingle") ? "Epingle" : grab.name;
                if (!PosesDeMain.TryGetValue(cle, out Vector3 p)) continue;
                var pose = grab.GetComponent<PoseDeMain>();
                if (pose == null) pose = grab.gameObject.AddComponent<PoseDeMain>();
                pose.Regler(p.x, p.y, p.z);
            }
        }

        private static void Articuler(GameObject tool, Transform a, Transform b, float ouvert, float ferme)
        {
            var articule = tool.AddComponent<OutilArticule>();
            articule.brancheA = a;
            articule.brancheB = b;
            articule.angleOuvert = ouvert;
            articule.angleFerme = ferme;
        }

        /// <summary>Part de la vitesse de la main gardée au lâcher (XRI : 1,5, ce qui projetait les outils).</summary>
        public const float ElanAuLacher = 0.6f;

        /// <summary>Temps (s) pour qu'un objet saisi rejoigne la main.</summary>
        public const float AttacheRapide = 0.05f;

        /// <summary>Inclinaison des instruments dans la main (degrés) : pointe un peu vers le bas, comme un crayon.</summary>
        public const float InclinaisonPrise = 15f;

        /// <summary>
        /// Point de prise d'un instrument : la main le tient à cet endroit (manche, anneaux), pointe vers l'avant
        /// et un peu vers le bas, au lieu de le caler par son centre.
        /// </summary>
        private static void PointDePrise(GameObject tool, Vector3 localPosition)
        {
            var attach = new GameObject("Point_Prise").transform;
            attach.SetParent(tool.transform, false);
            attach.localPosition = localPosition;
            attach.localRotation = Quaternion.Euler(-InclinaisonPrise, 0f, 0f);
            tool.GetComponent<XRGrabInteractable>().attachTransform = attach;
        }

        /// <summary>Fiche organe qui flotte au-dessus de l'organe survolé (texte 3D sur un fond sombre).</summary>
        private static void CreateFloatingOrganCard()
        {
            var card = new GameObject("Fiche_Organe_Flottante");
            var fiche = card.AddComponent<FicheOrganeFlottante>();
            var content = new GameObject("Contenu");
            content.transform.SetParent(card.transform, false);
            GameObject background = GameObject.CreatePrimitive(PrimitiveType.Quad);
            background.name = "Fond";
            Object.DestroyImmediate(background.GetComponent<Collider>()); // ne bloque ni rayon ni scalpel
            background.transform.SetParent(content.transform, false);
            background.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            background.transform.localScale = new Vector3(0.3f, 0.12f, 1f);
            background.GetComponent<Renderer>().sharedMaterial = Mat("Fond_Fiche", new Color(0.08f, 0.1f, 0.14f));
            var textGo = new GameObject("Texte", typeof(RectTransform), typeof(TextMeshPro));
            textGo.transform.SetParent(content.transform, false);
            var text = textGo.GetComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = new Vector2(0.28f, 0.11f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.08f;
            text.fontSizeMax = 0.3f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            fiche.text = text;
            fiche.root = content;
        }

        /// <summary>
        /// Étape « ranger » : zone d'ouverture au-dessus du collecteur OPCT jaune de la salle.
        /// Large (plus grande que la fente) pour rester faisable avec une manette.
        /// </summary>
        private static void CreateSharpsDeposit()
        {
            GameObject collector = GameObject.Find("Collecteur_OPCT");
            Vector3 top = collector != null
                ? collector.transform.position + Vector3.up * (collector.transform.lossyScale.y * 0.5f + 0.04f)
                : new Vector3(0.5f, 1f, 0.87f);
            var deposit = new GameObject("Depot_Lame_OPCT");
            deposit.layer = 2; // Ignore Raycast : invisible pour les rayons de la manette
            deposit.transform.position = top;
            var box = deposit.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.16f, 0.1f, 0.15f);
            deposit.AddComponent<DepotCollecteur>().StepId = "ranger";
            if (collector != null)
            {
                Highlight(collector, "ranger");
                collector.GetComponent<StepHighlight>().highlightColor = new Color(0.2f, 0.85f, 1f); // cyan : se voit sur le jaune
            }
        }

        private static void Highlight(GameObject go, string stepId)
        {
            go.AddComponent<StepHighlight>().stepIds.Add(stepId);
        }

        // Petit guéridon à gauche du joueur : un bouton à viser, un cube à poser dans un cercle.
        // Disparaît à la fin du tutoriel.
        private static void CreateTutorialCorner()
        {
            var corner = new GameObject("Coin_Tutoriel");
            corner.transform.position = new Vector3(-0.9f, 0f, 0.35f);
            corner.AddComponent<HideAfterStep>().stepId = "tuto-saisir";
            Material white = Mat("Blanc_Laque", new Color(0.96f, 0.97f, 0.98f));
            Prim(PrimitiveType.Cylinder, "Pied", corner.transform, new Vector3(0, 0.42f, 0), new Vector3(0.06f, 0.42f, 0.06f), white);
            Prim(PrimitiveType.Cube, "Plateau", corner.transform, new Vector3(0, 0.86f, 0), new Vector3(0.5f, 0.03f, 0.5f), white);

            // Bouton à viser
            GameObject button = Prim(PrimitiveType.Cylinder, "Bouton_Vert", corner.transform, new Vector3(-0.1f, 0.9f, 0.12f), new Vector3(0.12f, 0.02f, 0.12f), Mat("Bouton_Vert", new Color(0.2f, 0.75f, 0.3f)));
            button.AddComponent<XRSimpleInteractable>();
            var buttonAction = button.AddComponent<StepAction>();
            buttonAction.StepId = "tuto-bouton";
            buttonAction.ValidateOnSelect = true;
            Highlight(button, "tuto-bouton");

            // Cube à attraper et cercle où le poser (socket)
            GameObject cube = Prim(PrimitiveType.Cube, "Cube_Entrainement", corner.transform, new Vector3(0.12f, 0.91f, 0.12f), Vector3.one * 0.06f, Mat("Cube_Orange", new Color(0.95f, 0.5f, 0.1f))); // orange : à ne pas confondre avec les gants bleus
            Grabbable(cube, LayerDefault | LayerTutorial);
            Highlight(cube, "tuto-saisir");
            GameObject target = Prim(PrimitiveType.Cylinder, "Cercle_Vert", corner.transform, new Vector3(0.05f, 0.877f, -0.12f), new Vector3(0.14f, 0.003f, 0.14f), Mat("Cercle_Vert", new Color(0.3f, 0.9f, 0.4f)));
            NoCollider(target);
            var socketGo = new GameObject("Emplacement_Cube");
            socketGo.transform.SetParent(corner.transform, false);
            socketGo.transform.localPosition = new Vector3(0.05f, 0.92f, -0.12f);
            var sphere = socketGo.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.07f;
            socketGo.AddComponent<XRSocketInteractor>().interactionLayers = LayerTutorial; // seul le cube s'y pose
            var socketAction = socketGo.AddComponent<StepAction>();
            socketAction.StepId = "tuto-saisir";
            socketAction.ValidateOnSelect = true;
        }

        // Bouton Recommencer, à droite du panneau : n'apparaît qu'à la fin du scénario.
        private static void CreateRestartButton()
        {
            var holder = new GameObject("Fin_De_Partie");
            var buttons = new GameObject("Boutons");
            buttons.transform.SetParent(holder.transform, false);
            EndButton(buttons.transform, "Bouton_Recommencer", "Recommencer", new Vector3(0.75f, 1.2f, 1.05f), Mat("Bouton_Orange", new Color(0.95f, 0.55f, 0.15f)), false);
            // Mode examen : rejouer sans tutoriel ni aide visuelle, avec son propre record
            EndButton(buttons.transform, "Bouton_Examen", "Mode examen", new Vector3(0.75f, 1.05f, 1.05f), Mat("Bouton_Examen_Violet", new Color(0.6f, 0.45f, 0.95f)), true);
            holder.AddComponent<ShowWhenFinished>().target = buttons;
        }

        private static void EndButton(Transform parent, string name, string caption, Vector3 position, Material material, bool exam)
        {
            LabeledButton(parent, name, caption, position, material).AddComponent<RestartButton>().examMode = exam;
        }

        /// <summary>Bouton 3D à viser (XR Simple Interactable) avec son texte.</summary>
        private static GameObject LabeledButton(Transform parent, string name, string caption, Vector3 position, Material material)
        {
            var button = new GameObject(name);
            if (parent != null) button.transform.SetParent(parent, false);
            button.transform.position = position;
            Prim(PrimitiveType.Cube, "Plaque", button.transform, Vector3.zero, new Vector3(0.3f, 0.12f, 0.03f), material, local: true);
            button.AddComponent<XRSimpleInteractable>();
            var label = new GameObject("Texte", typeof(RectTransform), typeof(Canvas));
            label.transform.SetParent(button.transform, false);
            label.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = label.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300, 120);
            rect.localPosition = new Vector3(0, 0, -0.02f);
            rect.localScale = Vector3.one * 0.001f;
            var text = Text(label.transform, caption, 0f, 1f, 40, TextAlignmentOptions.Center); // 48 coupait « Recommencer » en deux
            text.text = caption;
            text.color = Color.black;
            return button;
        }

        /// <summary>Défi bonus : boîte de Petri sur la table, derrière la grenouille, où déposer un organe détaché.</summary>
        private static void CreatePetriBonus(Vector3 frogPosition)
        {
            Vector3 position = new Vector3(frogPosition.x, 0.835f, frogPosition.z + 0.3f);
            var dish = new GameObject("Boite_Petri_Bonus");
            dish.transform.position = position;
            Prim(PrimitiveType.Cylinder, "Fond", dish.transform, Vector3.zero, new Vector3(0.12f, 0.004f, 0.12f), Mat("Boite_Petri", new Color(0.85f, 0.9f, 0.92f)), local: true);
            var zone = new GameObject("Zone_Depot");
            zone.layer = 2; // Ignore Raycast
            zone.transform.SetParent(dish.transform, false);
            zone.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            var box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.14f, 0.08f, 0.14f);
            zone.AddComponent<BonusPetri>();
        }

        // Poste d'observation : à l'avant gauche de la table, à portée de main et libre dans les deux modes (droitier / gaucher).
        public static readonly Vector3 ObservationPosition = new Vector3(-0.47f, TableTopY, 0.27f);

        /// <summary>
        /// Poste d'observation : un plateau bleu clair sur la table. Y poser un organe détaché ou un objet du TP
        /// ouvre sa fiche détaillée dans une fenêtre au-dessus du plateau, tournée vers le joueur.
        /// </summary>
        private static void CreateObservationStation()
        {
            var station = new GameObject("Poste_Observation");
            station.transform.position = ObservationPosition;
            GameObject plate = Prim(PrimitiveType.Cube, "Plateau_Observation", station.transform, new Vector3(0f, 0.003f, 0f), new Vector3(0.22f, 0.006f, 0.18f),
                Mat("Plateau_Observation_Bleu", new Color(0.55f, 0.85f, 1f)), local: true); // sans émission : l'émission le rendait vert
            plate.isStatic = true;

            // Petite pancarte derrière le plateau (sans collider)
            GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "Pancarte_Fond";
            Object.DestroyImmediate(sign.GetComponent<Collider>());
            sign.transform.SetParent(station.transform, false);
            sign.transform.localPosition = new Vector3(0f, 0.045f, 0.1f);
            sign.transform.localScale = new Vector3(0.22f, 0.06f, 1f);
            sign.GetComponent<Renderer>().sharedMaterial = Mat("Fond_Fiche", new Color(0.08f, 0.1f, 0.14f));
            TextMeshPro label = Text3D(station.transform, "Pancarte_Texte", new Vector3(0f, 0.045f, 0.098f), new Vector2(0.21f, 0.055f), 0.06f, 0.16f, TextAlignmentOptions.Center);
            label.text = "<b>POSTE D'OBSERVATION</b>\n<size=75%>Pose un organe ou un objet ici</size>";

            // Zone de dépôt au-dessus du plateau
            var zoneGo = new GameObject("Zone_Examen");
            zoneGo.layer = 2; // Ignore Raycast : invisible pour les rayons de la manette
            zoneGo.transform.SetParent(station.transform, false);
            zoneGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            var box = zoneGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.22f, 0.09f, 0.18f);
            var zone = zoneGo.AddComponent<ZoneExamen>();

            // Fenêtre de la fiche, au-dessus et un peu en retrait du plateau
            var window = new GameObject("Fenetre_Examen");
            window.transform.position = ObservationPosition + new Vector3(-0.13f, 0.4f, 0.15f);
            var fenetre = window.AddComponent<FenetreExamen>();
            var content = new GameObject("Contenu");
            content.transform.SetParent(window.transform, false);
            GameObject background = GameObject.CreatePrimitive(PrimitiveType.Quad);
            background.name = "Fond";
            Object.DestroyImmediate(background.GetComponent<Collider>()); // ne bloque ni rayon ni instrument
            background.transform.SetParent(content.transform, false);
            background.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            background.transform.localScale = new Vector3(0.56f, 0.44f, 1f);
            background.GetComponent<Renderer>().sharedMaterial = Mat("Fond_Fiche", new Color(0.08f, 0.1f, 0.14f));
            fenetre.titre = Text3D(content.transform, "Titre", new Vector3(0f, 0.19f, 0f), new Vector2(0.52f, 0.045f), 0.2f, 0.38f, TextAlignmentOptions.Left);
            fenetre.titre.color = new Color(1f, 0.92f, 0.45f);
            fenetre.categorie = Text3D(content.transform, "Categorie", new Vector3(0f, 0.157f, 0f), new Vector2(0.52f, 0.022f), 0.1f, 0.17f, TextAlignmentOptions.Left);
            fenetre.categorie.color = new Color(0.75f, 0.8f, 0.85f);
            fenetre.corps = Text3D(content.transform, "Corps", new Vector3(0f, -0.022f, 0f), new Vector2(0.52f, 0.325f), 0.1f, 0.2f, TextAlignmentOptions.TopLeft);
            fenetre.compteur = Text3D(content.transform, "Compteur", new Vector3(0f, -0.202f, 0f), new Vector2(0.52f, 0.024f), 0.08f, 0.14f, TextAlignmentOptions.Center);
            fenetre.compteur.color = new Color(0.55f, 0.85f, 1f);
            fenetre.root = content;
            zone.fenetre = fenetre;
        }

        /// <summary>Texte 3D (TextMeshPro) qui rétrécit au lieu de déborder.</summary>
        private static TextMeshPro Text3D(Transform parent, string name, Vector3 localPosition, Vector2 size, float minSize, float maxSize, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var text = go.GetComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = minSize;
            text.fontSizeMax = maxSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = string.Empty;
            return text;
        }

        /// <summary>Bouton « Gaucher / Droitier » sous le bouton Hauteur : instruments de l'autre côté de la grenouille.</summary>
        private static void CreateLeftHandedButton(float frogX)
        {
            GameObject button = LabeledButton(null, "Bouton_Gaucher", "Gaucher /\nDroitier", new Vector3(-0.75f, 1.14f, 1.05f),
                Mat("Bouton_Hauteur_Bleu", new Color(0.45f, 0.75f, 1f)));
            var mode = button.AddComponent<ModeGaucher>();
            mode.axeX = frogX;
            foreach (var item in Object.FindObjectsByType<Reapparition>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (item.GetComponentInParent<HideAfterStep>() == null) // pas le cube du tutoriel
                    mode.objets.Add(item.transform);
            GameObject pinBox = GameObject.Find("Boite_Epingles");
            if (pinBox != null) mode.objets.Add(pinBox.transform); // la boîte suit ses épingles
        }

        /// <summary>Outil de debug (bouton rouge sous les boutons de gauche, F1/F2 au clavier) : aller directement à la découpe.</summary>
        private static void CreateDebugButton()
        {
            GameObject button = LabeledButton(null, "Bouton_Debug", "DEBUG :\naller à la découpe", new Vector3(-0.75f, 0.98f, 1.05f),
                Mat("Bouton_Debug_Rouge", new Color(0.95f, 0.3f, 0.3f)));
            button.AddComponent<DebugSauterEtapes>();
        }

        /// <summary>Bouton « Hauteur », toujours disponible à gauche du panneau : jouer assis ou à petite taille.</summary>
        private static void CreateHeightButton()
        {
            GameObject button = LabeledButton(null, "Bouton_Hauteur", "Ajuster\nla hauteur", new Vector3(-0.75f, 1.3f, 1.05f),
                Mat("Bouton_Hauteur_Bleu", new Color(0.45f, 0.75f, 1f)));
            button.AddComponent<RecalibrerHauteur>();
        }

        private static void PointLight(Transform parent, string name, Vector3 position, float intensity, float range)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = position;
            light.type = LightType.Point;
            light.intensity = intensity;
            light.range = range;
            light.color = new Color(1f, 0.98f, 0.95f);
        }

        private static Material MatEmissive(string name, Color color, float intensity)
        {
            Material material = Mat(name, color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return material;
        }

        private static void CreateXROrigin()
        {
            // Cherche le XR Origin du template VR / des Starter Assets de XRI.
            string chosen = null;
            foreach (string guid in AssetDatabase.FindAssets("XR Origin t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("XR Origin (XR Rig)")) { chosen = path; break; }
                if (chosen == null) chosen = path;
            }

            if (chosen == null)
            {
                Debug.LogWarning("[Dissection] Aucun prefab « XR Origin » trouvé. Importe les Starter Assets de XR Interaction Toolkit " +
                                 "(Package Manager > XR Interaction Toolkit > Samples) puis relance le menu. Une caméra simple est ajoutée en attendant.");
                var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cam.tag = "MainCamera";
                cam.transform.position = new Vector3(0, 1.4f, -0.1f);
                cam.transform.rotation = Quaternion.Euler(30, 0, 0);
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chosen);
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            origin.transform.position = Vector3.zero;
            origin.transform.rotation = Quaternion.identity;
            DisableContinuousLocomotion(origin);
        }

        /// <summary>
        /// Confort VR : coupe le déplacement et la rotation continus au stick du XR Origin des Starter Assets.
        /// Restent la téléportation et la rotation par crans. Le saut est coupé aussi : le bouton A sert
        /// à ramener dans la main l'objet tenu à distance (Telekinesie). Par nom de type pour ne pas dépendre des Samples.
        /// Renvoie le nombre de réglages modifiés.
        /// </summary>
        public static int DisableContinuousLocomotion(GameObject origin)
        {
            int changed = 0;
            foreach (MonoBehaviour component in origin.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null) continue;
                if (HasTypeNamed(component.GetType(), "ContinuousMoveProvider") || HasTypeNamed(component.GetType(), "ContinuousTurnProvider")
                    || HasTypeNamed(component.GetType(), "JumpProvider"))
                {
                    if (component.enabled) { component.enabled = false; changed++; }
                }
                else if (HasTypeNamed(component.GetType(), "ControllerInputActionManager"))
                {
                    changed += SetBoolField(component, "m_SmoothMotionEnabled", false);
                    changed += SetBoolField(component, "m_SmoothTurnEnabled", false);
                }
                else continue;
                EditorUtility.SetDirty(component);
                if (PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
            return changed;
        }

        private static bool HasTypeNamed(System.Type type, string name)
        {
            for (; type != null; type = type.BaseType)
                if (type.Name == name) return true;
            return false;
        }

        private static int SetBoolField(object target, string fieldName, bool value)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                System.Reflection.FieldInfo field = type.GetField(fieldName, flags);
                if (field == null || field.FieldType != typeof(bool)) continue;
                if ((bool)field.GetValue(target) == value) return 0;
                field.SetValue(target, value);
                return 1;
            }
            return 0;
        }

        private static Material Mat(string name, Color color)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Projet/Materials")) AssetDatabase.CreateFolder("Assets/_Projet", "Materials");
                AssetDatabase.CreateFolder("Assets/_Projet/Materials", "Proto");
            }

            string path = $"{MaterialFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { color = color, enableInstancing = true };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
