using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using SyndicateMafia.Client;
using SyndicateMafia.Presentation;

namespace SyndicateMafia.Editor
{
    /// <summary>Applies the supplied Master Prompt art direction to the generated speakeasy scene.</summary>
    public static class NoirMasterPromptInstaller
    {
        [MenuItem("Syndicate Mafia/Build Complete Noir Scene (Master Prompt)")]
        public static void BuildCompleteScene()
        {
            SpeakeasySceneBuilder.Build();
            ApplyMasterPromptArtPass();
        }

        [MenuItem("Syndicate Mafia/Apply Master Prompt Art Pass to Open Scene")]
        public static void ApplyMasterPromptArtPass()
        {
            EnsureFolder("Assets/_SyndicateMafia/Materials/Generated");
            NoirMaterialTextureGenerator.Apply("Mahogany", "Mahogany_Grain", 0, Color.white);
            NoirMaterialTextureGenerator.Apply("Dark_walnut", "Dark_Walnut_Grain", 0, Color.white);
            NoirMaterialTextureGenerator.Apply("Oxblood_leather", "Oxblood_Tufted_Leather", 3, Color.white);
            NoirMaterialTextureGenerator.Apply("Midnight_suit", "Midnight_Pinstripe_Wool", 2, Color.white);
            NoirMaterialTextureGenerator.Apply("Antique_brass", "Aged_ArtDeco_Brass", 4, Color.white);
            Material felt = NoirMaterialTextureGenerator.CreateFeltMaterial();

            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            int avatarCount = 0, nameplates = 0;
            for (int r = 0; r < roots.Length; r++)
            {
                MafiaSeatAvatar[] seats = roots[r].GetComponentsInChildren<MafiaSeatAvatar>(true);
                for (int i = 0; i < seats.Length; i++)
                {
                    MafiaSeatAvatar seat = seats[i];
                    Transform avatar = seat.transform.Find("MobsterAvatar");
                    if (avatar == null) continue;
                    UpgradeAvatar(avatar, seat);
                    avatarCount++;
                    Transform plate = avatar.Find("Player_Nameplate");
                    if (plate != null) nameplates++;
                }
            }

            ApplyRoomMaterials(felt);
            UpgradeChandelier();
            UpgradeLighting();
            AddAtmosphereParticles();
            AddPressedTinCeiling();
            InstallCameraAndNameplates();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("Master Prompt art pass applied. Sculpted avatars: " + avatarCount + ", framed nameplates: " + nameplates + ". Review the Scene and Console before Play Mode.");
        }

        private static void UpgradeAvatar(Transform avatar, MafiaSeatAvatar seat)
        {
            ReplaceMesh(avatar.Find("Mobster_Body"), ProceduralMeshGenerator.CreateTailoredTorso());
            ReplaceMesh(avatar.Find("Mobster_Head"), ProceduralMeshGenerator.CreateSculptedHead());
            Transform brim = avatar.Find("Fedora/Fedora_Brim");
            Transform crown = avatar.Find("Fedora/Fedora_Crown");
            ReplaceMesh(brim, ProceduralMeshGenerator.CreateFedoraBrim());
            ReplaceMesh(crown, ProceduralMeshGenerator.CreateFedoraCrown());
            if (brim != null) brim.localScale = new Vector3(.92f, 2f, .82f);
            if (crown != null) crown.localScale = new Vector3(.86f, 1f, .86f);

            Material shirt = MakeMaterial("Ivory_Dress_Shirt", new Color(.78f,.73f,.62f), .05f);
            Material tie = MakeMaterial("Burgundy_Silk_Tie", new Color(.25f,.025f,.045f), .25f);
            Material skin = FindMaterial("Warm_porcelain");
            EnsureCube(avatar, "Shirt_Collar_Left", new Vector3(-.105f,1.91f,.36f), new Vector3(.19f,.12f,.055f), shirt).transform.localRotation = Quaternion.Euler(0,0,-22f);
            EnsureCube(avatar, "Shirt_Collar_Right", new Vector3(.105f,1.91f,.36f), new Vector3(.19f,.12f,.055f), shirt).transform.localRotation = Quaternion.Euler(0,0,22f);
            EnsureCube(avatar, "Silk_Tie_Knot", new Vector3(0,1.86f,.405f), new Vector3(.085f,.10f,.055f), tie);
            EnsureCube(avatar, "Silk_Tie_Body", new Vector3(0,1.62f,.405f), new Vector3(.105f,.39f,.045f), tie);
            EnsureCube(avatar, "Tailored_Lapel_Left", new Vector3(-.18f,1.68f,.39f), new Vector3(.12f,.42f,.045f), shirt).transform.localRotation = Quaternion.Euler(0,0,-24f);
            EnsureCube(avatar, "Tailored_Lapel_Right", new Vector3(.18f,1.68f,.39f), new Vector3(.12f,.42f,.045f), shirt).transform.localRotation = Quaternion.Euler(0,0,24f);
            EnsureCapsule(avatar, "Left_Sleeve", new Vector3(-.42f,1.37f,.22f), new Vector3(.19f,.54f,.19f), FindMaterial("Midnight_suit"));
            EnsureCapsule(avatar, "Right_Sleeve", new Vector3(.42f,1.37f,.22f), new Vector3(.19f,.54f,.19f), FindMaterial("Midnight_suit"));
            EnsureSphere(avatar, "Left_Cuff", new Vector3(-.42f,1.02f,.39f), new Vector3(.15f,.09f,.15f), shirt);
            EnsureSphere(avatar, "Right_Cuff", new Vector3(.42f,1.02f,.39f), new Vector3(.15f,.09f,.15f), shirt);
            EnsureSphere(avatar, "Sculpted_Nose", new Vector3(0,2.22f,.405f), new Vector3(.075f,.11f,.09f), skin);

            Transform plate = avatar.Find("Player_Nameplate");
            if (plate != null)
            {
                EnsureCube(plate, "Nameplate_GoldFrame", Vector3.zero + new Vector3(0,0,-.045f),
                    new Vector3(.94f,.22f,.045f), FindMaterial("Antique_brass"));
                EnsureCube(plate, "Nameplate_Backing", new Vector3(0,0,-.014f),
                    new Vector3(.89f,.17f,.045f), MakeMaterial("Smoked_Obsidian", new Color(.012f,.016f,.024f), .55f));
                NoirNameplateUI ui = plate.GetComponent<NoirNameplateUI>();
                if (ui == null) Undo.AddComponent<NoirNameplateUI>(plate.gameObject);
                ui = plate.GetComponent<NoirNameplateUI>();
                ui.SetText(seat.DisplayName);
            }
            if (avatar.GetComponent<NoirVisualController>() == null)
                Undo.AddComponent<NoirVisualController>(avatar.gameObject);
        }

