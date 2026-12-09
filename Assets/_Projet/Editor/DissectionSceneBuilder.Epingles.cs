using Projet.Interactions;
using UnityEngine;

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
            float half = PinLength * 0.5f;
            const float tipLength = 0.006f;
            // Tige (le cylindre Unity fait 2 m de haut à l'échelle 1)
            NoCollider(Prim(PrimitiveType.Cylinder, "Tige", pin.transform, new Vector3(0f, tipLength * 0.5f, 0f),
                new Vector3(PinShaftDiameter, (PinLength - tipLength) * 0.5f, PinShaftDiameter), steel, local: true));
            // Pointe : plus fine, au bout
            NoCollider(Prim(PrimitiveType.Cylinder, "Pointe", pin.transform, new Vector3(0f, -half + tipLength * 0.5f, 0f),
                new Vector3(PinShaftDiameter * 0.45f, tipLength * 0.5f, PinShaftDiameter * 0.45f), steel, local: true));
            // Tête ronde
            NoCollider(Prim(PrimitiveType.Sphere, "Tete", pin.transform, new Vector3(0f, half, 0f), Vector3.one * PinHeadDiameter, head, local: true));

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
