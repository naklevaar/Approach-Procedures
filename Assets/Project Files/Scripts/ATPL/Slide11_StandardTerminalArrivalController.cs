using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    /// <summary>
    /// Slide 11 Controller: Standard Terminal Arrival (STAR) Procedures (Figure 8.7)
    /// 
    /// Oxford ATPL / ICAO Doc 8168 PANS-OPS Core Principles:
    /// - Purpose: Connects the en-route phase (airway/en-route waypoint) to the terminal approach environment.
    /// - Pilot Altitude Profile:
    ///   * LOREL: 10,000 FT (En-Route Airway Entry Fix)
    ///   * BEXIL: 6,000 FT (Intermediate STAR Gate)
    ///   * KOPOR: 3,000 FT (Sequencing Feeder Fix)
    ///   * IAF DELTA: 2,000 FT (Initial Approach Fix - STAR OFFICIALLY TERMINATES HERE)
    /// - Active Leg Highlighting:
    ///   * When aircraft flies a section (e.g. LOREL -> BEXIL), that line is highlighted in noticeable Electric Gold.
    ///   * When aircraft flies through that section, it returns to normal cyan; next section highlights.
    /// - No circles as per pilot directive (gate rings & ground rings eliminated; clean laser pillars & beacon markers).
    /// - Scale 2000 dedicated aircraft.
    /// </summary>
    public class Slide11_StandardTerminalArrivalController : MonoBehaviour
    {
        [Header("Slide 11 Active State")]
        [SerializeField] private bool isSlide11Active = false;
        public bool IsSlide11Active => isSlide11Active;

        [Header("STAR Route Waypoint Coordinates (Entry -> FL100 -> 7000 -> IAF 4000)")]
        [Tooltip("Plane Entry Point before Point 1 (Pos Star F1)")]
        [SerializeField] private Vector3 posStartEntry = new Vector3(-37137f, 15013f, -54047f);
        [Tooltip("Point 1: Pos Star F1 (FL100 / 10,000 FT STAR)")]
        [SerializeField] private Vector3 posStarFl100 = new Vector3(-37137f, 13424f, -45213f);
        [Tooltip("Point 2: 7,000 FT STAR Intermediate")]
        [SerializeField] private Vector3 posStar7000 = new Vector3(-34282f, 10999f, -17303f);
        [Tooltip("Point 3: 4,000 FT IAF (stops at the turn toward the runway)")]
        [SerializeField] private Vector3 posIaf4000 = new Vector3(-25000f, 6500f, 6000f);
        [Tooltip("Radius of the IAF 4,000 FT circle marker")]
        [SerializeField] private float iafCircleRadius = 2600f;
        [Tooltip("Keep false so aircraft stops at the last point instead of flying a circle afterwards")]
        [SerializeField] private bool flyIafCircle = false;
        [Tooltip("How strongly Segment 2 (Point 2 -> Point 3) curves toward the runway approach direction (0 = straight, 1 = full turn toward runway)")]
        [Range(0f, 1f)]
        [SerializeField] private float seg2RunwayCurveAmount = 0.55f;
        [Tooltip("Runway threshold target used to aim the end of Segment 2 realistically toward the runway")]
        [SerializeField] private Vector3 runwayAimTarget = new Vector3(-845f, 185f, 192f);

        [Header("Dedicated Slide 11 Aircraft (Scale 2000)")]
        [SerializeField] private GameObject aircraftSlide11;
        [Tooltip("Aircraft scale multiplier in Inspector (Scale 2000 as explicitly directed)")]
        [Range(500f, 3000f)]
        [SerializeField] private float aircraftScaleMultiplier = 2000f;
        [SerializeField] private Vector3 aircraftScale = new Vector3(2000f, 2000f, 2000f);
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);

        [Header("STAR Flight Speed & Animation")]
        [Tooltip("Base speed in world units/sec")]
        [SerializeField] private float flightSpeedWorldUnits = 1800f;
        [Range(0.1f, 5.0f)]
        [SerializeField] private float flightSpeedMultiplier = 1.0f;
        [SerializeField] private bool isPaused = false;
        [SerializeField] private bool hasReachedEnd = false;
        [Range(0f, 1f)]
        [SerializeField] private float starProgress = 0f;

        public bool IsPaused => isPaused;
        public bool HasReachedEnd => hasReachedEnd;
        public float StarProgress { get => starProgress; set { starProgress = Mathf.Clamp01(value); OnProgressScrubbed(); } }
        public float FlightSpeedMultiplier { get => flightSpeedMultiplier; set => flightSpeedMultiplier = value; }

        [Header("Path Visual Colors & Dynamic Highlighting")]
        [SerializeField] private Color normalPathColor = new Color(0.25f, 0.68f, 1.0f, 0.75f);
        [SerializeField] private Color activeSegmentColor = new Color(1.0f, 0.92f, 0.12f, 1.0f); // Bright Electric Gold
        [SerializeField] private float normalLineWidth = 35f;
        [SerializeField] private float highlightLineWidth = 55f;
        [SerializeField] private float laserPillarLineWidth = 22f;

        [Header("Cockpit POV Tuning for Slide 11 (Scale 2000 Plane)")]
        [SerializeField] private float cockpitForwardOffset = 440f;
        [SerializeField] private float cockpitHeightOffset = 80f;
        [SerializeField] private float cockpitPitchOffset = 2.0f;

        [Header("3-Point Side Profile Views (Inspector Tweakable)")]
        [SerializeField] private bool useThreePointSideCam = true;
        [SerializeField] private bool followAircraftInSideView = false;
        [SerializeField] private int sideCamOverrideIndex = -1; // -1 = Auto by active STAR point
        [SerializeField] private Vector3 sideCamEntryPosition = new Vector3(-39845f, 15990f, -44630f);
        [SerializeField] private Vector3 sideCamEntryEuler = new Quaternion(0.134269118f, 0.863630772f, -0.309676886f, 0.374451399f).eulerAngles;
        [SerializeField] private Vector3 sideCam1Position = new Vector3(-41395f, 17854f, -36198f);
        [SerializeField] private Vector3 sideCam1Euler = new Quaternion(-0.153397858f, -0.717339754f, 0.180362642f, -0.655257285f).eulerAngles;
        [SerializeField] private Vector3 sideCam2Position = new Vector3(-41721f, 13393f, -13069f);
        [SerializeField] private Vector3 sideCam2Euler = new Quaternion(-0.153397739f, -0.717339873f, 0.180362761f, -0.655257165f).eulerAngles;
        [SerializeField] private Vector3 sideCam3Position = new Vector3(-34000f, 9500f, 8000f);
        [SerializeField] private Vector3 sideCam3Euler = new Quaternion(-0.153397739f, -0.717339873f, 0.180362761f, -0.655257165f).eulerAngles;

        [Header("Legacy Side Follow Fallback (Disabled by default)")]
        [SerializeField] private float sideFollowDistance = 3200f;
        [SerializeField] private float sideFollowHeight = 550f;
        [SerializeField] private float sideFollowTrailOffset = 500f;
        [SerializeField] private float sideFollowLookHeight = 40f;
        [SerializeField] private float sideFollowSmoothSpeed = 4.0f;
        [SerializeField] private Vector3 topViewPosition = new Vector3(2500f, 22000f, 14000f);
        [SerializeField] private Vector3 topViewEuler = new Vector3(90f, 180f, 0f);
        public bool FollowAircraftInSideView => !useThreePointSideCam && followAircraftInSideView && aircraftSlide11 != null;
        private Vector3 smoothedSideFollowForward = Vector3.back;

        // Path sample structure for arc-length parameterized smooth flight
        public struct StarPathSample
        {
            public Vector3 position;
            public Vector3 forward;
            public float cumulativeDistance;
            public float turnRate;
            public float currentAltitudeFt;
            public float currentSpeedKt;
            public string legName;
            public int segmentIndex; // 0: Lorel->Bexil, 1: Bexil->Kopor, 2: Kopor->IAF
        }

        private List<StarPathSample> starSamples = new List<StarPathSample>();
        private float totalStarPathDistance = 0f;
        private float distEntryToFl100 = 0f;
        private float distLorelToBexil = 0f;
        private float distBexilToKopor = 0f;
        private float currentDistanceAlongPath = 0f;
        private Quaternion currentFlightRot = Quaternion.identity;
        private int currentActiveSegment = -1;

        // Visual Diorama GameObjects
        private GameObject slide11Root;
        private LineRenderer lineSeg1; // LOREL -> BEXIL
        private LineRenderer lineSeg2; // BEXIL -> KOPOR
        private LineRenderer lineSeg3; // KOPOR -> IAF DELTA

        [Header("Screen Space Images (Slide10_images)")]
        [SerializeField] private GameObject screenSpaceImagesRoot;
        [SerializeField] private GameObject imgStarBexil;
        [SerializeField] private GameObject imgStarKopor;
        [SerializeField] private GameObject imgIafDelta;
        private LineRenderer initialApproachLine; // Post-STAR to IF
        private List<LineRenderer> laserPillars = new List<LineRenderer>();
        private List<TextMesh> billboardLabels = new List<TextMesh>();

        [Header("3D Waypoint Labels")]
        [Tooltip("If true, procedural 3D TextMesh billboard labels are spawned above waypoints. Kept false by default to remove 3D text in Slide 10.")]
        [SerializeField] private bool show3DWaypointLabels = false;
        public bool Show3DWaypointLabels { get => show3DWaypointLabels; set => show3DWaypointLabels = value; }

        // Cached other slide aircraft for total isolation
        private GameObject slide01And02Aircraft;
        private GameObject slide03Aircraft;
        private GameObject slide04Aircraft;
        private GameObject slide05Aircraft;
        private GameObject slide06Aircraft;
        private GameObject slide07Aircraft;
        private GameObject slide08Aircraft;

        private void Awake()
        {
            FindSceneReferences();
            BuildSTARPathSpline();
        }

        private void Start()
        {
            if (isSlide11Active)
            {
                ActivateSlide11();
            }
        }

        private void Update()
        {
            if (!isSlide11Active || totalStarPathDistance <= 1f) return;

            if (!isPaused && !hasReachedEnd)
            {
                currentDistanceAlongPath += flightSpeedWorldUnits * flightSpeedMultiplier * Time.deltaTime;
                if (currentDistanceAlongPath >= totalStarPathDistance)
                {
                    currentDistanceAlongPath = totalStarPathDistance;
                    hasReachedEnd = true;
                }
                float activeLen = Mathf.Max(1f, totalStarPathDistance - distEntryToFl100);
                starProgress = (currentDistanceAlongPath <= distEntryToFl100)
                    ? 0f
                    : Mathf.Clamp01((currentDistanceAlongPath - distEntryToFl100) / activeLen);
            }
            else if (isPaused)
            {
                float activeLen = Mathf.Max(0f, totalStarPathDistance - distEntryToFl100);
                currentDistanceAlongPath = distEntryToFl100 + starProgress * activeLen;
                hasReachedEnd = currentDistanceAlongPath >= totalStarPathDistance;
            }

            UpdateAircraftPoseAndTelemetry();
            UpdateSegmentHighlighting();
            UpdateScreenSpaceImages();
        }

        private void LateUpdate()
        {
            if (!isSlide11Active) return;

            // Keep all 3D labels billboarded towards active camera
            Camera cam = Camera.main;
            if (cam != null && billboardLabels != null)
            {
                Quaternion camRot = cam.transform.rotation;
                for (int i = 0; i < billboardLabels.Count; i++)
                {
                    if (billboardLabels[i] != null)
                    {
                        billboardLabels[i].transform.rotation = camRot;
                    }
                }
            }
        }

        private void OnValidate()
        {
            if (aircraftScaleMultiplier > 0f)
            {
                aircraftScale = new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier);
            }

            if (Application.isPlaying && isSlide11Active)
            {
                EnsureDedicatedAircraft();
                BuildSTARPathSpline();
                UpdateSegmentHighlighting();
            }
        }

        public void FindSceneReferences()
        {
            if (slide01And02Aircraft == null) slide01And02Aircraft = GameObject.Find("Low Poly Filler Flight");
            if (slide03Aircraft == null) slide03Aircraft = GameObject.Find("Low Poly Filler Flight_ for_slide_03");
            if (slide04Aircraft == null) slide04Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_04");
            if (slide05Aircraft == null) slide05Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_05");
            if (slide06Aircraft == null) slide06Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_06");
            if (slide07Aircraft == null) slide07Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_07");
            if (slide08Aircraft == null) slide08Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_08");

            // Also check inactive objects if null
            if (slide01And02Aircraft == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name == "Low Poly Filler Flight")
                    {
                        slide01And02Aircraft = go;
                        break;
                    }
                }
            }
        }

        public void ActivateSlide11()
        {
            isSlide11Active = true;
            FindSceneReferences();

            // Slide 10 exclusively: expand Cockpit_POV_Camera far clipping plane to 100000 for vast STAR arrival
            SetCockpitCameraFarClip(100000f);

            // 1. Ensure dedicated scale-2000 aircraft exists BEFORE deactivating others
            EnsureDedicatedAircraft();

            // 2. Isolate other slide planes
            IsolateOtherSlideAircraft();

            if (aircraftSlide11 != null)
            {
                aircraftSlide11.SetActive(true);
            }

            // 3. Build path & diorama
            BuildSTARPathSpline();
            BuildVisualDioramaElements();

            currentDistanceAlongPath = 0f;
            starProgress = 0f;
            hasReachedEnd = false;
            currentActiveSegment = -1;
            UpdateAircraftPoseAndTelemetry();
            UpdateSegmentHighlighting();
            UpdateScreenSpaceImages();

            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.SideProfile, immediate: true);
            }
        }

        public void DeactivateSlide11()
        {
            isSlide11Active = false;

            if (aircraftSlide11 != null)
            {
                aircraftSlide11.SetActive(false);
            }

            if (slide11Root != null)
            {
                slide11Root.SetActive(false);
            }

            if (screenSpaceImagesRoot != null)
            {
                screenSpaceImagesRoot.SetActive(false);
            }

            // Restore base aircraft for Slide 01 and Slide 02
            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(true);
            }

            // Restore Cockpit_POV_Camera far clipping plane to normal 10000 when leaving Slide 10
            SetCockpitCameraFarClip(10000f);
        }

        private void SetCockpitCameraFarClip(float farDist)
        {
            var camObj = GameObject.Find("Cockpit_POV_Camera");
            if (camObj != null)
            {
                var cam = camObj.GetComponent<Camera>();
                if (cam != null) cam.farClipPlane = farDist;
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        /// <summary>
        /// Restarts the STAR aircraft animation from Point 1 (FL100) cleanly.
        /// </summary>
        public void RestartAnimation()
        {
            currentDistanceAlongPath = 0f;
            starProgress = 0f;
            hasReachedEnd = false;
            isPaused = false;
            currentActiveSegment = -1;
            UpdateAircraftPoseAndTelemetry();
            UpdateSegmentHighlighting();
            UpdateScreenSpaceImages();
        }

        public void SetSideCamPoint(int index)
        {
            sideCamOverrideIndex = index;
        }

        private void OnProgressScrubbed()
        {
            if (totalStarPathDistance > 0f)
            {
                float activeLen = Mathf.Max(0f, totalStarPathDistance - distEntryToFl100);
                currentDistanceAlongPath = distEntryToFl100 + starProgress * activeLen;
                hasReachedEnd = currentDistanceAlongPath >= totalStarPathDistance;
                UpdateAircraftPoseAndTelemetry();
                UpdateSegmentHighlighting();
            }
        }

        private void EnsureDedicatedAircraft()
        {
            Vector3 targetScale = (aircraftScaleMultiplier > 0f)
                ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                : aircraftScale;

            if (aircraftSlide11 != null)
            {
                aircraftSlide11.transform.localScale = targetScale;
                aircraftSlide11.SetActive(true);
                return;
            }

            // Check if already in scene
            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_11");
            if (existing == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name == "Low Poly Filler Flight_for_slide_11")
                    {
                        existing = go;
                        break;
                    }
                }
            }

            if (existing != null)
            {
                aircraftSlide11 = existing;
                aircraftSlide11.transform.localScale = targetScale;
                aircraftSlide11.SetActive(true);
                return;
            }

            // Find template among active or inactive scene objects
            GameObject template = slide01And02Aircraft;
            if (template == null) template = GameObject.Find("Low Poly Filler Flight");
            if (template == null) template = GameObject.Find("Low Poly Filler Flight (5)");
            if (template == null) template = slide08Aircraft;
            if (template == null) template = slide07Aircraft;

            if (template == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && (go.name == "Low Poly Filler Flight" || go.name == "Low Poly Filler Flight (5)" || go.name == "Low Poly Filler Flight_for_slide_08"))
                    {
                        template = go;
                        break;
                    }
                }
            }

            if (template != null)
            {
                aircraftSlide11 = Instantiate(template);
                aircraftSlide11.name = "Low Poly Filler Flight_for_slide_11";
                aircraftSlide11.transform.localScale = targetScale;
                aircraftSlide11.SetActive(true);
            }
            else
            {
                Debug.LogError("[Slide 11] Could not find 'Low Poly Filler Flight' template to instantiate aircraft!");
            }
        }

        private void IsolateOtherSlideAircraft()
        {
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(false);
            if (slide03Aircraft != null) slide03Aircraft.SetActive(false);
            if (slide04Aircraft != null) slide04Aircraft.SetActive(false);
            if (slide05Aircraft != null) slide05Aircraft.SetActive(false);
            if (slide06Aircraft != null) slide06Aircraft.SetActive(false);
            if (slide07Aircraft != null) slide07Aircraft.SetActive(false);
            if (slide08Aircraft != null) slide08Aircraft.SetActive(false);

            var extra08 = GameObject.Find("Low Poly Filler Flight_for_slide_08");
            if (extra08 != null && extra08 != aircraftSlide11) extra08.SetActive(false);
            var extra07 = GameObject.Find("Low Poly Filler Flight_for_slide_07");
            if (extra07 != null && extra07 != aircraftSlide11) extra07.SetActive(false);
        }

        #region Path Spline Generation (Catmull-Rom Inbound Arc & Segment Splitting)

        private void BuildSTARPathSpline()
        {
            starSamples.Clear();

            // 4-Point Meeting Diagram STAR Route:
            // Entry: posStartEntry -> P0: posStarFl100 (Pos Star F1) -> P1: posStar7000 -> P2: posIaf4000
            Vector3 pEntry = posStartEntry;
            Vector3 p0 = posStarFl100;
            Vector3 p1 = posStar7000;
            Vector3 p2 = posIaf4000;

            List<Vector3> seg1Points = new List<Vector3>();
            List<Vector3> seg2Points = new List<Vector3>();
            List<Vector3> seg3Points = new List<Vector3>();

            // Segment 1: Entry -> Pos Star F1 -> 7,000 FT STAR
            int entrySteps = 20;
            for (int i = 0; i < entrySteps; i++)
            {
                float t = i / (float)entrySteps;
                seg1Points.Add(Vector3.Lerp(pEntry, p0, t));
            }
            int stepsPerSegment = 45;
            for (int i = 0; i <= stepsPerSegment; i++)
            {
                float t = i / (float)stepsPerSegment;
                seg1Points.Add(Vector3.Lerp(p0, p1, t));
            }

            // Segment 2: 7,000 FT STAR -> 4,000 FT IAF (Smooth C1 curve banking gently toward the runway)
            Vector3 dir1 = (p1 - p0).sqrMagnitude > 0.001f ? (p1 - p0).normalized : Vector3.forward;
            Vector3 chord2 = (p2 - p1).sqrMagnitude > 0.001f ? (p2 - p1).normalized : Vector3.forward;
            Vector3 toRunwayFlat = new Vector3(runwayAimTarget.x - p2.x, 0f, runwayAimTarget.z - p2.z);
            if (toRunwayFlat.sqrMagnitude < 0.001f) toRunwayFlat = chord2;
            toRunwayFlat.Normalize();
            Vector3 endTangent2 = Vector3.Slerp(chord2, new Vector3(toRunwayFlat.x, chord2.y, toRunwayFlat.z).normalized, Mathf.Clamp01(seg2RunwayCurveAmount)).normalized;

            float seg2Dist = Vector3.Distance(p1, p2);
            float lead2 = seg2Dist * 0.38f;
            Vector3 c2_1 = p1 + dir1 * lead2;
            Vector3 c2_2 = p2 - endTangent2 * lead2;

            for (int i = 0; i <= stepsPerSegment; i++)
            {
                float t = i / (float)stepsPerSegment;
                float omt = 1f - t;
                Vector3 pt = (omt * omt * omt) * p1
                           + (3f * omt * omt * t) * c2_1
                           + (3f * omt * t * t) * c2_2
                           + (t * t * t) * p2;
                seg2Points.Add(pt);
            }

            // Segment 3: 4,000 FT IAF Orbit Circle (tangent-continuous with incoming track p1 -> p2)
            Vector3 flatIn = new Vector3(p2.x - p1.x, 0f, p2.z - p1.z);
            if (flatIn.sqrMagnitude < 0.001f) flatIn = Vector3.back;
            flatIn.Normalize();
            Vector3 leftNormal = Vector3.Cross(flatIn, Vector3.up).normalized;
            float r = Mathf.Max(200f, iafCircleRadius);
            Vector3 circleCenter = p2 + leftNormal * r;
            Vector3 startRadial = p2 - circleCenter;
            float startAngle = Mathf.Atan2(startRadial.z, startRadial.x);

            int circleSteps = 60;
            for (int i = 0; i <= circleSteps; i++)
            {
                float t = i / (float)circleSteps;
                float angle = startAngle - t * Mathf.PI * 2f;
                Vector3 pt = circleCenter + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                pt.y = p2.y;
                seg3Points.Add(pt);
            }

            // Combine into unified sampled trajectory
            List<Vector3> combinedRaw = new List<Vector3>();
            List<int> segmentIds = new List<int>();

            for (int i = 0; i < seg1Points.Count - 1; i++)
            {
                combinedRaw.Add(seg1Points[i]);
                segmentIds.Add(0);
            }
            for (int i = 0; i < seg2Points.Count - 1; i++)
            {
                combinedRaw.Add(seg2Points[i]);
                segmentIds.Add(1);
            }
            if (flyIafCircle)
            {
                for (int i = 0; i < seg3Points.Count; i++)
                {
                    combinedRaw.Add(seg3Points[i]);
                    segmentIds.Add(2);
                }
            }
            else
            {
                combinedRaw.Add(p2);
                segmentIds.Add(1);
            }

            float cumDist = 0f;
            int totalPts = combinedRaw.Count;

            for (int i = 0; i < totalPts; i++)
            {
                if (i > 0)
                {
                    cumDist += Vector3.Distance(combinedRaw[i - 1], combinedRaw[i]);
                }

                if (i == entrySteps)
                {
                    distEntryToFl100 = cumDist;
                }

                if (segmentIds[i] == 0)
                {
                    distLorelToBexil = cumDist;
                }
                else if (segmentIds[i] == 1)
                {
                    distBexilToKopor = cumDist;
                }

                Vector3 fwd;
                if (i < totalPts - 1)
                {
                    fwd = (combinedRaw[i + 1] - combinedRaw[i]).normalized;
                }
                else
                {
                    fwd = (combinedRaw[i] - combinedRaw[i - 1]).normalized;
                }

                if (fwd.sqrMagnitude < 0.0001f) fwd = -Vector3.forward;

                float turnRate = 0f;
                if (i > 0 && i < totalPts - 1)
                {
                    Vector3 prevFwd = (combinedRaw[i] - combinedRaw[i - 1]).normalized;
                    Vector3 nextFwd = (combinedRaw[i + 1] - combinedRaw[i]).normalized;
                    turnRate = Vector3.SignedAngle(prevFwd, nextFwd, Vector3.up);
                }

                int segId = segmentIds[i];
                float altFt;
                float spdKt;
                string leg;

                if (segId == 0)
                {
                    float u = (float)i / Mathf.Max(1, seg1Points.Count - 1);
                    altFt = Mathf.Lerp(10000f, 7000f, u);
                    spdKt = Mathf.Lerp(250f, 220f, u);
                    leg = "STAR FL100 -> 7,000 FT (10,000 FT -> 7,000 FT)";
                }
                else if (segId == 1)
                {
                    int localIdx = i - (seg1Points.Count - 1);
                    float u = (float)localIdx / Mathf.Max(1, seg2Points.Count - 1);
                    altFt = Mathf.Lerp(7000f, 4000f, u);
                    spdKt = Mathf.Lerp(220f, 190f, u);
                    leg = "STAR 7,000 FT -> IAF 4,000 FT (7,000 FT -> 4,000 FT)";
                }
                else
                {
                    altFt = 4000f;
                    spdKt = 180f;
                    leg = "IAF HOLDING / ORBIT CIRCLE (4,000 FT)";
                }

                starSamples.Add(new StarPathSample
                {
                    position = combinedRaw[i],
                    forward = fwd,
                    cumulativeDistance = cumDist,
                    turnRate = turnRate,
                    currentAltitudeFt = altFt,
                    currentSpeedKt = spdKt,
                    legName = leg,
                    segmentIndex = segId
                });
            }

            totalStarPathDistance = cumDist;

            // Immediately update LineRenderers with segment geometry (end circle removed unless flyIafCircle is enabled)
            UpdateLinePositions(lineSeg1, seg1Points);
            UpdateLinePositions(lineSeg2, seg2Points);
            if (lineSeg3 != null)
            {
                lineSeg3.gameObject.SetActive(flyIafCircle);
                if (flyIafCircle)
                {
                    UpdateLinePositions(lineSeg3, seg3Points);
                }
                else
                {
                    lineSeg3.positionCount = 0;
                }
            }
        }

        private Vector3 EvaluateCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;

            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        private void UpdateLinePositions(LineRenderer lr, List<Vector3> pts)
        {
            if (lr == null || pts == null || pts.Count == 0) return;
            lr.positionCount = pts.Count;
            for (int i = 0; i < pts.Count; i++)
            {
                lr.SetPosition(i, pts[i]);
            }
        }

        #endregion

        #region Visual Diorama Elements (Laser Pillars, Waypoints & Dynamic Segment Highlighting)

        private void BuildVisualDioramaElements()
        {
            if (slide11Root != null)
            {
                slide11Root.SetActive(true);
                if (!show3DWaypointLabels)
                {
                    Remove3DTexts();
                }
                return;
            }

            slide11Root = new GameObject("Slide11_STARDioramaRoot");

            laserPillars.Clear();
            billboardLabels.Clear();

            // 1. Waypoint 1: FL100 STAR (10,000 FT)
            BuildWaypointMarker(slide11Root.transform, "STAR_FL100", posStarFl100,
                new Color(0.2f, 0.75f, 1.0f, 0.95f),
                "STAR ENTRY: FL100\n<size=22><color=#67E8F9>10,000 FT | IAS 250 KT</color></size>");

            // 2. Waypoint 2: 7,000 FT STAR
            BuildWaypointMarker(slide11Root.transform, "STAR_7000", posStar7000,
                new Color(0.68f, 0.35f, 1.0f, 0.95f),
                "STAR WAYPOINT\n<size=22><color=#C084FC>7,000 FT | MAX 220 KT</color></size>");

            // 3. Waypoint 3: 4,000 FT IAF (with Holding/Orbit Circle)
            BuildWaypointMarker(slide11Root.transform, "IAF_4000", posIaf4000,
                new Color(0.05f, 1.0f, 0.45f, 1.0f),
                "INITIAL APPROACH FIX: IAF\n<size=24><color=#4ADE80>4,000 FT | IAS 180 KT</color></size>");

            // 4. STAR Route Segment Lines (Separated for dynamic active-segment highlighting)
            lineSeg1 = CreateLine(slide11Root.transform, "Line_STAR_Seg1_FL100_7000", normalPathColor, normalLineWidth);
            lineSeg2 = CreateLine(slide11Root.transform, "Line_STAR_Seg2_7000_IAF4000", normalPathColor, normalLineWidth);
            lineSeg3 = CreateLine(slide11Root.transform, "Line_STAR_Seg3_IAF_Circle", normalPathColor, normalLineWidth);

            BuildSTARPathSpline();
            ApplySegmentHighlight(0);

            if (!show3DWaypointLabels)
            {
                Remove3DTexts();
            }
        }

        public void Remove3DTexts()
        {
            if (billboardLabels != null)
            {
                for (int i = 0; i < billboardLabels.Count; i++)
                {
                    if (billboardLabels[i] != null)
                    {
                        Destroy(billboardLabels[i].gameObject);
                    }
                }
                billboardLabels.Clear();
            }

            if (slide11Root != null)
            {
                var textMeshes = slide11Root.GetComponentsInChildren<TextMesh>(true);
                foreach (var tm in textMeshes)
                {
                    if (tm != null)
                    {
                        Destroy(tm.gameObject);
                    }
                }
            }
        }

        private void BuildWaypointMarker(Transform parent, string fixName, Vector3 fixPos, Color gateColor, string labelText)
        {
            GameObject fixGroup = new GameObject("Fix_" + fixName);
            fixGroup.transform.SetParent(parent, false);

            // A. Vertical Laser Pillar from ground (Y = 0) up to fix altitude
            GameObject pillarObj = new GameObject("LaserPillar_" + fixName);
            pillarObj.transform.SetParent(fixGroup.transform, false);
            LineRenderer pillar = pillarObj.AddComponent<LineRenderer>();
            pillar.useWorldSpace = true;
            pillar.positionCount = 2;
            pillar.startWidth = laserPillarLineWidth;
            pillar.endWidth = laserPillarLineWidth;
            pillar.material = CreateUnlitMaterial(new Color(gateColor.r, gateColor.g, gateColor.b, 0.85f));
            pillar.SetPosition(0, new Vector3(fixPos.x, 0f, fixPos.z));
            pillar.SetPosition(1, fixPos);
            laserPillars.Add(pillar);

            // B. Solid 3D Waypoint Beacon Diamond/Sphere Marker
            GameObject beaconObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beaconObj.name = "Beacon_" + fixName;
            beaconObj.transform.SetParent(fixGroup.transform, false);
            beaconObj.transform.position = fixPos;
            beaconObj.transform.localScale = new Vector3(140f, 140f, 140f);
            var col = beaconObj.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var rend = beaconObj.GetComponent<Renderer>();
            if (rend != null) rend.material = CreateUnlitMaterial(gateColor);

            // C. 3D Billboard Label directly above the waypoint beacon
            if (show3DWaypointLabels)
            {
                Vector3 labelPos = fixPos + new Vector3(0f, 180f, 0f);
                TextMesh tm = CreateTextMesh(fixGroup.transform, "Label_" + fixName, labelText, labelPos, gateColor, 32, 6.0f);
                billboardLabels.Add(tm);
            }
        }

        private void UpdateSegmentHighlighting()
        {
            int activeSeg = -1;
            if (currentDistanceAlongPath < distLorelToBexil)
            {
                activeSeg = 0; // Flying LOREL -> BEXIL
            }
            else if (currentDistanceAlongPath < distBexilToKopor)
            {
                activeSeg = 1; // Flying BEXIL -> KOPOR
            }
            else if (currentDistanceAlongPath <= totalStarPathDistance && starProgress < 0.99f)
            {
                activeSeg = 2; // Flying KOPOR -> IAF DELTA
            }
            else
            {
                activeSeg = -1; // Passed IAF DELTA - STAR Terminated
            }

            if (activeSeg != currentActiveSegment)
            {
                currentActiveSegment = activeSeg;
                ApplySegmentHighlight(activeSeg);
            }
        }

        private void ApplySegmentHighlight(int activeSeg)
        {
            SetLineVisual(lineSeg1, activeSeg == 0);
            SetLineVisual(lineSeg2, activeSeg == 1);
            SetLineVisual(lineSeg3, activeSeg == 2);
            UpdateScreenSpaceImages();
        }

        private void FindScreenSpaceImages()
        {
            if (screenSpaceImagesRoot == null)
            {
                screenSpaceImagesRoot = GameObject.Find("Slide10_images") ?? GameObject.Find("Slide10_Images");
                if (screenSpaceImagesRoot == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "Slide10_images" || go.name == "Slide10_Images"))
                        {
                            screenSpaceImagesRoot = go;
                            break;
                        }
                    }
                }
            }

            if (screenSpaceImagesRoot != null)
            {
                foreach (var t in screenSpaceImagesRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (imgStarBexil == null && t.name.StartsWith("STAR BEXIL")) imgStarBexil = t.gameObject;
                    else if (imgStarKopor == null && t.name.StartsWith("STAR KOPOR")) imgStarKopor = t.gameObject;
                    else if (imgIafDelta == null && t.name.StartsWith("IAF DELTA")) imgIafDelta = t.gameObject;
                }
            }
        }

        public void UpdateScreenSpaceImages()
        {
            FindScreenSpaceImages();
            if (screenSpaceImagesRoot == null) return;

            screenSpaceImagesRoot.SetActive(isSlide11Active);
            if (!isSlide11Active) return;

            int seg = currentActiveSegment;
            bool showBexil = (seg == 0);
            bool showKopor = (seg == 1);
            bool showIaf = (seg == 2 || seg == -1);

            if (imgStarBexil != null) imgStarBexil.SetActive(showBexil);
            if (imgStarKopor != null) imgStarKopor.SetActive(showKopor);
            if (imgIafDelta != null) imgIafDelta.SetActive(showIaf);
        }

        private void SetLineVisual(LineRenderer lr, bool isHighlighted)
        {
            if (lr == null) return;
            if (isHighlighted)
            {
                lr.startWidth = highlightLineWidth;
                lr.endWidth = highlightLineWidth;
                if (lr.material != null) lr.material.color = activeSegmentColor;
            }
            else
            {
                lr.startWidth = normalLineWidth;
                lr.endWidth = normalLineWidth;
                if (lr.material != null) lr.material.color = normalPathColor;
            }
        }

        #endregion

        #region Aircraft Pose & Telemetry Updating

        private void UpdateAircraftPoseAndTelemetry()
        {
            if (aircraftSlide11 == null || starSamples == null || starSamples.Count < 2) return;

            InterpolateSTARPath(currentDistanceAlongPath, out Vector3 pos, out Vector3 forward, out float roll);

            aircraftSlide11.transform.position = pos;

            float horizSpeed = Mathf.Sqrt(forward.x * forward.x + forward.z * forward.z);
            float pitch = -Mathf.Atan2(forward.y, Mathf.Max(0.001f, horizSpeed)) * Mathf.Rad2Deg;
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

            // Only apply gentle coordinated bank along the curved Segment 2 (keep wings level on straight legs & at end)
            float desiredRoll = 0f;
            if (currentDistanceAlongPath > distLorelToBexil && currentDistanceAlongPath < totalStarPathDistance * 0.96f)
            {
                desiredRoll = Mathf.Clamp(roll * 0.75f, -18f, 18f);
            }
            Quaternion targetRot = Quaternion.Euler(pitch, yaw, desiredRoll);
            if (Application.isPlaying && currentDistanceAlongPath > 1f && currentFlightRot != Quaternion.identity)
            {
                currentFlightRot = Quaternion.Slerp(currentFlightRot, targetRot, Time.deltaTime * 4.5f);
            }
            else
            {
                currentFlightRot = targetRot;
            }
            Quaternion baseMeshFix = Quaternion.Euler(aircraftEulerOffset);
            aircraftSlide11.transform.rotation = currentFlightRot * baseMeshFix;

            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z);
            if (flatFwd.sqrMagnitude > 0.001f)
            {
                flatFwd.Normalize();
                smoothedSideFollowForward = Vector3.Slerp(smoothedSideFollowForward, flatFwd, Time.deltaTime * Mathf.Max(0.5f, sideFollowSmoothSpeed));
                if (smoothedSideFollowForward.sqrMagnitude > 0.001f) smoothedSideFollowForward.Normalize();
            }
        }

        private void InterpolateSTARPath(float dist, out Vector3 pos, out Vector3 forward, out float roll)
        {
            int low = 0;
            int high = starSamples.Count - 1;

            while (low <= high)
            {
                int mid = (low + high) / 2;
                if (starSamples[mid].cumulativeDistance < dist)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }

            int idx1 = Mathf.Clamp(low, 0, starSamples.Count - 1);
            int idx0 = Mathf.Clamp(idx1 - 1, 0, starSamples.Count - 1);

            if (idx0 == idx1)
            {
                pos = starSamples[idx0].position;
                forward = starSamples[idx0].forward;
                roll = Mathf.Clamp(-starSamples[idx0].turnRate * 10.0f, -28f, 28f);
                return;
            }

            float d0 = starSamples[idx0].cumulativeDistance;
            float d1 = starSamples[idx1].cumulativeDistance;
            float segmentLength = Mathf.Max(0.001f, d1 - d0);
            float u = Mathf.Clamp01((dist - d0) / segmentLength);

            pos = Vector3.Lerp(starSamples[idx0].position, starSamples[idx1].position, u);
            forward = Vector3.Slerp(starSamples[idx0].forward, starSamples[idx1].forward, u).normalized;

            float rate = Mathf.Lerp(starSamples[idx0].turnRate, starSamples[idx1].turnRate, u);
            roll = Mathf.Clamp(-rate * 10.0f, -28f, 28f);
        }

        public void GetActiveTelemetry(out string legName, out float altFt, out float spdKt, out float distToIAFNM, out bool isTerminated)
        {
            if (starSamples == null || starSamples.Count < 2)
            {
                legName = "LOREL -> BEXIL (10,000 FT -> 6,000 FT)";
                altFt = 10000f;
                spdKt = 250f;
                distToIAFNM = 12f;
                isTerminated = false;
                return;
            }

            float remainingDist = Mathf.Max(0f, totalStarPathDistance - currentDistanceAlongPath);
            distToIAFNM = remainingDist / 1200f; // Scaled to terminal airspace distance in NM

            int idx = Mathf.Clamp(Mathf.FloorToInt(starProgress * (starSamples.Count - 1)), 0, starSamples.Count - 1);
            var sample = starSamples[idx];

            legName = sample.legName;
            altFt = sample.currentAltitudeFt;
            spdKt = sample.currentSpeedKt;
            isTerminated = starProgress >= 0.98f;
        }

        #endregion

        #region Camera View Helper Methods (For ATPL_CameraController)

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide11 != null)
            {
                Vector3 trueForward = currentFlightRot * Vector3.forward;
                Vector3 trueUp = currentFlightRot * Vector3.up;
                return aircraftSlide11.transform.position + (trueUp * cockpitHeightOffset) + (trueForward * cockpitForwardOffset);
            }
            return new Vector3(-842f, 2000f, 8500f);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            Vector3 trueForward = currentFlightRot * Vector3.forward;
            Vector3 trueUp = currentFlightRot * Vector3.up;
            if (trueForward.sqrMagnitude > 0.001f)
            {
                Quaternion rawRot = Quaternion.LookRotation(trueForward, trueUp);
                return (rawRot * Quaternion.Euler(cockpitPitchOffset, 0f, 0f)).eulerAngles;
            }
            return Vector3.zero;
        }

        private void GetInterpolatedSideCam(out Vector3 pos, out Vector3 euler)
        {
            if (sideCamOverrideIndex == 0) { pos = sideCam1Position; euler = sideCam1Euler; return; }
            if (sideCamOverrideIndex == 1) { pos = sideCam2Position; euler = sideCam2Euler; return; }
            if (sideCamOverrideIndex == 2) { pos = sideCam3Position; euler = sideCam3Euler; return; }

            if (distEntryToFl100 > 1f && currentDistanceAlongPath <= distEntryToFl100)
            {
                // Smoothly move from Entry Cam to SideCam1 as the aircraft flies from posStartEntry to Point 1
                float tEntry = Mathf.Clamp01(currentDistanceAlongPath / distEntryToFl100);
                pos = Vector3.Lerp(sideCamEntryPosition, sideCam1Position, tEntry);
                euler = Quaternion.Slerp(Quaternion.Euler(sideCamEntryEuler), Quaternion.Euler(sideCam1Euler), tEntry).eulerAngles;
                return;
            }

            if (distLorelToBexil <= 1f || currentDistanceAlongPath <= distEntryToFl100)
            {
                pos = sideCam1Position;
                euler = sideCam1Euler;
                return;
            }

            if (currentDistanceAlongPath <= distLorelToBexil)
            {
                // Smoothly move from SideCam1 to SideCam2 only after plane reaches Point 1 (posStarFl100)
                float leg1Len = Mathf.Max(1f, distLorelToBexil - distEntryToFl100);
                float t = Mathf.Clamp01((currentDistanceAlongPath - distEntryToFl100) / leg1Len);
                pos = Vector3.Lerp(sideCam1Position, sideCam2Position, t);
                euler = Quaternion.Slerp(Quaternion.Euler(sideCam1Euler), Quaternion.Euler(sideCam2Euler), t).eulerAngles;
                return;
            }

            float seg2Len = Mathf.Max(1f, totalStarPathDistance - distLorelToBexil);
            float t2 = Mathf.Clamp01((currentDistanceAlongPath - distLorelToBexil) / seg2Len);
            if (aircraftSlide11 != null)
            {
                Vector3 offsetAtP2 = sideCam2Position - posStar7000;
                Vector3 offsetAtP3 = sideCam3Position - posIaf4000;
                pos = aircraftSlide11.transform.position + Vector3.Lerp(offsetAtP2, offsetAtP3, t2);
            }
            else
            {
                pos = Vector3.Lerp(sideCam2Position, sideCam3Position, t2);
            }
            euler = Quaternion.Slerp(Quaternion.Euler(sideCam2Euler), Quaternion.Euler(sideCam3Euler), t2).eulerAngles;
        }

        public Vector3 GetActiveSideViewPosition()
        {
            if (!useThreePointSideCam && followAircraftInSideView && aircraftSlide11 != null)
            {
                Vector3 flatFwd = new Vector3(smoothedSideFollowForward.x, 0f, smoothedSideFollowForward.z);
                if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.back;
                flatFwd.Normalize();
                Vector3 sideNormal = Vector3.Cross(Vector3.up, flatFwd).normalized;
                return aircraftSlide11.transform.position
                    + sideNormal * sideFollowDistance
                    + Vector3.up * sideFollowHeight
                    - flatFwd * sideFollowTrailOffset;
            }

            GetInterpolatedSideCam(out Vector3 pos, out _);
            return pos;
        }

        public Vector3 GetActiveSideViewEuler()
        {
            if (!useThreePointSideCam && followAircraftInSideView && aircraftSlide11 != null)
            {
                Vector3 camPos = GetActiveSideViewPosition();
                Vector3 lookTarget = aircraftSlide11.transform.position + Vector3.up * sideFollowLookHeight;
                Vector3 dir = lookTarget - camPos;
                if (dir.sqrMagnitude > 0.001f)
                {
                    return Quaternion.LookRotation(dir.normalized, Vector3.up).eulerAngles;
                }
            }

            GetInterpolatedSideCam(out _, out Vector3 euler);
            return euler;
        }

        public Vector3 GetActiveTopViewPosition()
        {
            return topViewPosition;
        }

        public Vector3 GetActiveTopViewEuler()
        {
            return topViewEuler;
        }

        #endregion

        #region Procedural Helpers

        private LineRenderer CreateLine(Transform parent, string name, Color color, float width)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            LineRenderer lr = obj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.material = CreateUnlitMaterial(color);
            return lr;
        }

        private TextMesh CreateTextMesh(Transform parent, string name, string text, Vector3 worldPos, Color color, int fontSize, float charSize)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = worldPos;

            TextMesh tm = obj.AddComponent<TextMesh>();
            tm.text = text;
            tm.color = color;
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            return tm;
        }

        private Material CreateUnlitMaterial(Color color)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s == null) s = Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply");
            if (s == null) s = Shader.Find("Unlit/Color");

            Material m = new Material(s);
            m.color = color;
            return m;
        }

        #endregion
    }
}
