#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using SyndicateMafia.Client;

namespace SyndicateMafia.EditorTools
{
    public static class MafiaOperationsDashboardInstaller
    {
        [MenuItem("Syndicate Mafia/Install Operations Dashboard")]
        public static void Install()
        {
#if !PHOTON_FUSION
            EditorUtility.DisplayDialog("Photon Fusion Required",
                "Enable the PHOTON_FUSION scripting define and import Photon Fusion 2 before installing the networked dashboard.",
                "OK");
            return;
#else
            var existing = Object.FindObjectOfType<MafiaOperationsDashboard>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("Syndicate Mafia: Operations Dashboard is already installed in this scene.");
                return;
            }

            var root = new GameObject("SYNDICATE_OPERATIONS_DASHBOARD");
            Undo.RegisterCreatedObjectUndo(root, "Install Syndicate Operations Dashboard");
            Undo.AddComponent<MafiaOperationsDashboard>(root);
            if (EventSystem.current == null)
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create Dashboard EventSystem");
            }
            else if (EventSystem.current.GetComponent<BaseInputModule>() == null)
            {
                Undo.AddComponent<StandaloneInputModule>(EventSystem.current.gameObject);
            }
            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Syndicate Mafia: 16-slot Noir Luxury Operations Dashboard installed. Save the active scene.");
#endif
        }
    }
}
#endif
