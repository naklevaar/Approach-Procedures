using UnityEngine;
using UnityEngine.Rendering;

namespace IslandCity
{
    /// <summary>
    /// References used by the editor-only Day/Night switch (Tools > Island City). Holds no runtime logic:
    /// the chosen lighting is baked into the scene and materials when you switch in the editor.
    /// </summary>
    public class IslandEnvironment : MonoBehaviour
    {
        public bool night;
        public Light sun;
        public Volume volume;
        public VolumeProfile dayProfile, nightProfile;
        public Material skybox;
        public Material cityMaterial, roadMaterial, airportLightsMaterial, waterMaterial;
        public Material[] runwayLightMaterials;
        public Color[] runwayLightColours;
        public Cubemap dayReflection, nightReflection;
    }
}
