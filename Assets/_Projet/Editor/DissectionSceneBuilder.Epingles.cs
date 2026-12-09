using Projet.Interactions;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Projet.EditorTools
{
    /// <summary>
    /// Épingles de dissection (docs/ITERATIONS_EPINGLES.md) : modèle d'épingle à tête,
    /// boîte d'épingles, emplacements inclinés vers l'extérieur comme en vrai TP.
    /// </summary>
    public static partial class DissectionSceneBuilder
    {
        // Épingle à tête de TP (vraie : ~38 mm, tige 0,6 mm). Un peu agrandie pour rester visible et saisissable en VR.
        public const float PinLength = 0.05f;
        public const float PinShaftDiameter = 0.002f;
        public const float PinHeadDiameter = 0.008f;
        // Zone de prise plus large que la tige : une tige de 2 mm serait impossible à attraper avec une manette.
        public const float PinGrabRadius = 0.006f;

        /// <summary>
        /// Épingle à tête : tige en acier, pointe effilée, tête ronde colorée.
        /// Repère local : y = axe de la tige, la tête vers +y, la pointe vers -y, origine au milieu de la tige.
        /// </summary>
        private static GameObject CreatePin(string name, Vector3 position, Quaternion rotation)
        {
            Material steel = MatMetal("Acier_Epingle", new Color(0.82f, 0.84f, 0.88f), 0.9f);
            Material head = Mat("Tete_Epingle", new Color(0.85f, 0.12f, 0.18f));

            var pin = new GameObject(name);
            pin.transform.SetPositionAndRotation(position, rotation);
            PinVisual(pin.transform, steel, head);

            var capsule = pin.AddComponent<CapsuleCollider>();
            capsule.direction = 1; // axe y
            capsule.radius = PinGrabRadius;
            capsule.height = PinLength + PinHeadDiameter;
            capsule.center = new Vector3(0f, PinHeadDiameter * 0.25f, 0f);
            return pin;
        }

        // Boîte d'épingles sur le plateau d'instruments : les épingles y sont couchées côte à côte, tête vers le joueur.
        public static readonly Vector3 PinBoxCenter = new Vector3(0.415f, 0.837f, 0.70f);
        public static readonly Vector3 PinBoxInnerSize = new Vector3(0.19f, 0.012f, 0.075f);

        /// <summary>Petite boîte ouverte (fond + 4 bords) qui empêche les épingles couchées de rouler.</summary>
        private static GameObject CreatePinBox()
        {
            Material box = Mat("Boite_Epingles", new Color(0.18f, 0.32f, 0.55f));
            var root = new GameObject("Boite_Epingles");
            root.transform.position = PinBoxCenter;
            Vector3 s = PinBoxInnerSize;
            const float wall = 0.004f;
            Prim(PrimitiveType.Cube, "Fond", root.transform, Vector3.zero, new Vector3(s.x + 2 * wall, wall, s.z + 2 * wall), box, local: true);
            float wy = s.y * 0.5f;
            Prim(PrimitiveType.Cube, "Bord_G", root.transform, new Vector3(-(s.x + wall) * 0.5f, wy, 0f), new Vector3(wall, s.y, s.z + 2 * wall), box, local: true);
            Prim(PrimitiveType.Cube, "Bord_D", root.transform, new Vector3((s.x + wall) * 0.5f, wy, 0f), new Vector3(wall, s.y, s.z + 2 * wall), box, local: true);
            Prim(PrimitiveType.Cube, "Bord_Av", root.transform, new Vector3(0f, wy, -(s.z + wall) * 0.5f), new Vector3(s.x, s.y, wall), box, local: true);
            Prim(PrimitiveType.Cube, "Bord_Ar", root.transform, new Vector3(0f, wy, (s.z + wall) * 0.5f), new Vector3(s.x, s.y, wall), box, local: true);
            return root;
        }

        /// <summary>Place de l'épingle i (sur 6) couchée dans la boîte, tête vers le joueur.</summary>
        private static Vector3 PinBoxSlot(int i, int count)
        {
            float spacing = PinBoxInnerSize.x / count;
            float x = PinBoxCenter.x - PinBoxInnerSize.x * 0.5f + spacing * (i + 0.5f);
            return new Vector3(x, PinBoxCenter.y + 0.002f + PinGrabRadius + 0.001f, PinBoxCenter.z);
        }

        // Comme en vrai TP : l'épingle traverse la patte (ou la peau) et se plante dans le liège,
        // inclinée à 45° vers l'extérieur pour que les têtes ne gênent pas les instruments au-dessus du ventre.
        public const float PinTiltDegrees = 45f;
        public const float BoardTopLocalY = -0.005f; // dessus de la planche de liège, repère Grenouille
        public const float PinIntoCork = 0.006f;     // la pointe s'enfonce de 6 mm dans le liège

        /// <summary>
        /// Point d'attache de l'emplacement (là où le socket pose l'épingle) : l'épingle entre en « entry »
        /// (repère du parent de l'emplacement, donc Grenouille) et penche de 45° vers « outward ».
        /// </summary>
        private static Transform AddPinAttach(GameObject socketGo, Vector3 entry, Vector3 outward)
        {
            outward.y = 0f;
            outward.Normalize();
            float tilt = PinTiltDegrees * Mathf.Deg2Rad;
            Vector3 axis = (Vector3.up * Mathf.Cos(tilt) + outward * Mathf.Sin(tilt)).normalized;
            float depth = (entry.y - BoardTopLocalY + PinIntoCork) / Mathf.Cos(tilt); // longueur plantée
            var attach = new GameObject("Attache_Epingle").transform;
            attach.SetParent(socketGo.transform, false);
            attach.localPosition = entry - socketGo.transform.localPosition + axis * (PinLength * 0.5f - depth);
            attach.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
            socketGo.GetComponent<XRSocketInteractor>().attachTransform = attach;
            AddPinGuide(socketGo, attach);
            socketGo.GetComponent<PinSocket>().attach = attach; // geste de plantage (l'épingle s'enfonce)
            return attach;
        }

        /// <summary>Tige, pointe et tête (sans collider) sous « parent », dans le repère de l'épingle.</summary>
        private static void PinVisual(Transform parent, Material steel, Material head)
        {
            float half = PinLength * 0.5f;
            const float tipLength = 0.006f;
            // Tige (le cylindre Unity fait 2 m de haut à l'échelle 1)
            NoCollider(Prim(PrimitiveType.Cylinder, "Tige", parent, new Vector3(0f, tipLength * 0.5f, 0f),
                new Vector3(PinShaftDiameter, (PinLength - tipLength) * 0.5f, PinShaftDiameter), steel, local: true));
            // Pointe : plus fine, au bout
            NoCollider(Prim(PrimitiveType.Cylinder, "Pointe", parent, new Vector3(0f, -half + tipLength * 0.5f, 0f),
                new Vector3(PinShaftDiameter * 0.45f, tipLength * 0.5f, PinShaftDiameter * 0.45f), steel, local: true));
            // Tête ronde
            NoCollider(Prim(PrimitiveType.Sphere, "Tete", parent, new Vector3(0f, half, 0f), Vector3.one * PinHeadDiameter, head, local: true));
        }

        /// <summary>
        /// Épingle fantôme (transparente) posée sur le point d'attache : montre où et avec quel angle planter.
        /// Affichée par PinSocket seulement pendant l'étape, tant que l'emplacement est vide, jamais en examen.
        /// </summary>
        private static void AddPinGuide(GameObject socketGo, Transform attach)
        {
            Material ghost = MatTransparent("Epingle_Fantome", new Color(0.55f, 0.85f, 1f, 0.35f));
            var guide = new GameObject("Guide_Epingle");
            guide.transform.SetParent(attach, false);
            PinVisual(guide.transform, ghost, ghost);
            foreach (Renderer r in guide.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            guide.SetActive(false);
            socketGo.GetComponent<PinSocket>().guide = guide;
        }

        private static Material MatMetal(string name, Color color, float smoothness)
        {
            bool existed = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{name}.mat") != null;
            Material material = Mat(name, color);
            if (existed) return material;
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", smoothness);
            UnityEditor.EditorUtility.SetDirty(material);
            return material;
        }
    }
}
