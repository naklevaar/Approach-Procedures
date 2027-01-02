using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public class Slide03_SpeedCategoriesController : MonoBehaviour
    {
        [Header("Center Reference Anchor")]
        [SerializeField] private Transform middlePointTransform;
        [SerializeField] private Vector3 fallbackMiddlePos = new Vector3(5750f, 1935f, 3467f);

        [Header("VOR Reference (Ground Station)")]
        [SerializeField] private Transform vorStationTransform;

        [Header("5 Category Aircraft References (In Scene)")]
        [SerializeField] private GameObject aircraftCatA; // Cesna_General
        [SerializeField] private GameObject aircraftCatB; // ATR72_General
        [SerializeField] private GameObject aircraftCatC; // Low Poly Filler Flight
        [SerializeField] private GameObject aircraftCatD; // A320_General
        [SerializeField] private GameObject aircraftCatE; // F-15Eagle

        [Header("Individual Aircraft Speeds (Knots) - Inspector Adjustable")]
        [Tooltip("Circling flight speed for Category A (Cesna_General)")]
        [Range(40f, 600f)]
        [SerializeField] private float speedCatA = 100f;

        [Tooltip("Circling flight speed for Category B (ATR72_General) - more speed than Cat A")]
        [Range(40f, 600f)]
        [SerializeField] private float speedCatB = 145f;

        [Tooltip("Circling flight speed for Category C (Low Poly Flight) - more speed than Cat B")]
        [Range(40f, 600f)]
        [SerializeField] private float speedCatC = 200f;

        [Tooltip("Circling flight speed for Category D (A320_General) - more speed than Cat C")]
        [Range(40f, 600f)]
        [SerializeField] private float speedCatD = 275f;

        [Tooltip("Circling flight speed for Category E (F-15Eagle) - more speed than Cat D")]
        [Range(40f, 600f)]
        [SerializeField] private float speedCatE = 380f;

        [Header("Per-Aircraft Speed Multipliers (Fine-Tune Visual Speed in Inspector)")]
        [Tooltip("Individual speed multiplier for Cat A (Cessna)")]
        [Range(0.1f, 10f)]
        [SerializeField] private float multiplierCatA = 1.0f;

        [Tooltip("Individual speed multiplier for Cat B (ATR-72)")]
        [Range(0.1f, 10f)]
        [SerializeField] private float multiplierCatB = 1.5f;

        [Tooltip("Individual speed multiplier for Cat C (Low Poly)")]
        [Range(0.1f, 10f)]
        [SerializeField] private float multiplierCatC = 2.2f;

        [Tooltip("Individual speed multiplier for Cat D (A320)")]
        [Range(0.1f, 10f)]
        [SerializeField] private float multiplierCatD = 3.0f;

        [Tooltip("Individual speed multiplier for Cat E (F-15 Eagle)")]
        [Range(0.1f, 10f)]
        [SerializeField] private float multiplierCatE = 4.2f;

        [Header("Global Flight Speed Multiplier")]
        [Range(0.1f, 5.0f)]
        [SerializeField] private float flightSpeedMultiplier = 1.0f;
        [SerializeField] private bool isPaused = false;

        [Header("Category Turn Radii (Meters) - Inspector Adjustable")]
        [SerializeField] private float radiusCatA = 650f;
        [SerializeField] private float radiusCatB = 1000f;
        [SerializeField] private float radiusCatC = 1450f;
        [SerializeField] private float radiusCatD = 1950f;
        [SerializeField] private float radiusCatE = 2550f;
        [Tooltip("Uniform multiplier applied to all 5 category turn radii (live in Inspector).")]
        [Range(0.5f, 4.0f)]
        [SerializeField] private float patternRadiusScale = 1.5f;

        [Header("Aircraft Scale (Inspector Adjustable)")]
        [Tooltip("Uniform scale multiplier applied to all 5 category aircraft (live in Inspector).")]
        [Range(0.5f, 5.0f)]
        [SerializeField] private float aircraftScaleMultiplier = 1.8f;

        [Header("Circling Flight Dynamics")]
        [Range(10f, 45f)]
        [SerializeField] private float bankAngleDegrees = 25f; // Standard ICAO circling bank
        [SerializeField] private int activeCategoryIndex = 2;   // Default: CAT C (index 2)
        [SerializeField] private bool isSlide03Active = false;

        [Header("Model Euler Offsets (Nose-Alignment Fix)")]
        [SerializeField] private Vector3 offsetCatA = new Vector3(-90f, 0f, 0f);
        [SerializeField] private Vector3 offsetCatB = new Vector3(-90f, 0f, 90f);
        [SerializeField] private Vector3 offsetCatC = new Vector3(-90f, 0f, 0f);
        [SerializeField] private Vector3 offsetCatD = new Vector3(0f, 0f, 180f);
        [SerializeField] private Vector3 offsetCatE = new Vector3(0f, 90f, 0f);

        [Header("Concentric Turn Rings - Line Widths (Inspector Controlled)")]
        [Tooltip("Line width of the selected/active Category ring")]
        [Range(2f, 50f)]
        [SerializeField] private float activeRingWidth = 20f;

        [Tooltip("Line width of the non-selected/inactive Category rings")]
        [Range(1f, 30f)]
        [SerializeField] private float inactiveRingWidth = 8f;

        [Header("Slide 03 Dedicated Camera Views (Inspector Controlled)")]
        [Tooltip("Camera position for Top / Radar view in Slide 03")]
        [SerializeField] private Vector3 topViewPosition = new Vector3(5750f, 8500f, 3467f);
        [Tooltip("Camera rotation (Euler) for Top / Radar view in Slide 03")]
        [SerializeField] private Vector3 topViewEuler = new Vector3(88f, 0f, 0f);

        [Tooltip("Camera position for Side Profile view in Slide 03")]
        [SerializeField] private Vector3 sideViewPosition = new Vector3(950f, 3200f, 3467f);
        [Tooltip("Camera rotation (Euler) for Side Profile view in Slide 03")]
        [SerializeField] private Vector3 sideViewEuler = new Vector3(15f, 90f, 0f);
        [Tooltip("Scale Top & Side camera distances from pattern center along with patternRadiusScale.")]
        [SerializeField] private bool scaleCamerasWithPattern = true;

        // Visual Objects
        private GameObject slide03Root;
        private LineRenderer[] ringLines = new LineRenderer[5];
        private Material[] ringMaterials = new Material[5];
        private GameObject slide01And02Aircraft;
        private Vector3 lastCenterPos = Vector3.zero;
        private float lastActiveWidth = -1f;
        private float lastInactiveWidth = -1f;
        private float lastRadiusScale = -1f;
        private float lastAircraftScale = -1f;
        private Vector3[] originalAircraftScales = new Vector3[5];
        private bool[] aircraftScaleCached = new bool[5];

        // Orbit tracking
        private float currentOrbitAngleRad = 0f;

        // Colors per category (ICAO standard / high-contrast palette)
        private static readonly Color[] CategoryColors = new Color[5]
        {
            new Color(0.13f, 0.77f, 0.37f, 1f), // A: Green
            new Color(0.22f, 0.74f, 0.97f, 1f), // B: Cyan / Sky Blue
            new Color(0.96f, 0.62f, 0.04f, 1f), // C: Amber / Gold
            new Color(0.66f, 0.33f, 0.97f, 1f), // D: Purple
            new Color(0.94f, 0.27f, 0.27f, 1f)  // E: Red / Coral
        };

        private static readonly string[] CategoryNames = new string[5]
        {
            "CATEGORY A (< 91 KT)",
            "CATEGORY B (91 - 120 KT)",
            "CATEGORY C (121 - 140 KT)",
            "CATEGORY D (141 - 165 KT)",
            "CATEGORY E (166 - 210 KT)"
        };

        private static readonly string[] AircraftNames = new string[5]
        {
            "Cessna General",
            "ATR-72 General",
            "Low-Poly Flight",
            "Airbus A320 General",
            "F-15 Eagle"
        };

        public int ActiveCategoryIndex => activeCategoryIndex;
        public bool IsPaused => isPaused;
        public bool IsSlide03Active => isSlide03Active;
        public float FlightSpeedMultiplier => flightSpeedMultiplier;
        public float ActiveRingWidth => activeRingWidth;
        public float InactiveRingWidth => inactiveRingWidth;
        public Vector3 TopViewPosition => ScaleCameraFromCenter(topViewPosition);
        public Vector3 TopViewEuler => topViewEuler;
        public Vector3 SideViewPosition => ScaleCameraFromCenter(sideViewPosition);
        public Vector3 SideViewEuler => sideViewEuler;

        private Vector3 ScaleCameraFromCenter(Vector3 camPos)
        {
            if (!scaleCamerasWithPattern) return camPos;
            Vector3 center = middlePointTransform != null ? middlePointTransform.position : fallbackMiddlePos;
            return center + (camPos - center) * Mathf.Max(0.1f, patternRadiusScale);
        }

        public float GetSpeedForCategory(int index)
        {
            switch (index)
            {
                case 0: return speedCatA;
                case 1: return speedCatB;
                case 2: return speedCatC;
                case 3: return speedCatD;
                case 4: return speedCatE;
                default: return speedCatC;
            }
        }

        public void SetSpeedForCategory(int index, float speedKnots)
        {
            switch (index)
            {
                case 0: speedCatA = speedKnots; break;
                case 1: speedCatB = speedKnots; break;
                case 2: speedCatC = speedKnots; break;
                case 3: speedCatD = speedKnots; break;
                case 4: speedCatE = speedKnots; break;
            }
        }

        public float GetMultiplierForCategory(int index)
        {
            switch (index)
            {
                case 0: return multiplierCatA;
                case 1: return multiplierCatB;
                case 2: return multiplierCatC;
                case 3: return multiplierCatD;
                case 4: return multiplierCatE;
                default: return 1.0f;
            }
        }

        public void SetMultiplierForCategory(int index, float multiplier)
        {
            switch (index)
            {
                case 0: multiplierCatA = multiplier; break;
                case 1: multiplierCatB = multiplier; break;
                case 2: multiplierCatC = multiplier; break;
                case 3: multiplierCatD = multiplier; break;
                case 4: multiplierCatE = multiplier; break;
            }
        }

        public float GetRadiusForCategory(int index)
        {
            float baseRadius;
            switch (index)
            {
                case 0: baseRadius = radiusCatA; break;
                case 1: baseRadius = radiusCatB; break;
                case 2: baseRadius = radiusCatC; break;
                case 3: baseRadius = radiusCatD; break;
                case 4: baseRadius = radiusCatE; break;
                default: baseRadius = radiusCatC; break;
            }
            return baseRadius * Mathf.Max(0.1f, patternRadiusScale);
        }

        public string GetCategoryName(int index) => (index >= 0 && index < 5) ? CategoryNames[index] : CategoryNames[2];
        public string GetAircraftName(int index) => (index >= 0 && index < 5) ? AircraftNames[index] : AircraftNames[2];

        private void Awake()
        {
            isSlide03Active = false;
            FindSceneReferences();
            CacheOriginalAircraftScales();
            CreateRingMaterials();
        }

        private void Start()
        {
            // On startup, Slide 01 is active. Ensure Slide 03's 5 aircraft are hidden so they don't linger on runway.
            HideAllAircraft();
        }

        public void FindSceneReferences()
        {
            if (middlePointTransform == null)
            {
                var mp = FindGameObjectEvenIfInactive("Slide03_Middle point");
                if (mp == null) mp = FindGameObjectEvenIfInactive("slide03_middle_point");
                if (mp == null) mp = FindGameObjectEvenIfInactive("Slide03_MiddlePoint");
                if (mp == null) mp = FindGameObjectEvenIfInactive("Middle point");
                if (mp != null) middlePointTransform = mp.transform;
            }

            if (vorStationTransform == null)
            {
                var vor = FindGameObjectEvenIfInactive("VHP1 (1)");
                if (vor == null) vor = FindGameObjectEvenIfInactive("VPH1 (1)");
                if (vor == null) vor = FindGameObjectEvenIfInactive("VHP1");
                if (vor == null) vor = FindGameObjectEvenIfInactive("VPH1");
                if (vor != null) vorStationTransform = vor.transform;
            }

            if (aircraftCatA == null) aircraftCatA = FindGameObjectEvenIfInactive("Cesna_General");
            if (aircraftCatB == null) aircraftCatB = FindGameObjectEvenIfInactive("ATR72_General");
            if (aircraftCatC == null)
            {
                aircraftCatC = FindGameObjectEvenIfInactive("Low Poly Filler Flight_ for_slide_03");
                if (aircraftCatC == null) aircraftCatC = FindGameObjectEvenIfInactive("low poly_for_slide03");
                if (aircraftCatC == null) aircraftCatC = FindGameObjectEvenIfInactive("Low Poly Filler Flight_for_slide03");
                if (aircraftCatC == null) aircraftCatC = FindGameObjectMatching(n =>
                    (n.ToLower().Contains("low poly") || n.ToLower().Contains("low_poly")) &&
                    (n.ToLower().Contains("slide03") || n.ToLower().Contains("slide_03") || n.ToLower().Contains("slide 03")));
            }
            if (aircraftCatD == null) aircraftCatD = FindGameObjectEvenIfInactive("A380_General");
            if (aircraftCatD == null) aircraftCatD = FindGameObjectEvenIfInactive("A320_General");
            if (aircraftCatE == null) aircraftCatE = FindGameObjectEvenIfInactive("F-15Eagle");

            if (slide01And02Aircraft == null)
            {
                slide01And02Aircraft = FindGameObjectEvenIfInactive("Low Poly Filler Flight");
                if (slide01And02Aircraft == null) slide01And02Aircraft = FindGameObjectEvenIfInactive("Low Poly Filler Flight (5)");
            }
        }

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

        private GameObject FindGameObjectMatching(System.Predicate<string> predicate)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (predicate(root.name)) return root;
                var found = FindInChildrenMatching(root.transform, predicate);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private Transform FindInChildrenMatching(Transform parent, System.Predicate<string> predicate)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (predicate(child.name)) return child;
                var found = FindInChildrenMatching(child, predicate);
                if (found != null) return found;
            }
            return null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (slide03Root != null && slide03Root.activeSelf)
            {
                UpdateRingsVisual();
            }
        }
