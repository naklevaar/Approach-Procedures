using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public enum Slide01Scenario
    {
        ClearView,
        FogView,
        NightView,
        ParallelRwys
    }

    public class Slide01_ProblemFramingController : MonoBehaviour
    {
        [Header("Scene Object Links")]
        [SerializeField] private GameObject runwayLightsRoot;
        [SerializeField] private CloudWatch.AirportNightLights airportNightLights;
        [SerializeField] private Transform aircraft;
        [SerializeField] private Transform touchdownPointTransform;
        [SerializeField] private Light directionalLight;

        [Header("Skybox Materials")]
        [SerializeField] private Material defaultSkyboxMaterial;
        [SerializeField] private Material nightSkyboxMaterial;

        [Header("Parallel Runways UI & Camera Placement (Inspector Controlled)")]
        [SerializeField] private GameObject parallelRwysImage1;
        [SerializeField] private GameObject parallelRwysImage2;
        [SerializeField] private Vector3 parallelRwysCamPosition = new Vector3(-650f, 650f, 1500f);
        [SerializeField] private Vector3 parallelRwysCamEuler = new Vector3(35f, 180f, 0f);

        [Header("Glidepath Geometry")]
        [SerializeField] private Vector3 touchdownWorldPos = new Vector3(-845f, 185f, 192f);
        [Tooltip("Extra rollout distance (units) after nosewheel lowers to 0 deg")]
        [SerializeField] private float extraRolloutAfterNoseDown = 250f;
        [SerializeField] private Vector3 approachInboundDirection = new Vector3(0f, 0f, -1f);
        [SerializeField] private float glidepathAngle = 3.0f;

        [Header("Aircraft Animation Speed & Control (Inspector Adjustable)")]
        [SerializeField] private float descentSpeed = 120f;
        [SerializeField] [Range(0.2f, 5.0f)] private float flightSpeedMultiplier = 1.0f;
        [SerializeField] private float startApproachDistance = 10000f;
        [SerializeField] private float approachDistance = 10000f;
        [SerializeField] [Range(0.5f, 10.0f)] private float runwayRolloutDuration = 5.0f;
        [SerializeField] private float maxRolloutDistance = 1600f;
        [SerializeField] private bool autoDescent = false;
        [SerializeField] private bool isPaused = false;
        private bool isRollingOut = false;
        private float rolloutElapsed = 0f;
        private float prevDustDistance = 10000f;

        [Header("Fog Configuration")]
        [SerializeField] private float denseFogDensity = 0.001f;

        [Header("Current Active Scenario")]
        [SerializeField] private Slide01Scenario currentScenario = Slide01Scenario.ClearView;
        [SerializeField] private bool isSlide01Active = false;

        [Header("Slide 01 Exclusively Disabled Objects")]
        [Tooltip("GameObjects to disable exclusively during Slide 01 (automatically restored on exit)")]
        [SerializeField] private List<GameObject> objectsToDisableDuringSlide01 = new List<GameObject>();
        private readonly Dictionary<GameObject, bool> savedDisabledStates = new Dictionary<GameObject, bool>();

        [Header("Slide 01 Camera Views (Inspector Controlled)")]
        [SerializeField] private Vector3 cockpitOffset = new Vector3(0f, 20f, -110f);
        [SerializeField] private Vector3 cockpitEuler = new Vector3(3f, 180f, 0f);
        [SerializeField] private bool followAircraftInSideView = true;
        [Tooltip("3/4 behind-and-above third-person follow offset during approach (+Z is behind aircraft)")]
        [SerializeField] private Vector3 sideViewFollowOffset = new Vector3(431.0f, 192.6f, 482.3f);
        [Tooltip("Exact third-person chase rotation during approach and nose-down")]
        [SerializeField] private Quaternion sideViewChaseRotation = new Quaternion(0.05142470449209213f, -0.9244787096977234f, 0.13471029698848725f, 0.3529132306575775f);
        [Tooltip("Overhead camera offset at the end of landing rollout")]
        [SerializeField] private Vector3 sideViewEndTopOffset = new Vector3(0f, 680f, 90f);
        [Tooltip("Forward look-ahead offset during approach (smoothly centers on aircraft at end of rollout)")]
        [SerializeField] private Vector3 sideViewChaseLookAhead = new Vector3(0f, -10f, -120f);
        [SerializeField] [Range(0f, 0.8f)] private float sideViewEndRiseStartRolloutT = 0.25f;
        [SerializeField] private Vector3 sideViewPosition = new Vector3(350f, 320f, 2200f);
        [SerializeField] private Vector3 sideViewEuler = new Vector3(8f, -115f, 0f);
        [SerializeField] private Vector3 topRadarPosition = new Vector3(-842f, 2600f, 2200f);
        [SerializeField] private Vector3 topRadarEuler = new Vector3(90f, 180f, 0f);

        // Cached light renderers
        private List<Renderer> emissiveLightRenderers = new List<Renderer>();
        private MaterialPropertyBlock propBlock;
        private float originalDirectionalLightIntensity = 2.0f;
        private bool hasCachedDirectionalLightIntensity = false;

        public bool IsSlide01Active => isSlide01Active;
        public bool IsPaused => isPaused;
        public bool FollowAircraftInSideView => followAircraftInSideView && aircraft != null;
        public Slide01Scenario CurrentScenario => currentScenario;

        private void Awake()
        {
            propBlock = new MaterialPropertyBlock();
            FindObjectsAndCalculateRunwayCoordinates();
            LoadSkyboxMaterialsIfMissing();
        }

        public void FindObjectsAndCalculateRunwayCoordinates()
        {
            if (directionalLight == null)
            {
                GameObject dlObj = GameObject.Find("Directional Light");
                if (dlObj != null) directionalLight = dlObj.GetComponent<Light>();
            }
            if (directionalLight != null && !hasCachedDirectionalLightIntensity)
            {
                originalDirectionalLightIntensity = directionalLight.intensity;
                hasCachedDirectionalLightIntensity = true;
            }

            // Runway 1 Threshold Coordinates for Slide 01
            touchdownWorldPos = ATPL_LandingKinematics.Runway1TouchdownPos;
            maxRolloutDistance = Mathf.Max(maxRolloutDistance, 1350f) + Mathf.Max(0f, extraRolloutAfterNoseDown);

            approachInboundDirection = new Vector3(0f, 0f, -1f);

            if (aircraft == null)
            {
                GameObject plane = FindGameObjectEvenIfInactive("Low Poly Filler Flight");
                if (plane == null) plane = FindGameObjectEvenIfInactive("Low Poly Filler Flight (5)");
                if (plane != null) aircraft = plane.transform;
            }

            if (runwayLightsRoot == null)
            {
                runwayLightsRoot = FindGameObjectEvenIfInactive("CAT 2 Runway-3");
                if (runwayLightsRoot == null) runwayLightsRoot = FindGameObjectEvenIfInactive("CAT2 Runway-2");
            }

            if (airportNightLights == null)
            {
                airportNightLights = FindFirstObjectByType<CloudWatch.AirportNightLights>(FindObjectsInactive.Include);
                if (airportNightLights == null)
                {
                    var optAirport = FindGameObjectEvenIfInactive("Optimized Airport");
                    if (optAirport == null)
                    {
                        var anim = FindFirstObjectByType<CloudWatch.AirportAnimator>(FindObjectsInactive.Include);
                        if (anim != null) optAirport = anim.gameObject;
                        else
                        {
                            var pk = FindFirstObjectByType<CloudWatch.ParkingLights>(FindObjectsInactive.Include);
                            if (pk != null) optAirport = pk.gameObject;
                        }
                    }
                    if (optAirport != null)
                    {
                        airportNightLights = optAirport.AddComponent<CloudWatch.AirportNightLights>();
                        airportNightLights.airport = optAirport;
                    }
                }
            }

            if (runwayLightsRoot != null)
            {
                emissiveLightRenderers.Clear();
                Renderer[] allRends = runwayLightsRoot.GetComponentsInChildren<Renderer>(true);
                foreach (var r in allRends)
                {
                    string n = r.gameObject.name.ToLower();
                    if (n.Contains("light") || n.Contains("approach") || n.Contains("papi") || n.Contains("green") || n.Contains("red"))
                    {
                        emissiveLightRenderers.Add(r);
                    }
                }
            }
        }

        public void LoadSkyboxMaterialsIfMissing()
        {
            if (nightSkyboxMaterial == null)
            {
#if UNITY_EDITOR
                string[] guids = UnityEditor.AssetDatabase.FindAssets("CosmicCoolCloudEQ_hdr t:Material");
                if (guids.Length > 0)
                {
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                    nightSkyboxMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
                }
#endif
            }

            if (defaultSkyboxMaterial == null && RenderSettings.skybox != null && RenderSettings.skybox != nightSkyboxMaterial)
            {
                defaultSkyboxMaterial = RenderSettings.skybox;
            }
        }

        public void ActivateSlide01(float rvr = 200f, float lightPct = 80f)
        {
            isSlide01Active = true;
            FindObjectsAndCalculateRunwayCoordinates();
            LoadSkyboxMaterialsIfMissing();

            if (aircraft != null)
            {
                aircraft.gameObject.SetActive(true);
                aircraft.localScale = new Vector3(1000f, 1000f, 1000f);
            }

            HideOtherSlideAircraft();
            DisableConfiguredObjects();

            // Link camera controller to this aircraft
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null && aircraft != null)
            {
                camCtrl.SetAircraftTarget(aircraft);
            }

            var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
            if (s3 != null)
            {
                s3.DeactivateSlide03();
            }

            approachDistance = startApproachDistance;
            isRollingOut = false;
            rolloutElapsed = 0f;
            prevDustDistance = approachDistance;
            PositionAircraftOnGlidepath(approachDistance);
            autoDescent = true;
            isPaused = false;

            // Reset daylight & clear fog (hardcoded sun intensity = 2.0f)
            if (directionalLight != null)
            {
                directionalLight.enabled = true;
                directionalLight.intensity = 2.0f;
            }
            RenderSettings.fog = false;

            if (defaultSkyboxMaterial != null)
            {
                RenderSettings.skybox = defaultSkyboxMaterial;
            }

            // Default to Clear View
            SetScenario(Slide01Scenario.ClearView);

            // Snap camera to cinematic Side Cam by default
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.SideProfile, true);
            }
        }

        public void DeactivateSlide01()
        {
            isSlide01Active = false;
            autoDescent = false;
            isPaused = false;
            isRollingOut = false;
            rolloutElapsed = 0f;
            currentScenario = Slide01Scenario.ClearView;
            if (parallelRwysImage1 != null) parallelRwysImage1.SetActive(false);
            if (parallelRwysImage2 != null) parallelRwysImage2.SetActive(false);
            // Restore daylight & clear fog on slide exit (hardcoded sun intensity = 2.0f)
            RenderSettings.fog = false;
            if (directionalLight != null)
            {
                directionalLight.enabled = true;
                directionalLight.intensity = 2.0f;
            }
            if (defaultSkyboxMaterial != null)
            {
                RenderSettings.skybox = defaultSkyboxMaterial;
            }
            if (airportNightLights != null)
            {
                airportNightLights.SetNight(0f);
            }
            SetCityNight(0f);
            RestoreConfiguredObjects();
        }

        private void DisableConfiguredObjects()
        {
            if (objectsToDisableDuringSlide01 == null) return;
            for (int i = 0; i < objectsToDisableDuringSlide01.Count; i++)
            {
                GameObject go = objectsToDisableDuringSlide01[i];
                if (go == null) continue;
                if (!savedDisabledStates.ContainsKey(go))
                {
                    savedDisabledStates[go] = go.activeSelf;
                }
                if (go.activeSelf) go.SetActive(false);
            }
        }

        private void EnforceConfiguredObjectsDisabled()
        {
            if (objectsToDisableDuringSlide01 == null) return;
            for (int i = 0; i < objectsToDisableDuringSlide01.Count; i++)
            {
                GameObject go = objectsToDisableDuringSlide01[i];
                if (go != null && go.activeSelf) go.SetActive(false);
            }
        }

        private void RestoreConfiguredObjects()
        {
            foreach (var kvp in savedDisabledStates)
            {
                if (kvp.Key != null) kvp.Key.SetActive(kvp.Value);
            }
            savedDisabledStates.Clear();
        }

        private void HideOtherSlideAircraft()
        {
            string[] extraAircraftNames = new string[]
            {
                "Low Poly Filler Flight_for_slide_14",
                "Low Poly Filler Flight_for_slide_13",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight_for_slide_08",
                "Low Poly Filler Flight_for_slide_07",
                "Low Poly Filler Flight_for_slide_06",
                "Low Poly Filler Flight_for_slide_05",
                "Low Poly Filler Flight_for_slide_04",
                "Low Poly Filler Flight_ for_slide_03",
                "A320_General",
                "F-15Eagle"
            };

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in all)
            {
                if (!go.scene.isLoaded) continue;
                for (int i = 0; i < extraAircraftNames.Length; i++)
                {
                    if (go.name == extraAircraftNames[i] && go != (aircraft != null ? aircraft.gameObject : null))
                    {
                        go.SetActive(false);
                        break;
                    }
                }
            }
        }

        public void SetScenario(Slide01Scenario scenario)
        {
            Slide01Scenario prev = currentScenario;
            currentScenario = scenario;

            if (ATPL_UIManager.Instance != null)
            {
                ATPL_UIManager.Instance.HighlightScenarioButton(scenario);
            }

            // 1. Clear previous UI images unless in Parallel RWYs
            bool isParallel = (scenario == Slide01Scenario.ParallelRwys);
            if (parallelRwysImage1 != null) parallelRwysImage1.SetActive(isParallel);
            if (parallelRwysImage2 != null) parallelRwysImage2.SetActive(isParallel);

            switch (scenario)
            {
                case Slide01Scenario.ClearView:
                    // Clear daylight view, no fog
                    RenderSettings.fog = false;
                    if (directionalLight != null) directionalLight.enabled = true;
                    if (defaultSkyboxMaterial != null) RenderSettings.skybox = defaultSkyboxMaterial;
                    if (airportNightLights != null) airportNightLights.SetNight(0f);
                    SetCityNight(0f);
                    if (prev == Slide01Scenario.ParallelRwys) RestoreCameraFromOverview();
                    break;

                case Slide01Scenario.FogView:
                    // Dense fog with intensity 0.001
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.Exponential;
                    RenderSettings.fogColor = new Color(0.62f, 0.67f, 0.74f, 1f);
                    RenderSettings.fogDensity = denseFogDensity;
                    if (directionalLight != null)
                    {
                        directionalLight.enabled = true;
                        directionalLight.intensity = 2.0f;
                    }
                    if (defaultSkyboxMaterial != null) RenderSettings.skybox = defaultSkyboxMaterial;
                    if (airportNightLights != null) airportNightLights.SetNight(0.6f);
                    SetCityNight(0f);
                    if (prev == Slide01Scenario.ParallelRwys) RestoreCameraFromOverview();
                    break;

                case Slide01Scenario.NightView:
                    // Night view: Directional light off, no fog, CosmicCoolCloudEQ_hdr skybox
                    RenderSettings.fog = false;
                    if (directionalLight != null) directionalLight.enabled = false;
                    if (nightSkyboxMaterial != null) RenderSettings.skybox = nightSkyboxMaterial;
                    if (airportNightLights != null) airportNightLights.SetNight(1f);
                    SetCityNight(1f);
                    if (prev == Slide01Scenario.ParallelRwys) RestoreCameraFromOverview();
                    break;

                case Slide01Scenario.ParallelRwys:
                    // Daylight, no fog, camera switches to overview of two runways with UI images enabled
                    RenderSettings.fog = false;
                    if (directionalLight != null)
                    {
                        directionalLight.enabled = true;
                        directionalLight.intensity = 2.0f;
                    }
                    if (defaultSkyboxMaterial != null) RenderSettings.skybox = defaultSkyboxMaterial;
                    if (airportNightLights != null) airportNightLights.SetNight(0f);
                    SetCityNight(0f);

                    // Switch camera to parallel runways overview
                    UpdateParallelRwysCamera();
                    break;
            }
        }

        private void SetCityNight(float nightValue)
        {
            Shader.SetGlobalFloat("_IslandNightEmission", nightValue * 2.5f);
        }

        private void RestoreCameraFromOverview()
        {
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.Cockpit, true);
            }
        }

        private void UpdateParallelRwysCamera()
        {
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.MoveToCustomTransform(parallelRwysCamPosition, Quaternion.Euler(parallelRwysCamEuler));
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        public void ApplyRVRVisibility(float meters)
        {
            if (currentScenario == Slide01Scenario.FogView)
            {
                float density = Mathf.Clamp(3.0f / Mathf.Max(50f, meters), 0.0001f, 0.01f);
                denseFogDensity = density;
                RenderSettings.fogDensity = density;
            }
        }

        public void ApplyLightingIntensity(float pct)
        {
            if (directionalLight != null && currentScenario != Slide01Scenario.NightView)
            {
                directionalLight.intensity = 2.0f;
            }
        }

        private void Update()
        {
            if (!isSlide01Active) return;

            EnforceConfiguredObjectsDisabled();

            if (autoDescent && !isPaused && aircraft != null)
            {
                if (!isRollingOut)
                {
                    float speed = Mathf.Max(0.01f, descentSpeed * flightSpeedMultiplier);
                    approachDistance -= speed * Time.deltaTime;
                    if (approachDistance <= 0f)
                    {
                        float overshootSec = (-approachDistance) / speed;
                        isRollingOut = true;
                        rolloutElapsed = Mathf.Min(overshootSec, runwayRolloutDuration);
                        UpdateRolloutDistance();
                    }
                }
                else
                {
                    rolloutElapsed += Time.deltaTime;
                    if (rolloutElapsed >= runwayRolloutDuration)
                    {
                        isRollingOut = false;
                        rolloutElapsed = 0f;
                        approachDistance = startApproachDistance;
                        prevDustDistance = startApproachDistance;
                    }
                    else
                    {
                        UpdateRolloutDistance();
                    }
                }
                PositionAircraftOnGlidepath(approachDistance);
            }

            // Live Inspector updates
            if (currentScenario == Slide01Scenario.FogView && RenderSettings.fog)
            {
                RenderSettings.fogDensity = denseFogDensity;
            }
            else if (currentScenario == Slide01Scenario.ParallelRwys)
            {
                UpdateParallelRwysCamera();
            }
        }

        private void UpdateRolloutDistance()
        {
            float duration = Mathf.Max(0.1f, runwayRolloutDuration);
            float t = Mathf.Clamp01(rolloutElapsed / duration);
            // Smooth quadratic deceleration along runway (starts fast at touchdown, slows to 0 at maxRolloutDistance)
            float rolloutDist = Mathf.Max(0f, maxRolloutDistance) * (t * (2f - t));
            approachDistance = -rolloutDist;
        }

        public void PositionAircraftOnGlidepath(float distanceMeters)
        {
            if (aircraft == null) return;

            ATPL_LandingKinematics.EvaluateUnifiedLanding(
                distanceMeters, glidepathAngle, out float heightAboveTouchdown, out float unityEulerPitchX);

            float planeZ = touchdownWorldPos.z + distanceMeters;
            float planeY = touchdownWorldPos.y + heightAboveTouchdown;

            aircraft.position = new Vector3(touchdownWorldPos.x, planeY, planeZ);

            // Standard Low Poly convention with Euler(-90,0,0) mesh offset: +X pitch = nose down, -X pitch = nose up
            aircraft.rotation = Quaternion.Euler(unityEulerPitchX, 180f, 0f) * Quaternion.Euler(-90f, 0f, 0f);

            if (autoDescent && !isPaused)
            {
                ATPL_LandingKinematics.TriggerTouchdownDustIfCrossed(
                    ref prevDustDistance, distanceMeters, touchdownWorldPos, Vector3.back, aircraft.localScale.x);
            }
        }

        #region Camera Accessors for Slide 01

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraft != null)
            {
                return aircraft.position + cockpitOffset;
            }
            return new Vector3(-842f, 182f, 1500f);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            return cockpitEuler;
        }

        private float GetSideViewEndRiseBlend()
        {
            if (!isRollingOut) return 0f;
            float duration = Mathf.Max(0.1f, runwayRolloutDuration);
            float rolloutT = Mathf.Clamp01(rolloutElapsed / duration);
            float startT = Mathf.Clamp(sideViewEndRiseStartRolloutT, 0f, 0.9f);
            float normalized = Mathf.InverseLerp(startT, 0.95f, rolloutT);
            return Mathf.SmoothStep(0f, 1f, normalized);
        }

        public Vector3 GetActiveSideViewPosition()
        {
            if (followAircraftInSideView && aircraft != null)
            {
                float topBlend = GetSideViewEndRiseBlend();
                Vector3 offset = Vector3.Lerp(sideViewFollowOffset, sideViewEndTopOffset, topBlend);
                return aircraft.position + offset;
            }
            return sideViewPosition;
        }

        public Vector3 GetActiveSideViewEuler()
        {
            if (followAircraftInSideView && aircraft != null)
            {
                float topBlend = GetSideViewEndRiseBlend();
                Vector3 endPos = aircraft.position + sideViewEndTopOffset;
                Vector3 endDir = aircraft.position - endPos;
                Quaternion endRot = endDir.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(endDir.normalized, Vector3.up)
                    : sideViewChaseRotation;
                return Quaternion.Slerp(sideViewChaseRotation, endRot, topBlend).eulerAngles;
            }
            return sideViewEuler;
        }

        public Vector3 GetActiveTopViewPosition() => topRadarPosition;
        public Vector3 GetActiveTopViewEuler() => topRadarEuler;

        #endregion

        public Vector3 GetTouchdownWorldPosition() => touchdownWorldPos;
        public Vector3 GetApproachInboundDirection() => approachInboundDirection;

        private GameObject FindGameObjectEvenIfInactive(string name)
        {
            var activeObj = GameObject.Find(name);
            if (activeObj != null) return activeObj;

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root.name == name) return root;
                var found = FindInChildren(root.transform, name);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private Transform FindInChildren(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;
                var found = FindInChildren(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