        private static void ApplyRoomMaterials(Material felt)
        {
            Transform table = FindTransform("Table_Inlay");
            if (table != null && table.GetComponent<Renderer>() != null)
                table.GetComponent<Renderer>().sharedMaterial = felt;
            SetMaterial("Persian_Rug_Base", FindMaterial("Oxblood_leather"));
            SetMaterial("Rug_Center_Field", FindMaterial("Oxblood_leather"));
            SetMaterial("Table_Gold_Rim", FindMaterial("Antique_brass"));
            SetMaterial("Chandelier_Ring_Outer", FindMaterial("Antique_brass"));
            SetMaterial("Chandelier_Ring_Inner", FindMaterial("Dark_walnut"));
            SetMaterial("Chandelier_Hub", FindMaterial("Antique_brass"));
            SetMaterial("Ceiling_Substrate", FindMaterial("Dark_walnut"));
        }

        private static void UpgradeChandelier()
        {
            ReplaceMesh(FindTransform("Chandelier_Ring_Outer"), ProceduralMeshGenerator.CreateTorus(1f,.045f,96,16));
            ReplaceMesh(FindTransform("Chandelier_Ring_Inner"), ProceduralMeshGenerator.CreateTorus(1f,.045f,96,16));
            Transform outer = FindTransform("Chandelier_Ring_Outer");
            Transform inner = FindTransform("Chandelier_Ring_Inner");
            if (outer != null) outer.localScale = new Vector3(3.2f,1f,3.2f);
            if (inner != null) inner.localScale = new Vector3(2.1f,1f,2.1f);

            Transform pedestal = FindTransform("Table_Pedestal");
            ReplaceMesh(pedestal, ProceduralMeshGenerator.CreateTablePedestal());
            if (pedestal != null) { pedestal.localPosition = new Vector3(0,.22f,0); pedestal.localScale = new Vector3(.62f,1f,.62f); }

            Material crystal = MakeGlassMaterial();
            for (int i = 0; i < 10; i++)
            {
                Transform glass = FindTransform("Whiskey_Glass_" + i);
                if (glass == null) continue;
                ReplaceMesh(glass, ProceduralMeshGenerator.CreateWhiskeyTumbler());
                glass.localPosition = new Vector3(glass.localPosition.x,1.47f,glass.localPosition.z);
                glass.localScale = new Vector3(1.75f,1.75f,1.75f);
                Renderer renderer = glass.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial = crystal;
            }

            Transform root = FindTransform("THE_SYNDICATE_SPEAKEASY");
            if (root != null)
            {
                Transform decanter = root.Find("Whiskey_Decanter");
                if (decanter == null) {
                    GameObject go = new GameObject("Whiskey_Decanter");
                    go.transform.SetParent(root,false);
                    decanter = go.transform;
                }
                decanter.localPosition = new Vector3(0,1.46f,0);
                decanter.localScale = new Vector3(1.55f,1.45f,1.55f);
                if (decanter.GetComponent<MeshFilter>() == null) decanter.gameObject.AddComponent<MeshFilter>();
                if (decanter.GetComponent<MeshRenderer>() == null) decanter.gameObject.AddComponent<MeshRenderer>();
                ReplaceMesh(decanter, ProceduralMeshGenerator.CreateWhiskeyDecanter());
                decanter.GetComponent<Renderer>().sharedMaterial = crystal;
                EnsureCylinder(decanter,"Decanter_Amber_Whiskey",new Vector3(0,.10f,0),new Vector3(.105f,.09f,.105f),
                    MakeMaterial("Amber_Whiskey",new Color(.48f,.19f,.045f),.05f));
            }
        }