#endif

        private void CreateRingMaterials()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");

            for (int i = 0; i < 5; i++)
            {
                if (ringMaterials[i] == null)
                {
                    ringMaterials[i] = new Material(unlitShader);
                    ringMaterials[i].color = CategoryColors[i];
                }
            }
        }

        public void ActivateSlide03()
        {
            isSlide03Active = true;
            FindSceneReferences();
            CreateRingMaterials();

            // Hide Slide 01/02 aircraft while Slide 03 is active so it doesn't linger on the runway
            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(false);
            }

            if (slide03Root == null)
            {
                BuildSlide03Diorama();
            }
            else
            {
                slide03Root.SetActive(true);
            }

            SetCategory(activeCategoryIndex);
            ApplyAircraftScale();
            isPaused = false;

            // Automatically switch camera to Slide 03 Top View
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.TopRadar, immediate: true);
            }
        }

        public void DeactivateSlide03()
        {
            isSlide03Active = false;
            isPaused = false;
            HideAllAircraft();

            if (slide03Root != null)
            {
                slide03Root.SetActive(false);
            }

            // Restore Slide 01/02 aircraft
            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(true);
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        public void SetCategory(int catIndex)
        {
            activeCategoryIndex = Mathf.Clamp(catIndex, 0, 4);

            // 1. Hide all 5 Slide 03 aircraft
            HideAllAircraft();

            // Only show the active one if Slide 03 is actively running
            if (isSlide03Active)
            {
                ApplyAircraftScale();
                GameObject activeAc = GetActiveAircraft();
                if (activeAc != null)
                {
                    activeAc.SetActive(true);
                }

                // 2. Update concentric rings visual styling
                UpdateRingsVisual();
            }
        }

        private GameObject GetAircraftByIndex(int index)
        {
            switch (index)
            {
                case 0: return aircraftCatA;
                case 1: return aircraftCatB;
                case 2: return aircraftCatC;
                case 3: return aircraftCatD;
                case 4: return aircraftCatE;
                default: return aircraftCatC;
            }
        }

        private void CacheOriginalAircraftScales()
        {
            for (int i = 0; i < 5; i++)
            {
                GameObject ac = GetAircraftByIndex(i);
                if (ac != null && !aircraftScaleCached[i])
                {
                    originalAircraftScales[i] = ac.transform.localScale;
                    aircraftScaleCached[i] = true;
                }
            }
        }

        private void ApplyAircraftScale()
        {
            CacheOriginalAircraftScales();
            float mult = Mathf.Max(0.1f, aircraftScaleMultiplier);
            lastAircraftScale = aircraftScaleMultiplier;
            for (int i = 0; i < 5; i++)
            {
                GameObject ac = GetAircraftByIndex(i);
                if (ac != null && aircraftScaleCached[i])
                {
                    ac.transform.localScale = originalAircraftScales[i] * mult;
                }
            }
        }

        [ContextMenu("Reset Offsets To Scene Rotations")]
        public void ResetOffsetsToSceneRotations()
        {
            offsetCatA = new Vector3(-90f, 0f, 0f);
            offsetCatB = new Vector3(-90f, 0f, 90f);
            offsetCatC = new Vector3(-90f, 0f, 0f);
            offsetCatD = new Vector3(0f, 0f, 180f);
            offsetCatE = new Vector3(0f, 90f, 0f);
        }

        private void HideAllAircraft()
        {
            if (aircraftCatA != null) aircraftCatA.SetActive(false);
            if (aircraftCatB != null) aircraftCatB.SetActive(false);
            if (aircraftCatC != null) aircraftCatC.SetActive(false);
            if (aircraftCatD != null) aircraftCatD.SetActive(false);
            if (aircraftCatE != null) aircraftCatE.SetActive(false);
        }

        public GameObject GetActiveAircraft()
        {
            switch (activeCategoryIndex)
            {
                case 0: return aircraftCatA;
                case 1: return aircraftCatB;
                case 2: return aircraftCatC;
                case 3: return aircraftCatD;
                case 4: return aircraftCatE;
                default: return aircraftCatC;
            }
        }

        private Vector3 GetActiveModelOffset()
        {
            switch (activeCategoryIndex)
            {
                case 0: return offsetCatA;
                case 1: return offsetCatB;
                case 2: return offsetCatC;
                case 3: return offsetCatD;
                case 4: return offsetCatE;
                default: return offsetCatC;
            }
        }

        private void BuildSlide03Diorama()
        {
            slide03Root = new GameObject("Slide03_SpeedCategories_Diorama");

            Vector3 center = middlePointTransform != null ? middlePointTransform.position : fallbackMiddlePos;
            lastCenterPos = center;

            // Build 5 concentric circle lines
            for (int i = 0; i < 5; i++)
            {
                ringLines[i] = CreateCircleLine(slide03Root.transform, $"TurnRing_CAT_{((char)('A' + i))}", ringMaterials[i]);
            }

            UpdateRingsVisual();
        }

        private LineRenderer CreateCircleLine(Transform parent, string name, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.material = mat;
            lr.loop = true;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private void UpdateRingsVisual()
        {
            Vector3 center = middlePointTransform != null ? middlePointTransform.position : fallbackMiddlePos;
            int segments = 72;

            for (int i = 0; i < 5; i++)
            {
                if (ringLines[i] == null) continue;

                float r = GetRadiusForCategory(i);
                bool isActive = (i == activeCategoryIndex);

                ringLines[i].positionCount = segments;
                ringLines[i].startWidth = isActive ? activeRingWidth : inactiveRingWidth;
                ringLines[i].endWidth = isActive ? activeRingWidth : inactiveRingWidth;

                Color c = CategoryColors[i];
                c.a = isActive ? 1.0f : 0.22f;
                ringLines[i].material.color = c;

                for (int s = 0; s < segments; s++)
                {
                    float ang = (float)s / segments * Mathf.PI * 2f;
                    float x = center.x + r * Mathf.Sin(ang);
                    float z = center.z + r * Mathf.Cos(ang);
                    float y = center.y;
                    ringLines[i].SetPosition(s, new Vector3(x, y, z));
                }
            }
        }

        private void Update()
        {
            if (!isSlide03Active) return;

            GameObject activeAc = GetActiveAircraft();
            if (activeAc == null) return;

            Vector3 center = middlePointTransform != null ? middlePointTransform.position : fallbackMiddlePos;

            // Dynamically refresh ring positions whenever the center anchor moves
            if (Vector3.SqrMagnitude(center - lastCenterPos) > 0.01f)
            {
                lastCenterPos = center;
                UpdateRingsVisual();
            }

            // Dynamically refresh ring line widths or pattern scale if changed live in Inspector
            if (Mathf.Abs(activeRingWidth - lastActiveWidth) > 0.05f ||
                Mathf.Abs(inactiveRingWidth - lastInactiveWidth) > 0.05f ||
                Mathf.Abs(patternRadiusScale - lastRadiusScale) > 0.001f)
            {
                lastActiveWidth = activeRingWidth;
                lastInactiveWidth = inactiveRingWidth;
                lastRadiusScale = patternRadiusScale;
                UpdateRingsVisual();
            }

            if (Mathf.Abs(aircraftScaleMultiplier - lastAircraftScale) > 0.001f)
            {
                ApplyAircraftScale();
            }

            float r = GetRadiusForCategory(activeCategoryIndex);
            float speedKnots = GetSpeedForCategory(activeCategoryIndex);
            float catMultiplier = GetMultiplierForCategory(activeCategoryIndex);

            // Compute angular velocity: linearSpeed / radius
            // 1 knot = 0.514444 m/s
            float linearSpeed = speedKnots * 0.514444f * flightSpeedMultiplier * catMultiplier;
            float omega = (r > 10f) ? (linearSpeed / r) : 0.1f;

            if (!isPaused)
            {
                currentOrbitAngleRad += omega * Time.deltaTime;
                if (currentOrbitAngleRad > Mathf.PI * 2f) currentOrbitAngleRad -= Mathf.PI * 2f;
            }

            // Aircraft Position on circle
            float x = center.x + r * Mathf.Sin(currentOrbitAngleRad);
            float z = center.z + r * Mathf.Cos(currentOrbitAngleRad);
            float y = center.y;
            Vector3 planePos = new Vector3(x, y, z);
            activeAc.transform.position = planePos;

            // Tangent forward direction (moving counter-clockwise around center)
            Vector3 tangentForward = new Vector3(Mathf.Cos(currentOrbitAngleRad), 0f, -Mathf.Sin(currentOrbitAngleRad)).normalized;

            // Inward radial direction pointing from plane toward center
            Vector3 toCenter = (center - planePos).normalized;

            // Inward bank: tilt up vector toward the center by bankAngleDegrees
            float bankRad = bankAngleDegrees * Mathf.Deg2Rad;
            Vector3 bankedUp = (Vector3.up * Mathf.Cos(bankRad) + toCenter * Mathf.Sin(bankRad)).normalized;

            // Apply orientation with model intrinsic offset
            if (tangentForward.sqrMagnitude > 0.001f)
            {
                Quaternion flightLook = Quaternion.LookRotation(tangentForward, bankedUp);
                activeAc.transform.rotation = flightLook * Quaternion.Euler(GetActiveModelOffset());
            }
        }
    }
}
