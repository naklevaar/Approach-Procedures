using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CloudWatch
{
    /// <summary>
    /// Street and car park lamps without real-time lights: hands the Cloud Watch/Airfield Ground shader a baked map of
    /// their pools of light, fading in with Airport Night Lights. The posts and glows are ordinary meshes.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class ParkingLights : MonoBehaviour
    {
        [Tooltip("Lamp positions the map was baked from (Add Scenery rebakes it).")] public List<Vector3> lamps = new List<Vector3>();
        [Tooltip("Baked light pools (red channel).")] public Texture2D poolMap;
        [Tooltip("World area the map covers: xmin, zmin, xmax, zmax.")] public Vector4 area;
        public Color colour = new Color(1f, 0.82f, 0.55f);
        [Range(0f, 3f)] public float strength = 0.7f;

        static readonly int Map = Shader.PropertyToID("_CW_PoolMap"), Rect = Shader.PropertyToID("_CW_PoolRect"),
            Colour = Shader.PropertyToID("_CW_PoolColour");
        AirportNightLights lights;

        void OnEnable() { lights = FindFirstObjectByType<AirportNightLights>(); RenderPipelineManager.beginCameraRendering += Refresh; Apply(); }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Refresh; Shader.SetGlobalVector(Colour, Vector4.zero); }
        void Refresh(ScriptableRenderContext context, Camera camera) => Apply();

        void Apply()
        {
            float night = lights != null && poolMap != null ? lights.night : 0f;
            var c = colour.linear * (strength * night);
            Shader.SetGlobalVector(Colour, new Vector4(c.r, c.g, c.b, night > 0.01f ? 1f : 0f));
            if (night <= 0.01f) return;
            Shader.SetGlobalTexture(Map, poolMap);
            Shader.SetGlobalVector(Rect, area);
        }
    }
}
