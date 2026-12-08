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
    public static class DissectionSceneBuilder
    {
        public const string ScenePath = "Assets/_Projet/Scenes/Dissection_Proto.unity";
        private const string MaterialFolder = "Assets/_Projet/Materials/Proto";

        // Facteur d'agrandissement de la grenouille (maquette pédagogique, voir le plan).
        private const float FrogScale = 1f; // les dimensions ci-dessous sont déjà à l'échelle x3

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

            CreateLight();
            CreateXROrigin();
            GameObject floor = Prim(PrimitiveType.Plane, "Sol", null, Vector3.zero, new Vector3(1, 1, 1), Mat("Sol", new Color(0.55f, 0.55f, 0.58f)));
            floor.isStatic = true;

            // --- Managers ---------------------------------------------------------------
            var managers = new GameObject("Managers");
            var scenario = managers.AddComponent<ScenarioManager>();
            var evaluation = managers.AddComponent<EvaluationManager>();
            managers.AddComponent<AudioSource>().playOnAwake = false;
            managers.AddComponent<AudioFeedback>();
            var gloveSwap = managers.AddComponent<GloveSwap>();
            gloveSwap.gloveMaterial = Mat("Gant_Latex", new Color(0.35f, 0.6f, 1f));

            // --- Paillasse ----------------------------------------------------------------
            var room = new GameObject("Salle_TP");
            GameObject table = Prim(PrimitiveType.Cube, "Paillasse", room.transform, new Vector3(0, 0.8f, 0.55f), new Vector3(1.4f, 0.05f, 0.8f), Mat("Paillasse", new Color(0.9f, 0.9f, 0.9f)));
            table.isStatic = true;
            GameObject board = Prim(PrimitiveType.Cube, "Planche", room.transform, new Vector3(0, 0.835f, 0.55f), new Vector3(0.5f, 0.02f, 0.4f), Mat("Liege", new Color(0.75f, 0.6f, 0.4f)));
            board.isStatic = true;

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
            Material dot = Mat("Point_Incision", new Color(0.9f, 0.15f, 0.15f));
            for (int i = 0; i < 6; i++)
            {
                float z = Mathf.Lerp(-0.1f, 0.1f, i / 5f); // du bas (vers le joueur) vers le haut
                GameObject point = Prim(PrimitiveType.Sphere, $"Point_{i + 1}", incisionGo.transform, new Vector3(0, 0.028f, z), Vector3.one * 0.022f, dot, local: true);
                point.GetComponent<Collider>().isTrigger = true;
                point.AddComponent<IncisionCheckpoint>();
            }

            // Modèle ouvert : organes + rabats
            var open = new GameObject("Modele_Ouvert");
            open.transform.SetParent(frog.transform, false);
            NoCollider(Prim(PrimitiveType.Sphere, "Cavite", open.transform, Vector3.zero, new Vector3(0.17f, 0.03f, 0.3f), Mat("Cavite", new Color(0.55f, 0.3f, 0.3f)), local: true));

            Organ(open.transform, "Coeur", "Cœur", "Pompe le sang dans tout le corps. Chez la grenouille, il a 3 cavités.", "Système circulatoire",
                new Vector3(0, 0.03f, 0.08f), Vector3.one * 0.035f, new Color(0.8f, 0.1f, 0.15f));
            Organ(open.transform, "Poumon_G", "Poumons", "Échanges de gaz : le sang y prend le dioxygène de l'air.", "Système respiratoire",
                new Vector3(-0.045f, 0.028f, 0.075f), new Vector3(0.04f, 0.022f, 0.055f), new Color(0.95f, 0.6f, 0.65f));
            Organ(open.transform, "Poumon_D", "Poumons", "Échanges de gaz : le sang y prend le dioxygène de l'air.", "Système respiratoire",
                new Vector3(0.045f, 0.028f, 0.075f), new Vector3(0.04f, 0.022f, 0.055f), new Color(0.95f, 0.6f, 0.65f));
            Organ(open.transform, "Foie", "Foie", "Fabrique la bile, stocke des réserves et filtre le sang.", "Système digestif",
                new Vector3(0, 0.034f, 0.025f), new Vector3(0.11f, 0.02f, 0.06f), new Color(0.45f, 0.2f, 0.12f));
            Organ(open.transform, "Estomac", "Estomac", "Commence la digestion des proies avalées.", "Système digestif",
                new Vector3(-0.035f, 0.03f, -0.03f), new Vector3(0.04f, 0.024f, 0.07f), new Color(0.9f, 0.8f, 0.6f));
            Organ(open.transform, "Intestin", "Intestin", "Termine la digestion et absorbe les nutriments.", "Système digestif",
                new Vector3(0.025f, 0.028f, -0.075f), new Vector3(0.08f, 0.02f, 0.07f), new Color(0.95f, 0.85f, 0.45f));

            var flapCounterGo = new GameObject("Compteur_Rabats");
            flapCounterGo.transform.SetParent(open.transform, false);
            var flapCounter = flapCounterGo.AddComponent<CounterStep>();
            flapCounter.StepId = "rabats";
            flapCounter.Target = 2;
            Flap(open.transform, "Rabat_Gauche", -0.085f, 0.0425f, 110f, skin, flapCounter);
            Flap(open.transform, "Rabat_Droit", 0.085f, -0.0425f, -110f, skin, flapCounter);
            open.SetActive(false);

            var swap = frog.AddComponent<ModelSwap>();
            swap.closedModel = closed;
            swap.openModel = open;
            UnityEventTools.AddPersistentListener(incision.onCompleted, swap.Swap);

            // Épingles : 4 emplacements sur les pattes, 4 épingles sur le plateau
            var pinCounter = frog.AddComponent<CounterStep>();
            pinCounter.StepId = "epingler";
            pinCounter.Target = 4;
            for (int i = 0; i < 4; i++)
            {
                var socketGo = new GameObject($"Emplacement_{legNames[i]}");
                socketGo.transform.SetParent(frog.transform, false);
                socketGo.transform.localPosition = legPositions[i] + new Vector3(0, 0.03f, 0);
                var sphere = socketGo.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 0.04f;
                socketGo.AddComponent<XRSocketInteractor>();
                socketGo.AddComponent<PinSocket>().counter = pinCounter;
            }

            Material metal = Mat("Metal", new Color(0.75f, 0.77f, 0.8f));
            for (int i = 0; i < 4; i++)
            {
                GameObject pin = Prim(PrimitiveType.Cylinder, $"Epingle_{i + 1}", null, new Vector3(-0.42f + i * 0.04f, 0.87f, 0.75f), new Vector3(0.012f, 0.035f, 0.012f), metal);
                Grabbable(pin);
                pin.AddComponent<Pin>();
            }

            // Gants
            GameObject gloves = Prim(PrimitiveType.Cube, "Gants", null, new Vector3(-0.42f, 0.85f, 0.45f), new Vector3(0.12f, 0.03f, 0.09f), gloveSwap.gloveMaterial);
            Grabbable(gloves);
            var glovesAction = gloves.AddComponent<StepAction>();
            glovesAction.StepId = "gants";
            glovesAction.ValidateOnSelect = true;
            gloveSwap.glovesOnTable = gloves;

            // Scalpel avec pointe
            var scalpel = new GameObject("Scalpel");
            scalpel.transform.position = new Vector3(0.4f, 0.86f, 0.45f);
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

            // Organes : étape d'identification
            var identification = frog.AddComponent<OrganIdentificationStep>();
            identification.StepId = "identifier";

            // --- Panneau de consignes -------------------------------------------------------
            CreatePanel(evaluation);

            // --- Scénario ----------------------------------------------------------------------
            scenario.Steps.Clear();
            scenario.Steps.Add(Step("gants", "Hygiène", "Mets tes gants : attrape les gants bleus à gauche de la planche.",
                "Les gants bleus sont posés à gauche de la planche."));
            scenario.Steps.Add(Step("epingler", "Fixer la grenouille", "Plante une épingle dans chacune des 4 pattes.",
                "Prends les épingles sur le plateau et pose-les sur les pattes."));
            scenario.Steps.Add(Step("incision-peau", "Incision", "Prends le scalpel et passe sa pointe sur les points rouges, du bas vers le haut.",
                "Suis les points rouges dans l'ordre, en partant du plus proche de toi."));
            scenario.Steps.Add(Step("rabats", "Ouverture", "Écarte les deux rabats de peau : vise-les et appuie sur la gâchette.",
                "Il faut ouvrir les deux rabats, à gauche et à droite."));
            scenario.Steps.Add(Step("identifier", "Anatomie", "Identifie les 5 organes : cœur, poumons, foie, estomac, intestin. Vise chacun et appuie sur la gâchette.",
                "Survole un organe pour lire sa fiche, puis sélectionne-le."));
            UnityEventTools.AddPersistentListener(scenario.Steps[0].onComplete, gloveSwap.Apply);

            if (save)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddToBuildSettings(ScenePath);
            }
            return scene;
        }

        // --- Aides ------------------------------------------------------------------------------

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

        private static void Grabbable(GameObject go)
        {
            var body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            body.mass = 0.1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            go.AddComponent<XRGrabInteractable>();
        }

        private static void Organ(Transform parent, string objectName, string organName, string function, string system, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = Prim(PrimitiveType.Sphere, objectName, parent, position, scale, Mat($"Organe_{objectName}", color), local: true);
            go.AddComponent<XRSimpleInteractable>();
            var info = go.AddComponent<OrganInfo>();
            info.organName = organName;
            info.function = function;
            info.system = system;
        }

        private static void Flap(Transform parent, string name, float pivotX, float childX, float angle, Material skin, CounterStep counter)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(pivotX, 0.048f, 0);
            Prim(PrimitiveType.Cube, "Peau", pivot.transform, new Vector3(childX, 0, 0), new Vector3(0.085f, 0.006f, 0.27f), skin, local: true);
            pivot.AddComponent<XRSimpleInteractable>();
            var opener = pivot.AddComponent<FlapOpener>();
            opener.axis = Vector3.forward;
            opener.openAngle = angle;
            opener.counter = counter;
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

        private static void CreateLight()
        {
            var light = new GameObject("Lumiere", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);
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
