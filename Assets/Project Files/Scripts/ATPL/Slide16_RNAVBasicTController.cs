using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public enum BasicTRoute
    {
        RightTurnEntry = 0, // IAF-Right (Slide 12 curve geometry moved ahead)
        LeftTurnEntry = 1,  // IAF-Left (Exact mirror across runway centerline)
        CenterStraightIn = 2 // IAF-Center (Straight-in along centerline)
    }

    public enum RNAVMinimaMode
    {
        LPV = 0,        // LPV (SBAS DA: 200 ft) - Green #10B981
        LNAV_VNAV = 1,  // LNAV/VNAV (Baro-VNAV DA: 350 ft) - Sky Blue #38BDF8
        LNAV = 2        // LNAV (2D MDA: 480 ft) - Amber #F59E0B
    }

    /// <summary>
    /// Slide 16: RNAV (GNSS) Approaches & The Basic-T / Y Constellation (ICAO Doc 8168 / Oxford ATPL Chapter 8).
    /// Features:
    /// - 3-Route Interactive Basic-T System:
    ///   1. Right Turn Entry: IAF-Right -> IF -> FAF -> Runway 09 (Slide 12 curve geometry moved ahead).
    ///   2. Left Turn Entry: IAF-Left -> IF -> FAF -> Runway 09 (Mirrored curve moved ahead).
    ///   3. Center Straight-In: IAF-Center -> IF -> FAF -> Runway 09.
    /// - 3 Minima Lines / Capability Switcher:
    ///   1. LPV (200 ft DA): SBAS angular vertical guidance (Green #10B981).
    ///   2. LNAV/VNAV (350 ft DA): Baro-VNAV APV guidance (Sky Blue #38BDF8).
    ///   3. LNAV (480 ft MDA): 2D Non-precision lateral guidance (Amber #F59E0B).
    /// - Visual Splines: Active route highlighted in mode color, background routes drawn in translucent cyan.
    /// - 3D Holographic Waypoint Gates: IAF-Right, IAF-Left, IAF-Center, IF, FAF, MAPt.
    /// - Dedicated scale-2000 aircraft follower with smooth banking into 90° fly-by turns.
    /// - Full camera rig: Top Radar (full Basic-T view), Cockpit POV, Side Profile.
    /// - Avionics HUD integration and 300px UI panel.
    /// </summary>
    public class Slide16_RNAVBasicTController : MonoBehaviour
    {
        [Header("Slide 16 State")]
        [SerializeField] private bool isSlide16Active = false;
        [SerializeField] private BasicTRoute activeRoute = BasicTRoute.RightTurnEntry;
        [SerializeField] private RNAVMinimaMode activeMinimaMode = RNAVMinimaMode.LPV;
        [SerializeField] private bool isPaused = false;

        public bool IsSlide16Active => isSlide16Active;
        public BasicTRoute ActiveRoute => activeRoute;
        public int ActiveRouteIndex => (int)activeRoute;
        public RNAVMinimaMode ActiveMinimaMode => activeMinimaMode;
        public int ActiveMinimaIndex => (int)activeMinimaMode;
        public bool IsPaused => isPaused;

        [Header("Runway 09 Alignment (Parity with Slide 01 & Slide 12)")]
        [SerializeField] private Vector3 runwayTouchdownPos = new Vector3(-842f, 135f, 316f);
        [SerializeField] private float runwayCenterlineX = -842f;

        [Header("Turn Position Adjustment (Ahead in +Z away from Runway)")]
        [SerializeField] private float turnZOffsetAhead = 1600f; // Moves left & right turns ahead along +Z
        public float TurnZOffsetAhead => turnZOffsetAhead;

        [Header("Starting Position Tuning (Editable in Inspector)")]
        [Tooltip("Extra distance (+Z) pushing IAF-Left, IAF-Right, and IAF-Center farther from the runway")]
        [SerializeField] private float startExtraDistanceZ = 4000f;
        [Tooltip("Extra starting altitude (+Y) added at the IAFs and smoothly tapered into IF")]
        [SerializeField] private float startExtraHeightY = 300f;
        private float lastStartExtraZ = float.NaN;
        private float lastStartExtraY = float.NaN;

        [Header("Flight Dynamics")]
        [Range(100f, 800f)]
        [SerializeField] private float flightSpeed = 260f;
        [SerializeField] private float aircraftScaleMultiplier = 2000f;
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);

        public float FlightSpeed => flightSpeed;
        public float ApproachProgress => totalDistance > 0.001f ? currentDistance / totalDistance : 0f;
        public float CurrentHeading => currentHeading;
        public float CurrentBankAngle => currentBankAngle;
        public string ActivePhaseDescription => activePhaseDescription;
        public float CurrentDistance => currentDistance;
        public float TotalDistance => totalDistance;

        [Header("Visual Styling")]
        [SerializeField] private Color colActiveRoute = new Color(0.0f, 0.95f, 0.85f, 1.0f);   // Bright Electric Teal
        [SerializeField] private Color colInactiveRoute = new Color(0.0f, 0.65f, 1.0f, 0.35f); // Translucent Cyan
        [SerializeField] private Color colWaypointGate = new Color(0.0f, 0.9f, 1.0f, 0.9f);
        [SerializeField] private Color colCenterline = new Color(0.18f, 0.95f, 0.35f, 1.0f);  // Final green
        [SerializeField] private float activeLineWidth = 22f;
        [SerializeField] private float inactiveLineWidth = 12f;

        [Header("Camera Views")]
        // Top Radar: Elevated overhead view framing the full Basic-T layout (IAF-L to IAF-R and Runway)
        [SerializeField] private Vector3 topRadarPosition = new Vector3(-842f, 17500f, 3000f);
        [SerializeField] private Vector3 topRadarEuler = new Vector3(90f, 180f, 0f);

        // Side Profile: Framed along the intermediate and final descent corridor
        [SerializeField] private Vector3 sideViewPosition = new Vector3(4800f, 2000f, 2400f);
        [SerializeField] private Vector3 sideViewEuler = new Vector3(12f, -90f, 0f);

        // Cockpit camera offset ahead of aircraft nose
        [SerializeField] private Vector3 cockpitOffset = new Vector3(0f, 14f, 45f);

        [Header("Scene References")]
        [SerializeField] private GameObject aircraftSlide16;

        [Header("Screen Space Images")]
        [SerializeField] private GameObject screenSpaceImagesRoot;
        [SerializeField] private GameObject imgLpv;
        [SerializeField] private GameObject imgLnavVnav;
        [SerializeField] private GameObject imgLnav;

        [Header("3D Waypoint Gates & Rings")]
        [Tooltip("If true, holographic waypoint rings and 3D billboard text are generated. Kept false to remove rings and 3D text in Slide 15.")]
        [SerializeField] private bool showWaypointRingsAndText = false;
        public bool ShowWaypointRingsAndText { get => showWaypointRingsAndText; set => showWaypointRingsAndText = value; }

        // Diorama Root & Splines
        private GameObject slide16Root;
        private GameObject billboardRoot;
        private LineRenderer lineRendererRight;
        private LineRenderer lineRendererLeft;
        private LineRenderer lineRendererCenter;

        // Precalculated Spline Point Lists for the 3 routes
        private List<Vector3> rightSplinePoints = new List<Vector3>();
        private List<Vector3> leftSplinePoints = new List<Vector3>();
        private List<Vector3> centerSplinePoints = new List<Vector3>();
        private List<Vector3> activeSplinePoints = new List<Vector3>();

        private float totalDistance = 0f;
        private float currentDistance = 0f;
        private float currentHeading = 180f;
        private float currentPitch = 0f;
        private float currentBankAngle = 0f;
        private string activePhaseDescription = "";

        private float landingHoldTimer = 0f;
        private const float LANDING_HOLD_DURATION = 4.5f;
        private bool isLandedAndStopped = false;
        public bool IsLandedAndStopped => isLandedAndStopped;

        private void Awake()
        {
            FindSceneReferences();
            FindScreenSpaceImages();
            BindSceneButtons();
        }

        private void Start()
        {
            FindScreenSpaceImages();
            BindSceneButtons();
            if (isSlide16Active)
            {
                ActivateSlide16();
            }
        }

        private void Update()
        {
            if (!isSlide16Active) return;

            if (!Mathf.Approximately(startExtraDistanceZ, lastStartExtraZ) ||
                !Mathf.Approximately(startExtraHeightY, lastStartExtraY))
            {
                RebuildAllSplines();
            }

            if (!isPaused && activeSplinePoints != null && activeSplinePoints.Count > 1 && totalDistance > 1f)
            {
                if (isLandedAndStopped)
                {
                    landingHoldTimer += Time.deltaTime;
                    if (landingHoldTimer >= LANDING_HOLD_DURATION)
                    {
                        // Reset approach cycle after landing demonstration
                        currentDistance = 0f;
                        landingHoldTimer = 0f;
                        isLandedAndStopped = false;
                    }
                }
                else
                {
                    // Calculate deceleration past touchdown (Z <= 316f): smooth reverse thrust and braking
                    float currentEffectiveSpeed = flightSpeed;
                    if (aircraftSlide16 != null && aircraftSlide16.transform.position.z <= 316f && aircraftSlide16.transform.position.y <= runwayTouchdownPos.y + 15f)
                    {
                        float rollFrac = Mathf.Clamp01((316f - aircraftSlide16.transform.position.z) / (316f - (-234f)));
                        currentEffectiveSpeed = Mathf.Lerp(flightSpeed, 30f, rollFrac);
                    }

                    currentDistance += currentEffectiveSpeed * Time.deltaTime;
                    if (currentDistance >= totalDistance)
                    {
                        currentDistance = totalDistance;
                        isLandedAndStopped = true;
                        landingHoldTimer = 0f;
                    }

                    UpdateAircraftTransform(currentDistance);
                }
            }

            UpdateAvionicsHUD();
        }

        public void FindSceneReferences()
        {
            EnsureSlide16AircraftExists();
        }

        #region Public Activation & Route Selection

        public void ActivateSlide16()
        {
            isSlide16Active = true;
            isPaused = false;
            runwayTouchdownPos = ATPL_LandingKinematics.Runway1TouchdownPos;
            currentDistance = 0f;
            landingHoldTimer = 0f;
            isLandedAndStopped = false;

            EnsureSlide16AircraftExists();
            IsolateOtherSlideAircraft();

            EnsureSlide16Diorama();
            RebuildAllSplines();
            UpdateScreenSpaceImages();
            BindSceneButtons();

            if (!showWaypointRingsAndText)
            {
                RemoveGatesAndTexts();
            }

            // Set default camera view to Top Radar Overview (iconic Basic-T perspective)
            var cam = FindFirstObjectByType<ATPL_CameraController>();
            if (cam != null)
            {
                cam.SetAircraftTarget(aircraftSlide16 != null ? aircraftSlide16.transform : null);
                cam.SetCameraView(ATPLCameraView.TopRadar, immediate: true);
            }

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide16UI(activeRoute, flightSpeed, activeMinimaMode);
            }
        }

        public void DeactivateSlide16()
        {
            isSlide16Active = false;

            if (slide16Root != null)
            {
                slide16Root.SetActive(false);
            }

            if (aircraftSlide16 != null)
            {
                aircraftSlide16.SetActive(false);
            }

            if (screenSpaceImagesRoot != null)
            {
                screenSpaceImagesRoot.SetActive(false);
            }
        }

        public void SetRoute(BasicTRoute route)
        {
            activeRoute = route;
            currentDistance = 0f;
            landingHoldTimer = 0f;
            isLandedAndStopped = false;
            isPaused = false;

            UpdateRouteSplineSelection();

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide16UI(activeRoute, flightSpeed, activeMinimaMode);
                ui.UpdatePlayPauseButtonState(isPaused);
            }
        }

        public void SetRoute(int routeIdx)
        {
            SetRoute((BasicTRoute)Mathf.Clamp(routeIdx, 0, 2));
        }

        public void SetMinimaMode(RNAVMinimaMode mode)
        {
            activeMinimaMode = mode;
            currentDistance = 0f;
            landingHoldTimer = 0f;
            isLandedAndStopped = false;
            colActiveRoute = GetMinimaColor();
            RebuildAllSplines();
            UpdateScreenSpaceImages();

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide16UI(activeRoute, flightSpeed, activeMinimaMode);
                if (isSlide16Active)
                {
                    ui.PlaySlide15MinimaExplanation((int)activeMinimaMode);
                }
            }
        }

        public void SetMinimaMode(int modeIndex)
        {
            SetMinimaMode((RNAVMinimaMode)Mathf.Clamp(modeIndex, 0, 2));
        }

        public void SetTurnZOffsetAhead(float offset)
        {
            turnZOffsetAhead = offset;
            RebuildAllSplines();
        }

        public float GetMinimaAltitudeOffset()
        {
            return activeMinimaMode switch
            {
                RNAVMinimaMode.LPV => 61f,       // 200 ft DA (Cat I Decision Altitude)
                RNAVMinimaMode.LNAV_VNAV => 107f,// 350 ft DA (Baro-VNAV APV Decision Altitude)
                RNAVMinimaMode.LNAV => 107f,     // 480 ft MDA Floor
                _ => 61f
            };
        }

        public Color GetMinimaColor()
        {
            return activeMinimaMode switch
            {
                RNAVMinimaMode.LPV => new Color(0.06f, 0.73f, 0.51f, 1.0f),      // #10B981 Emerald Green
                RNAVMinimaMode.LNAV_VNAV => new Color(0.22f, 0.74f, 0.97f, 1.0f), // #38BDF8 Sky Blue
                RNAVMinimaMode.LNAV => new Color(0.96f, 0.62f, 0.04f, 1.0f),      // #F59E0B Amber
                _ => new Color(0.0f, 0.95f, 0.85f, 1.0f)
            };
        }

        public void SetFlightSpeed(float speed)
        {
            flightSpeed = Mathf.Clamp(speed, 80f, 800f);

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide16UI(activeRoute, flightSpeed, activeMinimaMode);
            }
        }

        public void TogglePlayPause()
        {
            isPaused = !isPaused;

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdatePlayPauseButtonState(isPaused);
            }
        }

        public void TogglePause()
        {
            TogglePlayPause();
        }

        public void Replay()
        {
            currentDistance = 0f;
            landingHoldTimer = 0f;
            isLandedAndStopped = false;
            isPaused = false;

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdatePlayPauseButtonState(isPaused);
            }
        }

        #endregion

        #region Diorama Construction & Geometry

        private void EnsureSlide16Diorama()
        {
            if (slide16Root == null)
            {
                slide16Root = new GameObject("Slide16_DioramaRoot");
                slide16Root.transform.position = Vector3.zero;
            }
            slide16Root.SetActive(true);

            if (billboardRoot == null)
            {
                billboardRoot = new GameObject("Slide16_BillboardsRoot");
                billboardRoot.transform.SetParent(slide16Root.transform, false);
            }

            if (lineRendererRight == null)
            {
                lineRendererRight = CreateLineRenderer("Line_RightTurnEntry", colInactiveRoute, inactiveLineWidth);
            }
            if (lineRendererLeft == null)
            {
                lineRendererLeft = CreateLineRenderer("Line_LeftTurnEntry", colInactiveRoute, inactiveLineWidth);
            }
            if (lineRendererCenter == null)
            {
                lineRendererCenter = CreateLineRenderer("Line_CenterStraightIn", colInactiveRoute, inactiveLineWidth);
            }
        }

        public void RebuildAllSplines()
        {
            EnsureSlide16Diorama();

            // Clear billboard root children
            if (billboardRoot != null)
            {
                for (int i = billboardRoot.transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(billboardRoot.transform.GetChild(i).gameObject);
                }
            }

            Vector3 anchorMapt = runwayTouchdownPos; // (-842f, 135f, 316f)

            colActiveRoute = GetMinimaColor();

            // 1. RIGHT TURN ENTRY CONTROL POINTS (Aviation fly-by 90° intercept to IF)
            float extZ = Mathf.Max(0f, startExtraDistanceZ);
            float extY = Mathf.Max(0f, startExtraHeightY);
            lastStartExtraZ = startExtraDistanceZ;
            lastStartExtraY = startExtraHeightY;

            List<Vector3> cpRight = new List<Vector3>
            {
                anchorMapt + new Vector3(-2400f, 380f + extY, 6000f + extZ),               // IAF-Right
                anchorMapt + new Vector3(-1200f, 340f + extY * 0.65f, 5900f + extZ * 0.85f), // Turn apex
                anchorMapt + new Vector3(-300f, 315f + extY * 0.25f, 5300f + extZ * 0.35f),  // Intercept
                anchorMapt + new Vector3(0f, 300f, 4800f)                                   // IF Center
            };
            cpRight.AddRange(GetMinimaDescentPoints(anchorMapt));

            // 2. LEFT TURN ENTRY CONTROL POINTS (Exact Mirror of Right Turn across centerline)
            List<Vector3> cpLeft = new List<Vector3>
            {
                anchorMapt + new Vector3(+2400f, 380f + extY, 6000f + extZ),               // IAF-Left
                anchorMapt + new Vector3(+1200f, 340f + extY * 0.65f, 5900f + extZ * 0.85f), // Turn apex
                anchorMapt + new Vector3(+300f, 315f + extY * 0.25f, 5300f + extZ * 0.35f),  // Intercept
                anchorMapt + new Vector3(0f, 300f, 4800f)                                   // IF Center
            };
            cpLeft.AddRange(GetMinimaDescentPoints(anchorMapt));

            // 3. CENTER STRAIGHT-IN ENTRY CONTROL POINTS (Straight in down Centerline)
            List<Vector3> cpCenter = new List<Vector3>
            {
                anchorMapt + new Vector3(0f, 450f + extY, 6600f + extZ),                    // IAF-Center
                anchorMapt + new Vector3(0f, 300f, 4800f)                                   // IF Center
            };
            cpCenter.AddRange(GetMinimaDescentPoints(anchorMapt));

            // Generate Spline Points using Centripetal Catmull-Rom
            rightSplinePoints = GenerateCatmullRomSpline(cpRight, samplesPerSegment: 16);
            leftSplinePoints = GenerateCatmullRomSpline(cpLeft, samplesPerSegment: 16);
            centerSplinePoints = GenerateCatmullRomSpline(cpCenter, samplesPerSegment: 16);

            // Populate LineRenderers
            SetLineRendererPoints(lineRendererRight, rightSplinePoints);
            SetLineRendererPoints(lineRendererLeft, leftSplinePoints);
            SetLineRendererPoints(lineRendererCenter, centerSplinePoints);

            // Build 3D Holographic Waypoint Gates & Billboards
            if (showWaypointRingsAndText)
            {
                Vector3 iafR = cpRight[0];
                Vector3 iafL = cpLeft[0];
                Vector3 iafC = cpCenter[0];
                Vector3 ifPoint = anchorMapt + new Vector3(0f, 300f, 4800f);
                Vector3 fafPoint = anchorMapt + new Vector3(0f, 180f, 3200f);

                BuildGate(iafR, "IAF-RIGHT\n5,000 FT | 210 KT\nINITIAL APPROACH FIX", colWaypointGate, 180f);
                BuildGate(iafL, "IAF-LEFT\n5,000 FT | 210 KT\nINITIAL APPROACH FIX", colWaypointGate, 180f);
                BuildGate(iafC, "IAF-CENTER\n5,000 FT | 210 KT\nSTRAIGHT-IN ARRIVAL", colWaypointGate, 180f);
                BuildGate(ifPoint, "IF (INTERMEDIATE FIX)\n3,000 FT | 180 KT\nBASIC-T CONVERGENCE", Color.cyan, 150f);
                BuildGate(fafPoint, "FAF (FINAL APPROACH FIX)\n2,200 FT | 160 KT\n3.0° CDFA GLIDEPATH", colCenterline, 140f);

                Vector3 daGatePos;
                string daGateText;
                switch (activeMinimaMode)
                {
                    case RNAVMinimaMode.LPV:
                        daGatePos = anchorMapt + new Vector3(0f, 28f, 0f);
                        daGateText = "LPV DECISION ALTITUDE (DA)\n200 FT DA (61m) | SBAS ANGULAR\nDECISION: LAND IF VISUAL";
                        break;
                    case RNAVMinimaMode.LNAV_VNAV:
                        daGatePos = anchorMapt + new Vector3(0f, 48f, 0f);
                        daGateText = "LNAV/VNAV DECISION ALTITUDE (DA)\n350 FT DA (107m) | BARO-VNAV APV\nDECISION: LAND IF VISUAL";
                        break;
                    case RNAVMinimaMode.LNAV:
                    default:
                        daGatePos = anchorMapt + new Vector3(0f, 75f, 0f);
                        daGateText = "LNAV MINIMUM DESCENT ALTITUDE (MDA)\n480 FT MDA | HARD FLOOR\nVISUAL DESCENT POINT (VDP)";
                        break;
                }
                Color minimaColor = GetMinimaColor();
                BuildGate(daGatePos, daGateText, minimaColor, 100f);

                // Runway 09 Touchdown Zone Gate
                Vector3 tdGatePos = anchorMapt + new Vector3(0f, 13f, 0f);
                BuildGate(tdGatePos, "RUNWAY 09 TOUCHDOWN ZONE\nTDZE 135 FT MSL | LANDING FLARE\nREVERSE THRUST & BRAKING", Color.white, 75f);
            }
            else
            {
                RemoveGatesAndTexts();
            }

            UpdateRouteSplineSelection();
        }

        private List<Vector3> GetMinimaDescentPoints(Vector3 anchorMapt)
        {
            List<Vector3> pts = new List<Vector3>();

            float threshY;
            switch (activeMinimaMode)
            {
                case RNAVMinimaMode.LPV:
                    // LPV: Precision Angular SBAS 3.0° Glidepath straight to runway touchdown
                    // Standard 50 ft TCH threshold crossing, continuous ideal slope to soft flare and rollout
                    threshY = 28f; // 13m gear + 15m TCH (ideal 3.0° precision glidepath)
                    break;

                case RNAVMinimaMode.LNAV_VNAV:
                    // LNAV/VNAV: Barometric VNAV APV profile down to 350 ft DA
                    // Threshold crossing at DA altitude, requiring steeper visual touchdown descent
                    threshY = 48f; // 13m gear + 35m (350 ft Baro-VNAV DA, steeper visual landing)
                    break;

                case RNAVMinimaMode.LNAV:
                default:
                    // LNAV: 2D Non-Precision Approach with 480 ft MDA HARD FLOOR
                    // Holds MDA level floor across step-down until threshold, then plunges directly/steeply down onto runway
                    threshY = 75f; // 13m gear + 62m (480 ft MDA floor, plunging direct descent)
                    break;
            }

            pts.Add(anchorMapt + new Vector3(0f, 180f, 3200f)); // FAF (Final Approach Fix - 3,200m from touchdown for standard 3.0° glideslope)
            pts.Add(anchorMapt + new Vector3(0f, threshY, 0f));  // Runway 09 Threshold crossing
            pts.Add(anchorMapt + new Vector3(0f, 13f, -550f));   // Rollout Full Stop
            return pts;
        }

        private void UpdateRouteSplineSelection()
        {
            // Set active spline and total distance
            switch (activeRoute)
            {
                case BasicTRoute.RightTurnEntry:
                    activeSplinePoints = rightSplinePoints;
                    break;
                case BasicTRoute.LeftTurnEntry:
                    activeSplinePoints = leftSplinePoints;
                    break;
                case BasicTRoute.CenterStraightIn:
                    activeSplinePoints = centerSplinePoints;
                    break;
            }

            totalDistance = ComputeTotalDistance(activeSplinePoints);

            // Update line styling: Active route is highlighted and prominent, other two are translucent
            UpdateLineStyle(lineRendererRight, activeRoute == BasicTRoute.RightTurnEntry);
            UpdateLineStyle(lineRendererLeft, activeRoute == BasicTRoute.LeftTurnEntry);
            UpdateLineStyle(lineRendererCenter, activeRoute == BasicTRoute.CenterStraightIn);
        }

        private void UpdateLineStyle(LineRenderer lr, bool isActive)
        {
            if (lr == null) return;
            Color c = isActive ? colActiveRoute : colInactiveRoute;
            float w = isActive ? activeLineWidth : inactiveLineWidth;

            lr.material.color = c;
            lr.startColor = c;
            lr.endColor = c;
            lr.startWidth = w;
            lr.endWidth = w;
        }

        private LineRenderer CreateLineRenderer(string name, Color color, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(slide16Root.transform, false);

            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 8;
            lr.numCornerVertices = 8;
            lr.material = CreateLineMaterial(color);
            return lr;
        }

        private void SetLineRendererPoints(LineRenderer lr, List<Vector3> pts)
        {
            if (lr == null || pts == null) return;
            lr.positionCount = pts.Count;
            lr.SetPositions(pts.ToArray());
        }

        public void RemoveGatesAndTexts()
        {
            if (billboardRoot != null)
            {
                for (int i = billboardRoot.transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(billboardRoot.transform.GetChild(i).gameObject);
                }
            }

            if (slide16Root != null)
            {
                TextMesh[] texts = slide16Root.GetComponentsInChildren<TextMesh>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].gameObject != null)
                    {
                        Destroy(texts[i].gameObject);
                    }
                }
            }
        }

        public void Remove3DTexts()
        {
            RemoveGatesAndTexts();
        }

        private void BuildGate(Vector3 pos, string label, Color c, float radius = 140f)
        {
            if (!showWaypointRingsAndText) return;
            if (billboardRoot == null) return;

            GameObject gateObj = new GameObject("Gate_" + label.Split('\n')[0]);
            gateObj.transform.SetParent(billboardRoot.transform, false);
            gateObj.transform.position = pos;

            // Gate Ring
            LineRenderer lr = gateObj.AddComponent<LineRenderer>();
            lr.material = CreateLineMaterial(c);
            lr.startWidth = 10f;
            lr.endWidth = 10f;
            lr.useWorldSpace = false;
            lr.loop = true;

            int segs = 36;
            lr.positionCount = segs;
            for (int i = 0; i < segs; i++)
            {
                float ang = (float)i / segs * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius, 0f));
            }

            // 3D Text Label
            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(gateObj.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, radius + 40f, 0f);
            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.text = label;
            tm.fontSize = 40;
            tm.characterSize = 3.5f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = c;
        }

        private Material CreateLineMaterial(Color c)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Unlit/Color");

            Material mat = new Material(s);
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            return mat;
        }

        #endregion

        #region Spline Generation & Math

        private List<Vector3> GenerateCatmullRomSpline(List<Vector3> cp, int samplesPerSegment = 16)
        {
            List<Vector3> pts = new List<Vector3>();
            if (cp == null || cp.Count < 2) return pts;

            int n = cp.Count;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = (i == 0) ? cp[0] - (cp[1] - cp[0]) : cp[i - 1];
                Vector3 p1 = cp[i];
                Vector3 p2 = cp[i + 1];
                Vector3 p3 = (i + 2 < n) ? cp[i + 2] : p2 + (p2 - p1);

                for (int s = 0; s < samplesPerSegment; s++)
                {
                    float t = (float)s / samplesPerSegment;
                    Vector3 pt = CatmullRom(p0, p1, p2, p3, t);
                    float minY = Mathf.Min(p1.y, p2.y);
                    float maxY = Mathf.Max(p1.y, p2.y);
                    pt.y = Mathf.Clamp(pt.y, minY, maxY);
                    pts.Add(pt);
                }
            }

            pts.Add(cp[n - 1]);

            // Clamp Y so runway rollout points never dip underground, and lock lateral alignment to runway centerline past IF
            float minRunwayY = runwayTouchdownPos.y + 13f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 p = pts[i];
                float relZ = p.z - runwayTouchdownPos.z;

                // Smoothly blend onto runway centerline past IF (4800 down to 4500)
                if (relZ <= 4800f && relZ >= 4500f)
                {
                    float blend = (relZ - 4500f) / 300f;
                    p.x = Mathf.Lerp(runwayCenterlineX, p.x, blend);
                }
                else if (relZ < 4500f)
                {
                    p.x = runwayCenterlineX;
                }

                // Never dip below runway tarmac surface
                if (p.z <= runwayTouchdownPos.z && Mathf.Abs(p.x - runwayCenterlineX) < 80f)
                {
                    if (p.y < minRunwayY)
                    {
                        p.y = minRunwayY;
                    }
                }
                pts[i] = p;
            }

            return pts;
        }

        private Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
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

            float evalT = Mathf.Lerp(t1, t2, Mathf.Clamp01(t));

            Vector3 a1 = (t1 - evalT) / Mathf.Max(0.0001f, t1 - t0) * p0 + (evalT - t0) / Mathf.Max(0.0001f, t1 - t0) * p1;
            Vector3 a2 = (t2 - evalT) / Mathf.Max(0.0001f, t2 - t1) * p1 + (evalT - t1) / Mathf.Max(0.0001f, t2 - t1) * p2;
            Vector3 a3 = (t3 - evalT) / Mathf.Max(0.0001f, t3 - t2) * p2 + (evalT - t2) / Mathf.Max(0.0001f, t3 - t2) * p3;

            Vector3 b1 = (t2 - evalT) / Mathf.Max(0.0001f, t2 - t0) * a1 + (evalT - t0) / Mathf.Max(0.0001f, t2 - t0) * a2;
            Vector3 b2 = (t3 - evalT) / Mathf.Max(0.0001f, t3 - t1) * a2 + (evalT - t1) / Mathf.Max(0.0001f, t3 - t1) * a3;

            return (t2 - evalT) / Mathf.Max(0.0001f, t2 - t1) * b1 + (evalT - t1) / Mathf.Max(0.0001f, t2 - t1) * b2;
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

        #region Aircraft Animation & Kinematics

        private void UpdateAircraftTransform(float dist)
        {
            if (aircraftSlide16 == null || activeSplinePoints == null || activeSplinePoints.Count < 2) return;

            float acc = 0f;
            int segIdx = 0;
            float segFrac = 0f;

            for (int i = 0; i < activeSplinePoints.Count - 1; i++)
            {
                float d = Vector3.Distance(activeSplinePoints[i], activeSplinePoints[i + 1]);
                if (acc + d >= dist)
                {
                    segIdx = i;
                    segFrac = (dist - acc) / Mathf.Max(0.001f, d);
                    break;
                }
                acc += d;
            }

            Vector3 pA = activeSplinePoints[segIdx];
            Vector3 pB = activeSplinePoints[Mathf.Min(segIdx + 1, activeSplinePoints.Count - 1)];
            Vector3 worldPos = Vector3.Lerp(pA, pB, segFrac);

            // Forward tangent
            Vector3 forward = (pB - pA).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.back;

            // Target Heading and Pitch (derived continuously from 3D spline forward tangent)
            float horizSpeed = Mathf.Sqrt(forward.x * forward.x + forward.z * forward.z);
            float targetHeading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Atan2(forward.y, Mathf.Max(0.001f, horizSpeed)) * Mathf.Rad2Deg;

            // Aerodynamic roll / bank into 90° fly-by turns
            float targetBank = 0f;
            if (activeRoute == BasicTRoute.RightTurnEntry)
            {
                // Banking right during initial turn (before intercepting centerline)
                if (dist > 150f && dist < totalDistance * 0.40f) targetBank = -18f;
                else targetBank = 0f;
            }
            else if (activeRoute == BasicTRoute.LeftTurnEntry)
            {
                // Banking left during initial turn
                if (dist > 150f && dist < totalDistance * 0.40f) targetBank = +18f;
                else targetBank = 0f;
            }
            else
            {
                targetBank = 0f; // Centerline straight in
            }

            // Unified Phase 1-4 Landing Kinematics (A320 +2.5 deg approach + Slide 02 flare, touchdown & derotation)
            float rwyY = runwayTouchdownPos.y;
            float distToTd = worldPos.z - runwayTouchdownPos.z;
            bool onFinalCenterline = Mathf.Abs(worldPos.x - runwayTouchdownPos.x) < 120f;
            bool isGrounded = worldPos.y <= rwyY + 0.6f && distToTd <= 0f;

            if (onFinalCenterline && distToTd <= ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance)
            {
                ATPL_LandingKinematics.EvaluatePitchAndLift(
                    distToTd, 3.0f, out float pivotLift, out float unityEulerPitchX);
                float settleY = aircraftSlide16 != null
                    ? ATPL_LandingKinematics.GetRolloutSettleForScale(aircraftSlide16.transform.localScale.x)
                    : 0f;
                float settle = ATPL_LandingKinematics.EvaluateUnifiedRolloutSettle(distToTd, settleY);
                targetBank = 0f;
                targetHeading = 180f;
                targetPitch = unityEulerPitchX;
                if (distToTd <= 0f)
                {
                    worldPos.y = rwyY + pivotLift + settle;
                }
                else
                {
                    worldPos.y = Mathf.Max(worldPos.y, rwyY) + pivotLift;
                }
            }
            else if (isGrounded)
            {
                targetBank = 0f;
                targetPitch = 0f;
                targetHeading = 180f;
                worldPos.y = rwyY;
            }

            aircraftSlide16.transform.position = worldPos;

            currentHeading = Mathf.LerpAngle(currentHeading, targetHeading, Time.deltaTime * 6f);
            currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.deltaTime * 6f);
            currentBankAngle = Mathf.Lerp(currentBankAngle, targetBank, Time.deltaTime * 5f);

            Quaternion orientation = Quaternion.Euler(currentPitch, currentHeading, currentBankAngle);
            aircraftSlide16.transform.rotation = orientation * Quaternion.Euler(aircraftEulerOffset);

            // Phase telemetry description
            float progress = totalDistance > 0.001f ? dist / totalDistance : 0f;
            if (isLandedAndStopped || worldPos.z <= -200f)
            {
                activePhaseDescription = "RUNWAY 25R: TOUCHDOWN & ROLLOUT COMPLETE — AIRSPEED 0 KT (FULL STOP)";
            }
            else if (isGrounded)
            {
                activePhaseDescription = "RUNWAY 25R: GROUND ROLLOUT — REVERSE THRUST & WHEEL BRAKING";
            }
            else if (worldPos.z <= runwayTouchdownPos.z + 100f && Mathf.Abs(worldPos.x - runwayTouchdownPos.x) < 50f)
            {
                activePhaseDescription = "SHORT FINAL: THRESHOLD CROSSING & LANDING FLARE";
            }
            else if (progress < 0.38f)
            {
                string rName = activeRoute == BasicTRoute.RightTurnEntry ? "IAF-RIGHT" : (activeRoute == BasicTRoute.LeftTurnEntry ? "IAF-LEFT" : "IAF-CENTER");
                activePhaseDescription = $"INITIAL APPROACH: {rName} -> 90° FLY-BY TURN TO IF (5,000 FT)";
            }
            else if (worldPos.z > runwayTouchdownPos.z + 3200f)
            {
                activePhaseDescription = "INTERMEDIATE APPROACH: IF -> FAF (3,000 FT | CONVERGENCE)";
            }
            else
            {
                string minStr = activeMinimaMode switch
                {
                    RNAVMinimaMode.LPV => "LPV (200 FT DA | SBAS ANGULAR)",
                    RNAVMinimaMode.LNAV_VNAV => "LNAV/VNAV (350 FT DA | BARO-VNAV)",
                    RNAVMinimaMode.LNAV => "LNAV ONLY (480 FT MDA | 2D NPA LEVEL FLOOR)",
                    _ => "3.0° CDFA"
                };
                activePhaseDescription = $"FINAL APPROACH: {minStr} DESCENT ON RWY 25R";
            }
        }

        private void UpdateAvionicsHUD()
        {
            var hud = FindFirstObjectByType<ATPL_AvionicsHUD>();
            if (hud == null || aircraftSlide16 == null) return;

            hud.SetActiveAircraft(aircraftSlide16.transform);
            hud.SetRunwayThreshold(runwayTouchdownPos);
            hud.SetGlideslopeFailure(false);

            string minTxt = activeMinimaMode switch
            {
                RNAVMinimaMode.LPV => "LPV DA: 200 FT (SBAS)",
                RNAVMinimaMode.LNAV_VNAV => "LNAV/VNAV DA: 350 FT (BARO)",
                RNAVMinimaMode.LNAV => "LNAV MDA: 480 FT (HARD FLOOR)",
                _ => "MINIMA: 200 FT"
            };
            hud.SetMinimaText(minTxt);
        }

        #endregion

        #region Aircraft Template & Isolation

        private void EnsureSlide16AircraftExists()
        {
            Vector3 targetScale = Vector3.one * aircraftScaleMultiplier;

            if (aircraftSlide16 != null)
            {
                aircraftSlide16.transform.localScale = targetScale;
                aircraftSlide16.SetActive(true);
                return;
            }

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in all)
            {
                if (go.scene.isLoaded && go.name == "Low Poly Filler Flight_for_slide_16")
                {
                    aircraftSlide16 = go;
                    aircraftSlide16.transform.localScale = targetScale;
                    aircraftSlide16.SetActive(true);
                    return;
                }
            }

            // Find existing aircraft template
            string[] templates = new string[]
            {
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_15",
                "Low Poly Filler Flight_for_slide_14",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight",
                "Low Poly Filler Flight (5)"
            };

            GameObject template = null;
            foreach (var name in templates)
            {
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name == name)
                    {
                        template = go;
                        break;
                    }
                }
                if (template != null) break;
            }

            if (template == null)
            {
#if UNITY_EDITOR
                template = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Filler Flight.prefab");
#endif
            }

            if (template != null)
            {
                aircraftSlide16 = Instantiate(template);
                aircraftSlide16.name = "Low Poly Filler Flight_for_slide_16";
                aircraftSlide16.transform.localScale = targetScale;
                aircraftSlide16.SetActive(true);
            }
            else
            {
                Debug.LogWarning("[Slide 16] Could not find aircraft template to instantiate.");
            }
        }

        private void IsolateOtherSlideAircraft()
        {
            string[] others = new string[]
            {
                "Low Poly Filler Flight_for_slide_15",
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
                "Low Poly Filler Flight",
                "A320_General",
                "F-15Eagle"
            };

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var n in others)
            {
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name == n && go != aircraftSlide16)
                    {
                        go.SetActive(false);
                    }
                }
            }
        }

        #endregion

        #region Camera Rig Accessors

        public Vector3 GetActiveSideViewPosition() => sideViewPosition;
        public Vector3 GetActiveSideViewEuler() => sideViewEuler;

        public Vector3 GetActiveTopViewPosition() => topRadarPosition;
        public Vector3 GetActiveTopViewEuler() => topRadarEuler;

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide16 == null) return runwayTouchdownPos + new Vector3(0f, 600f, 3000f);
            return aircraftSlide16.transform.position + aircraftSlide16.transform.TransformDirection(cockpitOffset);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            if (aircraftSlide16 == null) return new Vector3(8f, 180f, 0f);
            return new Vector3(currentPitch, currentHeading, currentBankAngle);
        }

        public string GetActivePhaseDescription() => activePhaseDescription;

        #endregion

        #region Screen Space Images & Scene Button Binding

        public void FindScreenSpaceImages()
        {
            if (screenSpaceImagesRoot == null)
            {
                screenSpaceImagesRoot = GameObject.Find("Slide15_image") ?? GameObject.Find("Slide15_images") ?? GameObject.Find("Slide15_Image");
                if (screenSpaceImagesRoot == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "Slide15_image" || go.name == "Slide15_images" || go.name == "Slide15_Image"))
                        {
                            screenSpaceImagesRoot = go;
                            break;
                        }
                    }
                }
            }

            if (screenSpaceImagesRoot != null)
            {
                Transform tLpv = screenSpaceImagesRoot.transform.Find("LPV");
                Transform tLnavVnav = screenSpaceImagesRoot.transform.Find("LNAV/VNAV") ?? screenSpaceImagesRoot.transform.Find("LNAV_VNAV");
                Transform tLnav = screenSpaceImagesRoot.transform.Find("LNAV(2d)") ?? screenSpaceImagesRoot.transform.Find("LNAV (2D)") ?? screenSpaceImagesRoot.transform.Find("LNAV (2D MDA)") ?? screenSpaceImagesRoot.transform.Find("LNAV");

                if (tLpv != null) imgLpv = tLpv.gameObject;
                if (tLnavVnav != null) imgLnavVnav = tLnavVnav.gameObject;
                if (tLnav != null) imgLnav = tLnav.gameObject;
            }
        }

        public void UpdateScreenSpaceImages()
        {
            if (screenSpaceImagesRoot == null || imgLpv == null || imgLnavVnav == null || imgLnav == null)
            {
                FindScreenSpaceImages();
            }

            bool showScreenSpace = isSlide16Active && (ATPL_UIManager.Instance == null || !ATPL_UIManager.Instance.IsClosingPanelActive);
            if (screenSpaceImagesRoot != null)
            {
                screenSpaceImagesRoot.SetActive(showScreenSpace);
            }

            if (!showScreenSpace) return;

            if (imgLpv != null) imgLpv.SetActive(activeMinimaMode == RNAVMinimaMode.LPV);
            if (imgLnavVnav != null) imgLnavVnav.SetActive(activeMinimaMode == RNAVMinimaMode.LNAV_VNAV);
            if (imgLnav != null) imgLnav.SetActive(activeMinimaMode == RNAVMinimaMode.LNAV);
        }

        public void BindSceneButtons()
        {
            var containers = GameObject.Find("Slide15_containers") ?? GameObject.Find("Slide15_Controls");
            if (containers == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && (go.name == "Slide15_containers" || go.name == "Slide15_Controls"))
                    {
                        containers = go;
                        break;
                    }
                }
            }

            if (containers != null)
            {
                var buttons = containers.GetComponentsInChildren<UnityEngine.UI.Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    if (bName.Contains("left"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => SetRoute(BasicTRoute.LeftTurnEntry));
                    }
                    else if (bName.Contains("center"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => SetRoute(BasicTRoute.CenterStraightIn));
                    }
                    else if (bName.Contains("right"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => SetRoute(BasicTRoute.RightTurnEntry));
                    }
                    else if (bName.Contains("lpv"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => SetMinimaMode(RNAVMinimaMode.LPV));
                    }
                    else if (bName.Contains("lnav/vnav") || bName.Contains("lnav_vnav") || bName.Contains("lnav-vnav") || bName.Contains("vnav"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => SetMinimaMode(RNAVMinimaMode.LNAV_VNAV));
                    }
                    else if (bName.Contains("lnav"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => SetMinimaMode(RNAVMinimaMode.LNAV));
                    }
                }
            }
        }

        #endregion
    }
}
