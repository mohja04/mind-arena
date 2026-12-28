using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SyndicateMafia.Client;

namespace SyndicateMafia.Editor
{
    /// <summary>Production menu entry that builds the scene and installs the noir presentation controllers.</summary>
    public static class SpeakeasySceneBuilderEditor
    {
        [MenuItem("Syndicate Mafia/Build AAA Noir Speakeasy Scene")]
        public static void BuildAaaNoirScene()
        {
            SpeakeasySceneBuilder.Build();
            InstallPresentationControllers();
        }

        [MenuItem("Syndicate Mafia/Install Noir Presentation Controllers")]
        public static void InstallPresentationControllers()
        {
            int avatarCount = 0;
            int nameplateCount = 0;
            GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                MafiaSeatAvatar[] seats = roots[i].GetComponentsInChildren<MafiaSeatAvatar>(true);
                for (int s = 0; s < seats.Length; s++)
                {
                    MafiaSeatAvatar seat = seats[s];
                    Transform avatar = seat.transform.Find("MobsterAvatar");
                    if (avatar == null) continue;
                    if (avatar.GetComponent<NoirVisualController>() == null)
                        Undo.AddComponent<NoirVisualController>(avatar.gameObject);
                    avatarCount++;

                    Transform plate = avatar.Find("Player_Nameplate");
                    if (plate != null)
                    {
                        NoirNameplateUI ui = plate.GetComponent<NoirNameplateUI>();
                        if (ui == null) ui = Undo.AddComponent<NoirNameplateUI>(plate.gameObject);
                        ui.SetText(seat.DisplayName.ToUpperInvariant());
                        nameplateCount++;
                    }
                }
            }

            MafiaSceneDirector oldDirector = Object.FindObjectOfType<MafiaSceneDirector>();
            if (oldDirector != null) Undo.DestroyObjectImmediate(oldDirector);
            GameObject systems = GameObject.Find("SYSTEMS");
            if (systems == null) systems = new GameObject("SYSTEMS");
            if (systems.GetComponent<CinematicCameraDirector>() == null)
                Undo.AddComponent<CinematicCameraDirector>(systems);

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("AAA Noir controllers installed. Avatars: " + avatarCount + ", nameplates: " + nameplateCount);
        }
    }
}