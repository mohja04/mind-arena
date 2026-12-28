using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SyndicateMafia.Client;
using SyndicateMafia.Presentation;
#if PHOTON_FUSION
using Fusion;
using SyndicateMafia.Networking;
#endif

namespace SyndicateMafia.Editor
{
    public static class SpeakeasySceneBuilder
    {
        private const string ScenePath = "Assets/_SyndicateMafia/Scenes/Scene_SpeakeasyMain.unity";

        [MenuItem("Syndicate Mafia/Build Speakeasy Scene")]
        public static void Build()
        {
            EnsureAssetFolder("Assets/_SyndicateMafia/Scenes");
            EnsureAssetFolder("Assets/_SyndicateMafia/Materials");
            EnsureUrpPipeline();
#if PHOTON_FUSION
            EnsureAssetFolder("Assets/_SyndicateMafia/Prefabs");
            var authorityPrefab = CreateNetworkPrefab("PF_MafiaGameAuthority", "Assets/_SyndicateMafia/Prefabs/PF_MafiaGameAuthority.prefab", true);
            var playerPrefab = CreateNetworkPrefab("PF_MafiaNetworkPlayer", "Assets/_SyndicateMafia/Prefabs/PF_MafiaNetworkPlayer.prefab", false);
#endif
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("THE_SYNDICATE_SPEAKEASY");
            var wood = Mat("Mahogany", new Color(0.105f, 0.045f, 0.026f), 0.22f);
            var darkWood = Mat("Dark walnut", new Color(0.035f, 0.022f, 0.018f), 0.18f);
            var brass = Mat("Antique brass", new Color(0.58f, 0.36f, 0.12f), 0.72f, 0.45f);
            var leather = Mat("Oxblood leather", new Color(0.20f, 0.025f, 0.035f), 0.15f);
            var rug = Mat("Persian rug", new Color(0.17f, 0.035f, 0.045f), 0.05f);
            var wall = Mat("Smoked plaster", new Color(0.055f, 0.047f, 0.042f), 0.08f);
            var glass = Mat("Rain glass", new Color(0.055f, 0.19f, 0.25f), 0.65f, 0.6f);
            var goldGlow = Mat("Warm filament", new Color(1f, 0.53f, 0.16f), 0.2f, 2.2f);
            var skin = Mat("Warm porcelain", new Color(0.63f, 0.43f, 0.31f), 0.05f);
            var mutedMic = Mat("Microphone muted", new Color(0.62f, 0.055f, 0.045f), 0.05f, 0.35f);
            var hoodMat = Mat("Eliminated hood", new Color(0.012f, 0.012f, 0.016f), 0.08f);
            var suit = Mat("Midnight suit", new Color(0.025f, 0.032f, 0.045f), 0.2f);
            var hat = Mat("Fedora felt", new Color(0.018f, 0.017f, 0.018f), 0.12f);
            var concrete = Mat("Basement stone", new Color(0.075f, 0.068f, 0.061f), 0.03f);

            BuildShell(root.transform, wall, darkWood, glass, brass, concrete);
            BuildRugAndTable(root.transform, rug, wood, darkWood, brass, leather, goldGlow);
            BuildSeats(root.transform, leather, brass, skin, suit, hat, goldGlow, mutedMic, hoodMat);
            BuildCeiling(root.transform, darkWood, brass, goldGlow);
            BuildLighting(root.transform);
            root.AddComponent<MafiaSpeakeasyAtmosphere>();
            BuildGlobalVolume(root.transform);
            BuildCamera(root.transform);

            var systems = new GameObject("SYSTEMS");
            systems.transform.SetParent(root.transform, false);
            var hud = new GameObject("MafiaNoirHUD");
            hud.transform.SetParent(systems.transform, false);
#if PHOTON_FUSION
            hud.AddComponent<SyndicateMafia.Client.MafiaFusionHUD>();
            var bootstrap = systems.AddComponent<SyndicateMafia.Client.MafiaFusionRunnerBootstrap>();
            var bootstrapSerialized = new SerializedObject(bootstrap);
            bootstrapSerialized.FindProperty("authorityPrefab").objectReferenceValue = authorityPrefab;
            bootstrapSerialized.FindProperty("playerPrefab").objectReferenceValue = playerPrefab;
            bootstrapSerialized.ApplyModifiedPropertiesWithoutUndo();
#else
            hud.AddComponent<MafiaNoirHUD>();
#endif

            OrganizeSceneHierarchy(root.transform, systems.transform);
            systems.AddComponent<MafiaSceneDirector>();

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.027f, 0.035f, 0.059f);
            RenderSettings.ambientIntensity = 0.15f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.045f, 0.047f, 0.055f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.012f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("The Syndicate Speakeasy scene created at " + ScenePath);
        }


#if PHOTON_FUSION
        private static NetworkObject CreateNetworkPrefab(string objectName, string assetPath, bool isAuthority)
        {
            var temporary = new GameObject(objectName);
            temporary.AddComponent<NetworkObject>();
            if (isAuthority) temporary.AddComponent<MafiaFusionAuthority>();
            else temporary.AddComponent<MafiaPlayerNetworkObject>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(temporary, assetPath);
            Object.DestroyImmediate(temporary);
            if (prefab == null) throw new System.InvalidOperationException("Could not create network prefab: " + assetPath);
            return prefab.GetComponent<NetworkObject>();
        }
#endif


