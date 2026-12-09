using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace Projet.EditorTools
{
    /// <summary>
    /// Menu « Dissection > Configurer le projet (URP + OpenXR) ».
    /// Crée et assigne l'asset URP (sinon les matériaux URP s'affichent en rose)
    /// et active OpenXR + les profils de manettes Quest sur PC (Windows) et Android.
    /// Ne modifie rien qui est déjà configuré.
    /// </summary>
    public static class ProjectSetup
    {
        private const string SettingsFolder = "Assets/_Projet/Settings";
        private const string XRFolder = "Assets/XR";
        private const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";

        [MenuItem("Dissection/Configurer le projet (URP + OpenXR)")]
        public static void RunFromMenu() => Run();

        /// <summary>Ligne de commande : Unity -batchmode -quit -executeMethod Projet.EditorTools.ProjectSetup.Run</summary>
        public static void Run()
        {
            SetupUrp();
            SetupOpenXR(BuildTargetGroup.Standalone);
            SetupOpenXR(BuildTargetGroup.Android);
            AssetDatabase.SaveAssets();
            Debug.Log("[Dissection] Projet configuré : URP + OpenXR (Windows, Android).");
        }

        private static void SetupUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset) return;

            Directory.CreateDirectory(SettingsFolder);
            AssetDatabase.Refresh();
            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, $"{SettingsFolder}/URP_Renderer.asset");
            UniversalRenderPipelineAsset asset = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(asset, $"{SettingsFolder}/URP_Asset.asset");
            GraphicsSettings.defaultRenderPipeline = asset;
        }

        private static void SetupOpenXR(BuildTargetGroup group)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
            {
                Directory.CreateDirectory(XRFolder);
                AssetDatabase.Refresh();
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, $"{XRFolder}/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            if (!perTarget.HasManagerSettingsForBuildTarget(group))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            XRManagerSettings manager = perTarget.ManagerSettingsForBuildTarget(group);
            XRPackageMetadataStore.AssignLoader(manager, OpenXRLoader, group);

            UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group);
            OpenXRSettings openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (openXR == null)
            {
                Debug.LogWarning($"[Dissection] Réglages OpenXR introuvables pour {group} : installe le module de build correspondant (Unity Hub > Installs > Add modules).");
                return;
            }
            EnableFeature<OculusTouchControllerProfile>(openXR);
            EnableFeature<MetaQuestTouchPlusControllerProfile>(openXR);
            // Quest en autonome : sans la feature « Meta Quest Support », l'APK ne démarre pas en VR sur le casque.
            if (group == BuildTargetGroup.Android) EnableFeature<UnityEngine.XR.OpenXR.Features.MetaQuestSupport.MetaQuestFeature>(openXR);
            EditorUtility.SetDirty(openXR);
        }

        private static void EnableFeature<T>(OpenXRSettings settings) where T : UnityEngine.XR.OpenXR.Features.OpenXRFeature
        {
            T feature = settings.GetFeature<T>();
            if (feature != null) feature.enabled = true;
        }
    }
}
