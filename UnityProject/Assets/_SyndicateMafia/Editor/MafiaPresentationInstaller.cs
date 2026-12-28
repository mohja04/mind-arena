#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SyndicateMafia.Presentation;
using SyndicateMafia.Client;

namespace SyndicateMafia.EditorTools
{
    public static class MafiaPresentationInstaller
    {
        [MenuItem("Syndicate Mafia/Apply Presentation Polish")]
        public static void ApplyPresentationPolish()
        {
            int updated = 0;
            bool changed = false;
            var root = GameObject.Find("THE_SYNDICATE_SPEAKEASY");
            if (root != null && root.GetComponent<MafiaSpeakeasyAtmosphere>() == null)
            {
                Undo.AddComponent<MafiaSpeakeasyAtmosphere>(root);
                changed = true;
            }
            Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (Transform item in all)
            {
                if (item == null || !item.gameObject.scene.IsValid() || !item.gameObject.scene.isLoaded)
                    continue;
                if (item.name != "Mobster_Body")
                    continue;
                if (item.GetComponent<MafiaAvatarIdleMotion>() == null)
                {
                    Undo.AddComponent<MafiaAvatarIdleMotion>(item.gameObject);
                    updated++;
                    changed = true;
                }
            }

            if (changed) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            if (updated > 0 || changed)
                Debug.Log($"Syndicate Mafia: presentation polish applied. Avatar bodies updated: {updated}. Save the scene to keep the changes.");
            else
                Debug.Log("Syndicate Mafia: presentation polish is already applied, or Scene_SpeakeasyMain is not open.");
        }
    }
}
#endif