        private static void OrganizeSceneHierarchy(Transform root, Transform systems)
        {
            Transform cameras = CreateGroup("CAMERAS_AND_LIGHTING", root);
            Transform environment = CreateGroup("ENVIRONMENT", root);
            Transform room = CreateGroup("SpeakeasyRoom_Static", environment);
            Transform table = CreateGroup("CircularOakTable", environment);
            Transform seats = CreateGroup("SEATS_CONTAINER", root);

            MoveChild(root, cameras, "Main Camera");
            MoveChild(root, cameras, "GlobalVolume_URP");

            var seatObjects = new System.Collections.Generic.List<Transform>();
            var roomObjects = new System.Collections.Generic.List<Transform>();
            var tableObjects = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child == systems || child == cameras || child == environment || child == seats) continue;
                if (child.name.StartsWith("Seat_")) seatObjects.Add(child);
                else if (child.name.StartsWith("Table_") || child.name == "Circular_Oak_Table" ||
                         child.name.StartsWith("Case_Dossier") || child.name.StartsWith("Dossier_Brass") ||
                         child.name.StartsWith("Whiskey_Glass") || child.name.StartsWith("Ashtray_"))
                    tableObjects.Add(child);
                else roomObjects.Add(child);
            }

            foreach (Transform item in seatObjects) item.SetParent(seats, true);
            foreach (Transform item in roomObjects) item.SetParent(room, true);
            foreach (Transform item in tableObjects) item.SetParent(table, true);

            var wide = new GameObject("CamAnchor_WideTable").transform;
            wide.SetParent(cameras, false);
            wide.position = new Vector3(0f, 3.1f, -10.2f);
            wide.rotation = Quaternion.LookRotation(Vector3.zero - wide.position, Vector3.up);

            var night = new GameObject("CamAnchor_NightCeiling").transform;
            night.SetParent(cameras, false);
            night.position = new Vector3(0f, 6.7f, 0f);
            night.rotation = Quaternion.Euler(90f, 0f, 0f);

            var fpv = CreateGroup("SeatFPV_Anchors", cameras);
            foreach (Transform seat in seats)
            {
                var anchor = new GameObject("Seat_" + seat.name.Substring("Seat_".Length) + "_FPV").transform;
                anchor.SetParent(fpv, false);
                anchor.position = seat.position + seat.forward * 0.18f + Vector3.up * 1.58f;
                anchor.rotation = seat.rotation;
            }

            if (systems.GetComponent<EventSystem>() == null)
            {
                var eventSystemObject = new GameObject("EventSystem");
                eventSystemObject.transform.SetParent(systems, false);
                eventSystemObject.AddComponent<EventSystem>();
                eventSystemObject.AddComponent<StandaloneInputModule>();
            }
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static void MoveChild(Transform source, Transform destination, string childName)
        {
            Transform child = source.Find(childName);
            if (child != null) child.SetParent(destination, true);
        }

        private static void BuildShell(Transform root, Material wall, Material wood, Material glass, Material brass, Material stone)
        {
            Cube("Floor_Substrate", root, new Vector3(0, -0.22f, 0), new Vector3(22, 0.45f, 22), stone);
            // Front wall has a real, open 3.2 m entrance. Side segments leave the passage unobstructed.
            Cube("FrontWall_Left", root, new Vector3(-6.6f, 3.75f, -11), new Vector3(8.8f, 7.5f, 0.5f), wall);
            Cube("FrontWall_Right", root, new Vector3(6.6f, 3.75f, -11), new Vector3(8.8f, 7.5f, 0.5f), wall);
            Cube("FrontWall_Lintel", root, new Vector3(0, 6.0f, -11), new Vector3(4.4f, 3.0f, 0.5f), wall);
            Cube("BackWall_Left", root, new Vector3(-8.0f, 3.75f, 11), new Vector3(6.0f, 7.5f, 0.5f), wall);
            Cube("BackWall_Center", root, new Vector3(0, 3.75f, 11), new Vector3(3.0f, 7.5f, 0.5f), wall);
            Cube("BackWall_BetweenWindows_Left", root, new Vector3(-2.25f, 3.75f, 11), new Vector3(1.5f, 7.5f, 0.5f), wall);
            Cube("BackWall_BetweenWindows_Right", root, new Vector3(2.25f, 3.75f, 11), new Vector3(1.5f, 7.5f, 0.5f), wall);
            Cube("BackWall_Right", root, new Vector3(8.0f, 3.75f, 11), new Vector3(6.0f, 7.5f, 0.5f), wall);
            Cube("BackWall_WindowLintelA", root, new Vector3(-4.0f, 5.95f, 11), new Vector3(2.0f, 3.1f, 0.5f), wall);
            Cube("BackWall_WindowLintelB", root, new Vector3(4.0f, 5.95f, 11), new Vector3(2.0f, 3.1f, 0.5f), wall);
            Cube("BackWall_WindowSillA", root, new Vector3(-4.0f, 0.85f, 11), new Vector3(2.0f, 1.7f, 0.5f), wall);
            Cube("BackWall_WindowSillB", root, new Vector3(4.0f, 0.85f, 11), new Vector3(2.0f, 1.7f, 0.5f), wall);
            Cube("LeftWall", root, new Vector3(-11, 3.75f, 0), new Vector3(0.5f, 7.5f, 22), wall);
            Cube("RightWall", root, new Vector3(11, 3.75f, 0), new Vector3(0.5f, 7.5f, 22), wall);
            Cube("Ceiling_Substrate", root, new Vector3(0, 7.55f, 0), new Vector3(22, 0.35f, 22), wood);

            // Two actual window apertures with glass set back into the wall thickness.
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -4f : 4f;
                Cube("StainedGlass_Window_" + i, root, new Vector3(x, 3.05f, 10.76f), new Vector3(1.78f, 2.18f, 0.08f), glass);
                Cube("WindowFrame_Top_" + i, root, new Vector3(x, 4.4f, 10.65f), new Vector3(2.15f, 0.13f, 0.25f), brass);
                Cube("WindowFrame_Bottom_" + i, root, new Vector3(x, 1.9f, 10.65f), new Vector3(2.15f, 0.13f, 0.25f), brass);
                Cube("WindowFrame_Left_" + i, root, new Vector3(x - 1.0f, 3.05f, 10.65f), new Vector3(0.13f, 2.4f, 0.25f), brass);
                Cube("WindowFrame_Right_" + i, root, new Vector3(x + 1.0f, 3.05f, 10.65f), new Vector3(0.13f, 2.4f, 0.25f), brass);
                Cube("WindowMullion_" + i, root, new Vector3(x, 3.05f, 10.62f), new Vector3(0.07f, 2.15f, 0.18f), brass);
            }

            // The arrival has a visible threshold and a short hallway beyond the open aperture.
            Cube("Entrance_Threshold", root, new Vector3(0, 0.02f, -11.3f), new Vector3(3.4f, 0.12f, 0.8f), brass);
            Cube("Hallway_Floor", root, new Vector3(0, -0.2f, -14.5f), new Vector3(3.5f, 0.35f, 6.5f), stone);
            Cube("Hallway_Left", root, new Vector3(-1.9f, 2.2f, -14.4f), new Vector3(0.25f, 4.4f, 6.2f), wall);
            Cube("Hallway_Right", root, new Vector3(1.9f, 2.2f, -14.4f), new Vector3(0.25f, 4.4f, 6.2f), wall);

            for (int i = 0; i < 6; i++)
            {
                float z = -8.5f + i * 3.3f;
                Cube("LeftWall_Panel_" + i, root, new Vector3(-10.72f, 2.7f, z), new Vector3(0.12f, 3.7f, 1.6f), wood);
                Cube("RightWall_Panel_" + i, root, new Vector3(10.72f, 2.7f, z), new Vector3(0.12f, 3.7f, 1.6f), wood);
            }

            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -9.7f : 9.7f;
                float z = (i % 2 == 0) ? -9.7f : 9.7f;
                Cube("Corner_Pilaster_" + i, root, new Vector3(x, 3.6f, z), new Vector3(0.7f, 7.1f, 0.7f), wood);
                Cube("Corner_Capital_" + i, root, new Vector3(x, 6.9f, z), new Vector3(1.0f, 0.22f, 1.0f), brass);
            }
        }

        private static void BuildRugAndTable(Transform root, Material rug, Material wood, Material darkWood, Material brass, Material leather, Material glow)
        {
            Cylinder("Persian_Rug_Base", root, new Vector3(0, 0.02f, 0), new Vector3(15.5f, 0.08f, 15.5f), rug);
            Cylinder("Rug_Inner_Border", root, new Vector3(0, 0.071f, 0), new Vector3(14.8f, 0.025f, 14.8f), brass);
            Cylinder("Rug_Center_Field", root, new Vector3(0, 0.09f, 0), new Vector3(13.9f, 0.025f, 13.9f), rug);
            Cylinder("Table_Base_Foot", root, new Vector3(0, 0.35f, 0), new Vector3(2.1f, 0.55f, 2.1f), darkWood);
            Cylinder("Table_Pedestal", root, new Vector3(0, 0.76f, 0), new Vector3(1.0f, 0.95f, 1.0f), wood);
            Cylinder("Table_Gold_Rim", root, new Vector3(0, 1.18f, 0), new Vector3(7.55f, 0.12f, 7.55f), brass);
            Cylinder("Circular_Oak_Table", root, new Vector3(0, 1.27f, 0), new Vector3(7.35f, 0.28f, 7.35f), wood);
            Cylinder("Table_Inlay", root, new Vector3(0, 1.418f, 0), new Vector3(6.95f, 0.025f, 6.95f), darkWood);

            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 2.4f, 1.47f, Mathf.Sin(a) * 2.4f);
                var dossier = Cube("Case_Dossier_" + i, root, p, new Vector3(0.72f, 0.045f, 0.48f), leather);
                dossier.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                Cube("Dossier_Brass_Clasp_" + i, root, p + new Vector3(0, 0.03f, 0), new Vector3(0.07f, 0.025f, 0.16f), brass);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f + 0.22f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 1.55f, 1.62f, Mathf.Sin(a) * 1.55f);
                Cylinder("Whiskey_Glass_" + i, root, p, new Vector3(0.20f, 0.34f, 0.20f), glow);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.3f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 2.9f, 1.49f, Mathf.Sin(a) * 2.9f);
                Cylinder("Ashtray_" + i, root, p, new Vector3(0.42f, 0.08f, 0.42f), brass);
            }
        }

        private static void BuildSeats(Transform root, Material leather, Material brass, Material skin, Material suit, Material hat, Material glow, Material mutedMic, Material hoodMat)
        {
            string[] names = { "Vito", "Luca", "Rosa", "Enzo", "Nico", "Sofia", "Marco", "Isabella", "Sal", "Gianna", "Dante", "Mia", "Rocco", "Clara", "Bruno", "Elena" };
            for (int i = 0; i < 16; i++)
            {
                float angle = (i / 16f) * Mathf.PI * 2f - Mathf.PI * 0.5f;
                Vector3 center = new Vector3(Mathf.Cos(angle) * 5.55f, 0, Mathf.Sin(angle) * 5.55f);
                Quaternion facing = Quaternion.LookRotation(-center.normalized, Vector3.up);
                var seat = new GameObject("Seat_" + i.ToString("00"));
                seat.transform.SetParent(root);
                seat.transform.position = center;
                seat.transform.rotation = facing;

                var hit = seat.AddComponent<CapsuleCollider>();
                hit.center = new Vector3(0, 1.0f, 0);
                hit.height = 2.3f;
                hit.radius = 0.62f;
                var marker = seat.AddComponent<MafiaSeatAvatar>();

                Cube("Chair_Seat", seat.transform, new Vector3(0, 0.72f, 0), new Vector3(1.2f, 0.22f, 1.15f), leather);
                Cube("Chair_Back", seat.transform, new Vector3(0, 1.35f, -0.48f), new Vector3(1.2f, 1.25f, 0.2f), leather);
                for (int leg = 0; leg < 4; leg++)
                {
                    float lx = leg < 2 ? -0.48f : 0.48f;
                    float lz = leg % 2 == 0 ? -0.42f : 0.42f;
                    Cube("Chair_Leg", seat.transform, new Vector3(lx, 0.34f, lz), new Vector3(0.12f, 0.72f, 0.12f), brass);
                }

                var avatarRoot = new GameObject("MobsterAvatar");
                avatarRoot.transform.SetParent(seat.transform, false);
                var body = Capsule("Mobster_Body", avatarRoot.transform, new Vector3(0, 1.36f, 0.12f), new Vector3(0.78f, 1.2f, 0.58f), suit);
                body.AddComponent<MafiaAvatarIdleMotion>();
                var head = Sphere("Mobster_Head", avatarRoot.transform, new Vector3(0, 2.25f, 0.16f), new Vector3(0.48f, 0.55f, 0.46f), skin);
                var fedora = new GameObject("Fedora");
                fedora.transform.SetParent(avatarRoot.transform, false);
                Cylinder("Fedora_Brim", fedora.transform, new Vector3(0, 2.57f, 0.15f), new Vector3(0.92f, 0.08f, 0.82f), hat);
                Cylinder("Fedora_Crown", fedora.transform, new Vector3(0, 2.82f, 0.15f), new Vector3(0.62f, 0.45f, 0.58f), hat);
                Cube("Fedora_Band", fedora.transform, new Vector3(0, 2.66f, 0.15f), new Vector3(0.64f, 0.07f, 0.60f), brass);
                Sphere("Left_Eye", avatarRoot.transform, new Vector3(-0.105f, 2.28f, 0.365f), new Vector3(0.055f, 0.055f, 0.035f), hat);
                Sphere("Right_Eye", avatarRoot.transform, new Vector3(0.105f, 2.28f, 0.365f), new Vector3(0.055f, 0.055f, 0.035f), hat);
                var hood = Sphere("Eliminated_Hood", avatarRoot.transform, new Vector3(0, 2.27f, 0.10f), new Vector3(0.60f, 0.72f, 0.57f), hoodMat);
                hood.SetActive(false);
                var mic = Sphere("Microphone_Indicator", avatarRoot.transform, new Vector3(0.43f, 2.0f, 0.30f), new Vector3(0.12f, 0.12f, 0.12f), mutedMic);
                var nameObject = new GameObject("Player_Nameplate");
                nameObject.transform.SetParent(avatarRoot.transform, false);
                nameObject.transform.localPosition = new Vector3(0, 3.18f, 0.18f);
                var nameText = nameObject.AddComponent<TextMesh>();
                nameText.text = names[i].ToUpperInvariant();
                nameText.anchor = TextAnchor.MiddleCenter;
                nameText.alignment = TextAlignment.Center;
                nameText.fontSize = 48;
                nameText.characterSize = 0.055f;
                nameText.color = new Color(0.86f, 0.70f, 0.42f);

                var ring = Cylinder("Selection_Ring", seat.transform, new Vector3(0, 0.08f, 0), new Vector3(1.55f, 0.035f, 1.55f), glow);
                ring.SetActive(false);
                marker.Configure(i + 1, i, names[i], ring, fedora, hood, mic.GetComponent<Renderer>());

                if (i == 0)
                {
                    // The local first-person camera occupies this seat; hide its mannequin but keep its seat anchor.
                    hit.enabled = false;
                    body.SetActive(false); head.SetActive(false);
                    fedora.SetActive(false);
                    hood.SetActive(false);
                    mic.SetActive(false);
                    nameObject.SetActive(false);
                    avatarRoot.transform.Find("Left_Eye").gameObject.SetActive(false);
                    avatarRoot.transform.Find("Right_Eye").gameObject.SetActive(false);
                }
            }
        }

        private static void BuildCeiling(Transform root, Material wood, Material brass, Material glow)
        {
            Cylinder("Chandelier_Ring_Outer", root, new Vector3(0, 6.25f, 0), new Vector3(3.2f, 0.12f, 3.2f), brass);
            Cylinder("Chandelier_Ring_Inner", root, new Vector3(0, 6.08f, 0), new Vector3(2.1f, 0.09f, 2.1f), wood);
            Cylinder("Chandelier_Hub", root, new Vector3(0, 5.92f, 0), new Vector3(0.72f, 0.5f, 0.72f), brass);
            Cylinder("Chandelier_CeilingRose", root, new Vector3(0, 7.34f, 0), new Vector3(0.75f, 0.12f, 0.75f), brass);
            Cube("Chandelier_Stem", root, new Vector3(0, 6.82f, 0), new Vector3(0.12f, 0.9f, 0.12f), brass);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 1.25f, 5.95f, Mathf.Sin(a) * 1.25f);
                Cylinder("Chandelier_Bulb_" + i, root, p, new Vector3(0.18f, 0.38f, 0.18f), glow);
                Cube("Chandelier_Arm_" + i, root, new Vector3(Mathf.Cos(a) * 0.78f, 6.1f, Mathf.Sin(a) * 0.78f), new Vector3(0.85f, 0.08f, 0.08f), brass).transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 8.2f, 6.8f, Mathf.Sin(a) * 8.2f);
                Cube("Ceiling_Beam_" + i, root, p, new Vector3(0.32f, 0.24f, 5.2f), wood).transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
        }

        private static void BuildLighting(Transform root)
        {
            var key = new GameObject("Hero_Table_Spotlight").AddComponent<Light>();
            key.transform.SetParent(root);
            key.type = LightType.Spot;
            key.transform.position = new Vector3(0, 6.25f, 0);
            key.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            key.color = new Color(1f, 0.894f, 0.71f);
            key.intensity = 18f;
            key.range = 18f;
            key.spotAngle = 52f;
            key.innerSpotAngle = 25f;
            key.shadows = LightShadows.Soft;
            key.shadowResolution = LightShadowResolution.VeryHigh;

            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                var lightObject = new GameObject("Wall_Sconce_Light_" + i);
                lightObject.transform.SetParent(root);
                lightObject.transform.position = new Vector3(Mathf.Cos(a) * 9.5f, 3.5f, Mathf.Sin(a) * 9.5f);
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.48f, 0.21f);
                light.intensity = 1.8f;
                light.range = 3.5f;
            }

            var moonObject = new GameObject("Cold_Moonlight_Directional");
            moonObject.transform.SetParent(root);
            moonObject.transform.rotation = Quaternion.Euler(28f, 210f, 0f);
            var moon = moonObject.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.32f, 0.48f, 0.72f);
            moon.intensity = 0.18f;
            moon.shadows = LightShadows.None;

            var windowLightObject = new GameObject("Rain_Window_Blue_Fill");
            windowLightObject.transform.SetParent(root);
            windowLightObject.transform.position = new Vector3(0, 4.3f, 9.8f);
            var windowLight = windowLightObject.AddComponent<Light>();
            windowLight.type = LightType.Point;
            windowLight.color = new Color(0.20f, 0.42f, 0.68f);
            windowLight.intensity = 220f;
            windowLight.range = 9f;
        }

        private static void BuildGlobalVolume(Transform root)
        {
            const string profilePath = "Assets/_SyndicateMafia/Rendering/Speakeasy_GlobalVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "Speakeasy Global Volume Profile";
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.value = 1.15f;
            bloom.intensity.value = 0.22f;
            bloom.scatter.value = 0.65f;
            bloom.tint.value = new Color(1f, 0.941f, 0.831f);

            if (!profile.TryGet(out ColorAdjustments grade)) grade = profile.Add<ColorAdjustments>(true);
            grade.active = true;
            grade.postExposure.value = 0.15f;
            grade.contrast.value = 22f;
            grade.saturation.value = -18f;
            grade.colorFilter.value = new Color(0.961f, 0.969f, 1f);

            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.color.value = new Color(0.008f, 0.012f, 0.02f);
            vignette.intensity.value = 0.42f;
            vignette.smoothness.value = 0.38f;

            if (!profile.TryGet(out FilmGrain grain)) grain = profile.Add<FilmGrain>(true);
            grain.active = true;
            grain.intensity.value = 0.18f;
            grain.response.value = 0.8f;

            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.value = TonemappingMode.ACES;

            EditorUtility.SetDirty(profile);
            var volumeObject = new GameObject("GlobalVolume_URP");
            volumeObject.transform.SetParent(root);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        private static void BuildCamera(Transform root)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(root);
            cameraObject.transform.position = new Vector3(0, 1.68f, -5.45f);
            cameraObject.transform.rotation = Quaternion.LookRotation(new Vector3(0, 1.7f, 0) - cameraObject.transform.position, Vector3.up);
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<PhysicsRaycaster>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            camera.fieldOfView = 67f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 70f;
            camera.allowHDR = true;
            cameraObject.AddComponent<AudioListener>();
        }



        private static void EnsureUrpPipeline()
        {
            EnsureAssetFolder("Assets/_SyndicateMafia/Rendering");
            const string rendererPath = "Assets/_SyndicateMafia/Rendering/Syndicate_URP_Renderer.asset";
            const string pipelinePath = "Assets/_SyndicateMafia/Rendering/Syndicate_URP.asset";

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    renderer.name = "Syndicate URP Renderer";
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name = "Syndicate URP";
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureAssetFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder).Replace("\\", "/");
            string name = Path.GetFileName(assetFolder);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static Material Mat(string name, Color color, float metallic = 0f, float emission = 0f)
        {
            bool urpActive = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            Shader shader = urpActive
                ? (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"))
                : (Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            string safeName = name.Replace(" ", "_").Replace("/", "_");
            string assetPath = "Assets/_SyndicateMafia/Materials/" + safeName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.shader = shader;
            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (emission > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            else material.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            var collider = obj.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return obj;
        }

        private static GameObject Cylinder(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            var collider = obj.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return obj;
        }

        private static GameObject Capsule(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            var collider = obj.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return obj;
        }

        private static GameObject Sphere(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            var collider = obj.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return obj;
        }
    }
}