using UnityEngine;

namespace CustomBranding
{
    /// <summary>
    /// Lives in the generated startup scene (build index 0). Starts the branded startup sequence and loads the
    /// next scene in Build Settings, so the application's own first scene is unchanged.
    /// </summary>
    public class BrandingBootstrap : MonoBehaviour
    {
        void Start()
        {
            int next = gameObject.scene.buildIndex + 1;
            if (next >= UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings)
            {
                Debug.LogError("[Branding] No scene after the startup scene in Build Settings.");
                return;
            }
            BrandingLoader.RunStartup(next);
        }
    }
}
