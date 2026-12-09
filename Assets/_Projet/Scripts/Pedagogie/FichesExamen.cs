using System.Collections.Generic;

namespace Projet.Pedagogie
{
    /// <summary>Une fiche détaillée du poste d'observation : un titre, une catégorie et quelques rubriques.</summary>
    public class FicheExamen
    {
        public string id;
        public string titre;
        public string categorie;
        /// <summary>Rubriques (titre, texte), affichées dans l'ordre.</summary>
        public (string titre, string texte)[] rubriques;
    }

    /// <summary>
    /// Contenu du poste d'observation (ZoneExamen) : une fiche par organe et par objet du TP.
    /// Niveau lycée (SVT), en français. Les organes comparent la grenouille et l'humain ;
    /// les instruments donnent leur usage et les bonnes pratiques de sécurité.
    /// Les identifiants sont ceux des composants ObjetExaminable de la scène.
    /// </summary>
    public static class FichesExamen
    {
        public static readonly FicheExamen[] Toutes =
        {
            // --- Organes ---------------------------------------------------------------------------
            new FicheExamen
            {
                id = "coeur", titre = "Le cœur", categorie = "Organe · Appareil circulatoire",
                rubriques = new[]
                {
                    ("Rôle", "Muscle creux qui se contracte en rythme : il propulse le sang dans les vaisseaux. Le sang apporte le dioxygène et les nutriments aux organes et emporte le CO<sub>2</sub> et les déchets."),
                    ("Chez la grenouille", "3 cavités : 2 oreillettes et 1 seul ventricule. Le sang riche en O<sub>2</sub> (venu des poumons et de la peau) et le sang pauvre en O<sub>2</sub> s'y mélangent en partie : la double circulation est incomplète."),
                    ("Chez l'humain", "4 cavités : 2 oreillettes et 2 ventricules. Une cloison sépare complètement le sang riche et le sang pauvre en O<sub>2</sub> : double circulation complète, plus efficace pour un animal à température constante."),
                    ("Le savais-tu ?", "Un cœur de grenouille isolé dans un liquide physiologique continue de battre un moment : le rythme cardiaque naît dans le cœur lui-même (automatisme cardiaque)."),
                }
            },
            new FicheExamen
            {
                id = "poumons", titre = "Les poumons", categorie = "Organe · Appareil respiratoire",
                rubriques = new[]
                {
                    ("Rôle", "Surface d'échange entre l'air et le sang : le dioxygène passe dans le sang, le dioxyde de carbone en sort."),
                    ("Chez la grenouille", "Deux sacs à paroi fine, peu cloisonnés. Sans côtes ni diaphragme, elle remplit ses poumons en pompant l'air avec le plancher de sa bouche. Sa peau, fine, humide et très irriguée, assure aussi une grande partie des échanges (respiration cutanée)."),
                    ("Chez l'humain", "Poumons spongieux formés de centaines de millions d'alvéoles : une surface d'échange de plusieurs dizaines de m². L'air entre grâce au diaphragme et aux muscles entre les côtes. Notre peau ne respire presque pas."),
                    ("Le savais-tu ?", "Le têtard respire avec des branchies, comme un poisson. Les poumons se développent pendant la métamorphose."),
                }
            },
            new FicheExamen
            {
                id = "foie", titre = "Le foie", categorie = "Organe · Appareil digestif",
                rubriques = new[]
                {
                    ("Rôle", "Fabrique la bile, qui aide à digérer les graisses dans l'intestin. Stocke le glucose sous forme de glycogène et transforme ou élimine des substances toxiques."),
                    ("Chez la grenouille", "Le plus gros organe de la cavité, brun-rouge, en 3 lobes. Entre les lobes se cache la vésicule biliaire, petit sac verdâtre où la bile est stockée."),
                    ("Chez l'humain", "C'est aussi notre plus gros organe interne (environ 1,5 kg), à droite sous le diaphragme, avec les mêmes rôles. La vésicule biliaire est collée sous le foie."),
                    ("Le savais-tu ?", "Les petits corps jaunes en forme de doigts près des reins ne sont pas le foie : ce sont les corps adipeux, les réserves de graisse de la grenouille pour l'hiver et la reproduction."),
                }
            },
            new FicheExamen
            {
                id = "estomac", titre = "L'estomac", categorie = "Organe · Appareil digestif",
                rubriques = new[]
                {
                    ("Rôle", "Poche musculaire qui stocke les aliments et commence leur digestion : ses muscles les brassent et le suc gastrique, acide, contient une enzyme (la pepsine) qui commence à découper les protéines."),
                    ("Chez la grenouille", "Tube blanchâtre en forme de J, du côté gauche de l'animal, relié à la bouche par un court œsophage. Les proies (insectes, vers) sont avalées entières : ses petites dents servent seulement à les retenir."),
                    ("Chez l'humain", "Même rôle, en haut à gauche de l'abdomen. Chez nous la digestion commence dès la bouche, avec la mastication et la salive. Un mucus protège la paroi de l'acidité."),
                    ("Le savais-tu ?", "Pour avaler, la grenouille enfonce ses yeux dans sa tête : ils poussent la proie vers l'œsophage."),
                }
            },
            new FicheExamen
            {
                id = "intestin", titre = "L'intestin", categorie = "Organe · Appareil digestif",
                rubriques = new[]
                {
                    ("Rôle", "Termine la digestion (grâce à la bile et au suc pancréatique) puis absorbe les nutriments : ils traversent sa paroi et passent dans le sang."),
                    ("Chez la grenouille", "Intestin grêle long et enroulé, tenu par une fine membrane (le mésentère), puis un gros intestin court qui débouche dans le cloaque : sortie commune des voies digestive, urinaire et génitale."),
                    ("Chez l'humain", "Intestin grêle de plusieurs mètres (environ 6 m), dont les replis et villosités multiplient la surface d'absorption. Le gros intestin réabsorbe l'eau. Pas de cloaque : l'anus et les voies urinaires et génitales sont séparés."),
                    ("Le savais-tu ?", "Le têtard, herbivore, a un intestin très long. À la métamorphose, il raccourcit beaucoup : la grenouille adulte est carnivore."),
                }
            },

            // --- Organes cachés sous les autres (découverts en retirant l'organe du dessus) ---------------
            new FicheExamen
            {
                id = "vesicule", titre = "La vésicule biliaire", categorie = "Organe · Appareil digestif",
                rubriques = new[]
                {
                    ("Rôle", "Petit sac qui stocke la bile fabriquée par le foie et la verse dans l'intestin au moment de la digestion. La bile aide à digérer les graisses."),
                    ("Chez la grenouille", "Petite poche vert foncé cachée sous les lobes du foie : on la découvre en soulevant ou en retirant le foie."),
                    ("Chez l'humain", "Même rôle, collée sous le foie, à droite. On peut vivre sans : la bile coule alors directement du foie vers l'intestin."),
                    ("Le savais-tu ?", "Sa couleur verte vient des pigments de la bile, issus du recyclage des globules rouges usés."),
                }
            },
            new FicheExamen
            {
                id = "pancreas", titre = "Le pancréas", categorie = "Organe · Appareil digestif",
                rubriques = new[]
                {
                    ("Rôle", "Glande qui fabrique le suc pancréatique : ses enzymes digèrent les sucres, les graisses et les protéines dans l'intestin. Il produit aussi des hormones (insuline) qui règlent le taux de sucre dans le sang."),
                    ("Chez la grenouille", "Bande pâle et aplatie le long du duodénum, juste après l'estomac, cachée sous l'intestin."),
                    ("Chez l'humain", "Glande allongée derrière l'estomac, d'environ 15 cm. Quand il ne produit plus assez d'insuline, c'est le diabète."),
                    ("Le savais-tu ?", "Le suc pancréatique est basique : il neutralise l'acidité des aliments qui sortent de l'estomac."),
                }
            },
            new FicheExamen
            {
                id = "rate", titre = "La rate", categorie = "Organe · Défense de l'organisme",
                rubriques = new[]
                {
                    ("Rôle", "Filtre le sang : elle détruit les globules rouges usés et participe à la défense de l'organisme (globules blancs)."),
                    ("Chez la grenouille", "Petite boule rouge sombre dans le mésentère, sous les anses de l'intestin : on la voit en écartant l'intestin."),
                    ("Chez l'humain", "Organe d'environ 12 cm en haut à gauche de l'abdomen, sous les côtes. On peut vivre sans, mais on se défend moins bien contre certaines infections."),
                    ("Le savais-tu ?", "La rate ne fait pas partie de l'appareil digestif, même si elle est rangée parmi les organes digestifs dans la cavité."),
                }
            },
            new FicheExamen
            {
                id = "reins", titre = "Les reins", categorie = "Organe · Appareil urinaire",
                rubriques = new[]
                {
                    ("Rôle", "Filtrent le sang pour en retirer les déchets (comme l'urée) et l'eau en trop : ils fabriquent l'urine."),
                    ("Chez la grenouille", "Deux organes allongés rouge sombre, collés contre le dos de part et d'autre de la colonne vertébrale, sous l'intestin. L'urine part vers la vessie et le cloaque."),
                    ("Chez l'humain", "Deux reins en forme de haricot, en bas du dos. Ils filtrent environ 180 litres de sang par jour pour faire 1,5 litre d'urine."),
                    ("Le savais-tu ?", "Une grenouille ne boit pas : elle absorbe l'eau par sa peau, et ses reins éliminent celle qui est en trop."),
                }
            },
            new FicheExamen
            {
                id = "corps-gras", titre = "Les corps gras", categorie = "Organe · Réserves",
                rubriques = new[]
                {
                    ("Rôle", "Réserves de graisse : l'énergie stockée pour passer l'hiver et pour fabriquer les œufs ou les spermatozoïdes."),
                    ("Chez la grenouille", "Deux touffes de doigts jaune-orangé au fond de la cavité, près des reins. Gros à l'automne, presque vides au printemps après l'hibernation et la reproduction."),
                    ("Chez l'humain", "Pas de corps gras : nos réserves de graisse sont réparties sous la peau et autour des organes (tissu adipeux)."),
                    ("Le savais-tu ?", "On les confond souvent avec le foie : le foie est brun-rouge, les corps gras sont jaunes et en forme de doigts."),
                }
            },
            new FicheExamen
            {
                id = "vessie", titre = "La vessie", categorie = "Organe · Appareil urinaire",
                rubriques = new[]
                {
                    ("Rôle", "Poche qui stocke l'urine avant qu'elle soit évacuée."),
                    ("Chez la grenouille", "Fine poche à deux lobes devant le cloaque, sous le gros intestin. Elle sert aussi de réserve d'eau : en cas de sécheresse, la grenouille réabsorbe l'eau de sa vessie."),
                    ("Chez l'humain", "Poche musculaire au bas du ventre, qui contient jusqu'à environ un demi-litre d'urine. Elle se vide par l'urètre, séparé de l'anus."),
                    ("Le savais-tu ?", "Certaines grenouilles du désert stockent dans leur vessie jusqu'à la moitié de leur poids en eau."),
                }
            },

            // --- Instruments et matériel ---------------------------------------------------------------
            new FicheExamen
            {
                id = "scalpel", titre = "Le scalpel", categorie = "Instrument · Coupe",
                rubriques = new[]
                {
                    ("À quoi ça sert", "Couteau très affûté, fait d'un manche et d'une lame à usage unique, pour inciser la peau avec précision."),
                    ("Bien l'utiliser", "Le tenir comme un crayon, lame vers le bas. Couper en effleurant, sans enfoncer : sous la peau passent des vaisseaux (veine abdominale) et les organes. Toujours couper en éloignant la lame de ses doigts."),
                    ("Sécurité", "Ne jamais se déplacer avec un scalpel ni le passer de main en main : on le pose sur le plateau. La lame se retire avec une pince, jamais avec les doigts, et se jette dans le collecteur jaune OPCT (objets piquants, coupants, tranchants)."),
                }
            },
            new FicheExamen
            {
                id = "pince", titre = "La pince à dissection", categorie = "Instrument · Préhension",
                rubriques = new[]
                {
                    ("À quoi ça sert", "Saisir, soulever et écarter les tissus sans les abîmer : soulever la peau avant de la couper, écarter un organe pour voir dessous, tenir un organe qu'on détache."),
                    ("Bien l'utiliser", "La tenir comme un crayon, entre le pouce et l'index, sans serrer trop fort. Pince fine (sans griffes) pour les organes fragiles, pince à griffes pour bien tenir la peau."),
                    ("Après le TP", "Instrument réutilisable : on le nettoie puis on le met à tremper dans le bac de pré-désinfection."),
                }
            },
            new FicheExamen
            {
                id = "ciseaux", titre = "Les ciseaux de dissection", categorie = "Instrument · Coupe",
                rubriques = new[]
                {
                    ("À quoi ça sert", "Prolonger une incision dans la peau et les muscles, et sectionner les attaches d'un organe pour le détacher."),
                    ("Bien l'utiliser", "Glisser la pointe arrondie (mousse) sous la peau et soulever en coupant par petits coups : on ne touche pas les organes en dessous. Pouce et annulaire dans les anneaux, l'index guide les lames."),
                    ("Après le TP", "Nettoyés puis mis à tremper dans le bac de pré-désinfection, lames fermées."),
                }
            },
            new FicheExamen
            {
                id = "epingle", titre = "L'épingle de dissection", categorie = "Matériel · Fixation",
                rubriques = new[]
                {
                    ("À quoi ça sert", "Fixer l'animal puis les rabats de peau sur la planche (liège ou cire) : la cavité reste ouverte et les deux mains sont libres pour travailler."),
                    ("Bien l'utiliser", "La planter en biais, tête vers l'extérieur, à l'extrémité des pattes ou au bord de la peau, jamais dans un organe. On compte les épingles au début et à la fin du TP."),
                    ("Sécurité", "Objet piquant : on ne la laisse pas traîner. À la fin, on la retire et on la range, ou on la jette dans le collecteur OPCT si elle est à usage unique."),
                }
            },
            new FicheExamen
            {
                id = "gants", titre = "Les gants à usage unique", categorie = "Matériel · Protection (EPI)",
                rubriques = new[]
                {
                    ("À quoi ça sert", "Protéger les mains du contact avec les tissus, les micro-organismes et le liquide de conservation (souvent irritant). Ils évitent aussi de contaminer l'échantillon."),
                    ("Bien les utiliser", "Les enfiler sur des mains propres et sèches. Gants en nitrile si on est allergique au latex. Avec des gants, on ne touche ni son visage, ni ses affaires, ni son téléphone."),
                    ("Les retirer", "Les retourner en les enlevant, sans toucher l'extérieur avec la peau, les jeter dans la poubelle prévue (DASRI jaune ici), puis se laver les mains."),
                }
            },
        };

        private static Dictionary<string, FicheExamen> parId;

        /// <summary>Fiche dont l'identifiant est donné (null si inconnue).</summary>
        public static FicheExamen Get(string id)
        {
            if (parId == null)
            {
                parId = new Dictionary<string, FicheExamen>();
                foreach (FicheExamen fiche in Toutes) parId[fiche.id] = fiche;
            }
            return id != null && parId.TryGetValue(id, out FicheExamen f) ? f : null;
        }

        /// <summary>Corps de la fiche en texte enrichi TextMeshPro (rubriques en couleur).</summary>
        public static string Corps(FicheExamen fiche)
        {
            var parts = new List<string>();
            foreach (var (titre, texte) in fiche.rubriques)
                parts.Add($"<color=#7FD3FF><b>{titre}</b></color>\n{texte}");
            return string.Join("\n\n", parts);
        }
    }
}
