using UnityEngine;

namespace Projet.Pedagogie
{
    /// <summary>
    /// Anecdotes « Le savais-tu ? » affichées en fin de partie : une différente à chaque partie,
    /// pour apprendre un peu plus à chaque essai. Contenu vérifié avec la relecture SVT (cycle 4).
    /// </summary>
    public static class LeSavaisTu
    {
        public static readonly string[] Faits =
        {
            "La grenouille respire aussi par sa peau : c'est pour ça qu'elle doit rester humide.",
            "Le cœur de la grenouille a 3 cavités (2 oreillettes, 1 ventricule) ; le nôtre en a 4.",
            "La grenouille n'a pas de côtes : pour remplir ses poumons, elle avale l'air avec sa gorge.",
            "Le cloaque est la sortie commune des voies digestive, urinaire et génitale de la grenouille.",
            "La langue de la grenouille est attachée à l'avant de la bouche : elle se déplie pour attraper les insectes.",
            "Le têtard respire avec des branchies ; l'adulte avec des poumons et sa peau : c'est la métamorphose.",
            "La bile fabriquée par le foie est stockée dans la vésicule biliaire, puis aide à digérer les graisses.",
            "Comme chez nous, l'intestin grêle de la grenouille absorbe les nutriments, et le gros intestin l'eau.",
            "En TP, les épingles se plantent penchées vers l'extérieur : leurs têtes ne gênent pas les instruments au-dessus du ventre.",
        };

        private static int last = -1;

        /// <summary>Une anecdote au hasard, jamais la même deux parties de suite.</summary>
        public static string Suivant()
        {
            int index = Random.Range(0, Faits.Length);
            if (index == last) index = (index + 1) % Faits.Length;
            last = index;
            return Faits[index];
        }
    }
}
