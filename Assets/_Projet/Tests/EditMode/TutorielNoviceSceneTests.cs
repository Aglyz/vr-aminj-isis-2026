using NUnit.Framework;
using Projet.EditorTools;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Projet.Tests
{
    /// <summary>Vérifications de la scène générée issues du test « joueur novice ».</summary>
    public class TutorielNoviceSceneTests
    {
        [Test, Category("BugConnu")]
        public void LeJoueurPeutSeTeleporter()
        {
            // Le stick passe en téléportation, mais sans zone de téléportation le joueur ne peut aller nulle part :
            // un objet tombé hors de portée est perdu.
            DissectionSceneBuilder.Build(false);
            var zones = Object.FindObjectsByType<BaseTeleportationInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.IsNotEmpty(zones, "Aucune zone de téléportation (sol) dans la scène");
        }
    }
}