        private static Material MakeGlassMaterial()
        {
            Material glass = MakeMaterial("Crystal_Glass",new Color(.72f,.84f,.92f,.30f),.18f);
            if (glass.HasProperty("_Surface")) glass.SetFloat("_Surface",1f);
            if (glass.HasProperty("_Blend")) glass.SetFloat("_Blend",0f);
            if (glass.HasProperty("_ZWrite")) glass.SetFloat("_ZWrite",0f);
            if (glass.HasProperty("_SrcBlend")) glass.SetFloat("_SrcBlend",5f);
            if (glass.HasProperty("_DstBlend")) glass.SetFloat("_DstBlend",10f);
            if (glass.HasProperty("_AlphaClip")) glass.SetFloat("_AlphaClip",0f);
            glass.SetOverrideTag("RenderType","Transparent");
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(glass);
            return glass;
        }

        private static void UpgradeLighting()
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l.name == "Hero_Table_Spotlight") {
                    l.intensity = 28f; l.spotAngle = 115f; l.innerSpotAngle = 52f;
                    l.color = new Color(1f,.894f,.71f); l.shadows = LightShadows.Soft;
                    l.shadowResolution = LightShadowResolution.VeryHigh;
                } else if (l.name.StartsWith("Wall_Sconce_Light_")) {
                    l.intensity = 2.4f; l.range = 5.5f; l.color = new Color(1f,.60f,.27f);
                } else if (l.name == "Cold_Moonlight_Directional") {
                    l.intensity = .35f; l.color = new Color(.22f,.35f,.55f);
                } else if (l.name == "Rain_Window_Blue_Fill") {
                    l.intensity = .35f; l.range = 9f; l.color = new Color(.22f,.35f,.55f);
                }
            }
            Transform root = FindTransform("THE_SYNDICATE_SPEAKEASY");
            if (root == null) root = SceneManager.GetActiveScene().GetRootGameObjects().Length > 0 ?
                SceneManager.GetActiveScene().GetRootGameObjects()[0].transform : null;
            if (root == null) return;
            Material brass = FindMaterial("Antique_brass");
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * .5f;
                Vector3 p = new Vector3(Mathf.Cos(a)*9.5f,3.5f,Mathf.Sin(a)*9.5f);
                GameObject bracket = EnsureCube(root, "ArtDeco_Sconce_Bracket_" + i, p, new Vector3(.28f,.5f,.16f), brass);
                bracket.transform.localRotation = Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
            }
        }

        private static void AddAtmosphereParticles()
        {
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i].name.StartsWith("Ashtray_")) continue;
                Transform parent = all[i];
                if (parent.Find("Cigar_Smoke") != null) continue;
                GameObject smoke = new GameObject("Cigar_Smoke");
                smoke.transform.SetParent(parent,false);
                smoke.transform.localPosition = new Vector3(0,.18f,0);
                ParticleSystem ps = smoke.AddComponent<ParticleSystem>();
                var main = ps.main; main.loop = true; main.startLifetime = 4.5f;
                main.startSpeed = .10f; main.startSize = new ParticleSystem.MinMaxCurve(.025f,.065f);
                main.startColor = new Color(.68f,.70f,.72f,.18f); main.maxParticles = 48;
                var emission = ps.emission; emission.rateOverTime = 2.2f;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = .025f;
                var noise = ps.noise; noise.enabled = true; noise.strength = .12f; noise.frequency = .35f;
                var color = ps.colorOverLifetime; color.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(.65f,.68f,.72f),0), new GradientColorKey(new Color(.45f,.48f,.52f),1) },
                    new[] { new GradientAlphaKey(.12f,0), new GradientAlphaKey(.07f,.55f), new GradientAlphaKey(0,1) });
                color.color = g;
            }
            Transform root = FindTransform("THE_SYNDICATE_SPEAKEASY");
            if (root != null && root.Find("Chandelier_Dust_Motes") == null)
            {
                GameObject dust = new GameObject("Chandelier_Dust_Motes");
                dust.transform.SetParent(root,false); dust.transform.localPosition = new Vector3(0,4.1f,0);
                ParticleSystem ps = dust.AddComponent<ParticleSystem>();
                var main = ps.main; main.loop = true; main.startLifetime = 8f; main.startSpeed = .025f;
                main.startSize = new ParticleSystem.MinMaxCurve(.008f,.022f);
                main.startColor = new Color(.95f,.78f,.49f,.45f); main.maxParticles = 100;
                var emission = ps.emission; emission.rateOverTime = 12f;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(9f,3f,9f);
            }
        }

        private static void AddPressedTinCeiling()
        {
            Transform root = FindTransform("THE_SYNDICATE_SPEAKEASY");
            if (root == null) return;
            Material tin = MakeMaterial("Pressed_Tin_Ceiling", new Color(.35f,.27f,.17f), .62f);
            // Use the generated Art-Deco brass/tin relief texture on a set of shallow ceiling coffers.
            NoirMaterialTextureGenerator.Apply("Pressed_Tin_Ceiling", "Pressed_Tin_Coffers", 4, Color.white);
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                    EnsureCube(root, "PressedTin_Coffer_" + (x+1) + "_" + (z+1),
                        new Vector3(x*3.0f,7.31f,z*3.0f), new Vector3(2.55f,.035f,2.55f), tin);
        }

        private static void InstallCameraAndNameplates()
        {
            Transform systems = FindTransform("SYSTEMS");
            if (systems != null && systems.GetComponent<CinematicCameraDirector>() == null)
                Undo.AddComponent<CinematicCameraDirector>(systems.gameObject);
            MafiaSeatAvatar[] seats = Object.FindObjectsByType<MafiaSeatAvatar>(FindObjectsSortMode.None);
            for (int i = 0; i < seats.Length; i++)
            {
                Transform plate = seats[i].transform.Find("MobsterAvatar/Player_Nameplate");
                if (plate == null) continue;
                NoirNameplateUI ui = plate.GetComponent<NoirNameplateUI>();
                if (ui == null) ui = Undo.AddComponent<NoirNameplateUI>(plate.gameObject);
                ui.SetText(seats[i].DisplayName);
            }
        }

        private static void ReplaceMesh(Transform target, Mesh mesh)
        {
            if (target == null) return;
            MeshFilter filter = target.GetComponent<MeshFilter>();
            if (filter == null) filter = target.gameObject.AddComponent<MeshFilter>();
            string meshPath = "Assets/_SyndicateMafia/Materials/Generated/" + mesh.name + ".asset";
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (saved == null) {
                AssetDatabase.CreateAsset(mesh, meshPath);
                saved = mesh;
            } else if (mesh != saved) {
                Object.DestroyImmediate(mesh);
            }
            filter.sharedMesh = saved;
        }

        private static GameObject EnsureCube(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        {
            Transform found = parent.Find(name);
            GameObject obj;
            if (found != null) obj = found.gameObject;
            else {
                obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.name = name; obj.transform.SetParent(parent,false);
                Collider c = obj.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
            }
            obj.transform.localPosition = pos; obj.transform.localScale = scale;
            Renderer renderer = obj.GetComponent<Renderer>(); if (renderer != null && material != null) renderer.sharedMaterial = material;
            return obj;
        }

        private static GameObject EnsureCapsule(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        {
            Transform found = parent.Find(name);
            GameObject obj = found != null ? found.gameObject : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            obj.name = name; obj.transform.SetParent(parent,false); obj.transform.localPosition = pos; obj.transform.localScale = scale;
            Collider c = obj.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
            if (material != null) obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        private static GameObject EnsureCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        {
            Transform found = parent.Find(name);
            GameObject obj = found != null ? found.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name; obj.transform.SetParent(parent,false); obj.transform.localPosition = pos; obj.transform.localScale = scale;
            Collider c = obj.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
            if (material != null) obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        private static GameObject EnsureSphere(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        {
            Transform found = parent.Find(name);
            GameObject obj = found != null ? found.gameObject : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = name; obj.transform.SetParent(parent,false); obj.transform.localPosition = pos; obj.transform.localScale = scale;
            Collider c = obj.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
            if (material != null) obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        private static void SetMaterial(string objectName, Material material)
        {
            Transform t = FindTransform(objectName);
            if (t != null && material != null && t.GetComponent<Renderer>() != null) t.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Transform FindTransform(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.transform : null;
        }

        private static Material FindMaterial(string file)
        {
            return AssetDatabase.LoadAssetAtPath<Material>("Assets/_SyndicateMafia/Materials/" + file + ".mat");
        }

        private static Material MakeMaterial(string file, Color color, float metallic)
        {
            string path = "Assets/_SyndicateMafia/Materials/" + file + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name=file };
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic",metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\","/");
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,System.IO.Path.GetFileName(path));
        }
    }
}