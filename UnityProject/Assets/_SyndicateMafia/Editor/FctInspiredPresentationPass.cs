using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SyndicateMafia.Presentation;

namespace SyndicateMafia.Editor
{
    /// <summary>
    /// Applies an original mid-century luxury / retro-futurist presentation pass,
    /// inspired by the broad visual language of social deduction games such as First Class Trouble.
    /// No game meshes, textures, logos, or proprietary assets are copied.
    /// </summary>
    public static class FctInspiredPresentationPass
    {
        private const string RootName = "FCT_INSPIRED_PRESENTATION";

        [MenuItem("Syndicate Mafia/Apply Mid-Century Luxury Presentation")]
        public static void Apply()
        {
            Transform sceneRoot = FindSceneRoot();
            if (sceneRoot == null)
            {
                Debug.LogError("No scene root found. Open Scene_SpeakeasyMain and build the Speakeasy scene first.");
                return;
            }

            Transform pass = sceneRoot.Find(RootName);
            if (pass == null)
            {
                pass = new GameObject(RootName).transform;
                Undo.RegisterCreatedObjectUndo(pass.gameObject, "Create presentation pass");
                pass.SetParent(sceneRoot, false);
            }

            ApplyCharacterPass(sceneRoot);
            BuildTableAccents(pass);
            BuildCinematicLighting(pass);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.39f, 0.43f);
            RenderSettings.ambientIntensity = 0.55f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.20f, 0.23f, 0.27f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.006f;

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("Mid-Century Luxury presentation applied. Inspect the scene in Lighting and Game views before Play Mode.");
        }

        private static Transform FindSceneRoot()
        {
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                if (roots[i].name == "THE_SYNDICATE_SPEAKEASY") return roots[i].transform;
            return roots.Length > 0 ? roots[0].transform : null;
        }

        private static void ApplyCharacterPass(Transform root)
        {
            MafiaSeatAvatar[] seats = root.GetComponentsInChildren<MafiaSeatAvatar>(true);
            for (int i = 0; i < seats.Length; i++)
            {
                Transform avatar = seats[i].transform.Find("MobsterAvatar");
                if (avatar == null) continue;
                FctInspiredIdleMotion motion = avatar.GetComponent<FctInspiredIdleMotion>();
                if (motion == null) Undo.AddComponent<FctInspiredIdleMotion>(avatar.gameObject);

                // Slightly more readable, stylized silhouette without replacing the current character rig.
                Transform head = avatar.Find("Mobster_Head");
                if (head != null)
                {
                    Undo.RecordObject(head, "Refine character proportions");
                    head.localScale = Vector3.Scale(head.localScale, new Vector3(1.035f, 1.045f, 1.02f));
                }
            }
        }

        private static void BuildTableAccents(Transform parent)
        {
            Transform table = FindByName(parent.root, "Circular_Oak_Table");
            if (table == null) table = FindByName(parent.root, "Table_Inlay");
            if (table == null) return;

            Material brass = MakeMaterial("FCT_Champagne_Aluminium", new Color(0.72f, 0.57f, 0.32f), 0.72f, 0.18f);
            Material enamel = MakeMaterial("FCT_Teal_Enamel", new Color(0.055f, 0.31f, 0.34f), 0.48f, 0.08f);
            CreateRing(parent, "Table_Champagne_Rim", table.position + Vector3.up * 0.17f, 3.69f, 0.035f, brass);
            CreateRing(parent, "Table_Teal_Inset", table.position + Vector3.up * 0.185f, 3.38f, 0.018f, enamel);

            // Small, evenly spaced inlaid markers add a designed mid-century furniture language.
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                Vector3 p = table.position + new Vector3(Mathf.Cos(a) * 3.48f, 0.205f, Mathf.Sin(a) * 3.48f);
                CreateAccent(parent, "Table_Inlay_Marker_" + i, p, new Vector3(0.075f, 0.018f, 0.16f), brass, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }
        }

        private static void BuildCinematicLighting(Transform parent)
        {
            CreateLight(parent, "FCT_Key_Softbox", new Vector3(-3.8f, 6.1f, -2.4f), new Color(1f, 0.82f, 0.65f), 950f, 62f, 8.5f, new Vector3(0f, 1.2f, 0f));
            CreateLight(parent, "FCT_Fill_Cool", new Vector3(4.2f, 4.8f, 1.4f), new Color(0.58f, 0.78f, 1f), 520f, 78f, 9f, new Vector3(0f, 1.4f, 0f));
            CreateLight(parent, "FCT_Back_Rim", new Vector3(0f, 5.8f, 7.4f), new Color(1f, 0.68f, 0.39f), 720f, 54f, 8f, new Vector3(0f, 1.6f, 0f));
            CreateLight(parent, "FCT_Table_Focus", new Vector3(0f, 5.2f, 0f), new Color(1f, 0.91f, 0.76f), 430f, 88f, 5.8f, new Vector3(0f, 0.9f, 0f));
        }

        private static void CreateLight(Transform parent, string name, Vector3 position, Color color, float intensity, float angle, float range, Vector3 target)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(target - position);
            Light light = go.GetComponent<Light>();
            if (light == null) light = Undo.AddComponent<Light>(go);
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.spotAngle = angle;
            light.range = range;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.42f;
            light.renderMode = LightRenderMode.Auto;
        }

        private static void CreateRing(Transform parent, string name, Vector3 position, float radius, float thickness, Material material)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity;
            MeshFilter filter = go.GetComponent<MeshFilter>();
            if (filter == null) filter = go.AddComponent<MeshFilter>();
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = go.AddComponent<MeshRenderer>();
            filter.sharedMesh = ProceduralMeshGenerator.CreateTorus(radius, thickness, 96, 12);
            renderer.sharedMaterial = material;
        }

        private static void CreateAccent(Transform parent, string name, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (existing == null) go.name = name;
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = rotation;
            go.transform.localScale = scale;
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
        }

        private static Transform FindByName(Transform root, string name)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++) if (all[i].name == name) return all[i];
            return null;
        }

        private static Material MakeMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = "Assets/_SyndicateMafia/Materials/Generated/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                material = new Material(shader) { name = name };
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
