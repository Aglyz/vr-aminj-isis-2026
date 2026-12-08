using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Projet.EditorTools
{
    /// <summary>
    /// Salle de TP de dissection (décor seulement, aucune logique de jeu) : fichier séparé pour que
    /// le gameplay et la salle évoluent sans se marcher dessus.
    ///
    /// Choix « expert » (hygiène, sécurité, matériel d'une vraie salle de TP de biologie) :
    /// - poste de lavage des mains à commande non manuelle, savon, essuie-mains papier, poubelle à pédale ;
    /// - collecteur à objets piquants/tranchants (OPCT, jaune) et solution hydroalcoolique SUR la table,
    ///   poubelle DASRI jaune à portée de main ;
    /// - rince-œil, extincteur, sortie de secours, trousse de secours, blouses et lunettes à l'entrée ;
    /// - bocaux visibles derrière une vitre, produits (formol) dans une armoire de sécurité ventilée,
    ///   bras d'aspiration au-dessus du poste ;
    /// - sol lisse continu avec plinthes, tapis antifatigue au poste, affiches lisibles en VR.
    ///
    /// Performances Quest : formes simples (cubes, cylindres), tout est statique (static batching),
    /// matériaux partagés, aucune lumière ajoutée, une seule vitre transparente par armoire.
    /// </summary>
    public static partial class DissectionSceneBuilder
    {
        // Pièce de 6 m x 6 m centrée sur la table (x = 0, z = 0.55). Le joueur démarre à l'origine,
        // face à la table (axe +z).
        private const float RoomCenterZ = 0.55f, RoomHalf = 3f, RoomHeight = 3f;

        // Faces intérieures des murs
        private const float WallBackZ = RoomCenterZ + RoomHalf - 0.05f;   // 3.50
        private const float WallEntryZ = RoomCenterZ - RoomHalf + 0.05f;  // -2.40
        private const float WallLeftX = -RoomHalf + 0.05f;                // -2.95
        private const float WallRightX = RoomHalf - 0.05f;                //  2.95

        // Hauteur du dessus de la table de dissection (plateau inox de 5 cm centré à 0.8 m)
        private const float TableTopY = 0.825f;

        private static void CreateMedicalRoom()
        {
            var room = new GameObject("Salle_Medicale");
            Transform r = room.transform;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.62f);

            Material wall = Mat("Mur_Medical", new Color(0.86f, 0.93f, 0.92f));
            Material stripe = Mat("Bande_Bleue", new Color(0.2f, 0.45f, 0.65f));
            Material white = Mat("Blanc_Laque", new Color(0.96f, 0.97f, 0.98f));
            Material steel = Mat("Inox", new Color(0.7f, 0.72f, 0.75f));

            CreateFloorAndCeiling(r, white);

            // Murs + bande bleue (le test attend exactement 4 enfants dans « Murs »)
            var walls = Group(r, "Murs");
            Prim(PrimitiveType.Cube, "Mur_Fond", walls, new Vector3(0, RoomHeight / 2, RoomCenterZ + RoomHalf), new Vector3(6f, RoomHeight, 0.1f), wall);
            Prim(PrimitiveType.Cube, "Mur_Entree", walls, new Vector3(0, RoomHeight / 2, RoomCenterZ - RoomHalf), new Vector3(6f, RoomHeight, 0.1f), wall);
            Prim(PrimitiveType.Cube, "Mur_Gauche", walls, new Vector3(-RoomHalf, RoomHeight / 2, RoomCenterZ), new Vector3(0.1f, RoomHeight, 6f), wall);
            Prim(PrimitiveType.Cube, "Mur_Droit", walls, new Vector3(RoomHalf, RoomHeight / 2, RoomCenterZ), new Vector3(0.1f, RoomHeight, 6f), wall);
            Prim(PrimitiveType.Cube, "Bande_Fond", r, new Vector3(0, 1.1f, WallBackZ - 0.01f), new Vector3(6f, 0.12f, 0.02f), stripe);
            Prim(PrimitiveType.Cube, "Bande_Entree", r, new Vector3(0, 1.1f, WallEntryZ + 0.01f), new Vector3(6f, 0.12f, 0.02f), stripe);
            Prim(PrimitiveType.Cube, "Bande_Gauche", r, new Vector3(WallLeftX + 0.01f, 1.1f, RoomCenterZ), new Vector3(0.02f, 0.12f, 6f), stripe);
            Prim(PrimitiveType.Cube, "Bande_Droite", r, new Vector3(WallRightX - 0.01f, 1.1f, RoomCenterZ), new Vector3(0.02f, 0.12f, 6f), stripe);

            CreateEntrance(r, white, steel);
            CreateWashStation(r, white, steel);
            CreateCabinets(r, white, steel);
            CreateRightWall(r, steel);
            CreateWorkstationSafety(r, steel);
            CreatePosters(r, white);

            // Plafonniers (panneaux lumineux) + éclairage, inchangés
            Material panel = MatEmissive("Plafonnier", new Color(1f, 1f, 0.97f), 1.5f);
            Prim(PrimitiveType.Cube, "Plafonnier_1", r, new Vector3(0, RoomHeight - 0.02f, RoomCenterZ - 1.3f), new Vector3(1.2f, 0.03f, 0.6f), panel);
            Prim(PrimitiveType.Cube, "Plafonnier_2", r, new Vector3(0, RoomHeight - 0.02f, RoomCenterZ + 1.6f), new Vector3(1.2f, 0.03f, 0.6f), panel);
            PointLight(r, "Lumiere_Plafond_1", new Vector3(0, RoomHeight - 0.3f, RoomCenterZ - 1.3f), 1.2f, 7f);
            PointLight(r, "Lumiere_Plafond_2", new Vector3(0, RoomHeight - 0.3f, RoomCenterZ + 1.6f), 1.2f, 7f);

            foreach (Transform child in room.GetComponentsInChildren<Transform>()) child.gameObject.isStatic = true;
        }

        // --- Sol, plafond, ventilation ----------------------------------------------------------

        private static void CreateFloorAndCeiling(Transform r, Material white)
        {
            // Sol de labo : revêtement lisse et continu (nettoyable), remonté en plinthe à gorge.
            // Un seul objet au lieu de 36 dalles.
            var floor = Group(r, "Sol");
            Prim(PrimitiveType.Cube, "Revetement", floor, new Vector3(0, -0.05f, RoomCenterZ), new Vector3(6f, 0.1f, 6f), Mat("Sol_Vinyle", new Color(0.66f, 0.73f, 0.75f)));
            Material skirting = Mat("Plinthe", new Color(0.52f, 0.6f, 0.64f));
            Prim(PrimitiveType.Cube, "Plinthe_Fond", floor, new Vector3(0, 0.05f, WallBackZ - 0.015f), new Vector3(5.9f, 0.1f, 0.03f), skirting);
            Prim(PrimitiveType.Cube, "Plinthe_Entree", floor, new Vector3(0, 0.05f, WallEntryZ + 0.015f), new Vector3(5.9f, 0.1f, 0.03f), skirting);
            Prim(PrimitiveType.Cube, "Plinthe_Gauche", floor, new Vector3(WallLeftX + 0.015f, 0.05f, RoomCenterZ), new Vector3(0.03f, 0.1f, 5.9f), skirting);
            Prim(PrimitiveType.Cube, "Plinthe_Droite", floor, new Vector3(WallRightX - 0.015f, 0.05f, RoomCenterZ), new Vector3(0.03f, 0.1f, 5.9f), skirting);
            // Le groupe « Sol » devient la zone de téléportation : pas de collider sur les plinthes (on ne s'y téléporte pas).
            foreach (string side in new[] { "Fond", "Entree", "Gauche", "Droite" })
                NoCollider(floor.Find($"Plinthe_{side}").gameObject);

            // Tapis antifatigue là où se tient le joueur : confort du poste debout, et repère visuel au sol.
            Prim(PrimitiveType.Cube, "Tapis_Antifatigue", floor, new Vector3(0, 0.006f, -0.05f), new Vector3(0.9f, 0.012f, 0.55f), Mat("Tapis_Noir", new Color(0.18f, 0.2f, 0.23f)));

            Prim(PrimitiveType.Cube, "Plafond", r, new Vector3(0, RoomHeight + 0.05f, RoomCenterZ), new Vector3(6f, 0.1f, 6f), white);
            Material grille = Mat("Grille_Ventilation", new Color(0.55f, 0.58f, 0.6f));
            Prim(PrimitiveType.Cube, "Bouche_Ventilation_1", r, new Vector3(1.6f, RoomHeight - 0.005f, 2.2f), new Vector3(0.5f, 0.01f, 0.5f), grille);
            Prim(PrimitiveType.Cube, "Bouche_Ventilation_2", r, new Vector3(-1.6f, RoomHeight - 0.005f, -1.2f), new Vector3(0.5f, 0.01f, 0.5f), grille);
        }

        // --- Entrée : porte, sortie de secours, extincteur, blouses, lunettes, trousse de secours ---

        private static void CreateEntrance(Transform r, Material white, Material steel)
        {
            var entrance = Group(r, "Entree");
            float z = WallEntryZ;

            Prim(PrimitiveType.Cube, "Porte", entrance, new Vector3(1.6f, 1.05f, z + 0.02f), new Vector3(1f, 2.1f, 0.04f), Mat("Porte", new Color(0.55f, 0.68f, 0.75f)));
            Prim(PrimitiveType.Cube, "Hublot_Porte", entrance, new Vector3(1.6f, 1.55f, z + 0.045f), new Vector3(0.3f, 0.4f, 0.01f), Mat("Vitre", new Color(0.7f, 0.85f, 0.95f)));
            Material frame = Mat("Huisserie", new Color(0.45f, 0.5f, 0.55f));
            Prim(PrimitiveType.Cube, "Huisserie_G", entrance, new Vector3(1.07f, 1.07f, z + 0.025f), new Vector3(0.06f, 2.14f, 0.05f), frame);
            Prim(PrimitiveType.Cube, "Huisserie_D", entrance, new Vector3(2.13f, 1.07f, z + 0.025f), new Vector3(0.06f, 2.14f, 0.05f), frame);
            Prim(PrimitiveType.Cube, "Huisserie_Haut", entrance, new Vector3(1.6f, 2.13f, z + 0.025f), new Vector3(1.12f, 0.06f, 0.05f), frame);
            Prim(PrimitiveType.Cube, "Poignee_Porte", entrance, new Vector3(1.22f, 1.0f, z + 0.06f), new Vector3(0.14f, 0.025f, 0.03f), steel);

            // Bloc « SORTIE » lumineux au-dessus de la porte (émissif, aucune lumière en plus)
            Prim(PrimitiveType.Cube, "Panneau_Sortie", entrance, new Vector3(1.6f, 2.35f, z + 0.015f), new Vector3(0.42f, 0.15f, 0.03f), MatEmissive("Vert_Sortie", new Color(0.1f, 0.65f, 0.3f), 1.2f));
            Label(Board(entrance, "Texte_Sortie", new Vector3(1.6f, 2.35f, z + 0.035f), 180f, new Vector2(420, 150)),
                "SORTIE", Vector2.zero, new Vector2(400, 140), 90, Color.white, FontStyles.Bold);

            // Extincteur (CO2) à droite de la porte, poignée à environ 1,2 m
            Material red = Mat("Rouge_Securite", new Color(0.8f, 0.12f, 0.1f));
            Material black = Mat("Noir_Mat", new Color(0.1f, 0.1f, 0.12f));
            Prim(PrimitiveType.Cube, "Support_Extincteur", entrance, new Vector3(2.6f, 0.95f, z + 0.01f), new Vector3(0.12f, 0.25f, 0.02f), black);
            Prim(PrimitiveType.Cylinder, "Extincteur", entrance, new Vector3(2.6f, 0.8f, z + 0.11f), new Vector3(0.16f, 0.27f, 0.16f), red);
            Prim(PrimitiveType.Cylinder, "Tete_Extincteur", entrance, new Vector3(2.6f, 1.1f, z + 0.11f), new Vector3(0.06f, 0.04f, 0.06f), black);
            Prim(PrimitiveType.Cube, "Poignee_Extincteur", entrance, new Vector3(2.6f, 1.16f, z + 0.13f), new Vector3(0.03f, 0.02f, 0.12f), black);
            Prim(PrimitiveType.Cube, "Panneau_Extincteur", entrance, new Vector3(2.6f, 1.45f, z + 0.005f), new Vector3(0.24f, 0.24f, 0.01f), red);
            Label(Board(entrance, "Texte_Extincteur", new Vector3(2.6f, 1.45f, z + 0.02f), 180f, new Vector2(240, 240)),
                "Extincteur", Vector2.zero, new Vector2(230, 80), 36, Color.white, FontStyles.Bold);

            // Solution hydroalcoolique murale, en sortant
            Prim(PrimitiveType.Cube, "Distributeur_SHA_Mural", entrance, new Vector3(2.3f, 1.2f, z + 0.05f), new Vector3(0.1f, 0.22f, 0.1f), white);
            Prim(PrimitiveType.Cube, "Bouton_SHA_Mural", entrance, new Vector3(2.3f, 1.27f, z + 0.105f), new Vector3(0.06f, 0.05f, 0.01f), Mat("Bleu_SHA", new Color(0.3f, 0.6f, 0.9f)));

            // Patère avec deux blouses (blouse en coton à manches longues, fermée pendant le TP)
            Prim(PrimitiveType.Cube, "Patere", entrance, new Vector3(0.65f, 1.75f, z + 0.02f), new Vector3(0.8f, 0.05f, 0.03f), frame);
            Material coat = Mat("Blouse_Coton", new Color(0.97f, 0.97f, 0.95f));
            foreach (float x in new[] { 0.45f, 0.86f })
            {
                Prim(PrimitiveType.Cylinder, $"Crochet_{x:0.00}", entrance, new Vector3(x, 1.72f, z + 0.05f), new Vector3(0.02f, 0.02f, 0.02f), steel);
                Prim(PrimitiveType.Cube, $"Blouse_{x:0.00}", entrance, new Vector3(x, 1.22f, z + 0.06f), new Vector3(0.34f, 0.9f, 0.05f), coat);
                Prim(PrimitiveType.Cube, $"Manche_G_{x:0.00}", entrance, new Vector3(x - 0.19f, 1.33f, z + 0.06f), new Vector3(0.07f, 0.6f, 0.05f), coat);
                Prim(PrimitiveType.Cube, $"Manche_D_{x:0.00}", entrance, new Vector3(x + 0.19f, 1.33f, z + 0.06f), new Vector3(0.07f, 0.6f, 0.05f), coat);
            }

            // Lunettes de protection sur une tablette
            Prim(PrimitiveType.Cube, "Tablette_Lunettes", entrance, new Vector3(-0.3f, 1.35f, z + 0.08f), new Vector3(0.45f, 0.02f, 0.16f), white);
            Material goggleGlass = MatTransparent("Verre_Lunettes", new Color(0.75f, 0.9f, 1f, 0.45f));
            Material strap = Mat("Elastique_Lunettes", new Color(0.15f, 0.3f, 0.55f));
            foreach (float x in new[] { -0.42f, -0.18f })
            {
                Prim(PrimitiveType.Cube, $"Lunettes_{x:0.00}", entrance, new Vector3(x, 1.395f, z + 0.09f), new Vector3(0.16f, 0.07f, 0.06f), goggleGlass);
                Prim(PrimitiveType.Cube, $"Elastique_{x:0.00}", entrance, new Vector3(x, 1.38f, z + 0.13f), new Vector3(0.16f, 0.015f, 0.01f), strap);
            }

            // Trousse de secours (croix verte, signalétique française)
            Prim(PrimitiveType.Cube, "Trousse_Secours", entrance, new Vector3(-1.0f, 1.5f, z + 0.05f), new Vector3(0.35f, 0.28f, 0.1f), white);
            Material green = Mat("Vert_Secours", new Color(0.1f, 0.6f, 0.3f));
            Prim(PrimitiveType.Cube, "Croix_H", entrance, new Vector3(-1.0f, 1.5f, z + 0.102f), new Vector3(0.13f, 0.04f, 0.005f), green);
            Prim(PrimitiveType.Cube, "Croix_V", entrance, new Vector3(-1.0f, 1.5f, z + 0.102f), new Vector3(0.04f, 0.13f, 0.005f), green);
        }

        // --- Mur gauche : poste de lavage des mains et rince-œil ----------------------------------

        private static void CreateWashStation(Transform r, Material white, Material steel)
        {
            var wash = Group(r, "Poste_Lavage");
            float x = WallLeftX;

            Prim(PrimitiveType.Cube, "Meuble_Evier", wash, new Vector3(x + 0.3f, 0.45f, RoomCenterZ + 0.5f), new Vector3(0.6f, 0.9f, 2.2f), white);
            Prim(PrimitiveType.Cube, "Plan_Travail", wash, new Vector3(x + 0.3f, 0.92f, RoomCenterZ + 0.5f), new Vector3(0.62f, 0.04f, 2.22f), Mat("Plan_Gris", new Color(0.35f, 0.38f, 0.42f)));
            Prim(PrimitiveType.Cube, "Evier", wash, new Vector3(x + 0.33f, 0.942f, RoomCenterZ + 0.9f), new Vector3(0.42f, 0.006f, 0.52f), steel);
            Prim(PrimitiveType.Cube, "Cuve", wash, new Vector3(x + 0.33f, 0.946f, RoomCenterZ + 0.9f), new Vector3(0.36f, 0.004f, 0.46f), Mat("Inox_Sombre", new Color(0.45f, 0.47f, 0.5f)));

            // Robinet à commande au coude : on ne touche pas le robinet avec les mains sales
            float zTap = RoomCenterZ + 0.9f;
            Prim(PrimitiveType.Cylinder, "Robinet", wash, new Vector3(x + 0.07f, 1.05f, zTap), new Vector3(0.03f, 0.12f, 0.03f), steel);
            GameObject spout = Prim(PrimitiveType.Cylinder, "Bec_Robinet", wash, new Vector3(x + 0.17f, 1.16f, zTap), new Vector3(0.025f, 0.1f, 0.025f), steel);
            spout.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Prim(PrimitiveType.Cube, "Levier_Coude", wash, new Vector3(x + 0.07f, 1.12f, zTap + 0.12f), new Vector3(0.02f, 0.015f, 0.24f), steel);

            Prim(PrimitiveType.Cube, "Distributeur_Savon", wash, new Vector3(x + 0.03f, 1.3f, zTap - 0.35f), new Vector3(0.06f, 0.18f, 0.1f), white);
            Prim(PrimitiveType.Cube, "Essuie_Mains_Papier", wash, new Vector3(x + 0.06f, 1.4f, zTap + 0.45f), new Vector3(0.12f, 0.32f, 0.28f), white);
            Prim(PrimitiveType.Cube, "Fente_Essuie_Mains", wash, new Vector3(x + 0.121f, 1.26f, zTap + 0.45f), new Vector3(0.005f, 0.015f, 0.2f), Mat("Noir_Mat", new Color(0.1f, 0.1f, 0.12f)));

            // Poubelle à pédale pour les déchets non souillés (essuie-mains, emballages)
            Material grey = Mat("Gris_Poubelle", new Color(0.45f, 0.48f, 0.5f));
            Prim(PrimitiveType.Cylinder, "Poubelle_Pedale", wash, new Vector3(x + 0.25f, 0.25f, RoomCenterZ + 1.9f), new Vector3(0.3f, 0.25f, 0.3f), grey);
            Prim(PrimitiveType.Cylinder, "Couvercle_Poubelle", wash, new Vector3(x + 0.25f, 0.505f, RoomCenterZ + 1.9f), new Vector3(0.31f, 0.01f, 0.31f), Mat("Gris_Fonce", new Color(0.3f, 0.32f, 0.35f)));
            Prim(PrimitiveType.Cube, "Pedale", wash, new Vector3(x + 0.42f, 0.03f, RoomCenterZ + 1.9f), new Vector3(0.08f, 0.02f, 0.1f), steel);

            // Rince-œil près du point d'eau, signalé en vert
            float zEye = RoomCenterZ - 0.25f;
            Material green = Mat("Vert_Secours", new Color(0.1f, 0.6f, 0.3f));
            Prim(PrimitiveType.Cube, "Rince_Oeil", wash, new Vector3(x + 0.05f, 1.3f, zEye), new Vector3(0.1f, 0.3f, 0.24f), green);
            Prim(PrimitiveType.Cylinder, "Flacon_Rince_Oeil_1", wash, new Vector3(x + 0.12f, 1.3f, zEye - 0.06f), new Vector3(0.07f, 0.1f, 0.07f), white);
            Prim(PrimitiveType.Cylinder, "Flacon_Rince_Oeil_2", wash, new Vector3(x + 0.12f, 1.3f, zEye + 0.06f), new Vector3(0.07f, 0.1f, 0.07f), white);
            Prim(PrimitiveType.Cube, "Panneau_Rince_Oeil", wash, new Vector3(x + 0.005f, 1.62f, zEye), new Vector3(0.01f, 0.14f, 0.3f), green);
            Label(Board(wash, "Texte_Rince_Oeil", new Vector3(x + 0.02f, 1.62f, zEye), -90f, new Vector2(300, 140)),
                "Rince-œil", Vector2.zero, new Vector2(290, 120), 44, Color.white, FontStyles.Bold);
        }

        // --- Mur du fond : deux vitrines (bocaux visibles) et une armoire de sécurité ventilée ------

        private static void CreateCabinets(Transform r, Material white, Material steel)
        {
            var cabinets = Group(r, "Armoires");
            Material glass = MatTransparent("Verre_Armoire", new Color(0.8f, 0.92f, 1f, 0.18f));
            Material jar = Mat("Bocal_Formol", new Color(0.78f, 0.85f, 0.62f));
            Material lid = Mat("Couvercle_Bocal", new Color(0.25f, 0.3f, 0.35f));
            Material brown = Mat("Flacon_Brun", new Color(0.45f, 0.25f, 0.1f));
            Material cap = Mat("Bouchon_Blanc", new Color(0.92f, 0.92f, 0.9f));
            Material petri = Mat("Boite_Petri", new Color(0.85f, 0.9f, 0.92f));
            Material[] binders =
            {
                Mat("Classeur_Bleu", new Color(0.2f, 0.4f, 0.75f)), Mat("Classeur_Vert", new Color(0.25f, 0.6f, 0.35f)),
                Mat("Classeur_Rouge", new Color(0.75f, 0.25f, 0.2f)),
            };

            const float depth = 0.45f;
            float zc = WallBackZ - depth / 2;   // centre en profondeur
            float zFront = WallBackZ - depth;   // façade

            for (int i = 0; i < 2; i++)
            {
                float c = -1.2f + i * 1.2f;
                var cab = Group(cabinets, $"Vitrine_{i + 1}");
                // Bas plein (portes), haut vitré avec deux étagères
                Prim(PrimitiveType.Cube, "Bas", cab, new Vector3(c, 0.45f, zc), new Vector3(1f, 0.9f, depth), white);
                Prim(PrimitiveType.Cube, "Fond", cab, new Vector3(c, 1.45f, WallBackZ - 0.01f), new Vector3(1f, 1.1f, 0.02f), white);
                Prim(PrimitiveType.Cube, "Cote_G", cab, new Vector3(c - 0.49f, 1.45f, zc), new Vector3(0.02f, 1.1f, depth), white);
                Prim(PrimitiveType.Cube, "Cote_D", cab, new Vector3(c + 0.49f, 1.45f, zc), new Vector3(0.02f, 1.1f, depth), white);
                Prim(PrimitiveType.Cube, "Dessus", cab, new Vector3(c, 2.015f, zc), new Vector3(1f, 0.03f, depth), white);
                Prim(PrimitiveType.Cube, "Etagere_1", cab, new Vector3(c, 1.27f, zc + 0.01f), new Vector3(0.96f, 0.02f, depth - 0.03f), white);
                Prim(PrimitiveType.Cube, "Etagere_2", cab, new Vector3(c, 1.62f, zc + 0.01f), new Vector3(0.96f, 0.02f, depth - 0.03f), white);
                Prim(PrimitiveType.Cube, "Vitre", cab, new Vector3(c, 1.45f, zFront + 0.005f), new Vector3(0.96f, 1.1f, 0.008f), glass);
                Prim(PrimitiveType.Cube, "Montant", cab, new Vector3(c, 1.45f, zFront), new Vector3(0.025f, 1.1f, 0.02f), white);
                Prim(PrimitiveType.Cube, "Joint_Portes_Bas", cab, new Vector3(c, 0.45f, zFront - 0.002f), new Vector3(0.006f, 0.86f, 0.004f), Mat("Gris_Fonce", new Color(0.3f, 0.32f, 0.35f)));
                foreach (float dx in new[] { -0.05f, 0.05f })
                {
                    Prim(PrimitiveType.Cube, $"Poignee_Haut_{dx:0.00}", cab, new Vector3(c + dx, 1.3f, zFront - 0.015f), new Vector3(0.015f, 0.12f, 0.02f), steel);
                    Prim(PrimitiveType.Cube, $"Poignee_Bas_{dx:0.00}", cab, new Vector3(c + dx, 0.75f, zFront - 0.015f), new Vector3(0.015f, 0.12f, 0.02f), steel);
                }

                // Rangée basse : bocaux de spécimens conservés (liquide teinté, rien de visible à l'intérieur)
                for (int j = 0; j < 3; j++)
                {
                    float x = c - 0.3f + j * 0.3f;
                    Prim(PrimitiveType.Cylinder, $"Bocal_{j + 1}", cab, new Vector3(x, 1.01f, zc), new Vector3(0.14f, 0.11f, 0.14f), jar);
                    Prim(PrimitiveType.Cylinder, $"Couvercle_{j + 1}", cab, new Vector3(x, 1.126f, zc), new Vector3(0.15f, 0.008f, 0.15f), lid);
                }

                if (i == 0)
                {
                    // Étagère 1 : flacons de réactifs bruns ; étagère 2 : piles de boîtes de Petri
                    for (int j = 0; j < 4; j++)
                    {
                        float x = c - 0.33f + j * 0.22f;
                        Prim(PrimitiveType.Cylinder, $"Flacon_{j + 1}", cab, new Vector3(x, 1.36f, zc), new Vector3(0.07f, 0.08f, 0.07f), brown);
                        Prim(PrimitiveType.Cylinder, $"Bouchon_{j + 1}", cab, new Vector3(x, 1.455f, zc), new Vector3(0.04f, 0.015f, 0.04f), cap);
                    }
                    for (int j = 0; j < 3; j++)
                        Prim(PrimitiveType.Cylinder, $"Petri_{j + 1}", cab, new Vector3(c - 0.25f + j * 0.25f, 1.66f, zc), new Vector3(0.1f, 0.03f, 0.1f), petri);
                }
                else
                {
                    // Étagère 1 : classeurs de protocoles ; étagère 2 : cuvettes à dissection de rechange
                    for (int j = 0; j < 6; j++)
                        Prim(PrimitiveType.Cube, $"Classeur_{j + 1}", cab, new Vector3(c - 0.35f + j * 0.06f, 1.42f, zc), new Vector3(0.05f, 0.28f, 0.3f), binders[j % binders.Length]);
                    for (int j = 0; j < 2; j++)
                        Prim(PrimitiveType.Cube, $"Cuvette_{j + 1}", cab, new Vector3(c + 0.05f, 1.645f + j * 0.035f, zc), new Vector3(0.4f, 0.03f, 0.3f), Mat("Cuvette_Noire", new Color(0.15f, 0.15f, 0.17f)));
                }
            }

            // Armoire de sécurité ventilée : formol et produits chimiques (portes pleines, pictogrammes, gaine d'extraction)
            float cs = 1.2f;
            var safety = Group(cabinets, "Armoire_Securite_Ventilee");
            Material greyCab = Mat("Gris_Armoire_Securite", new Color(0.62f, 0.65f, 0.68f));
            Prim(PrimitiveType.Cube, "Caisson", safety, new Vector3(cs, 1.0f, zc), new Vector3(1f, 2f, depth), greyCab);
            Prim(PrimitiveType.Cube, "Joint_Portes", safety, new Vector3(cs, 1.0f, zFront - 0.002f), new Vector3(0.006f, 1.96f, 0.004f), Mat("Gris_Fonce", new Color(0.3f, 0.32f, 0.35f)));
            foreach (float dx in new[] { -0.05f, 0.05f })
                Prim(PrimitiveType.Cube, $"Poignee_{dx:0.00}", safety, new Vector3(cs + dx, 1.05f, zFront - 0.015f), new Vector3(0.015f, 0.2f, 0.02f), steel);
            Prim(PrimitiveType.Cube, "Grille_Aeration", safety, new Vector3(cs, 0.2f, zFront - 0.003f), new Vector3(0.5f, 0.08f, 0.005f), Mat("Grille_Ventilation", new Color(0.55f, 0.58f, 0.6f)));
            Material pictoRed = Mat("Rouge_Pictogramme", new Color(0.85f, 0.1f, 0.1f));
            foreach (float dx in new[] { -0.25f, 0.25f })
            {
                GameObject outer = Prim(PrimitiveType.Cube, $"Pictogramme_{dx:0.00}", safety, new Vector3(cs + dx, 1.55f, zFront - 0.003f), new Vector3(0.15f, 0.15f, 0.004f), pictoRed);
                outer.transform.localRotation = Quaternion.Euler(0, 0, 45);
                GameObject inner = Prim(PrimitiveType.Cube, $"Pictogramme_Fond_{dx:0.00}", safety, new Vector3(cs + dx, 1.55f, zFront - 0.006f), new Vector3(0.12f, 0.12f, 0.004f), white);
                inner.transform.localRotation = Quaternion.Euler(0, 0, 45);
                Prim(PrimitiveType.Cube, $"Pictogramme_Signe_{dx:0.00}", safety, new Vector3(cs + dx, 1.56f, zFront - 0.009f), new Vector3(0.018f, 0.06f, 0.003f), Mat("Noir_Mat", new Color(0.1f, 0.1f, 0.12f)));
                Prim(PrimitiveType.Cube, $"Pictogramme_Point_{dx:0.00}", safety, new Vector3(cs + dx, 1.515f, zFront - 0.009f), new Vector3(0.018f, 0.018f, 0.003f), Mat("Noir_Mat", new Color(0.1f, 0.1f, 0.12f)));
            }
            Label(Board(safety, "Etiquette", new Vector3(cs, 1.82f, zFront - 0.006f), 0f, new Vector2(800, 140)),
                "Produits chimiques - Formol\nArmoire ventilée, garder fermée", Vector2.zero, new Vector2(780, 130), 34, new Color(0.1f, 0.1f, 0.12f), FontStyles.Bold);
            Prim(PrimitiveType.Cylinder, "Gaine_Extraction", safety, new Vector3(cs + 0.3f, 2.5f, zc + 0.05f), new Vector3(0.12f, 0.5f, 0.12f), greyCab);

            // Horloge au-dessus de la vitrine centrale (gestion du temps du TP)
            GameObject clock = Prim(PrimitiveType.Cylinder, "Horloge", cabinets, new Vector3(0, 2.45f, WallBackZ - 0.015f), new Vector3(0.32f, 0.015f, 0.32f), white);
            clock.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Material ink = Mat("Noir_Mat", new Color(0.1f, 0.1f, 0.12f));
            Prim(PrimitiveType.Cube, "Aiguille_Minutes", cabinets, new Vector3(0, 2.505f, WallBackZ - 0.034f), new Vector3(0.012f, 0.11f, 0.004f), ink);
            Prim(PrimitiveType.Cube, "Aiguille_Heures", cabinets, new Vector3(0.035f, 2.45f, WallBackZ - 0.034f), new Vector3(0.07f, 0.014f, 0.004f), ink);
        }

        // --- Mur droit : chariot de pré-désinfection ----------------------------------------------

        private static void CreateRightWall(Transform r, Material steel)
        {
            var right = Group(r, "Chariot");
            float x = WallRightX - 0.45f, z = RoomCenterZ - 0.3f;
            Prim(PrimitiveType.Cube, "Chariot_Plateau_Haut", right, new Vector3(x, 0.9f, z), new Vector3(0.5f, 0.03f, 0.7f), steel);
            Prim(PrimitiveType.Cube, "Chariot_Plateau_Bas", right, new Vector3(x, 0.3f, z), new Vector3(0.5f, 0.03f, 0.7f), steel);
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Cylinder, $"Chariot_Montant_{i + 1}", right, new Vector3(x + (i % 2 == 0 ? -0.23f : 0.23f), 0.45f, z + (i < 2 ? -0.33f : 0.33f)), new Vector3(0.025f, 0.45f, 0.025f), steel);

            // Bac de pré-désinfection : les instruments réutilisables y trempent après le TP
            Material tub = Mat("Bac_Predesinfection", new Color(0.35f, 0.55f, 0.8f));
            Prim(PrimitiveType.Cube, "Bac_Predesinfection", right, new Vector3(x, 0.975f, z + 0.12f), new Vector3(0.36f, 0.12f, 0.28f), tub);
            Prim(PrimitiveType.Cube, "Couvercle_Bac", right, new Vector3(x, 1.04f, z + 0.12f), new Vector3(0.37f, 0.01f, 0.29f), Mat("Couvercle_Bac", new Color(0.8f, 0.88f, 0.95f)));
            Prim(PrimitiveType.Cube, "Boite_Gants_Rechange", right, new Vector3(x, 0.965f, z - 0.2f), new Vector3(0.22f, 0.1f, 0.12f), Mat("Carton_Blanc", new Color(0.95f, 0.95f, 0.97f)));
            Prim(PrimitiveType.Cube, "Pile_Compresses", right, new Vector3(x, 0.355f, z), new Vector3(0.25f, 0.08f, 0.2f), Mat("Blanc_Laque", new Color(0.96f, 0.97f, 0.98f)));
        }

        // --- Sécurité au poste de travail : à portée de main du joueur ----------------------------

        private static void CreateWorkstationSafety(Transform r, Material steel)
        {
            var post = Group(r, "Securite_Poste");
            Material yellow = Mat("Jaune_DASRI", new Color(0.95f, 0.8f, 0.1f));

            // Collecteur OPCT (objets piquants, coupants, tranchants) jaune, sur la table derrière le plateau
            Prim(PrimitiveType.Cube, "Collecteur_OPCT", post, new Vector3(0.5f, TableTopY + 0.06f, RoomCenterZ + 0.32f), new Vector3(0.1f, 0.12f, 0.09f), yellow);
            Prim(PrimitiveType.Cube, "Couvercle_OPCT", post, new Vector3(0.5f, TableTopY + 0.13f, RoomCenterZ + 0.32f), new Vector3(0.105f, 0.02f, 0.095f), Mat("Jaune_Couvercle", new Color(0.85f, 0.65f, 0.05f)));
            Prim(PrimitiveType.Cube, "Fente_OPCT", post, new Vector3(0.5f, TableTopY + 0.141f, RoomCenterZ + 0.31f), new Vector3(0.06f, 0.003f, 0.02f), Mat("Noir_Mat", new Color(0.1f, 0.1f, 0.12f)));

            // Solution hydroalcoolique sur la table, à gauche
            Prim(PrimitiveType.Cylinder, "Flacon_SHA", post, new Vector3(-0.6f, TableTopY + 0.08f, RoomCenterZ + 0.32f), new Vector3(0.06f, 0.08f, 0.06f), Mat("Flacon_SHA", new Color(0.75f, 0.88f, 0.98f)));
            Prim(PrimitiveType.Cylinder, "Pompe_SHA", post, new Vector3(-0.6f, TableTopY + 0.175f, RoomCenterZ + 0.32f), new Vector3(0.025f, 0.015f, 0.025f), Mat("Bleu_SHA", new Color(0.3f, 0.6f, 0.9f)));

            // Poubelle DASRI à pédale, juste à droite de la table
            Vector3 bin = new Vector3(0.98f, 0f, RoomCenterZ);
            Prim(PrimitiveType.Cylinder, "Poubelle_DASRI", post, bin + new Vector3(0, 0.3f, 0), new Vector3(0.32f, 0.3f, 0.32f), yellow);
            Prim(PrimitiveType.Cylinder, "Couvercle_DASRI", post, bin + new Vector3(0, 0.61f, 0), new Vector3(0.33f, 0.012f, 0.33f), Mat("Jaune_Couvercle", new Color(0.85f, 0.65f, 0.05f)));
            Prim(PrimitiveType.Cube, "Pedale_DASRI", post, bin + new Vector3(0, 0.03f, -0.19f), new Vector3(0.1f, 0.02f, 0.08f), steel);
            Prim(PrimitiveType.Cube, "Etiquette_DASRI", post, bin + new Vector3(0, 0.35f, -0.166f), new Vector3(0.14f, 0.08f, 0.01f), Mat("Blanc_Laque", new Color(0.96f, 0.97f, 0.98f)));

            // Bras d'aspiration articulé au-dessus du poste (vapeurs de formol), hors du champ de vision du panneau
            Material grey = Mat("Gris_Aspiration", new Color(0.78f, 0.8f, 0.82f));
            Vector3 top = new Vector3(-0.95f, 0f, RoomCenterZ + 0.15f);
            Prim(PrimitiveType.Cylinder, "Fixation_Aspiration", post, top + new Vector3(0, RoomHeight - 0.03f, 0), new Vector3(0.16f, 0.03f, 0.16f), grey);
            Prim(PrimitiveType.Cylinder, "Tube_Aspiration", post, top + new Vector3(0, 2.4f, 0), new Vector3(0.08f, 0.57f, 0.08f), grey);
            Prim(PrimitiveType.Sphere, "Rotule_Aspiration", post, top + new Vector3(0, 1.85f, 0), Vector3.one * 0.1f, steel);
            Prim(PrimitiveType.Cylinder, "Hotte_Aspiration", post, top + new Vector3(0, 1.78f, 0), new Vector3(0.28f, 0.04f, 0.28f), grey);
            foreach (string part in new[] { "Fixation_Aspiration", "Tube_Aspiration", "Rotule_Aspiration", "Hotte_Aspiration" })
                NoCollider(post.Find(part).gameObject); // ne bloque pas le rayon des manettes
        }

        // --- Affiches : consignes du TP (mur gauche) et anatomie de la grenouille (mur droit) -------

        private static void CreatePosters(Transform r, Material white)
        {
            var posters = Group(r, "Affiches");
            Color ink = new Color(0.1f, 0.12f, 0.16f);
            Color blue = new Color(0.12f, 0.32f, 0.55f);

            // Consignes de sécurité, à gauche du joueur (visible pendant le tutoriel)
            float zRules = RoomCenterZ - 1.55f;
            Prim(PrimitiveType.Cube, "Affiche_Consignes", posters, new Vector3(WallLeftX + 0.005f, 1.6f, zRules), new Vector3(0.01f, 1.0f, 0.8f), white);
            Prim(PrimitiveType.Cube, "Bandeau_Consignes", posters, new Vector3(WallLeftX + 0.007f, 2.03f, zRules), new Vector3(0.01f, 0.14f, 0.8f), Mat("Bande_Bleue", new Color(0.2f, 0.45f, 0.65f)));
            Transform rules = Board(posters, "Texte_Consignes", new Vector3(WallLeftX + 0.02f, 1.6f, zRules), -90f, new Vector2(800, 1000));
            Label(rules, "CONSIGNES DU TP", new Vector2(0, 430), new Vector2(760, 120), 52, Color.white, FontStyles.Bold);
            Label(rules,
                "1. Blouse fermée, cheveux attachés, lunettes.\n" +
                "2. Gants avant de toucher l'animal.\n" +
                "3. Scalpel : lame vers le bas, ne jamais se déplacer avec.\n" +
                "4. Lames et épingles : collecteur jaune sur la table.\n" +
                "5. Déchets souillés : poubelle DASRI jaune.\n" +
                "6. Fin du TP : instruments au bac, paillasse nettoyée, mains lavées.",
                new Vector2(0, -20), new Vector2(720, 700), 34, ink, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Label(rules, "Projection dans l'œil : rince-œil 15 min et prévenir l'enseignant.",
                new Vector2(0, -420), new Vector2(720, 120), 30, new Color(0.1f, 0.5f, 0.25f), FontStyles.Bold);

            // Planche d'anatomie de la grenouille, style manuel scolaire (vue ventrale, aucun détail gore)
            float zA = RoomCenterZ + 0.5f, yA = 1.7f;
            float xA = WallRightX - 0.005f;
            Prim(PrimitiveType.Cube, "Poster_Anatomie", posters, new Vector3(xA, yA, zA), new Vector3(0.01f, 1.0f, 0.9f), Mat("Poster", new Color(0.97f, 0.95f, 0.88f)));
            Transform plate = Board(posters, "Texte_Anatomie", new Vector3(xA - 0.02f, yA, zA), 90f, new Vector2(900, 1000));
            Label(plate, "Anatomie de la grenouille", new Vector2(0, 430), new Vector2(860, 100), 46, blue, FontStyles.Bold);

            // Le joueur regarde vers +x : sa gauche est vers +z. Schéma à gauche, légende à droite.
            float zSchema = zA + 0.2f;
            Material skin = Mat("Schema_Peau", new Color(0.55f, 0.75f, 0.4f));
            Material belly = Mat("Schema_Ventre", new Color(0.85f, 0.88f, 0.7f));
            Disc(posters, "Schema_Tete", new Vector3(xA - 0.008f, 1.93f, zSchema), 0.16f, 0.2f, skin);
            Disc(posters, "Schema_Corps", new Vector3(xA - 0.008f, 1.63f, zSchema), 0.5f, 0.3f, skin);
            Disc(posters, "Schema_Ventre", new Vector3(xA - 0.01f, 1.63f, zSchema), 0.42f, 0.22f, belly);
            Disc(posters, "Schema_Patte_G", new Vector3(xA - 0.007f, 1.38f, zSchema + 0.16f), 0.12f, 0.2f, skin);
            Disc(posters, "Schema_Patte_D", new Vector3(xA - 0.007f, 1.38f, zSchema - 0.16f), 0.12f, 0.2f, skin);

            (string name, string label, Color color, float y, float z, float h, float w)[] organs =
            {
                ("Coeur", "Cœur", new Color(0.8f, 0.1f, 0.15f), 1.77f, 0f, 0.05f, 0.05f),
                ("Poumons", "Poumons", new Color(0.95f, 0.6f, 0.65f), 1.76f, 0.075f, 0.08f, 0.05f),
                ("Foie", "Foie", new Color(0.45f, 0.2f, 0.12f), 1.67f, 0f, 0.07f, 0.19f),
                ("Estomac", "Estomac", new Color(0.9f, 0.8f, 0.6f), 1.57f, -0.05f, 0.11f, 0.06f),
                ("Intestin", "Intestin", new Color(0.95f, 0.85f, 0.45f), 1.47f, 0.02f, 0.09f, 0.14f),
            };
            for (int i = 0; i < organs.Length; i++)
            {
                var o = organs[i];
                Material m = Mat($"Schema_{o.name}", o.color);
                Disc(posters, $"Schema_{o.name}", new Vector3(xA - 0.012f, o.y, zSchema + o.z), o.h, o.w, m);
                if (o.name == "Poumons") // deux poumons, de part et d'autre du cœur
                    Disc(posters, "Schema_Poumons_2", new Vector3(xA - 0.012f, o.y, zSchema - o.z), o.h, o.w, m);

                // Légende : pastille de couleur + nom
                float yL = 1.9f - i * 0.12f;
                Prim(PrimitiveType.Cube, $"Legende_{o.name}", posters, new Vector3(xA - 0.008f, yL, zA - 0.12f), new Vector3(0.005f, 0.06f, 0.06f), m);
                Label(plate, o.label, new Vector2(285, (yL - yA) * 1000f), new Vector2(260, 80), 40, new Color(0.1f, 0.12f, 0.16f), FontStyles.Normal, TextAlignmentOptions.Left);
            }
            Label(plate, "Vue ventrale, peau ouverte.\nLa peau doit rester humide :\nla grenouille respire aussi par elle.",
                new Vector2(260, -400), new Vector2(380, 160), 26, new Color(0.25f, 0.28f, 0.32f), FontStyles.Italic, TextAlignmentOptions.TopLeft);
        }

        // --- Aides de la salle ---------------------------------------------------------------------

        private static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>Disque plat collé au mur droit (cylindre couché, ~80 triangles) : hauteur h, largeur w.</summary>
        private static void Disc(Transform parent, string name, Vector3 position, float h, float w, Material material)
        {
            GameObject go = Prim(PrimitiveType.Cylinder, name, parent, position, new Vector3(h, 0.003f, w), material);
            go.transform.localRotation = Quaternion.Euler(0, 0, 90);
            NoCollider(go);
        }

        /// <summary>Canevas monde (1 unité = 1 mm) tourné vers le joueur : yaw = direction dans laquelle il regarde.</summary>
        private static Transform Board(Transform parent, string name, Vector3 position, float yaw, Vector2 sizeMm)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = sizeMm;
            rect.position = position;
            rect.rotation = Quaternion.Euler(0, yaw, 0);
            rect.localScale = Vector3.one * 0.001f;
            return go.transform;
        }

        private static TMP_Text Label(Transform board, string text, Vector2 center, Vector2 size, float fontSize, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Texte", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(board, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.fontStyle = style;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Matériau URP Lit transparent (vitres, lunettes). Réglé une seule fois, à la création.</summary>
        private static Material MatTransparent(string name, Color color)
        {
            bool existed = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{name}.mat") != null;
            Material material = Mat(name, color);
            if (existed) return material;

            material.SetFloat("_Surface", 1f); // Transparent
            material.SetFloat("_Blend", 0f);   // Alpha
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Smoothness", 0.85f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.SetShaderPassEnabled("DepthOnly", false);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
