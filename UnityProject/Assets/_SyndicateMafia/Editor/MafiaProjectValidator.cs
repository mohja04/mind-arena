#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
#if PHOTON_FUSION
using Fusion;
#endif
using SyndicateMafia.Client;
using SyndicateMafia.Presentation;
#if PHOTON_FUSION
using SyndicateMafia.Networking;
#endif
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SyndicateMafia.Editor
{
    public static class MafiaProjectValidator
    {
        private const string ScenePath = "Assets/_SyndicateMafia/Scenes/Scene_SpeakeasyMain.unity";
        private const string AuthorityPrefabPath = "Assets/_SyndicateMafia/Prefabs/PF_MafiaGameAuthority.prefab";
        private const string PlayerPrefabPath = "Assets/_SyndicateMafia/Prefabs/PF_MafiaNetworkPlayer.prefab";

        [MenuItem("Syndicate Mafia/Validate Project Readiness")]
        public static void Validate()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (sceneAsset == null)
                errors.Add("Speakeasy scene is missing. Run Build Speakeasy Scene.");

            if (sceneAsset != null)
            {
                Scene scene = SceneManager.GetActiveScene();
                if (!scene.IsValid() || scene.path != ScenePath)
                    warnings.Add("The active scene is not Scene_SpeakeasyMain. Open it to validate scene objects.");
                else
                    ValidateActiveScene(errors, warnings);
            }

            string manifestPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Packages", "manifest.json"));
            string manifest = File.Exists(manifestPath) ? File.ReadAllText(manifestPath) : string.Empty;
            if (!manifest.Contains("com.unity.render-pipelines.universal"))
                errors.Add("URP package dependency is missing from Packages/manifest.json.");
            if (!manifest.Contains("com.unity.textmeshpro"))
                warnings.Add("TextMeshPro package dependency was not found.");

#if PHOTON_FUSION
            ValidateNetworkPrefab<NetworkObject>(AuthorityPrefabPath, errors);
            ValidateNetworkPrefab<NetworkObject>(PlayerPrefabPath, errors);
            var authorityPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AuthorityPrefabPath);
            if (authorityPrefab != null && authorityPrefab.GetComponent<MafiaFusionAuthority>() == null)
                errors.Add("Authority prefab has no MafiaFusionAuthority component.");
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab != null && playerPrefab.GetComponent<MafiaPlayerNetworkObject>() == null)
                errors.Add("Player prefab has no MafiaPlayerNetworkObject component.");
#else
            warnings.Add("PHOTON_FUSION is not defined. This project will run local preview only; online rooms are disabled.");
#endif

            foreach (string error in errors) Debug.LogError("[Syndicate Mafia Readiness] " + error);
            foreach (string warning in warnings) Debug.LogWarning("[Syndicate Mafia Readiness] " + warning);

            if (errors.Count == 0)
                Debug.Log("Syndicate Mafia readiness validation completed with no blocking scene/package errors. Warnings: " + warnings.Count +
                          ". This is a static Editor check, not a successful multiplayer or release-build test.");
            else
                Debug.LogError("Syndicate Mafia readiness validation found " + errors.Count + " blocking issue(s) and " +
                               warnings.Count + " warning(s).");
        }

        private static void ValidateActiveScene(List<string> errors, List<string> warnings)
        {
            if (Object.FindObjectOfType<Camera>() == null)
                errors.Add("No camera exists in the active scene.");
            if (Object.FindObjectOfType<AudioListener>() == null)
                warnings.Add("No AudioListener exists in the active scene.");
            if (Object.FindObjectOfType<MafiaSpeakeasyAtmosphere>() == null)
                warnings.Add("Atmosphere component is missing. Run Apply Presentation Polish or rebuild the scene.");
#if PHOTON_FUSION
            if (Object.FindObjectOfType<MafiaFusionHUD>() == null)
                errors.Add("MafiaFusionHUD is missing from the active scene.");
#else
            if (Object.FindObjectOfType<MafiaNoirHUD>() == null)
                errors.Add("MafiaNoirHUD is missing from the active scene.");
#endif
            var seats = Object.FindObjectsOfType<MafiaSeatAvatar>();
            if (seats.Length != 16)
                errors.Add("Expected 16 MafiaSeatAvatar seats, found " + seats.Length + ".");
            var indexes = new HashSet<int>();
            foreach (var seat in seats)
            {
                if (seat == null) continue;
                if (seat.SeatIndex < 0 || seat.SeatIndex > 15 || !indexes.Add(seat.SeatIndex))
                    errors.Add("Seat indexes must be unique values from 0 through 15.");
            }
            if (indexes.Count == 16 && Object.FindObjectsOfType<MafiaAvatarIdleMotion>().Length == 0)
                warnings.Add("No avatar idle motion components were found.");
        }

        private static void ValidateNetworkPrefab<T>(string path, List<string> errors) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                errors.Add("Network prefab is missing: " + path + ". Rebuild the scene with Fusion installed and PHOTON_FUSION defined.");
                return;
            }
            if (prefab.GetComponent<T>() == null)
                errors.Add("Required " + typeof(T).Name + " component is missing from " + path + ".");
        }
    }
}
#endif
