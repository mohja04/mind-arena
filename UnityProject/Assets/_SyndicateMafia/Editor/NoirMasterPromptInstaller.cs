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
            NoirMaterialTextureGenerator.Apply("Persian_rug", "Persian_Rug_Woven_Medallion", 5, Color.white);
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
            BuildBackBarAndWindowDressing();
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
            ApplyCharacterIdentity(avatar, seat);

            Transform plate = avatar.Find("Player_Nameplate");
            if (plate != null)
            {
                EnsureCube(plate, "Nameplate_GoldFrame", Vector3.zero + new Vector3(0,0,-.09f),
                    new Vector3(.94f,.22f,.045f), FindMaterial("Antique_brass"));
                EnsureCube(plate, "Nameplate_Backing", new Vector3(0,0,-.045f),
                    new Vector3(.89f,.17f,.045f), MakeMaterial("Smoked_Obsidian", new Color(.012f,.016f,.024f), .55f));
                NoirNameplateUI ui = plate.GetComponent<NoirNameplateUI>();
                if (ui == null) Undo.AddComponent<NoirNameplateUI>(plate.gameObject);
                ui = plate.GetComponent<NoirNameplateUI>();
                ui.SetText(seat.DisplayName);
            }
            if (avatar.GetComponent<NoirVisualController>() == null)
                Undo.AddComponent<NoirVisualController>(avatar.gameObject);
        }

        private static void ApplyCharacterIdentity(Transform avatar, MafiaSeatAvatar seat)
        {
            int index = Mathf.Clamp(seat.SeatIndex,0,15);
            Color[] suitPalette = {
                new Color(.78f,.80f,.82f), new Color(.58f,.62f,.68f), new Color(.34f,.39f,.47f),
                new Color(.68f,.60f,.49f), new Color(.43f,.18f,.20f), new Color(.18f,.28f,.27f),
                new Color(.72f,.69f,.61f), new Color(.27f,.30f,.36f)
            };
            Color[] tiePalette = {
                new Color(.42f,.035f,.055f), new Color(.07f,.12f,.17f), new Color(.42f,.27f,.10f),
                new Color(.15f,.20f,.16f), new Color(.29f,.07f,.12f), new Color(.16f,.13f,.22f),
                new Color(.52f,.36f,.18f), new Color(.10f,.10f,.11f)
            };
            Color[] skinPalette = {
                new Color(.68f,.48f,.36f), new Color(.53f,.34f,.25f),
                new Color(.77f,.59f,.46f), new Color(.39f,.25f,.19f)
            };
            Material baseSuit = FindMaterial("Midnight_suit");
            Material suit = CreateTintedVariant("Suit_Seat_" + index.ToString("00"),baseSuit,suitPalette[index % suitPalette.Length]);
            Material skin = CreateTintedVariant("Skin_Seat_" + index.ToString("00"),FindMaterial("Warm_porcelain"),skinPalette[index % skinPalette.Length]);
            Material tie = CreateTintedVariant("Tie_Seat_" + index.ToString("00"),MakeMaterial("Burgundy_Silk_Tie",new Color(.25f,.025f,.045f),.25f),tiePalette[index % tiePalette.Length]);
            Material hair = MakeMaterial("Noir_Hair",new Color(.018f,.014f,.013f),.05f);
            Material brass = FindMaterial("Antique_brass");

            Transform body = avatar.Find("Mobster_Body");
            if (body != null && body.GetComponent<Renderer>() != null)
                body.GetComponent<Renderer>().sharedMaterial = suit;
            Transform head = avatar.Find("Mobster_Head");
            if (head != null && head.GetComponent<Renderer>() != null)
                head.GetComponent<Renderer>().sharedMaterial = skin;
            Transform fedora = avatar.Find("Fedora");
            if (fedora != null)
            {
                Transform crown = fedora.Find("Fedora_Crown");
                Transform brim = fedora.Find("Fedora_Brim");
                if (crown != null && crown.GetComponent<Renderer>() != null) crown.GetComponent<Renderer>().sharedMaterial = hair;
                if (brim != null && brim.GetComponent<Renderer>() != null) brim.GetComponent<Renderer>().sharedMaterial = hair;
                Transform band = fedora.Find("Fedora_Band");
                if (band != null && band.GetComponent<Renderer>() != null)
                    band.GetComponent<Renderer>().sharedMaterial = (index % 3 == 0) ? brass : tie;
            }

            string[] sleeves = { "Left_Sleeve", "Right_Sleeve" };
            for (int i=0;i<sleeves.Length;i++) {
                Transform sleeve=avatar.Find(sleeves[i]);
                if(sleeve!=null && sleeve.GetComponent<Renderer>()!=null) sleeve.GetComponent<Renderer>().sharedMaterial=suit;
            }
            string[] lapels = { "Tailored_Lapel_Left", "Tailored_Lapel_Right" };
            for (int i=0;i<lapels.Length;i++) {
                Transform lapel=avatar.Find(lapels[i]);
                if(lapel!=null && lapel.GetComponent<Renderer>()!=null) lapel.GetComponent<Renderer>().sharedMaterial=suit;
            }
            string[] tieParts = { "Silk_Tie_Knot", "Silk_Tie_Body" };
            for (int i=0;i<tieParts.Length;i++) {
                Transform part=avatar.Find(tieParts[i]);
                if(part!=null && part.GetComponent<Renderer>()!=null) part.GetComponent<Renderer>().sharedMaterial=tie;
            }
            string[] skinParts = { "Sculpted_Nose", "Left_Ear", "Right_Ear" };
            for (int i=0;i<skinParts.Length;i++) {
                Transform part=avatar.Find(skinParts[i]);
                if(part!=null && part.GetComponent<Renderer>()!=null) part.GetComponent<Renderer>().sharedMaterial=skin;
            }

            EnsureSphere(avatar,"Left_Ear",new Vector3(-.245f,2.24f,.145f),new Vector3(.09f,.16f,.12f),skin);
            EnsureSphere(avatar,"Right_Ear",new Vector3(.245f,2.24f,.145f),new Vector3(.09f,.16f,.12f),skin);
            EnsureCube(avatar,"Left_Eyebrow",new Vector3(-.105f,2.385f,.365f),new Vector3(.14f,.026f,.035f),hair).transform.localRotation=Quaternion.Euler(0,0,7f);
            EnsureCube(avatar,"Right_Eyebrow",new Vector3(.105f,2.385f,.365f),new Vector3(.14f,.026f,.035f),hair).transform.localRotation=Quaternion.Euler(0,0,-7f);
            EnsureCube(avatar,"Mouth_Line",new Vector3(0,2.105f,.385f),new Vector3(.105f,.014f,.018f),hair);

            for(int b=0;b<4;b++)
                EnsureSphere(avatar,"Shirt_Button_"+b,new Vector3(.12f,1.78f-b*.085f,.414f),new Vector3(.025f,.025f,.018f),brass);
            EnsureCube(avatar,"Silk_Pocket_Square",new Vector3(-.255f,1.82f,.385f),new Vector3(.12f,.075f,.035f),tie);
            EnsureCube(avatar,"Vest_Front",new Vector3(0,1.49f,.375f),new Vector3(.34f,.48f,.035f),tie);

            // Character silhouettes and accessories vary by seat so the table is not sixteen copies.
            if(index % 4 == 1 || index % 4 == 3)
            {
                EnsureSphere(avatar,"Moustache_Left",new Vector3(-.055f,2.16f,.405f),new Vector3(.09f,.035f,.04f),hair);
                EnsureSphere(avatar,"Moustache_Right",new Vector3(.055f,2.16f,.405f),new Vector3(.09f,.035f,.04f),hair);
            }
            if(index % 5 == 2)
            {
                EnsureCube(avatar,"Spectacle_Left",new Vector3(-.105f,2.285f,.408f),new Vector3(.16f,.105f,.025f),brass);
                EnsureCube(avatar,"Spectacle_Right",new Vector3(.105f,2.285f,.408f),new Vector3(.16f,.105f,.025f),brass);
                EnsureCube(avatar,"Spectacle_Bridge",new Vector3(0,2.29f,.418f),new Vector3(.055f,.018f,.018f),brass);
            }
            if(index % 4 == 0)
            {
                GameObject cigar=EnsureCylinder(avatar,"Cigar_Prop",new Vector3(.48f,1.06f,.35f),new Vector3(.035f,.24f,.035f),MakeMaterial("Cigar_Wrapper",new Color(.22f,.09f,.035f),.05f));
                cigar.transform.localRotation=Quaternion.Euler(0,0,90f);
                EnsureSphere(avatar,"Cigar_Ember",new Vector3(.72f,1.06f,.35f),new Vector3(.035f,.035f,.035f),MakeMaterial("Cigar_Ember_Glow",new Color(1f,.19f,.025f),.05f));
            }
        }

        private static Material CreateTintedVariant(string name, Material source, Color tint)
        {
            if(source==null) return null;
            string path="Assets/_SyndicateMafia/Materials/Generated/"+name+".mat";
            Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null) {
                material=new Material(source) { name=name };
                AssetDatabase.CreateAsset(material,path);
            }
            material.color=tint;
            if(material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",tint);
            if(material.HasProperty("_Color")) material.SetColor("_Color",tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ApplyRoomMaterials(Material felt)
        {
            Transform table = FindTransform("Table_Inlay");
            if (table != null && table.GetComponent<Renderer>() != null)
                table.GetComponent<Renderer>().sharedMaterial = felt;
            SetMaterial("Persian_Rug_Base", FindMaterial("Persian_rug"));
            SetMaterial("Rug_Center_Field", FindMaterial("Persian_rug"));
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

        private static void BuildBackBarAndWindowDressing()
        {
            Transform root = FindTransform("THE_SYNDICATE_SPEAKEASY");
            if(root==null) return;
            Material mahogany=FindMaterial("Mahogany");
            Material walnut=FindMaterial("Dark_walnut");
            Material brass=FindMaterial("Antique_brass");
            Material leather=FindMaterial("Oxblood_leather");
            Material mirror=MakeMaterial("BackBar_Smoked_Mirror",new Color(.12f,.17f,.19f),.82f);
            Material bottleLabel=MakeMaterial("BackBar_Bottle_Label",new Color(.68f,.48f,.22f),.32f);
            Material[] bottleMaterials = {
                MakeMaterial("Bottle_Emerald_Glass",new Color(.035f,.17f,.095f),.28f),
                MakeMaterial("Bottle_Amber_Glass",new Color(.36f,.13f,.025f),.25f),
                MakeMaterial("Bottle_Black_Glass",new Color(.035f,.045f,.055f),.42f)
            };

            EnsureCube(root,"BackBar_Main_Counter",new Vector3(-9.55f,.60f,0),new Vector3(1.15f,1.15f,7.25f),mahogany);
            EnsureCube(root,"BackBar_Counter_Top",new Vector3(-9.48f,1.22f,0),new Vector3(1.42f,.16f,7.5f),walnut);
            EnsureCube(root,"BackBar_Brass_Front_Rail",new Vector3(-8.96f,.54f,0),new Vector3(.055f,.08f,7.15f),brass);
            EnsureCube(root,"BackBar_Foot_Rail",new Vector3(-8.78f,.22f,0),new Vector3(.07f,.07f,6.6f),brass);
            EnsureCube(root,"BackBar_Mirror_Back",new Vector3(-10.78f,3.02f,0),new Vector3(.10f,3.15f,6.8f),walnut);
            EnsureCube(root,"BackBar_Mirror",new Vector3(-10.71f,3.12f,0),new Vector3(.025f,2.35f,5.85f),mirror);
            for(int shelf=0;shelf<3;shelf++)
            {
                float y=1.95f+shelf*.93f;
                EnsureCube(root,"BackBar_Shelf_"+shelf,new Vector3(-10.38f,y,0),new Vector3(.58f,.10f,6.35f),mahogany);
                EnsureCube(root,"BackBar_Shelf_Trim_"+shelf,new Vector3(-10.06f,y+.045f,0),new Vector3(.045f,.07f,6.35f),brass);
            }

            for(int i=0;i<15;i++)
            {
                int row=i/5, column=i%5;
                Transform bottle=root.Find("BackBar_Bottle_"+i);
                if(bottle==null) {
                    GameObject go=new GameObject("BackBar_Bottle_"+i);
                    go.transform.SetParent(root,false);
                    bottle=go.transform;
                }
                bottle.localPosition=new Vector3(-10.22f,2.03f+row*.93f,-2.48f+column*1.22f);
                bottle.localRotation=Quaternion.Euler(0,(i%3)*9f,0);
                bottle.localScale=new Vector3(1.28f,1.35f,1.28f);
                if(bottle.GetComponent<MeshFilter>()==null) bottle.gameObject.AddComponent<MeshFilter>();
                if(bottle.GetComponent<MeshRenderer>()==null) bottle.gameObject.AddComponent<MeshRenderer>();
                ReplaceMesh(bottle,ProceduralMeshGenerator.CreateWhiskeyDecanter());
                bottle.GetComponent<Renderer>().sharedMaterial=bottleMaterials[i%3];
                EnsureCube(bottle,"Bottle_Label",new Vector3(.082f,.115f,0),new Vector3(.012f,.085f,.09f),bottleLabel);
                EnsureCylinder(bottle,"Bottle_Stopper",new Vector3(0,.355f,0),new Vector3(.035f,.035f,.035f),brass);
            }

            // Four upholstered bar stools and a brass foot ring.
            for(int i=0;i<4;i++)
            {
                float z=-2.65f+i*1.75f;
                EnsureCylinder(root,"BarStool_Base_"+i,new Vector3(-8.15f,.08f,z),new Vector3(.36f,.10f,.36f),brass);
                EnsureCylinder(root,"BarStool_Pedestal_"+i,new Vector3(-8.15f,.39f,z),new Vector3(.10f,.58f,.10f),brass);
                EnsureCylinder(root,"BarStool_Seat_"+i,new Vector3(-8.15f,.73f,z),new Vector3(.46f,.12f,.46f),leather);
                EnsureCube(root,"BarStool_Back_"+i,new Vector3(-8.15f,1.02f,z-.18f),new Vector3(.46f,.42f,.12f),leather);
            }

            // Heavy velvet curtains frame the rain-streaked rear windows.
            float[] curtainXs={-5.18f,-2.82f,2.82f,5.18f};
            for(int i=0;i<curtainXs.Length;i++)
            {
                EnsureCube(root,"Velvet_Window_Drape_"+i,new Vector3(curtainXs[i],3.05f,10.48f),
                    new Vector3(.48f,2.72f,.18f),leather);
                EnsureCube(root,"Velvet_Drape_Tieback_"+i,new Vector3(curtainXs[i],2.65f,10.34f),
                    new Vector3(.54f,.065f,.22f),brass);
            }
            EnsureCube(root,"Window_Curtain_Rod",new Vector3(0,4.55f,10.38f),new Vector3(10.8f,.055f,.055f),brass);

            GameObject sign=root.Find("BackWall_Speakeasy_Sign")!=null?root.Find("BackWall_Speakeasy_Sign").gameObject:new GameObject("BackWall_Speakeasy_Sign");
            sign.transform.SetParent(root,false);
            sign.transform.localPosition=new Vector3(0,5.15f,10.68f);
            sign.transform.localRotation=Quaternion.Euler(0,180f,0);
            TextMesh textMesh=sign.GetComponent<TextMesh>();
            if(textMesh==null) textMesh=sign.AddComponent<TextMesh>();
            textMesh.text="THE SYNDICATE";
            textMesh.anchor=TextAnchor.MiddleCenter;
            textMesh.alignment=TextAlignment.Center;
            textMesh.fontSize=96;
            textMesh.characterSize=.075f;
            textMesh.color=new Color(.82f,.64f,.34f);
            textMesh.fontStyle=FontStyle.Bold;
            EnsureCube(root,"BackWall_Sign_Plaque",new Vector3(0,5.15f,10.82f),new Vector3(4.6f,.68f,.12f),walnut);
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