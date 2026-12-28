#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SyndicateMafia.Presentation;

namespace SyndicateMafia.EditorTools
{
    public static class MafiaPresentationInstaller
    {
        [MenuItem("Syndicate Mafia/Apply Presentation Polish")]
        public static void ApplyPresentationPolish()
        {
            int updated = 0;
            Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (Transform item in all)
            {
                if (item == null || !item.gameObject.scene.IsValid() || !item.gameObject.scene.isLoaded)
                    continue;
                if (item.name != "MobsterAvatar")
                    continue;
                if (item.GetComponent<MafiaAvatarIdleMotion>() == null)
                {
                    Undo.AddComponent<MafiaAvatarIdleMotion>(item.gameObject);
                    updated++;
                }
            }

            if (updated > 0)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log($"Syndicate Mafia: added idle presentation motion to {updated} avatar(s). Save the scene to keep the changes.");
            }
            else
            {
                Debug.Log("Syndicate Mafia: no MobsterAvatar objects needed updating. Open Scene_SpeakeasyMain first.");
            }
        }
    }
}
#endif
