using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using MHCockpit.ModuleUI;
using MHCockpit.ModuleUI.Editor;
using ATPL.UI;

namespace ATPL.EditorScripts
{
    [InitializeOnLoad]
    public static class ATPL_ModuleUISetupRunner
    {
        private const string ScenePath = "Assets/Scenes/ATPL_Training_Engine.unity";
        private const string SessionKey = "ATPL_ModuleUI_Setup_Executed_v1";

        static ATPL_ModuleUISetupRunner()
        {
            EditorApplication.delayCall += CheckAndRun;
        }

        [MenuItem("Tools/MH Cockpit/Run ATPL Module UI Setup", false, 10)]
        public static void ForceRun()
        {
            RunSetup(true);
        }

        private static void CheckAndRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(SessionKey, false)) return;

            SessionState.SetBool(SessionKey, true);
            RunSetup(false);
        }

        public static void RunSetup(bool force)
        {
            // Ensure scene is loaded
            var currentScene = SceneManager.GetActiveScene();
            if (currentScene.path != ScenePath)
            {
                currentScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // Find ATPL_Systems
            var systemsGo = GameObject.Find("ATPL_Systems");
            if (systemsGo == null)
            {
                Debug.LogError("[ATPL_ModuleUISetupRunner] Could not find GameObject 'ATPL_Systems'!");
                return;
            }

            // Ensure ATPL_ModuleNavigationAdapter is attached
            var adapter = systemsGo.GetComponent<ATPL_ModuleNavigationAdapter>();
            if (adapter == null)
            {
                adapter = Undo.AddComponent<ATPL_ModuleNavigationAdapter>(systemsGo);
                Debug.Log("[ATPL_ModuleUISetupRunner] Attached ATPL_ModuleNavigationAdapter to ATPL_Systems.");
            }

            // Deactivate old TopBar
            var topBar = GameObject.Find("TopBar");
            if (topBar != null)
            {
                topBar.SetActive(false);
                EditorUtility.SetDirty(topBar);
                Debug.Log("[ATPL_ModuleUISetupRunner] Deactivated legacy TopBar.");
            }

            // Deactivate old LeftSidebar
            var leftSidebar = GameObject.Find("LeftSidebar");
            if (leftSidebar != null)
            {
                leftSidebar.SetActive(false);
                EditorUtility.SetDirty(leftSidebar);
                Debug.Log("[ATPL_ModuleUISetupRunner] Deactivated legacy LeftSidebar.");
            }

            // Reposition CameraQuickBar to Top-Right
            var camBar = GameObject.Find("CameraQuickBar");
            if (camBar != null)
            {
                var rt = camBar.GetComponent<RectTransform>();
                if (rt != null)
                {
                    Undo.RecordObject(rt, "Reposition CameraQuickBar");
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-460f, -20f);
                    EditorUtility.SetDirty(rt);
                    Debug.Log("[ATPL_ModuleUISetupRunner] Repositioned CameraQuickBar to Top-Right (-460, -20).");
                }
            }

            // Load Settings
            var settings = AssetDatabase.LoadAssetAtPath<ModuleUISettings>("Assets/ModuleUISettings.asset");
            if (settings == null)
            {
                Debug.LogError("[ATPL_ModuleUISetupRunner] Could not find Assets/ModuleUISettings.asset!");
                return;
            }

            // Call ModuleUISetup.SetUp
            var ui = ModuleUISetup.SetUp(null, settings, adapter, 16, 16, false);
            if (ui != null)
            {
                Debug.Log("[ATPL_ModuleUISetupRunner] Successfully built ModuleUI Canvas with 16 steps!", ui);
            }

            EditorSceneManager.MarkSceneDirty(currentScene);
            EditorSceneManager.SaveScene(currentScene);
            Debug.Log("[ATPL_ModuleUISetupRunner] Scene saved successfully.");
        }
    }
}

