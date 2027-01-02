using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    /// <summary>
    /// Slide 12: The 5 Segments of an Instrument Approach (ICAO Doc 8168 / Oxford ATPL Chapter 8).
    /// Anchored to Runway 09 (Initial Runway, Centerline X ≈ -815f):
    /// 1. Initial Approach Segment: IAF to IF (speed reduction, procedure turn/base curve, 300 m / 984 ft MOC).
    /// 2. Intermediate Approach Segment: IF to FAF (aircraft configuration, flaps/gear, speed stabilized, 150 m / 492 ft MOC).
    /// 3. Final Approach Segment: FAF to Final_Approach_End_point_Slide12 (precision 3.0° CDFA descent down to MAPt/DA).
    /// 4. Missed Approach Segment: Final_Approach_End_point_Slide12 overflying Runway 09, climbing turn into holding fix.
    /// 
    /// Key Architectures:
    /// - Takes reference from "MainScene_Slide02_points" and "FlightPathRenderer" (exact relative deltas, C1 tangents, bend amounts).
    /// - Dynamically anchored to "Final_Approach_End_point_Slide12" transform in scene.
    /// - Scale 2000 aircraft flight follower with smooth arc-length evaluation, lookahead aerodynamic banking, and zero jitter.
    /// - Overhauled, rock-solid Cockpit POV matching Slide 11 pilot-approved standards.
    /// - 4 Unlocked interactive segment buttons with dynamic Radiant Electric Gold (#FFE500) line highlighting.
    /// - 4 Dedicated segment side profile camera views and an overhead Top Radar view.
    /// </summary>
    public class Slide12_FiveApproachSegmentsController : MonoBehaviour
    {
        [Header("Slide 12 Activation State")]
        [SerializeField] private bool isSlide12Active = false;
        public bool IsSlide12Active => isSlide12Active;

        [Header("Scene Transform Anchors")]
        [Tooltip("Dynamic transform placed in scene for the end of final approach / MAPt")]
        [SerializeField] private Transform finalApproachEndPointTransform;

        [Tooltip("Optional reference to MainScene_Slide02_points in scene or prefab")]
        [SerializeField] private GameObject referencePointsPrefabOrRoot;

        [Header("Reference Image Waypoints (Offsets from MAPt - Inspector Tweakable)")]
        [Tooltip("Use the straight-leg + real-life fly-by turn waypoints matching the reference diagram")]
        [SerializeField] private bool useDiagramStraightWaypoints = true;
        [Tooltip("IAF offset from MAPt (out over beach/water to the left)")]
        [SerializeField] private Vector3 iafOffsetFromMapt = new Vector3(-3800f, 1400f, 5200f);
        [Tooltip("IF offset from MAPt (on extended runway centerline, 1st tick mark)")]
        [SerializeField] private Vector3 ifOffsetFromMapt = new Vector3(0f, 800f, 4200f);
        [Tooltip("FAF offset from MAPt (at green airfield edge, 2nd tick mark)")]
        [SerializeField] private Vector3 fafOffsetFromMapt = new Vector3(0f, 450f, 2200f);
        [Tooltip("Missed approach climb-out offset from MAPt")]
        [SerializeField] private Vector3 missedEndOffsetFromMapt = new Vector3(0f, 1100f, -4500f);
        [Tooltip("Horizontal distance multiplier for the missed approach path")]
        [SerializeField] private float missedDistanceScale = 1.65f;
        [Tooltip("Vertical height multiplier for the missed approach path")]
        [SerializeField] private float missedHeightScale = 1.25f;
        [Tooltip("Fraction of the missed approach used for the smooth pull-up curve")]
        [Range(0.25f, 0.90f)]
        [SerializeField] private float missedCurvePullUpFraction = 0.65f;
        [Tooltip("Real-life fly-by turn radius/lead distance when intercepting the runway centerline at IF")]
        [SerializeField] private float ifFlyByLeadDistance = 950f;

        [Header("Path Scaling (Diorama Fit)")]
        [Tooltip("Horizontal scale multiplier applied to MainScene relative points (default 2.2 for large assets)")]
        [SerializeField] private float pathScale = 2.2f;

        [Tooltip("Vertical height scale multiplier applied to MainScene relative points (default 2.0)")]
        [SerializeField] private float heightScale = 2.0f;

        [Header("Aircraft Configuration")]
        [SerializeField] private float aircraftScaleMultiplier = 2000f;
        [SerializeField] private Vector3 aircraftScale = new Vector3(2000f, 2000f, 2000f);
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);
        [SerializeField] private GameObject aircraftSlide12;
        [SerializeField] private GameObject slide01And02Aircraft;

        [Header("Flight Speeds & Banking")]
        [Tooltip("Fly duration in seconds for each segment")]
        [SerializeField] private float[] segmentFlyDurations = new float[] { 8.0f, 6.5f, 7.5f, 9.0f };
        [SerializeField] private float bankStrength = 0.6f;
        [SerializeField] private float maxBankAngle = 25f;
        [SerializeField] private float rotationSmoothSpeed = 12f;

        [Header("Visual Colors & Line Widths")]
        [SerializeField] private float normalLineWidth = 35f;
        [SerializeField] private float highlightLineWidth = 55f;
        [SerializeField] private Color colInitialNormal = new Color(0.0f, 0.92f, 1.0f, 1.0f);     // Cyan
        [SerializeField] private Color colIntermediateNormal = new Color(0.65f, 0.25f, 1.0f, 1.0f); // Purple
        [SerializeField] private Color colFinalNormal = new Color(0.0f, 0.887f, 0.016f, 1.0f);     // Green
        [SerializeField] private Color colMissedNormal = new Color(0.95f, 0.50f, 0.05f, 1.0f);    // Orange
        [SerializeField] private Color colActiveHighlight = new Color(1.0f, 0.92f, 0.0f, 1.0f);    // Radiant Electric Gold (#FFE500)

        [Header("Cockpit POV Tuning (Scale 2000 Plane - Pilot Approved)")]
        [SerializeField] private float cockpitForwardOffset = 440f;
        [SerializeField] private float cockpitHeightOffset = 80f;
        [SerializeField] private float cockpitPitchOffset = 2.0f;

        [Header("Camera Views (Runway 09 Aligned)")]
        [SerializeField] private bool followAircraftInSideView = true;
        [SerializeField] private float sideFollowDistance = 3200f;
        [SerializeField] private float sideFollowHeight = 550f;
        [SerializeField] private float sideFollowTrailOffset = 500f;
        [SerializeField] private float sideFollowLookHeight = 40f;
        [SerializeField] private float sideFollowSmoothSpeed = 4.0f;
        [SerializeField] private Vector3 topViewPosition = new Vector3(-500f, 22000f, 2500f);
        [SerializeField] private Vector3 topViewEuler = new Vector3(90f, 180f, 0f);
        public bool FollowAircraftInSideView => followAircraftInSideView && aircraftSlide12 != null;
        private Vector3 smoothedSideFollowForward = Vector3.back;

        // Per-segment side view camera targets
        [SerializeField] private Vector3[] segmentSidePositions = new Vector3[]
        {
            new Vector3(3500f, 3200f, 5500f),   // Initial Approach Side Framing
            new Vector3(4000f, 2200f, 6500f),   // Intermediate Approach Side Framing
            new Vector3(4500f, 1600f, 3700f),   // Final Approach 3.0° Profile into Runway 09
            new Vector3(5500f, 2500f, -1500f)   // Missed Approach Overflight & Turn Overview
        };

        [SerializeField] private Vector3[] segmentSideEulers = new Vector3[]
        {
            new Vector3(12.0f, -90.0f, 0f),
            new Vector3(10.0f, -90.0f, 0f),
            new Vector3(8.0f, -90.0f, 0f),
            new Vector3(12.0f, -85.0f, 0f)
        };

        // Runtime state
        private GameObject slide12Root;
        private LineRenderer[] segmentLineRenderers = new LineRenderer[4];
        private List<Vector3>[] segmentSplinePoints = new List<Vector3>[4];
        private float[] segmentDistances = new float[4];

        private int activeSegmentIndex = 0;
        public int ActiveSegmentIndex => activeSegmentIndex;

        private float segmentProgress = 0f;
        public float SegmentProgress => segmentProgress;

        private bool isAutoCycling = true;
        public bool IsAutoCycling
        {
            get => isAutoCycling;
            set => isAutoCycling = value;
        }

        private bool isPaused = false;
        public bool IsPaused => isPaused;

        private Coroutine flightRoutine;
        private Coroutine activeSegmentRoutine;
        private Quaternion currentFlightRot = Quaternion.identity;

        [Header("Screen Space Images (Slide11_images)")]
        [SerializeField] private GameObject screenSpaceImagesRoot;
        [SerializeField] private GameObject imgInitial;
        [SerializeField] private GameObject imgIntermediate;
        [SerializeField] private GameObject imgFinal;
        [SerializeField] private GameObject imgMissed;
        private float currentBankAngle = 0f;
        private readonly List<TextMesh> waypointLabels = new List<TextMesh>();

        [Header("3D Waypoint Labels Settings")]
        [Tooltip("If true, 3D waypoint TextMesh labels are spawned in the diorama. Default false to remove 3D text in Slide 11.")]
        [SerializeField] private bool show3DWaypointLabels = false;
        public bool Show3DWaypointLabels { get => show3DWaypointLabels; set => show3DWaypointLabels = value; }

        private Material lineMatAdditive;

        private void Awake()
        {
            if (aircraftScaleMultiplier > 0f)
            {
                aircraftScale = new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier);
            }
            FindSceneAnchors();
        }

        private void OnValidate()
        {
            if (aircraftScaleMultiplier > 0f)
            {
                aircraftScale = new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier);
            }

            if (Application.isPlaying && isSlide12Active)
            {
                EnsureSlide12Root();
                BuildApproachPaths();
                UpdateSegmentHighlighting(activeSegmentIndex);
            }
        }

        private void Update()
        {
            if (!isSlide12Active) return;
            if (!show3DWaypointLabels || waypointLabels == null || waypointLabels.Count == 0) return;

            // Billboard 3D labels to face active camera
            Camera cam = Camera.main;
            if (cam != null)
            {
                for (int i = 0; i < waypointLabels.Count; i++)
                {
                    if (waypointLabels[i] != null)
                    {
                        waypointLabels[i].transform.rotation = Quaternion.LookRotation(
                            waypointLabels[i].transform.position - cam.transform.position
                        );
                    }
                }
            }
        }

        private void FindSceneAnchors()
        {
            if (finalApproachEndPointTransform == null)
            {
                var go = GameObject.Find("Final_Approach_End_point_Slide12");
                if (go != null)
                {
                    finalApproachEndPointTransform = go.transform;
                }
            }

            if (referencePointsPrefabOrRoot == null)
            {
                var refGo = GameObject.Find("MainScene_Slide02_points");
                if (refGo != null)
                {
                    referencePointsPrefabOrRoot = refGo;
                }
            }
        }

        public void ActivateSlide12()
        {
            isSlide12Active = true;
            isPaused = false;
            activeSegmentIndex = 0;
            segmentProgress = 0f;
            currentBankAngle = 0f;

            FindSceneAnchors();

            // Disable slide 01/02 base aircraft to prevent duplicate visuals
            if (slide01And02Aircraft == null)
            {
                slide01And02Aircraft = GameObject.Find("Low Poly Filler Flight");
            }
            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(false);
            }

            EnsureSlide12Root();
            BuildApproachPaths();
            if (!show3DWaypointLabels)
            {
                Remove3DTexts();
            }
            EnsureDedicatedAircraft();

            // Immediately snap aircraft and camera to Segment 0 start
            SnapToSegmentStart(0);
            UpdateScreenSpaceImages();

            StopAllFlightCoroutines();
            flightRoutine = StartCoroutine(ApproachFlightRoutine());
        }

        public void DeactivateSlide12()
        {
            isSlide12Active = false;
            StopAllFlightCoroutines();

            if (aircraftSlide12 != null)
            {
                aircraftSlide12.SetActive(false);
            }

            if (slide12Root != null)
            {
                slide12Root.SetActive(false);
            }

            if (screenSpaceImagesRoot != null)
            {
                screenSpaceImagesRoot.SetActive(false);
            }

            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(true);
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        public void SelectSegment(int segmentIndex)
        {
            if (segmentIndex < 0 || segmentIndex >= 4) return;

            activeSegmentIndex = segmentIndex;
            segmentProgress = 0f;
            currentBankAngle = 0f;
            isPaused = false;

            EnsureDedicatedAircraft();

            if (segmentSplinePoints[segmentIndex] == null || segmentSplinePoints[segmentIndex].Count < 2)
            {
                BuildApproachPaths();
            }

            SnapToSegmentStart(segmentIndex);
            UpdateScreenSpaceImages();

            StopAllFlightCoroutines();
            flightRoutine = StartCoroutine(FlySegmentRoutine(activeSegmentIndex, continueAutoCycle: true));
        }

        private void StopAllFlightCoroutines()
        {
            if (flightRoutine != null)
            {
                StopCoroutine(flightRoutine);
                flightRoutine = null;
            }
            if (activeSegmentRoutine != null)
            {
                StopCoroutine(activeSegmentRoutine);
                activeSegmentRoutine = null;
            }
        }

        private void EnsureSlide12Root()
        {
            if (slide12Root != null)
            {
                slide12Root.SetActive(true);
                return;
            }

            var existing = GameObject.Find("Slide12_ApproachSegments_Root");
            if (existing != null)
            {
                slide12Root = existing;
                slide12Root.SetActive(true);
                return;
            }

            slide12Root = new GameObject("Slide12_ApproachSegments_Root");
        }

        /// <summary>
        /// Reads reference points from MainScene_Slide02_points (or uses baked prefab offsets),
        /// scales them by (pathScale, heightScale), and anchors them to Final_Approach_End_point_Slide12.
        /// </summary>
        private void BuildApproachPaths()
        {
            FindSceneAnchors();

            Shader lineShader = Shader.Find("Sprites/Default");
            if (lineShader == null) lineShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply");
            if (lineShader == null) lineShader = Shader.Find("Standard");

            if (lineMatAdditive == null)
            {
                lineMatAdditive = new Material(lineShader);
            }

            // Runway 09 Centerline MAPt Anchor
            Vector3 maptPos = finalApproachEndPointTransform != null
                ? finalApproachEndPointTransform.position
                : new Vector3(-815f, 350f, 1999f);

            if (useDiagramStraightWaypoints)
            {
                Vector3 dIafPos = maptPos + iafOffsetFromMapt;
                Vector3 dIfPos = maptPos + ifOffsetFromMapt;
                Vector3 dFafPos = maptPos + fafOffsetFromMapt;
                Vector3 scaledMissedOffset = new Vector3(
                    missedEndOffsetFromMapt.x * missedDistanceScale,
                    missedEndOffsetFromMapt.y * missedHeightScale,
                    missedEndOffsetFromMapt.z * missedDistanceScale
                );
                Vector3 dMissedEndPos = maptPos + scaledMissedOffset;

                Vector3 outDir = (dFafPos - dIfPos).sqrMagnitude > 0.001f ? (dFafPos - dIfPos).normalized : Vector3.back;
                float safeLead = Mathf.Clamp(ifFlyByLeadDistance, 100f, Vector3.Distance(dIafPos, dIfPos) * 0.45f);
                Vector3 turnEndPos = dIfPos + outDir * safeLead;

                segmentSplinePoints[0] = BuildInitialWithFlyByTurn(dIafPos, dIfPos, dFafPos, safeLead);
                segmentSplinePoints[1] = BuildStraightLine(turnEndPos, dFafPos, 40);
                segmentSplinePoints[2] = BuildStraightLine(dFafPos, maptPos, 40);
                segmentSplinePoints[3] = BuildMissedPullUpTransition(dFafPos, maptPos, dMissedEndPos);

                for (int s = 0; s < 4; s++)
                {
                    segmentDistances[s] = ComputeTotalDistance(segmentSplinePoints[s]);
                }

                segmentLineRenderers[0] = CreateSegmentLine("LineSeg0_InitialApproach", colInitialNormal);
                segmentLineRenderers[1] = CreateSegmentLine("LineSeg1_IntermediateApproach", colIntermediateNormal);
                segmentLineRenderers[2] = CreateSegmentLine("LineSeg2_FinalApproach", colFinalNormal);
                segmentLineRenderers[3] = CreateSegmentLine("LineSeg3_MissedApproach", colMissedNormal);

                for (int i = 0; i < 4; i++)
                {
                    if (segmentLineRenderers[i] != null && segmentSplinePoints[i] != null)
                    {
                        segmentLineRenderers[i].positionCount = segmentSplinePoints[i].Count;
                        segmentLineRenderers[i].SetPositions(segmentSplinePoints[i].ToArray());
                    }
                }

                CreateWaypointLabels(dIafPos, dIfPos, dFafPos, maptPos, dMissedEndPos);
                UpdateSegmentHighlighting(0);
                return;
            }

            // Extract control points for the 4 sets
            List<Vector3>[] rawSets = ExtractReferenceControlPoints(maptPos);

            // Generate Spline Points using Centripetal Catmull-Rom with inter-segment tangent continuity
            // Matching FlightPathRenderer: Set 1 bend 2.0, Set 2 bend 1.0, Set 3 bend 0.0 (straight), Set 4 bend 1.0
            float[] bendAmounts = new float[] { 2.0f, 1.0f, 0.0f, 1.0f };
            int resolution = 80;

            for (int s = 0; s < 4; s++)
            {
                segmentSplinePoints[s] = GenerateSegmentSpline(s, rawSets, bendAmounts[s], resolution);
                segmentDistances[s] = ComputeTotalDistance(segmentSplinePoints[s]);
            }

            // Create discrete LineRenderers
            segmentLineRenderers[0] = CreateSegmentLine("LineSeg0_InitialApproach", colInitialNormal);
            segmentLineRenderers[1] = CreateSegmentLine("LineSeg1_IntermediateApproach", colIntermediateNormal);
            segmentLineRenderers[2] = CreateSegmentLine("LineSeg2_FinalApproach", colFinalNormal);
            segmentLineRenderers[3] = CreateSegmentLine("LineSeg3_MissedApproach", colMissedNormal);

            for (int i = 0; i < 4; i++)
            {
                if (segmentLineRenderers[i] != null && segmentSplinePoints[i] != null)
                {
                    segmentLineRenderers[i].positionCount = segmentSplinePoints[i].Count;
                    segmentLineRenderers[i].SetPositions(segmentSplinePoints[i].ToArray());
                }
            }

            Vector3 iafPos = rawSets[0][0];
            Vector3 ifPos = rawSets[1][0];
            Vector3 fafPos = rawSets[2][0];
            Vector3 missedHoldingFix = rawSets[3][rawSets[3].Count - 1];

            CreateWaypointLabels(iafPos, ifPos, fafPos, maptPos, missedHoldingFix);
            UpdateSegmentHighlighting(0);
        }

        /// <summary>
        /// Smooth C1-continuous missed approach pull-up & turn transition from Final Approach descent
        /// into the Missed Approach climb vector (prevents abrupt pitch/yaw snap at MAPt).
        /// </summary>
        private List<Vector3> BuildMissedPullUpTransition(Vector3 fafPt, Vector3 maptPt, Vector3 missedEndPt)
        {
            List<Vector3> pts = new List<Vector3>();
            Vector3 finalDir = (maptPt - fafPt).sqrMagnitude > 0.001f ? (maptPt - fafPt).normalized : Vector3.back;
            Vector3 missedVec = missedEndPt - maptPt;
            float missedLen = missedVec.magnitude;
            Vector3 missedDir = missedLen > 0.001f ? missedVec / missedLen : new Vector3(0f, 0.2f, -0.98f).normalized;

            Vector3 pullUpEnd = Vector3.Lerp(maptPt, missedEndPt, Mathf.Clamp(missedCurvePullUpFraction, 0.25f, 0.95f));
            float transitionLen = Vector3.Distance(maptPt, pullUpEnd);
            float lead = transitionLen * 0.42f;

            Vector3 c0 = maptPt;
            Vector3 c1 = maptPt + finalDir * lead;
            Vector3 c2 = pullUpEnd - missedDir * lead;
            Vector3 c3 = pullUpEnd;

            int curveSteps = 30;
            for (int i = 0; i < curveSteps; i++)
            {
                float t = i / (float)curveSteps;
                float omt = 1f - t;
                Vector3 p = (omt * omt * omt) * c0
                          + (3f * omt * omt * t) * c1
                          + (3f * omt * t * t) * c2
                          + (t * t * t) * c3;
                pts.Add(p);
            }

            int straightSteps = 30;
            for (int i = 0; i <= straightSteps; i++)
            {
                pts.Add(Vector3.Lerp(pullUpEnd, missedEndPt, i / (float)straightSteps));
            }
            return pts;
        }

        private List<Vector3> BuildStraightLine(Vector3 a, Vector3 b, int steps)
        {
            List<Vector3> pts = new List<Vector3>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                pts.Add(Vector3.Lerp(a, b, i / (float)steps));
            }
            return pts;
        }

        /// <summary>
        /// Real-life aviation fly-by turn: flies straight from IAF toward the intercept,
        /// then executes a tangent-continuous constant-curvature turn onto the extended centerline at IF.
        /// </summary>
        private List<Vector3> BuildInitialWithFlyByTurn(Vector3 iaf, Vector3 ifPt, Vector3 fafPt, float leadDist)
        {
            List<Vector3> pts = new List<Vector3>();
            Vector3 inVec = ifPt - iaf;
            float inLen = inVec.magnitude;
            Vector3 inDir = inLen > 0.001f ? inVec / inLen : Vector3.back;
            Vector3 outDir = (fafPt - ifPt).sqrMagnitude > 0.001f ? (fafPt - ifPt).normalized : Vector3.back;

            float safeLead = Mathf.Clamp(leadDist, 100f, inLen * 0.45f);
            Vector3 turnStart = ifPt - inDir * safeLead;
            Vector3 cornerApex = ifPt;
            Vector3 turnEnd = ifPt + outDir * safeLead;

            // Straight inbound leg
            int straightSteps = 40;
            for (int i = 0; i < straightSteps; i++)
            {
                pts.Add(Vector3.Lerp(iaf, turnStart, i / (float)straightSteps));
            }

            // Smooth tangent-continuous quadratic Bezier fly-by turn onto centerline
            int turnSteps = 32;
            for (int i = 0; i <= turnSteps; i++)
            {
                float t = i / (float)turnSteps;
                float omt = 1f - t;
                Vector3 p = (omt * omt) * turnStart + (2f * omt * t) * cornerApex + (t * t) * turnEnd;
                pts.Add(p);
            }
            return pts;
        }

        /// <summary>
        /// Reads points from MainScene_Slide02_points if present, or computes from exact prefab deltas.
        /// Deliberately scaled to Runway 09 and anchored to finalApproachEndPoint.
        /// </summary>
        private List<Vector3>[] ExtractReferenceControlPoints(Vector3 anchorMapt)
        {
            List<Vector3>[] sets = new List<Vector3>[4];
            for (int i = 0; i < 4; i++) sets[i] = new List<Vector3>();

            // Check if live MainScene_Slide02_points GameObject exists in hierarchy
            bool extractedLive = false;
            if (referencePointsPrefabOrRoot != null)
            {
                extractedLive = TryExtractLiveTransforms(referencePointsPrefabOrRoot, anchorMapt, sets);
            }

            if (!extractedLive)
            {
                // Exact relative offsets extracted directly from Assets/Prefabs/MainScene_Slide02_points.prefab
                // (relative to point 2_1 which had local pos: (63, -109, 1164))
                Vector3 d_iaf       = new Vector3(-2329f, 587f, 670f);
                Vector3 d_set1_mid1 = new Vector3(-1899f, 340f, 2062f);
                Vector3 d_set1_mid2 = new Vector3(-1219f, 225f, 2535f);
                Vector3 d_if        = new Vector3(-631f, 194.5f, 2570f);

                Vector3 d_set2_mid1 = new Vector3(-249f, 194.5f, 2330f);
                Vector3 d_faf       = new Vector3(0f, 194.5f, 1573f);

                Vector3 d_mapt      = Vector3.zero;

                // Missed Approach: flies away completely straight along extended runway centerline (X = 0)
                Vector3 d_set4_mid1 = new Vector3(0f, 160f, -1800f);
                Vector3 d_holding   = new Vector3(0f, 350f, -3600f);

                // Set 1 (Initial Approach): IAF -> IF
                sets[0].Add(ApplyOffset(anchorMapt, d_iaf));
                sets[0].Add(ApplyOffset(anchorMapt, d_set1_mid1));
                sets[0].Add(ApplyOffset(anchorMapt, d_set1_mid2));
                sets[0].Add(ApplyOffset(anchorMapt, d_if));

                // Set 2 (Intermediate Approach): IF -> FAF
                sets[1].Add(ApplyOffset(anchorMapt, d_if));
                sets[1].Add(ApplyOffset(anchorMapt, d_set2_mid1));
                sets[1].Add(ApplyOffset(anchorMapt, d_faf));

                // Set 3 (Final Approach): FAF -> MAPt
                sets[2].Add(ApplyOffset(anchorMapt, d_faf));
                sets[2].Add(anchorMapt);

                // Set 4 (Missed Approach): MAPt -> Straight Climb-Out
                sets[3].Add(anchorMapt);
                sets[3].Add(ApplyOffset(anchorMapt, d_set4_mid1));
                sets[3].Add(ApplyOffset(anchorMapt, d_holding));
            }

            return sets;
        }

        private bool TryExtractLiveTransforms(GameObject root, Vector3 anchorMapt, List<Vector3>[] targetSets)
        {
            try
            {
                Transform s1 = root.transform.Find("Set 1 (1)") ?? root.transform.Find("Set 1");
                Transform s2 = root.transform.Find("Set 2");
                Transform s3 = root.transform.Find("Set 3");
                Transform s4 = root.transform.Find("Set 4");

                if (s1 == null || s2 == null || s3 == null || s4 == null) return false;

                Transform pt2_1 = s3.Find("point 2_1");
                if (pt2_1 == null) return false;

                Vector3 refPos = pt2_1.position;

                Vector3 MapLive(Transform t)
                {
                    Vector3 d = t.position - refPos;
                    return ApplyOffset(anchorMapt, d);
                }

                // Set 1
                Transform s1_p1 = s1.Find("point 1");
                Transform s1_m1 = s1.Find("point 1 (2)");
                Transform s1_m2 = s1.Find("point 1 (3)");
                Transform s1_end = s1.Find("point 1 (1)");

                if (s1_p1 != null && s1_m1 != null && s1_m2 != null && s1_end != null)
                {
                    targetSets[0].Add(MapLive(s1_p1));
                    targetSets[0].Add(MapLive(s1_m1));
                    targetSets[0].Add(MapLive(s1_m2));
                    targetSets[0].Add(MapLive(s1_end));
                }
                else return false;

                // Set 2
                Transform s2_p1 = s2.Find("point 1");
                Transform s2_m1 = s2.Find("point 2 (1)");
                Transform s2_p2 = s2.Find("point 2");

                if (s2_p1 != null && s2_m1 != null && s2_p2 != null)
                {
                    targetSets[1].Add(MapLive(s2_p1));
                    targetSets[1].Add(MapLive(s2_m1));
                    targetSets[1].Add(MapLive(s2_p2));
                }
                else return false;

                // Set 3
                Transform s3_p1 = s3.Find("point 1");
                if (s3_p1 != null)
                {
                    targetSets[2].Add(MapLive(s3_p1));
                    targetSets[2].Add(anchorMapt);
                }
                else return false;

                // Set 4 (Missed Approach - Straight flight along runway extended centerline)
                Transform s4_p1 = s4.Find("point 1");
                Transform s4_m1 = s4.Find("point 1 (1)");
                Transform s4_p2 = s4.Find("point 2");

                if (s4_p1 != null && s4_m1 != null && s4_p2 != null)
                {
                    targetSets[3].Add(anchorMapt);
                    Vector3 m1 = MapLive(s4_m1);
                    m1.x = anchorMapt.x; // Straight along runway centerline (no left turn)
                    targetSets[3].Add(m1);
                    Vector3 p2 = MapLive(s4_p2);
                    p2.x = anchorMapt.x; // Straight along runway centerline (no left turn)
                    targetSets[3].Add(p2);
                }
                else return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private Vector3 ApplyOffset(Vector3 anchor, Vector3 delta)
        {
            return new Vector3(
                anchor.x + delta.x * pathScale,
                anchor.y + delta.y * heightScale,
                anchor.z + delta.z * pathScale
            );
        }

        private LineRenderer CreateSegmentLine(string name, Color normalColor)
        {
            Transform existing = slide12Root.transform.Find(name);
            GameObject lineObj;
            if (existing != null)
            {
                lineObj = existing.gameObject;
            }
            else
            {
                lineObj = new GameObject(name);
                lineObj.transform.SetParent(slide12Root.transform, false);
            }

            LineRenderer lr = lineObj.GetComponent<LineRenderer>();
            if (lr == null) lr = lineObj.AddComponent<LineRenderer>();

            lr.useWorldSpace = true;
            lr.startWidth = normalLineWidth;
            lr.endWidth = normalLineWidth;
            lr.numCapVertices = 8;
            lr.numCornerVertices = 8;
            lr.material = new Material(lineMatAdditive);
            lr.material.color = normalColor;
            lr.startColor = normalColor;
            lr.endColor = normalColor;
            return lr;
        }

        public void Remove3DTexts()
        {
            if (slide12Root != null)
            {
                var oldLabels = slide12Root.transform.Find("Labels");
                if (oldLabels != null) Destroy(oldLabels.gameObject);

                TextMesh[] texts = slide12Root.GetComponentsInChildren<TextMesh>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].gameObject != null)
                    {
                        Destroy(texts[i].gameObject);
                    }
                }
            }
            waypointLabels.Clear();
        }

        private void CreateWaypointLabels(Vector3 iaf, Vector3 ifPt, Vector3 faf, Vector3 mapt, Vector3 holding)
        {
            waypointLabels.Clear();

            var oldLabels = slide12Root != null ? slide12Root.transform.Find("Labels") : null;
            if (oldLabels != null) Destroy(oldLabels.gameObject);

            if (!show3DWaypointLabels)
            {
                Remove3DTexts();
                return;
            }

            GameObject labelsRoot = new GameObject("Labels");
            labelsRoot.transform.SetParent(slide12Root.transform, false);

            CreateLabel(labelsRoot.transform, "IAF (INITIAL APPROACH FIX)\n5,000 FT | 210 KT\nMOC: 300m (984ft)", iaf + Vector3.up * 180f, colInitialNormal);
            CreateLabel(labelsRoot.transform, "IF (INTERMEDIATE FIX)\n3,000 FT | 180 KT\nMOC: 150m (492ft)", ifPt + Vector3.up * 160f, colIntermediateNormal);
            CreateLabel(labelsRoot.transform, "FAF (FINAL APPROACH FIX)\n2,200 FT | 160 KT\n3.0° GLIDEPATH INTERCEPT", faf + Vector3.up * 160f, colFinalNormal);
            CreateLabel(labelsRoot.transform, "FINAL APCH END / MAPt\n350 FT DA | RWY 09\nDECISION POINT", mapt + Vector3.up * 140f, colFinalNormal);
            CreateLabel(labelsRoot.transform, "MISSED APCH FIX\n3,000 FT | HOLDING\nMIN CLIMB GRADIENT 2.5%", holding + Vector3.up * 180f, colMissedNormal);
        }

        private void CreateLabel(Transform parent, string text, Vector3 position, Color color)
        {
            GameObject go = new GameObject("Label_" + text.Split('\n')[0]);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 72;
            tm.characterSize = 3.6f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;

            waypointLabels.Add(tm);
        }

        private void EnsureDedicatedAircraft()
        {
            Vector3 targetScale = (aircraftScaleMultiplier > 0f)
                ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                : aircraftScale;

            if (aircraftSlide12 != null)
            {
                aircraftSlide12.transform.localScale = targetScale;
                aircraftSlide12.SetActive(true);
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_12");
            if (existing == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name == "Low Poly Filler Flight_for_slide_12")
                    {
                        existing = go;
                        break;
                    }
                }
            }

            if (existing != null)
            {
                aircraftSlide12 = existing;
                aircraftSlide12.transform.localScale = targetScale;
                aircraftSlide12.SetActive(true);
                return;
            }

            GameObject template = slide01And02Aircraft;
            if (template == null) template = GameObject.Find("Low Poly Filler Flight");
            if (template == null) template = GameObject.Find("Low Poly Filler Flight (5)");
            if (template == null) template = GameObject.Find("Low Poly Filler Flight_for_slide_11");
            if (template == null) template = GameObject.Find("Low Poly Filler Flight_for_slide_08");

            if (template == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name.Contains("Low Poly Filler Flight"))
                    {
                        template = go;
                        break;
                    }
                }
            }

            if (template != null)
            {
                aircraftSlide12 = Instantiate(template);
                aircraftSlide12.name = "Low Poly Filler Flight_for_slide_12";
                aircraftSlide12.transform.localScale = targetScale;
                aircraftSlide12.SetActive(true);

                // Disable any animators that would override procedural position/rotation
                Animator anim = aircraftSlide12.GetComponent<Animator>();
                if (anim != null) anim.enabled = false;
            }
            else
            {
                Debug.LogError("[Slide 12] Could not find template aircraft to instantiate!");
            }
        }

        /// <summary>
        /// Snaps aircraft and flight rotation directly to start of specified segment.
        /// Prevents camera from ever facing backwards on frame 1.
        /// </summary>
        private void SnapToSegmentStart(int segIndex)
        {
            if (segIndex < 0 || segIndex >= 4) return;
            if (segmentSplinePoints[segIndex] == null || segmentSplinePoints[segIndex].Count < 2)
            {
                BuildApproachPaths();
            }
            List<Vector3> pts = segmentSplinePoints[segIndex];
            if (pts == null || pts.Count < 2) return;

            Vector3 startPos = pts[0];
            Vector3 forward = (pts[1] - pts[0]).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;

            float horizSpeed = Mathf.Sqrt(forward.x * forward.x + forward.z * forward.z);
            float pitch = -Mathf.Atan2(forward.y, Mathf.Max(0.001f, horizSpeed)) * Mathf.Rad2Deg;
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

            currentBankAngle = 0f;
            currentFlightRot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 flatSnapFwd = new Vector3(forward.x, 0f, forward.z);
            if (flatSnapFwd.sqrMagnitude > 0.001f) smoothedSideFollowForward = flatSnapFwd.normalized;

            if (aircraftSlide12 != null)
            {
                aircraftSlide12.transform.position = startPos;
                aircraftSlide12.transform.rotation = currentFlightRot * Quaternion.Euler(aircraftEulerOffset);
                aircraftSlide12.SetActive(true);
            }
        }

        private IEnumerator ApproachFlightRoutine()
        {
            while (isSlide12Active)
            {
                for (int seg = 0; seg < 4; seg++)
                {
                    activeSegmentIndex = seg;
                    activeSegmentRoutine = StartCoroutine(FlySegmentRoutine(seg, continueAutoCycle: false, snapOnStart: seg == 0));
                    yield return activeSegmentRoutine;
                    activeSegmentRoutine = null;

                    if (!isSlide12Active) yield break;
                }

                yield return new WaitForSeconds(1.5f);
            }
        }

        private IEnumerator FlySegmentRoutine(int segIndex, bool continueAutoCycle, bool snapOnStart = true)
        {
            activeSegmentIndex = segIndex;
            UpdateSegmentHighlighting(segIndex);

            List<Vector3> pts = segmentSplinePoints[segIndex];
            if (pts == null || pts.Count < 2) yield break;

            float totalDist = segmentDistances[segIndex];
            if (totalDist <= 0.001f) totalDist = ComputeTotalDistance(pts);

            float duration = Mathf.Max(1.0f, segmentFlyDurations[segIndex]);
            float elapsed = 0f;
            segmentProgress = 0f;

            // Only snap rotation when starting from Segment 0 or jumping manually via SelectSegment
            if (snapOnStart)
            {
                SnapToSegmentStart(segIndex);
            }

            while (elapsed < duration)
            {
                if (isPaused)
                {
                    yield return null;
                    continue;
                }

                elapsed += Time.deltaTime;
                segmentProgress = Mathf.Clamp01(elapsed / duration);

                // Steady airspeed along each segment (no unnatural stop-and-go at waypoints)
                float currentDist = segmentProgress * totalDist;

                Vector3 currentPos = SampleArcLengthPosition(pts, currentDist, totalDist);
                Vector3 currentDir = SampleArcLengthDirection(pts, currentDist, totalDist, step: 20f);

                // Lookahead turn rate for natural coordinated wing banking into fly-by turns
                Vector3 lookAheadDir = SampleArcLengthDirection(pts, Mathf.Min(totalDist, currentDist + 220f), totalDist, step: 20f);

                float currentYaw = Mathf.Atan2(currentDir.x, currentDir.z) * Mathf.Rad2Deg;
                float futureYaw = Mathf.Atan2(lookAheadDir.x, lookAheadDir.z) * Mathf.Rad2Deg;
                float yawDelta = Mathf.DeltaAngle(currentYaw, futureYaw);

                float targetBank = Mathf.Clamp(-yawDelta * bankStrength, -maxBankAngle, maxBankAngle);
                currentBankAngle = Mathf.Lerp(currentBankAngle, targetBank, Time.deltaTime * 6f);

                float horizSpeed = Mathf.Sqrt(currentDir.x * currentDir.x + currentDir.z * currentDir.z);
                float pitch = -Mathf.Atan2(currentDir.y, Mathf.Max(0.001f, horizSpeed)) * Mathf.Rad2Deg;

                Quaternion targetFlightRot = Quaternion.Euler(pitch, currentYaw, currentBankAngle);
                currentFlightRot = Quaternion.Slerp(currentFlightRot, targetFlightRot, Time.deltaTime * rotationSmoothSpeed);

                if (aircraftSlide12 != null)
                {
                    aircraftSlide12.transform.position = currentPos;
                    aircraftSlide12.transform.rotation = currentFlightRot * Quaternion.Euler(aircraftEulerOffset);
                }

                Vector3 fwd = currentFlightRot * Vector3.forward;
                Vector3 flatFwd = new Vector3(fwd.x, 0f, fwd.z);
                if (flatFwd.sqrMagnitude > 0.001f)
                {
                    flatFwd.Normalize();
                    smoothedSideFollowForward = Vector3.Slerp(smoothedSideFollowForward, flatFwd, Time.deltaTime * Mathf.Max(0.5f, sideFollowSmoothSpeed));
                    if (smoothedSideFollowForward.sqrMagnitude > 0.001f) smoothedSideFollowForward.Normalize();
                }

                yield return null;
            }

            segmentProgress = 1f;

            if (continueAutoCycle && isAutoCycling && isSlide12Active)
            {
                int nextSeg = (segIndex + 1) % 4;
                yield return new WaitForSeconds(0.5f);
                flightRoutine = StartCoroutine(FlySegmentRoutine(nextSeg, continueAutoCycle: true));
            }
        }

        private void UpdateSegmentHighlighting(int activeSeg)
        {
            Color[] normalColors = new Color[]
            {
                colInitialNormal,
                colIntermediateNormal,
                colFinalNormal,
                colMissedNormal
            };

            for (int i = 0; i < 4; i++)
            {
                LineRenderer lr = segmentLineRenderers[i];
                if (lr == null) continue;

                if (i == activeSeg)
                {
                    lr.startWidth = highlightLineWidth;
                    lr.endWidth = highlightLineWidth;
                    lr.material.color = colActiveHighlight;
                    lr.startColor = colActiveHighlight;
                    lr.endColor = colActiveHighlight;
                }
                else
                {
                    lr.startWidth = normalLineWidth;
                    lr.endWidth = normalLineWidth;
                    lr.material.color = normalColors[i];
                    lr.startColor = normalColors[i];
                    lr.endColor = normalColors[i];
                }
            }
            UpdateScreenSpaceImages();
        }

        private void FindScreenSpaceImages()
        {
            if (screenSpaceImagesRoot == null)
            {
                screenSpaceImagesRoot = GameObject.Find("Slide11_images") ?? GameObject.Find("Slide11_Images");
                if (screenSpaceImagesRoot == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "Slide11_images" || go.name == "Slide11_Images"))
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
                    if (imgInitial == null && t.name == "Initial") imgInitial = t.gameObject;
                    else if (imgIntermediate == null && t.name == "Intermediate") imgIntermediate = t.gameObject;
                    else if (imgFinal == null && t.name == "Final") imgFinal = t.gameObject;
                    else if (imgMissed == null && t.name == "Missed") imgMissed = t.gameObject;
                }
            }
        }

        public void UpdateScreenSpaceImages()
        {
            FindScreenSpaceImages();
            if (screenSpaceImagesRoot == null) return;

            screenSpaceImagesRoot.SetActive(isSlide12Active);
            if (!isSlide12Active) return;

            if (imgInitial != null) imgInitial.SetActive(activeSegmentIndex == 0);
            if (imgIntermediate != null) imgIntermediate.SetActive(activeSegmentIndex == 1);
            if (imgFinal != null) imgFinal.SetActive(activeSegmentIndex == 2);
            if (imgMissed != null) imgMissed.SetActive(activeSegmentIndex == 3);
        }

        #region Arc-Length Sampling & Tangents

        private Vector3 SampleArcLengthPosition(List<Vector3> pts, float dist, float totalLength)
        {
            if (pts == null || pts.Count == 0) return Vector3.zero;
            if (pts.Count == 1 || dist <= 0f) return pts[0];
            if (dist >= totalLength) return pts[pts.Count - 1];

            float accumulated = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                float segLen = Vector3.Distance(pts[i], pts[i + 1]);
                if (accumulated + segLen >= dist)
                {
                    float u = segLen > 0.0001f ? (dist - accumulated) / segLen : 0f;
                    return Vector3.Lerp(pts[i], pts[i + 1], u);
                }
                accumulated += segLen;
            }

            return pts[pts.Count - 1];
        }

        private Vector3 SampleArcLengthDirection(List<Vector3> pts, float dist, float totalLength, float step = 20f)
        {
            Vector3 p1 = SampleArcLengthPosition(pts, dist, totalLength);
            Vector3 p2 = SampleArcLengthPosition(pts, Mathf.Min(totalLength, dist + step), totalLength);
            Vector3 d = p2 - p1;

            if (d.sqrMagnitude < 0.0001f && dist > step)
            {
                p1 = SampleArcLengthPosition(pts, dist - step, totalLength);
                p2 = SampleArcLengthPosition(pts, dist, totalLength);
                d = p2 - p1;
            }

            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
        }

        private float ComputeTotalDistance(List<Vector3> pts)
        {
            if (pts == null || pts.Count < 2) return 0f;
            float dist = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                dist += Vector3.Distance(pts[i], pts[i + 1]);
            }
            return dist;
        }

        #endregion

        #region Centripetal Catmull-Rom Spline Generation (with C1 Inter-Segment Tangents)

        /// <summary>
        /// Generates smooth spline points matching FlightPathRenderer's exact Centripetal Catmull-Rom logic.
        /// Passes predecessor and successor set control points to guarantee C1 tangent continuity.
        /// </summary>
        private List<Vector3> GenerateSegmentSpline(int segIndex, List<Vector3>[] allSets, float bendAmount, int resolution)
        {
            List<Vector3> cp = allSets[segIndex];
            List<Vector3> points = new List<Vector3>();
            if (cp == null || cp.Count < 2) return points;

            if (bendAmount <= 0.01f)
            {
                for (int i = 0; i < cp.Count; i++)
                {
                    if (points.Count == 0 || Vector3.Distance(points[points.Count - 1], cp[i]) > 0.001f)
                        points.Add(cp[i]);
                }
                return points;
            }

            int n = cp.Count;
            List<Vector3> prevSetCp = (segIndex > 0) ? allSets[segIndex - 1] : null;
            List<Vector3> nextSetCp = (segIndex + 1 < allSets.Length) ? allSets[segIndex + 1] : null;

            for (int seg = 0; seg < n - 1; seg++)
            {
                Vector3 p1 = cp[seg];
                Vector3 p2 = cp[seg + 1];
                Vector3 p0, p3;

                // Preceding tangent control point p0
                if (seg > 0)
                {
                    p0 = cp[seg - 1];
                }
                else if (prevSetCp != null && prevSetCp.Count >= 2)
                {
                    Vector3 prevLast = prevSetCp[prevSetCp.Count - 1];
                    if (Vector3.Distance(prevLast, p1) < 1.0f)
                        p0 = prevSetCp[prevSetCp.Count - 2];
                    else
                        p0 = prevLast;
                }
                else
                {
                    p0 = p1 - (p2 - p1);
                }

                // Succeeding tangent control point p3
                if (seg + 2 < n)
                {
                    p3 = cp[seg + 2];
                }
                else if (nextSetCp != null && nextSetCp.Count >= 2)
                {
                    Vector3 nextFirst = nextSetCp[0];
                    if (Vector3.Distance(nextFirst, p2) < 1.0f)
                        p3 = nextSetCp[1];
                    else
                        p3 = nextFirst;
                }
                else
                {
                    p3 = p2 + (p2 - p1);
                }

                int segRes = Mathf.Max(6, resolution / Mathf.Max(1, n - 1));

                for (int step = 0; step <= segRes; step++)
                {
                    if (points.Count > 0 && step == 0) continue;

                    float t = (float)step / segRes;
                    Vector3 curve = EvaluateCentripetalCatmullRom(p0, p1, p2, p3, t);
                    Vector3 straight = Vector3.Lerp(p1, p2, t);
                    Vector3 pt = Vector3.Lerp(straight, curve, Mathf.Clamp01(bendAmount));

                    if (points.Count == 0 || Vector3.Distance(points[points.Count - 1], pt) > 0.0001f)
                        points.Add(pt);
                }
            }

            return points;
        }

        private Vector3 EvaluateCentripetalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            const float alpha = 0.5f;

            float GetT(float tInit, Vector3 a, Vector3 b)
            {
                float d = (b - a).sqrMagnitude;
                return tInit + Mathf.Pow(Mathf.Max(0.0001f, d), alpha * 0.5f);
            }

            float t0 = 0f;
            float t1 = GetT(t0, p0, p1);
            float t2 = GetT(t1, p1, p2);
            float t3 = GetT(t2, p2, p3);

            float evalT = Mathf.Lerp(t1, t2, t);

            Vector3 a1 = (t1 - evalT) / Mathf.Max(0.0001f, t1 - t0) * p0 + (evalT - t0) / Mathf.Max(0.0001f, t1 - t0) * p1;
            Vector3 a2 = (t2 - evalT) / Mathf.Max(0.0001f, t2 - t1) * p1 + (evalT - t1) / Mathf.Max(0.0001f, t2 - t1) * p2;
            Vector3 a3 = (t3 - evalT) / Mathf.Max(0.0001f, t3 - t2) * p2 + (evalT - t2) / Mathf.Max(0.0001f, t3 - t2) * p3;

            Vector3 b1 = (t2 - evalT) / Mathf.Max(0.0001f, t2 - t0) * a1 + (evalT - t0) / Mathf.Max(0.0001f, t2 - t0) * a2;
            Vector3 b2 = (t3 - evalT) / Mathf.Max(0.0001f, t3 - t1) * a2 + (evalT - t1) / Mathf.Max(0.0001f, t3 - t1) * a3;

            Vector3 c = (t2 - evalT) / Mathf.Max(0.0001f, t2 - t1) * b1 + (evalT - t1) / Mathf.Max(0.0001f, t2 - t1) * b2;
            return c;
        }

        #endregion

        #region Telemetry & Camera Accessors

        public void GetActiveTelemetry(out string segmentName, out float altFt, out float spdKt, out string mocBuffer, out string configState)
        {
            switch (activeSegmentIndex)
            {
                case 0:
                    segmentName = "1. INITIAL APPROACH (IAF -> IF)";
                    altFt = Mathf.Lerp(5000f, 3000f, segmentProgress);
                    spdKt = Mathf.Lerp(210f, 180f, segmentProgress);
                    mocBuffer = "300 m (984 ft) Obstacle Clearance";
                    configState = "Speed Reduction & Course Alignment";
                    break;
                case 1:
                    segmentName = "2. INTERMEDIATE APPROACH (IF -> FAF)";
                    altFt = Mathf.Lerp(3000f, 2200f, segmentProgress);
                    spdKt = Mathf.Lerp(180f, 160f, segmentProgress);
                    mocBuffer = "150 m (492 ft) Obstacle Clearance";
                    configState = "Aircraft Configuration (Flaps & Gear)";
                    break;
                case 2:
                    segmentName = "3. FINAL APPROACH (FAF -> MAPt)";
                    altFt = Mathf.Lerp(2200f, 350f, segmentProgress);
                    spdKt = 140f;
                    mocBuffer = "CDFA 3.0° Precision Glidepath";
                    configState = "Stabilized Descent to Minima (DA/MDA)";
                    break;
                case 3:
                default:
                    segmentName = "4. MISSED APPROACH (MAPt -> CLIMB-OUT)";
                    altFt = Mathf.Lerp(350f, 3000f, segmentProgress);
                    spdKt = Mathf.Lerp(140f, 180f, segmentProgress);
                    mocBuffer = "Min 2.5% Climb Gradient (SOC)";
                    configState = "Go-Around Power, Clean Configuration";
                    break;
            }
        }

        /// <summary>
        /// True Cockpit POV tracking for scale 2000 aircraft (matching Slide 11 pilot-approved standards).
        /// Forward 440f, Height 80f, Pitch 2.0 deg.
        /// </summary>
        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide12 != null)
            {
                Vector3 trueForward = currentFlightRot * Vector3.forward;
                Vector3 trueUp = currentFlightRot * Vector3.up;
                return aircraftSlide12.transform.position + (trueUp * cockpitHeightOffset) + (trueForward * cockpitForwardOffset);
            }
            Vector3 mapt = finalApproachEndPointTransform != null ? finalApproachEndPointTransform.position : new Vector3(-815f, 350f, 1999f);
            return mapt + Vector3.up * 80f;
        }

        /// <summary>
        /// True Cockpit POV orientation looking forward out of windscreen with slight downward pitch.
        /// </summary>
        public Vector3 GetActiveCockpitViewEuler()
        {
            return (currentFlightRot * Quaternion.Euler(cockpitPitchOffset, 0f, 0f)).eulerAngles;
        }

        public Vector3 GetActiveSideViewPosition()
        {
            if (followAircraftInSideView && aircraftSlide12 != null)
            {
                Vector3 flatFwd = new Vector3(smoothedSideFollowForward.x, 0f, smoothedSideFollowForward.z);
                if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.back;
                flatFwd.Normalize();
                Vector3 sideNormal = Vector3.Cross(Vector3.up, flatFwd).normalized;
                return aircraftSlide12.transform.position
                    + sideNormal * sideFollowDistance
                    + Vector3.up * sideFollowHeight
                    - flatFwd * sideFollowTrailOffset;
            }
            int idx = Mathf.Clamp(activeSegmentIndex, 0, 3);
            return segmentSidePositions[idx];
        }

        public Vector3 GetActiveSideViewEuler()
        {
            if (followAircraftInSideView && aircraftSlide12 != null)
            {
                Vector3 camPos = GetActiveSideViewPosition();
                Vector3 lookTarget = aircraftSlide12.transform.position + Vector3.up * sideFollowLookHeight;
                Vector3 dir = lookTarget - camPos;
                if (dir.sqrMagnitude > 0.001f)
                {
                    return Quaternion.LookRotation(dir.normalized, Vector3.up).eulerAngles;
                }
            }
            int idx = Mathf.Clamp(activeSegmentIndex, 0, 3);
            return segmentSideEulers[idx];
        }

        public Vector3 GetActiveTopViewPosition() => topViewPosition;
        public Vector3 GetActiveTopViewEuler() => topViewEuler;

        #endregion
    }
}
