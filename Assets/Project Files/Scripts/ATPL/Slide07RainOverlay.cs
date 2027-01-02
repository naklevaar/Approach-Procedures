using UnityEngine;

namespace ATPL.Core
{
    /// <summary>
    /// Step 7 lost visual rain: a continuous full-view shower, heaviest from the cockpit and lighter
    /// in the side and top views so the aircraft stays easy to see.
    /// </summary>
    public class Slide07RainOverlay : MonoBehaviour
    {
        const float FadePerSecond = 0.8f;
        static readonly int Amount = Shader.PropertyToID("_Amount");

        MeshRenderer quad;
        Material material;
        ATPL_CameraController cameras;
        float amount;

        /// <summary>Moves the rain smoothly towards the wanted strength (0 = none, 1 = heavy).</summary>
        public void Show(float target)
        {
            if (quad == null && !Build()) return;

            if (cameras == null) cameras = FindFirstObjectByType<ATPL_CameraController>();
            if (cameras != null)
            {
                if (cameras.CurrentView == ATPLCameraView.TopRadar) target *= 0.45f;
                else if (cameras.CurrentView != ATPLCameraView.Cockpit) target *= 0.7f;
            }

            amount = Mathf.MoveTowards(amount, Mathf.Clamp01(target), FadePerSecond * Time.deltaTime);
            material.SetFloat(Amount, amount);
            quad.enabled = amount > 0.001f;
        }

        /// <summary>Removes the rain at once, when leaving lost visual or the step.</summary>
        public void Clear()
        {
            amount = 0f;
            if (quad != null) quad.enabled = false;
        }

        bool Build()
        {
            var shader = Resources.Load<Shader>("Slide07Rain");
            if (shader == null) return false;
            material = new Material(shader);

            var mesh = new Mesh { name = "Slide07RainQuad" };
            mesh.vertices = new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000000f);   // never culled, wherever the camera is

            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            quad = gameObject.AddComponent<MeshRenderer>();
            quad.sharedMaterial = material;
            quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            quad.receiveShadows = false;
            quad.enabled = false;
            return true;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
