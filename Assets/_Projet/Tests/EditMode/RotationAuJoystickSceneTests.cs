using NUnit.Framework;
using Projet.EditorTools;
using Projet.Interactions;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Projet.Tests
{
    /// <summary>Scène générée : les objets qu'on prend tournent au joystick, la grenouille reste à plat.</summary>
    public class RotationAuJoystickSceneTests
    {
        [Test]
        public void ObjetsAttirables_TournentAuJoystick_GrenouilleNon()
        {
            DissectionSceneBuilder.Build(false);
            int objets = 0;
            foreach (var telekinesie in Object.FindObjectsByType<Telekinesie>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Assert.IsNotNull(telekinesie.GetComponent<RotationAuJoystick>(), telekinesie.name);
                objets++;
            }
            Assert.Greater(objets, 5, "Instruments, épingles, gants et organes");

            var grenouille = Object.FindAnyObjectByType<FrogHolder>();
            Assert.IsNotNull(grenouille);
            Assert.IsNull(grenouille.GetComponent<RotationAuJoystick>(), "La grenouille reste à plat sur sa planche");
            Assert.IsNotNull(grenouille.GetComponent<GrenouilleAPlat>());
            Assert.IsNotNull(grenouille.GetComponent<XRGrabInteractable>());
        }
    }
}
